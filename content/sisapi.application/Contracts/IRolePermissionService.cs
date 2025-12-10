using sisapi.domain.Dtos.Common;
using sisapi.domain.Dtos.RolePermission;

namespace sisapi.application.Contracts;

public interface IRolePermissionService
{
    Task<ApiResponseDto<RolePermissionDto>> AssignPermissionToRoleAsync(AssignPermissionToRoleDto dto);
    Task<ApiResponseDto<bool>> RemovePermissionFromRoleAsync(int roleId, int permissionId);
    Task<ApiResponseDto<List<RolePermissionDto>>> GetRolePermissionsAsync(int roleId);
    Task<ApiResponseDto<List<RolePermissionDto>>> GetRolePermissionsFilteredAsync(int roleId, int? module, int? typePermission);
    Task<ApiResponseDto<RolePermissionDto>> UpdateRolePermissionAsync(int id, AssignPermissionToRoleDto dto);
}
