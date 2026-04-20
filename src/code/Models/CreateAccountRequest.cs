namespace BankApi.Models;

/// <summary>
/// Solicitud para crear una nueva cuenta bancaria.
/// </summary>
public class CreateAccountRequest
{
    /// <summary>
    /// Nombre del titular de la cuenta.
    /// </summary>
    public required string OwnerName { get; set; }

    /// <summary>
    /// Moneda de la cuenta (USD, EUR, etc.).
    /// </summary>
    public required string Currency { get; set; }
}