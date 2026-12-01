using System.ComponentModel.DataAnnotations;
using LojaDigital.Dtos;
using LojaDigital.Services;
using Microsoft.AspNetCore.Mvc;

namespace LojaDigital.Api;

[ApiController]
[Route("api/payments")]
public class PaymentsController(PaymentService service, IConfiguration config) : ControllerBase
{
    /// <summary>
    /// Cria um pedido e a cobrança Pix no gateway.
    /// Envie o header Idempotency-Key (até 64 caracteres) para que reenvios da mesma tentativa
    /// devolvam o pagamento já criado (200) em vez de gerar uma nova cobrança (201).
    /// </summary>
    [HttpPost]
    [ProducesResponseType<PaymentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<PaymentResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentResponse>> Create(
        CreatePaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        if (idempotencyKey is { Length: > 64 })
            return BadRequest(new ProblemDetails
            {
                Title = "Idempotency-Key inválida",
                Detail = "A chave deve ter no máximo 64 caracteres."
            });

        var (payment, created) = await service.CreateAsync(request, idempotencyKey, ct);
        var body = PaymentResponse.From(payment);

        return created
            ? CreatedAtAction(nameof(Get), new { id = payment.Id }, body)
            : Ok(body);
    }

    /// <summary>Consulta um pagamento (usado para exibir o status).</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PaymentResponse>> Get(Guid id, CancellationToken ct)
        => Ok(PaymentResponse.From(await service.GetAsync(id, ct)));

    /// <summary>Histórico de transações de um e-mail.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PaymentResponse>>> List(
        [FromQuery, Required, EmailAddress] string email, CancellationToken ct)
    {
        var items = await service.ListByEmailAsync(email, ct);
        return Ok(items.Select(PaymentResponse.From));
    }

    /// <summary>Somente sandbox: simula o pagamento do Pix.</summary>
    [HttpPost("{id:guid}/simulate-approval")]
    public async Task<ActionResult<PaymentResponse>> SimulateApproval(Guid id, CancellationToken ct)
    {
        if (!config.GetValue<bool>("Payments:AllowSimulation"))
            return NotFound();

        return Ok(PaymentResponse.From(await service.SimulateApprovalAsync(id, ct)));
    }
}
