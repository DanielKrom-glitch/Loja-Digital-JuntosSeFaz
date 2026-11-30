using LojaDigital.Services;
using LojaDigital.Services.Payments;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace LojaDigital.Infrastructure;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        // Páginas MVC seguem para /Home/Error; só a API responde com ProblemDetails.
        if (!context.Request.Path.StartsWithSegments("/api"))
            return false;

        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Recurso não encontrado"),
            GatewayException => (StatusCodes.Status502BadGateway, "Falha no gateway de pagamento"),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno do servidor")
        };

        logger.LogError(exception, "Erro não tratado em {Path}", context.Request.Path);

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                // Nunca expõe detalhes de exceções inesperadas.
                Detail = exception is NotFoundException or GatewayException ? exception.Message : null
            }
        });
    }
}
