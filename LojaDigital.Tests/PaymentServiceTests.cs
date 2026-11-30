using LojaDigital.Data;
using LojaDigital.Dtos;
using LojaDigital.Models;
using LojaDigital.Services;
using LojaDigital.Services.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LojaDigital.Tests;

/// <summary>Gateway falso: permite simular sucesso e falha sem chamar a API real.</summary>
internal class FakeGateway : IPaymentGateway
{
    public bool ShouldFail { get; set; }
    public string StatusToReturn { get; set; } = "pending";
    public int CreateCalls { get; private set; }
    public int ApproveCalls { get; private set; }
    public decimal? LastAmount { get; private set; }

    public Task<GatewayCharge> CreatePixChargeAsync(decimal amount, string reference, string description, CancellationToken ct = default)
    {
        CreateCalls++;
        LastAmount = amount;
        if (ShouldFail) throw new GatewayException("falha simulada");
        return Task.FromResult(new GatewayCharge("pix_test_123", StatusToReturn, "000201PIXTEST"));
    }

    public Task<GatewayCharge> ApprovePixChargeAsync(string chargeId, CancellationToken ct = default)
    {
        ApproveCalls++;
        if (ShouldFail) throw new GatewayException("falha simulada");
        return Task.FromResult(new GatewayCharge(chargeId, "approved", null));
    }
}

public class PaymentServiceTests
{
    private const int ProductId = 100;
    private const decimal ProductPrice = 49.90m;

    private static (PaymentService Service, AppDbContext Db, FakeGateway Gateway) Setup()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);
        db.Products.Add(new Product { Id = ProductId, Name = "Produto de teste", Description = "desc", Price = ProductPrice });
        db.SaveChanges();

        var gateway = new FakeGateway();
        var service = new PaymentService(db, gateway, NullLogger<PaymentService>.Instance);
        return (service, db, gateway);
    }

    private static CreatePaymentRequest Request(string email = "Cliente@Exemplo.com") => new()
    {
        ProductId = ProductId,
        CustomerName = "Cliente Teste",
        CustomerEmail = email
    };

    [Fact]
    public async Task CreateAsync_SavesPendingPayment_UsingPriceFromDatabase()
    {
        var (service, db, gateway) = Setup();

        var payment = await service.CreateAsync(Request(), CancellationToken.None);

        var saved = await db.Payments.AsNoTracking().SingleAsync();
        Assert.Equal(payment.Id, saved.Id);
        Assert.Equal(ProductPrice, saved.Amount);
        Assert.Equal(ProductPrice, gateway.LastAmount);
        Assert.Equal(PaymentStatus.Pending, saved.Status);
        Assert.Equal("pix_test_123", saved.GatewayChargeId);
        Assert.Equal("000201PIXTEST", saved.PixCode);
        Assert.Equal("cliente@exemplo.com", saved.CustomerEmail); // e-mail normalizado
    }

    [Fact]
    public async Task CreateAsync_UnknownProduct_ThrowsNotFound_AndDoesNotCallGateway()
    {
        var (service, db, gateway) = Setup();
        var request = Request();
        request.ProductId = 999;

        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(request, CancellationToken.None));

        Assert.Equal(0, gateway.CreateCalls);
        Assert.Empty(await db.Payments.ToListAsync());
    }

    [Fact]
    public async Task CreateAsync_WhenGatewayFails_MarksPaymentAsFailed_AndRethrows()
    {
        var (service, db, gateway) = Setup();
        gateway.ShouldFail = true;

        await Assert.ThrowsAsync<GatewayException>(() => service.CreateAsync(Request(), CancellationToken.None));

        var saved = await db.Payments.AsNoTracking().SingleAsync();
        Assert.Equal(PaymentStatus.Failed, saved.Status);
        Assert.False(string.IsNullOrEmpty(saved.FailureReason));
    }

    [Fact]
    public async Task HandleWebhook_Approved_MarksPaymentAsPaid()
    {
        var (service, db, _) = Setup();
        await service.CreateAsync(Request(), CancellationToken.None);

        var handled = await service.HandleWebhookAsync("pix_test_123", "approved", CancellationToken.None);

        Assert.True(handled);
        var saved = await db.Payments.AsNoTracking().SingleAsync();
        Assert.Equal(PaymentStatus.Paid, saved.Status);
        Assert.NotNull(saved.PaidAt);
    }

    [Fact]
    public async Task HandleWebhook_RepeatedEvent_IsIdempotent()
    {
        var (service, db, _) = Setup();
        await service.CreateAsync(Request(), CancellationToken.None);

        await service.HandleWebhookAsync("pix_test_123", "approved", CancellationToken.None);
        var firstPaidAt = (await db.Payments.AsNoTracking().SingleAsync()).PaidAt;

        await Task.Delay(20);
        await service.HandleWebhookAsync("pix_test_123", "approved", CancellationToken.None);

        var saved = await db.Payments.AsNoTracking().SingleAsync();
        Assert.Equal(PaymentStatus.Paid, saved.Status);
        Assert.Equal(firstPaidAt, saved.PaidAt); // data de pagamento não muda
    }

    [Fact]
    public async Task HandleWebhook_AfterPaid_DoesNotRegressStatus()
    {
        var (service, db, _) = Setup();
        await service.CreateAsync(Request(), CancellationToken.None);
        await service.HandleWebhookAsync("pix_test_123", "approved", CancellationToken.None);

        await service.HandleWebhookAsync("pix_test_123", "failed", CancellationToken.None);

        var saved = await db.Payments.AsNoTracking().SingleAsync();
        Assert.Equal(PaymentStatus.Paid, saved.Status);
    }

    [Fact]
    public async Task HandleWebhook_UnknownCharge_ReturnsFalse()
    {
        var (service, _, _) = Setup();

        var handled = await service.HandleWebhookAsync("nao_existe", "approved", CancellationToken.None);

        Assert.False(handled);
    }

    [Fact]
    public async Task SimulateApproval_CallsGateway_AndMarksPaymentAsPaid()
    {
        var (service, db, gateway) = Setup();
        var payment = await service.CreateAsync(Request(), CancellationToken.None);

        var result = await service.SimulateApprovalAsync(payment.Id, CancellationToken.None);

        Assert.Equal(1, gateway.ApproveCalls);
        Assert.Equal(PaymentStatus.Paid, result.Status);
        Assert.Equal(PaymentStatus.Paid, (await db.Payments.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task GetAsync_UnknownId_ThrowsNotFound()
    {
        var (service, _, _) = Setup();

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task ListByEmail_IsCaseInsensitive()
    {
        var (service, _, _) = Setup();
        await service.CreateAsync(Request("Cliente@Exemplo.com"), CancellationToken.None);
        await service.CreateAsync(Request("cliente@exemplo.com"), CancellationToken.None);
        await service.CreateAsync(Request("outro@exemplo.com"), CancellationToken.None);

        var list = await service.ListByEmailAsync("CLIENTE@EXEMPLO.COM", CancellationToken.None);

        Assert.Equal(2, list.Count);
    }
}
