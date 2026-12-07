using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using StudentManagement.Models.DTOs.Common;
using StudentManagement.Models.Enums;
using System.Security.Claims;

namespace StudentManagement.Security;

/// <summary>
/// Custom Role-Based Access Control (RBAC) Filter:
/// Checks if the caller has valid JWT claims and required Role(s).
/// Returns 401 Unauthorized or 403 Forbidden with standard ApiResponse.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class AuthorizeRoleAttribute : Attribute, IAuthorizationFilter
{
    private readonly UserRole[] _roles;

    public AuthorizeRoleAttribute(params UserRole[] roles)
    {
        _roles = roles;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;

        // 1. Check if user is authenticated
        if (user.Identity == null || !user.Identity.IsAuthenticated)
        {
            // If the browser is requesting an HTML document, redirect to login page
            var accept = context.HttpContext.Request.Headers["Accept"].ToString();
            if (!string.IsNullOrEmpty(accept) && accept.Contains("text/html"))
            {
                context.Result = new RedirectResult("/login");
                return;
            }

            context.Result = new ObjectResult(ApiResponse<object>.Fail("Không được phép: Vui lòng xác thực bằng mã thông báo JWT Bearer hợp lệ."))
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };
            return;
        }

        // 2. If no specific roles required, any authenticated user is allowed
        if (_roles == null || _roles.Length == 0)
        {
            return;
        }

        // 3. Check role claims
        var userRoles = user.Claims
            .Where(c => c.Type == ClaimTypes.Role || c.Type == "role")
            .Select(c => c.Value)
            .ToList();

        bool hasRequiredRole = _roles.Any(r => userRoles.Contains(r.ToString(), StringComparer.OrdinalIgnoreCase));

        if (!hasRequiredRole)
        {
            var accept = context.HttpContext.Request.Headers["Accept"].ToString();
            if (!string.IsNullOrEmpty(accept) && accept.Contains("text/html"))
            {
                context.Result = new RedirectResult("/login");
                return;
            }

            var allowedRoles = string.Join(", ", _roles.Select(r => r.ToString()));
            context.Result = new ObjectResult(ApiResponse<object>.Fail($"Từ chối truy cập: Bạn không có quyền thực hiện chức năng này. Quyền yêu cầu: [{allowedRoles}]."))
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
