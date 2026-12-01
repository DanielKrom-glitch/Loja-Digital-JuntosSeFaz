namespace LojaDigital.Models;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
}

public enum PaymentStatus
{
    Pending = 0,
    Paid = 1,
    Failed = 2
}

public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    /// <summary>Dono do pedido. Nulo apenas em pedidos antigos, criados antes da autenticação.</summary>
    public Guid? UserId { get; set; }
    public User? User { get; set; }

    // Dados do comprador no momento da compra (cópia, para histórico).
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;

    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public string? GatewayChargeId { get; set; }
    public string? PixCode { get; set; }
    public string? FailureReason { get; set; }

    /// <summary>Identifica uma tentativa de compra; a mesma chave nunca gera duas cobranças para o mesmo usuário.</summary>
    public string? IdempotencyKey { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
}
