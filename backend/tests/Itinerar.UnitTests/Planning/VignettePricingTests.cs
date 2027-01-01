using Itinerar.Application.Planning;
using Microsoft.Extensions.Options;

namespace Itinerar.UnitTests.Planning;

public class VignettePricingTests
{
    private static readonly DateOnly Departure = new(2027, 7, 1);

    private static VignetteVariant Variant(string name, int days, decimal electric, decimal euroVI, decimal euroIVtoV, decimal euroUpToIII)
    {
        var variant = new VignetteVariant { Name = name, Days = days };
        variant.Prices[EmissionClass.Electric] = electric;
        variant.Prices[EmissionClass.EuroVI] = euroVI;
        variant.Prices[EmissionClass.EuroIVtoV] = euroIVtoV;
        variant.Prices[EmissionClass.EuroUpToIII] = euroUpToIII;
        return variant;
    }

    /// <summary>Tabelul din appsettings.json (Ordinul MTI 888/2026).</summary>
    private static VignetteOptions Table()
    {
        var options = new VignetteOptions { PricesCheckedOn = new DateOnly(2026, 12, 16) };
        options.Variants.Add(Variant("1 zi", 1, 20, 22, 26, 29));
        options.Variants.Add(Variant("10 zile", 10, 27, 30, 35, 39));
        options.Variants.Add(Variant("30 de zile", 30, 43, 48, 55, 62));
        options.Variants.Add(Variant("60 de zile", 60, 68, 76, 87, 99));
        options.Variants.Add(Variant("12 luni", 365, 228, 254, 292, 330));
        return options;
    }

    private readonly VignettePricing _pricing = new(Options.Create(Table()));

    [Theory]
    [InlineData(1, "1 zi", 22)]
    [InlineData(5, "10 zile", 30)]
    [InlineData(10, "10 zile", 30)]
    [InlineData(11, "30 de zile", 48)]
    [InlineData(60, "60 de zile", 76)]
    public void Cea_mai_ieftina_varianta_care_acopera_zilele(int days, string variant, decimal price)
    {
        var quote = _pricing.Quote(Departure, Departure.AddDays(days - 1), false, EmissionClass.EuroVI);

        Assert.Equal(days, quote.Days);
        Assert.Equal(variant, quote.Variant);
        Assert.Equal(price, quote.Cost);
    }

    [Fact]
    public void Are_rovinieta_costul_e_zero()
    {
        var quote = _pricing.Quote(Departure, Departure.AddDays(4), true, EmissionClass.EuroUpToIII);

        Assert.Equal(0m, quote.Cost);
        Assert.Null(quote.Variant);
        Assert.Equal(5, quote.Days);
    }

    [Theory]
    [InlineData(EmissionClass.Electric, 27)]
    [InlineData(EmissionClass.EuroVI, 30)]
    [InlineData(EmissionClass.EuroIVtoV, 35)]
    [InlineData(EmissionClass.EuroUpToIII, 39)]
    public void Pretul_depinde_de_norma_de_poluare(EmissionClass emission, decimal price) =>
        Assert.Equal(price, _pricing.Quote(Departure, Departure.AddDays(4), false, emission).Cost);

    [Fact]
    public void O_varianta_mai_lunga_dar_mai_ieftina_castiga()
    {
        var options = Table();
        options.Variants.Add(Variant("promoție", 20, 10, 10, 10, 10));
        var pricing = new VignettePricing(Options.Create(options));

        Assert.Equal("promoție", pricing.Quote(Departure, Departure.AddDays(4), false, EmissionClass.EuroVI).Variant);
    }

    [Fact]
    public void Peste_60_de_zile_calatoria_e_refuzata() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _pricing.Quote(Departure, Departure.AddDays(60), false, EmissionClass.EuroVI));

    [Fact]
    public void Tabelul_din_configurare_e_valid() =>
        Assert.True(new VignetteOptionsValidator().Validate(null, Table()).Succeeded);

    [Fact]
    public void Configurare_fara_varianta_de_60_de_zile_e_invalida()
    {
        var options = Table();
        options.Variants.RemoveAll(v => v.Days >= 60);

        Assert.True(new VignetteOptionsValidator().Validate(null, options).Failed);
    }

    [Fact]
    public void Configurare_cu_pret_lipsa_pentru_o_norma_e_invalida()
    {
        var options = Table();
        options.Variants[0].Prices.Remove(EmissionClass.Electric);

        var result = new VignetteOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains("Electric", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Configurare_fara_data_verificarii_e_invalida()
    {
        var options = Table();
        options.PricesCheckedOn = default;

        Assert.True(new VignetteOptionsValidator().Validate(null, options).Failed);
    }
}
