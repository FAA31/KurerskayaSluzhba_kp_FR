using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using KurerskayaSluzhba_kp_FR.Entity;
namespace KurerskayaSluzhba.Api.Bezopasnost;
public class Tokeny
{
    // Ключ хранится в памяти. После перезапуска API нужно войти заново.
    public SymmetricSecurityKey Klyuch { get; } = new(RandomNumberGenerator.GetBytes(32));
    public object Sozdat(Polzovateli_kp polzovatel)
    {
        DateTime srok = DateTime.UtcNow.AddHours(1);
        var claims = new[] {
            new Claim(ClaimTypes.NameIdentifier, polzovatel.id_polzovatelya.ToString()),
            new Claim(ClaimTypes.Name, polzovatel.Login),
            new Claim(ClaimTypes.Role, polzovatel.id_roli == 1 ? "Administrator" : "Dispetcher")
        };
        var token = new JwtSecurityToken("KurerskayaSluzhba", "KurerskayaSluzhba",
            claims, expires:srok, signingCredentials:new SigningCredentials(Klyuch,SecurityAlgorithms.HmacSha256));
        return new { token = new JwtSecurityTokenHandler().WriteToken(token), expiresUtc = srok };
    }
}
