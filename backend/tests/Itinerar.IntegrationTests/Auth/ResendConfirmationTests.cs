using System.Net;
using Itinerar.IntegrationTests.Infrastructure;

namespace Itinerar.IntegrationTests.Auth;

/// <summary>Scenariul „Retrimitere” din cerința „Confirmarea emailului”.</summary>
[Collection(ApiCollection.Name)]
public class ResendConfirmationTests(ItinerarApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Cont_neconfirmat_primeste_un_link_nou_care_functioneaza()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterAndGetConfirmationLinkAsync(factory, email);

        var response = await _client.ResendConfirmationAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var resent = await factory.Emails.WaitForEmailAsync(email, count: 2);
        var (_, query) = FakeEmailTransport.ParseLink(resent);
        Assert.Equal(HttpStatusCode.NoContent, (await _client.ConfirmEmailAsync(query["userId"], query["token"])).StatusCode);
    }

    [Fact]
    public async Task Cont_confirmat_raspunde_la_fel_dar_nu_trimite_nimic()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);

        var response = await _client.ResendConfirmationAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        await factory.Emails.AssertNoEmailAsync(email, expectedCount: 1);
    }

    [Fact]
    public async Task Adresa_fara_cont_raspunde_la_fel_dar_nu_trimite_nimic()
    {
        var email = AuthTestHelpers.NewEmail();

        var response = await _client.ResendConfirmationAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync());
        await factory.Emails.AssertNoEmailAsync(email);
    }
}
