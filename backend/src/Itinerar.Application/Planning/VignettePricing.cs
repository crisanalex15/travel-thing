using Microsoft.Extensions.Options;

namespace Itinerar.Application.Planning;

/// <summary>Norma de poluare: de la 1 octombrie 2026 (Ordinul MTI 888/2026), prețul rovinietei depinde de ea.</summary>
public enum EmissionClass
{
    EuroVI,
    Electric,
    EuroIVtoV,
    EuroUpToIII,
}

/// <summary>Tabelul rovinietei pentru autoturisme (design, decizia 5), în <c>appsettings.json</c>.</summary>
public sealed class VignetteOptions
{
    public const string SectionName = "Vignette";

    /// <summary>Data la care prețurile au fost verificate.</summary>
    public DateOnly PricesCheckedOn { get; set; }

    public List<VignetteVariant> Variants { get; } = [];
}

public sealed class VignetteVariant
{
    public string Name { get; set; } = string.Empty;

    public int Days { get; set; }

    /// <summary>Prețul în lei pentru fiecare normă de poluare.</summary>
    public Dictionary<EmissionClass, decimal> Prices { get; } = [];
}

public sealed class VignetteOptionsValidator : IValidateOptions<VignetteOptions>
{
    public ValidateOptionsResult Validate(string? name, VignetteOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var errors = new List<string>();

        if (options.PricesCheckedOn == default)
        {
            errors.Add("Vignette:PricesCheckedOn lipsește.");
        }

        if (!options.Variants.Any(v => v.Days >= VignettePricing.MaxTripDays))
        {
            errors.Add($"Vignette:Variants trebuie să aibă o variantă de cel puțin {VignettePricing.MaxTripDays} de zile.");
        }

        foreach (var variant in options.Variants)
        {
            if (string.IsNullOrWhiteSpace(variant.Name) || variant.Days <= 0)
            {
                errors.Add($"Varianta „{variant.Name}” are nevoie de nume și de un număr pozitiv de zile.");
            }

            foreach (var emission in Enum.GetValues<EmissionClass>())
            {
                if (!variant.Prices.TryGetValue(emission, out var price) || price <= 0)
                {
                    errors.Add($"Varianta „{variant.Name}” nu are un preț pozitiv pentru {emission}.");
                }
            }
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}

/// <summary>Alege cea mai ieftină rovinietă care acoperă zilele călătoriei (specificația „planificare”).</summary>
public sealed class VignettePricing(IOptions<VignetteOptions> options)
{
    /// <summary>O călătorie poate avea cel mult atâtea zile.</summary>
    public const int MaxTripDays = 60;

    /// <summary>Zilele, de la plecare până la întoarcere, inclusiv.</summary>
    public static int TripDays(DateOnly departure, DateOnly returnDate) => returnDate.DayNumber - departure.DayNumber + 1;

    public VignetteQuote Quote(DateOnly departure, DateOnly returnDate, bool hasValidVignette, EmissionClass emissionClass)
    {
        var days = TripDays(departure, returnDate);
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1, nameof(returnDate));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(days, MaxTripDays, nameof(returnDate));

        if (hasValidVignette)
        {
            return new VignetteQuote(days, null, 0m);
        }

        var cheapest = options.Value.Variants
            .Where(v => v.Days >= days)
            .MinBy(v => v.Prices[emissionClass])!;
        return new VignetteQuote(days, cheapest.Name, cheapest.Prices[emissionClass]);
    }
}
