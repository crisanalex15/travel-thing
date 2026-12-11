using Itinerar.Application.Abstractions.Accounts;
using Itinerar.Application.Abstractions.Google;
using Itinerar.Application.Abstractions.Sessions;

namespace Itinerar.UnitTests.Sessions;

internal sealed class StubAccounts(PasswordCheckResult check, Account account) : IAccountStore
{
    public Task<PasswordCheckResult> CheckPasswordAsync(string email, string password, CancellationToken cancellationToken) =>
        Task.FromResult(check);

    public Task<Account?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<Account?>(userId == account.Id ? account : null);

    public Task<Account?> FindByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<RegistrationResult> RegisterAsync(string email, string password, string displayName, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<string> CreateEmailConfirmationTokenAsync(Guid userId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<bool> ConfirmEmailAsync(Guid userId, string token, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<string> CreatePasswordResetTokenAsync(Guid userId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<PasswordResetResult> ResetPasswordAsync(Guid userId, string token, string newPassword, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public List<GoogleIdentity> GoogleSignIns { get; } = [];

    public Task<Account> SignInWithGoogleAsync(GoogleIdentity identity, CancellationToken cancellationToken)
    {
        GoogleSignIns.Add(identity);
        return Task.FromResult(account);
    }
}

internal sealed class StubIssuer(DateTimeOffset now) : IAccessTokenIssuer
{
    public AccessToken Issue(Account account) => new($"jwt-{account.Id}", now.AddMinutes(15));
}

internal sealed class StubGoogleValidator(GoogleTokenValidation result) : IGoogleIdTokenValidator
{
    public static StubGoogleValidator Unused { get; } = new(new GoogleTokenValidation.NotConfigured());

    public Task<GoogleTokenValidation> ValidateAsync(string idToken, CancellationToken cancellationToken) =>
        Task.FromResult(result);
}
