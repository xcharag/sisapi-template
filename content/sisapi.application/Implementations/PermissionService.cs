using Microsoft.EntityFrameworkCore;
using sisapi.application.Contracts;
using sisapi.domain.Dtos.Common;
using sisapi.domain.Dtos.Permission;
using sisapi.domain.Entities;
using sisapi.infrastructure.Context.Core;

namespace sisapi.application.Implementations;

public class PermissionService : IPermissionService
{
    private readonly CoreDbContext _context;

    public PermissionService(CoreDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponseDto<PermissionDto>> CreateAsync(CreatePermissionDto dto)
    {
        var existingPermission = await _context.Permissions
            .FirstOrDefaultAsync(p => p.Code == dto.Code);

        if (existingPermission != null)
        {
            return ApiResponseDto<PermissionDto>.ErrorResponse("Permission with this code already exists");
        }

        var permission = new Permission
        {
            Code = dto.Code,
            Module = (domain.Enum.Module)dto.Module,
            Description = dto.Description,
            TypePermission = (domain.Enum.TypePermission)dto.TypePermission,
            CreatedAt = DateTime.UtcNow
        };

        _context.Permissions.Add(permission);
        await _context.SaveChangesAsync();

        var permissionDto = new PermissionDto
        {
            Id = permission.Id,
            Code = permission.Code,
            Module = permission.Module.ToString(),
            Description = permission.Description,
            TypePermission = permission.TypePermission.ToString(),
            Active = permission.Active
        };

        return ApiResponseDto<PermissionDto>.SuccessResponse(permissionDto, "Permission created successfully");
    }

    public async Task<ApiResponseDto<PermissionDto>> UpdateAsync(int id, UpdatePermissionDto dto)
    {
        var permission = await _context.Permissions.FindAsync(id);
        if (permission == null)
        {
            return ApiResponseDto<PermissionDto>.ErrorResponse("Permission not found");
        }

        permission.Code = dto.Code;
        permission.Module = (domain.Enum.Module)dto.Module;
        permission.Description = dto.Description;
        permission.TypePermission = (domain.Enum.TypePermission)dto.TypePermission;
        permission.Active = dto.Active;
        permission.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var permissionDto = new PermissionDto
        {
            Id = permission.Id,
            Code = permission.Code,
            Module = permission.Module.ToString(),
            Description = permission.Description,
            TypePermission = permission.TypePermission.ToString(),
            Active = permission.Active
        };

        return ApiResponseDto<PermissionDto>.SuccessResponse(permissionDto, "Permission updated successfully");
    }

    public async Task<ApiResponseDto<bool>> DeleteAsync(int id)
    {
        var permission = await _context.Permissions.FindAsync(id);
        if (permission == null)
        {
            return ApiResponseDto<bool>.ErrorResponse("Permission not found");
        }

        permission.Active = false;
        permission.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return ApiResponseDto<bool>.SuccessResponse(true, "Permission deleted successfully");
    }

    public async Task<ApiResponseDto<PermissionDto?>> GetByIdAsync(int id)
    {
        var permission = await _context.Permissions.FindAsync(id);
        if (permission == null)
        {
            return ApiResponseDto<PermissionDto?>.ErrorResponse("Permission not found");
        }

        var permissionDto = new PermissionDto
        {
            Id = permission.Id,
            Code = permission.Code,
            Module = permission.Module.ToString(),
            Description = permission.Description,
            TypePermission = permission.TypePermission.ToString(),
            Active = permission.Active
        };

        return ApiResponseDto<PermissionDto?>.SuccessResponse(permissionDto);
    }

    public async Task<ApiResponseDto<PaginatedResponseDto<PermissionDto>>> GetAllAsync(PermissionFilterDto filter)
    {
        var query = _context.Permissions.AsQueryable();

        // Apply filters
        if (!string.IsNullOrWhiteSpace(filter.Code))
        {
            query = query.Where(p => p.Code.Contains(filter.Code));
        }

        if (filter.Module.HasValue)
        {
            query = query.Where(p => (int)p.Module == filter.Module.Value);
        }

        if (filter.TypePermission.HasValue)
        {
            query = query.Where(p => (int)p.TypePermission == filter.TypePermission.Value);
        }

        if (filter.Active.HasValue)
        {
            query = query.Where(p => p.Active == filter.Active.Value);
        }

        // Get total count
        var totalRecords = await query.CountAsync();

        // Apply sorting
        query = !string.IsNullOrWhiteSpace(filter.SortBy)
            ? filter.SortBy.ToLower() switch
            {
                "code" => filter.SortDescending ? query.OrderByDescending(p => p.Code) : query.OrderBy(p => p.Code),
                "module" => filter.SortDescending ? query.OrderByDescending(p => p.Module) : query.OrderBy(p => p.Module),
                "createdat" => filter.SortDescending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
                _ => query.OrderBy(p => p.Id)
            }
            : query.OrderBy(p => p.Id);

        // Apply pagination
        var permissions = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        var permissionDtos = permissions.Select(p => new PermissionDto
        {
            Id = p.Id,
            Code = p.Code,
            Module = p.Module.ToString(),
            Description = p.Description,
            TypePermission = p.TypePermission.ToString(),
            Active = p.Active
        }).ToList();

        var paginatedResponse = new PaginatedResponseDto<PermissionDto>
        {
            Data = permissionDtos,
            TotalRecords = totalRecords,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };

        return ApiResponseDto<PaginatedResponseDto<PermissionDto>>.SuccessResponse(paginatedResponse);
    }

    public async Task<ApiResponseDto<List<PermissionDto>>> GetByModuleAsync(int module)
    {
        var permissions = await _context.Permissions
            .Where(p => (int)p.Module == module && p.Active)
            .ToListAsync();

        var permissionDtos = permissions.Select(p => new PermissionDto
        {
            Id = p.Id,
            Code = p.Code,
            Module = p.Module.ToString(),
            Description = p.Description,
            TypePermission = p.TypePermission.ToString(),
            Active = p.Active
        }).ToList();

        return ApiResponseDto<List<PermissionDto>>.SuccessResponse(permissionDtos);
    }
}
