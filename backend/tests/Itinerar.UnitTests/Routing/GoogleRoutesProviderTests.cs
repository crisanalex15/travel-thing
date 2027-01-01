using System.Net;
using System.Text;
using System.Text.Json;
using Itinerar.Application.Abstractions.Planning;
using Itinerar.Infrastructure.Routing;
using Microsoft.Extensions.Options;

namespace Itinerar.UnitTests.Routing;

public class GoogleRoutesProviderTests
{
    private static readonly RoutePoint[] AradDevaSibiuArad =
    [
        new("Arad", 46.1866, 21.3123),
        new("Deva", 45.8667, 22.9),
        new("Sibiu", 45.7983, 24.1256),
        new("Arad", 46.1866, 21.3123),
    ];

    private const string ThreeLegs = """
        {"routes":[{"distanceMeters":556000,"duration":"23400s","polyline":{"encodedPolyline":"abc\\def"},
          "legs":[{"distanceMeters":150000,"duration":"6000s","polyline":{"encodedPolyline":"dus1"}},{"distanceMeters":128000,"duration":"5400.5s","polyline":{"encodedPolyline":"dus2"}},{"distanceMeters":278000,"duration":"12000s","polyline":{"encodedPolyline":"intors"}}]}]}
        """;

    private readonly FakeHandler _handler = new();

    private GoogleRoutesProvider Provider(string? key = "cheie-test") =>
        new(new HttpClient(_handler), Options.Create(new GoogleMapsOptions { ServerApiKey = key }));

    [Fact]
    public async Task Cererea_are_cheia_masca_si_punctele_in_ordine()
    {
        _handler.Respond(ThreeLegs);

        await Provider().ComputeRouteAsync(AradDevaSibiuArad, default);

        var request = _handler.Request!;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(GoogleRoutesProvider.Endpoint, request.RequestUri);
        Assert.Equal("cheie-test", request.Headers.GetValues("X-Goog-Api-Key").Single());
        Assert.Equal(GoogleRoutesProvider.FieldMask, request.Headers.GetValues("X-Goog-FieldMask").Single());

        using var body = JsonDocument.Parse(_handler.Body!);
        var root = body.RootElement;
        Assert.Equal("DRIVE", root.GetProperty("travelMode").GetString());
        Assert.Equal("TRAFFIC_UNAWARE", root.GetProperty("routingPreference").GetString());
        Assert.Equal(46.1866, root.GetProperty("origin").GetProperty("location").GetProperty("latLng").GetProperty("latitude").GetDouble());
        Assert.Equal(21.3123, root.GetProperty("destination").GetProperty("location").GetProperty("latLng").GetProperty("longitude").GetDouble());
        var intermediates = root.GetProperty("intermediates").EnumerateArray()
            .Select(i => i.GetProperty("location").GetProperty("latLng").GetProperty("longitude").GetDouble())
            .ToArray();
        Assert.Equal([22.9, 24.1256], intermediates);
    }

    [Fact]
    public async Task Raspunsul_devine_distanta_durata_linia_si_portiunile()
    {
        _handler.Respond(ThreeLegs);

        var route = await Provider().ComputeRouteAsync(AradDevaSibiuArad, default);

        Assert.NotNull(route);
        Assert.Equal(556_000, route.DistanceMeters);
        Assert.Equal(TimeSpan.FromSeconds(23400), route.Duration);
        Assert.Equal("abc\\def", route.Polyline);
        Assert.Equal(3, route.Legs.Count);
        Assert.Equal(128_000, route.Legs[1].DistanceMeters);
        Assert.Equal(TimeSpan.FromSeconds(5400.5), route.Legs[1].Duration);
        Assert.Equal(["dus1", "dus2", "intors"], route.Legs.Select(l => l.Polyline));
    }

    [Fact]
    public async Task Fara_rute_rezultatul_e_null()
    {
        _handler.Respond("{}");

        Assert.Null(await Provider().ComputeRouteAsync(AradDevaSibiuArad, default));
    }

    [Fact]
    public async Task O_portiune_de_zero_metri_lipseste_din_raspuns_si_devine_zero()
    {
        _handler.Respond("""{"routes":[{"distanceMeters":10,"duration":"5s","legs":[{}]}]}""");

        var route = await Provider().ComputeRouteAsync(AradDevaSibiuArad[..2], default);

        Assert.Equal(0, route!.Legs[0].DistanceMeters);
        Assert.Equal(TimeSpan.Zero, route.Legs[0].Duration);
        Assert.Equal(string.Empty, route.Legs[0].Polyline);
        Assert.Equal(string.Empty, route.Polyline);
    }

    [Fact]
    public async Task O_eroare_Google_nu_e_ascunsa()
    {
        _handler.Respond("""{"error":{"code":403}}""", HttpStatusCode.Forbidden);

        await Assert.ThrowsAsync<HttpRequestException>(() => Provider().ComputeRouteAsync(AradDevaSibiuArad, default));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Fara_cheie_nu_e_configurat(string? key) => Assert.False(Provider(key).IsConfigured);

    private sealed class FakeHandler : HttpMessageHandler
    {
        private string _response = "{}";
        private HttpStatusCode _status = HttpStatusCode.OK;

        public HttpRequestMessage? Request { get; private set; }

        public string? Body { get; private set; }

        public void Respond(string json, HttpStatusCode status = HttpStatusCode.OK)
        {
            _response = json;
            _status = status;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(_status) { Content = new StringContent(_response, Encoding.UTF8, "application/json") };
        }
    }
}
