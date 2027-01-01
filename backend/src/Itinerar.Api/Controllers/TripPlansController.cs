using Itinerar.Api.Contracts.Planning;
using Itinerar.Api.RateLimiting;
using Itinerar.Application.Planning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Itinerar.Api.Controllers;

/// <summary>Calculul unui plan de drum (specificația „planificare”). Public și fără salvare.</summary>
[ApiController]
[Route("api/trip-plans")]
public sealed class TripPlansController(TripEstimator estimator) : ControllerBase
{
    /// <summary>Traseul prin toate punctele, în ordine, și costul estimat: carburant, rovinietă, total și pe persoană.</summary>
    [HttpPost("estimate")]
    [EnableRateLimiting(TripEstimateRateLimit.PolicyName)]
    [ProducesResponseType<TripEstimateResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<TripEstimateResponse>> Estimate(TripEstimateRequestDto request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var outcome = await estimator.EstimateAsync(request.ToRequest(), cancellationToken);

        switch (outcome.Status)
        {
            case TripEstimateStatus.Estimated:
                return TripEstimateResponse.From(outcome.Estimate!);

            case TripEstimateStatus.Invalid:
                foreach (var (field, messages) in outcome.Errors!)
                {
                    foreach (var message in messages)
                    {
                        ModelState.AddModelError(field, message);
                    }
                }

                return ValidationProblem(ModelState);

            case TripEstimateStatus.RouteNotFound:
                return Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    title: "Traseul nu poate fi calculat: între puncte nu există drum cu mașina.",
                    type: "RouteNotFound");

            default:
                return Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Planificarea nu e configurată pe server.");
        }
    }
}
