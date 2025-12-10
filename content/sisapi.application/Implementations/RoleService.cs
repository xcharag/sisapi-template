using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using sisapi.application.Contracts;
using sisapi.domain.Dtos.Common;
using sisapi.domain.Dtos.Role;
using sisapi.domain.Entities;

namespace sisapi.application.Implementations;

public class RoleService : IRoleService
{
    private readonly RoleManager<Role> _roleManager;

    public RoleService(RoleManager<Role> roleManager)
    {
        _roleManager = roleManager;
    }

    public async Task<ApiResponseDto<RoleDto>> CreateAsync(CreateRoleDto dto)
    {
        var existingRole = await _roleManager.FindByNameAsync(dto.Name);
        if (existingRole != null)
        {
            return ApiResponseDto<RoleDto>.ErrorResponse("Role with this name already exists");
        }

        var role = new Role
        {
            Name = dto.Name,
            Description = dto.Description,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _roleManager.CreateAsync(role);
        if (!result.Succeeded)
        {
            return ApiResponseDto<RoleDto>.ErrorResponse(
                "Failed to create role",
                result.Errors.Select(e => e.Description).ToList()
            );
        }

        var roleDto = new RoleDto
        {
            Id = role.Id,
            Name = role.Name ?? string.Empty,
            Description = role.Description,
            Active = role.Active
        };

        return ApiResponseDto<RoleDto>.SuccessResponse(roleDto, "Role created successfully");
    }

    public async Task<ApiResponseDto<RoleDto>> UpdateAsync(int id, UpdateRoleDto dto)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
        {
            return ApiResponseDto<RoleDto>.ErrorResponse("Role not found");
        }

        role.Name = dto.Name;
        role.Description = dto.Description;
        role.Active = dto.Active;
        role.UpdatedAt = DateTime.UtcNow;

        var result = await _roleManager.UpdateAsync(role);
        if (!result.Succeeded)
        {
            return ApiResponseDto<RoleDto>.ErrorResponse(
                "Failed to update role",
                result.Errors.Select(e => e.Description).ToList()
            );
        }

        var roleDto = new RoleDto
        {
            Id = role.Id,
            Name = role.Name ?? string.Empty,
            Description = role.Description,
            Active = role.Active
        };

        return ApiResponseDto<RoleDto>.SuccessResponse(roleDto, "Role updated successfully");
    }

    public async Task<ApiResponseDto<bool>> DeleteAsync(int id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
        {
            return ApiResponseDto<bool>.ErrorResponse("Role not found");
        }

        role.Active = false;
        role.UpdatedAt = DateTime.UtcNow;

        var result = await _roleManager.UpdateAsync(role);
        if (!result.Succeeded)
        {
            return ApiResponseDto<bool>.ErrorResponse(
                "Failed to delete role",
                result.Errors.Select(e => e.Description).ToList()
            );
        }

        return ApiResponseDto<bool>.SuccessResponse(true, "Role deleted successfully");
    }

    public async Task<ApiResponseDto<RoleDto?>> GetByIdAsync(int id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
        {
            return ApiResponseDto<RoleDto?>.ErrorResponse("Role not found");
        }

        var roleDto = new RoleDto
        {
            Id = role.Id,
            Name = role.Name ?? string.Empty,
            Description = role.Description,
            Active = role.Active
        };

        return ApiResponseDto<RoleDto?>.SuccessResponse(roleDto);
    }

    public async Task<ApiResponseDto<PaginatedResponseDto<RoleDto>>> GetAllAsync(RoleFilterDto filter)
    {
        var query = _roleManager.Roles.AsQueryable();

        // Apply filters
        if (!string.IsNullOrWhiteSpace(filter.Name))
        {
            query = query.Where(r => r.Name!.Contains(filter.Name));
        }

        if (filter.Active.HasValue)
        {
            query = query.Where(r => r.Active == filter.Active.Value);
        }

        // Get total count
        var totalRecords = await query.CountAsync();

        // Apply sorting
        query = !string.IsNullOrWhiteSpace(filter.SortBy)
            ? filter.SortBy.ToLower() switch
            {
                "name" => filter.SortDescending ? query.OrderByDescending(r => r.Name) : query.OrderBy(r => r.Name),
                "createdat" => filter.SortDescending ? query.OrderByDescending(r => r.CreatedAt) : query.OrderBy(r => r.CreatedAt),
                _ => query.OrderBy(r => r.Id)
            }
            : query.OrderBy(r => r.Id);

        // Apply pagination
        var roles = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        var roleDtos = roles.Select(r => new RoleDto
        {
            Id = r.Id,
            Name = r.Name ?? string.Empty,
            Description = r.Description,
            Active = r.Active
        }).ToList();

        var paginatedResponse = new PaginatedResponseDto<RoleDto>
        {
            Data = roleDtos,
            TotalRecords = totalRecords,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };

        return ApiResponseDto<PaginatedResponseDto<RoleDto>>.SuccessResponse(paginatedResponse);
    }
}
