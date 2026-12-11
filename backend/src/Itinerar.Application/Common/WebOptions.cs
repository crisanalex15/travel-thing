using System.ComponentModel.DataAnnotations;

namespace Itinerar.Application.Common;

/// <summary>
/// Aplicația web: linkurile din emailuri duc aici, iar API-ul acceptă cereri cu credențiale doar de la această origine.
/// </summary>
public sealed class WebOptions
{
    public const string SectionName = "Web";

    /// <summary>Adresa de bază a aplicației web, de ex. http://localhost:5173.</summary>
    [Required, Url]
    public string BaseUrl { get; init; } = string.Empty;
}
