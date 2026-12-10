namespace Itinerar.Application.Abstractions.Accounts;

/// <summary>
/// Conturile utilizatorilor: stocarea, parolele și token-urile din emailuri.
/// Implementat în Infrastructure peste ASP.NET Core Identity (design.md, decizia 3).
/// </summary>
public interface IAccountStore
{
    Task<Account?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task<Account?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    /// Creează un cont neconfirmat. Dacă emailul e deja folosit nu creează nimic și întoarce contul existent;
    /// durata e aceeași în ambele cazuri, ca să nu dezvăluie ce adrese au cont.
    /// </summary>
    Task<RegistrationResult> RegisterAsync(string email, string password, string displayName, CancellationToken cancellationToken);

    Task<string> CreateEmailConfirmationTokenAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Confirmă emailul dacă token-ul e valid și neexpirat.</summary>
    Task<bool> ConfirmEmailAsync(Guid userId, string token, CancellationToken cancellationToken);

    /// <summary>
    /// Verifică emailul și parola, ținând evidența încercărilor eșuate (blocare după 5).
    /// Faptul că emailul nu e confirmat se spune doar dacă parola e corectă.
    /// </summary>
    Task<PasswordCheckResult> CheckPasswordAsync(string email, string password, CancellationToken cancellationToken);

    Task<string> CreatePasswordResetTokenAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Schimbă parola dacă token-ul e valid; token-ul devine apoi inutilizabil. Un cont neconfirmat devine
    /// confirmat: linkul a ajuns pe email, deci adresa e dovedit a utilizatorului (design.md, decizia 12).
    /// </summary>
    Task<PasswordResetResult> ResetPasswordAsync(Guid userId, string token, string newPassword, CancellationToken cancellationToken);
}

public abstract record PasswordResetResult
{
    private PasswordResetResult()
    {
    }

    public sealed record Success : PasswordResetResult;

    public sealed record InvalidToken : PasswordResetResult;

    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : PasswordResetResult;
}

public abstract record PasswordCheckResult
{
    private PasswordCheckResult()
    {
    }

    public sealed record Success(Account Account) : PasswordCheckResult;

    public sealed record InvalidCredentials : PasswordCheckResult;

    public sealed record EmailNotConfirmed : PasswordCheckResult;

    public sealed record LockedOut(DateTimeOffset Until) : PasswordCheckResult;
}

public sealed record Account(Guid Id, string Email, string DisplayName, bool EmailConfirmed);

public abstract record RegistrationResult
{
    private RegistrationResult()
    {
    }

    public sealed record Created(Account Account) : RegistrationResult;

    public sealed record AlreadyExists(Account Account) : RegistrationResult;

    /// <summary>Datele nu respectă regulile contului (de ex. parola); mesajele sunt pentru utilizator.</summary>
    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : RegistrationResult;
}
