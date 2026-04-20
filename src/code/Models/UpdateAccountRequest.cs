namespace BankApi.Models;

/// <summary>
/// Solicitud para actualizar datos de una cuenta existente.
/// </summary>
public class UpdateAccountRequest
{
    /// <summary>
    /// Nuevo nombre del titular (opcional).
    /// </summary>
    public string? OwnerName { get; set; }

    /// <summary>
    /// Nuevo estado decuenta (opcional).
    /// </summary>
    public string? Status { get; set; }
}