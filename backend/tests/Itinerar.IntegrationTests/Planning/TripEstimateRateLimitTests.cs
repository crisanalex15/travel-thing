using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Itinerar.Application.Abstractions.Planning;
using Itinerar.IntegrationTests.Infrastructure;

namespace Itinerar.IntegrationTests.Planning;

[Collection(ApiCollection.Name)]
public class TripEstimateRateLimitTests(ItinerarApiFactory factory)
{
    private static readonly object Plan = new
    {
        start = new { name = "Arad", lat = 46.1866, lng = 21.3123 },
        end = new { name = "Deva", lat = 45.8667, lng = 22.9 },
        fuelType = "benzina",
        consumption = 7m,
        fuelPrice = 8m,
        people = 2,
        departureDate = "2027-07-01",
        returnDate = "2027-07-02",
        hasValidVignette = true,
    };

    [Fact]
    public async Task Limita_depasita_primeste_429_cu_Retry_After()
    {
        factory.Routes.Reset();
        factory.Routes.NextRoute = new Route(150_000, TimeSpan.FromMinutes(100), "p", [new RouteLeg(150_000, TimeSpan.FromMinutes(100), "p")]);
        using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:TripEstimate:PermitLimit", "3"));
        using var client = limited.CreateClient();
        var endpoint = new Uri("/api/trip-plans/estimate", UriKind.Relative);

        for (var i = 0; i < 3; i++)
        {
            using var ok = await client.PostAsJsonAsync(endpoint, Plan);
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }

        using var rejected = await client.PostAsJsonAsync(endpoint, Plan);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        var retryAfter = int.Parse(rejected.Headers.GetValues("Retry-After").Single(), System.Globalization.CultureInfo.InvariantCulture);
        Assert.InRange(retryAfter, 1, 3600);
        var body = await rejected.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(429, body.GetProperty("status").GetInt32());
        Assert.Equal(retryAfter, body.GetProperty("retryAfterSeconds").GetInt32());
        Assert.Equal(3, factory.Routes.Calls);
    }
}
