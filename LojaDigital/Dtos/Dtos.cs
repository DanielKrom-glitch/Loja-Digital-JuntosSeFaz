using System.ComponentModel.DataAnnotations;
using LojaDigital.Models;

namespace LojaDigital.Dtos;

/// <summary>Nome e e-mail do comprador vêm da conta autenticada, não do corpo da requisição.</summary>
public class CreatePaymentRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione um produto válido.")]
    public int ProductId { get; set; }
}

public class RegisterRequest
{
    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 120 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter entre 8 e 100 caracteres.")]
    public string Password { get; set; } = string.Empty;
}

public class LoginRequest
{
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha.")]
    public string Password { get; set; } = string.Empty;
}

public record UserResponse(Guid Id, string Name, string Email)
{
    public static UserResponse From(User u) => new(u.Id, u.Name, u.Email);
}

public record ProductResponse(int Id, string Name, string Description, decimal Price);

public record PaymentResponse(
    Guid Id,
    int ProductId,
    string ProductName,
    decimal Amount,
    string Status,
    string? PixCode,
    string CustomerName,
    string CustomerEmail,
    DateTime CreatedAt,
    DateTime? PaidAt,
    string? FailureReason)
{
    public static PaymentResponse From(Payment p) => new(
        p.Id,
        p.ProductId,
        p.Product?.Name ?? string.Empty,
        p.Amount,
        p.Status.ToString(),
        p.PixCode,
        p.CustomerName,
        p.CustomerEmail,
        p.CreatedAt,
        p.PaidAt,
        p.FailureReason);
}
