using System.Security.Claims;

namespace TodoApp.Api.Services.Auth;

public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    private ClaimsPrincipal User => _httpContextAccessor.HttpContext?.User!;

    public string UserId => User?.FindFirst(ClaimTypes.NameIdentifier)?.Value!;
    public string? Email => User?.FindFirst(ClaimTypes.Email)?.Value;
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
}