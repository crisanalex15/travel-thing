using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Itinerar.Application.Abstractions.FuelPrices;
using Itinerar.Domain.FuelPrices;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Itinerar.IntegrationTests.FuelPrices;

[Collection(ApiCollection.Name)]
public class FuelPricesEndpointTests(ItinerarApiFactory factory)
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    [Fact]
    public async Task Preturi_disponibile_cu_intervalul_judetean()
    {
        await factory.ClearFuelPricesAsync();
        await SeedAsync(async store =>
        {
            await store.SaveNationalAsync(FuelType.Benzina, 8.95m, Today.AddDays(-1), Now, default);
            await store.ReplaceCountyAsync(FuelType.Benzina, [
                new CountyFuelPrice(FuelType.Benzina, "Arad", 8.92m, 57, Now),
                new CountyFuelPrice(FuelType.Benzina, "Cluj", 9.10m, 80, Now),
            ], default);
            await store.ReplaceCountyAsync(FuelType.Gpl, [
                new CountyFuelPrice(FuelType.Gpl, "Arad", 4.20m, 20, Now),
                new CountyFuelPrice(FuelType.Gpl, "Cluj", 4.26m, 30, Now),
            ], default);
        });

        var prices = await GetPricesAsync();

        var benzina = prices["benzina"];
        Assert.Equal(8.95m, benzina.GetProperty("averagePrice").GetDecimal());
        Assert.Equal(8.92m, benzina.GetProperty("minPrice").GetDecimal());
        Assert.Equal(9.10m, benzina.GetProperty("maxPrice").GetDecimal());
        Assert.Equal(2, benzina.GetProperty("countyCount").GetInt32());
        Assert.Equal(Today.AddDays(-1).ToString("yyyy-MM-dd"), benzina.GetProperty("updatedAt").GetString());
        Assert.Equal("statistics", benzina.GetProperty("source").GetString());
        Assert.False(benzina.GetProperty("isStale").GetBoolean());

        var gpl = prices["gpl"];
        Assert.Equal(4.23m, gpl.GetProperty("averagePrice").GetDecimal());
        Assert.Equal("counties", gpl.GetProperty("source").GetString());
    }

    [Fact]
    public async Task Preturi_vechi_sunt_marcate()
    {
        await factory.ClearFuelPricesAsync();
        await SeedAsync(store => store.SaveNationalAsync(FuelType.Motorina, 9.80m, Today.AddDays(-4), Now.AddDays(-4), default));

        var prices = await GetPricesAsync();

        Assert.True(prices["motorina"].GetProperty("isStale").GetBoolean());
        Assert.Equal(9.80m, prices["motorina"].GetProperty("averagePrice").GetDecimal());
    }

    [Fact]
    public async Task Fara_preturi_valorile_lipsesc()
    {
        await factory.ClearFuelPricesAsync();

        var prices = await GetPricesAsync();

        Assert.Equal(["benzina", "motorina", "gpl", "benzinaPremium", "motorinaPremium"], prices.Keys);
        foreach (var price in prices.Values)
        {
            Assert.Equal(JsonValueKind.Null, price.GetProperty("averagePrice").ValueKind);
            Assert.Equal(JsonValueKind.Null, price.GetProperty("minPrice").ValueKind);
            Assert.Equal(JsonValueKind.Null, price.GetProperty("updatedAt").ValueKind);
            Assert.Equal(0, price.GetProperty("countyCount").GetInt32());
        }
    }

    private async Task<Dictionary<string, JsonElement>> GetPricesAsync()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/fuel-prices", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<JsonElement[]>();
        return items!.ToDictionary(i => i.GetProperty("fuelType").GetString()!);
    }

    private async Task SeedAsync(Func<IFuelPriceStore, Task> seed)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await seed(scope.ServiceProvider.GetRequiredService<IFuelPriceStore>());
    }
}
