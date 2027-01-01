namespace Itinerar.Domain.FuelPrices;

/// <summary>
/// Prețul pe țară publicat de peco-online în pagina de statistici (doar benzină și motorină).
/// Un singur rând pe tip de carburant: ultima valoare preluată.
/// </summary>
public sealed class NationalFuelPrice
{
    private NationalFuelPrice()
    {
    }

    public NationalFuelPrice(FuelType fuelType, decimal price, DateOnly priceDate, DateTimeOffset fetchedAt)
    {
        FuelType = fuelType;
        Update(price, priceDate, fetchedAt);
    }

    public FuelType FuelType { get; private set; }

    /// <summary>Lei pe litru.</summary>
    public decimal Price { get; private set; }

    /// <summary>Ziua pentru care e publicat prețul.</summary>
    public DateOnly PriceDate { get; private set; }

    /// <summary>Momentul preluării de pe site.</summary>
    public DateTimeOffset FetchedAt { get; private set; }

    public void Update(decimal price, DateOnly priceDate, DateTimeOffset fetchedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        Price = price;
        PriceDate = priceDate;
        FetchedAt = fetchedAt;
    }
}
