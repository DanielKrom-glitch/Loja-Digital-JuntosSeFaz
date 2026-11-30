using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using LojaDigital.Services;
using LojaDigital.Services.Payments;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LojaDigital.Api;

public class WebhookPayload
{
    // TODO: ajustar ao formato real do webhook do Juntos Se Faz, quando confirmado na documentação.
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("status")] public string? Status { get; set; }
}

[ApiController]
[Route("api/webhooks")]
public class WebhooksController(PaymentService service, IOptions<JuntosSeFazOptions> options) : ControllerBase
{
    [HttpPost("juntosefaz")]
    public async Task<IActionResult> Receive(
        [FromBody] WebhookPayload payload,
        [FromHeader(Name = "X-Webhook-Secret")] string? secret,
        CancellationToken ct)
    {
        var expected = options.Value.WebhookSecret;

        // Seguro por padrão: sem segredo configurado, o webhook fica desligado.
        if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(secret) ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(secret)))
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(payload.Id) || string.IsNullOrWhiteSpace(payload.Status))
            return BadRequest(new ProblemDetails { Title = "Payload inválido" });

        await service.HandleWebhookAsync(payload.Id, payload.Status, ct);
        return Ok(); // sempre 200 para o gateway não reenviar indefinidamente
    }
}
