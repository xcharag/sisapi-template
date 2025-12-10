using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sisapi.application.Contracts;
using sisapi.domain.Dtos.Permission;
using sisapi.domain.Enum;
using sisapi.infrastructure.Authorization;

namespace sisapi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[DynamicPermission]
public class PermissionController(IPermissionService permissionService) : ControllerBase
{
    /// <summary>
    /// Create a new permission
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePermissionDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await permissionService.CreateAsync(dto);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result);
    }

    /// <summary>
    /// Update an existing permission
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePermissionDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await permissionService.UpdateAsync(id, dto);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Delete a permission (soft delete)
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await permissionService.DeleteAsync(id);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Get permission by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await permissionService.GetByIdAsync(id);
        
        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Get all permissions with filters and pagination
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PermissionFilterDto filter)
    {
        var result = await permissionService.GetAllAsync(filter);
        
        return Ok(result);
    }

    /// <summary>
    /// Get permissions by module
    /// </summary>
    [HttpGet("by-module/{module}")]
    public async Task<IActionResult> GetByModule(int module)
    {
        var result = await permissionService.GetByModuleAsync(module);
        
        return Ok(result);
    }
}
