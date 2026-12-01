using LojaDigital.Models;
using Microsoft.EntityFrameworkCore;

namespace LojaDigital.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(e =>
        {
            e.Property(p => p.Name).HasMaxLength(120).IsRequired();
            e.Property(p => p.Description).HasMaxLength(500);
            e.Property(p => p.Price).HasPrecision(10, 2);

            e.HasData(
                new Product { Id = 1, Name = "E-book: Clean Code em .NET", Description = "Guia prático de boas práticas para projetos C#.", Price = 29.90m },
                new Product { Id = 2, Name = "Curso: API REST do zero", Description = "Videoaulas sobre construção de APIs com ASP.NET Core.", Price = 149.00m },
                new Product { Id = 3, Name = "Template: Dashboard Admin", Description = "Template de painel administrativo responsivo.", Price = 59.90m },
                new Product { Id = 4, Name = "Pacote de ícones SVG", Description = "500 ícones vetoriais para uso comercial.", Price = 19.90m });
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.Property(p => p.Amount).HasPrecision(10, 2);
            e.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(p => p.CustomerName).HasMaxLength(120).IsRequired();
            e.Property(p => p.CustomerEmail).HasMaxLength(160).IsRequired();
            e.Property(p => p.GatewayChargeId).HasMaxLength(100);
            e.Property(p => p.PixCode).HasMaxLength(1000);
            e.Property(p => p.FailureReason).HasMaxLength(300);
            e.Property(p => p.IdempotencyKey).HasMaxLength(64);

            e.HasIndex(p => p.GatewayChargeId);
            e.HasIndex(p => p.CustomerEmail);

            // Garantia final contra duplicidade, mesmo com requisições simultâneas.
            // No MySQL, vários valores NULL são permitidos em índice único.
            e.HasIndex(p => p.IdempotencyKey).IsUnique();

            e.HasOne(p => p.Product).WithMany().HasForeignKey(p => p.ProductId);
        });
    }
}
