using BankApi.Models;
using BankApi.Models.Enums;

namespace BankApi.Services;

/// <summary>
/// Implementacion de calculos para simulador de credito.
/// </summary>
public class LoanSimulationService : ILoanSimulationService
{
    private const decimal MinPrincipal = 100m;
    private const decimal MaxPrincipal = 10000000m;
    private const decimal MinRate = 0.1m;
    private const decimal MaxRate = 80m;
    private const int MinPayments = 1;
    private const int MaxPayments = 360;
    private const decimal EffectiveRateTolerance = 0.05m;

    /// <inheritdoc />
    public LoanSimulationResponse Simulate(LoanSimulationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validationErrors = ValidateRequest(request);
        if (validationErrors.Count > 0)
        {
            throw new ArgumentException(string.Join("|", validationErrors));
        }

        var numberOfPayments = GetNumberOfPayments(request.TermValue, request.TermUnit);
        var (nominalAnnualRate, effectiveAnnualRate, monthlyRate) = ResolveRates(request);

        var table = request.AmortizationMethod switch
        {
            AmortizationMethod.French => BuildFrenchSchedule(request.PrincipalAmount, monthlyRate, numberOfPayments),
            AmortizationMethod.German => BuildGermanSchedule(request.PrincipalAmount, monthlyRate, numberOfPayments),
            _ => throw new ArgumentException("Unsupported amortization method")
        };

        var totalInterest = RoundCurrency(table.Sum(row => row.InterestPayment));
        var totalPayment = RoundCurrency(table.Sum(row => row.Payment));

        return new LoanSimulationResponse
        {
            CreditData = new CreditData
            {
                PrincipalAmount = RoundCurrency(request.PrincipalAmount),
                TermValue = request.TermValue,
                TermUnit = request.TermUnit.ToString(),
                NumberOfPayments = numberOfPayments,
                NominalAnnualRate = RoundPercentage(nominalAnnualRate),
                EffectiveAnnualRate = RoundPercentage(effectiveAnnualRate),
                MonthlyRate = RoundPercentage(monthlyRate * 100m),
                AmortizationMethod = request.AmortizationMethod.ToString(),
                Currency = request.Currency.Trim().ToUpperInvariant(),
                SimulationDateUtc = DateTime.UtcNow
            },
            AmortizationTable = table,
            TotalCost = new TotalCostData
            {
                TotalInterest = totalInterest,
                TotalPayment = totalPayment
            }
        };
    }

    private static List<string> ValidateRequest(LoanSimulationRequest request)
    {
        var errors = new List<string>();

        if (request.PrincipalAmount < MinPrincipal || request.PrincipalAmount > MaxPrincipal)
        {
            errors.Add($"PrincipalAmount must be between {MinPrincipal} and {MaxPrincipal}");
        }

        if (request.TermValue <= 0)
        {
            errors.Add("TermValue must be greater than zero");
        }

        if (!Enum.IsDefined(request.TermUnit))
        {
            errors.Add("TermUnit is invalid");
        }

        var numberOfPayments = request.TermUnit switch
        {
            TermUnit.Months => request.TermValue,
            TermUnit.Years => request.TermValue * 12,
            _ => -1
        };

        if (Enum.IsDefined(request.TermUnit) &&
            (numberOfPayments < MinPayments || numberOfPayments > MaxPayments))
        {
            errors.Add($"Number of payments must be between {MinPayments} and {MaxPayments}");
        }

        if (request.NominalAnnualRate is null && request.EffectiveAnnualRate is null)
        {
            errors.Add("At least one rate is required: NominalAnnualRate or EffectiveAnnualRate");
        }

        if (request.NominalAnnualRate is not null &&
            (request.NominalAnnualRate < MinRate || request.NominalAnnualRate > MaxRate))
        {
            errors.Add($"NominalAnnualRate must be between {MinRate} and {MaxRate}");
        }

        if (request.EffectiveAnnualRate is not null &&
            (request.EffectiveAnnualRate < MinRate || request.EffectiveAnnualRate > MaxRate))
        {
            errors.Add($"EffectiveAnnualRate must be between {MinRate} and {MaxRate}");
        }

        if (!Enum.IsDefined(request.AmortizationMethod))
        {
            errors.Add("AmortizationMethod is invalid");
        }

        if (string.IsNullOrWhiteSpace(request.Currency))
        {
            errors.Add("Currency is required");
        }

        return errors;
    }

    private static int GetNumberOfPayments(int termValue, TermUnit termUnit)
    {
        return termUnit switch
        {
            TermUnit.Months => termValue,
            TermUnit.Years => termValue * 12,
            _ => throw new ArgumentException("Unsupported term unit")
        };
    }

