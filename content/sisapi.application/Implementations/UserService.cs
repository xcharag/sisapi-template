using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using sisapi.application.Contracts;
using sisapi.domain.Dtos.Common;
using sisapi.domain.Dtos.User;
using sisapi.domain.Entities;
using sisapi.infrastructure.Context.Core;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace sisapi.application.Implementations;

public class UserService : IUserService
{
    private readonly CoreDbContext _context;
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<Role> _roleManager;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UserService(CoreDbContext context, UserManager<User> userManager, RoleManager<Role> roleManager, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<ApiResponseDto<UserDto>> CreateAsync(CreateUserDto dto)
    {
        try
        {
            // Check if username already exists
            if (await _userManager.FindByNameAsync(dto.UserName) != null)
            {
                return ApiResponseDto<UserDto>.ErrorResponse("Username already exists");
            }

            // Check if email already exists
            if (await _userManager.FindByEmailAsync(dto.Email) != null)
            {
                return ApiResponseDto<UserDto>.ErrorResponse("Email already exists");
            }

            var currentUserId = GetCurrentUserId();
            var user = new User
            {
                UserName = dto.UserName,
                Email = dto.Email,
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                PhoneNumber = dto.PhoneNumber,
                CompanyId = dto.CompanyId,
                CreatedBy = currentUserId,
                CreatedAt = DateTime.UtcNow,
                Active = true,
                IsDeleted = false
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            
            if (!result.Succeeded)
            {
                var errors = result.Errors.Select(e => e.Description).ToList();
                return ApiResponseDto<UserDto>.ErrorResponse("Failed to create user", errors);
            }

            // Assign roles if provided
            if (dto.Roles.Count > 0)
            {
                await _userManager.AddToRolesAsync(user, dto.Roles);
            }

            var userDto = await MapToDtoAsync(user);
            return ApiResponseDto<UserDto>.SuccessResponse(userDto, "User created successfully");
        }
        catch (Exception ex)
        {
            return ApiResponseDto<UserDto>.ErrorResponse($"Error creating user: {ex.Message}");
        }
    }
    
    public async Task<ApiResponseDto<UserDto>> UpdateAsync(int id, UpdateUserDto dto)
    {
        try
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null || user.IsDeleted)
            {
                return ApiResponseDto<UserDto>.ErrorResponse("User not found");
            }

            // Update fields if provided
            if (!string.IsNullOrEmpty(dto.UserName) && dto.UserName != user.UserName)
            {
                if (await _userManager.FindByNameAsync(dto.UserName) != null)
                {
                    return ApiResponseDto<UserDto>.ErrorResponse("Username already exists");
                }
                user.UserName = dto.UserName;
            }

            if (!string.IsNullOrEmpty(dto.Email) && dto.Email != user.Email)
            {
                if (await _userManager.FindByEmailAsync(dto.Email) != null)
                {
                    return ApiResponseDto<UserDto>.ErrorResponse("Email already exists");
                }
                user.Email = dto.Email;
            }

            if (dto.FirstName != null) user.FirstName = dto.FirstName;
            if (dto.LastName != null) user.LastName = dto.LastName;
            if (dto.PhoneNumber != null) user.PhoneNumber = dto.PhoneNumber;
            if (dto.CompanyId.HasValue) user.CompanyId = dto.CompanyId.Value;
            if (dto.Active.HasValue) user.Active = dto.Active.Value;

            user.UpdatedBy = GetCurrentUserId();
            user.UpdatedAt = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                var errors = result.Errors.Select(e => e.Description).ToList();
                return ApiResponseDto<UserDto>.ErrorResponse("Failed to update user", errors);
            }

            var userDto = await MapToDtoAsync(user);
            return ApiResponseDto<UserDto>.SuccessResponse(userDto, "User updated successfully");
        }
        catch (Exception ex)
        {
            return ApiResponseDto<UserDto>.ErrorResponse($"Error updating user: {ex.Message}");
        }
    }

    public async Task<ApiResponseDto<bool>> SoftDeleteAsync(int id)
    {
        try
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null || user.IsDeleted)
            {
                return ApiResponseDto<bool>.ErrorResponse("User not found");
            }

            user.IsDeleted = true;
            user.DeletedAt = DateTime.UtcNow;
            user.DeletedBy = GetCurrentUserId();
            user.Active = false;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                return ApiResponseDto<bool>.ErrorResponse("Failed to delete user");
            }

            return ApiResponseDto<bool>.SuccessResponse(true, "User deleted successfully");
        }
        catch (Exception ex)
        {
            return ApiResponseDto<bool>.ErrorResponse($"Error deleting user: {ex.Message}");
        }
    }

    public async Task<ApiResponseDto<bool>> RestoreAsync(int id)
    {
        try
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null || !user.IsDeleted)
            {
                return ApiResponseDto<bool>.ErrorResponse("User not found or not deleted");
            }

            user.IsDeleted = false;
            user.DeletedAt = null;
            user.DeletedBy = null;
            user.Active = true;
            user.UpdatedBy = GetCurrentUserId();
            user.UpdatedAt = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                return ApiResponseDto<bool>.ErrorResponse("Failed to restore user");
            }

            return ApiResponseDto<bool>.SuccessResponse(true, "User restored successfully");
        }
        catch (Exception ex)
        {
            return ApiResponseDto<bool>.ErrorResponse($"Error restoring user: {ex.Message}");
        }
    }

    public async Task<ApiResponseDto<UserDto?>> GetByIdAsync(int id)
    {
        try
        {
            var user = await _context.Users
                .Include(u => u.Company)
                .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
            
            if (user == null)
            {
                return ApiResponseDto<UserDto?>.ErrorResponse("User not found");
            }
            
            var userDto = await MapToDtoAsync(user);
            return ApiResponseDto<UserDto?>.SuccessResponse(userDto);
        }
        catch (Exception ex)
        {
            return ApiResponseDto<UserDto?>.ErrorResponse($"Error retrieving user: {ex.Message}");
        }
    }

    public async Task<ApiResponseDto<PaginatedResponseDto<UserDto>>> GetAllAsync(UserFilterDto filter)
    {
        try
        {
            var query = _context.Users
                .Include(u => u.Company)
                .Where(u => true);

            // Apply filters
            if (filter.CompanyId.HasValue)
            {
                query = query.Where(u => u.CompanyId == filter.CompanyId.Value);
            }

            if (filter.Active.HasValue)
            {
                query = query.Where(u => u.Active == filter.Active.Value);
            }

            if (filter.IsDeleted.HasValue)
            {
                query = query.Where(u => u.IsDeleted == filter.IsDeleted.Value);
            }
            else
            {
                query = query.Where(u => !u.IsDeleted); // Default: exclude deleted users
            }

            if (filter.CreatedFrom.HasValue)
            {
                query = query.Where(u => u.CreatedAt >= filter.CreatedFrom.Value);
            }

            if (filter.CreatedTo.HasValue)
            {
                query = query.Where(u => u.CreatedAt <= filter.CreatedTo.Value);
            }

            // Search term
            if (!string.IsNullOrEmpty(filter.SearchTerm))
            {
                query = query.Where(u => 
                    u.UserName!.Contains(filter.SearchTerm) ||
                    u.Email!.Contains(filter.SearchTerm) ||
                    (u.FirstName != null && u.FirstName.Contains(filter.SearchTerm)) ||
                    (u.LastName != null && u.LastName.Contains(filter.SearchTerm)));
            }

            // Role filter
            if (!string.IsNullOrEmpty(filter.Role))
            {
                var userIdsWithRole = await _context.UserRoles
                    .Include(ur => ur.Role)
                    .Where(ur => ur.Role.Name == filter.Role)
                    .Select(ur => ur.UserId)
                    .ToListAsync();
                
                query = query.Where(u => userIdsWithRole.Contains(u.Id));
            }

            // Get total count
            var totalCount = await query.CountAsync();

            // Apply sorting
            if (!string.IsNullOrEmpty(filter.SortBy))
            {
                switch (filter.SortBy.ToLower())
                {
                    case "username":
                        query = filter.SortDescending ? query.OrderByDescending(u => u.UserName) : query.OrderBy(u => u.UserName);
                        break;
                    case "email":
                        query = filter.SortDescending ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email);
                        break;
                    case "firstname":
                        query = filter.SortDescending ? query.OrderByDescending(u => u.FirstName) : query.OrderBy(u => u.FirstName);
                        break;
                    case "lastname":
                        query = filter.SortDescending ? query.OrderByDescending(u => u.LastName) : query.OrderBy(u => u.LastName);
                        break;
                    case "createdat":
                        query = filter.SortDescending ? query.OrderByDescending(u => u.CreatedAt) : query.OrderBy(u => u.CreatedAt);
                        break;
                    default:
                        query = query.OrderBy(u => u.Id);
                        break;
                }
            }
            else
            {
                query = query.OrderBy(u => u.Id);
            }

            // Apply pagination
            var users = await query
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var userDtos = new List<UserDto>();
            foreach (var user in users)
            {
                var userDto = await MapToDtoAsync(user);
                userDtos.Add(userDto);
            }

            var paginatedResponse = new PaginatedResponseDto<UserDto>
            {
                Data = userDtos,
                TotalCount = totalCount,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / filter.PageSize),
                TotalRecords = totalCount
            };

            return ApiResponseDto<PaginatedResponseDto<UserDto>>.SuccessResponse(paginatedResponse);
        }
        catch (Exception ex)
        {
            return ApiResponseDto<PaginatedResponseDto<UserDto>>.ErrorResponse($"Error retrieving users: {ex.Message}");
        }
    }

    public async Task<ApiResponseDto<List<UserDto>>> GetUsersByCompanyAsync(int companyId)
    {
        try
        {
            var users = await _context.Users
                .Include(u => u.Company)
                .Where(u => u.CompanyId == companyId && !u.IsDeleted)
                .ToListAsync();

            var userDtos = new List<UserDto>();
            foreach (var user in users)
            {
                var userDto = await MapToDtoAsync(user);
                userDtos.Add(userDto);
            }

            return ApiResponseDto<List<UserDto>>.SuccessResponse(userDtos);
        }
        catch (Exception ex)
        {
            return ApiResponseDto<List<UserDto>>.ErrorResponse($"Error retrieving users by company: {ex.Message}");
        }
    }

    public async Task<ApiResponseDto<bool>> AssignRoleAsync(int userId, string roleName)
    {
        try
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null || user.IsDeleted)
            {
                return ApiResponseDto<bool>.ErrorResponse("User not found");
            }

            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                return ApiResponseDto<bool>.ErrorResponse("Role does not exist");
            }

            if (await _userManager.IsInRoleAsync(user, roleName))
            {
                return ApiResponseDto<bool>.ErrorResponse("User already has this role");
            }

            var result = await _userManager.AddToRoleAsync(user, roleName);
            if (!result.Succeeded)
            {
                var errors = result.Errors.Select(e => e.Description).ToList();
                return ApiResponseDto<bool>.ErrorResponse("Failed to assign role", errors);
            }

            return ApiResponseDto<bool>.SuccessResponse(true, "Role assigned successfully");
        }
        catch (Exception ex)
        {
            return ApiResponseDto<bool>.ErrorResponse($"Error assigning role: {ex.Message}");
        }
    }

    public async Task<ApiResponseDto<bool>> RemoveRoleAsync(int userId, string roleName)
    {
        try
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null || user.IsDeleted)
            {
                return ApiResponseDto<bool>.ErrorResponse("User not found");
            }

            if (!await _userManager.IsInRoleAsync(user, roleName))
            {
                return ApiResponseDto<bool>.ErrorResponse("User does not have this role");
            }

            var result = await _userManager.RemoveFromRoleAsync(user, roleName);
            if (!result.Succeeded)
            {
                var errors = result.Errors.Select(e => e.Description).ToList();
                return ApiResponseDto<bool>.ErrorResponse("Failed to remove role", errors);
            }

            return ApiResponseDto<bool>.SuccessResponse(true, "Role removed successfully");
        }
        catch (Exception ex)
        {
            return ApiResponseDto<bool>.ErrorResponse($"Error removing role: {ex.Message}");
        }
    }

    private async Task<UserDto> MapToDtoAsync(User user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        
        return new UserDto
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber,
            CompanyId = user.CompanyId,
            CompanyName = user.Company?.Name,
            Active = user.Active,
            IsDeleted = user.IsDeleted,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            CreatedBy = user.CreatedBy,
            UpdatedBy = user.UpdatedBy,
            Roles = roles.ToList()
        };
    }

    private string GetCurrentUserId()
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "System";
    }
}