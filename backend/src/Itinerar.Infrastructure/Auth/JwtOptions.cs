using System.ComponentModel.DataAnnotations;

namespace Itinerar.Infrastructure.Auth;

/// <summary>Emiterea și validarea token-urilor de acces (design.md, decizia 4).</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>Cheia HS256. Stă doar în secrete; minimum 32 de caractere (256 de biți).</summary>
    [Required(ErrorMessage = "Lipsește cheia de semnare JWT (Jwt:SigningKey). Setează-o cu dotnet user-secrets.")]
    [MinLength(32, ErrorMessage = "Cheia de semnare JWT (Jwt:SigningKey) trebuie să aibă cel puțin 32 de caractere.")]
    public string SigningKey { get; init; } = string.Empty;

    /// <summary>Durata token-ului de acces: cel mult 15 minute (specificația „conturi”).</summary>
    [Range(typeof(TimeSpan), "00:01:00", "00:15:00")]
    public TimeSpan AccessTokenLifetime { get; init; } = TimeSpan.FromMinutes(15);
}
