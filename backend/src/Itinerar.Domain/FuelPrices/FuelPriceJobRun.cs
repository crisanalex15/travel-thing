namespace Itinerar.Domain.FuelPrices;

public enum FuelPriceJob
{
    /// <summary>Prețul pe țară, din pagina de statistici.</summary>
    National,

    /// <summary>Runda de căutări pe județe.</summary>
    CountyRound,
}

public enum FuelPriceRunStatus
{
    /// <summary>Începută și neterminată: dacă API-ul repornește acum, runda se reia de unde a rămas.</summary>
    Running,

    Completed,

    /// <summary>Site-ul a limitat căutările: se așteaptă până a doua zi.</summary>
    RateLimited,

    Failed,
}

/// <summary>
/// Ultima preluare a unui job, cu starea ei. Stă în bază, ca pauzele dintre căutări să se păstreze
/// după o repornire a API-ului, iar o rundă întreruptă să se poată relua.
/// </summary>
public sealed class FuelPriceJobRun
{
    private FuelPriceJobRun()
    {
    }

    public FuelPriceJobRun(FuelPriceJob job, DateTimeOffset startedAt, FuelType? resumeFrom = null)
    {
        Job = job;
        StartedAt = startedAt;
        Status = FuelPriceRunStatus.Running;
        ResumeFrom = resumeFrom;
    }

    public FuelPriceJob Job { get; private set; }

    /// <summary>Începutul preluării; o reluare îl păstrează, ca pauza de o zi să se măsoare de la început.</summary>
    public DateTimeOffset StartedAt { get; private set; }

    public FuelPriceRunStatus Status { get; private set; }

    /// <summary>La runda pe județe: primul tip de carburant încă nesalvat; de aici se reia.</summary>
    public FuelType? ResumeFrom { get; private set; }

    public void Advance(FuelType? next) => ResumeFrom = next;

    public void Finish(FuelPriceRunStatus status)
    {
        if (status == FuelPriceRunStatus.Running)
        {
            throw new ArgumentException("O preluare se termină cu o stare finală.", nameof(status));
        }

        Status = status;
    }
}
