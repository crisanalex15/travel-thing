using Itinerar.Application.FuelPrices;
using Itinerar.Domain.FuelPrices;

namespace Itinerar.UnitTests.FuelPrices;

/// <summary>Exemplele din explicația pentru „când se caută din nou”.</summary>
public class FuelPriceScheduleTests
{
    private static DateTimeOffset At(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, TimeSpan.Zero);

    private static FuelPriceJobRun Round(DateTimeOffset startedAt, FuelPriceRunStatus status, FuelType? resumeFrom = null)
    {
        var run = new FuelPriceJobRun(FuelPriceJob.CountyRound, startedAt, resumeFrom);
        if (status != FuelPriceRunStatus.Running)
        {
            run.Finish(status);
        }

        return run;
    }

    [Fact]
    public void Prima_pornire_preia_tot()
    {
        Assert.True(FuelPriceSchedule.IsNationalDue(At(16, 3), null, null));
        Assert.Equal(CountyRoundPlan.StartNew, FuelPriceSchedule.PlanCountyRound(At(16, 3), null));
    }

    [Theory]
    [InlineData(17, 2, 59, false)] // 23:59 după preluare
    [InlineData(17, 3, 0, true)]   // exact o zi
    [InlineData(17, 4, 0, true)]
    public void Statisticile_se_reiau_dupa_o_zi(int day, int hour, int minute, bool due) =>
        Assert.Equal(due, FuelPriceSchedule.IsNationalDue(At(day, hour, minute), At(16, 3), At(16, 3)));

    [Theory]
    [InlineData(5, 30, false)] // eșec la 05:00, verificarea de la 05:30 nu mai trimite nimic
    [InlineData(6, 0, true)]   // după o oră se reîncearcă
    public void Statisticile_esuate_se_reincearca_dupa_o_ora(int hour, int minute, bool due) =>
        Assert.Equal(due, FuelPriceSchedule.IsNationalDue(At(17, hour, minute), At(16, 3), At(17, 5)));

    [Theory]
    [InlineData(16, 10, false)] // runda pornită la 03:00 și oprită de limitare: nu se reia azi
    [InlineData(17, 2, false)]
    [InlineData(17, 3, true)]   // a doua zi, la aceeași oră
    public void Runda_limitata_se_reia_a_doua_zi(int day, int hour, bool run) =>
        Assert.Equal(run, FuelPriceSchedule.PlanCountyRound(At(day, hour), Round(At(16, 3), FuelPriceRunStatus.RateLimited)).Run);

    [Fact]
    public void Runda_terminata_asteapta_o_zi()
    {
        var done = Round(At(16, 3), FuelPriceRunStatus.Completed);

        Assert.Equal(CountyRoundPlan.Wait, FuelPriceSchedule.PlanCountyRound(At(16, 8), done));
        Assert.Equal(CountyRoundPlan.StartNew, FuelPriceSchedule.PlanCountyRound(At(17, 3), done));
    }

    [Fact]
    public void Runda_intrerupta_se_reia_de_unde_a_ramas()
    {
        var interrupted = Round(At(16, 3), FuelPriceRunStatus.Running, FuelType.Gpl);

        Assert.Equal(CountyRoundPlan.Resume(FuelType.Gpl), FuelPriceSchedule.PlanCountyRound(At(16, 5), interrupted));
    }

    [Fact]
    public void Runda_intrerupta_de_peste_o_zi_porneste_de_la_capat() =>
        Assert.Equal(
            CountyRoundPlan.StartNew,
            FuelPriceSchedule.PlanCountyRound(At(17, 3), Round(At(16, 3), FuelPriceRunStatus.Running, FuelType.Gpl)));
}
