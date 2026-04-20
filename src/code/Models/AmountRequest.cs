namespace BankApi.Models;

/// <summary>
/// Solicitud con un monto para operaciones de depósito o retiro.
/// </summary>
public class AmountRequest
{
    /// <summary>
    /// Monto de la operación (debe ser mayor a cero).
    /// </summary>
    public decimal Amount { get; set; }
}