namespace BankApi.Models;

/// <summary>
/// Solicitud para realizar una transferencia entre cuentas.
/// </summary>
public class TransferRequest
{
    /// <summary>
    /// ID de la cuenta origen.
    /// </summary>
    public Guid FromAccountId { get; set; }

    /// <summary>
    /// ID de la cuenta destino.
    /// </summary>
    public Guid ToAccountId { get; set; }

    /// <summary>
    /// Monto a transferir (debe ser mayor a cero).
    /// </summary>
    public decimal Amount { get; set; }
}