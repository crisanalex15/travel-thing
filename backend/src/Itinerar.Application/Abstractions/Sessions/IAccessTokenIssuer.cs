using Itinerar.Application.Abstractions.Accounts;

namespace Itinerar.Application.Abstractions.Sessions;

/// <summary>Emite token-ul de acces (JWT) pentru un cont (design.md, decizia 4).</summary>
public interface IAccessTokenIssuer
{
    AccessToken Issue(Account account);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
