using Itinerar.Application.Abstractions.FuelPrices;
using Itinerar.Infrastructure.FuelPrices;

namespace Itinerar.UnitTests.FuelPrices;

/// <summary>Parserul, pe pagini salvate de pe peco-online.ro (16 decembrie 2026).</summary>
public class PecoOnlineParserTests
{
    private static string Page(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "FuelPrices", "Pagini", name));

    [Fact]
    public void Cautarea_pe_judet_da_benzinariile_cu_pretul_si_locul()
    {
        var page = PecoOnlineParser.ParseSearch(Page("cautare-arad-benzina.html"));

        Assert.Equal(CountySearchStatus.Found, page.Status);
        Assert.Equal(57, page.Stations.Count);
        var first = page.Stations[0];
        Assert.Equal("Petrom", first.Network);
        Assert.Equal("Arad", first.Locality);
        Assert.Equal(8.91m, first.Price);
        Assert.Equal(46.17491, first.Latitude, 5);
        Assert.Equal(21.36756, first.Longitude, 5);
        Assert.All(page.Stations, s => Assert.InRange(s.Price, 8m, 10m));
    }

    [Fact]
    public void Cautarea_in_Bucuresti_are_toate_statiile()
    {
        var page = PecoOnlineParser.ParseSearch(Page("cautare-bucuresti-motorina.html"));

        Assert.Equal(CountySearchStatus.Found, page.Status);
        Assert.Equal(147, page.Stations.Count);
        Assert.Equal(9.77m, page.Stations[0].Price);
    }

    [Fact]
    public void Cautarea_fara_rezultate_da_o_lista_goala()
    {
        var page = PecoOnlineParser.ParseSearch(Page("cautare-fara-rezultate.html"));

        Assert.Equal(CountySearchStatus.Found, page.Status);
        Assert.Empty(page.Stations);
    }

    [Fact]
    public void Mesajul_prea_multe_cautari_inseamna_limitare()
    {
        var page = PecoOnlineParser.ParseSearch(Page("cautare-limitata.html"));

        Assert.Equal(CountySearchStatus.RateLimited, page.Status);
        Assert.Empty(page.Stations);
    }

    [Theory]
    [InlineData("pagina-principala.html")]
    [InlineData("cautare-arad-benzina.html")]
    public void Pagina_are_tokenul_pentru_cautarea_urmatoare(string name)
    {
        var token = PecoOnlineParser.ParseToken(Page(name));

        Assert.NotNull(token);
        Assert.Equal("location_ro", token.Action);
        Assert.Matches("^[0-9]+$", token.Expires);
        Assert.NotEmpty(token.Nonce);
        Assert.Matches("^[0-9a-f]{64}$", token.Token);
    }

    [Fact]
    public void O_pagina_schimbata_e_raportata_nu_citita_gresit()
    {
        Assert.Throws<FormatException>(() => PecoOnlineParser.ParseSearch("<html><body>alt site</body></html>"));
        Assert.Null(PecoOnlineParser.ParseToken("<html></html>"));
        Assert.Null(PecoOnlineParser.ParseStatistics("<html></html>"));
    }

    [Fact]
    public void Statisticile_dau_ultima_zi_pentru_benzina_si_motorina()
    {
        var reading = PecoOnlineParser.ParseStatistics(Page("statistici.html"));

        Assert.NotNull(reading);
        Assert.Equal(new DateOnly(2026, 12, 15), reading.Date);
        Assert.Equal(8.95m, reading.Benzina);
        Assert.Equal(9.80m, reading.Motorina);
    }

    [Theory]
    [InlineData(@"[[""O\'Brien""]]", @"[[""O'Brien""]]")]
    [InlineData(@"a\\b", @"a\b")]
    [InlineData(@"ă", "ă")]
    public void Sirurile_JavaScript_se_decodeaza(string input, string expected) =>
        Assert.Equal(expected, PecoOnlineParser.UnescapeJsString(input));

    [Fact]
    public void Pagina_principala_da_retelele_bifate_implicit()
    {
        var networks = PecoOnlineParser.ParseNetworks(Page("pagina-principala.html"));

        Assert.Equal(20, networks.Count);
        Assert.Contains("Petrom", networks);
        Assert.Contains("Lukoil", networks);
    }
}
