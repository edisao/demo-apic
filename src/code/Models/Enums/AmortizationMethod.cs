namespace BankApi.Models.Enums;

/// <summary>
/// Metodo de amortizacion para simulaciones de credito.
/// </summary>
public enum AmortizationMethod
{
    /// <summary>
    /// Metodo frances (cuota fija).
    /// </summary>
    French = 1,

    /// <summary>
    /// Metodo aleman (amortizacion de capital constante).
    /// </summary>
    German = 2
}
