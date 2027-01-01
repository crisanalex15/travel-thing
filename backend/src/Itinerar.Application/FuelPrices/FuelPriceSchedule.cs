using Itinerar.Domain.FuelPrices;

namespace Itinerar.Application.FuelPrices;

/// <summary>Ce face job-ul cu runda pe județe la o verificare.</summary>
public sealed record CountyRoundPlan(bool Run, FuelType? ResumeFrom)
{
    public static CountyRoundPlan Wait { get; } = new(false, null);

    public static CountyRoundPlan StartNew { get; } = new(true, null);

    public static CountyRoundPlan Resume(FuelType from) => new(true, from);
}

/// <summary>
/// Când e voie să citim din nou peco-online (design, decizia 3). Job-ul verifică o dată pe oră;
/// regulile de aici decid dacă la verificarea respectivă se trimite vreo cerere.
/// </summary>
public static class FuelPriceSchedule
{
    /// <summary>Prețurile se reîmprospătează o dată pe zi.</summary>
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromHours(24);

    /// <summary>După o preluare eșuată a statisticilor, următoarea încercare vine abia după atât.</summary>
    public static readonly TimeSpan NationalRetryAfter = TimeSpan.FromHours(1);

    /// <summary>
    /// Statisticile: dacă prețul salvat are cel puțin o zi (sau lipsește) și nu am încercat în ultima oră.
    /// </summary>
    public static bool IsNationalDue(DateTimeOffset now, DateTimeOffset? lastFetchedAt, DateTimeOffset? lastAttemptAt) =>
        (lastFetchedAt is null || now - lastFetchedAt >= RefreshInterval)
        && (lastAttemptAt is null || now - lastAttemptAt >= NationalRetryAfter);

    /// <summary>
    /// Runda pe județe: una nouă la cel puțin o zi de la începutul celei anterioare. O rundă întreruptă
    /// (de o repornire sau de o eroare) se reia de unde a rămas; una oprită de limitare așteaptă ziua următoare.
    /// </summary>
    public static CountyRoundPlan PlanCountyRound(DateTimeOffset now, FuelPriceJobRun? last)
    {
        if (last is null || now - last.StartedAt >= RefreshInterval)
        {
            return CountyRoundPlan.StartNew;
        }

        return last is { Status: FuelPriceRunStatus.Running, ResumeFrom: { } from }
            ? CountyRoundPlan.Resume(from)
            : CountyRoundPlan.Wait;
    }
}
