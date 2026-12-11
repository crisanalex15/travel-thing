using Itinerar.Application.Abstractions.Accounts;
using Itinerar.Application.Abstractions.Google;
using Itinerar.Application.Abstractions.Sessions;
using Itinerar.Domain.Sessions;

namespace Itinerar.Application.Sessions;

/// <summary>Sesiunile: login, reînnoire, deconectare (specificația „conturi”, design.md, deciziile 4–6).</summary>
public sealed class SessionService(
    IAccountStore accounts,
    IAccessTokenIssuer accessTokens,
    IRefreshTokenStore refreshTokens,
    IGoogleIdTokenValidator googleTokens,
    TimeProvider clock)
{
    /// <summary>Un refresh token expiră după cel mult 30 de zile de la emitere.</summary>
    public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(30);

    public async Task<LoginOutcome> LoginAsync(
        string email, string password, ClientType clientType, CancellationToken cancellationToken)
    {
        var check = await accounts.CheckPasswordAsync(email.Trim(), password, cancellationToken);
        switch (check)
        {
            case PasswordCheckResult.Success(var account):
                return new LoginOutcome.Success(await OpenSessionAsync(account, clientType, cancellationToken));

            case PasswordCheckResult.EmailNotConfirmed:
                return new LoginOutcome.EmailNotConfirmed();

            case PasswordCheckResult.LockedOut(var until):
                return new LoginOutcome.LockedOut(until);

            default:
                return new LoginOutcome.InvalidCredentials();
        }
    }

    /// <summary>
    /// Deschide o sesiune pe baza unui ID token Google (change-ul login-google, design.md, decizia 5): aceleași
    /// token-uri ca la parolă. Blocarea după parole greșite nu se aplică aici.
    /// </summary>
    public async Task<GoogleLoginOutcome> LoginWithGoogleAsync(
        string idToken, ClientType clientType, CancellationToken cancellationToken)
    {
        var validation = await googleTokens.ValidateAsync(idToken, cancellationToken);
        switch (validation)
        {
            case GoogleTokenValidation.Valid(var identity):
                var account = await accounts.SignInWithGoogleAsync(identity, cancellationToken);
                return new GoogleLoginOutcome.Success(await OpenSessionAsync(account, clientType, cancellationToken));

            case GoogleTokenValidation.EmailNotVerified:
                return new GoogleLoginOutcome.EmailNotVerified();

            case GoogleTokenValidation.NotConfigured:
                return new GoogleLoginOutcome.NotConfigured();

            default:
                return new GoogleLoginOutcome.InvalidToken();
        }
    }

    /// <summary>
    /// Schimbă un refresh token valid pe unul nou (rotire). Un token deja rotit, folosit din nou,
    /// e tratat ca posibil furt: se revocă toată sesiunea lui (design.md, decizia 5).
    /// </summary>
    public async Task<RefreshOutcome> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var stored = await refreshTokens.FindByHashAsync(RefreshTokenSecret.Hash(refreshToken), cancellationToken);

        if (stored is null || stored.IsRevoked || stored.IsExpired(now))
        {
            return RefreshOutcome.Rejected(stored?.ClientType);
        }

        if (stored.IsRotated)
        {
            await refreshTokens.RevokeSessionAsync(stored.SessionId, RevocationReason.ReuseDetected, now, cancellationToken);
            return RefreshOutcome.Rejected(stored.ClientType);
        }

        var account = await accounts.FindByIdAsync(stored.UserId, cancellationToken);
        if (account is null)
        {
            return RefreshOutcome.Rejected(stored.ClientType);
        }

        var newRefreshToken = RefreshTokenSecret.Generate();
        var next = stored.Rotate(RefreshTokenSecret.Hash(newRefreshToken), now, RefreshTokenLifetime);
        refreshTokens.Add(next);

        try
        {
            await refreshTokens.SaveChangesAsync(cancellationToken);
        }
        catch (RefreshTokenConflictException)
        {
            // Altă cerere a rotit același token chiar acum: e tot o refolosire.
            await refreshTokens.RevokeSessionAsync(stored.SessionId, RevocationReason.ReuseDetected, now, cancellationToken);
            return RefreshOutcome.Rejected(stored.ClientType);
        }

        return RefreshOutcome.Success(Tokens(account, next, newRefreshToken));
    }

    /// <summary>Închide sesiunea căreia îi aparține refresh token-ul. Un token necunoscut nu e o eroare.</summary>
    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var stored = await refreshTokens.FindByHashAsync(RefreshTokenSecret.Hash(refreshToken), cancellationToken);
        if (stored is not null)
        {
            await refreshTokens.RevokeSessionAsync(stored.SessionId, RevocationReason.Logout, clock.GetUtcNow(), cancellationToken);
        }
    }

    /// <summary>Închide toate sesiunile utilizatorului (logout peste tot, resetarea parolei).</summary>
    public Task RevokeAllAsync(Guid userId, RevocationReason reason, CancellationToken cancellationToken) =>
        refreshTokens.RevokeAllForUserAsync(userId, reason, clock.GetUtcNow(), cancellationToken);

    /// <summary>O sesiune nouă: primul refresh token al ei, salvat doar ca hash, plus token-ul de acces.</summary>
    private async Task<SessionTokens> OpenSessionAsync(Account account, ClientType clientType, CancellationToken cancellationToken)
    {
        var refreshToken = RefreshTokenSecret.Generate();
        var stored = RefreshToken.StartSession(
            account.Id, RefreshTokenSecret.Hash(refreshToken), clientType, clock.GetUtcNow(), RefreshTokenLifetime);
        refreshTokens.Add(stored);
        await refreshTokens.SaveChangesAsync(cancellationToken);
        return Tokens(account, stored, refreshToken);
    }

    private SessionTokens Tokens(Account account, RefreshToken stored, string refreshToken) =>
        new(accessTokens.Issue(account), refreshToken, stored.ExpiresAt, stored.ClientType);
}

/// <summary>Token-urile întoarse clientului. Valoarea refresh token-ului există doar aici, niciodată în DB.</summary>
public sealed record SessionTokens(
    AccessToken AccessToken, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt, ClientType ClientType);

/// <summary>
/// Rezultatul reînnoirii. La refuz, <see cref="ClientType"/> e tipul sesiunii, dacă token-ul a fost găsit,
/// ca răspunsul să poată șterge cookie-ul pe web.
/// </summary>
public sealed record RefreshOutcome(SessionTokens? Tokens, ClientType? ClientType)
{
    public bool Succeeded => Tokens is not null;

    public static RefreshOutcome Success(SessionTokens tokens) => new(tokens, tokens.ClientType);

    public static RefreshOutcome Rejected(ClientType? clientType) => new(null, clientType);
}

public abstract record LoginOutcome
{
    private LoginOutcome()
    {
    }

    public sealed record Success(SessionTokens Tokens) : LoginOutcome;

    public sealed record InvalidCredentials : LoginOutcome;

    public sealed record EmailNotConfirmed : LoginOutcome;

    public sealed record LockedOut(DateTimeOffset Until) : LoginOutcome;
}

public abstract record GoogleLoginOutcome
{
    private GoogleLoginOutcome()
    {
    }

    public sealed record Success(SessionTokens Tokens) : GoogleLoginOutcome;

    public sealed record InvalidToken : GoogleLoginOutcome;

    public sealed record EmailNotVerified : GoogleLoginOutcome;

    public sealed record NotConfigured : GoogleLoginOutcome;
}
