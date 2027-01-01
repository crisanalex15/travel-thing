using Itinerar.Application.FuelPrices;

namespace Itinerar.UnitTests.FuelPrices;

public class FuelPriceMathTests
{
    [Fact]
    public void Mediana_unui_numar_impar_de_valori_e_cea_din_mijloc() =>
        Assert.Equal(8.92m, FuelPriceMath.Median([8.95m, 8.90m, 8.92m]));

    [Fact]
    public void Mediana_unui_numar_par_de_valori_e_media_celor_din_mijloc() =>
        Assert.Equal(8.925m, FuelPriceMath.Median([8.90m, 8.92m, 8.93m, 9.10m]));

    [Fact]
    public void Mediana_unei_liste_goale_lipseste() => Assert.Null(FuelPriceMath.Median([]));

    [Theory]
    [InlineData(0.89, false)]
    [InlineData(3, true)]
    [InlineData(8.92, true)]
    [InlineData(20, true)]
    [InlineData(89.2, false)]
    public void Preturile_nerealiste_se_ignora(decimal price, bool plausible) =>
        Assert.Equal(plausible, FuelPriceMath.IsPlausible(price));

    [Fact]
    public void Counties_are_41_de_judete_si_Bucurestiul_fara_dubluri()
    {
        Assert.Equal(42, Counties.All.Count);
        Assert.Equal(42, Counties.All.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Contains("Bucuresti", Counties.All);
        Assert.All(Counties.All, c => Assert.Matches("^[A-Za-z -]+$", c));
    }
}
