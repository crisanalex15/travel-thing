using Itinerar.Application.Abstractions.Accounts;
using Itinerar.Infrastructure.Auth;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Itinerar.UnitTests.Sessions;

public sealed class JwtAccessTokenIssuerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly Account Ana = new(Guid.CreateVersion7(), "ana@example.com", "Ana", EmailConfirmed: true);

    private readonly JwtOptions _options = new()
    {
        Issuer = "itinerar-api",
        Audience = "itinerar-clients",
        SigningKey = "cheie-de-test-de-cel-putin-32-de-caractere!",
    };

    private readonly FakeTimeProvider _clock = new(Now);

    [Fact]
    public void Tokenul_contine_claim_urile_cerute_si_e_semnat_HS256()
    {
        var token = Issue();

        var jwt = new JsonWebToken(token.Value);
        Assert.Equal(SecurityAlgorithms.HmacSha256, jwt.Alg);
        Assert.Equal(Ana.Id.ToString(), jwt.Subject);
        Assert.Equal("ana@example.com", jwt.GetClaim(JwtRegisteredClaimNames.Email).Value);
        Assert.True(Guid.TryParse(jwt.Id, out _));
        Assert.Equal("itinerar-api", jwt.Issuer);
        Assert.Equal("itinerar-clients", Assert.Single(jwt.Audiences));
        Assert.Equal(Now.UtcDateTime, jwt.IssuedAt);
    }

    [Fact]
    public void Tokenul_expira_dupa_15_minute()
    {
        var token = Issue();

        Assert.Equal(Now.AddMinutes(15), token.ExpiresAt);
        Assert.Equal(Now.AddMinutes(15).UtcDateTime, new JsonWebToken(token.Value).ValidTo);
    }

    [Fact]
    public void Fiecare_token_are_jti_diferit()
    {
        Assert.NotEqual(new JsonWebToken(Issue().Value).Id, new JsonWebToken(Issue().Value).Id);
    }

    [Fact]
    public async Task Tokenul_trece_validarea_cu_cheia_corecta_si_pica_cu_alta_cheie()
    {
        var token = Issue();
        var handler = new JsonWebTokenHandler();

        var valid = await handler.ValidateTokenAsync(token.Value, Parameters(_options.SigningKey));
        var invalid = await handler.ValidateTokenAsync(token.Value, Parameters("alta-cheie-de-cel-putin-32-de-caractere!!"));

        Assert.True(valid.IsValid);
        Assert.False(invalid.IsValid);
    }

    private TokenValidationParameters Parameters(string key) => new()
    {
        ValidIssuer = _options.Issuer,
        ValidAudience = _options.Audience,
        IssuerSigningKey = JwtAccessTokenIssuer.SigningKey(new JwtOptions { SigningKey = key }),
        // Tokenul e emis la o dată fixă; aici verificăm doar semnătura și emitentul.
        ValidateLifetime = false,
    };

    private Application.Abstractions.Sessions.AccessToken Issue() =>
        new JwtAccessTokenIssuer(Options.Create(_options), _clock).Issue(Ana);
}
