using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sisapi.application.Contracts;
using sisapi.domain.Dtos.Auth;
using sisapi.domain.Enum;
using sisapi.infrastructure.Authorization;
using System.Security.Claims;

namespace sisapi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>
    /// Register a new user
    /// </summary>
    [HttpPost("register")]
    [Authorize]
    [DynamicPermission]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await authService.RegisterAsync(request);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Login user with username or email and generate JWT token
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await authService.LoginAsync(request);
        
        if (!result.Success)
        {
            return Unauthorized(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Refresh access token using refresh token
    /// </summary>
    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await authService.RefreshTokenAsync(request.RefreshToken);
        
        if (!result.Success)
        {
            return Unauthorized(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Logout and invalidate current refresh token
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestDto request)
    {
        var result = await authService.LogoutAsync(request.RefreshToken);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Logout from all devices (invalidate all refresh tokens)
    /// </summary>
    [HttpPost("logout-all")]
    [Authorize]
    public async Task<IActionResult> LogoutAll()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized();
        }

        var result = await authService.LogoutAllDevicesAsync(userId);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Assign a role to a user
    /// </summary>
    [HttpPost("assign-role")]
    [Authorize]
    [DynamicPermission]
    public async Task<IActionResult> AssignRole([FromQuery] int userId, [FromQuery] string roleName)
    {
        var result = await authService.AssignRoleToUserAsync(userId, roleName);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Remove a role from a user
    /// </summary>
    [HttpDelete("remove-role")]
    [Authorize]
    [DynamicPermission]
    public async Task<IActionResult> RemoveRole([FromQuery] int userId, [FromQuery] string roleName)
    {
        var result = await authService.RemoveRoleFromUserAsync(userId, roleName);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Soft delete a user
    /// </summary>
    [HttpDelete("user/{userId}")]
    [Authorize]
    [DynamicPermission]
    public async Task<IActionResult> SoftDeleteUser(int userId)
    {
        var result = await authService.SoftDeleteUserAsync(userId);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Restore a soft deleted user
    /// </summary>
    [HttpPost("user/{userId}/restore")]
    [Authorize]
    [DynamicPermission]
    public async Task<IActionResult> RestoreUser(int userId)
    {
        var result = await authService.RestoreUserAsync(userId);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Debug endpoint to check user claims and permissions (no dynamic permission check)
    /// </summary>
    [HttpGet("debug/claims")]
    [Authorize]
    public IActionResult GetUserClaims()
    {
        var claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
        var permissions = User.Claims.Where(c => c.Type == "Permission").Select(c => c.Value).ToList();
        
        return Ok(new
        {
            UserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
            UserName = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value,
            Email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value,
            Roles = User.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value).ToList(),
            AllClaims = claims,
            Permissions = permissions,
            IsAuthenticated = User.Identity?.IsAuthenticated ?? false
        });
    }
}
