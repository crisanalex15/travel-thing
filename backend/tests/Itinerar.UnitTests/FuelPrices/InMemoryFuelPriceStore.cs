using Itinerar.Application.Abstractions.FuelPrices;
using Itinerar.Domain.FuelPrices;

namespace Itinerar.UnitTests.FuelPrices;

internal sealed class InMemoryFuelPriceStore : IFuelPriceStore
{
    public List<NationalFuelPrice> National { get; } = [];

    public List<CountyFuelPrice> County { get; } = [];

    public int CountyReplacements { get; private set; }

    public Task<IReadOnlyList<NationalFuelPrice>> GetNationalAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<NationalFuelPrice>>([.. National]);

    public Task<IReadOnlyList<CountyFuelPrice>> GetCountyAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CountyFuelPrice>>([.. County]);

    public Task SaveNationalAsync(FuelType fuelType, decimal price, DateOnly priceDate, DateTimeOffset fetchedAt, CancellationToken cancellationToken)
    {
        National.RemoveAll(n => n.FuelType == fuelType);
        National.Add(new NationalFuelPrice(fuelType, price, priceDate, fetchedAt));
        return Task.CompletedTask;
    }

    /// <summary>Starea salvată, ca în bază: o copie a ultimei salvări, nu obiectul folosit de refresher.</summary>
    public Dictionary<FuelPriceJob, (DateTimeOffset StartedAt, FuelPriceRunStatus Status, FuelType? ResumeFrom)> Runs { get; } = [];

    public Task<FuelPriceJobRun?> GetRunAsync(FuelPriceJob job, CancellationToken cancellationToken)
    {
        if (!Runs.TryGetValue(job, out var saved))
        {
            return Task.FromResult<FuelPriceJobRun?>(null);
        }

        var run = new FuelPriceJobRun(job, saved.StartedAt, saved.ResumeFrom);
        if (saved.Status != FuelPriceRunStatus.Running)
        {
            run.Finish(saved.Status);
        }

        return Task.FromResult<FuelPriceJobRun?>(run);
    }

    public Task SaveRunAsync(FuelPriceJobRun run, CancellationToken cancellationToken)
    {
        Runs[run.Job] = (run.StartedAt, run.Status, run.ResumeFrom);
        return Task.CompletedTask;
    }

    public Task ReplaceCountyAsync(FuelType fuelType, IReadOnlyList<CountyFuelPrice> prices, CancellationToken cancellationToken)
    {
        County.RemoveAll(c => c.FuelType == fuelType);
        County.AddRange(prices);
        CountyReplacements++;
        return Task.CompletedTask;
    }
}
