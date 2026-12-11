using Itinerar.IntegrationTests.Infrastructure;

namespace Itinerar.IntegrationTests;

/// <summary>Cereri cu credențiale (cookie-ul de refresh) doar de la aplicația web (design.md, decizia 6).</summary>
[Collection(ApiCollection.Name)]
public class CorsTests(ItinerarApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateHttpsClient();

    [Fact]
    public async Task Originea_aplicatiei_web_primeste_permisiunea_pentru_credentiale()
    {
        var response = await PreflightAsync("http://localhost:5173");

        Assert.Equal("http://localhost:5173", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal("true", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Credentials")));
    }

    [Fact]
    public async Task O_origine_straina_nu_primeste_permisiunea()
    {
        var response = await PreflightAsync("https://site-strain.example");

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    private async Task<HttpResponseMessage> PreflightAsync(string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/auth/refresh");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        return await _client.SendAsync(request);
    }
}
