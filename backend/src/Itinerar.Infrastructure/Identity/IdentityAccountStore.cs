using Itinerar.Application.Abstractions.Accounts;
using Itinerar.Application.Abstractions.Google;
using Itinerar.Infrastructure.Persistence;
using Itinerar.Infrastructure.Persistence.Configurations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Itinerar.Infrastructure.Identity;

internal sealed class IdentityAccountStore(
    UserManager<ApplicationUser> users,
    IPasswordHasher<ApplicationUser> passwordHasher,
    ItinerarDbContext db,
    TimeProvider clock) : IAccountStore
{
    /// <summary>Numele furnizorului în tabela de login-uri externe (<c>AspNetUserLogins</c>).</summary>
    public const string GoogleProvider = "Google";

    // Contul folosit doar pentru hash-ul „de umplutură”; nu se salvează nicăieri.
    private static readonly ApplicationUser TimingDummy = new();

    public async Task<Account?> FindByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is null ? null : ToAccount(user);
    }

    public async Task<Account?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(email);
        return user is null ? null : ToAccount(user);
    }

    public async Task<RegistrationResult> RegisterAsync(
        string email, string password, string displayName, CancellationToken cancellationToken)
    {
        var existing = await users.FindByEmailAsync(email);
        if (existing is not null)
        {
            // Crearea unui cont calculează hash-ul parolei (PBKDF2, zeci de ms). Îl calculăm și aici,
            // ca durata răspunsului să nu dezvăluie că adresa are deja cont.
            _ = passwordHasher.HashPassword(TimingDummy, password);
            return new RegistrationResult.AlreadyExists(ToAccount(existing));
        }

        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            DisplayName = displayName,
            CreatedAt = clock.GetUtcNow(),
        };

        var result = await users.CreateAsync(user, password);
        if (result.Succeeded)
        {
            return new RegistrationResult.Created(ToAccount(user));
        }

        // Între verificare și creare, altă cerere poate fi creat contul cu același email.
        if (result.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            var winner = await users.FindByEmailAsync(email);
            if (winner is not null)
            {
                return new RegistrationResult.AlreadyExists(ToAccount(winner));
            }
        }

        return new RegistrationResult.Invalid(IdentityErrors.ToValidationErrors(result.Errors));
    }

    public async Task<string> CreateEmailConfirmationTokenAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("Contul nu există.");
        return await users.GenerateEmailConfirmationTokenAsync(user);
    }

    public async Task<bool> ConfirmEmailAsync(Guid userId, string token, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return false;
        }

        var result = await users.ConfirmEmailAsync(user, token);
        return result.Succeeded;
    }

    public async Task<PasswordCheckResult> CheckPasswordAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            // Aceeași durată ca la o parolă verificată, ca să nu se poată afla ce adrese au cont.
            _ = passwordHasher.HashPassword(TimingDummy, password);
            return new PasswordCheckResult.InvalidCredentials();
        }

        if (await users.IsLockedOutAsync(user))
        {
            return new PasswordCheckResult.LockedOut(user.LockoutEnd!.Value);
        }

        if (!await users.CheckPasswordAsync(user, password))
        {
            // La a 5-a greșeală la rând, Identity blochează contul pentru 15 minute.
            await users.AccessFailedAsync(user);
            return new PasswordCheckResult.InvalidCredentials();
        }

        await users.ResetAccessFailedCountAsync(user);

        return user.EmailConfirmed
            ? new PasswordCheckResult.Success(ToAccount(user))
            : new PasswordCheckResult.EmailNotConfirmed();
    }

    public async Task<string> CreatePasswordResetTokenAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("Contul nu există.");
        return await users.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<PasswordResetResult> ResetPasswordAsync(
        Guid userId, string token, string newPassword, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return new PasswordResetResult.InvalidToken();
        }

        // Resetarea schimbă și „security stamp”-ul, deci token-ul nu mai poate fi folosit a doua oară.
        var result = await users.ResetPasswordAsync(user, token, newPassword);
        if (!result.Succeeded)
        {
            return result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken))
                ? new PasswordResetResult.InvalidToken()
                : new PasswordResetResult.Invalid(IdentityErrors.ToValidationErrors(result.Errors));
        }

        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            await users.UpdateAsync(user);
        }

        return new PasswordResetResult.Success();
    }

    public async Task<Account> SignInWithGoogleAsync(GoogleIdentity identity, CancellationToken cancellationToken)
    {
        // Două cereri simultane pentru aceeași identitate nouă: una câștigă, cealaltă prinde conflictul pe un
        // index unic și reia căutarea, care găsește acum contul legat (design.md, decizia 3).
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await SignInWithGoogleOnceAsync(identity, cancellationToken);
            }
            catch (GoogleLinkConflictException) when (attempt < 3)
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    private async Task<Account> SignInWithGoogleOnceAsync(GoogleIdentity identity, CancellationToken cancellationToken)
    {
        var linked = await users.FindByLoginAsync(GoogleProvider, identity.Subject);
        if (linked is not null)
        {
            // Recunoaștem contul după ID-ul Google, nu după email: emailul contului Google se poate schimba.
            return ToAccount(linked);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var user = await users.FindByEmailAsync(identity.Email);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    Id = Guid.CreateVersion7(),
                    UserName = identity.Email,
                    Email = identity.Email,
                    EmailConfirmed = true, // Google a verificat adresa
                    DisplayName = GoogleDisplayName(identity),
                    CreatedAt = clock.GetUtcNow(),
                };
                EnsureSucceeded(await users.CreateAsync(user)); // fără parolă
            }
            else if (!user.EmailConfirmed)
            {
                // Altcineva ar fi putut crea acest cont neconfirmat pe emailul persoanei, cu o parolă știută de el.
                // Parola se șterge, iar noul security stamp invalidează linkurile de confirmare și resetare trimise
                // înainte (design.md, decizia 4).
                if (await users.HasPasswordAsync(user))
                {
                    EnsureSucceeded(await users.RemovePasswordAsync(user));
                }

                user.EmailConfirmed = true;
                EnsureSucceeded(await users.UpdateSecurityStampAsync(user));
            }

            EnsureSucceeded(await users.AddLoginAsync(user, new UserLoginInfo(GoogleProvider, identity.Subject, GoogleProvider)));
            await transaction.CommitAsync(cancellationToken);
            return ToAccount(user);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new GoogleLinkConflictException();
        }
    }

    /// <summary>Numele din contul Google sau, dacă lipsește, partea din fața lui „@”; cel mult 100 de caractere.</summary>
    private static string GoogleDisplayName(GoogleIdentity identity)
    {
        var name = string.IsNullOrWhiteSpace(identity.Name) ? identity.Email.Split('@')[0] : identity.Name.Trim();
        return name.Length <= ApplicationUserConfiguration.DisplayNameMaxLength
            ? name
            : name[..ApplicationUserConfiguration.DisplayNameMaxLength];
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        // Erori care înseamnă „altă cerere a făcut-o deja”: se reia căutarea.
        if (result.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                or nameof(IdentityErrorDescriber.DuplicateUserName)
                or nameof(IdentityErrorDescriber.LoginAlreadyAssociated)
                or nameof(IdentityErrorDescriber.ConcurrencyFailure)))
        {
            throw new GoogleLinkConflictException();
        }

        // Doar codurile, fără date personale.
        throw new InvalidOperationException(
            "Contul Google nu a putut fi salvat: " + string.Join(", ", result.Errors.Select(e => e.Code)));
    }

    private sealed class GoogleLinkConflictException : Exception;

    private static Account ToAccount(ApplicationUser user) =>
        new(user.Id, user.Email!, user.DisplayName, user.EmailConfirmed);
}
