using BankApi.Models.Enums;

namespace BankApi.Models;

/// <summary>
/// Solicitud para simular un credito.
/// </summary>
public class LoanSimulationRequest
{
    /// <summary>
    /// Monto principal del credito.
    /// </summary>
    public decimal PrincipalAmount { get; set; }

    /// <summary>
    /// Valor numerico del plazo.
    /// </summary>
    public int TermValue { get; set; }

    /// <summary>
    /// Unidad del plazo (meses o anos).
    /// </summary>
    public TermUnit TermUnit { get; set; }

    /// <summary>
    /// Tasa nominal anual en porcentaje.
    /// </summary>
    public decimal? NominalAnnualRate { get; set; }

    /// <summary>
    /// Tasa efectiva anual en porcentaje.
    /// </summary>
    public decimal? EffectiveAnnualRate { get; set; }

    /// <summary>
    /// Metodo de amortizacion para la simulacion.
    /// </summary>
    public AmortizationMethod AmortizationMethod { get; set; }

    /// <summary>
    /// Codigo de moneda del credito.
    /// </summary>
    public string Currency { get; set; } = "USD";
}
