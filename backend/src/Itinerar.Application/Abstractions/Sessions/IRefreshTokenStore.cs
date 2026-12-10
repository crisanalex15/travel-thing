using Itinerar.Domain.Sessions;

namespace Itinerar.Application.Abstractions.Sessions;

/// <summary>Persistența refresh token-urilor.</summary>
public interface IRefreshTokenStore
{
    /// <summary>Adaugă un token; se salvează la <see cref="SaveChangesAsync"/>.</summary>
    void Add(RefreshToken token);

    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>
    /// Salvează modificările. Aruncă <see cref="RefreshTokenConflictException"/> dacă un token a fost
    /// modificat de altă cerere între timp (de ex. două reînnoiri simultane cu același token).
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>Revocă imediat toate token-urile încă nerevocate ale unei sesiuni.</summary>
    Task RevokeSessionAsync(Guid sessionId, RevocationReason reason, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Revocă imediat toate token-urile încă nerevocate ale unui utilizator, din toate sesiunile.</summary>
    Task RevokeAllForUserAsync(Guid userId, RevocationReason reason, DateTimeOffset now, CancellationToken cancellationToken);
}

public sealed class RefreshTokenConflictException(Exception? innerException = null)
    : Exception("Refresh token-ul a fost modificat de o altă cerere.", innerException);
