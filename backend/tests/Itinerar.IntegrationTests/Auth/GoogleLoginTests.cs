using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Itinerar.Infrastructure.Auth.Google;
using Itinerar.Infrastructure.Identity;
using Itinerar.IntegrationTests.Infrastructure;
using Itinerar.Tests.Shared;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Itinerar.IntegrationTests.Auth;

/// <summary>
/// Cerințele de login cu Google din change-ul login-google (tasks 4.1–4.3). Token-urile sunt semnate cu cheia de test
/// din <see cref="ItinerarApiFactory.GoogleTokens"/>; nimic nu ajunge la Google.
/// </summary>
[Collection(ApiCollection.Name)]
public class GoogleLoginTests(ItinerarApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateHttpsClient();

    // ---------- Cerința „Autentificare cu un cont Google” ----------

    [Fact]
    public async Task Token_Google_valid_cont_existent()
    {
        var (sub, email) = NewGoogleAccount();
        var first = await MeAsync(await _client.GoogleLoginAsync(Token(sub, email), "mobile"));

        var second = await _client.GoogleLoginAsync(Token(sub, email), "mobile");

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(first.GetProperty("id").GetString(), (await MeAsync(second)).GetProperty("id").GetString());
        Assert.Equal(1, await GoogleLinkCountAsync(sub));
    }

    [Fact]
    public async Task Token_invalid()
    {
        var (sub, email) = NewGoogleAccount();
        var forged = factory.GoogleTokens.Create(sub, email, DateTimeOffset.UtcNow, signWith: GoogleTestTokens.ForeignKey());
        var foreignAudience = factory.GoogleTokens.Create(sub, email, DateTimeOffset.UtcNow, audience: "alta.apps.googleusercontent.com");
        var expired = factory.GoogleTokens.Create(sub, email, DateTimeOffset.UtcNow.AddHours(-2));

        foreach (var token in new[] { forged, foreignAudience, expired, "nu-e-un-token" })
        {
            var response = await _client.GoogleLoginAsync(token, "web");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("Autentificarea cu Google a eșuat.", (await ProblemAsync(response)).GetProperty("title").GetString());
            Assert.False(response.Headers.Contains("Set-Cookie"));
        }

        Assert.Null(await factory.FindUserAsync(email));
    }

    [Fact]
    public async Task Email_neverificat_de_Google()
    {
        var (sub, email) = NewGoogleAccount();
        await _client.RegisterConfirmedAsync(factory, email);

        var response = await _client.GoogleLoginAsync(
            factory.GoogleTokens.Create(sub, email, DateTimeOffset.UtcNow, emailVerified: false), "web");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Emailul contului Google nu este verificat.", (await ProblemAsync(response)).GetProperty("title").GetString());
        Assert.Equal(0, await GoogleLinkCountAsync(sub));
    }

    [Fact]
    public async Task Login_cu_Google_neconfigurat()
    {
        using var withoutGoogle = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.PostConfigure<GoogleAuthOptions>(o => o.ClientIds = [])));
        using var client = withoutGoogle.CreateHttpsClient();
        var (sub, email) = NewGoogleAccount();
        await client.RegisterConfirmedAsync(factory, email);

        var google = await client.GoogleLoginAsync(Token(sub, email), "web");

        Assert.Equal(HttpStatusCode.NotFound, google.StatusCode);
        Assert.Equal("Autentificarea cu Google nu este activată.", (await ProblemAsync(google)).GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync(email, "web")).StatusCode);
    }

    [Fact]
    public async Task Cerere_fara_token_sau_fara_tip_de_client_e_invalida()
    {
        var empty = await _client.PostAsJsonAsync("/auth/google", new { });
        var tooLong = await _client.GoogleLoginAsync(new string('a', 5000), "web");

        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        var errors = (await ProblemAsync(empty)).GetProperty("errors");
        Assert.True(errors.TryGetProperty("IdToken", out _));
        Assert.True(errors.TryGetProperty("ClientType", out _));
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }

    // ---------- Cerința „Cont nou creat prin Google” ----------

    [Fact]
    public async Task Prima_autentificare_cu_Google()
    {
        var (sub, email) = NewGoogleAccount();

        var response = await _client.GoogleLoginAsync(factory.GoogleTokens.Create(sub, email, DateTimeOffset.UtcNow, name: "Ana Popescu"), "mobile");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await MeAsync(response);
        Assert.Equal(email, me.GetProperty("email").GetString());
        Assert.Equal("Ana Popescu", me.GetProperty("displayName").GetString());

        var user = await factory.FindUserAsync(email);
        Assert.True(user!.EmailConfirmed);
        Assert.Null(user.PasswordHash);
        Assert.Equal(1, await GoogleLinkCountAsync(sub));
    }

    [Fact]
    public async Task Cont_Google_fara_nume()
    {
        var sub = NewSub();
        var email = $"maria.{sub}@gmail.com";

        var response = await _client.GoogleLoginAsync(factory.GoogleTokens.Create(sub, email, DateTimeOffset.UtcNow, name: null), "mobile");

        Assert.Equal($"maria.{sub}", (await MeAsync(response)).GetProperty("displayName").GetString());
    }

    // ---------- Cerința „Legarea unui cont existent de Google” ----------

    [Fact]
    public async Task Cont_confirmat_cu_parola()
    {
        var (sub, email) = NewGoogleAccount();
        await _client.RegisterConfirmedAsync(factory, email);
        var before = await factory.FindUserAsync(email);

        var response = await _client.GoogleLoginAsync(Token(sub, email), "mobile");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(before!.Id.ToString(), (await MeAsync(response)).GetProperty("id").GetString());
        var after = await factory.FindUserAsync(email);
        Assert.Equal(before.PasswordHash, after!.PasswordHash);
        Assert.Equal("Ana", after.DisplayName); // numele contului existent nu se schimbă
        Assert.Equal(1, await GoogleLinkCountAsync(sub));
        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email, "mobile")).StatusCode);
    }

    [Fact]
    public async Task Cont_neconfirmat_cu_parola()
    {
        var (sub, email) = NewGoogleAccount();
        // Contul creat de „altcineva” pe emailul persoanei, cu o parolă pe care o știe el.
        var (userId, confirmationToken) = await _client.RegisterAndGetConfirmationLinkAsync(factory, email, "parola-atacatorului");
        var before = await factory.FindUserAsync(email);

        var response = await _client.GoogleLoginAsync(Token(sub, email), "mobile");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(userId, (await MeAsync(response)).GetProperty("id").GetString());
        var after = await factory.FindUserAsync(email);
        Assert.True(after!.EmailConfirmed);
        Assert.Null(after.PasswordHash);
        Assert.NotEqual(before!.SecurityStamp, after.SecurityStamp);

        // Parola veche nu mai deschide contul, iar linkul de confirmare trimis înainte nu mai e valid.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.LoginAsync(email, "mobile", "parola-atacatorului")).StatusCode);
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.False(await users.VerifyUserTokenAsync(
            after, users.Options.Tokens.EmailConfirmationTokenProvider, UserManager<ApplicationUser>.ConfirmEmailTokenPurpose, confirmationToken));
    }

    [Fact]
    public async Task Emailul_contului_Google_s_a_schimbat()
    {
        var (sub, email) = NewGoogleAccount();
        var original = await MeAsync(await _client.GoogleLoginAsync(Token(sub, email), "mobile"));
        var newEmail = $"nou.{sub}@gmail.com";

        var response = await _client.GoogleLoginAsync(Token(sub, newEmail), "mobile");

        var me = await MeAsync(response);
        Assert.Equal(original.GetProperty("id").GetString(), me.GetProperty("id").GetString());
        Assert.Equal(email, me.GetProperty("email").GetString());
        Assert.Null(await factory.FindUserAsync(newEmail));
    }

    // ---------- Cerința „Cont fără parolă” ----------

    [Fact]
    public async Task Incercare_cu_parola_pe_un_cont_creat_prin_Google()
    {
        var (sub, email) = NewGoogleAccount();
        await _client.GoogleLoginAsync(Token(sub, email), "mobile");

        var response = await _client.LoginAsync(email, "mobile", "orice-parola-123");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Email sau parolă greșită.", (await ProblemAsync(response)).GetProperty("title").GetString());
    }

    [Fact]
    public async Task Setarea_primei_parole()
    {
        var (sub, email) = NewGoogleAccount();
        var me = await MeAsync(await _client.GoogleLoginAsync(Token(sub, email), "mobile"));
        var userId = me.GetProperty("id").GetString();

        (await _client.PostAsJsonAsync("/auth/forgot-password", new { email })).EnsureSuccessStatusCode();
        var (_, query) = FakeEmailTransport.ParseLink(await factory.Emails.WaitForEmailAsync(email));
        var reset = await _client.PostAsJsonAsync(
            "/auth/reset-password", new { userId, token = query["token"], newPassword = "prima-mea-parola-1" });

        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email, "mobile", "prima-mea-parola-1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GoogleLoginAsync(Token(sub, email), "mobile")).StatusCode);
    }

    // ---------- Cerința „Blocarea nu afectează autentificarea cu Google” ----------

    [Fact]
    public async Task Cont_blocat_login_cu_Google()
    {
        var (sub, email) = NewGoogleAccount();
        await _client.RegisterConfirmedAsync(factory, email);
        for (var i = 1; i <= 5; i++)
        {
            await _client.LoginAsync(email, "mobile", password: $"parola-gresita-{i}");
        }

        var google = await _client.GoogleLoginAsync(Token(sub, email), "mobile");

        Assert.Equal(HttpStatusCode.OK, google.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await _client.LoginAsync(email, "mobile")).StatusCode);
    }

    // ---------- Transportul și fluxurile existente pe conturi Google (tasks 4.3) ----------

    [Fact]
    public async Task Pe_web_refresh_tokenul_vine_doar_in_cookie_iar_pe_mobil_doar_in_corp()
    {
        var (sub, email) = NewGoogleAccount();
        using var mobileClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
        });

        var web = await _client.GoogleLoginAsync(Token(sub, email), "web");
        var mobile = await mobileClient.GoogleLoginAsync(Token(sub, email), "mobile");

        var webBody = await web.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(webBody.TryGetProperty("refreshToken", out _));
        var cookie = Assert.Single(web.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("itinerar_rt=", cookie, StringComparison.Ordinal);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);

        var mobileBody = await mobile.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrEmpty(mobileBody.GetProperty("refreshToken").GetString()));
        Assert.False(mobile.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Refresh_si_logout_merg_pe_o_sesiune_deschisa_prin_Google()
    {
        var (sub, email) = NewGoogleAccount();
        (await _client.GoogleLoginAsync(Token(sub, email), "web")).EnsureSuccessStatusCode();

        var refreshed = await _client.PostAsync("/auth/refresh", null);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        Assert.Equal(email, (await MeAsync(refreshed)).GetProperty("email").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await _client.PostAsync("/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PostAsync("/auth/refresh", null)).StatusCode);
    }

    [Fact]
    public async Task Inregistrarea_pe_emailul_unui_cont_Google_trimite_mesajul_ai_deja_cont()
    {
        var (sub, email) = NewGoogleAccount();
        await _client.GoogleLoginAsync(Token(sub, email), "mobile");

        var register = await _client.RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, register.StatusCode);
        Assert.Equal("Ai deja un cont Itinerar", (await factory.Emails.WaitForEmailAsync(email)).Subject);
        Assert.Null((await factory.FindUserAsync(email))!.PasswordHash);
    }

    [Fact]
    public async Task Doua_cereri_simultane_cu_aceeasi_identitate_noua_creeaza_un_singur_cont()
    {
        var (sub, email) = NewGoogleAccount();
        using var other = factory.CreateHttpsClient();

        var responses = await Task.WhenAll(
            _client.GoogleLoginAsync(Token(sub, email), "mobile"),
            other.GoogleLoginAsync(Token(sub, email), "mobile"));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var ids = await Task.WhenAll(responses.Select(async r => (await MeAsync(r)).GetProperty("id").GetString()));
        Assert.Single(ids.Distinct());
        Assert.Equal(1, await GoogleLinkCountAsync(sub));
        Assert.Equal(1, await UserCountAsync(email));
    }

    // ---------- Ajutoare ----------

    private static string NewSub() => Guid.NewGuid().ToString("N")[..16];

    private static (string Sub, string Email) NewGoogleAccount()
    {
        var sub = NewSub();
        return (sub, $"g{sub}@gmail.com");
    }

    private string Token(string sub, string email) => factory.GoogleTokens.Create(sub, email, DateTimeOffset.UtcNow);

    /// <summary>Apelează /auth/me cu token-ul de acces din răspunsul de sesiune.</summary>
    private async Task<JsonElement> MeAsync(HttpResponseMessage sessionResponse)
    {
        Assert.Equal(HttpStatusCode.OK, sessionResponse.StatusCode);
        var accessToken = (await sessionResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var me = await _client.SendAsync(request);
        me.EnsureSuccessStatusCode();
        return await me.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> ProblemAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private Task<long> GoogleLinkCountAsync(string sub) => CountAsync(
        """SELECT COUNT(*) FROM "AspNetUserLogins" WHERE "LoginProvider" = @p AND "ProviderKey" = @v""",
        ("p", IdentityAccountStore.GoogleProvider), ("v", sub));

    private Task<long> UserCountAsync(string email) => CountAsync(
        """SELECT COUNT(*) FROM "AspNetUsers" WHERE "NormalizedEmail" = @v""", ("v", email.ToUpperInvariant()));

    private async Task<long> CountAsync(string sql, params (string Name, string Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return (long)(await command.ExecuteScalarAsync())!;
    }
}
