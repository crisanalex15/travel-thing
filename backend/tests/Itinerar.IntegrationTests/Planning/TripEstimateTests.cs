using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Itinerar.Application.Abstractions.FuelPrices;
using Itinerar.Application.Abstractions.Planning;
using Itinerar.Domain.FuelPrices;
using Itinerar.Infrastructure.Persistence;
using Itinerar.IntegrationTests.FuelPrices;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Itinerar.IntegrationTests.Planning;

[Collection(ApiCollection.Name)]
public class TripEstimateTests(ItinerarApiFactory factory)
{
    private static readonly Uri Endpoint = new("/api/trip-plans/estimate", UriKind.Relative);
    private static readonly DateOnly Departure = new(2027, 7, 1);

    /// <summary>Arad → Deva → Sibiu → Arad, 2.500 km (ca în exemplul din spec), trei porțiuni.</summary>
    private static readonly Route ThreeLegs = new(
        2_500_000,
        TimeSpan.FromMinutes(1500),
        "polilinie",
        [new RouteLeg(150_000, TimeSpan.FromMinutes(100), "a"), new RouteLeg(128_000, TimeSpan.FromMinutes(90), "b"), new RouteLeg(2_222_000, TimeSpan.FromMinutes(1310), "c")]);

    private static object Point(string name, double lat, double lng) => new { name, lat, lng };

    private static Dictionary<string, object?> Plan(int stops = 2) => new()
    {
        ["start"] = Point("Arad", 46.1866, 21.3123),
        ["stops"] = new[] { Point("Deva", 45.8667, 22.9), Point("Sibiu", 45.7983, 24.1256) }
            .Concat(Enumerable.Range(0, Math.Max(0, stops - 2)).Select(i => Point($"Oprire {i}", 45.5, 23.0 + i * 0.01)))
            .Take(stops)
            .ToArray(),
        ["end"] = Point("Arad", 46.1866, 21.3123),
        ["fuelType"] = "benzina",
        ["consumption"] = 7m,
        ["people"] = 4,
        ["departureDate"] = Departure.ToString("yyyy-MM-dd"),
        ["returnDate"] = Departure.AddDays(4).ToString("yyyy-MM-dd"),
        ["hasValidVignette"] = true,
    };

