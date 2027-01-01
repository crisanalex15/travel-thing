using Itinerar.Application.Abstractions.FuelPrices;
using Itinerar.Domain.FuelPrices;

namespace Itinerar.Application.FuelPrices;

/// <summary>
/// Actualizează prețurile din sursă (design, deciziile 2 și 3). O preluare eșuată nu atinge prețurile salvate.
/// Rezultatele spun ce s-a întâmplat, iar job-ul din Infrastructure le loghează.
/// </summary>
public sealed class FuelPriceRefresher(IFuelPriceSource source, IFuelPriceStore store, TimeProvider clock)
{
    /// <summary>E timpul pentru statistici? (vezi <see cref="FuelPriceSchedule"/>)</summary>
    public async Task<bool> IsNationalDueAsync(CancellationToken cancellationToken)
    {
        var national = await store.GetNationalAsync(cancellationToken);
        DateTimeOffset? lastFetched = national.Count == 0 ? null : national.Min(n => n.FetchedAt);
        var lastRun = await store.GetRunAsync(FuelPriceJob.National, cancellationToken);
        return FuelPriceSchedule.IsNationalDue(clock.GetUtcNow(), lastFetched, lastRun?.StartedAt);
    }

    /// <summary>Ce e de făcut cu runda pe județe: nimic, una nouă sau reluarea uneia întrerupte.</summary>
    public async Task<CountyRoundPlan> PlanCountyRoundAsync(CancellationToken cancellationToken) =>
        FuelPriceSchedule.PlanCountyRound(clock.GetUtcNow(), await store.GetRunAsync(FuelPriceJob.CountyRound, cancellationToken));

    /// <summary>Prețul pe țară la benzină și motorină, din statistici.</summary>
    public async Task<NationalRefreshResult> RefreshNationalAsync(CancellationToken cancellationToken)
    {
        var run = new FuelPriceJobRun(FuelPriceJob.National, clock.GetUtcNow());
        await store.SaveRunAsync(run, cancellationToken);
        var result = await FetchNationalAsync(cancellationToken);
        run.Finish(result.Success ? FuelPriceRunStatus.Completed : FuelPriceRunStatus.Failed);
        await store.SaveRunAsync(run, cancellationToken);
        return result;
    }

    private async Task<NationalRefreshResult> FetchNationalAsync(CancellationToken cancellationToken)
    {
        NationalPriceReading? reading;
        try
        {
            reading = await source.FetchNationalAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return NationalRefreshResult.Failed(ex.Message);
        }

        if (reading is null)
        {
            return NationalRefreshResult.Failed("Pagina de statistici nu mai are formatul așteptat.");
        }

        if (!FuelPriceMath.IsPlausible(reading.Benzina) || !FuelPriceMath.IsPlausible(reading.Motorina))
        {
            return NationalRefreshResult.Failed($"Prețuri nerealiste în statistici: {reading.Benzina} / {reading.Motorina}.");
        }

        var now = clock.GetUtcNow();
        await store.SaveNationalAsync(FuelType.Benzina, reading.Benzina, reading.Date, now, cancellationToken);
        await store.SaveNationalAsync(FuelType.Motorina, reading.Motorina, reading.Date, now, cancellationToken);
        return NationalRefreshResult.Saved(reading);
    }

    /// <summary>
    /// Runda pe județe: pentru fiecare tip, caută fiecare județ, cu o pauză între căutări.
    /// Un tip se salvează doar cu prețuri pentru cel puțin jumătate din județe; la limitare, runda se oprește.
    /// Cu <paramref name="resumeFrom"/>, continuă o rundă întreruptă de la acel tip, păstrându-i începutul.
    /// </summary>
    public async Task<CountyRoundResult> RunCountyRoundAsync(
        TimeSpan delayBetweenSearches, CancellationToken cancellationToken, FuelType? resumeFrom = null)
    {
        var fuelTypes = Enum.GetValues<FuelType>();
        FuelPriceJobRun run;
        if (resumeFrom is { } from)
        {
            run = await store.GetRunAsync(FuelPriceJob.CountyRound, cancellationToken)
                ?? throw new InvalidOperationException("Nu există o rundă de reluat.");
            run.Advance(from);
        }
        else
        {
            run = new FuelPriceJobRun(FuelPriceJob.CountyRound, clock.GetUtcNow(), fuelTypes[0]);
        }

        await store.SaveRunAsync(run, cancellationToken);

        var outcomes = new List<CountyTypeOutcome>();
        var first = true;

        foreach (var fuelType in fuelTypes.SkipWhile(t => t != run.ResumeFrom))
        {
            var prices = new List<CountyFuelPrice>();
            var withoutResults = new List<string>();
            var failed = new List<string>();

            foreach (var county in Counties.All)
            {
                if (!first)
                {
                    await Task.Delay(delayBetweenSearches, clock, cancellationToken);
                }

                first = false;

                CountySearchResult result;
                try
                {
                    result = await source.SearchCountyAsync(fuelType, county, cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failed.Add(county);
                    continue;
                }

                if (result.Status == CountySearchStatus.RateLimited)
                {
                    run.Finish(FuelPriceRunStatus.RateLimited);
                    await store.SaveRunAsync(run, cancellationToken);
                    return new CountyRoundResult(Completed: false, resumeFrom, outcomes);
                }

                var plausible = result.StationPrices.Where(FuelPriceMath.IsPlausible).ToArray();
                var median = FuelPriceMath.Median(plausible);
                if (median is null)
                {
                    withoutResults.Add(county);
                    continue;
                }

                prices.Add(new CountyFuelPrice(fuelType, county, median.Value, plausible.Length, clock.GetUtcNow()));
            }

            var saved = prices.Count * 2 >= Counties.All.Count;
            if (saved)
            {
                await store.ReplaceCountyAsync(fuelType, prices, cancellationToken);
            }

            outcomes.Add(new CountyTypeOutcome(fuelType, prices.Count, saved, withoutResults, failed));

            // Tipul e gata: după o repornire, runda continuă cu următorul.
            var next = Array.IndexOf(fuelTypes, fuelType) + 1;
            run.Advance(next < fuelTypes.Length ? fuelTypes[next] : null);
            await store.SaveRunAsync(run, cancellationToken);
        }

        run.Finish(FuelPriceRunStatus.Completed);
        await store.SaveRunAsync(run, cancellationToken);
        return new CountyRoundResult(Completed: true, resumeFrom, outcomes);
    }
}

public sealed record NationalRefreshResult(bool Success, NationalPriceReading? Reading, string? Error)
{
    public static NationalRefreshResult Saved(NationalPriceReading reading) => new(true, reading, null);

    public static NationalRefreshResult Failed(string error) => new(false, null, error);
}

/// <summary>Rezultatul unei runde; Completed e fals când site-ul a limitat căutările. ResumedFrom e setat la o reluare.</summary>
public sealed record CountyRoundResult(bool Completed, FuelType? ResumedFrom, IReadOnlyList<CountyTypeOutcome> Outcomes);

public sealed record CountyTypeOutcome(
    FuelType FuelType,
    int CountiesWithPrice,
    bool Saved,
    IReadOnlyList<string> CountiesWithoutResults,
    IReadOnlyList<string> FailedCounties);
