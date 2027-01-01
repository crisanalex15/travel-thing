namespace Itinerar.Application.FuelPrices;

public static class FuelPriceMath
{
    /// <summary>Prețurile în afara acestui interval (lei pe litru) sunt greșeli de pe site și se ignoră.</summary>
    public const decimal MinPlausiblePrice = 3m;

    public const decimal MaxPlausiblePrice = 20m;

    public static bool IsPlausible(decimal price) => price is >= MinPlausiblePrice and <= MaxPlausiblePrice;

    /// <summary>Mediana; pentru un număr par de valori, media celor două din mijloc. Null pentru o listă goală.</summary>
    public static decimal? Median(IEnumerable<decimal> values)
    {
        var sorted = values.Order().ToArray();
        if (sorted.Length == 0)
        {
            return null;
        }

        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    /// <summary>Lei pe litru, cu două zecimale.</summary>
    public static decimal RoundPrice(decimal price) => Math.Round(price, 2, MidpointRounding.AwayFromZero);
}
