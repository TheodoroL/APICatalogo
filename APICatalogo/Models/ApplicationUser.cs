using Microsoft.AspNetCore.Identity;

namespace APICatalogo.Models;

public class ApplicationUser : IdentityUser
{
    public string RefresToken { get; set; } = string.Empty;
    public DateTime RefreshTokenExpiryTime { get; set; }
}