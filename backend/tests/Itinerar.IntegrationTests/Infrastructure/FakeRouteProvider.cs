using Itinerar.Application.Abstractions.Planning;

namespace Itinerar.IntegrationTests.Infrastructure;

/// <summary>Înlocuiește Google Routes în teste: întoarce traseul setat și ține minte punctele primite.</summary>
public sealed class FakeRouteProvider : IRouteProvider
{
    public bool IsConfigured { get; set; } = true;

    /// <summary>Traseul întors; null simulează „fără drum cu mașina”.</summary>
    public Route? NextRoute { get; set; }

    public IReadOnlyList<RoutePoint>? LastPoints { get; private set; }

    public int Calls { get; private set; }

    public void Reset()
    {
        IsConfigured = true;
        NextRoute = null;
        LastPoints = null;
        Calls = 0;
    }

    public Task<Route?> ComputeRouteAsync(IReadOnlyList<RoutePoint> points, CancellationToken cancellationToken)
    {
        Calls++;
        LastPoints = points;
        return Task.FromResult(NextRoute);
    }
}
