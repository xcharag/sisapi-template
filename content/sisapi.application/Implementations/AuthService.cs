using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using sisapi.application.Contracts;
using sisapi.domain.Dtos.Auth;
using sisapi.domain.Dtos.Common;
using sisapi.domain.Entities;
using sisapi.infrastructure.Context.Core;

namespace sisapi.application.Implementations;

public class AuthService : IAuthService
{
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<Role> _roleManager;
    private readonly IJwtService _jwtService;
    private readonly CoreDbContext _context;

    public AuthService(UserManager<User> userManager, RoleManager<Role> roleManager, IJwtService jwtService, CoreDbContext context)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _jwtService = jwtService;
        _context = context;
    }

    public async Task<ApiResponseDto<AuthResponseDto>> RegisterAsync(RegisterRequestDto request)
    {
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            return ApiResponseDto<AuthResponseDto>.ErrorResponse("Email already exists");
        }

        var existingUsername = await _userManager.FindByNameAsync(request.UserName);
        if (existingUsername != null)
        {
            return ApiResponseDto<AuthResponseDto>.ErrorResponse("Username already exists");
        }

        var user = new User
        {
            UserName = request.UserName,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            PhoneNumber = request.PhoneNumber,
            CompanyId = request.CompanyId,
            CreatedAt = DateTime.UtcNow,
            Active = true,
            IsDeleted = false
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return ApiResponseDto<AuthResponseDto>.ErrorResponse(
                "Registration failed",
                result.Errors.Select(e => e.Description).ToList()
            );
        }

        var (token, tokenExpiresAt) = await _jwtService.GenerateTokenAsync(user);
        var (refreshToken, refreshTokenExpiresAt) = await _jwtService.GenerateRefreshTokenAsync(user, false);
        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await _jwtService.GetUserPermissionsAsync(user);

        var authResponse = new AuthResponseDto
        {
            Token = token,
            RefreshToken = refreshToken,
            ExpiresAt = tokenExpiresAt,
            RefreshTokenExpiresAt = refreshTokenExpiresAt,
            User = new UserInfoDto
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                CompanyId = user.CompanyId,
                CompanyName = user.Company?.Name,
                Roles = roles.ToList(),
                Permissions = permissions
            }
        };

        return ApiResponseDto<AuthResponseDto>.SuccessResponse(authResponse, "User registered successfully");
    }

    public async Task<ApiResponseDto<AuthResponseDto>> LoginAsync(LoginRequestDto request)
    {
        // Try to find user by email or username
        var user = await _userManager.FindByEmailAsync(request.UsernameOrEmail);
        if (user == null)
        {
            user = await _userManager.FindByNameAsync(request.UsernameOrEmail);
        }

        if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            return ApiResponseDto<AuthResponseDto>.ErrorResponse("Invalid username/email or password");
        }

        if (!user.Active)
        {
            return ApiResponseDto<AuthResponseDto>.ErrorResponse("User account is inactive");
        }

        if (user.IsDeleted)
        {
            return ApiResponseDto<AuthResponseDto>.ErrorResponse("User account has been deleted");
        }

        // Load company if exists
        if (user.CompanyId.HasValue)
        {
            await _context.Entry(user).Reference(u => u.Company).LoadAsync();
        }

        var (token, tokenExpiresAt) = await _jwtService.GenerateTokenAsync(user);
        var (refreshToken, refreshTokenExpiresAt) = await _jwtService.GenerateRefreshTokenAsync(user, request.RememberMe);
        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await _jwtService.GetUserPermissionsAsync(user);

        var authResponse = new AuthResponseDto
        {
            Token = token,
            RefreshToken = refreshToken,
            ExpiresAt = tokenExpiresAt,
            RefreshTokenExpiresAt = refreshTokenExpiresAt,
            User = new UserInfoDto
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                CompanyId = user.CompanyId,
                CompanyName = user.Company?.Name,
                Roles = roles.ToList(),
                Permissions = permissions
            }
        };

        return ApiResponseDto<AuthResponseDto>.SuccessResponse(authResponse, "Login successful");
    }

    public async Task<ApiResponseDto<AuthResponseDto>> RefreshTokenAsync(string refreshToken)
    {
        var isValid = await _jwtService.ValidateRefreshTokenAsync(refreshToken);
        if (!isValid)
        {
            return ApiResponseDto<AuthResponseDto>.ErrorResponse("Invalid or expired refresh token");
        }

        var storedToken = await _jwtService.GetRefreshTokenAsync(refreshToken);
        if (storedToken == null)
        {
            return ApiResponseDto<AuthResponseDto>.ErrorResponse("Refresh token not found");
        }

        var user = storedToken.User;
        if (!user.Active || user.IsDeleted)
        {
            await _jwtService.RevokeRefreshTokenAsync(refreshToken);
            return ApiResponseDto<AuthResponseDto>.ErrorResponse("User account is inactive or deleted");
        }

        // Check if it was a "remember me" token based on expiration
        var daysUntilExpiry = (storedToken.ExpiresAt - storedToken.CreatedAt).TotalDays;
        var isRememberMe = daysUntilExpiry > 30; // If more than 30 days, it was a remember me token

        // Generate new tokens
        var (newToken, tokenExpiresAt) = await _jwtService.GenerateTokenAsync(user);
        var (newRefreshToken, refreshTokenExpiresAt) = await _jwtService.GenerateRefreshTokenAsync(user, isRememberMe);

        // Revoke old refresh token
        await _jwtService.RevokeRefreshTokenAsync(refreshToken, newRefreshToken);

        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await _jwtService.GetUserPermissionsAsync(user);

        var authResponse = new AuthResponseDto
        {
            Token = newToken,
            RefreshToken = newRefreshToken,
            ExpiresAt = tokenExpiresAt,
            RefreshTokenExpiresAt = refreshTokenExpiresAt,
            User = new UserInfoDto
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                CompanyId = user.CompanyId,
                CompanyName = user.Company?.Name,
                Roles = roles.ToList(),
                Permissions = permissions
            }
        };

        return ApiResponseDto<AuthResponseDto>.SuccessResponse(authResponse, "Token refreshed successfully");
    }

    public async Task<ApiResponseDto<bool>> LogoutAsync(string refreshToken)
    {
        var storedToken = await _jwtService.GetRefreshTokenAsync(refreshToken);
        if (storedToken == null)
        {
            return ApiResponseDto<bool>.ErrorResponse("Refresh token not found");
        }

        await _jwtService.RevokeRefreshTokenAsync(refreshToken);
        return ApiResponseDto<bool>.SuccessResponse(true, "Logged out successfully");
    }

    public async Task<ApiResponseDto<bool>> LogoutAllDevicesAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            return ApiResponseDto<bool>.ErrorResponse("User not found");
        }

        await _jwtService.RevokeAllUserRefreshTokensAsync(userId);
        return ApiResponseDto<bool>.SuccessResponse(true, "Logged out from all devices successfully");
    }

    public async Task<ApiResponseDto<bool>> AssignRoleToUserAsync(int userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            return ApiResponseDto<bool>.ErrorResponse("User not found");
        }

        var roleExists = await _roleManager.RoleExistsAsync(roleName);
        if (!roleExists)
        {
            return ApiResponseDto<bool>.ErrorResponse("Role not found");
        }

        var result = await _userManager.AddToRoleAsync(user, roleName);
        if (!result.Succeeded)
        {
            return ApiResponseDto<bool>.ErrorResponse(
                "Failed to assign role",
                result.Errors.Select(e => e.Description).ToList()
            );
        }

        return ApiResponseDto<bool>.SuccessResponse(true, "Role assigned successfully");
    }

    public async Task<ApiResponseDto<bool>> RemoveRoleFromUserAsync(int userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            return ApiResponseDto<bool>.ErrorResponse("User not found");
        }

        var result = await _userManager.RemoveFromRoleAsync(user, roleName);
        if (!result.Succeeded)
        {
            return ApiResponseDto<bool>.ErrorResponse(
                "Failed to remove role",
                result.Errors.Select(e => e.Description).ToList()
            );
        }

        return ApiResponseDto<bool>.SuccessResponse(true, "Role removed successfully");
    }

    public async Task<ApiResponseDto<bool>> SoftDeleteUserAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            return ApiResponseDto<bool>.ErrorResponse("User not found");
        }

        if (user.IsDeleted)
        {
            return ApiResponseDto<bool>.ErrorResponse("User is already deleted");
        }

        user.IsDeleted = true;
        user.DeletedAt = DateTime.UtcNow;
        user.Active = false;
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return ApiResponseDto<bool>.ErrorResponse(
                "Failed to delete user",
                result.Errors.Select(e => e.Description).ToList()
            );
        }

        // Revoke all refresh tokens for this user
        await _jwtService.RevokeAllUserRefreshTokensAsync(userId);

        return ApiResponseDto<bool>.SuccessResponse(true, "User deleted successfully");
    }

    public async Task<ApiResponseDto<bool>> RestoreUserAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            return ApiResponseDto<bool>.ErrorResponse("User not found");
        }

        if (!user.IsDeleted)
        {
            return ApiResponseDto<bool>.ErrorResponse("User is not deleted");
        }

        user.IsDeleted = false;
        user.DeletedAt = null;
        user.DeletedBy = null;
        user.Active = true;
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return ApiResponseDto<bool>.ErrorResponse(
                "Failed to restore user",
                result.Errors.Select(e => e.Description).ToList()
            );
        }

        return ApiResponseDto<bool>.SuccessResponse(true, "User restored successfully");
    }
}
