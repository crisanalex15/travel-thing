using Itinerar.Domain.FuelPrices;

namespace Itinerar.Application.Planning;

public enum CarType
{
    Small,
    Compact,
    Suv,
}

/// <summary>Consumul orientativ (L/100 km) când persoana nu-și știe consumul (design, decizia 6).</summary>
public static class TypicalConsumption
{
    public static decimal For(CarType carType, FuelType fuelType)
    {
        var standard = fuelType switch
        {
            FuelType.BenzinaPremium => FuelType.Benzina,
            FuelType.MotorinaPremium => FuelType.Motorina,
            _ => fuelType,
        };

        return (carType, standard) switch
        {
            (CarType.Small, FuelType.Benzina) => 6.0m,
            (CarType.Small, FuelType.Motorina) => 5.0m,
            (CarType.Small, FuelType.Gpl) => 7.5m,
            (CarType.Compact, FuelType.Benzina) => 7.0m,
            (CarType.Compact, FuelType.Motorina) => 5.5m,
            (CarType.Compact, FuelType.Gpl) => 8.5m,
            (CarType.Suv, FuelType.Benzina) => 9.0m,
            (CarType.Suv, FuelType.Motorina) => 7.0m,
            (CarType.Suv, FuelType.Gpl) => 11.0m,
            _ => throw new ArgumentOutOfRangeException(nameof(carType), $"{carType}/{fuelType}"),
        };
    }
}
