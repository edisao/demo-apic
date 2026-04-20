using Microsoft.AspNetCore.Mvc;
using BankApi.Models;
using BankApi.Repositories;

namespace BankApi.Controllers
{
    /// <summary>
    /// Controlador para gestionar cuentas bancarias.
    /// </summary>
    [ApiController]
    [Route("api/v1/[controller]")]
    public class AccountsController : ControllerBase
    {
        private readonly IAccountRepository _repository;

        public AccountsController(IAccountRepository repository)
        {
            _repository = repository;
        }

        /// <summary>
        /// Obtiene todas las cuentas bancarias registradas.
        /// </summary>
        /// <returns>Lista de todas las cuentas.</returns>
        /// <response code="200"> Retorna la lista de cuentas.</response>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var accounts = await _repository.GetAllAsync();
            return Ok(accounts);
        }

        /// <summary>
        /// Obtiene una cuenta bancaria por su ID.
        /// </summary>
        /// <param name="id">ID de la cuenta a buscar.</param>
        /// <returns>La cuenta encontrada.</returns>
        /// <response code="200"> Retorna la cuenta solicitada.</response>
        /// <response code="404"> Si la cuenta no existe.</response>
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(Guid id)
        {
            var account = await _repository.GetByIdAsync(id);

            if (account == null)
                return NotFound(new { message = "Account not found" });

            return Ok(account);
        }

        /// <summary>
        /// Crea una nueva cuenta bancaria.
        /// </summary>
        /// <param name="request">Datos de la cuenta a crear.</param>
        /// <returns>La cuenta creada.</returns>
        /// <response code="201"> Cuenta creada exitosamente.</response>
        /// <response code="400"> Si los datos son inválidos.</response>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create([FromBody] CreateAccountRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.OwnerName) ||
                string.IsNullOrWhiteSpace(request.Currency))
            {
                return BadRequest(new { message = "Invalid data" });
            }

            var account = new Account
            {
                Id = Guid.NewGuid(),
                AccountNumber = new Random().Next(100000, 999999).ToString(),
                OwnerName = request.OwnerName,
                Currency = request.Currency,
                Balance = 0,
                Status = "Active",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = null
            };

            var created = await _repository.CreateAsync(account);

            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        /// <summary>
        /// Actualiza los datos de una cuenta bancaria existente.
        /// </summary>
        /// <param name="id">ID de la cuenta a actualizar.</param>
        /// <param name="request">Datos a actualizar.</param>
        /// <returns>La cuenta actualizada.</returns>
        /// <response code="200"> Cuenta actualizada exitosamente.</response>
        /// <response code="404"> Si la cuenta no existe.</response>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAccountRequest request)
        {
            var account = await _repository.GetByIdAsync(id);

            if (account == null)
                return NotFound(new { message = "Account not found" });

            account.OwnerName = request.OwnerName ?? account.OwnerName;
            account.Status = request.Status ?? account.Status;

            var updated = await _repository.UpdateAsync(id, account);

            return Ok(updated);
        }

        /// <summary>
        /// Realiza un depósito en una cuenta bancaria.
        /// </summary>
        /// <param name="id">ID de la cuenta destino.</param>
        /// <param name="request">Monto a depositar.</param>
        /// <returns>Mensaje deconfirmación y nuevo saldo.</returns>
        /// <response code="200"> Depósito realizado exitosamente.</response>
        /// <response code="400"> Si el monto es inválido.</response>
        /// <response code="404"> Si la cuenta no existe.</response>
        [HttpPost("{id}/deposit")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Deposit(Guid id, [FromBody] AmountRequest request)
        {
            var account = await _repository.GetByIdAsync(id);

            if (account == null)
                return NotFound(new { message = "Account not found" });

            if (request.Amount <= 0)
                return BadRequest(new { message = "Amount must be greater than zero" });

            account.Balance += request.Amount;
            await _repository.UpdateAsync(id, account);

            return Ok(new
            {
                message = "Deposit successful",
                balance = account.Balance
            });
        }

        /// <summary>
        /// Realiza un retiro de una cuenta bancaria.
        /// </summary>
        /// <param name="id">ID de la cuenta origen.</param>
        /// <param name="request">Monto a retirar.</param>
        /// <returns>Mensaje de confirmación y nuevo saldo.</returns>
        /// <response code="200"> Retiro realizado exitosamente.</response>
        /// <response code="400"> Si el monto es inválido o saldo insuficiente.</response>
        /// <response code="404"> Si la cuenta no existe.</response>
        [HttpPost("{id}/withdraw")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Withdraw(Guid id, [FromBody] AmountRequest request)
        {
            var account = await _repository.GetByIdAsync(id);

            if (account == null)
                return NotFound(new { message = "Account not found" });

            if (request.Amount <= 0)
                return BadRequest(new { message = "Amount must be greater than zero" });

            if (account.Balance < request.Amount)
                return BadRequest(new { message = "Insufficient balance" });

            account.Balance -= request.Amount;
            await _repository.UpdateAsync(id, account);

            return Ok(new
            {
                message = "Withdraw successful",
                balance = account.Balance
            });
        }

        /// <summary>
        /// Realiza una transferencia entre dos cuentas bancarias.
        /// </summary>
        /// <param name="request">Datos de la transferencia (cuentas origen/destino y monto).</param>
        /// <returns>Mensaje de confirmación y saldos actualizados.</returns>
        /// <response code="200"> Transferencia realizada exitosamente.</response>
        /// <response code="400"> Si el monto es inválido o saldo insuficiente.</response>
        /// <response code="404"> Si alguna de las cuentas no existe.</response>
        [HttpPost("transfer")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Transfer([FromBody] TransferRequest request)
        {
            var from = await _repository.GetByIdAsync(request.FromAccountId);
            var to = await _repository.GetByIdAsync(request.ToAccountId);

            if (from == null || to == null)
                return NotFound(new { message = "One or both accounts not found" });

            if (request.Amount <= 0)
                return BadRequest(new { message = "Amount must be greater than zero" });

            if (from.Balance < request.Amount)
                return BadRequest(new { message = "Insufficient balance" });

            from.Balance -= request.Amount;
            to.Balance += request.Amount;

            await _repository.UpdateAsync(request.FromAccountId, from);
            await _repository.UpdateAsync(request.ToAccountId, to);

            return Ok(new
            {
                message = "Transfer successful",
                fromBalance = from.Balance,
                toBalance = to.Balance
            });
        }
    }
}