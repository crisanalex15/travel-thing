using System.Globalization;
using System.Net.Http.Json;
using Itinerar.Application.Abstractions.Planning;
using Microsoft.Extensions.Options;

namespace Itinerar.Infrastructure.Routing;

/// <summary>
/// Traseul prin Google Routes API, nivelul Essentials: fără trafic și cel mult 10 puncte intermediare (design, decizia 4).
/// </summary>
public sealed class GoogleRoutesProvider(HttpClient http, IOptions<GoogleMapsOptions> options) : IRouteProvider
{
    public static readonly Uri Endpoint = new("https://routes.googleapis.com/directions/v2:computeRoutes");

    /// <summary>Doar câmpurile folosite: Google taxează după masca de câmpuri.</summary>
    public const string FieldMask =
        "routes.distanceMeters,routes.duration,routes.polyline.encodedPolyline,routes.legs.distanceMeters,routes.legs.duration,routes.legs.polyline.encodedPolyline";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Value.ServerApiKey);

    public async Task<Route?> ComputeRouteAsync(IReadOnlyList<RoutePoint> points, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count < 2)
        {
            throw new ArgumentException("Un traseu are nevoie de plecare și sosire.", nameof(points));
        }

        if (!IsConfigured)
        {
            throw new InvalidOperationException("GoogleMaps:ServerApiKey lipsește.");
        }

        var body = new ComputeRoutesRequest(
            Waypoint.From(points[0]),
            Waypoint.From(points[^1]),
            [.. points.Skip(1).Take(points.Count - 2).Select(Waypoint.From)],
            TravelMode: "DRIVE",
            RoutingPreference: "TRAFFIC_UNAWARE",
            LanguageCode: "ro",
            Units: "METRIC");

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-Goog-Api-Key", options.Value.ServerApiKey);
        request.Headers.Add("X-Goog-FieldMask", FieldMask);

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ComputeRoutesResponse>(cancellationToken);

        // Fără drum cu mașina, Google răspunde 200 cu un obiect gol.
        var route = result?.Routes?.FirstOrDefault();
        if (route is null)
        {
            return null;
        }

        return new Route(
            route.DistanceMeters,
            ParseDuration(route.Duration),
            route.Polyline?.EncodedPolyline ?? string.Empty,
            [.. (route.Legs ?? []).Select(l => new RouteLeg(l.DistanceMeters, ParseDuration(l.Duration), l.Polyline?.EncodedPolyline ?? string.Empty))]);
    }

    /// <summary>Durata vine ca „1234s”; un câmp lipsă înseamnă 0 (valorile implicite nu se trimit).</summary>
    internal static TimeSpan ParseDuration(string? duration) =>
        string.IsNullOrEmpty(duration)
            ? TimeSpan.Zero
            : TimeSpan.FromSeconds(double.Parse(duration.TrimEnd('s'), NumberStyles.Float, CultureInfo.InvariantCulture));

    private sealed record ComputeRoutesRequest(
        Waypoint Origin,
        Waypoint Destination,
        IReadOnlyList<Waypoint> Intermediates,
        string TravelMode,
        string RoutingPreference,
        string LanguageCode,
        string Units);

    private sealed record Waypoint(WaypointLocation Location)
    {
        public static Waypoint From(RoutePoint point) =>
            new(new WaypointLocation(new LatLng(point.Latitude, point.Longitude)));
    }

    private sealed record WaypointLocation(LatLng LatLng);

    private sealed record LatLng(double Latitude, double Longitude);

    private sealed record ComputeRoutesResponse(IReadOnlyList<GoogleRoute>? Routes);

    private sealed record GoogleRoute(
        int DistanceMeters,
        string? Duration,
        GooglePolyline? Polyline,
        IReadOnlyList<GoogleLeg>? Legs);

    private sealed record GooglePolyline(string? EncodedPolyline);

    private sealed record GoogleLeg(int DistanceMeters, string? Duration, GooglePolyline? Polyline);
}
