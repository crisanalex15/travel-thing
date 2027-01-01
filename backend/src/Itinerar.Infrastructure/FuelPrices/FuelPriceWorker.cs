using Itinerar.Application.FuelPrices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Itinerar.Infrastructure.FuelPrices;

/// <summary>
/// Job-ul zilnic de prețuri (design, decizia 3): la fiecare oră verifică dacă prețul pe țară sau runda pe județe
/// au mai mult de o zi și, dacă da, le actualizează. Runda pe județe durează câteva ore, din cauza pauzelor.
/// </summary>
public sealed partial class FuelPriceWorker(
    IServiceScopeFactory scopes,
    IOptions<FuelPriceOptions> options,
    TimeProvider clock,
    ILogger<FuelPriceWorker> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CheckInterval, clock);
        do
        {
            try
            {
                await RunDueWorkAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // O eroare neprevăzută nu trebuie să oprească job-ul; se reîncearcă la următoarea verificare.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                LogUnexpected(logger, ex);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunDueWorkAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var refresher = scope.ServiceProvider.GetRequiredService<FuelPriceRefresher>();

        if (await refresher.IsNationalDueAsync(cancellationToken))
        {
            var result = await refresher.RefreshNationalAsync(cancellationToken);
            if (result.Success)
            {
                LogNationalSaved(logger, result.Reading!.Date, result.Reading.Benzina, result.Reading.Motorina);
            }
            else
            {
                LogNationalFailed(logger, result.Error!);
            }
        }

        var plan = await refresher.PlanCountyRoundAsync(cancellationToken);
        if (!plan.Run)
        {
            return;
        }

        if (plan.ResumeFrom is { } from)
        {
            LogRoundResumed(logger, from.ToString());
        }
        else
        {
            LogRoundStarted(logger, options.Value.CountySearchDelay);
        }

        var round = await refresher.RunCountyRoundAsync(options.Value.CountySearchDelay, cancellationToken, plan.ResumeFrom);
        foreach (var outcome in round.Outcomes)
        {
            LogTypeOutcome(logger, outcome.FuelType.ToString(), outcome.CountiesWithPrice, outcome.Saved);
            if (outcome.CountiesWithoutResults.Count > 0)
            {
                LogCountiesWithoutResults(logger, outcome.FuelType.ToString(), string.Join(", ", outcome.CountiesWithoutResults));
            }

            if (outcome.FailedCounties.Count > 0)
            {
                LogCountiesFailed(logger, outcome.FuelType.ToString(), string.Join(", ", outcome.FailedCounties));
            }
        }

        if (!round.Completed)
        {
            LogRateLimited(logger);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Preț pe țară din {Date}: benzină {Benzina} lei, motorină {Motorina} lei.")]
    private static partial void LogNationalSaved(ILogger logger, DateOnly date, decimal benzina, decimal motorina);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Prețul pe țară nu a putut fi preluat: {Error}. Rămân prețurile vechi.")]
    private static partial void LogNationalFailed(ILogger logger, string error);

    [LoggerMessage(Level = LogLevel.Information, Message = "Încep runda pe județe, cu {Delay} între căutări.")]
    private static partial void LogRoundStarted(ILogger logger, TimeSpan delay);

    [LoggerMessage(Level = LogLevel.Information, Message = "Reiau runda pe județe întreruptă, de la {FuelType}.")]
    private static partial void LogRoundResumed(ILogger logger, string fuelType);

    [LoggerMessage(Level = LogLevel.Information, Message = "Runda pe județe, {FuelType}: {Count} județe cu preț, salvat: {Saved}.")]
    private static partial void LogTypeOutcome(ILogger logger, string fuelType, int count, bool saved);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Runda pe județe, {FuelType}: fără rezultate pentru {Counties}. Verifică numele județelor.")]
    private static partial void LogCountiesWithoutResults(ILogger logger, string fuelType, string counties);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Runda pe județe, {FuelType}: căutări eșuate pentru {Counties}.")]
    private static partial void LogCountiesFailed(ILogger logger, string fuelType, string counties);

    [LoggerMessage(Level = LogLevel.Warning, Message = "peco-online a limitat căutările; runda pe județe se reia mâine.")]
    private static partial void LogRateLimited(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Eroare neprevăzută în job-ul de prețuri.")]
    private static partial void LogUnexpected(ILogger logger, Exception exception);
}
