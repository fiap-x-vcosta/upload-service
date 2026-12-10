using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace IntegrationTests.Infrastructure;

public static class TestJwt
{
    public static string PrivateKeyPem { get; }

    public static string PublicKeyPem { get; }

    private static readonly RSA SigningRsa = RSA.Create(2048);

    private static readonly SigningCredentials Credentials =
        new(new RsaSecurityKey(SigningRsa), SecurityAlgorithms.RsaSha256);

    static TestJwt()
    {
        PrivateKeyPem = SigningRsa.ExportPkcs8PrivateKeyPem();
        PublicKeyPem = SigningRsa.ExportSubjectPublicKeyInfoPem();
    }

    public static string CreateToken(Guid userId, TimeSpan? lifetime = null)
    {
        var token = new JwtSecurityToken(
            issuer: "autenticacao-service",
            audience: "fiap-x",
            claims: [new Claim("sub", userId.ToString("D"))],
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.Add(lifetime ?? TimeSpan.FromHours(1)),
            signingCredentials: Credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
