using System.Net;
using System.Text.Json;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Itinerar.IntegrationTests;

/// <summary>Contractul de erori: ProblemDetails, fără stack trace (design.md, decizia 11).</summary>
[Collection(ApiCollection.Name)]
public class ErrorContractTests(ItinerarApiFactory factory)
{
    [Fact]
    public async Task Exceptie_netratata_intoarce_problem_json_fara_detalii_interne()
    {
        using var client = factory
            .WithWebHostBuilder(b => b.ConfigureTestServices(s =>
                s.AddControllers().AddApplicationPart(typeof(ThrowingController).Assembly)))
            .CreateClient();

        var response = await client.GetAsync(new Uri("/test/throw", UriKind.Relative));
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(body);
        Assert.Equal(500, json.RootElement.GetProperty("status").GetInt32());
        Assert.DoesNotContain(ThrowingController.SecretMessage, body, StringComparison.Ordinal);
        Assert.DoesNotContain("   at ", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Ruta_inexistenta_intoarce_problem_json_404()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/nu-exista", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}

[ApiController]
[Route("test")]
public sealed class ThrowingController : ControllerBase
{
    public const string SecretMessage = "detaliu-intern-care-nu-trebuie-sa-iasa";

    [HttpGet("throw")]
    public IActionResult Throw() => throw new InvalidOperationException(SecretMessage);
}
