using Itinerar.Application.Abstractions.Accounts;
using Itinerar.Application.Abstractions.Google;
using Itinerar.Application.Sessions;
using Itinerar.Domain.Sessions;
using Microsoft.Extensions.Time.Testing;

namespace Itinerar.UnitTests.Sessions;

/// <summary>Login-ul cu Google în SessionService (change-ul login-google, tasks 3.1).</summary>
public sealed class SessionServiceGoogleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);
    private static readonly Account Ana = new(Guid.CreateVersion7(), "ana@gmail.com", "Ana", EmailConfirmed: true);
    private static readonly GoogleIdentity AnaGoogle = new("sub-ana", "ana@gmail.com", "Ana");

    private readonly InMemoryRefreshTokenStore _store = new();
    private readonly FakeTimeProvider _clock = new(Now);

    [Theory]
    [InlineData(ClientType.Web)]
    [InlineData(ClientType.Mobile)]
    public async Task Token_valid_deschide_o_sesiune_ca_la_parola(ClientType clientType)
    {
        var accounts = Accounts();

        var outcome = await Service(new GoogleTokenValidation.Valid(AnaGoogle), accounts)
            .LoginWithGoogleAsync("id-token", clientType, CancellationToken.None);

        var tokens = Assert.IsType<GoogleLoginOutcome.Success>(outcome).Tokens;
        var stored = Assert.Single(_store.All);
        Assert.Equal(AnaGoogle, Assert.Single(accounts.GoogleSignIns));
        Assert.Equal(Ana.Id, stored.UserId);
        Assert.Equal(clientType, stored.ClientType);
        Assert.Equal(clientType, tokens.ClientType);
        Assert.Equal(RefreshTokenSecret.Hash(tokens.RefreshToken), stored.TokenHash);
        Assert.Equal(Now.AddDays(30), stored.ExpiresAt);
        Assert.Equal($"jwt-{Ana.Id}", tokens.AccessToken.Value);
    }

    [Fact]
    public async Task Blocarea_dupa_parole_gresite_nu_opreste_loginul_cu_google()
    {
        var accounts = new StubAccounts(new PasswordCheckResult.LockedOut(Now.AddMinutes(15)), Ana);

        var outcome = await Service(new GoogleTokenValidation.Valid(AnaGoogle), accounts)
            .LoginWithGoogleAsync("id-token", ClientType.Web, CancellationToken.None);

        Assert.IsType<GoogleLoginOutcome.Success>(outcome);
    }

    [Theory]
    [MemberData(nameof(Refusals))]
    public async Task Fara_token_valid_nu_se_atinge_niciun_cont_si_nu_se_emite_nimic(GoogleTokenValidation validation, Type expected)
    {
        var accounts = Accounts();

        var outcome = await Service(validation, accounts).LoginWithGoogleAsync("id-token", ClientType.Web, CancellationToken.None);

        Assert.IsType(expected, outcome);
        Assert.Empty(accounts.GoogleSignIns);
        Assert.Empty(_store.All);
    }

    public static TheoryData<GoogleTokenValidation, Type> Refusals => new()
    {
        { new GoogleTokenValidation.Invalid(), typeof(GoogleLoginOutcome.InvalidToken) },
        { new GoogleTokenValidation.EmailNotVerified(), typeof(GoogleLoginOutcome.EmailNotVerified) },
        { new GoogleTokenValidation.NotConfigured(), typeof(GoogleLoginOutcome.NotConfigured) },
    };

    private static StubAccounts Accounts() => new(new PasswordCheckResult.InvalidCredentials(), Ana);

    private SessionService Service(GoogleTokenValidation validation, StubAccounts accounts) =>
        new(accounts, new StubIssuer(Now), _store, new StubGoogleValidator(validation), _clock);
}
