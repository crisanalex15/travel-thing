using Itinerar.Application.FuelPrices;
using Itinerar.Domain.FuelPrices;
using Microsoft.Extensions.Time.Testing;

namespace Itinerar.UnitTests.FuelPrices;

public class FuelPriceQueryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private readonly InMemoryFuelPriceStore _store = new();
    private readonly FuelPriceQuery _query;

    public FuelPriceQueryTests() => _query = new FuelPriceQuery(_store, new FakeTimeProvider(Now));

    private void County(FuelType type, string county, decimal price, DateTimeOffset? at = null) =>
        _store.County.Add(new CountyFuelPrice(type, county, price, 10, at ?? Now.AddHours(-3)));

    [Fact]
    public async Task Benzina_foloseste_statistica_iar_intervalul_vine_din_judete()
    {
        _store.National.Add(new NationalFuelPrice(FuelType.Benzina, 8.95m, new DateOnly(2026, 12, 15), Now.AddHours(-2)));
        County(FuelType.Benzina, "Arad", 8.92m);
        County(FuelType.Benzina, "Bucuresti", 9.10m);
        County(FuelType.Benzina, "Cluj", 8.875m);

        var benzina = await _query.GetAsync(FuelType.Benzina, CancellationToken.None);

        Assert.Equal(8.95m, benzina.Price);
        Assert.Equal(FuelPriceSource.Statistics, benzina.Source);
        Assert.Equal(new DateOnly(2026, 12, 15), benzina.PriceDate);
        Assert.Equal(8.88m, benzina.MinPrice);
        Assert.Equal(9.10m, benzina.MaxPrice);
        Assert.Equal(3, benzina.CountyCount);
        Assert.False(benzina.IsStale);
    }

    [Fact]
    public async Task Gpl_foloseste_mediana_judetelor()
    {
        County(FuelType.Gpl, "Arad", 4.10m);
        County(FuelType.Gpl, "Bucuresti", 4.30m);
        County(FuelType.Gpl, "Cluj", 4.20m);
        County(FuelType.Gpl, "Iasi", 4.25m);

        var gpl = await _query.GetAsync(FuelType.Gpl, CancellationToken.None);

        Assert.Equal(4.23m, gpl.Price); // (4,20 + 4,25) / 2 = 4,225, rotunjit la 4,23
        Assert.Equal(FuelPriceSource.Counties, gpl.Source);
        Assert.Equal(new DateOnly(2026, 12, 16), gpl.PriceDate);
        Assert.Equal(4.10m, gpl.MinPrice);
        Assert.Equal(4.30m, gpl.MaxPrice);
    }

    [Fact]
    public async Task Fara_statistica_motorina_cade_pe_judete()
    {
        County(FuelType.Motorina, "Arad", 9.70m);

        var motorina = await _query.GetAsync(FuelType.Motorina, CancellationToken.None);

        Assert.Equal(9.70m, motorina.Price);
        Assert.Equal(FuelPriceSource.Counties, motorina.Source);
    }

    [Fact]
    public async Task Pretul_mai_vechi_de_3_zile_e_invechit()
    {
        _store.National.Add(new NationalFuelPrice(FuelType.Motorina, 9.80m, new DateOnly(2026, 12, 12), Now.AddDays(-4)));
        _store.National.Add(new NationalFuelPrice(FuelType.Benzina, 8.95m, new DateOnly(2026, 12, 13), Now.AddDays(-3)));

        var all = await _query.GetAllAsync(CancellationToken.None);

        Assert.True(all.Single(s => s.FuelType == FuelType.Motorina).IsStale);
        Assert.False(all.Single(s => s.FuelType == FuelType.Benzina).IsStale);
    }

    [Fact]
    public async Task Fara_date_pretul_lipseste()
    {
        var all = await _query.GetAllAsync(CancellationToken.None);

        Assert.Equal(5, all.Count);
        Assert.All(all, s =>
        {
            Assert.Null(s.Price);
            Assert.Null(s.MinPrice);
            Assert.Null(s.Source);
            Assert.Equal(0, s.CountyCount);
        });
    }
}
