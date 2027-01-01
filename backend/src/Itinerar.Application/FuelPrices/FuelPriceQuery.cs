using Itinerar.Application.Abstractions.FuelPrices;
using Itinerar.Domain.FuelPrices;

namespace Itinerar.Application.FuelPrices;

/// <summary>De unde vine prețul pe țară al unui carburant.</summary>
public enum FuelPriceSource
{
    /// <summary>Pagina de statistici peco-online (benzină și motorină).</summary>
    Statistics,

    /// <summary>Mediana prețurilor de referință ale județelor.</summary>
    Counties,
}

/// <summary>Prețul pe țară al unui carburant, cu intervalul județean și data lui. Price e null când lipsesc datele.</summary>
public sealed record FuelPriceSummary(
    FuelType FuelType,
    decimal? Price,
    decimal? MinPrice,
    decimal? MaxPrice,
    int CountyCount,
    DateOnly? PriceDate,
    FuelPriceSource? Source,
    bool IsStale);

/// <summary>Combină cele două surse de prețuri (design, decizia 2).</summary>
public sealed class FuelPriceQuery(IFuelPriceStore store, TimeProvider clock)
{
    /// <summary>Un preț mai vechi de atâtea zile e marcat ca învechit.</summary>
    public const int StaleAfterDays = 3;

    public async Task<IReadOnlyList<FuelPriceSummary>> GetAllAsync(CancellationToken cancellationToken)
    {
        var national = await store.GetNationalAsync(cancellationToken);
        var counties = await store.GetCountyAsync(cancellationToken);
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

        return [.. Enum.GetValues<FuelType>().Select(type => Summarize(
            type,
            national.FirstOrDefault(n => n.FuelType == type),
            [.. counties.Where(c => c.FuelType == type)],
            today))];
    }

    public async Task<FuelPriceSummary> GetAsync(FuelType fuelType, CancellationToken cancellationToken) =>
        (await GetAllAsync(cancellationToken)).Single(s => s.FuelType == fuelType);

    private static FuelPriceSummary Summarize(
        FuelType type, NationalFuelPrice? national, IReadOnlyList<CountyFuelPrice> counties, DateOnly today)
    {
        decimal? min = counties.Count > 0 ? FuelPriceMath.RoundPrice(counties.Min(c => c.Price)) : null;
        decimal? max = counties.Count > 0 ? FuelPriceMath.RoundPrice(counties.Max(c => c.Price)) : null;

        decimal? price;
        DateOnly? date;
        FuelPriceSource? source;
        if (national is not null)
        {
            price = FuelPriceMath.RoundPrice(national.Price);
            date = national.PriceDate;
            source = FuelPriceSource.Statistics;
        }
        else if (counties.Count > 0)
        {
            price = FuelPriceMath.RoundPrice(FuelPriceMath.Median(counties.Select(c => c.Price))!.Value);
            date = DateOnly.FromDateTime(counties.Max(c => c.UpdatedAt).UtcDateTime);
            source = FuelPriceSource.Counties;
        }
        else
        {
            return new FuelPriceSummary(type, null, null, null, 0, null, null, false);
        }

        var isStale = today.DayNumber - date.Value.DayNumber > StaleAfterDays;
        return new FuelPriceSummary(type, price, min, max, counties.Count, date, source, isStale);
    }
}
