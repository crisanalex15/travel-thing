using Itinerar.Application.Abstractions.Google;
using Itinerar.Infrastructure.Auth.Google;
using Itinerar.Tests.Shared;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.Tokens;

namespace Itinerar.UnitTests.Google;

/// <summary>Validarea ID token-ului Google (change-ul login-google, tasks 1.3).</summary>
public sealed class GoogleIdTokenValidatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    private readonly GoogleTestTokens _tokens = new();
    private readonly FakeTimeProvider _clock = new(Now);

    [Fact]
    public async Task Token_valid_da_identitatea_google()
    {
        var result = await Validator().ValidateAsync(_tokens.Create("sub-1", "ana@gmail.com", Now), CancellationToken.None);

        var identity = Assert.IsType<GoogleTokenValidation.Valid>(result).Identity;
        Assert.Equal(new GoogleIdentity("sub-1", "ana@gmail.com", "Ana Google"), identity);
    }

    [Fact]
    public async Task Fara_nume_identitatea_nu_are_nume()
    {
        var result = await Validator().ValidateAsync(_tokens.Create("sub-1", "ana@gmail.com", Now, name: null), CancellationToken.None);

        Assert.Null(Assert.IsType<GoogleTokenValidation.Valid>(result).Identity.Name);
    }

    [Fact]
    public async Task Emitentul_fara_https_e_acceptat()
    {
        var token = _tokens.Create("sub-1", "ana@gmail.com", Now, issuer: "accounts.google.com");

        Assert.IsType<GoogleTokenValidation.Valid>(await Validator().ValidateAsync(token, CancellationToken.None));
    }

    [Fact]
    public async Task Semnatura_cu_alta_cheie_e_respinsa()
    {
        var token = _tokens.Create("sub-1", "ana@gmail.com", Now, signWith: GoogleTestTokens.ForeignKey());

        Assert.IsType<GoogleTokenValidation.Invalid>(await Validator().ValidateAsync(token, CancellationToken.None));
    }

    [Fact]
    public async Task Token_emis_pentru_alta_aplicatie_e_respins()
    {
        var token = _tokens.Create("sub-1", "ana@gmail.com", Now, audience: "alta-aplicatie.apps.googleusercontent.com");

        Assert.IsType<GoogleTokenValidation.Invalid>(await Validator().ValidateAsync(token, CancellationToken.None));
    }

    [Fact]
    public async Task Token_de_la_alt_emitent_e_respins()
    {
        var token = _tokens.Create("sub-1", "ana@gmail.com", Now, issuer: "https://accounts.example.com");

        Assert.IsType<GoogleTokenValidation.Invalid>(await Validator().ValidateAsync(token, CancellationToken.None));
    }

    [Fact]
    public async Task Token_expirat_e_respins_dupa_toleranta_de_30_de_secunde()
    {
        var token = _tokens.Create("sub-1", "ana@gmail.com", Now, lifetime: TimeSpan.FromHours(1));
        var validator = Validator();

        _clock.Advance(TimeSpan.FromHours(1) + TimeSpan.FromSeconds(20));
        Assert.IsType<GoogleTokenValidation.Valid>(await validator.ValidateAsync(token, CancellationToken.None));

        _clock.Advance(TimeSpan.FromSeconds(20));
        Assert.IsType<GoogleTokenValidation.Invalid>(await validator.ValidateAsync(token, CancellationToken.None));
    }

    [Fact]
    public async Task Token_modificat_e_respins()
    {
        var token = _tokens.Create("sub-1", "ana@gmail.com", Now);
        var parts = token.Split('.');
        var tampered = $"{parts[0]}.{parts[1][..^2]}AA.{parts[2]}";

        Assert.IsType<GoogleTokenValidation.Invalid>(await Validator().ValidateAsync(tampered, CancellationToken.None));
        Assert.IsType<GoogleTokenValidation.Invalid>(await Validator().ValidateAsync("nu-e-un-jwt", CancellationToken.None));
    }

    [Theory]
    [InlineData(false)]
    [InlineData("false")]
    public async Task Email_neverificat_e_raportat_separat(object emailVerified)
    {
        var token = _tokens.Create("sub-1", "ana@gmail.com", Now, emailVerified: emailVerified);

        Assert.IsType<GoogleTokenValidation.EmailNotVerified>(await Validator().ValidateAsync(token, CancellationToken.None));
    }

    [Fact]
    public async Task Email_verificat_scris_ca_text_e_acceptat()
    {
        var token = _tokens.Create("sub-1", "ana@gmail.com", Now, emailVerified: "true");

        Assert.IsType<GoogleTokenValidation.Valid>(await Validator().ValidateAsync(token, CancellationToken.None));
    }

    [Fact]
    public async Task Fara_client_id_uri_login_ul_cu_google_e_oprit_si_nu_se_cer_cheile()
    {
        var keys = new FixedKeys(_tokens.PublicKey);
        var validator = Validator(clientIds: [], keys);

        var result = await validator.ValidateAsync(_tokens.Create("sub-1", "ana@gmail.com", Now), CancellationToken.None);

        Assert.IsType<GoogleTokenValidation.NotConfigured>(result);
        Assert.Equal(0, keys.Calls);
    }

    [Fact]
    public async Task Daca_cheile_google_nu_se_pot_descarca_tokenul_e_respins()
    {
        var validator = Validator(keys: new FailingKeys());

        var result = await validator.ValidateAsync(_tokens.Create("sub-1", "ana@gmail.com", Now), CancellationToken.None);

        Assert.IsType<GoogleTokenValidation.Invalid>(result);
    }

    private GoogleIdTokenValidator Validator(string[]? clientIds = null, IGoogleSigningKeyProvider? keys = null) =>
        new(
            Options.Create(new GoogleAuthOptions { ClientIds = clientIds ?? [GoogleTestTokens.ClientId] }),
            keys ?? new FixedKeys(_tokens.PublicKey),
            _clock,
            NullLogger<GoogleIdTokenValidator>.Instance);

    private sealed class FixedKeys(SecurityKey key) : IGoogleSigningKeyProvider
    {
        public int Calls { get; private set; }

        public Task<IReadOnlyCollection<SecurityKey>> GetKeysAsync(CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult<IReadOnlyCollection<SecurityKey>>([key]);
        }
    }

    private sealed class FailingKeys : IGoogleSigningKeyProvider
    {
        public Task<IReadOnlyCollection<SecurityKey>> GetKeysAsync(CancellationToken cancellationToken) =>
            throw new HttpRequestException("Google nu răspunde.");
    }
}
