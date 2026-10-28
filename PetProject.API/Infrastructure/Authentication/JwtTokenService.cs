using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace PetProject.API.Infrastructure.Authentication;

public sealed class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    private readonly JwtOptions _options = options.Value;


    public string CreateToken(int userId)
    {
        DateTime now = DateTime.UtcNow;
        DateTime expires = now.AddMinutes(_options.ExpirationMinutes);

        Claim[] claims =
        [
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        ];

        SymmetricSecurityKey key = new(Encoding.UTF8.GetBytes(_options.SecretKey));

        SigningCredentials credentials = new(key, SecurityAlgorithms.HmacSha256);

        JwtSecurityToken token = new(issuer: _options.Issuer,
                                     audience: _options.Audience,
                                     claims: claims,
                                     notBefore: now,
                                     expires: expires,
                                     signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}