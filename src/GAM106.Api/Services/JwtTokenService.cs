using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GAM106.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace GAM106.Api.Services;

public class JwtTokenService
{
    private readonly IConfiguration _config;

    public JwtTokenService(IConfiguration config)
    {
        _config = config;
    }

    public string CreateToken(Player player)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        Claim[] claims =
        {
            new(ClaimTypes.NameIdentifier, player.PlayerId.ToString()),
            new(ClaimTypes.Name, player.Username),
            new(ClaimTypes.Role, player.Role),
            new("TokenVersion", player.TokenVersion.ToString())
        };

        var minutes = int.TryParse(_config["Jwt:Minutes"], out var m) ? m : 60;
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(minutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
