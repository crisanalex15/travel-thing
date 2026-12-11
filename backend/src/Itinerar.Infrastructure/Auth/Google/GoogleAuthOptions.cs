using System.ComponentModel.DataAnnotations;

namespace Itinerar.Infrastructure.Auth.Google;

/// <summary>Autentificarea cu Google (change-ul login-google, design.md, decizia 7).</summary>
public sealed class GoogleAuthOptions : IValidatableObject
{
    public const string SectionName = "Google";

    /// <summary>
    /// OAuth Client ID-urile aplicațiilor Itinerar (web, Android) pentru care acceptăm ID token-uri.
    /// Nu sunt secrete. Lista goală oprește login-ul cu Google.
    /// </summary>
    public string[] ClientIds { get; set; } = [];

    public bool IsEnabled => ClientIds.Length > 0;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ClientIds.Any(string.IsNullOrWhiteSpace))
        {
            yield return new ValidationResult(
                "Google:ClientIds conține o valoare goală.", [nameof(ClientIds)]);
        }
    }
}
