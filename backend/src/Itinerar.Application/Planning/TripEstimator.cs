using Itinerar.Application.Abstractions.Planning;
using Itinerar.Application.FuelPrices;
using Itinerar.Domain.FuelPrices;
using Microsoft.Extensions.Options;

namespace Itinerar.Application.Planning;

/// <summary>Un plan de calculat. Câmpurile lipsă le respinge API-ul; aici se verifică valorile.</summary>
public sealed record TripEstimateRequest(
    RoutePoint Start,
    IReadOnlyList<RoutePoint> Stops,
    RoutePoint End,
    FuelType FuelType,
    decimal? Consumption,
    CarType? CarType,
    decimal? FuelPrice,
    int People,
    DateOnly DepartureDate,
    DateOnly ReturnDate,
    bool HasValidVignette,
    EmissionClass EmissionClass = EmissionClass.EuroVI);

public sealed record TripEstimate(Route Route, TripCostResult Cost, DateOnly VignettePricesCheckedOn);

public enum TripEstimateStatus
{
    Estimated,
    Invalid,
    RouteNotFound,
    NotConfigured,
}

public sealed record TripEstimateOutcome(
    TripEstimateStatus Status,
    TripEstimate? Estimate = null,
    IReadOnlyDictionary<string, string[]>? Errors = null);

/// <summary>
/// Calculul unui plan (specificația „planificare”): validarea, traseul, prețul carburantului, rovinieta și costurile.
/// Nu salvează nimic.
/// </summary>
public sealed class TripEstimator(
    IRouteProvider routes,
    FuelPriceQuery fuelPrices,
    VignettePricing vignettes,
    IOptions<VignetteOptions> vignetteOptions)
{
    public const int MaxStops = 10;
    public const int MaxPeople = 9;
    public const decimal MinConsumption = 1m;
    public const decimal MaxConsumption = 50m;

    public async Task<TripEstimateOutcome> EstimateAsync(TripEstimateRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return new TripEstimateOutcome(TripEstimateStatus.Invalid, Errors: errors);
        }

        if (!routes.IsConfigured)
        {
            return new TripEstimateOutcome(TripEstimateStatus.NotConfigured);
        }

        var route = await routes.ComputeRouteAsync([request.Start, .. request.Stops, request.End], cancellationToken);
        if (route is null)
        {
            return new TripEstimateOutcome(TripEstimateStatus.RouteNotFound);
        }

        var (consumption, isEstimate) = request.Consumption is { } known
            ? (known, false)
            : (TypicalConsumption.For(request.CarType!.Value, request.FuelType), true);
        var average = request.FuelPrice is null ? await fuelPrices.GetAsync(request.FuelType, cancellationToken) : null;
        var vignette = vignettes.Quote(request.DepartureDate, request.ReturnDate, request.HasValidVignette, request.EmissionClass);

        var cost = TripCost.Calculate(
            route.DistanceMeters, consumption, isEstimate, request.FuelPrice, average, vignette, request.People);
        return new TripEstimateOutcome(
            TripEstimateStatus.Estimated,
            new TripEstimate(route, cost, vignetteOptions.Value.PricesCheckedOn));
    }

    /// <summary>Erorile pe câmpuri, cu numele din JSON-ul cererii.</summary>
    public static Dictionary<string, string[]> Validate(TripEstimateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new Dictionary<string, List<string>>();
        void Add(string field, string message)
        {
            if (!errors.TryGetValue(field, out var list))
            {
                errors[field] = list = [];
            }

            list.Add(message);
        }

        ValidatePoint(request.Start, "start", Add);
        ValidatePoint(request.End, "end", Add);
        if (request.Stops.Count > MaxStops)
        {
            Add("stops", $"Un plan poate avea cel mult {MaxStops} opriri.");
        }

        for (var i = 0; i < request.Stops.Count; i++)
        {
            ValidatePoint(request.Stops[i], $"stops[{i}]", Add);
        }

        if (request.Consumption is { } consumption)
        {
            if (consumption < MinConsumption || consumption > MaxConsumption)
            {
                Add("consumption", $"Consumul trebuie să fie între {MinConsumption} și {MaxConsumption} L/100 km.");
            }
        }
        else if (request.CarType is null)
        {
            Add("carType", "Alege tipul mașinii sau introdu consumul.");
        }

        if (request.FuelPrice is { } price && !FuelPriceMath.IsPlausible(price))
        {
            Add("fuelPrice", $"Prețul trebuie să fie între {FuelPriceMath.MinPlausiblePrice} și {FuelPriceMath.MaxPlausiblePrice} lei pe litru.");
        }

        if (request.People is < 1 or > MaxPeople)
        {
            Add("people", $"Numărul de persoane trebuie să fie între 1 și {MaxPeople}.");
        }

        var days = VignettePricing.TripDays(request.DepartureDate, request.ReturnDate);
        if (days < 1)
        {
            Add("returnDate", "Data întoarcerii nu poate fi înainte de data plecării.");
        }
        else if (days > VignettePricing.MaxTripDays)
        {
            Add("returnDate", $"O călătorie poate avea cel mult {VignettePricing.MaxTripDays} de zile.");
        }

        return errors.ToDictionary(e => e.Key, e => e.Value.ToArray());
    }

    private static void ValidatePoint(RoutePoint point, string field, Action<string, string> add)
    {
        if (string.IsNullOrWhiteSpace(point.Name))
        {
            add($"{field}.name", "Punctul are nevoie de un nume.");
        }

        if (point.Latitude is < -90 or > 90 || point.Longitude is < -180 or > 180)
        {
            add(field, "Coordonatele punctului nu sunt valide.");
        }
    }
}
