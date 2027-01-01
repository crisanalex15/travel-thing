using Itinerar.Application.Abstractions.FuelPrices;
using Itinerar.Domain.FuelPrices;
using Microsoft.EntityFrameworkCore;

namespace Itinerar.Infrastructure.Persistence;

public sealed class EfFuelPriceStore(ItinerarDbContext db) : IFuelPriceStore
{
    public async Task<IReadOnlyList<NationalFuelPrice>> GetNationalAsync(CancellationToken cancellationToken) =>
        await db.NationalFuelPrices.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CountyFuelPrice>> GetCountyAsync(CancellationToken cancellationToken) =>
        await db.CountyFuelPrices.AsNoTracking().ToListAsync(cancellationToken);

    public async Task SaveNationalAsync(
        FuelType fuelType, decimal price, DateOnly priceDate, DateTimeOffset fetchedAt, CancellationToken cancellationToken)
    {
        var existing = await db.NationalFuelPrices.FindAsync([fuelType], cancellationToken);
        if (existing is null)
        {
            db.NationalFuelPrices.Add(new NationalFuelPrice(fuelType, price, priceDate, fetchedAt));
        }
        else
        {
            existing.Update(price, priceDate, fetchedAt);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<FuelPriceJobRun?> GetRunAsync(FuelPriceJob job, CancellationToken cancellationToken) =>
        await db.FuelPriceJobRuns.AsNoTracking().SingleOrDefaultAsync(r => r.Job == job, cancellationToken);

    public async Task SaveRunAsync(FuelPriceJobRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        var exists = await db.FuelPriceJobRuns.AnyAsync(r => r.Job == run.Job, cancellationToken);
        db.Entry(run).State = exists ? EntityState.Modified : EntityState.Added;
        await db.SaveChangesAsync(cancellationToken);
        db.Entry(run).State = EntityState.Detached;
    }

    public async Task ReplaceCountyAsync(FuelType fuelType, IReadOnlyList<CountyFuelPrice> prices, CancellationToken cancellationToken)
    {
        if (prices.Any(p => p.FuelType != fuelType))
        {
            throw new ArgumentException("Toate prețurile trebuie să fie pentru același tip de carburant.", nameof(prices));
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.CountyFuelPrices.Where(p => p.FuelType == fuelType).ExecuteDeleteAsync(cancellationToken);
        db.CountyFuelPrices.AddRange(prices);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        db.ChangeTracker.Clear();
    }
}
