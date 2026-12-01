using LojaDigital.Data;
using LojaDigital.Dtos;
using LojaDigital.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LojaDigital.Services;

public class AuthService(AppDbContext db, IPasswordHasher<User> hasher)
{
    public async Task<User> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var email = Normalize(request.Email);

        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("Já existe uma conta com este e-mail.");

        var user = new User { Name = request.Name.Trim(), Email = email };
        user.PasswordHash = hasher.HashPassword(user, request.Password); // PBKDF2 com salt, nunca a senha em texto

        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Corrida: outro cadastro com o mesmo e-mail foi gravado primeiro (índice único).
            if (await db.Users.AnyAsync(u => u.Email == email, ct))
                throw new ConflictException("Já existe uma conta com este e-mail.");
            throw;
        }

        return user;
    }

    /// <summary>Retorna o usuário se as credenciais estiverem corretas; caso contrário, null.</summary>
    public async Task<User?> ValidateAsync(string email, string password, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == Normalize(email), ct);

        if (user is null)
        {
            // Gasta o mesmo tempo de um hash real para não revelar se o e-mail existe.
            hasher.HashPassword(new User(), password);
            return null;
        }

        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
