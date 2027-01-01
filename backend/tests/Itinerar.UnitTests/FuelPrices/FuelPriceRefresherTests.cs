using Itinerar.Application.Abstractions.FuelPrices;
using Itinerar.Application.FuelPrices;
using Itinerar.Domain.FuelPrices;
using Microsoft.Extensions.Time.Testing;

namespace Itinerar.UnitTests.FuelPrices;

public class FuelPriceRefresherTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private readonly InMemoryFuelPriceStore _store = new();
    private readonly FakeFuelPriceSource _source = new();
    private readonly FuelPriceRefresher _refresher;

    public FuelPriceRefresherTests() => _refresher = new FuelPriceRefresher(_source, _store, new FakeTimeProvider(Now));

    [Fact]
    public async Task Preluare_reusita_salveaza_benzina_si_motorina()
    {
        _source.National = new NationalPriceReading(new DateOnly(2026, 12, 15), 8.95m, 9.80m);

        var result = await _refresher.RefreshNationalAsync(default);

        Assert.True(result.Success);
        Assert.Equal(8.95m, _store.National.Single(n => n.FuelType == FuelType.Benzina).Price);
        Assert.Equal(9.80m, _store.National.Single(n => n.FuelType == FuelType.Motorina).Price);
        Assert.All(_store.National, n => Assert.Equal(Now, n.FetchedAt));
    }

    [Fact]
    public async Task Pagina_indisponibila_pastreaza_preturile_vechi()
    {
        await _store.SaveNationalAsync(FuelType.Benzina, 8.90m, new DateOnly(2026, 12, 14), Now.AddDays(-1), default);
        _source.NationalError = new HttpRequestException("503");

        var result = await _refresher.RefreshNationalAsync(default);

        Assert.False(result.Success);
        Assert.Equal(8.90m, Assert.Single(_store.National).Price);
    }

    [Fact]
    public async Task Pagina_cu_alt_format_nu_salveaza_nimic()
    {
        _source.National = null;

        var result = await _refresher.RefreshNationalAsync(default);

        Assert.False(result.Success);
        Assert.Empty(_store.National);
    }

    [Fact]
    public async Task Preturi_nerealiste_nu_se_salveaza()
    {
        _source.National = new NationalPriceReading(new DateOnly(2026, 12, 15), 0.89m, 9.80m);

        var result = await _refresher.RefreshNationalAsync(default);

        Assert.False(result.Success);
        Assert.Empty(_store.National);
    }

    [Fact]
    public async Task Runda_reusita_salveaza_mediana_fiecarui_judet()
    {
        _source.CountyPrices = (_, _) => [8.90m, 8.92m, 8.95m, 0.89m];

        var result = await _refresher.RunCountyRoundAsync(TimeSpan.Zero, default);

        Assert.True(result.Completed);
        Assert.All(result.Outcomes, o => Assert.True(o.Saved));
        var fuelTypes = Enum.GetValues<FuelType>().Length;
        Assert.Equal(Counties.All.Count * fuelTypes, _store.County.Count);
        var arad = _store.County.Single(c => c.FuelType == FuelType.Benzina && c.County == "Arad");
        Assert.Equal(8.92m, arad.Price);
        Assert.Equal(3, arad.StationCount);
        Assert.Equal(Counties.All.Count * fuelTypes, _source.CountySearches);
    }

    [Fact]
    public async Task Site_ul_limiteaza_cautarile_runda_se_opreste_si_pastreaza_preturile_vechi()
    {
        var old = new CountyFuelPrice(FuelType.Gpl, "Arad", 4.20m, 10, Now.AddDays(-2));
        _store.County.Add(old);
        var searches = 0;
        _source.CountyPrices = (_, _) => ++searches > 50 ? null : [8.90m];

        var result = await _refresher.RunCountyRoundAsync(TimeSpan.Zero, default);

        Assert.False(result.Completed);
        Assert.Equal(51, _source.CountySearches);
        // Primul tip (benzină) se terminase și s-a salvat; restul rămân ca înainte.
        var outcome = Assert.Single(result.Outcomes);
        Assert.Equal(FuelType.Benzina, outcome.FuelType);
        Assert.Contains(old, _store.County);
        Assert.Equal(1, _store.CountyReplacements);
    }

    [Fact]
    public async Task Prea_putine_judete_nu_inlocuiesc_preturile()
    {
        var old = new CountyFuelPrice(FuelType.Benzina, "Arad", 8.80m, 10, Now.AddDays(-2));
        _store.County.Add(old);
        var withPrice = Counties.All.Take(Counties.All.Count / 2 - 1).ToHashSet();
        _source.CountyPrices = (_, county) => withPrice.Contains(county) ? [8.90m] : [];

        var result = await _refresher.RunCountyRoundAsync(TimeSpan.Zero, default);

        Assert.True(result.Completed);
        Assert.All(result.Outcomes, o => Assert.False(o.Saved));
        Assert.Equal(0, _store.CountyReplacements);
        Assert.Equal(old, Assert.Single(_store.County));
        Assert.Equal(Counties.All.Count - withPrice.Count, result.Outcomes[0].CountiesWithoutResults.Count);
    }

    [Fact]
    public async Task Jumatate_din_judete_e_suficient()
    {
        var withPrice = Counties.All.Take(Counties.All.Count / 2).ToHashSet();
        _source.CountyPrices = (_, county) => withPrice.Contains(county) ? [8.90m] : [];

        var result = await _refresher.RunCountyRoundAsync(TimeSpan.Zero, default);

        Assert.All(result.Outcomes, o => Assert.True(o.Saved));
    }

    [Fact]
    public async Task O_cautare_esuata_nu_opreste_runda()
    {
        _source.CountyPrices = (_, county) => county == "Arad" ? throw new HttpRequestException("timeout") : [8.90m];

        var result = await _refresher.RunCountyRoundAsync(TimeSpan.Zero, default);

        Assert.True(result.Completed);
        Assert.All(result.Outcomes, o => Assert.Equal(["Arad"], o.FailedCounties));
        Assert.All(result.Outcomes, o => Assert.True(o.Saved));
    }

    [Fact]
    public async Task Incercarile_se_salveaza_si_cand_esueaza()
    {
        _source.NationalError = new HttpRequestException("503");
        _source.CountyPrices = (_, _) => null;

        await _refresher.RefreshNationalAsync(default);
        await _refresher.RunCountyRoundAsync(TimeSpan.Zero, default);

        Assert.Equal((Now, FuelPriceRunStatus.Failed, (FuelType?)null), _store.Runs[FuelPriceJob.National]);
        Assert.Equal(FuelPriceRunStatus.RateLimited, _store.Runs[FuelPriceJob.CountyRound].Status);
        Assert.False(await _refresher.IsNationalDueAsync(default));
        Assert.False((await _refresher.PlanCountyRoundAsync(default)).Run);
    }

    [Fact]
    public async Task Fara_nicio_preluare_totul_e_de_facut()
    {
        Assert.True(await _refresher.IsNationalDueAsync(default));
        Assert.Equal(CountyRoundPlan.StartNew, await _refresher.PlanCountyRoundAsync(default));
    }

    [Fact]
    public async Task Runda_intrerupta_continua_de_la_tipul_nesalvat()
    {
        // Prima rundă se „oprește” (ca la o repornire) în timpul GPL-ului: benzina și motorina erau salvate.
        using var stop = new CancellationTokenSource();
        _source.CountyPrices = (type, _) =>
        {
            if (type == FuelType.Gpl)
            {
                stop.Cancel();
            }

            return [8.90m];
        };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _refresher.RunCountyRoundAsync(TimeSpan.Zero, stop.Token));
        Assert.Equal((Now, FuelPriceRunStatus.Running, (FuelType?)FuelType.Gpl), _store.Runs[FuelPriceJob.CountyRound]);

        var plan = await _refresher.PlanCountyRoundAsync(default);
        Assert.Equal(CountyRoundPlan.Resume(FuelType.Gpl), plan);

        var searched = new List<FuelType>();
        _source.CountyPrices = (type, _) =>
        {
            searched.Add(type);
            return [4.20m];
        };
        var result = await _refresher.RunCountyRoundAsync(TimeSpan.Zero, default, plan.ResumeFrom);

        Assert.True(result.Completed);
        Assert.Equal(FuelType.Gpl, result.ResumedFrom);
        Assert.DoesNotContain(FuelType.Benzina, searched);
        Assert.DoesNotContain(FuelType.Motorina, searched);
        Assert.Equal([FuelType.Gpl, FuelType.BenzinaPremium, FuelType.MotorinaPremium], result.Outcomes.Select(o => o.FuelType));
        Assert.Equal((Now, FuelPriceRunStatus.Completed, (FuelType?)null), _store.Runs[FuelPriceJob.CountyRound]);
    }

    private sealed class FakeFuelPriceSource : IFuelPriceSource
    {
        public NationalPriceReading? National { get; set; }

        public Exception? NationalError { get; set; }

        /// <summary>Prețurile găsite; null înseamnă că site-ul a limitat căutarea.</summary>
        public Func<FuelType, string, IReadOnlyList<decimal>?> CountyPrices { get; set; } = (_, _) => [];

        public int CountySearches { get; private set; }

        public Task<NationalPriceReading?> FetchNationalAsync(CancellationToken cancellationToken) =>
            NationalError is null ? Task.FromResult(National) : Task.FromException<NationalPriceReading?>(NationalError);

        public Task<CountySearchResult> SearchCountyAsync(FuelType fuelType, string county, CancellationToken cancellationToken)
        {
            CountySearches++;
            var prices = CountyPrices(fuelType, county);
            return Task.FromResult(prices is null ? CountySearchResult.RateLimited : CountySearchResult.Found(prices));
        }
    }
}
