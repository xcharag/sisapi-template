using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sisapi.application.Contracts;
using sisapi.domain.Dtos.Common;
using sisapi.domain.Dtos.Company;
using sisapi.domain.Enum;
using sisapi.infrastructure.Authorization;

namespace sisapi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[DynamicPermission]
public class CompanyController(ICompanyService companyService) : ControllerBase
{
    /// <summary>
    /// Create a new company
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCompanyDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await companyService.CreateCompanyAsync(dto);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result);
    }

    /// <summary>
    /// Get company by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await companyService.GetCompanyByIdAsync(id);
        
        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Get all companies
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var result = await companyService.GetAllCompaniesAsync();
        return Ok(result);
    }

    /// <summary>
    /// Get companies with pagination
    /// </summary>
    [HttpGet("paginated")]
    public async Task<IActionResult> GetPaginated([FromQuery] PaginationRequestDto pagination)
    {
        var result = await companyService.GetCompaniesPaginatedAsync(pagination);
        return Ok(result);
    }

    /// <summary>
    /// Update a company
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCompanyDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await companyService.UpdateCompanyAsync(id, dto);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Delete a company (soft delete)
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await companyService.DeleteCompanyAsync(id);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Assign a user to a company
    /// </summary>
    [HttpPost("assign-user")]
    public async Task<IActionResult> AssignUser([FromQuery] int userId, [FromQuery] int companyId)
    {
        var result = await companyService.AssignUserToCompanyAsync(userId, companyId);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }
}

