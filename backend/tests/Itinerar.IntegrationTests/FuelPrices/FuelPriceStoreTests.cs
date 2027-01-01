using Itinerar.Application.Abstractions.FuelPrices;
using Itinerar.Domain.FuelPrices;
using Itinerar.Infrastructure.Persistence;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Itinerar.IntegrationTests.FuelPrices;

[Collection(ApiCollection.Name)]
public class FuelPriceStoreTests(ItinerarApiFactory factory)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Pretul_pe_tara_se_adauga_apoi_se_actualizeaza()
    {
        await factory.ClearFuelPricesAsync();

        await WithStore(s => s.SaveNationalAsync(FuelType.Benzina, 8.90m, new DateOnly(2026, 12, 14), Now.AddDays(-1), default));
        await WithStore(s => s.SaveNationalAsync(FuelType.Benzina, 8.95m, new DateOnly(2026, 12, 15), Now, default));

        var national = await WithStore(s => s.GetNationalAsync(default));
        var benzina = Assert.Single(national);
        Assert.Equal(8.95m, benzina.Price);
        Assert.Equal(new DateOnly(2026, 12, 15), benzina.PriceDate);
        Assert.Equal(Now, benzina.FetchedAt);
    }

    [Fact]
    public async Task Inlocuirea_judetelor_atinge_doar_tipul_dat()
    {
        await factory.ClearFuelPricesAsync();
        await WithStore(s => s.ReplaceCountyAsync(FuelType.Gpl, [new CountyFuelPrice(FuelType.Gpl, "Arad", 4.10m, 12, Now)], default));
        await WithStore(s => s.ReplaceCountyAsync(FuelType.Benzina,
            [new CountyFuelPrice(FuelType.Benzina, "Arad", 8.92m, 57, Now), new CountyFuelPrice(FuelType.Benzina, "Cluj", 8.925m, 80, Now)], default));

        await WithStore(s => s.ReplaceCountyAsync(FuelType.Benzina, [new CountyFuelPrice(FuelType.Benzina, "Iasi", 9.01m, 40, Now)], default));

        var county = await WithStore(s => s.GetCountyAsync(default));
        Assert.Equal(2, county.Count);
        Assert.Contains(county, c => c is { FuelType: FuelType.Gpl, County: "Arad", Price: 4.10m });
        var benzina = Assert.Single(county, c => c.FuelType == FuelType.Benzina);
        Assert.Equal("Iasi", benzina.County);
    }

    [Fact]
    public async Task Mediana_cu_trei_zecimale_se_pastreaza()
    {
        await factory.ClearFuelPricesAsync();

        await WithStore(s => s.ReplaceCountyAsync(FuelType.Motorina, [new CountyFuelPrice(FuelType.Motorina, "Cluj", 9.775m, 8, Now)], default));

        var county = Assert.Single(await WithStore(s => s.GetCountyAsync(default)));
        Assert.Equal(9.775m, county.Price);
    }

    [Fact]
    public async Task Starea_rundei_ramane_in_baza()
    {
        await factory.ClearFuelPricesAsync();
        Assert.Null(await WithStore(s => s.GetRunAsync(FuelPriceJob.CountyRound, default)));

        var run = new FuelPriceJobRun(FuelPriceJob.CountyRound, Now, FuelType.Benzina);
        await WithStore(s => s.SaveRunAsync(run, default));
        run.Advance(FuelType.Gpl);
        await WithStore(s => s.SaveRunAsync(run, default));

        var saved = await WithStore(s => s.GetRunAsync(FuelPriceJob.CountyRound, default));
        Assert.Equal(Now, saved!.StartedAt);
        Assert.Equal(FuelPriceRunStatus.Running, saved.Status);
        Assert.Equal(FuelType.Gpl, saved.ResumeFrom);

        saved.Advance(null);
        saved.Finish(FuelPriceRunStatus.Completed);
        await WithStore(s => s.SaveRunAsync(saved, default));

        var done = await WithStore(s => s.GetRunAsync(FuelPriceJob.CountyRound, default));
        Assert.Equal(FuelPriceRunStatus.Completed, done!.Status);
        Assert.Null(done.ResumeFrom);
        Assert.Null(await WithStore(s => s.GetRunAsync(FuelPriceJob.National, default)));
    }

    private async Task<T> WithStore<T>(Func<IFuelPriceStore, Task<T>> action)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IFuelPriceStore>());
    }

    private async Task WithStore(Func<IFuelPriceStore, Task> action)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<IFuelPriceStore>());
    }
}

public static class FuelPriceTestData
{
    /// <summary>Golește tabelele de prețuri (baza e comună testelor din colecție).</summary>
    public static async Task ClearFuelPricesAsync(this ItinerarApiFactory factory)
    {
        using var client = factory.CreateClient(); // pornește API-ul, deci și migrarea
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ItinerarDbContext>();
        await db.NationalFuelPrices.ExecuteDeleteAsync();
        await db.CountyFuelPrices.ExecuteDeleteAsync();
        await db.FuelPriceJobRuns.ExecuteDeleteAsync();
    }
}
