using LojaDigital.Data;
using LojaDigital.Dtos;
using LojaDigital.Models;
using LojaDigital.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LojaDigital.Tests;

public class IdempotencyTests
{
    private const int ProductId = 100;

    private static (PaymentService Service, AppDbContext Db, FakeGateway Gateway) Setup()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);
        db.Products.Add(new Product { Id = ProductId, Name = "Produto de teste", Description = "desc", Price = 49.90m });
        db.SaveChanges();

        var gateway = new FakeGateway();
        return (new PaymentService(db, gateway, NullLogger<PaymentService>.Instance), db, gateway);
    }

    private static CreatePaymentRequest Request(string email = "cliente@exemplo.com") => new()
    {
        ProductId = ProductId,
        CustomerName = "Cliente Teste",
        CustomerEmail = email
    };

    [Fact]
    public async Task SameKey_ReturnsExistingPayment_AndDoesNotCallGatewayAgain()
    {
        var (service, db, gateway) = Setup();

        var first = await service.CreateAsync(Request(), "key-1", CancellationToken.None);
        var second = await service.CreateAsync(Request(), "key-1", CancellationToken.None);

        Assert.True(first.Created);
        Assert.False(second.Created);
        Assert.Equal(first.Payment.Id, second.Payment.Id);
        Assert.Equal(1, gateway.CreateCalls);
        Assert.Equal(1, await db.Payments.CountAsync());
    }

    [Fact]
    public async Task SameKey_WithDifferentData_ThrowsConflict()
    {
        var (service, _, gateway) = Setup();
        await service.CreateAsync(Request("cliente@exemplo.com"), "key-1", CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(Request("outro@exemplo.com"), "key-1", CancellationToken.None));

        Assert.Equal(1, gateway.CreateCalls);
    }

    [Fact]
    public async Task DifferentKeys_CreateDistinctPayments()
    {
        var (service, db, gateway) = Setup();

        var first = await service.CreateAsync(Request(), "key-1", CancellationToken.None);
        var second = await service.CreateAsync(Request(), "key-2", CancellationToken.None);

        Assert.NotEqual(first.Payment.Id, second.Payment.Id);
        Assert.Equal(2, gateway.CreateCalls);
        Assert.Equal(2, await db.Payments.CountAsync());
    }

    [Fact]
    public async Task WithoutKey_EveryCallCreatesANewPayment()
    {
        var (service, db, gateway) = Setup();

        await service.CreateAsync(Request(), null, CancellationToken.None);
        await service.CreateAsync(Request(), null, CancellationToken.None);

        Assert.Equal(2, gateway.CreateCalls);
        Assert.Equal(2, await db.Payments.CountAsync());
    }
}
