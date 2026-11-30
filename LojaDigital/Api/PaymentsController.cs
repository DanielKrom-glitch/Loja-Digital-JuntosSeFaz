using System.ComponentModel.DataAnnotations;
using LojaDigital.Dtos;
using LojaDigital.Services;
using Microsoft.AspNetCore.Mvc;

namespace LojaDigital.Api;

[ApiController]
[Route("api/payments")]
public class PaymentsController(PaymentService service, IConfiguration config) : ControllerBase
{
    /// <summary>Cria um pedido e a cobrança Pix no gateway.</summary>
    [HttpPost]
    [ProducesResponseType<PaymentResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PaymentResponse>> Create(CreatePaymentRequest request, CancellationToken ct)
    {
        var payment = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = payment.Id }, PaymentResponse.From(payment));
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
