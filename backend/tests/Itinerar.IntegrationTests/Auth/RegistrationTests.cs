using System.Net;
using System.Net.Http.Json;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace Itinerar.IntegrationTests.Auth;

/// <summary>Cerința „Înregistrare cu email și parolă”.</summary>
[Collection(ApiCollection.Name)]
public class RegistrationTests(ItinerarApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Inregistrare_reusita()
    {
        var email = AuthTestHelpers.NewEmail();

        var response = await _client.RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var user = await factory.FindUserAsync(email);
        Assert.NotNull(user);
        Assert.False(user.EmailConfirmed);
        Assert.Equal("Ana", user.DisplayName);

        var message = await factory.Emails.WaitForEmailAsync(email);
        Assert.Equal("Confirmă-ți adresa de email", message.Subject);
        var (path, query) = FakeEmailTransport.ParseLink(message);
        Assert.Equal("/confirmare", path);
        Assert.Equal(user.Id.ToString(), query["userId"]);
        Assert.False(string.IsNullOrEmpty(query["token"]));
    }

    [Fact]
    public async Task Parola_prea_scurta()
    {
        var email = AuthTestHelpers.NewEmail();

        var response = await _client.RegisterAsync(email, password: "scurta123");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        var errors = Assert.Single(problem!.Errors, e => string.Equals(e.Key, "password", StringComparison.OrdinalIgnoreCase));
        Assert.Contains("Parola trebuie să aibă cel puțin 10 caractere.", errors.Value);
        Assert.Null(await factory.FindUserAsync(email));
        await factory.Emails.AssertNoEmailAsync(email);
    }

    [Fact]
    public async Task Email_deja_folosit()
    {
        var email = AuthTestHelpers.NewEmail();
        var first = await _client.RegisterAsync(email);
        var originalUser = await factory.FindUserAsync(email);
        await factory.Emails.WaitForEmailAsync(email);

        var second = await _client.RegisterAsync(email, password: "alta-parola-456", displayName: "Altcineva");

        // Același răspuns ca la o înregistrare reușită.
        Assert.Equal(first.StatusCode, second.StatusCode);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
        Assert.Equal(first.Content.Headers.ContentType, second.Content.Headers.ContentType);

        // Nu s-a creat un al doilea cont și nu s-a modificat cel existent.
        var user = await factory.FindUserAsync(email);
        Assert.Equal(originalUser!.Id, user!.Id);
        Assert.Equal(originalUser.PasswordHash, user.PasswordHash);
        Assert.Equal("Ana", user.DisplayName);

        // Proprietarul adresei primește mesajul „ai deja cont”, cu link spre resetare.
        var notice = await factory.Emails.WaitForEmailAsync(email, count: 2);
        Assert.Equal("Ai deja un cont Itinerar", notice.Subject);
        Assert.Equal("/parola-uitata", FakeEmailTransport.ParseLink(notice).Path);
    }
}
