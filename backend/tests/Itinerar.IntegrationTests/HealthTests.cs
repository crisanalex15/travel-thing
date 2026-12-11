using System.Net;
using Itinerar.IntegrationTests.Infrastructure;

namespace Itinerar.IntegrationTests;

[Collection(ApiCollection.Name)]
public class HealthTests(ItinerarApiFactory factory)
{
    [Fact]
    public async Task Health_raspunde_Healthy_cand_baza_de_date_e_disponibila()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