    private async Task ArrangeAsync(decimal? benzinaPrice = 7.50m)
    {
        factory.Routes.Reset();
        factory.Routes.NextRoute = ThreeLegs;
        await factory.ClearFuelPricesAsync();
        if (benzinaPrice is { } price)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var store = scope.ServiceProvider.GetRequiredService<IFuelPriceStore>();
            await store.SaveNationalAsync(FuelType.Benzina, price, DateOnly.FromDateTime(DateTime.UtcNow), DateTimeOffset.UtcNow, default);
            await store.ReplaceCountyAsync(FuelType.Benzina, [
                new CountyFuelPrice(FuelType.Benzina, "Arad", 7.20m, 30, DateTimeOffset.UtcNow),
                new CountyFuelPrice(FuelType.Benzina, "Cluj", 7.90m, 30, DateTimeOffset.UtcNow),
            ], default);
        }
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> PostAsync(object plan)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(Endpoint, plan);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (response.StatusCode, body);
    }

    [Fact]
    public async Task Traseu_dus_intors_cu_opriri_fara_cont()
    {
        await ArrangeAsync();

        var (status, body) = await PostAsync(Plan());

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(["Arad", "Deva", "Sibiu", "Arad"], factory.Routes.LastPoints!.Select(p => p.Name));
        var route = body.GetProperty("route");
        Assert.Equal(2500m, route.GetProperty("distanceKm").GetDecimal());
        Assert.Equal(2_500_000, route.GetProperty("distanceMeters").GetInt32());
        Assert.Equal(1500, route.GetProperty("durationMinutes").GetInt32());
        Assert.Equal("polilinie", route.GetProperty("polyline").GetString());
        Assert.Equal(3, route.GetProperty("legs").GetArrayLength());
        Assert.Equal(128m, route.GetProperty("legs")[1].GetProperty("distanceKm").GetDecimal());
        Assert.Equal("c", route.GetProperty("legs")[2].GetProperty("polyline").GetString());

        var fuel = body.GetProperty("fuel");
        Assert.Equal(175m, fuel.GetProperty("liters").GetDecimal());
        Assert.Equal(7.50m, fuel.GetProperty("pricePerLiter").GetDecimal());
        Assert.Equal("average", fuel.GetProperty("priceSource").GetString());
        Assert.Equal(1312.50m, fuel.GetProperty("cost").GetDecimal());
        Assert.Equal(1260m, fuel.GetProperty("costMin").GetDecimal());
        Assert.Equal(1382.50m, fuel.GetProperty("costMax").GetDecimal());
        Assert.False(fuel.GetProperty("consumptionIsEstimate").GetBoolean());
        Assert.False(fuel.GetProperty("missingPrice").GetBoolean());

        Assert.Equal(0m, body.GetProperty("vignette").GetProperty("cost").GetDecimal());
        Assert.Equal(1312.50m, body.GetProperty("total").GetDecimal());
        Assert.Equal(328.13m, body.GetProperty("perPerson").GetDecimal());
    }

    [Fact]
    public async Task Pret_dat_de_persoana()
    {
        await ArrangeAsync();
        var plan = Plan();
        plan["fuelPrice"] = 8m;

        var (_, body) = await PostAsync(plan);

        var fuel = body.GetProperty("fuel");
        Assert.Equal("manual", fuel.GetProperty("priceSource").GetString());
        Assert.Equal(1400m, fuel.GetProperty("cost").GetDecimal());
        Assert.Equal(JsonValueKind.Null, fuel.GetProperty("costMin").ValueKind);
    }

    [Fact]
    public async Task Fara_pret_disponibil_traseul_vine_fara_cost()
    {
        await ArrangeAsync(benzinaPrice: null);

        var (status, body) = await PostAsync(Plan());

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.True(body.GetProperty("fuel").GetProperty("missingPrice").GetBoolean());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("fuel").GetProperty("cost").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("total").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("perPerson").ValueKind);
        Assert.Equal(2500m, body.GetProperty("route").GetProperty("distanceKm").GetDecimal());
    }

    [Fact]
    public async Task Consum_necunoscut_SUV_motorina()
    {
        await ArrangeAsync();
        var plan = Plan();
        plan.Remove("consumption");
        plan["carType"] = "suv";
        plan["fuelType"] = "motorina";
        plan["fuelPrice"] = 9m;

        var (_, body) = await PostAsync(plan);

        var fuel = body.GetProperty("fuel");
        Assert.Equal(7.0m, fuel.GetProperty("consumption").GetDecimal());
        Assert.True(fuel.GetProperty("consumptionIsEstimate").GetBoolean());
    }

    [Theory]
    [InlineData("euroVI", 30)]
    [InlineData("euroUpToIII", 39)]
    public async Task Calatorie_de_5_zile_fara_rovinieta(string emissionClass, decimal price)
    {
        await ArrangeAsync();
        var plan = Plan();
        plan["hasValidVignette"] = false;
        plan["emissionClass"] = emissionClass;

        var (_, body) = await PostAsync(plan);

        var vignette = body.GetProperty("vignette");
        Assert.Equal(5, vignette.GetProperty("days").GetInt32());
        Assert.Equal("10 zile", vignette.GetProperty("variant").GetString());
        Assert.Equal(price, vignette.GetProperty("cost").GetDecimal());
        Assert.Equal(1312.50m + price, body.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task Prea_multe_opriri()
    {
        await ArrangeAsync();

        var (status, body) = await PostAsync(Plan(stops: 11));

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.True(body.GetProperty("errors").TryGetProperty("stops", out _));
        Assert.Equal(0, factory.Routes.Calls);
    }

    [Fact]
    public async Task Zece_opriri_sunt_permise()
    {
        await ArrangeAsync();

        var (status, _) = await PostAsync(Plan(stops: 10));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(12, factory.Routes.LastPoints!.Count);
    }

    [Theory]
    [InlineData(-1, "returnDate")]
    [InlineData(60, "returnDate")]
    public async Task Perioada_invalida(int returnOffset, string field)
    {
        await ArrangeAsync();
        var plan = Plan();
        plan["returnDate"] = Departure.AddDays(returnOffset).ToString("yyyy-MM-dd");

        var (status, body) = await PostAsync(plan);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Theory]
    [InlineData("people", 0, "people")]
    [InlineData("people", 10, "people")]
    [InlineData("consumption", null, "carType")]
    [InlineData("fuelPrice", 0.5, "fuelPrice")]
    [InlineData("start", null, "Start")]
    public async Task Valori_invalide(string key, object? value, string field)
    {
        await ArrangeAsync();
        var plan = Plan();
        plan[key] = value is double d ? (decimal)d : value;

        var (status, body) = await PostAsync(plan);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        var errors = body.GetProperty("errors").EnumerateObject().Select(e => e.Name).ToArray();
        Assert.Contains(errors, e => e.Equals(field, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Traseu_imposibil()
    {
        await ArrangeAsync();
        factory.Routes.NextRoute = null;

        var (status, body) = await PostAsync(Plan());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        Assert.Equal("RouteNotFound", body.GetProperty("type").GetString());
        Assert.False(body.TryGetProperty("fuel", out _));
    }

    [Fact]
    public async Task Fara_cheie_de_server_planificarea_nu_e_disponibila()
    {
        await ArrangeAsync();
        factory.Routes.IsConfigured = false;

        var (status, _) = await PostAsync(Plan());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal(0, factory.Routes.Calls);
    }

    [Fact]
    public async Task Calculul_nu_scrie_nimic_in_baza()
    {
        await ArrangeAsync();
        var before = await CountAllRowsAsync();

        var (status, _) = await PostAsync(Plan());

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(before, await CountAllRowsAsync());
    }

    private async Task<Dictionary<string, long>> CountAllRowsAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ItinerarDbContext>();
        var tables = db.Model.GetEntityTypes().Select(t => t.GetTableName()).OfType<string>().Distinct();
        var counts = new Dictionary<string, long>();
        foreach (var table in tables)
        {
#pragma warning disable EF1002 // Numele tabelelor vin din modelul EF, nu de la utilizator.
            counts[table] = await db.Database.SqlQueryRaw<long>($"SELECT count(*) AS \"Value\" FROM \"{table}\"").SingleAsync();
#pragma warning restore EF1002
        }

        return counts;
    }
}
