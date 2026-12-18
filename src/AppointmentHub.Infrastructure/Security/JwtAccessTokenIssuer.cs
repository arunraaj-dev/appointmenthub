using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AppointmentHub.Application.Authentication.Login.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AppointmentHub.Infrastructure.Security;

public sealed class JwtAccessTokenIssuer(IOptions<JwtOptions> options) : IAccessTokenIssuer
{
    private readonly JwtOptions _options = options.Value;
    private readonly SigningCredentials _signingCredentials =
        new(options.Value.CreateSigningKey(), SecurityAlgorithms.HmacSha256);

    public IssuedAccessToken Issue(
        long userId,
        string email,
        long organizationId,
        string roleCode)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(_options.AccessTokenMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString(CultureInfo.InvariantCulture)),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim("organization_id", organizationId.ToString(CultureInfo.InvariantCulture)),
            new Claim("role", roleCode),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: _signingCredentials);

        return new IssuedAccessToken(
            new JwtSecurityTokenHandler().WriteToken(token),
            expiresAt);
    }
}
