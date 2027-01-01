using Itinerar.Application.FuelPrices;
using Itinerar.Application.Planning;
using Itinerar.Domain.FuelPrices;

namespace Itinerar.UnitTests.Planning;

public class TripCostTests
{
    private static readonly VignetteQuote HasVignette = new(5, null, 0m);
    private static readonly DateOnly PriceDate = new(2026, 12, 15);

    private static FuelPriceSummary Average(decimal? price, decimal? min = null, decimal? max = null) =>
        new(FuelType.Benzina, price, min, max, min is null ? 0 : 42, price is null ? null : PriceDate,
            price is null ? null : FuelPriceSource.Statistics, false);

    [Fact]
    public void Cost_cu_pretul_mediu_si_intervalul_judetean()
    {
        var result = TripCost.Calculate(2_500_000, 7m, false, null, Average(7.50m, 7.20m, 7.90m), HasVignette, 1);

        Assert.Equal(175m, result.Fuel.Liters);
        Assert.Equal(1312.50m, result.Fuel.Cost);
        Assert.Equal(1260.00m, result.Fuel.CostMin);
        Assert.Equal(1382.50m, result.Fuel.CostMax);
        Assert.Equal(FuelPriceKind.Average, result.Fuel.PriceSource);
        Assert.Equal(PriceDate, result.Fuel.PriceUpdatedAt);
    }

    [Fact]
    public void Fara_preturi_judetene_intervalul_lipseste()
    {
        var result = TripCost.Calculate(2_500_000, 7m, false, null, Average(7.50m), HasVignette, 1);

        Assert.Null(result.Fuel.CostMin);
        Assert.Null(result.Fuel.CostMax);
    }

    [Fact]
    public void Pretul_manual_are_prioritate()
    {
        var result = TripCost.Calculate(2_500_000, 7m, false, 8m, Average(7.50m, 7.20m, 7.90m), HasVignette, 1);

        Assert.Equal(1400m, result.Fuel.Cost);
        Assert.Equal(FuelPriceKind.Manual, result.Fuel.PriceSource);
        Assert.Null(result.Fuel.CostMin);
        Assert.Null(result.Fuel.PriceUpdatedAt);
    }

    [Fact]
    public void Patru_persoane_impart_totalul()
    {
        var result = TripCost.Calculate(2_500_000, 7m, false, null, Average(7.50m), HasVignette, 4);

        Assert.Equal(1312.50m, result.Total);
        Assert.Equal(328.13m, result.PerPerson);
    }

    [Fact]
    public void Rovinieta_intra_in_total()
    {
        var vignette = new VignetteQuote(5, "10 zile", 30m);

        var result = TripCost.Calculate(2_500_000, 7m, false, null, Average(7.50m), vignette, 3);

        Assert.Equal(1342.50m, result.Total);
        Assert.Equal(447.50m, result.PerPerson);
    }

    [Fact]
    public void Fara_pret_lipsesc_costul_si_totalul()
    {
        var result = TripCost.Calculate(2_500_000, 7m, false, null, Average(null), HasVignette, 2);

        Assert.True(result.Fuel.MissingPrice);
        Assert.Equal(175m, result.Fuel.Liters);
        Assert.Null(result.Fuel.PricePerLiter);
        Assert.Null(result.Total);
        Assert.Null(result.PerPerson);
    }

    [Fact]
    public void Rotunjirea_se_face_doar_la_final()
    {
        // 123,456 km × 6,5 L/100 km = 8,02464 L; × 8,95 = 71,820528 lei.
        var result = TripCost.Calculate(123_456, 6.5m, true, 8.95m, null, HasVignette, 3);

        Assert.Equal(8.02m, result.Fuel.Liters);
        Assert.Equal(71.82m, result.Fuel.Cost);
        Assert.Equal(23.94m, result.PerPerson);
        Assert.True(result.Fuel.ConsumptionIsEstimate);
    }

    [Theory]
    [InlineData(CarType.Suv, FuelType.Motorina, 7.0)]
    [InlineData(CarType.Small, FuelType.Gpl, 7.5)]
    [InlineData(CarType.Compact, FuelType.Benzina, 7.0)]
    [InlineData(CarType.Compact, FuelType.BenzinaPremium, 7.0)]
    [InlineData(CarType.Suv, FuelType.MotorinaPremium, 7.0)]
    public void Consumul_orientativ_dupa_masina_si_carburant(CarType car, FuelType fuel, double expected) =>
        Assert.Equal((decimal)expected, TypicalConsumption.For(car, fuel));
}
