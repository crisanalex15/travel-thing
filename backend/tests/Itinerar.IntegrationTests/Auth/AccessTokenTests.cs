using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Itinerar.Application.Abstractions.Accounts;
using Itinerar.Infrastructure.Auth;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Itinerar.IntegrationTests.Auth;

/// <summary>Cerința „Token de acces cu durată scurtă”.</summary>
[Collection(ApiCollection.Name)]
public class AccessTokenTests(ItinerarApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateHttpsClient();

    [Fact]
    public async Task Acces_cu_token_valid()
    {
        var email = AuthTestHelpers.NewEmail();
        var token = await LoginAndGetAccessTokenAsync(email);

        var response = await GetMeAsync(token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(email, me.GetProperty("email").GetString());
        Assert.Equal("Ana", me.GetProperty("displayName").GetString());
    }

    [Fact]
    public async Task Acces_fara_token()
    {
        var response = await GetMeAsync(token: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Acces_cu_token_expirat()
    {
        var email = AuthTestHelpers.NewEmail();
        await LoginAndGetAccessTokenAsync(email);
        var user = await factory.FindUserAsync(email);

        // Token emis acum 16 minute: a expirat de un minut, peste toleranța de ceas de 30 de secunde.
        var issuer = new JwtAccessTokenIssuer(
            factory.Services.GetRequiredService<IOptions<JwtOptions>>(),
            new FakeTimeProvider(DateTimeOffset.UtcNow.AddMinutes(-16)));
        var expired = issuer.Issue(new Account(user!.Id, email, "Ana", EmailConfirmed: true));

        var response = await GetMeAsync(expired.Value);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Acces_cu_token_modificat()
    {
        var token = await LoginAndGetAccessTokenAsync(AuthTestHelpers.NewEmail());
        var parts = token.Split('.');

        // Schimbăm conținutul (alt „sub”) fără să refacem semnătura.
        var payload = System.Text.Encoding.UTF8.GetString(System.Buffers.Text.Base64Url.DecodeFromChars(parts[1]));
        var forged = payload.Replace("\"sub\":\"", "\"sub\":\"0", StringComparison.Ordinal);
        var tampered = $"{parts[0]}.{System.Buffers.Text.Base64Url.EncodeToString(System.Text.Encoding.UTF8.GetBytes(forged))}.{parts[2]}";

        var response = await GetMeAsync(tampered);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Acces_cu_token_semnat_cu_alta_cheie()
    {
        var email = AuthTestHelpers.NewEmail();
        await LoginAndGetAccessTokenAsync(email);
        var user = await factory.FindUserAsync(email);
        var real = factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value;
        var foreignKey = Options.Create(new JwtOptions
        {
            Issuer = real.Issuer,
            Audience = real.Audience,
            SigningKey = "o-cheie-straina-de-cel-putin-32-de-caractere",
        });
        var forged = new JwtAccessTokenIssuer(foreignKey, TimeProvider.System)
            .Issue(new Account(user!.Id, email, "Ana", EmailConfirmed: true));

        var response = await GetMeAsync(forged.Value);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<string> LoginAndGetAccessTokenAsync(string email)
    {
        await _client.RegisterConfirmedAsync(factory, email);
        var login = await _client.LoginAsync(email, "mobile");
        login.EnsureSuccessStatusCode();
        return (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;
    }

    private Task<HttpResponseMessage> GetMeAsync(string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/auth/me");
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return _client.SendAsync(request);
    }
}
