using Itinerar.Application.Abstractions.Accounts;
using Itinerar.Application.Abstractions.Email;
using Itinerar.Application.Abstractions.Sessions;
using Itinerar.Domain.Sessions;

namespace Itinerar.Application.Accounts;

/// <summary>Cazurile de utilizare pentru cont: creare, confirmare, recuperarea parolei (specificația „conturi”).</summary>
public sealed class AccountService(
    IAccountStore accounts,
    IEmailSender emailSender,
    AccountEmails emails,
    IRefreshTokenStore refreshTokens,
    TimeProvider clock)
{
    /// <summary>
    /// Înregistrează un cont. Rezultatul vizibil e același dacă emailul era deja folosit:
    /// diferă doar emailul primit de proprietarul adresei.
    /// </summary>
    public async Task<RegisterOutcome> RegisterAsync(
        string email, string password, string displayName, CancellationToken cancellationToken)
    {
        var result = await accounts.RegisterAsync(email.Trim(), password, displayName.Trim(), cancellationToken);

        switch (result)
        {
            case RegistrationResult.Created(var account):
                await SendConfirmationAsync(account, cancellationToken);
                return RegisterOutcome.Accepted;

            case RegistrationResult.AlreadyExists(var account):
                await emailSender.SendAsync(emails.AccountAlreadyExists(account.Email, account.DisplayName), cancellationToken);
                return RegisterOutcome.Accepted;

            case RegistrationResult.Invalid(var errors):
                return RegisterOutcome.Rejected(errors);

            default:
                throw new InvalidOperationException($"Rezultat necunoscut: {result}");
        }
    }

    /// <summary>
    /// Confirmă emailul. Un link pentru un cont deja confirmat e tratat ca link folosit, deci invalid.
    /// </summary>
    public async Task<bool> ConfirmEmailAsync(Guid userId, string token, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByIdAsync(userId, cancellationToken);
        if (account is null || account.EmailConfirmed)
        {
            return false;
        }

        return await accounts.ConfirmEmailAsync(userId, token, cancellationToken);
    }

    /// <summary>Retrimite linkul doar pentru un cont existent și neconfirmat; răspunsul nu diferă.</summary>
    public async Task ResendConfirmationAsync(string email, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByEmailAsync(email.Trim(), cancellationToken);
        if (account is { EmailConfirmed: false })
        {
            await SendConfirmationAsync(account, cancellationToken);
        }
    }

    /// <summary>Trimite linkul de resetare dacă adresa are cont; răspunsul nu diferă.</summary>
    public async Task ForgotPasswordAsync(string email, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByEmailAsync(email.Trim(), cancellationToken);
        if (account is null)
        {
            return;
        }

        var token = await accounts.CreatePasswordResetTokenAsync(account.Id, cancellationToken);
        await emailSender.SendAsync(
            emails.PasswordReset(account.Email, account.DisplayName, account.Id, token), cancellationToken);
    }

    /// <summary>Schimbă parola pe baza linkului și închide toate sesiunile existente ale contului.</summary>
    public async Task<PasswordResetResult> ResetPasswordAsync(
        Guid userId, string token, string newPassword, CancellationToken cancellationToken)
    {
        var result = await accounts.ResetPasswordAsync(userId, token, newPassword, cancellationToken);
        if (result is PasswordResetResult.Success)
        {
            await refreshTokens.RevokeAllForUserAsync(userId, RevocationReason.PasswordReset, clock.GetUtcNow(), cancellationToken);
        }

        return result;
    }

    public Task<Account?> FindAsync(Guid userId, CancellationToken cancellationToken) =>
        accounts.FindByIdAsync(userId, cancellationToken);

    private async Task SendConfirmationAsync(Account account, CancellationToken cancellationToken)
    {
        var token = await accounts.CreateEmailConfirmationTokenAsync(account.Id, cancellationToken);
        await emailSender.SendAsync(
            emails.EmailConfirmation(account.Email, account.DisplayName, account.Id, token), cancellationToken);
    }
}

public sealed record RegisterOutcome(IReadOnlyDictionary<string, string[]>? Errors)
{
    public static RegisterOutcome Accepted { get; } = new((IReadOnlyDictionary<string, string[]>?)null);

    public bool IsAccepted => Errors is null;

    public static RegisterOutcome Rejected(IReadOnlyDictionary<string, string[]> errors) => new(errors);
}
