using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace TSQR.SoupKitchen.IntegrationTests.Support;

internal static class TestTokens
{
    public const string Issuer = "tsqr-autheo";
    public const string Audience = "tsqr-soup-kitchen";
    public const string KeyId = "tsqr-autheo-v1";

    private static readonly RSA Rsa = RSA.Create(2048);
    private static readonly JsonWebTokenHandler Handler = new();

    public static string PublicKeyBase64 =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(Rsa.ExportSubjectPublicKeyInfoPem()));

    public static string Create(int? communityId, string[]? permissions = null, string? audience = null)
    {
        var claims = new Dictionary<string, object>
        {
            ["sub"] = Guid.NewGuid().ToString()
        };
        if (communityId is not null)
            claims["community_id"] = communityId.Value.ToString(CultureInfo.InvariantCulture);
        if (permissions is not null)
            claims["permission"] = permissions;

        var now = DateTime.UtcNow;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience ?? Audience,
            NotBefore = now.AddMinutes(-1),
            Expires = now.AddMinutes(15),
            Claims = claims,
            SigningCredentials = new SigningCredentials(
                new RsaSecurityKey(Rsa) { KeyId = KeyId },
                SecurityAlgorithms.RsaSha256)
        };

        return Handler.CreateToken(descriptor);
    }
}
