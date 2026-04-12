using KycService.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace KycService.Infrastructure;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public Guid UserId
    {
        get
        {
            var claim = httpContextAccessor.HttpContext?.User.FindFirst("sub")
                        ?? httpContextAccessor.HttpContext?.User.FindFirst("user_id");

            return claim is not null && Guid.TryParse(claim.Value, out var id)
                ? id
                : Guid.Empty;
        }
    }

    public bool HasScope(string scope)
    {
        var scopeClaim = httpContextAccessor.HttpContext?.User.FindFirst("scope");
        return scopeClaim?.Value.Split(' ').Contains(scope, StringComparer.OrdinalIgnoreCase) ?? false;
    }
}
