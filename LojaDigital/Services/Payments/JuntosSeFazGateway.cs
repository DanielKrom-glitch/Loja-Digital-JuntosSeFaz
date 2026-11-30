using System.Text.Json;
using System.Text.Json.Serialization;

namespace LojaDigital.Services.Payments;

public class JuntosSeFazOptions
{
    public const string Section = "JuntosSeFaz";

    // A barra final é importante para o HttpClient combinar com caminhos relativos.
    public string BaseUrl { get; set; } = "https://www.juntosefaz.com.br/gateway/api/v1/";
    public string Token { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
}

public class JuntosSeFazGateway(HttpClient http, ILogger<JuntosSeFazGateway> logger) : IPaymentGateway
{
    public Task<GatewayCharge> CreatePixChargeAsync(decimal amount, string reference, string description, CancellationToken ct = default)
    {
        // TODO: confirmar na documentação se "amount" é em reais ou centavos.
        var body = new { amount, currency = "BRL", reference, description };
        return PostAsync("pix", body, ct);
    }

    public Task<GatewayCharge> ApprovePixChargeAsync(string chargeId, CancellationToken ct = default)
        => PostAsync($"pix/{Uri.EscapeDataString(chargeId)}/approve", null, ct);

    private async Task<GatewayCharge> PostAsync(string path, object? body, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = body is null ? null : JsonContent.Create(body)
            };

            using var response = await http.SendAsync(request, ct);
            var content = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Gateway retornou {Status} em {Path}: {Body}", (int)response.StatusCode, path, content);
                throw new GatewayException($"O gateway recusou a operação (HTTP {(int)response.StatusCode}).");
            }

            // TODO: confira no Postman o formato real da resposta e ajuste ChargeDto se vier envelopada (ex.: { "data": {...} }).
            var dto = JsonSerializer.Deserialize<ChargeDto>(content)
                      ?? throw new GatewayException("Resposta vazia do gateway.");

            if (dto.Id.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
                throw new GatewayException("Resposta do gateway sem identificador da cobrança.");

            return new GatewayCharge(dto.Id.ToString(), dto.Status ?? "pending", dto.PixCode);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Falha de comunicação com o gateway");
            throw new GatewayException("Não foi possível se comunicar com o gateway de pagamento.", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Timeout ao chamar o gateway");
            throw new GatewayException("O gateway de pagamento demorou demais para responder.", ex);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Resposta inválida do gateway");
            throw new GatewayException("Resposta inválida do gateway de pagamento.", ex);
        }
    }

    private sealed class ChargeDto
    {
        [JsonPropertyName("id")] public JsonElement Id { get; set; }
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("pix_code")] public string? PixCode { get; set; }
    }
}
