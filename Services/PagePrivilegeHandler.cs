using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;

namespace OTMS.Blazor.Services;

/// <summary>Authorization requirement enforcing role-based menu/page permissions from PrivilegeMaster.</summary>
public sealed class PagePrivilegeRequirement : IAuthorizationRequirement;

/// <summary>
/// Checks whether the signed-in user's role is permitted to access the requested page or API route
/// using <see cref="MenuService"/> (MenuMaster + PrivilegeMaster).
/// </summary>
public sealed class PagePrivilegeHandler : AuthorizationHandler<PagePrivilegeRequirement>
{
    private readonly MenuService _menuService;

    public PagePrivilegeHandler(MenuService menuService) => _menuService = menuService;

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PagePrivilegeRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
            return;

        var role = context.User.FindFirst("Role")?.Value ?? string.Empty;
        var unit = context.User.FindFirst("Unit")?.Value ?? string.Empty;

        if (context.Resource is HttpContext httpContext)
        {
            var path = httpContext.Request.Path.Value ?? "/";

            // Allow Blazor SignalR/framework endpoints and dashboard data APIs for any signed-in user.
            if (path.StartsWith("/_blazor", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/_framework", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/api/dashboard/", StringComparison.OrdinalIgnoreCase))
            {
                context.Succeed(requirement);
                return;
            }

            if (path.StartsWith("/api/pre-registration/photo/", StringComparison.OrdinalIgnoreCase))
            {
                if (await _menuService.IsRouteAllowedAsync(role, "/operation/pre-registration-verification", unit)
                    || await _menuService.IsRouteAllowedAsync(role, "/operation/authorisation", unit))
                {
                    context.Succeed(requirement);
                }
                return;
            }

            if (await _menuService.IsRouteAllowedAsync(role, path, unit))
                context.Succeed(requirement);

            return;
        }

        if (context.Resource is Microsoft.AspNetCore.Components.RouteData routeData)
        {
            var routeAttrs = routeData.PageType.GetCustomAttributes<RouteAttribute>(inherit: false);
            foreach (var attr in routeAttrs)
            {
                if (await _menuService.IsRouteAllowedAsync(role, attr.Template, unit))
                {
                    context.Succeed(requirement);
                    return;
                }
            }
        }
    }
}
