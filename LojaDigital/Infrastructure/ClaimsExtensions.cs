using System.Security.Claims;
using LojaDigital.Services;

namespace LojaDigital.Infrastructure;

public static class ClaimsExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user)
        => Guid.Parse(user.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    public static Buyer ToBuyer(this ClaimsPrincipal user)
        => new(user.GetUserId(),
               user.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty,
               user.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty);
}
