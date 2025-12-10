using Microsoft.EntityFrameworkCore;
using sisapi.application.Contracts;
using sisapi.domain.Dtos.Common;
using sisapi.domain.Dtos.RolePermission;
using sisapi.domain.Entities;
using sisapi.domain.Enum;
using sisapi.infrastructure.Context.Core;

namespace sisapi.application.Implementations;

public class RolePermissionService : IRolePermissionService
{
    private readonly CoreDbContext _context;

    public RolePermissionService(CoreDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponseDto<RolePermissionDto>> AssignPermissionToRoleAsync(AssignPermissionToRoleDto dto)
    {
        var role = await _context.Roles.FindAsync(dto.RoleId);
        if (role == null)
        {
            return ApiResponseDto<RolePermissionDto>.ErrorResponse("Role not found");
        }

        var permission = await _context.Permissions.FindAsync(dto.PermissionId);
        if (permission == null)
        {
            return ApiResponseDto<RolePermissionDto>.ErrorResponse("Permission not found");
        }

        var existingRolePermission = await _context.RolePermissions
            .FirstOrDefaultAsync(rp => rp.RoleId == dto.RoleId && rp.PermissionId == dto.PermissionId);

        if (existingRolePermission != null)
        {
            return ApiResponseDto<RolePermissionDto>.ErrorResponse("Permission already assigned to this role");
        }

        var rolePermission = new RolePermission
        {
            RoleId = dto.RoleId,
            PermissionId = dto.PermissionId,
            Read = dto.Read,
            Write = dto.Write,
            Update = dto.Update,
            Delete = dto.Delete,
            ExpirationDate = dto.ExpirationDate,
            CreatedAt = DateTime.UtcNow
        };

        _context.RolePermissions.Add(rolePermission);
        await _context.SaveChangesAsync();

        var rolePermissionDto = new RolePermissionDto
        {
            Id = rolePermission.Id,
            RoleId = rolePermission.RoleId,
            RoleName = role.Name ?? string.Empty,
            PermissionId = rolePermission.PermissionId,
            PermissionCode = permission.Code,
            Read = rolePermission.Read,
            Write = rolePermission.Write,
            Update = rolePermission.Update,
            Delete = rolePermission.Delete,
            ExpirationDate = rolePermission.ExpirationDate,
            Active = rolePermission.Active
        };

        return ApiResponseDto<RolePermissionDto>.SuccessResponse(rolePermissionDto, "Permission assigned successfully");
    }

    public async Task<ApiResponseDto<bool>> RemovePermissionFromRoleAsync(int roleId, int permissionId)
    {
        var rolePermission = await _context.RolePermissions
            .FirstOrDefaultAsync(rp => rp.RoleId == roleId && rp.PermissionId == permissionId);

        if (rolePermission == null)
        {
            return ApiResponseDto<bool>.ErrorResponse("Role permission not found");
        }

        rolePermission.Active = false;
        rolePermission.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return ApiResponseDto<bool>.SuccessResponse(true, "Permission removed successfully");
    }

    public async Task<ApiResponseDto<List<RolePermissionDto>>> GetRolePermissionsAsync(int roleId)
    {
        var rolePermissions = await _context.RolePermissions
            .Include(rp => rp.Role)
            .Include(rp => rp.Permission)
            .Where(rp => rp.RoleId == roleId && rp.Active)
            .ToListAsync();

        var rolePermissionDtos = rolePermissions.Select(rp => new RolePermissionDto
        {
            Id = rp.Id,
            RoleId = rp.RoleId,
            RoleName = rp.Role.Name ?? string.Empty,
            PermissionId = rp.PermissionId,
            PermissionCode = rp.Permission.Code,
            Read = rp.Read,
            Write = rp.Write,
            Update = rp.Update,
            Delete = rp.Delete,
            ExpirationDate = rp.ExpirationDate,
            Active = rp.Active
        }).ToList();

        return ApiResponseDto<List<RolePermissionDto>>.SuccessResponse(rolePermissionDtos);
    }

    public async Task<ApiResponseDto<List<RolePermissionDto>>> GetRolePermissionsFilteredAsync(int roleId, int? module, int? typePermission)
    {
        var query = _context.RolePermissions
            .Include(rp => rp.Role)
            .Include(rp => rp.Permission)
            .Where(rp => rp.RoleId == roleId && rp.Active);

        if (module.HasValue)
        {
            var moduleEnum = (Module)module.Value;
            query = query.Where(rp => rp.Permission.Module == moduleEnum);
        }

        if (typePermission.HasValue)
        {
            var typePermissionEnum = (TypePermission)typePermission.Value;
            query = query.Where(rp => rp.Permission.TypePermission == typePermissionEnum);
        }

        var rolePermissions = await query.ToListAsync();

        var rolePermissionDtos = rolePermissions.Select(rp => new RolePermissionDto
        {
            Id = rp.Id,
            RoleId = rp.RoleId,
            RoleName = rp.Role.Name ?? string.Empty,
            PermissionId = rp.PermissionId,
            PermissionCode = rp.Permission.Code,
            Read = rp.Read,
            Write = rp.Write,
            Update = rp.Update,
            Delete = rp.Delete,
            ExpirationDate = rp.ExpirationDate,
            Active = rp.Active
        }).ToList();

        return ApiResponseDto<List<RolePermissionDto>>.SuccessResponse(rolePermissionDtos);
    }

    public async Task<ApiResponseDto<RolePermissionDto>> UpdateRolePermissionAsync(int id, AssignPermissionToRoleDto dto)
    {
        var rolePermission = await _context.RolePermissions
            .Include(rp => rp.Role)
            .Include(rp => rp.Permission)
            .FirstOrDefaultAsync(rp => rp.Id == id);

        if (rolePermission == null)
        {
            return ApiResponseDto<RolePermissionDto>.ErrorResponse("Role permission not found");
        }

        rolePermission.Read = dto.Read;
        rolePermission.Write = dto.Write;
        rolePermission.Update = dto.Update;
        rolePermission.Delete = dto.Delete;
        rolePermission.ExpirationDate = dto.ExpirationDate;
        rolePermission.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var rolePermissionDto = new RolePermissionDto
        {
            Id = rolePermission.Id,
            RoleId = rolePermission.RoleId,
            RoleName = rolePermission.Role.Name ?? string.Empty,
            PermissionId = rolePermission.PermissionId,
            PermissionCode = rolePermission.Permission.Code,
            Read = rolePermission.Read,
            Write = rolePermission.Write,
            Update = rolePermission.Update,
            Delete = rolePermission.Delete,
            ExpirationDate = rolePermission.ExpirationDate,
            Active = rolePermission.Active
        };

        return ApiResponseDto<RolePermissionDto>.SuccessResponse(rolePermissionDto, "Permission updated successfully");
    }
}
