using BankApi.Models;

namespace BankApi.Services;

/// <summary>
/// Servicio para calcular simulaciones de credito.
/// </summary>
public interface ILoanSimulationService
{
    /// <summary>
    /// Ejecuta una simulacion de credito.
    /// </summary>
    /// <param name="request">Parametros de simulacion.</param>
    /// <returns>Resultado con resumen, tabla de amortizacion y costo total.</returns>
    LoanSimulationResponse Simulate(LoanSimulationRequest request);
}
