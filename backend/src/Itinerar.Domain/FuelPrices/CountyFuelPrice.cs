namespace Itinerar.Domain.FuelPrices;

/// <summary>Prețul de referință al unui județ: mediana prețurilor din benzinăriile lui.</summary>
public sealed class CountyFuelPrice
{
    private CountyFuelPrice()
    {
    }

    public CountyFuelPrice(FuelType fuelType, string county, decimal price, int stationCount, DateTimeOffset updatedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(county);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stationCount);
        FuelType = fuelType;
        County = county;
        Price = price;
        StationCount = stationCount;
        UpdatedAt = updatedAt;
    }

    public FuelType FuelType { get; private set; }

    public string County { get; private set; } = string.Empty;

    /// <summary>Lei pe litru.</summary>
    public decimal Price { get; private set; }

    /// <summary>Câte benzinării au intrat în mediană.</summary>
    public int StationCount { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
