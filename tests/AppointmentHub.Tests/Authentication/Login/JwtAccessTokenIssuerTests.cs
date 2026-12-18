using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using AppointmentHub.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AppointmentHub.Tests.Authentication.Login;

public sealed class JwtAccessTokenIssuerTests
{
    [Fact]
    public void Issue_CreatesSignedTokenWithOrganizationAndRoleClaims()
    {
        var options = new JwtOptions
        {
            Issuer = "AppointmentHub.Tests",
            Audience = "AppointmentHub.Tests.Client",
            SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            AccessTokenMinutes = 15
        };
        var issuer = new JwtAccessTokenIssuer(Options.Create(options));
        var issued = issuer.Issue(12, "owner@example.invalid", 34, "Owner");
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(
            issued.Value,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = options.Issuer,
                ValidateAudience = true,
                ValidAudience = options.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = options.CreateSigningKey(),
                ValidateLifetime = true,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ClockSkew = TimeSpan.FromSeconds(30),
                NameClaimType = "email",
                RoleClaimType = "role"
            },
            out _);

        Assert.Equal("12", principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        Assert.Equal("owner@example.invalid", principal.FindFirst("email")?.Value);
        Assert.Equal("34", principal.FindFirst("organization_id")?.Value);
        Assert.Equal("Owner", principal.FindFirst("role")?.Value);
    }
}
