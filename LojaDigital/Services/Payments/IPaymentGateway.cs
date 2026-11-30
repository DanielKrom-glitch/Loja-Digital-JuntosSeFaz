namespace LojaDigital.Services.Payments;

public record GatewayCharge(string Id, string Status, string? PixCode);

public class GatewayException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Abstração do gateway de pagamento. Trocar de gateway (ex.: Pagsmile)
/// significa apenas criar outra implementação desta interface.
/// </summary>
public interface IPaymentGateway
{
    Task<GatewayCharge> CreatePixChargeAsync(decimal amount, string reference, string description, CancellationToken ct = default);

    /// <summary>Somente sandbox: simula a aprovação de uma cobrança.</summary>
    Task<GatewayCharge> ApprovePixChargeAsync(string chargeId, CancellationToken ct = default);
}
