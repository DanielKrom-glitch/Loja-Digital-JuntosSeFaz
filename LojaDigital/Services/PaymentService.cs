using LojaDigital.Data;
using LojaDigital.Dtos;
using LojaDigital.Models;
using LojaDigital.Services.Payments;
using Microsoft.EntityFrameworkCore;

namespace LojaDigital.Services;

public class NotFoundException(string message) : Exception(message);

public class PaymentService(AppDbContext db, IPaymentGateway gateway, ILogger<PaymentService> logger)
{
    public async Task<Payment> CreateAsync(CreatePaymentRequest request, CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == request.ProductId, ct)
                      ?? throw new NotFoundException("Produto não encontrado.");

        var payment = new Payment
        {
            ProductId = product.Id,
            Product = product,
            CustomerName = request.CustomerName.Trim(),
            CustomerEmail = request.CustomerEmail.Trim().ToLowerInvariant(),
            Amount = product.Price // o preço vem do banco, nunca do cliente
        };

        // Persiste antes de chamar o gateway: se algo falhar, há rastro do pedido.
        db.Payments.Add(payment);
        await db.SaveChangesAsync(ct);

        try
        {
            var charge = await gateway.CreatePixChargeAsync(
                payment.Amount, payment.Id.ToString(), $"Compra: {product.Name}", ct);

            payment.GatewayChargeId = charge.Id;
            payment.PixCode = charge.PixCode;
            ApplyStatus(payment, MapStatus(charge.Status));
        }
        catch (GatewayException)
        {
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = "Falha ao criar a cobrança no gateway.";
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        await db.SaveChangesAsync(ct);
        return payment;
    }

    public async Task<Payment> GetAsync(Guid id, CancellationToken ct)
        => await db.Payments.Include(p => p.Product).FirstOrDefaultAsync(p => p.Id == id, ct)
           ?? throw new NotFoundException("Pagamento não encontrado.");

    public async Task<List<Payment>> ListByEmailAsync(string email, CancellationToken ct)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return await db.Payments.AsNoTracking()
            .Include(p => p.Product)
            .Where(p => p.CustomerEmail == normalized)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(ct);
    }

    /// <summary>Sandbox: aprova a cobrança no gateway e atualiza o pedido.</summary>
    public async Task<Payment> SimulateApprovalAsync(Guid id, CancellationToken ct)
    {
        var payment = await GetAsync(id, ct);

        if (string.IsNullOrEmpty(payment.GatewayChargeId))
            throw new GatewayException("Este pagamento não possui cobrança no gateway.");

        await gateway.ApprovePixChargeAsync(payment.GatewayChargeId, ct);
        ApplyStatus(payment, PaymentStatus.Paid);
        await db.SaveChangesAsync(ct);
        return payment;
    }

    /// <summary>Chamado pelo webhook. Idempotente: eventos repetidos não alteram um pedido já finalizado.</summary>
    public async Task<bool> HandleWebhookAsync(string chargeId, string status, CancellationToken ct)
    {
        var payment = await db.Payments.Include(p => p.Product)
            .FirstOrDefaultAsync(p => p.GatewayChargeId == chargeId, ct);

        if (payment is null)
        {
            logger.LogWarning("Webhook para cobrança desconhecida {ChargeId}", chargeId);
            return false;
        }

        if (ApplyStatus(payment, MapStatus(status)))
            await db.SaveChangesAsync(ct);

        return true;
    }

    private static bool ApplyStatus(Payment payment, PaymentStatus newStatus)
    {
        // Só sai de Pending; evita regressões e duplicidade.
        if (payment.Status != PaymentStatus.Pending || newStatus == PaymentStatus.Pending)
            return false;

        payment.Status = newStatus;
        if (newStatus == PaymentStatus.Paid) payment.PaidAt = DateTime.UtcNow;
        return true;
    }

    // TODO: ajustar aos valores reais de status do Juntos Se Faz.
    private static PaymentStatus MapStatus(string status) => status.ToLowerInvariant() switch
    {
        "approved" or "paid" or "completed" or "succeeded" => PaymentStatus.Paid,
        "rejected" or "failed" or "cancelled" or "canceled" or "expired" or "refused" => PaymentStatus.Failed,
        _ => PaymentStatus.Pending
    };
}
