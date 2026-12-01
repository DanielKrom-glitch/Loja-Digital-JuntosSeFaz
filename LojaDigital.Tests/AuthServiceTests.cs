using LojaDigital.Data;
using LojaDigital.Dtos;
using LojaDigital.Models;
using LojaDigital.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LojaDigital.Tests;

public class AuthServiceTests
{
    private static (AuthService Service, AppDbContext Db) Setup()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        return (new AuthService(db, new PasswordHasher<User>()), db);
    }

    private static RegisterRequest Reg(string email = "Ana@Exemplo.com", string password = "senha-segura-1")
        => new() { Name = "Ana Teste", Email = email, Password = password };

    [Fact]
    public async Task Register_StoresHashedPassword_AndNormalizedEmail()
    {
        var (service, db) = Setup();

        await service.RegisterAsync(Reg(), CancellationToken.None);

        var saved = await db.Users.AsNoTracking().SingleAsync();
        Assert.Equal("ana@exemplo.com", saved.Email);
        Assert.NotEqual("senha-segura-1", saved.PasswordHash);
        Assert.DoesNotContain("senha-segura-1", saved.PasswordHash);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ThrowsConflict_CaseInsensitive()
    {
        var (service, _) = Setup();
        await service.RegisterAsync(Reg("ana@exemplo.com"), CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.RegisterAsync(Reg("ANA@EXEMPLO.COM"), CancellationToken.None));
    }

    [Fact]
    public async Task Validate_CorrectCredentials_ReturnsUser_EvenWithDifferentEmailCase()
    {
        var (service, _) = Setup();
        await service.RegisterAsync(Reg(), CancellationToken.None);

        var user = await service.ValidateAsync("ANA@exemplo.com", "senha-segura-1", CancellationToken.None);

        Assert.NotNull(user);
    }

    [Fact]
    public async Task Validate_WrongPassword_ReturnsNull()
    {
        var (service, _) = Setup();
        await service.RegisterAsync(Reg(), CancellationToken.None);

        Assert.Null(await service.ValidateAsync("ana@exemplo.com", "errada", CancellationToken.None));
    }

    [Fact]
    public async Task Validate_UnknownEmail_ReturnsNull()
    {
        var (service, _) = Setup();

        Assert.Null(await service.ValidateAsync("ninguem@exemplo.com", "qualquer", CancellationToken.None));
    }
}
