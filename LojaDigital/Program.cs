using System.Net.Http.Headers;
using LojaDigital.Data;
using LojaDigital.Infrastructure;
using LojaDigital.Models;
using LojaDigital.Services;
using LojaDigital.Services.Payments;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Banco de dados (versão fixa evita abrir conexão a cada criação de contexto)
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default não configurada.");
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 4, 0))));

// Autenticação por cookie. Para a API (/api), a falta de login responde 401 em vez de redirecionar.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "loja.auth";
        o.Cookie.HttpOnly = true;                       // inacessível ao JavaScript (mitiga roubo por XSS)
        o.Cookie.SameSite = SameSiteMode.Lax;           // não vai em POST de outros sites (mitiga CSRF)
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.LoginPath = "/Account/Login";

        o.Events.OnRedirectToLogin = ctx =>
        {
            if (ctx.Request.Path.StartsWithSegments("/api"))
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            else
                ctx.Response.Redirect(ctx.RedirectUri);
            return Task.CompletedTask;
        };
        o.Events.OnRedirectToAccessDenied = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<AuthService>();

// Gateway: credenciais vêm de user-secrets / variáveis de ambiente, nunca do repositório.
builder.Services.Configure<JuntosSeFazOptions>(builder.Configuration.GetSection(JuntosSeFazOptions.Section));
builder.Services.AddHttpClient<IPaymentGateway, JuntosSeFazGateway>((sp, client) =>
{
    var opts = sp.GetRequiredService<IOptions<JuntosSeFazOptions>>().Value;
    if (string.IsNullOrWhiteSpace(opts.Token))
        throw new InvalidOperationException("JuntosSeFaz:Token não configurado (use user-secrets ou variável de ambiente).");

    client.BaseAddress = new Uri(opts.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", opts.Token);
});
builder.Services.AddScoped<PaymentService>();

var app = builder.Build();

// Aplica migrations na subida (com retry, pois o MySQL no Docker pode demorar a aceitar conexões).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            await db.Database.MigrateAsync();
            break;
        }
        catch (Exception) when (attempt < 10)
        {
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }
}

app.UseExceptionHandler("/Home/Error");
app.UseSwagger();
app.UseSwaggerUI();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
