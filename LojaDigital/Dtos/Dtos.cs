using System.ComponentModel.DataAnnotations;
using LojaDigital.Models;

namespace LojaDigital.Dtos;

public class CreatePaymentRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione um produto válido.")]
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 120 caracteres.")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [StringLength(160)]
    public string CustomerEmail { get; set; } = string.Empty;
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
