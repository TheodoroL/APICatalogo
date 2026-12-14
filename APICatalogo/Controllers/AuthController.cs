using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using APICatalogo.DTOS;
using APICatalogo.Interface;
using APICatalogo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using JwtRegisteredClaimNames = Microsoft.IdentityModel.JsonWebTokens.JwtRegisteredClaimNames;

namespace APICatalogo.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController(
    IConfiguration config,
    ITokenService tokenService,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager)
    : ControllerBase
{
    private readonly IConfiguration _config = config;
    private readonly ITokenService _tokenService = tokenService;
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly RoleManager<IdentityRole> _roleManager = roleManager;

    [Authorize(Policy = "SuperAdminOnly")]
    [HttpPost("AddUserRole")]
    public async Task<ActionResult> AddUserRole(string email, string roleName)
    {
        var user = await _userManager.Users.SingleOrDefaultAsync(u => u.Email == email);
        if (user == null) return BadRequest("invalid email");
        
        var result = await _userManager.AddToRoleAsync(user, roleName);
        
        if(!result.Succeeded) return StatusCode(StatusCodes.Status400BadRequest, new  Response { Status = "Error", Message = result.Errors.First().Description });
     
        return StatusCode(StatusCodes.Status200OK, new Response(){Status =  "Success", Message = $"Role {roleName} adicionado no usuario {email} com sucesso!"});
    }
    
    [HttpPost("Login")]
    public async Task<ActionResult> Login([FromBody] LoginDTO login)
    {
        var user =  await _userManager.FindByNameAsync(login.Username);

        if (user is not null && await _userManager.CheckPasswordAsync(user, login.Password))
        {
            var userRoles = await _userManager.GetRolesAsync(user);
            var authClaims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.UserName!),
                new Claim(ClaimTypes.Email, user.Email!),
                new Claim("id", user.UserName! ), //adicionando uma Claim Personalizada
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            };

            foreach (var userRole in userRoles)
            {
                authClaims.Add(new Claim(ClaimTypes.Role, userRole));
            }
            
            var token = _tokenService.GenerateAccessToken(authClaims, _config);
            
            var refreshToken = _tokenService.GenerateRefreshToken();

            _ = int.TryParse(_config["JWT:RefreshTokenValidityInMinutes"], out int refreshTokenValidityInMinutes);
            
            user.RefreshTokenExpiryTime = DateTime.Now.AddMinutes(refreshTokenValidityInMinutes);
            user.RefresToken = refreshToken;
            
            await _userManager.UpdateAsync(user);
            
            return Ok( new
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                RefreshToken = refreshToken,
                Expiration = token.ValidTo
            });
        }
        
        return Unauthorized();
    }

    [HttpPost("Register")]
    public async Task<ActionResult> Register([FromBody] RegisterDTO register)
    {
        var userExists = await _userManager.FindByNameAsync(register.Username);
        if (userExists != null)
            return StatusCode(StatusCodes.Status500InternalServerError,
                new Response { Status = "Error", Message = "usuário existe!" });

        ApplicationUser user = new()
        {
            Email = register.Email,
            UserName = register.Username,
            SecurityStamp = Guid.NewGuid().ToString(),

        };
        var result = await _userManager.CreateAsync(user, register.Password);

        if (!result.Succeeded)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new Response { Status = "Error", Message = result.Errors.First().Description });
        }
        return Ok(new Response{Status = "Success", Message = "Usuario criado com sucesso!"});
    }

    [HttpPost("RefreshToken")]
    public async Task<ActionResult> RefreshToken(TokenDTO token)
    {

        var accessToken = token.AccessToken ?? throw new ArgumentNullException(nameof(token));
        
        var refreshToken = token.RefreshToken ?? throw new ArgumentNullException(nameof(token));

        var principal = _tokenService.GetPrincipalFromExpiredToken(accessToken, _config);

        var username = principal.Identity!.Name;

        var user = await _userManager.FindByNameAsync(username!);

        if (user == null || user.RefresToken != refreshToken || user.RefreshTokenExpiryTime < DateTime.UtcNow)
            return BadRequest("refreshtoken invalido");
        
        var newAccessToken = _tokenService.GenerateAccessToken(principal.Claims.ToList(), _config);

        var newRefreshToken = _tokenService.GenerateRefreshToken();

        user.RefresToken = newRefreshToken;
        
        await _userManager.UpdateAsync(user);

        return new ObjectResult(new
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(newAccessToken),
            refreshToken = newRefreshToken,
        });
    }

    [Authorize(Policy = "ExclusiveOnly")]
    [HttpPost("Revoke/{username}")]
    public async Task<ActionResult> Revoke(string username)
    {
        var user =  await _userManager.FindByNameAsync(username);
        if (user == null) return BadRequest("invalid username");
        user.RefresToken = "";
        await _userManager.UpdateAsync(user);
        return Ok();
    }

    [Authorize(Policy = "SuperAdminOnly")]
    [HttpPost("CreateRole")]
    public async Task<ActionResult> CreateRole(string roleName)
    {
        var roleExist =  await _roleManager.RoleExistsAsync(roleName);

        if (roleExist)
            return StatusCode(StatusCodes.Status400BadRequest, new Response { Status = "Error" , Message = "Role already exist" });
        
        var roleResult = await _roleManager.CreateAsync(new IdentityRole(roleName));

        if (!roleResult.Succeeded)
            return StatusCode(StatusCodes.Status400BadRequest, new Response { Status = "Error", Message = roleResult.Errors.First().Description });

        return StatusCode(StatusCodes.Status200OK, new Response { Status = "Success", Message = $"Role {roleName} created" });
    }
}