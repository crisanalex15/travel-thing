namespace Itinerar.Application.Abstractions.Google;

/// <summary>
/// Verifică un ID token Google primit de la aplicația web sau Android (change-ul login-google, design.md, decizia 2).
/// Nu atinge conturile: spune doar cine e persoana, după Google.
/// </summary>
public interface IGoogleIdTokenValidator
{
    Task<GoogleTokenValidation> ValidateAsync(string idToken, CancellationToken cancellationToken);
}

/// <summary>
/// Identitatea Google: <see cref="Subject"/> e ID-ul stabil al contului Google („sub”),
/// iar <see cref="Email"/> e verificat de Google.
/// </summary>
public sealed record GoogleIdentity(string Subject, string Email, string? Name);

public abstract record GoogleTokenValidation
{
    private GoogleTokenValidation()
    {
    }

    public sealed record Valid(GoogleIdentity Identity) : GoogleTokenValidation;

    /// <summary>Semnătură, emitent, audiență sau expirare greșite, ori token ilizibil.</summary>
    public sealed record Invalid : GoogleTokenValidation;

    /// <summary>Token valid, dar Google nu a verificat emailul din el.</summary>
    public sealed record EmailNotVerified : GoogleTokenValidation;

    /// <summary>Nu e configurată nicio aplicație Google permisă.</summary>
    public sealed record NotConfigured : GoogleTokenValidation;
}
