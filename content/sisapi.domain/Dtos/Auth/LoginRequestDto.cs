using System.ComponentModel.DataAnnotations;

namespace sisapi.domain.Dtos.Auth;

public class LoginRequestDto
{
    [Required(ErrorMessage = "Username or Email is required")]
    public string UsernameOrEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    public string Password { get; set; } = string.Empty;
    
    public bool RememberMe { get; set; } = false;
}