    private static (decimal nominalAnnualRate, decimal effectiveAnnualRate, decimal monthlyRate) ResolveRates(
        LoanSimulationRequest request)
    {
        if (request.NominalAnnualRate is not null && request.EffectiveAnnualRate is not null)
        {
            var nominalRate = request.NominalAnnualRate.Value;
            var monthlyRateFromNominal = nominalRate / 100m / 12m;
            var derivedEffective = ToEffectiveAnnualRate(monthlyRateFromNominal);
            var difference = Math.Abs(derivedEffective - request.EffectiveAnnualRate.Value);

            if (difference > EffectiveRateTolerance)
            {
                throw new ArgumentException(
                    $"NominalAnnualRate and EffectiveAnnualRate are inconsistent. Max difference allowed: {EffectiveRateTolerance}");
            }

            return (nominalRate, request.EffectiveAnnualRate.Value, monthlyRateFromNominal);
        }

        if (request.NominalAnnualRate is not null)
        {
            var nominalRate = request.NominalAnnualRate.Value;
            var monthlyRate = nominalRate / 100m / 12m;
            var effectiveRate = ToEffectiveAnnualRate(monthlyRate);
            return (nominalRate, effectiveRate, monthlyRate);
        }

        var inputEffectiveRate = request.EffectiveAnnualRate!.Value;
        var monthlyFromEffective = ToMonthlyRateFromEffectiveAnnual(inputEffectiveRate);
        var derivedNominal = monthlyFromEffective * 12m * 100m;
        return (derivedNominal, inputEffectiveRate, monthlyFromEffective);
    }

    private static List<AmortizationRow> BuildFrenchSchedule(decimal principal, decimal monthlyRate, int numberOfPayments)
    {
        var schedule = new List<AmortizationRow>(numberOfPayments);
        var balance = RoundCurrency(principal);
        var payment = monthlyRate == 0m
            ? RoundCurrency(principal / numberOfPayments)
            : RoundCurrency(principal * (monthlyRate * Pow(1m + monthlyRate, numberOfPayments)) /
                            (Pow(1m + monthlyRate, numberOfPayments) - 1m));

        for (var period = 1; period <= numberOfPayments; period++)
        {
            var interest = RoundCurrency(balance * monthlyRate);
            var principalPayment = RoundCurrency(payment - interest);
            var periodicPayment = payment;

            if (period == numberOfPayments)
            {
                principalPayment = balance;
                periodicPayment = RoundCurrency(principalPayment + interest);
            }

            var remainingBalance = RoundCurrency(balance - principalPayment);
            if (remainingBalance < 0m)
            {
                periodicPayment = RoundCurrency(periodicPayment + remainingBalance);
                principalPayment = RoundCurrency(principalPayment + remainingBalance);
                remainingBalance = 0m;
            }

            schedule.Add(new AmortizationRow
            {
                Period = period,
                Payment = periodicPayment,
                InterestPayment = interest,
                PrincipalPayment = principalPayment,
                RemainingBalance = remainingBalance
            });

            balance = remainingBalance;
        }

        return schedule;
    }

    private static List<AmortizationRow> BuildGermanSchedule(decimal principal, decimal monthlyRate, int numberOfPayments)
    {
        var schedule = new List<AmortizationRow>(numberOfPayments);
        var balance = RoundCurrency(principal);
        var constantPrincipal = RoundCurrency(principal / numberOfPayments);

        for (var period = 1; period <= numberOfPayments; period++)
        {
            var interest = RoundCurrency(balance * monthlyRate);
            var principalPayment = period == numberOfPayments ? balance : constantPrincipal;
            var periodicPayment = RoundCurrency(principalPayment + interest);
            var remainingBalance = RoundCurrency(balance - principalPayment);
            if (remainingBalance < 0m)
            {
                remainingBalance = 0m;
            }

            schedule.Add(new AmortizationRow
            {
                Period = period,
                Payment = periodicPayment,
                InterestPayment = interest,
                PrincipalPayment = principalPayment,
                RemainingBalance = remainingBalance
            });

            balance = remainingBalance;
        }

        return schedule;
    }

    private static decimal ToEffectiveAnnualRate(decimal monthlyRate)
    {
        var annualFactor = Math.Pow((double)(1m + monthlyRate), 12d) - 1d;
        return (decimal)annualFactor * 100m;
    }

    private static decimal ToMonthlyRateFromEffectiveAnnual(decimal effectiveAnnualRate)
    {
        var monthlyFactor = Math.Pow((double)(1m + (effectiveAnnualRate / 100m)), 1d / 12d) - 1d;
        return (decimal)monthlyFactor;
    }

    private static decimal Pow(decimal value, int power)
    {
        return (decimal)Math.Pow((double)value, power);
    }

    private static decimal RoundCurrency(decimal value)
    {
        return decimal.Round(value, 2, MidpointRounding.AwayFromZero);
    }

    private static decimal RoundPercentage(decimal value)
    {
        return decimal.Round(value, 6, MidpointRounding.AwayFromZero);
    }
}
