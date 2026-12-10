using Itinerar.Application.Abstractions.Sessions;
using Itinerar.Domain.Sessions;

namespace Itinerar.UnitTests.Sessions;

/// <summary>Depozit fals pentru testele unitare ale sesiunilor.</summary>
internal sealed class InMemoryRefreshTokenStore : IRefreshTokenStore
{
    private readonly List<RefreshToken> _tokens = [];

    public IReadOnlyList<RefreshToken> All => _tokens;

    public int SaveCount { get; private set; }

    /// <summary>Dacă e setat, următoarea salvare simulează un conflict de concurență.</summary>
    public bool FailNextSaveWithConflict { get; set; }

    public void Add(RefreshToken token) => _tokens.Add(token);

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(_tokens.SingleOrDefault(t => t.TokenHash == tokenHash));

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (FailNextSaveWithConflict)
        {
            FailNextSaveWithConflict = false;
            throw new RefreshTokenConflictException();
        }

        SaveCount++;
        return Task.CompletedTask;
    }

    public Task RevokeSessionAsync(Guid sessionId, RevocationReason reason, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var token in _tokens.Where(t => t.SessionId == sessionId))
        {
            token.Revoke(now, reason);
        }

        return Task.CompletedTask;
    }

    public Task RevokeAllForUserAsync(Guid userId, RevocationReason reason, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var token in _tokens.Where(t => t.UserId == userId))
        {
            token.Revoke(now, reason);
        }

        return Task.CompletedTask;
    }
}
