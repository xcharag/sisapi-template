using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using sisapi.application.Contracts;
using sisapi.domain.Entities;
using sisapi.infrastructure.Context.Core;

namespace sisapi.application.Implementations;

public class JwtService : IJwtService
{
    private readonly IConfiguration _configuration;
    private readonly UserManager<User> _userManager;
    private readonly CoreDbContext _context;

    public JwtService(IConfiguration configuration, UserManager<User> userManager, CoreDbContext context)
    {
        _configuration = configuration;
        _userManager = userManager;
        _context = context;
    }

    public async Task<(string Token, DateTime ExpiresAt)> GenerateTokenAsync(User user)
    {
        var jwtSettings = _configuration.GetSection("JwtSettings");
        var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey is not configured");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await GetUserPermissionsAsync(user);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName ?? string.Empty),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Add company claim if user belongs to a company
        if (user.CompanyId.HasValue)
        {
            claims.Add(new Claim("CompanyId", user.CompanyId.Value.ToString()));
        }

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        claims.AddRange(permissions.Select(permission => new Claim("Permission", permission)));

        var expiryMinutes = int.Parse(jwtSettings["ExpiryInMinutes"] ?? "10");
        var expiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes);
        
        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials
        );

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public async Task<(string RefreshToken, DateTime ExpiresAt)> GenerateRefreshTokenAsync(User user, bool rememberMe = false)
    {
        var jwtSettings = _configuration.GetSection("JwtSettings");
        
        // Generate a cryptographically secure random token
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        var refreshTokenString = Convert.ToBase64String(randomBytes);

        // Calculate expiration based on remember me option
        var expirationDays = rememberMe 
            ? int.Parse(jwtSettings["RememberMeRefreshTokenExpiryInDays"] ?? "365")
            : int.Parse(jwtSettings["RefreshTokenExpiryInDays"] ?? "7");
        
        var expiresAt = DateTime.UtcNow.AddDays(expirationDays);

        var refreshToken = new RefreshToken
        {
            Token = refreshTokenString,
            UserId = user.Id,
            ExpiresAt = expiresAt,
            IsRevoked = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync();

        return (refreshTokenString, expiresAt);
    }

    public async Task<bool> ValidateRefreshTokenAsync(string refreshToken)
    {
        var token = await _context.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

        if (token == null)
            return false;

        if (token.IsRevoked || token.ExpiresAt <= DateTime.UtcNow)
            return false;

        return true;
    }

    public async Task<RefreshToken?> GetRefreshTokenAsync(string refreshToken)
    {
        return await _context.RefreshTokens
            .Include(rt => rt.User)
                .ThenInclude(u => u.Company)
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken);
    }

    public async Task RevokeRefreshTokenAsync(string refreshToken, string? replacedByToken = null)
    {
        var token = await _context.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

        if (token != null)
        {
            token.IsRevoked = true;
            token.RevokedAt = DateTime.UtcNow;
            token.ReplacedByToken = replacedByToken;
            await _context.SaveChangesAsync();
        }
    }

    public async Task RevokeAllUserRefreshTokensAsync(int userId)
    {
        var tokens = await _context.RefreshTokens
            .Where(rt => rt.UserId == userId && !rt.IsRevoked)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.IsRevoked = true;
            token.RevokedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
    }

    public async Task<List<string>> GetUserPermissionsAsync(User user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        
        var permissions = await _context.RolePermissions
            .Include(rp => rp.Permission)
            .Include(rp => rp.Role)
            .Where(rp => roles.Contains(rp.Role.Name!) && rp.Active && rp.Permission.Active)
            .Select(rp => new {
                rp.Permission.Code,
                rp.Permission.Module,
                rp.Read,
                rp.Write,
                rp.Update,
                rp.Delete
            })
            .ToListAsync();

        var permissionClaims = new List<string>();

        foreach (var p in permissions)
        {
            // Format: SISAPI-Permission:Read, SISAPI-Permission:Write, etc.
            if (p.Read) permissionClaims.Add($"{p.Module}-{p.Code}:Read");
            if (p.Write) permissionClaims.Add($"{p.Module}-{p.Code}:Write");
            if (p.Update) permissionClaims.Add($"{p.Module}-{p.Code}:Update");
            if (p.Delete) permissionClaims.Add($"{p.Module}-{p.Code}:Delete");
        }

        return permissionClaims.Distinct().ToList();
    }
}
