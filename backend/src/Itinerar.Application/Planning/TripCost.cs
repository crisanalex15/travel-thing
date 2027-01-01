using Itinerar.Application.FuelPrices;

namespace Itinerar.Application.Planning;

public enum FuelPriceKind
{
    /// <summary>Prețul mediu pe țară (cu intervalul județean, dacă e cunoscut).</summary>
    Average,

    /// <summary>Prețul introdus de persoană.</summary>
    Manual,
}

public sealed record FuelEstimate(
    decimal Consumption,
    bool ConsumptionIsEstimate,
    decimal Liters,
    decimal? PricePerLiter,
    FuelPriceKind? PriceSource,
    DateOnly? PriceUpdatedAt,
    decimal? Cost,
    decimal? CostMin,
    decimal? CostMax)
{
    public bool MissingPrice => Cost is null;
}

/// <summary>Rovinieta aleasă: Variant e null când persoana are deja rovinietă valabilă (cost 0).</summary>
public sealed record VignetteQuote(int Days, string? Variant, decimal Cost);

public sealed record TripCostResult(FuelEstimate Fuel, VignetteQuote Vignette, decimal? Total, decimal? PerPerson);

/// <summary>
/// Aritmetica planului (specificația „planificare”): carburant = km × L/100 km / 100 × preț, plus rovinieta,
/// apoi împărțit la persoane. Rotunjirea la 2 zecimale se face doar la final.
/// </summary>
public static class TripCost
{
    public static TripCostResult Calculate(
        int distanceMeters,
        decimal consumption,
        bool consumptionIsEstimate,
        decimal? manualPrice,
        FuelPriceSummary? averagePrice,
        VignetteQuote vignette,
        int people)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distanceMeters);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(consumption);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(people);

        var liters = distanceMeters / 1000m * consumption / 100m;
        var fuel = (manualPrice, averagePrice?.Price) switch
        {
            ({ } manual, _) => new FuelEstimate(
                consumption, consumptionIsEstimate, Round(liters), manual, FuelPriceKind.Manual, null,
                Round(liters * manual), null, null),
            (null, { } average) => new FuelEstimate(
                consumption, consumptionIsEstimate, Round(liters), average, FuelPriceKind.Average, averagePrice!.PriceDate,
                Round(liters * average), RoundOrNull(liters * averagePrice.MinPrice), RoundOrNull(liters * averagePrice.MaxPrice)),
            _ => new FuelEstimate(consumption, consumptionIsEstimate, Round(liters), null, null, null, null, null, null),
        };

        if (fuel.MissingPrice)
        {
            return new TripCostResult(fuel, vignette, null, null);
        }

        // Totalul și costul pe persoană pornesc de la sumele nerotunjite, ca rotunjirea să se facă o singură dată.
        var exactTotal = liters * fuel.PricePerLiter!.Value + vignette.Cost;
        return new TripCostResult(fuel, vignette, Round(exactTotal), Round(exactTotal / people));
    }

    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static decimal? RoundOrNull(decimal? value) => value is { } v ? Round(v) : null;
}
