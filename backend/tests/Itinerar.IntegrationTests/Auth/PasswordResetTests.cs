using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Itinerar.IntegrationTests.Auth;

/// <summary>Cerința „Recuperarea parolei”.</summary>
[Collection(ApiCollection.Name)]
public class PasswordResetTests(ItinerarApiFactory factory)
{
    private const string NewPassword = "parola-noua-789";

    private readonly HttpClient _client = factory.CreateHttpsClient();

    [Fact]
    public async Task Cerere_de_resetare_pentru_adresa_cu_cont_trimite_linkul()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);

        var response = await ForgotPasswordAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var message = await factory.Emails.WaitForEmailAsync(email, count: 2);
        Assert.Equal("Resetarea parolei", message.Subject);
        var (path, query) = FakeEmailTransport.ParseLink(message);
        Assert.Equal("/resetare", path);
        Assert.Equal((await factory.FindUserAsync(email))!.Id.ToString(), query["userId"]);
    }

    [Fact]
    public async Task Cerere_de_resetare_pentru_adresa_fara_cont_raspunde_la_fel_fara_email()
    {
        var email = AuthTestHelpers.NewEmail();

        var response = await ForgotPasswordAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync());
        await factory.Emails.AssertNoEmailAsync(email);
    }

    [Fact]
    public async Task Resetare_reusita_schimba_parola_si_inchide_toate_sesiunile()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);
        var oldSession = await LoginMobileAsync(email, AuthTestHelpers.ValidPassword);
        var (userId, token) = await RequestResetLinkAsync(email, emailsBefore: 1);

        var response = await ResetPasswordAsync(userId, token, NewPassword);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Sesiunea veche nu mai poate face refresh.
        var refresh = await _client.PostAsJsonAsync("/auth/refresh", new { refreshToken = oldSession });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);

        // Parola veche nu mai merge, cea nouă da.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.LoginAsync(email, "mobile")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email, "mobile", NewPassword)).StatusCode);
    }

    [Fact]
    public async Task Resetarea_confirma_un_cont_neconfirmat()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterAndGetConfirmationLinkAsync(factory, email);
        var (userId, token) = await RequestResetLinkAsync(email, emailsBefore: 1);

        (await ResetPasswordAsync(userId, token, NewPassword)).EnsureSuccessStatusCode();

        Assert.True((await factory.FindUserAsync(email))!.EmailConfirmed);
        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email, "mobile", NewPassword)).StatusCode);
    }

    [Fact]
    public async Task Link_folosit_a_doua_oara_e_refuzat_si_parola_ramane_neschimbata()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);
        var (userId, token) = await RequestResetLinkAsync(email, emailsBefore: 1);
        (await ResetPasswordAsync(userId, token, NewPassword)).EnsureSuccessStatusCode();

        var second = await ResetPasswordAsync(userId, token, "inca-o-parola-000");

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email, "mobile", NewPassword)).StatusCode);
    }

    [Fact]
    public async Task Link_de_resetare_expirat_e_refuzat_si_parola_ramane_neschimbata()
    {
        // Durata reală (1 h) e verificată în IdentityConfigurationTests; aici linkul expiră imediat.
        using var expiring = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.Zero)));
        using var client = expiring.CreateHttpsClient();
        var email = AuthTestHelpers.NewEmail();
        await client.RegisterConfirmedAsync(factory, email);
        (await client.PostAsJsonAsync("/auth/forgot-password", new { email })).EnsureSuccessStatusCode();
        var (_, query) = FakeEmailTransport.ParseLink(await factory.Emails.WaitForEmailAsync(email, count: 2));

        var response = await client.PostAsJsonAsync(
            "/auth/reset-password", new { userId = query["userId"], token = query["token"], newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync(email, "mobile")).StatusCode);
    }

    [Fact]
    public async Task Parola_noua_trebuie_sa_respecte_regulile()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);
        var (userId, token) = await RequestResetLinkAsync(email, emailsBefore: 1);

        var response = await ResetPasswordAsync(userId, token, "scurta");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email, "mobile")).StatusCode);
    }

    private Task<HttpResponseMessage> ForgotPasswordAsync(string email) =>
        _client.PostAsJsonAsync("/auth/forgot-password", new { email });

    private Task<HttpResponseMessage> ResetPasswordAsync(string userId, string token, string newPassword) =>
        _client.PostAsJsonAsync("/auth/reset-password", new { userId, token, newPassword });

    private async Task<(string UserId, string Token)> RequestResetLinkAsync(string email, int emailsBefore)
    {
        (await ForgotPasswordAsync(email)).EnsureSuccessStatusCode();
        var message = await factory.Emails.WaitForEmailAsync(email, count: emailsBefore + 1);
        var (_, query) = FakeEmailTransport.ParseLink(message);
        return (query["userId"], query["token"]);
    }

    private async Task<string> LoginMobileAsync(string email, string password)
    {
        var response = await _client.LoginAsync(email, "mobile", password);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("refreshToken").GetString()!;
    }
}
