using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Itinerar.Tests.Shared;

/// <summary>
/// ID token-uri „Google” semnate cu o cheie RSA de test, ca testele să nu vorbească cu Google
/// (change-ul login-google, design.md, decizia 8). Inclus ca fișier legat în proiectele de teste.
/// </summary>
public sealed class GoogleTestTokens
{
    public const string ClientId = "itinerar-test.apps.googleusercontent.com";
    public const string Issuer = "https://accounts.google.com";

    private readonly RsaSecurityKey _key;

    public GoogleTestTokens()
    {
        _key = new RsaSecurityKey(RSA.Create(2048)) { KeyId = "cheie-test-" + Guid.NewGuid().ToString("N")[..8] };
    }

    /// <summary>Cheia publică pe care validatorul trebuie s-o accepte.</summary>
    public SecurityKey PublicKey => _key;

    /// <summary>
    /// Creează un ID token. Implicit: valid o oră de la <paramref name="now"/>, emis pentru <see cref="ClientId"/>,
    /// cu emailul verificat.
    /// </summary>
    public string Create(
        string subject,
        string email,
        DateTimeOffset now,
        string? name = "Ana Google",
        object? emailVerified = null,
        string audience = ClientId,
        string issuer = Issuer,
        TimeSpan? lifetime = null,
        SecurityKey? signWith = null)
    {
        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = subject,
            [JwtRegisteredClaimNames.Email] = email,
            ["email_verified"] = emailVerified ?? true,
        };
        if (name is not null)
        {
            claims["name"] = name;
        }

        var issuedAt = now.UtcDateTime;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Claims = claims,
            IssuedAt = issuedAt,
            NotBefore = issuedAt,
            Expires = issuedAt + (lifetime ?? TimeSpan.FromHours(1)),
            SigningCredentials = new SigningCredentials(signWith ?? _key, SecurityAlgorithms.RsaSha256),
        };

        return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(descriptor);
    }

    /// <summary>O cheie străină, pentru token-uri cu semnătura greșită.</summary>
    public static SecurityKey ForeignKey() => new RsaSecurityKey(RSA.Create(2048)) { KeyId = "cheie-straina" };
}
