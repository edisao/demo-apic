using BankApi.Models;

namespace BankApi.Repositories;

/// <summary>
/// Interfaz para el repositorio de cuentas bancarias.
/// </summary>
public interface IAccountRepository
{
    /// <summary>
    /// Obtiene todas las cuentas.
    /// </summary>
    Task<List<Account>> GetAllAsync();

    /// <summary>
    /// Obtiene una cuenta por su ID.
    /// </summary>
    /// <param name="id">ID de la cuenta.</param>
    /// <returns>La cuenta encontrada o null.</returns>
    Task<Account?> GetByIdAsync(Guid id);

    /// <summary>
    /// Crea una nueva cuenta.
    /// </summary>
    /// <param name="account">Cuenta a crear.</param>
    /// <returns>La cuenta creada.</returns>
    Task<Account> CreateAsync(Account account);

    /// <summary>
    /// Actualiza una cuenta existente.
    /// </summary>
    /// <param name="id">ID de la cuenta a actualizar.</param>
    /// <param name="account">Cuenta con los datos actualizados.</param>
    /// <returns>La cuenta actualizada o null si no existe.</returns>
    Task<Account?> UpdateAsync(Guid id, Account account);

    /// <summary>
    /// Guarda los cambios en el repositorio.
    /// </summary>
    Task SaveChangesAsync();
}