namespace Itinerar.Domain.Sessions;

/// <summary>
/// Un refresh token emis într-o sesiune (design.md, decizia 5).
/// Se salvează doar hash-ul. Token-urile unei sesiuni formează un lanț: fiecare rotire
/// marchează token-ul vechi ca înlocuit și creează unul nou, în aceeași sesiune.
/// </summary>
public sealed class RefreshToken
{
    private RefreshToken()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    /// <summary>Sesiunea (familia de token-uri) căreia îi aparține; una per login, per dispozitiv.</summary>
    public Guid SessionId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public ClientType ClientType { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>Token-ul care l-a înlocuit la rotire; dacă e setat, acest token nu mai e valid.</summary>
    public Guid? ReplacedById { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public RevocationReason? RevokedReason { get; private set; }

    public bool IsRotated => ReplacedById is not null;

    public bool IsRevoked => RevokedAt is not null;

    public bool IsExpired(DateTimeOffset now) => now >= ExpiresAt;

    /// <summary>Poate fi folosit acum pentru o reînnoire.</summary>
    public bool IsActive(DateTimeOffset now) => !IsRevoked && !IsRotated && !IsExpired(now);

    /// <summary>Primul token al unei sesiuni noi (la login).</summary>
    public static RefreshToken StartSession(
        Guid userId, string tokenHash, ClientType clientType, DateTimeOffset now, TimeSpan lifetime) =>
        Create(userId, Guid.NewGuid(), tokenHash, clientType, now, lifetime);

    /// <summary>
    /// Înlocuiește acest token cu unul nou, în aceeași sesiune și pentru același tip de client.
    /// </summary>
    public RefreshToken Rotate(string newTokenHash, DateTimeOffset now, TimeSpan lifetime)
    {
        if (!IsActive(now))
        {
            throw new InvalidOperationException("Doar un refresh token activ poate fi rotit.");
        }

        var next = Create(UserId, SessionId, newTokenHash, ClientType, now, lifetime);
        ReplacedById = next.Id;
        return next;
    }

    /// <summary>Revocă token-ul; o revocare existentă nu se suprascrie.</summary>
    public void Revoke(DateTimeOffset now, RevocationReason reason)
    {
        if (IsRevoked)
        {
            return;
        }

        RevokedAt = now;
        RevokedReason = reason;
    }

    private static RefreshToken Create(
        Guid userId, Guid sessionId, string tokenHash, ClientType clientType, DateTimeOffset now, TimeSpan lifetime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(lifetime, TimeSpan.Zero);

        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SessionId = sessionId,
            TokenHash = tokenHash,
            ClientType = clientType,
            CreatedAt = now,
            ExpiresAt = now + lifetime,
        };
    }
}
