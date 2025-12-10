using System.ComponentModel.DataAnnotations;

namespace sisapi.domain.Dtos.Company;

public class UpdateCompanyDto
{
    [Required(ErrorMessage = "Company name is required")]
    [StringLength(200, ErrorMessage = "Name cannot exceed 200 characters")]
    public string Name { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "TaxId cannot exceed 50 characters")]
    public string? Nit { get; set; }

    [StringLength(500, ErrorMessage = "Address cannot exceed 500 characters")]
    public string? Address { get; set; }

    [StringLength(100, ErrorMessage = "City cannot exceed 100 characters")]
    public string? City { get; set; }

    [StringLength(100, ErrorMessage = "State cannot exceed 100 characters")]
    public string? State { get; set; }

    [StringLength(100, ErrorMessage = "Country cannot exceed 100 characters")]
    public string? Country { get; set; }

    [StringLength(20, ErrorMessage = "PostalCode cannot exceed 20 characters")]
    public string? PostalCode { get; set; }

    [Phone(ErrorMessage = "Invalid phone number format")]
    [StringLength(30, ErrorMessage = "Phone cannot exceed 30 characters")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Invalid email format")]
    [StringLength(100, ErrorMessage = "Email cannot exceed 100 characters")]
    public string? Email { get; set; }

    [Url(ErrorMessage = "Invalid URL format")]
    [StringLength(200, ErrorMessage = "Website cannot exceed 200 characters")]
    public string? Website { get; set; }

    [StringLength(500, ErrorMessage = "LogoUrl cannot exceed 500 characters")]
    public string? LogoUrl { get; set; }

    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
    public string? Description { get; set; }
}

