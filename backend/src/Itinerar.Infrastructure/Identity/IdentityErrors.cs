using Microsoft.AspNetCore.Identity;

namespace Itinerar.Infrastructure.Identity;

/// <summary>Traduce erorile Identity în erori de validare, în română, grupate pe câmp.</summary>
internal static class IdentityErrors
{
    public static IReadOnlyDictionary<string, string[]> ToValidationErrors(IEnumerable<IdentityError> errors) =>
        errors
            .Select(e => (Field: FieldFor(e.Code), Message: MessageFor(e)))
            .GroupBy(e => e.Field)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Message).Distinct().ToArray());

    private static string FieldFor(string code) => code switch
    {
        _ when code.StartsWith("Password", StringComparison.Ordinal) => "password",
        _ when code.Contains("Email", StringComparison.Ordinal) || code.Contains("UserName", StringComparison.Ordinal) => "email",
        _ => string.Empty,
    };

    private static string MessageFor(IdentityError error) => error.Code switch
    {
        nameof(IdentityErrorDescriber.PasswordTooShort) => "Parola trebuie să aibă cel puțin 10 caractere.",
        nameof(IdentityErrorDescriber.InvalidEmail) or nameof(IdentityErrorDescriber.InvalidUserName) => "Adresa de email nu este validă.",
        nameof(IdentityErrorDescriber.InvalidToken) => "Linkul este invalid sau a expirat.",
        _ => error.Description,
    };
}
