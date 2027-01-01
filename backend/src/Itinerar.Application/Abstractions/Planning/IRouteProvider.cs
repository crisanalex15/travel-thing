namespace Itinerar.Application.Abstractions.Planning;

/// <summary>Calculează traseul cu mașina prin puncte, în ordine (Google Routes în producție).</summary>
public interface IRouteProvider
{
    /// <summary>Fals când lipsește cheia de server: planificarea răspunde 503.</summary>
    bool IsConfigured { get; }

    /// <summary>Traseul prin toate punctele, în ordine; null dacă nu există drum cu mașina.</summary>
    Task<Route?> ComputeRouteAsync(IReadOnlyList<RoutePoint> points, CancellationToken cancellationToken);
}

public sealed record RoutePoint(string Name, double Latitude, double Longitude, string? PlaceId = null);

/// <summary>Un traseu: distanța în metri, durata, linia codată pentru hartă și porțiunile dintre puncte.</summary>
public sealed record Route(int DistanceMeters, TimeSpan Duration, string Polyline, IReadOnlyList<RouteLeg> Legs);

public sealed record RouteLeg(int DistanceMeters, TimeSpan Duration, string Polyline);
