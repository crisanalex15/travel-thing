using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Itinerar.Api.Contracts.Auth;

[JsonConverter(typeof(JsonStringEnumConverter<ClientKind>))]
public enum ClientKind
{
    [JsonStringEnumMemberName("web")]
    Web,

    [JsonStringEnumMemberName("mobile")]
    Mobile,
}

public sealed record LoginRequest
{
    [Required(ErrorMessage = "Adresa de email este obligatorie.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Parola este obligatorie.")]
    public string Password { get; init; } = string.Empty;

    /// <summary>„web” (refresh token în cookie httpOnly) sau „mobile” (refresh token în răspuns).</summary>
    [Required(ErrorMessage = "Tipul clientului este obligatoriu: web sau mobile.")]
    public ClientKind? ClientType { get; init; }
}

/// <summary>Login cu Google: ID token-ul primit de aplicație de la Google (Google Identity Services pe web).</summary>
public sealed record GoogleLoginRequest
{
    /// <summary>Un ID token Google are de obicei sub 2 KB; limita oprește corpurile uriașe.</summary>
    public const int MaxIdTokenLength = 4096;

    [Required(ErrorMessage = "ID token-ul Google este obligatoriu.")]
    [MaxLength(MaxIdTokenLength, ErrorMessage = "ID token-ul Google este prea lung.")]
    public string IdToken { get; init; } = string.Empty;

    /// <summary>„web” (refresh token în cookie httpOnly) sau „mobile” (refresh token în răspuns).</summary>
    [Required(ErrorMessage = "Tipul clientului este obligatoriu: web sau mobile.")]
    public ClientKind? ClientType { get; init; }
}

/// <summary>Pentru aplicația mobilă; web-ul trimite refresh token-ul în cookie.</summary>
public sealed record RefreshTokenRequest
{
    public string? RefreshToken { get; init; }
}

/// <summary>
/// Răspunsul la login și refresh. <see cref="RefreshToken"/> apare doar pentru clientul mobil;
/// pe web e trimis doar în cookie-ul httpOnly.
/// </summary>
public sealed record SessionResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);

public sealed record MeResponse(Guid Id, string Email, string DisplayName);
