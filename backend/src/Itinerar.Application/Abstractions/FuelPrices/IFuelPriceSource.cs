using Itinerar.Domain.FuelPrices;

namespace Itinerar.Application.Abstractions.FuelPrices;

/// <summary>De unde vin prețurile (peco-online.ro în producție, o sursă falsă în teste).</summary>
public interface IFuelPriceSource
{
    /// <summary>
    /// Ultimele prețuri pe țară la benzină și motorină, din pagina de statistici.
    /// Null dacă pagina nu mai are formatul așteptat.
    /// </summary>
    Task<NationalPriceReading?> FetchNationalAsync(CancellationToken cancellationToken);

    /// <summary>Prețurile din benzinăriile unui județ, pentru un tip de carburant.</summary>
    Task<CountySearchResult> SearchCountyAsync(FuelType fuelType, string county, CancellationToken cancellationToken);
}

public sealed record NationalPriceReading(DateOnly Date, decimal Benzina, decimal Motorina);

public enum CountySearchStatus
{
    /// <summary>Căutarea a mers; lista poate fi goală.</summary>
    Found,

    /// <summary>Site-ul a răspuns că s-au făcut prea multe căutări.</summary>
    RateLimited,
}

public sealed record CountySearchResult(CountySearchStatus Status, IReadOnlyList<decimal> StationPrices)
{
    public static CountySearchResult RateLimited { get; } = new(CountySearchStatus.RateLimited, []);

    public static CountySearchResult Found(IReadOnlyList<decimal> stationPrices) => new(CountySearchStatus.Found, stationPrices);
}
