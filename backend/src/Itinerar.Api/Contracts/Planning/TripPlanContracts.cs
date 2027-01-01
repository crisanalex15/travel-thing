using System.ComponentModel.DataAnnotations;
using Itinerar.Application.Abstractions.Planning;
using Itinerar.Application.Planning;
using Itinerar.Domain.FuelPrices;

namespace Itinerar.Api.Contracts.Planning;

public sealed record TripPointRequest
{
    [Required(ErrorMessage = "Numele punctului este obligatoriu.")]
    public string Name { get; init; } = string.Empty;

    [Required(ErrorMessage = "Latitudinea este obligatorie.")]
    public double? Lat { get; init; }

    [Required(ErrorMessage = "Longitudinea este obligatorie.")]
    public double? Lng { get; init; }

    /// <summary>Opțional: locul Google ales din căutare.</summary>
    public string? PlaceId { get; init; }

    public RoutePoint ToPoint() => new(Name, Lat!.Value, Lng!.Value, PlaceId);
}

/// <summary>Planul de calculat (design, decizia 6). Nu se salvează.</summary>
public sealed record TripEstimateRequestDto
{
    [Required(ErrorMessage = "Alege punctul de plecare.")]
    public TripPointRequest? Start { get; init; }

    /// <summary>Opririle, în ordine; cel mult 10.</summary>
    public IReadOnlyList<TripPointRequest> Stops { get; init; } = [];

    [Required(ErrorMessage = "Alege punctul de sosire.")]
    public TripPointRequest? End { get; init; }

    [Required(ErrorMessage = "Alege tipul carburantului.")]
    public FuelType? FuelType { get; init; }

    /// <summary>Consumul mediu în L/100 km; lipsește când persoana nu-l știe.</summary>
    public decimal? Consumption { get; init; }

    /// <summary>Tipul mașinii, pentru consumul orientativ, când lipsește consumul.</summary>
    public CarType? CarType { get; init; }

    /// <summary>Prețul introdus de persoană, în lei pe litru; altfel se folosește prețul mediu.</summary>
    public decimal? FuelPrice { get; init; }

    [Required(ErrorMessage = "Numărul de persoane este obligatoriu.")]
    public int? People { get; init; }

    [Required(ErrorMessage = "Data plecării este obligatorie.")]
    public DateOnly? DepartureDate { get; init; }

    [Required(ErrorMessage = "Data întoarcerii este obligatorie.")]
    public DateOnly? ReturnDate { get; init; }

    public bool HasValidVignette { get; init; }

    /// <summary>Norma de poluare, pentru prețul rovinietei; implicit Euro VI.</summary>
    public EmissionClass EmissionClass { get; init; } = EmissionClass.EuroVI;

    public TripEstimateRequest ToRequest() => new(
        Start!.ToPoint(),
        [.. Stops.Select(s => s.ToPoint())],
        End!.ToPoint(),
        FuelType!.Value,
        Consumption,
        CarType,
        FuelPrice,
        People!.Value,
        DepartureDate!.Value,
        ReturnDate!.Value,
        HasValidVignette,
        EmissionClass);
}

public sealed record RouteLegResponse(decimal DistanceKm, int DurationMinutes, string Polyline);

/// <summary>DistanceMeters e distanța exactă, ca un client să poată reface costul la fel ca serverul.</summary>
public sealed record RouteResponse(
    decimal DistanceKm, int DistanceMeters, int DurationMinutes, string Polyline, IReadOnlyList<RouteLegResponse> Legs);

public sealed record FuelCostResponse(
    decimal Consumption,
    bool ConsumptionIsEstimate,
    decimal Liters,
    decimal? PricePerLiter,
    FuelPriceKind? PriceSource,
    DateOnly? PriceUpdatedAt,
    decimal? Cost,
    decimal? CostMin,
    decimal? CostMax,
    bool MissingPrice);

/// <summary>Variant e null când persoana are rovinietă valabilă.</summary>
public sealed record VignetteCostResponse(int Days, string? Variant, decimal Cost, DateOnly PricesCheckedOn);

/// <summary>Total și PerPerson sunt null când lipsește prețul carburantului.</summary>
public sealed record TripEstimateResponse(
    RouteResponse Route,
    FuelCostResponse Fuel,
    VignetteCostResponse Vignette,
    decimal? Total,
    decimal? PerPerson)
{
    public static TripEstimateResponse From(TripEstimate estimate)
    {
        ArgumentNullException.ThrowIfNull(estimate);
        var (route, cost) = (estimate.Route, estimate.Cost);
        var fuel = cost.Fuel;
        return new TripEstimateResponse(
            new RouteResponse(
                Km(route.DistanceMeters),
                route.DistanceMeters,
                Minutes(route.Duration),
                route.Polyline,
                [.. route.Legs.Select(l => new RouteLegResponse(Km(l.DistanceMeters), Minutes(l.Duration), l.Polyline))]),
            new FuelCostResponse(
                fuel.Consumption, fuel.ConsumptionIsEstimate, fuel.Liters, fuel.PricePerLiter, fuel.PriceSource,
                fuel.PriceUpdatedAt, fuel.Cost, fuel.CostMin, fuel.CostMax, fuel.MissingPrice),
            new VignetteCostResponse(cost.Vignette.Days, cost.Vignette.Variant, cost.Vignette.Cost, estimate.VignettePricesCheckedOn),
            cost.Total,
            cost.PerPerson);
    }

    private static decimal Km(int meters) => Math.Round(meters / 1000m, 1, MidpointRounding.AwayFromZero);

    private static int Minutes(TimeSpan duration) => (int)Math.Round(duration.TotalMinutes, MidpointRounding.AwayFromZero);
}
