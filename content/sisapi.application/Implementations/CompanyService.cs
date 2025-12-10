using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using sisapi.application.Contracts;
using sisapi.domain.Dtos.Common;
using sisapi.domain.Dtos.Company;
using sisapi.domain.Entities;
using sisapi.infrastructure.Context.Core;

namespace sisapi.application.Implementations;

public class CompanyService : ICompanyService
{
    private readonly CoreDbContext _context;
    private readonly UserManager<User> _userManager;

    public CompanyService(CoreDbContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<ApiResponseDto<CompanyDto>> CreateCompanyAsync(CreateCompanyDto dto)
    {
        var existingCompany = await _context.Companies
            .FirstOrDefaultAsync(c => c.Name == dto.Name && c.Active);
        
        if (existingCompany != null)
        {
            return ApiResponseDto<CompanyDto>.ErrorResponse("A company with this name already exists");
        }

        var company = new Company
        {
            Name = dto.Name,
            Nit = dto.Nit,
            Address = dto.Address,
            City = dto.City,
            State = dto.State,
            Country = dto.Country,
            PostalCode = dto.PostalCode,
            Phone = dto.Phone,
            Email = dto.Email,
            Website = dto.Website,
            LogoUrl = dto.LogoUrl,
            Description = dto.Description,
            Active = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Companies.Add(company);
        await _context.SaveChangesAsync();

        var companyDto = MapToDto(company);
        return ApiResponseDto<CompanyDto>.SuccessResponse(companyDto, "Company created successfully");
    }

    public async Task<ApiResponseDto<CompanyDto>> GetCompanyByIdAsync(int id)
    {
        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.Id == id && c.Active);

        if (company == null)
        {
            return ApiResponseDto<CompanyDto>.ErrorResponse("Company not found");
        }

        var companyDto = MapToDto(company);
        return ApiResponseDto<CompanyDto>.SuccessResponse(companyDto);
    }

    public async Task<ApiResponseDto<List<CompanyDto>>> GetAllCompaniesAsync()
    {
        var companies = await _context.Companies
            .Where(c => c.Active)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var companyDtos = companies.Select(MapToDto).ToList();
        return ApiResponseDto<List<CompanyDto>>.SuccessResponse(companyDtos);
    }

    public async Task<ApiResponseDto<PaginatedResponseDto<CompanyDto>>> GetCompaniesPaginatedAsync(PaginationRequestDto pagination)
    {
        var query = _context.Companies.Where(c => c.Active);

        if (!string.IsNullOrWhiteSpace(pagination.SearchTerm))
        {
            query = query.Where(c => c.Name.Contains(pagination.SearchTerm) || 
                                     (c.Nit != null && c.Nit.Contains(pagination.SearchTerm)));
        }

        var totalCount = await query.CountAsync();
        
        var companies = await query
            .OrderBy(c => c.Name)
            .Skip((pagination.PageNumber - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .ToListAsync();

        var companyDtos = companies.Select(MapToDto).ToList();

        var paginatedResponse = new PaginatedResponseDto<CompanyDto>
        {
            Data = companyDtos,
            TotalCount = totalCount,
            PageNumber = pagination.PageNumber,
            PageSize = pagination.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pagination.PageSize)
        };

        return ApiResponseDto<PaginatedResponseDto<CompanyDto>>.SuccessResponse(paginatedResponse);
    }

    public async Task<ApiResponseDto<CompanyDto>> UpdateCompanyAsync(int id, UpdateCompanyDto dto)
    {
        var company = await _context.Companies.FindAsync(id);
        
        if (company == null || !company.Active)
        {
            return ApiResponseDto<CompanyDto>.ErrorResponse("Company not found");
        }

        // Check if another company has the same name
        var existingCompany = await _context.Companies
            .FirstOrDefaultAsync(c => c.Name == dto.Name && c.Id != id && c.Active);
        
        if (existingCompany != null)
        {
            return ApiResponseDto<CompanyDto>.ErrorResponse("A company with this name already exists");
        }

        company.Name = dto.Name;
        company.Nit = dto.Nit;
        company.Address = dto.Address;
        company.City = dto.City;
        company.State = dto.State;
        company.Country = dto.Country;
        company.PostalCode = dto.PostalCode;
        company.Phone = dto.Phone;
        company.Email = dto.Email;
        company.Website = dto.Website;
        company.LogoUrl = dto.LogoUrl;
        company.Description = dto.Description;
        company.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var companyDto = MapToDto(company);
        return ApiResponseDto<CompanyDto>.SuccessResponse(companyDto, "Company updated successfully");
    }

    public async Task<ApiResponseDto<bool>> DeleteCompanyAsync(int id)
    {
        var company = await _context.Companies.FindAsync(id);
        
        if (company == null || !company.Active)
        {
            return ApiResponseDto<bool>.ErrorResponse("Company not found");
        }

        // Soft delete
        company.Active = false;
        company.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return ApiResponseDto<bool>.SuccessResponse(true, "Company deleted successfully");
    }

    public async Task<ApiResponseDto<bool>> AssignUserToCompanyAsync(int userId, int companyId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            return ApiResponseDto<bool>.ErrorResponse("User not found");
        }

        var company = await _context.Companies.FindAsync(companyId);
        if (company == null || !company.Active)
        {
            return ApiResponseDto<bool>.ErrorResponse("Company not found");
        }

        user.CompanyId = companyId;
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return ApiResponseDto<bool>.ErrorResponse(
                "Failed to assign user to company",
                result.Errors.Select(e => e.Description).ToList()
            );
        }

        return ApiResponseDto<bool>.SuccessResponse(true, "User assigned to company successfully");
    }

    private static CompanyDto MapToDto(Company company)
    {
        return new CompanyDto
        {
            Id = company.Id,
            Name = company.Name,
            Nit = company.Nit,
            Address = company.Address,
            City = company.City,
            State = company.State,
            Country = company.Country,
            PostalCode = company.PostalCode,
            Phone = company.Phone,
            Email = company.Email,
            Website = company.Website,
            LogoUrl = company.LogoUrl,
            Description = company.Description,
            Active = company.Active,
            CreatedAt = company.CreatedAt
        };
    }
}

