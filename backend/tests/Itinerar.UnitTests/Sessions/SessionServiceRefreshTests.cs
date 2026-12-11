using Itinerar.Application.Abstractions.Accounts;
using Itinerar.Application.Sessions;
using Itinerar.Domain.Sessions;
using Microsoft.Extensions.Time.Testing;

namespace Itinerar.UnitTests.Sessions;

/// <summary>Rotirea și detectarea refolosirii pe lanțul T1 → T2 → T3 (design.md, decizia 5).</summary>
public sealed class SessionServiceRefreshTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly Account Ana = new(Guid.CreateVersion7(), "ana@example.com", "Ana", EmailConfirmed: true);

    private readonly InMemoryRefreshTokenStore _store = new();
    private readonly FakeTimeProvider _clock = new(Now);
    private readonly SessionService _sessions;

    public SessionServiceRefreshTests() =>
        _sessions = new SessionService(
            new StubAccounts(new PasswordCheckResult.Success(Ana), Ana), new StubIssuer(Now), _store, StubGoogleValidator.Unused, _clock);

    [Fact]
    public async Task Rotirea_produce_un_lant_in_aceeasi_sesiune_iar_tokenul_vechi_nu_mai_e_activ()
    {
        var t1 = await LoginAsync();
        var t2 = await RefreshAsync(t1);
        var t3 = await RefreshAsync(t2);

        var chain = _store.All;
        Assert.Equal(3, chain.Count);
        Assert.Single(chain.Select(t => t.SessionId).Distinct());
        Assert.Equal(chain[1].Id, chain[0].ReplacedById);
        Assert.Equal(chain[2].Id, chain[1].ReplacedById);
        Assert.Null(chain[2].ReplacedById);
        Assert.Equal([false, false, true], chain.Select(t => t.IsActive(_clock.GetUtcNow())));
        Assert.NotEqual(t1, t3);
    }

    [Fact]
    public async Task Refolosirea_unui_token_rotit_revoca_toata_sesiunea()
    {
        var t1 = await LoginAsync();
        var t2 = await RefreshAsync(t1);
        var t3 = await RefreshAsync(t2);

        var reuse = await _sessions.RefreshAsync(t1, CancellationToken.None);

        Assert.False(reuse.Succeeded);
        Assert.All(_store.All, t =>
        {
            Assert.True(t.IsRevoked);
            Assert.Equal(RevocationReason.ReuseDetected, t.RevokedReason);
        });

        // Și cel mai nou token din sesiune (T3) devine invalid.
        Assert.False((await _sessions.RefreshAsync(t3, CancellationToken.None)).Succeeded);
    }

    [Fact]
    public async Task Refolosirea_nu_atinge_alte_sesiuni_ale_aceluiasi_utilizator()
    {
        var sessionA = await LoginAsync();
        var sessionB = await LoginAsync();
        await RefreshAsync(sessionA);

        await _sessions.RefreshAsync(sessionA, CancellationToken.None); // refolosire în sesiunea A

        Assert.True((await _sessions.RefreshAsync(sessionB, CancellationToken.None)).Succeeded);
    }

    [Fact]
    public async Task Doua_reinnoiri_simultane_cu_acelasi_token_sunt_tratate_ca_refolosire()
    {
        var t1 = await LoginAsync();
        _store.FailNextSaveWithConflict = true;

        var outcome = await _sessions.RefreshAsync(t1, CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.All(_store.All.Where(t => t.SessionId == _store.All[0].SessionId), t =>
            Assert.Equal(RevocationReason.ReuseDetected, t.RevokedReason));
    }

    [Fact]
    public async Task Tokenul_expira_dupa_30_de_zile()
    {
        var t1 = await LoginAsync();

        _clock.Advance(TimeSpan.FromDays(30));

        var outcome = await _sessions.RefreshAsync(t1, CancellationToken.None);
        Assert.False(outcome.Succeeded);
        Assert.Equal(ClientType.Mobile, outcome.ClientType);
    }

    [Fact]
    public async Task Fiecare_rotire_da_un_token_valabil_30_de_zile_de_la_emiterea_lui()
    {
        var t1 = await LoginAsync();
        _clock.Advance(TimeSpan.FromDays(29));

        var outcome = await _sessions.RefreshAsync(t1, CancellationToken.None);

        Assert.True(outcome.Succeeded);
        Assert.Equal(_clock.GetUtcNow().AddDays(30), outcome.Tokens!.RefreshTokenExpiresAt);
    }

    [Fact]
    public async Task Un_token_necunoscut_e_refuzat_fara_efecte()
    {
        await LoginAsync();

        var outcome = await _sessions.RefreshAsync(RefreshTokenSecret.Generate(), CancellationToken.None);

        Assert.False(outcome.Succeeded);
        Assert.Null(outcome.ClientType);
        Assert.All(_store.All, t => Assert.False(t.IsRevoked));
    }

    [Fact]
    public async Task Logout_revoca_doar_sesiunea_curenta()
    {
        var current = await LoginAsync();
        var other = await LoginAsync();

        await _sessions.LogoutAsync(current, CancellationToken.None);

        Assert.False((await _sessions.RefreshAsync(current, CancellationToken.None)).Succeeded);
        Assert.True((await _sessions.RefreshAsync(other, CancellationToken.None)).Succeeded);
    }

    private async Task<string> LoginAsync()
    {
        var outcome = await _sessions.LoginAsync(Ana.Email, "x", ClientType.Mobile, CancellationToken.None);
        return Assert.IsType<LoginOutcome.Success>(outcome).Tokens.RefreshToken;
    }

    private async Task<string> RefreshAsync(string token)
    {
        var outcome = await _sessions.RefreshAsync(token, CancellationToken.None);
        Assert.True(outcome.Succeeded);
        return outcome.Tokens!.RefreshToken;
    }
}
