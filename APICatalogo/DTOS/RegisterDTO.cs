using System.ComponentModel.DataAnnotations;

namespace APICatalogo.DTOS;

public class RegisterDTO
{
    [Required(ErrorMessage ="Informe se o login e senha")]
    public string Username { get; set; } = string.Empty;
    [EmailAddress]
    [Required(ErrorMessage ="Informe se o login e senha")]
    public string Email { get; set; } = string.Empty;
    [Required(ErrorMessage ="Informe se o login e senha")]
    public string Password { get; set; } = string.Empty;
    
}