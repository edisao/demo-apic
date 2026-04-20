using BankApi.Models;
using BankApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BankApi.Controllers;

/// <summary>
/// Controlador para simulaciones de credito.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class LoansController(ILoanSimulationService loanSimulationService) : ControllerBase
{
    private readonly ILoanSimulationService _loanSimulationService =
        loanSimulationService ?? throw new ArgumentNullException(nameof(loanSimulationService));

    /// <summary>
    /// Simula un credito con tabla de amortizacion y costo total.
    /// </summary>
    /// <param name="request">Parametros de la simulacion.</param>
    /// <returns>Estructura con datos del credito, tabla de amortizacion y costo total.</returns>
    /// <response code="200">Simulacion generada correctamente.</response>
    /// <response code="400">Los parametros de entrada son invalidos.</response>
    [HttpPost("simulate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult Simulate([FromBody] LoanSimulationRequest request)
    {
        try
        {
            var result = _loanSimulationService.Simulate(request);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            var errors = ex.Message
                .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            return BadRequest(new
            {
                message = "Invalid loan simulation request",
                errors
            });
        }
    }
}
