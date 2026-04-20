namespace BankApi.Models;

/// <summary>
/// Respuesta de una simulacion de credito.
/// </summary>
public class LoanSimulationResponse
{
    /// <summary>
    /// Datos generales del credito simulado.
    /// </summary>
    public required CreditData CreditData { get; set; }

    /// <summary>
    /// Tabla de amortizacion del credito.
    /// </summary>
    public required List<AmortizationRow> AmortizationTable { get; set; }

    /// <summary>
    /// Costo total del credito.
    /// </summary>
    public required TotalCostData TotalCost { get; set; }
}

/// <summary>
/// Datos generales del credito para el resumen.
/// </summary>
public class CreditData
{
    /// <summary>
    /// Monto principal del credito.
    /// </summary>
    public decimal PrincipalAmount { get; set; }

    /// <summary>
    /// Plazo original informado.
    /// </summary>
    public int TermValue { get; set; }

    /// <summary>
    /// Unidad del plazo original informado.
    /// </summary>
    public string TermUnit { get; set; } = string.Empty;

    /// <summary>
    /// Cantidad de pagos mensuales.
    /// </summary>
    public int NumberOfPayments { get; set; }

    /// <summary>
    /// Tasa nominal anual en porcentaje.
    /// </summary>
    public decimal NominalAnnualRate { get; set; }

    /// <summary>
    /// Tasa efectiva anual en porcentaje.
    /// </summary>
    public decimal EffectiveAnnualRate { get; set; }

    /// <summary>
    /// Tasa mensual en porcentaje.
    /// </summary>
    public decimal MonthlyRate { get; set; }

    /// <summary>
    /// Metodo de amortizacion utilizado.
    /// </summary>
    public string AmortizationMethod { get; set; } = string.Empty;

    /// <summary>
    /// Moneda del credito.
    /// </summary>
    public string Currency { get; set; } = string.Empty;

    /// <summary>
    /// Fecha UTC de la simulacion.
    /// </summary>
    public DateTime SimulationDateUtc { get; set; }
}

/// <summary>
/// Fila de la tabla de amortizacion.
/// </summary>
public class AmortizationRow
{
    /// <summary>
    /// Numero de periodo.
    /// </summary>
    public int Period { get; set; }

    /// <summary>
    /// Cuota total del periodo.
    /// </summary>
    public decimal Payment { get; set; }

    /// <summary>
    /// Interes pagado en el periodo.
    /// </summary>
    public decimal InterestPayment { get; set; }

    /// <summary>
    /// Capital amortizado en el periodo.
    /// </summary>
    public decimal PrincipalPayment { get; set; }

    /// <summary>
    /// Saldo restante despues del pago.
    /// </summary>
    public decimal RemainingBalance { get; set; }
}

/// <summary>
/// Resumen de costo total del credito.
/// </summary>
public class TotalCostData
{
    /// <summary>
    /// Suma total de intereses pagados.
    /// </summary>
    public decimal TotalInterest { get; set; }

    /// <summary>
    /// Pago total del credito (capital + intereses).
    /// </summary>
    public decimal TotalPayment { get; set; }
}
