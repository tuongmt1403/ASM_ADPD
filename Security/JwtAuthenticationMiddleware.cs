using System.Security.Claims;

namespace StudentManagement.Security;

/// <summary>
/// Custom JWT Middleware: Extracts the Bearer token from the HTTP Authorization header,
/// validates the token via ITokenService, and attaches the ClaimsPrincipal to HttpContext.User.
/// </summary>
public class JwtAuthenticationMiddleware
{
    private readonly RequestDelegate _next;

    public JwtAuthenticationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITokenService tokenService)
    {
        var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();

        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var token = authHeader.Substring("Bearer ".Length).Trim();
            var principal = tokenService.ValidateToken(token);

            if (principal != null)
            {
                var identity = principal.Identities.FirstOrDefault();
                if (identity != null)
                {
                    var authIdentity = new ClaimsIdentity(identity.Claims, "Bearer", ClaimTypes.Name, ClaimTypes.Role);
                    context.User = new ClaimsPrincipal(authIdentity);
                }
                else
                {
                    context.User = principal;
                }
            }
        }

        await _next(context);
    }
}
