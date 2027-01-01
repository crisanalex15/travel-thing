using Itinerar.Domain.FuelPrices;

namespace Itinerar.Application.Abstractions.FuelPrices;

/// <summary>Prețurile salvate: cele pe țară (din statistici) și cele pe județe.</summary>
public interface IFuelPriceStore
{
    Task<IReadOnlyList<NationalFuelPrice>> GetNationalAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<CountyFuelPrice>> GetCountyAsync(CancellationToken cancellationToken);

    /// <summary>Adaugă sau actualizează prețul pe țară al unui tip de carburant.</summary>
    Task SaveNationalAsync(FuelType fuelType, decimal price, DateOnly priceDate, DateTimeOffset fetchedAt, CancellationToken cancellationToken);

    /// <summary>Ultima preluare a unui job; null dacă nu a existat niciuna.</summary>
    Task<FuelPriceJobRun?> GetRunAsync(FuelPriceJob job, CancellationToken cancellationToken);

    /// <summary>Salvează starea preluării (o singură înregistrare pe job, înlocuită de fiecare dată).</summary>
    Task SaveRunAsync(FuelPriceJobRun run, CancellationToken cancellationToken);

    /// <summary>Înlocuiește, într-o tranzacție, toate prețurile județene ale unui tip de carburant.</summary>
    Task ReplaceCountyAsync(FuelType fuelType, IReadOnlyList<CountyFuelPrice> prices, CancellationToken cancellationToken);
}
