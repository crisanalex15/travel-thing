using Itinerar.Application.Abstractions.FuelPrices;
using Itinerar.Domain.FuelPrices;

namespace Itinerar.Infrastructure.FuelPrices;

/// <summary>
/// Citește peco-online.ro ca un vizitator obișnuit: o pagină, apoi căutarea cu token-ul primit în ea.
/// Pauzele dintre căutări le pune <c>FuelPriceRefresher</c>.
/// </summary>
public sealed class PecoOnlineClient(HttpClient http) : IFuelPriceSource
{
    public static readonly Uri BaseAddress = new("https://www.peco-online.ro/");
    public const string UserAgent = "Itinerar/1.0 (proiect de licenta)";

    private PecoToken? _token;
    private IReadOnlyList<string> _networks = [];

    public static string PecoFuelId(FuelType fuelType) => fuelType switch
    {
        FuelType.Benzina => "Benzina_Regular",
        FuelType.Motorina => "Motorina_Regular",
        FuelType.Gpl => "GPL",
        FuelType.BenzinaPremium => "Benzina_Premium",
        FuelType.MotorinaPremium => "Motorina_Premium",
        _ => throw new ArgumentOutOfRangeException(nameof(fuelType), fuelType, null),
    };

    public async Task<NationalPriceReading?> FetchNationalAsync(CancellationToken cancellationToken)
    {
        var html = await http.GetStringAsync(new Uri("istoric.php", UriKind.Relative), cancellationToken);
        return PecoOnlineParser.ParseStatistics(html);
    }

    public async Task<CountySearchResult> SearchCountyAsync(FuelType fuelType, string county, CancellationToken cancellationToken)
    {
        if (_token is null || _networks.Count == 0)
        {
            var home = await http.GetStringAsync(new Uri("index.php", UriKind.Relative), cancellationToken);
            _token = PecoOnlineParser.ParseToken(home)
                ?? throw new FormatException("Pagina principală peco-online nu mai conține token-ul de căutare.");
            _networks = PecoOnlineParser.ParseNetworks(home);
        }

        var fields = new List<KeyValuePair<string, string>>
        {
            new("carburant", PecoFuelId(fuelType)),
            new("locatie", "Judet"),
            new("nume_locatie", county),
            new("req_action", _token.Action),
            new("req_expires", _token.Expires),
            new("req_nonce", _token.Nonce),
            new("req_token", _token.Token),
        };
        fields.AddRange(_networks.Select(n => new KeyValuePair<string, string>("retele[]", n)));

        using var content = new FormUrlEncodedContent(fields);
        using var response = await http.PostAsync(new Uri("index.php", UriKind.Relative), content, cancellationToken);
        response.EnsureSuccessStatusCode();
        var page = PecoOnlineParser.ParseSearch(await response.Content.ReadAsStringAsync(cancellationToken));

        // Token-ul e de unică folosință: următoarea căutare îl folosește pe cel din pagina primită acum.
        _token = page.NextToken;

        return page.Status == CountySearchStatus.RateLimited
            ? CountySearchResult.RateLimited
            : CountySearchResult.Found([.. page.Stations.Select(s => s.Price)]);
    }
}
