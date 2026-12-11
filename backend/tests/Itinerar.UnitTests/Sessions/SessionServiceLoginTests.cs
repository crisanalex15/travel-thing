using Itinerar.Application.Abstractions.Accounts;
using Itinerar.Application.Sessions;
using Itinerar.Domain.Sessions;
using Microsoft.Extensions.Time.Testing;

namespace Itinerar.UnitTests.Sessions;

public sealed class SessionServiceLoginTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly Account Ana = new(Guid.CreateVersion7(), "ana@example.com", "Ana", EmailConfirmed: true);

    private readonly InMemoryRefreshTokenStore _store = new();
    private readonly FakeTimeProvider _clock = new(Now);

    [Fact]
    public async Task La_login_in_depozit_ajunge_doar_hash_ul_refresh_token_ului()
    {
        var outcome = await Service(new PasswordCheckResult.Success(Ana))
            .LoginAsync("ana@example.com", "parola-buna-123", ClientType.Mobile, CancellationToken.None);

        var tokens = Assert.IsType<LoginOutcome.Success>(outcome).Tokens;
        var stored = Assert.Single(_store.All);

        Assert.NotEqual(tokens.RefreshToken, stored.TokenHash);
        Assert.Equal(RefreshTokenSecret.Hash(tokens.RefreshToken), stored.TokenHash);
        Assert.DoesNotContain(tokens.RefreshToken, stored.TokenHash, StringComparison.Ordinal);
        Assert.Equal(1, _store.SaveCount);
    }

    [Fact]
    public async Task Loginul_deschide_o_sesiune_noua_pentru_tipul_de_client_declarat()
    {
        var service = Service(new PasswordCheckResult.Success(Ana));

        await service.LoginAsync("ana@example.com", "x", ClientType.Web, CancellationToken.None);
        await service.LoginAsync("ana@example.com", "x", ClientType.Mobile, CancellationToken.None);

        Assert.Equal(2, _store.All.Select(t => t.SessionId).Distinct().Count());
        Assert.Equal([ClientType.Web, ClientType.Mobile], _store.All.Select(t => t.ClientType));
        Assert.All(_store.All, t =>
        {
            Assert.Equal(Ana.Id, t.UserId);
            Assert.Equal(Now.AddDays(30), t.ExpiresAt);
        });
    }

    [Fact]
    public void Refresh_token_urile_generate_sunt_aleatoare_si_au_256_de_biti()
    {
        var a = RefreshTokenSecret.Generate();
        var b = RefreshTokenSecret.Generate();

        Assert.NotEqual(a, b);
        Assert.Equal(32, System.Buffers.Text.Base64Url.DecodeFromChars(a).Length);
    }

    [Theory]
    [MemberData(nameof(FailedChecks))]
    public async Task Fara_parola_corecta_nu_se_emite_nimic(PasswordCheckResult check, Type expected)
    {
        var outcome = await Service(check).LoginAsync("ana@example.com", "x", ClientType.Web, CancellationToken.None);

        Assert.IsType(expected, outcome);
        Assert.Empty(_store.All);
    }

    public static TheoryData<PasswordCheckResult, Type> FailedChecks => new()
    {
        { new PasswordCheckResult.InvalidCredentials(), typeof(LoginOutcome.InvalidCredentials) },
        { new PasswordCheckResult.EmailNotConfirmed(), typeof(LoginOutcome.EmailNotConfirmed) },
        { new PasswordCheckResult.LockedOut(Now.AddMinutes(15)), typeof(LoginOutcome.LockedOut) },
    };

    private SessionService Service(PasswordCheckResult check) =>
        new(new StubAccounts(check, Ana), new StubIssuer(Now), _store, StubGoogleValidator.Unused, _clock);
}
