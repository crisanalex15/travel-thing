using Itinerar.Application.FuelPrices;
using Itinerar.Domain.FuelPrices;

namespace Itinerar.Api.Contracts.FuelPrices;

/// <summary>
/// Prețul pe țară al unui carburant, în lei pe litru. Prețurile sunt null când tipul nu are date;
/// intervalul e null când nu există prețuri județene.
/// </summary>
public sealed record FuelPriceResponse(
    FuelType FuelType,
    decimal? AveragePrice,
    decimal? MinPrice,
    decimal? MaxPrice,
    int CountyCount,
    DateOnly? UpdatedAt,
    FuelPriceSource? Source,
    bool IsStale)
{
    public static FuelPriceResponse From(FuelPriceSummary summary) => new(
        summary.FuelType,
        summary.Price,
        summary.MinPrice,
        summary.MaxPrice,
        summary.CountyCount,
        summary.PriceDate,
        summary.Source,
        summary.IsStale);
}
