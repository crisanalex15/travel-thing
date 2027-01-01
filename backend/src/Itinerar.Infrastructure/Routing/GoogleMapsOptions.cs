namespace Itinerar.Infrastructure.Routing;

public sealed class GoogleMapsOptions
{
    public const string SectionName = "GoogleMaps";

    /// <summary>Cheia „API Routes Key”, doar în user-secrets. Fără ea, planificarea răspunde 503.</summary>
    public string? ServerApiKey { get; set; }
}
