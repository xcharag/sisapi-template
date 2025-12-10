using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using sisapi.domain.Enum;

namespace sisapi.infrastructure.Authorization;

/// <summary>
/// Action filter that automatically checks permissions based on controller name and HTTP method
/// Maps HTTP methods to CRUD operations:
/// - GET -> Read
/// - POST -> Write
/// - PUT/PATCH -> Update
/// - DELETE -> Delete
/// </summary>
public class DynamicPermissionFilter : IAsyncAuthorizationFilter
{
    private readonly Module _module;
    private readonly ILogger<DynamicPermissionFilter> _logger;

    public DynamicPermissionFilter(Module module = Module.SISAPI, ILogger<DynamicPermissionFilter>? logger = null)
    {
        _module = module;
        _logger = logger ?? new LoggerFactory().CreateLogger<DynamicPermissionFilter>();
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // Skip if user is not authenticated
        if (context.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        // Get controller name (remove "Controller" suffix if present)
        var controllerName = context.RouteData.Values["controller"]?.ToString() ?? string.Empty;

        // Map HTTP method to permission action
        var httpMethod = context.HttpContext.Request.Method.ToUpper();
        var action = httpMethod switch
        {
            "GET" => "Read",
            "POST" => "Write",
            "PUT" => "Update",
            "PATCH" => "Update",
            "DELETE" => "Delete",
            _ => "Read"
        };

        // Build the required permission: Module-Controller:Action
        var requiredPermission = $"{_module}-{controllerName}:{action}";

        // Check if user has the required permission
        var permissions = context.HttpContext.User.Claims
            .Where(c => c.Type == "Permission")
            .Select(c => c.Value)
            .ToList();

        // Debug logging (remove in production)
        _logger.LogInformation("Required permission: {RequiredPermission}", requiredPermission);
        _logger.LogInformation("User permissions: {UserPermissions}", string.Join(", ", permissions));
        _logger.LogInformation("Controller: {Controller}, Action: {Action}, Method: {Method}", controllerName, action, httpMethod);

        if (!permissions.Contains(requiredPermission))
        {
            _logger.LogWarning("Permission denied - Required: {RequiredPermission}, Available: [{AvailablePermissions}]", 
                requiredPermission, string.Join(", ", permissions));
            context.Result = new ForbidResult();
            return;
        }

        _logger.LogInformation("Permission granted for: {Permission}", requiredPermission);

        await Task.CompletedTask;
    }
}

/// <summary>
/// Attribute to apply dynamic permission checking to a controller or action
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public class DynamicPermissionAttribute : TypeFilterAttribute
{
    public DynamicPermissionAttribute(Module module = Module.SISAPI) 
        : base(typeof(DynamicPermissionFilter))
    {
        Arguments = new object[] { module };
    }
}

