using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace Itinerar.IntegrationTests.Auth;

/// <summary>Cerințele „Autentificare cu email și parolă” și „Transportul refresh token-ului pe tip de client”.</summary>
[Collection(ApiCollection.Name)]
public class LoginTests(ItinerarApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateHttpsClient();

    [Fact]
    public async Task Autentificare_reusita()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);

        var response = await _client.LoginAsync(email, "mobile");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrEmpty(body.GetProperty("accessToken").GetString()));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("refreshToken").GetString()));
        Assert.True(body.GetProperty("accessTokenExpiresAt").GetDateTimeOffset() <= DateTimeOffset.UtcNow.AddMinutes(15));
    }

    [Fact]
    public async Task Date_gresite_dau_acelasi_mesaj_pentru_email_inexistent_si_parola_gresita()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);

        var wrongPassword = await _client.LoginAsync(email, "web", password: "parola-gresita-1");
        var unknownEmail = await _client.LoginAsync(AuthTestHelpers.NewEmail(), "web");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        var a = await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>();
        var b = await unknownEmail.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Email sau parolă greșită.", a!.Title);
        Assert.Equal(a.Title, b!.Title);
        Assert.Equal(a.Detail, b.Detail);
        Assert.False(wrongPassword.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Cont_neconfirmat()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterAndGetConfirmationLinkAsync(factory, email);

        var response = await _client.LoginAsync(email, "mobile");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Emailul nu este confirmat.", problem!.Title);
    }

    [Fact]
    public async Task Client_web_primeste_refresh_token_ul_doar_in_cookie_httpOnly_Secure_Strict()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);

        var response = await _client.LoginAsync(email, "web");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("itinerar_rt=", cookie, StringComparison.Ordinal);
        var attributes = cookie.Split(';', StringSplitOptions.TrimEntries).Skip(1).ToList();
        Assert.Contains("httponly", attributes, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("secure", attributes, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", attributes, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("path=/auth", attributes, StringComparer.OrdinalIgnoreCase);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.TryGetProperty("refreshToken", out _));
        Assert.True(body.TryGetProperty("accessToken", out _));
    }

    [Fact]
    public async Task Client_mobil_primeste_refresh_token_ul_in_corp_fara_cookie()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);

        var response = await _client.LoginAsync(email, "mobile");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrEmpty(body.GetProperty("refreshToken").GetString()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("desktop")]
    public async Task Tipul_clientului_e_obligatoriu_si_trebuie_sa_fie_web_sau_mobile(string? clientType)
    {
        var response = await _client.PostAsJsonAsync(
            "/auth/login", new { email = "ana@example.com", password = AuthTestHelpers.ValidPassword, clientType });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
