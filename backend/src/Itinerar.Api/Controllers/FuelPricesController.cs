using Itinerar.Api.Contracts.FuelPrices;
using Itinerar.Application.FuelPrices;
using Microsoft.AspNetCore.Mvc;

namespace Itinerar.Api.Controllers;

/// <summary>Prețurile carburanților (specificația „preturi-carburant”).</summary>
[ApiController]
[Route("api/fuel-prices")]
public sealed class FuelPricesController(FuelPriceQuery query) : ControllerBase
{
    /// <summary>Prețul pe țară pentru fiecare tip de carburant, public, fără autentificare.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<FuelPriceResponse>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<FuelPriceResponse>> Get(CancellationToken cancellationToken)
    {
        var prices = await query.GetAllAsync(cancellationToken);
        return [.. prices.Select(FuelPriceResponse.From)];
    }
}
