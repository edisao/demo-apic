namespace BankApi.Models;

/// <summary>
/// Modelo que representa una cuenta bancaria.
/// </summary>
public class Account
{
    /// <summary>
    /// Identificador único de la cuenta.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Número de cuenta bancaria.
    /// </summary>
    public required string AccountNumber { get; set; }

    /// <summary>
    /// Nombre del titular de la cuenta.
    /// </summary>
    public required string OwnerName { get; set; }

    /// <summary>
    /// Saldo actual de la cuenta.
    /// </summary>
    public decimal Balance { get; set; }

    /// <summary>
    /// Moneda de la cuenta (USD, EUR, etc.).
    /// </summary>
    public required string Currency { get; set; }

    /// <summary>
    /// Estado de la cuenta (Active, Inactive, Suspended).
    /// </summary>
    public required string Status { get; set; }

    /// <summary>
    /// Fecha de creación de la cuenta.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Fecha de última actualización de la cuenta.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }
}