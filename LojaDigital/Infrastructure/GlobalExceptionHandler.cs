using LojaDigital.Services;
using LojaDigital.Services.Payments;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LojaDigital.Infrastructure;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        // O middleware troca Request.Path pelo caminho de erro e o caminho original fica no feature.
        var originalPath = context.Features.Get<IExceptionHandlerPathFeature>()?.Path
                           ?? context.Request.Path.Value
                           ?? string.Empty;

        // Páginas MVC seguem para /Home/Error e só a API responde com ProblemDetails.
        if (!new PathString(originalPath).StartsWithSegments("/api"))
            return false;

        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Recurso não encontrado"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflito na requisição"),
            GatewayException => (StatusCodes.Status502BadGateway, "Falha no gateway de pagamento"),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno do servidor")
        };

        logger.LogError(exception, "Erro não tratado em {Path}", originalPath);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            // Nunca expõe detalhes de exceções inesperadas.
            Detail = exception is NotFoundException or ConflictException or GatewayException ? exception.Message : null
        };

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken: ct);
        return true;
    }
}