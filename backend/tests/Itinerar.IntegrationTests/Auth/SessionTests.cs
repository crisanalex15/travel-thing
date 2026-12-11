using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Itinerar.IntegrationTests.Auth;

/// <summary>
/// Cerințele „Reînnoirea sesiunii cu rotire”, „Detectarea refolosirii unui refresh token”,
/// „Deconectare de pe dispozitivul curent” și „Deconectare de pe toate dispozitivele”.
/// </summary>
[Collection(ApiCollection.Name)]
public class SessionTests(ItinerarApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateHttpsClient();

    // ---------- Reînnoire ----------

    [Fact]
    public async Task Reinnoire_reusita_pe_mobil()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);
        var t1 = await LoginMobileAsync(email);

        var response = await RefreshMobileAsync(t1);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var t2 = body.GetProperty("refreshToken").GetString();
        Assert.False(string.IsNullOrEmpty(body.GetProperty("accessToken").GetString()));
        Assert.NotEqual(t1, t2);

        // Tokenul vechi nu mai poate fi folosit.
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshMobileAsync(t1)).StatusCode);
    }

    [Fact]
    public async Task Reinnoire_reusita_pe_web_cu_cookie()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);
        var login = await _client.LoginAsync(email, "web");
        var oldCookie = RefreshCookieValue(login);

        // Clientul retrimite singur cookie-ul; corpul cererii e gol.
        var response = await _client.PostAsync("/auth/refresh", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var newCookie = RefreshCookieValue(response);
        Assert.NotEqual(oldCookie, newCookie);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.TryGetProperty("refreshToken", out _));
        Assert.True(body.TryGetProperty("accessToken", out _));

        // Cookie-ul vechi nu mai poate fi folosit.
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshWithCookieAsync(oldCookie)).StatusCode);
    }

    [Fact]
    public async Task Refresh_token_expirat_dupa_30_de_zile()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var timed = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock))));
        using var client = timed.CreateHttpsClient();
        var email = AuthTestHelpers.NewEmail();
        await client.RegisterConfirmedAsync(factory, email);
        var token = await LoginMobileAsync(email, client);

        clock.Advance(TimeSpan.FromDays(30) + TimeSpan.FromSeconds(1));

        var response = await client.PostAsJsonAsync("/auth/refresh", new { refreshToken = token });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_fara_token_e_refuzat()
    {
        var response = await _client.PostAsync("/auth/refresh", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // ---------- Refolosire ----------

    [Fact]
    public async Task Token_rotit_folosit_din_nou_revoca_sesiunea()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);
        var t1 = await LoginMobileAsync(email);
        var t2 = await RefreshAndGetTokenAsync(t1);
        var t3 = await RefreshAndGetTokenAsync(t2);

        var reuse = await RefreshMobileAsync(t1);

        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshMobileAsync(t3)).StatusCode);
    }

    [Fact]
    public async Task Doua_reinnoiri_simultane_cu_acelasi_token_nu_dau_doua_sesiuni_valide()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);
        var t1 = await LoginMobileAsync(email);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => RefreshMobileAsync(t1)));

        // Cel mult una reușește; orice altă cerere e refolosire și închide sesiunea.
        var succeeded = responses.Where(r => r.StatusCode == HttpStatusCode.OK).ToList();
        Assert.True(succeeded.Count <= 1);
        foreach (var ok in succeeded)
        {
            var token = (await ok.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("refreshToken").GetString()!;
            Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshMobileAsync(token)).StatusCode);
        }
    }

    // ---------- Logout ----------

    [Fact]
    public async Task Logout_inchide_doar_sesiunea_curenta()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);
        var current = await LoginMobileAsync(email);
        var other = await LoginMobileAsync(email);

        var response = await _client.PostAsJsonAsync("/auth/logout", new { refreshToken = current });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshMobileAsync(current)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RefreshMobileAsync(other)).StatusCode);
    }

    [Fact]
    public async Task Logout_pe_web_sterge_cookie_ul()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);
        var cookie = RefreshCookieValue(await _client.LoginAsync(email, "web"));

        var response = await _client.PostAsync("/auth/logout", content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var deleted = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("itinerar_rt=;", deleted, StringComparison.Ordinal);
        Assert.Contains("expires=Thu, 01 Jan 1970", deleted, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshWithCookieAsync(cookie)).StatusCode);
    }

    [Fact]
    public async Task Logout_peste_tot_inchide_toate_sesiunile_de_pe_web_si_mobil()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);
        var webCookie = RefreshCookieValue(await _client.LoginAsync(email, "web"));
        var mobile = await LoginMobileAsync(email);
        var mobileLogin = await _client.LoginAsync(email, "mobile");
        var accessToken = (await mobileLogin.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/auth/logout-all");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshWithCookieAsync(webCookie)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshMobileAsync(mobile)).StatusCode);
    }

    [Fact]
    public async Task Logout_peste_tot_cere_autentificare()
    {
        var response = await _client.PostAsync("/auth/logout-all", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- Ajutoare ----------

    private async Task<string> LoginMobileAsync(string email, HttpClient? client = null)
    {
        var response = await (client ?? _client).LoginAsync(email, "mobile");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("refreshToken").GetString()!;
    }

    private async Task<string> RefreshAndGetTokenAsync(string token)
    {
        var response = await RefreshMobileAsync(token);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("refreshToken").GetString()!;
    }

    private async Task<HttpResponseMessage> RefreshMobileAsync(string token)
    {
        // Client fără cookie-uri, ca să nu se amestece cu sesiunile web ale clientului comun.
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
        });
        return await client.PostAsJsonAsync("/auth/refresh", new { refreshToken = token });
    }

    private async Task<HttpResponseMessage> RefreshWithCookieAsync(string cookieValue)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
        });
        using var request = new HttpRequestMessage(HttpMethod.Post, "/auth/refresh");
        request.Headers.Add("Cookie", $"itinerar_rt={cookieValue}");
        return await client.SendAsync(request);
    }

    private static string RefreshCookieValue(HttpResponseMessage response)
    {
        var header = Assert.Single(response.Headers.GetValues("Set-Cookie"), h => h.StartsWith("itinerar_rt=", StringComparison.Ordinal));
        return header.Split(';')[0]["itinerar_rt=".Length..];
    }
}
