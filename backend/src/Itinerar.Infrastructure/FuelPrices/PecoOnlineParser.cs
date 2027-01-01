using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Itinerar.Application.Abstractions.FuelPrices;

namespace Itinerar.Infrastructure.FuelPrices;

/// <summary>
/// Citește paginile peco-online.ro (design, decizia 2). Nu depinde de HTML-ul afișat:
/// rezultatele căutării și seria de statistici sunt date JavaScript încorporate în pagină.
/// </summary>
public static partial class PecoOnlineParser
{
    private const string RateLimitMessage = "Prea multe cautari";

    /// <summary>Rezultatul unei căutări pe județ.</summary>
    public static PecoSearchPage ParseSearch(string html)
    {
        ArgumentNullException.ThrowIfNull(html);
        var token = ParseToken(html);

        if (html.Contains(RateLimitMessage, StringComparison.OrdinalIgnoreCase))
        {
            return new PecoSearchPage(CountySearchStatus.RateLimited, [], token);
        }

        var match = ResultsPattern().Match(html);
        if (!match.Success)
        {
            throw new FormatException("Pagina de căutare peco-online nu mai conține lista de rezultate.");
        }

        var json = UnescapeJsString(match.Groups["json"].Value);
        var stations = new List<PecoStation>();
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var row in document.RootElement.EnumerateArray())
            {
                // [rețea, latitudine, longitudine, localitate, adresă, preț]
                if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() < 6 || row[5].ValueKind != JsonValueKind.Number)
                {
                    continue;
                }

                stations.Add(new PecoStation(
                    row[0].GetString() ?? string.Empty,
                    row[1].GetDouble(),
                    row[2].GetDouble(),
                    row[3].GetString() ?? string.Empty,
                    row[4].GetString() ?? string.Empty,
                    row[5].GetDecimal()));
            }
        }

        return new PecoSearchPage(CountySearchStatus.Found, stations, token);
    }

    /// <summary>Token-ul semnat pe care pagina îl cere la următoarea căutare; null dacă lipsește.</summary>
    public static PecoToken? ParseToken(string html)
    {
        ArgumentNullException.ThrowIfNull(html);
        var match = TokenPattern().Match(html);
        if (!match.Success)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(match.Groups["json"].Value);
            var root = document.RootElement;
            var expires = root.GetProperty("expires");
            return new PecoToken(
                root.GetProperty("action").GetString() ?? string.Empty,
                expires.ValueKind == JsonValueKind.Number ? expires.GetInt64().ToString(CultureInfo.InvariantCulture) : expires.GetString() ?? string.Empty,
                root.GetProperty("nonce").GetString() ?? string.Empty,
                root.GetProperty("token").GetString() ?? string.Empty);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Rețelele de benzinării bifate implicit în formular (trimise ca <c>retele[]</c>).</summary>
    public static IReadOnlyList<string> ParseNetworks(string html)
    {
        ArgumentNullException.ThrowIfNull(html);
        return [.. NetworkPattern().Matches(html).Select(m => m.Groups["id"].Value).Distinct()];
    }

    /// <summary>Ultima zi din seria „Benzina / Motorina” din pagina de statistici; null dacă seria lipsește.</summary>
    public static NationalPriceReading? ParseStatistics(string html)
    {
        ArgumentNullException.ThrowIfNull(html);
        var last = StatisticsRowPattern().Matches(html).LastOrDefault();
        if (last is null)
        {
            return null;
        }

        var year = int.Parse(last.Groups["year"].Value, CultureInfo.InvariantCulture);
        var month = int.Parse(last.Groups["month"].Value, CultureInfo.InvariantCulture) + 1; // lunile din JavaScript încep de la 0
        var day = int.Parse(last.Groups["day"].Value, CultureInfo.InvariantCulture);
        var benzina = decimal.Parse(last.Groups["benzina"].Value, CultureInfo.InvariantCulture);
        var motorina = decimal.Parse(last.Groups["motorina"].Value, CultureInfo.InvariantCulture);
        return new NationalPriceReading(new DateOnly(year, month, day), benzina, motorina);
    }

    /// <summary>Conținutul unui șir JavaScript între apostrofuri, cu secvențele de escape rezolvate.</summary>
    internal static string UnescapeJsString(string value)
    {
        var builder = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (c != '\\' || i == value.Length - 1)
            {
                builder.Append(c);
                continue;
            }

            var next = value[++i];
            switch (next)
            {
                case 'n': builder.Append('\n'); break;
                case 'r': builder.Append('\r'); break;
                case 't': builder.Append('\t'); break;
                case 'u' when i + 4 < value.Length:
                    builder.Append((char)int.Parse(value.AsSpan(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    i += 4;
                    break;
                default: builder.Append(next); break;
            }
        }

        return builder.ToString();
    }

    [GeneratedRegex(@"var\s+rezultate\s*=\s*JSON\.parse\('(?<json>(?:[^'\\]|\\.)*)'\)", RegexOptions.Singleline)]
    private static partial Regex ResultsPattern();

    [GeneratedRegex(@"name=""retea""\s+id=""(?<id>[^""]+)""\s+checked")]
    private static partial Regex NetworkPattern();

    [GeneratedRegex(@"locationTokenPayload\s*=\s*(?<json>\{[^}]*\})")]
    private static partial Regex TokenPattern();

    [GeneratedRegex(@"\bdata2\.addRow\(\[new Date\((?<year>\d{4}),\s*(?<month>\d{1,2}),\s*(?<day>\d{1,2})\),\s*(?<benzina>\d+(?:\.\d+)?),\s*(?<motorina>\d+(?:\.\d+)?)\]\)")]
    private static partial Regex StatisticsRowPattern();
}

/// <summary>O pagină de rezultate: starea căutării, benzinăriile și token-ul pentru căutarea următoare.</summary>
public sealed record PecoSearchPage(CountySearchStatus Status, IReadOnlyList<PecoStation> Stations, PecoToken? NextToken);

public sealed record PecoStation(string Network, double Latitude, double Longitude, string Locality, string Address, decimal Price);

/// <summary>Câmpurile <c>req_*</c> cerute de formularul de căutare.</summary>
public sealed record PecoToken(string Action, string Expires, string Nonce, string Token);
