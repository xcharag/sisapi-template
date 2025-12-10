using Microsoft.AspNetCore.Authorization;

namespace sisapi.infrastructure.Authorization;

/// <summary>
/// Authorization requirement that checks for specific controller action permission
/// Format: Module-Controller:Action (e.g., SISAPI-Permission:Read, SISAPI-Permission:Write)
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class RequirePermissionAttribute : AuthorizeAttribute
{
    public const string PolicyPrefix = "Permission_";

    public RequirePermissionAttribute(string module, string controller, string action)
    {
        Policy = $"{PolicyPrefix}{module}-{controller}:{action}";
    }
}

