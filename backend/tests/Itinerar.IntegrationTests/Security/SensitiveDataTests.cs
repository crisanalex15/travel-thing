using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using Itinerar.Application.Sessions;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Itinerar.IntegrationTests.Security;

/// <summary>Cerința „Stocarea sigură a parolelor” și verificarea logurilor (tasks 9.1).</summary>
[Collection(ApiCollection.Name)]
public class SensitiveDataTests(ItinerarApiFactory factory)
{
    private const string Password = "parola-secreta-pentru-log-1";
    private const string NewPassword = "parola-noua-pentru-log-2";

    [Fact]
    public async Task Niciun_log_nu_contine_parole_tokenuri_sau_hashuri()
    {
        var logs = new CapturingLoggerProvider();
        using var logged = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddLogging(l =>
        {
            l.SetMinimumLevel(LogLevel.Trace);
            l.AddProvider(logs);
        })));
        using var client = logged.CreateHttpsClient();
        using var mobileClient = logged.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
        });
        var email = AuthTestHelpers.NewEmail();
        var secrets = new List<string> { Password, NewPassword };

        // Flux complet: înregistrare, confirmare, login web și mobil, refresh, resetare, logout.
        var (userId, confirmationToken) = await client.RegisterAndGetConfirmationLinkAsync(factory, email, Password);
        secrets.Add(confirmationToken);
        (await client.ConfirmEmailAsync(userId, confirmationToken)).EnsureSuccessStatusCode();

        var web = await client.LoginAsync(email, "web", Password);
        secrets.Add(await AccessTokenAsync(web));
        secrets.Add(CookieValue(web));

        var mobile = await mobileClient.LoginAsync(email, "mobile", Password);
        var mobileBody = await mobile.Content.ReadFromJsonAsync<JsonElement>();
        var mobileRefresh = mobileBody.GetProperty("refreshToken").GetString()!;
        secrets.Add(mobileBody.GetProperty("accessToken").GetString()!);
        secrets.Add(mobileRefresh);

        var refreshed = await mobileClient.PostAsJsonAsync("/auth/refresh", new { refreshToken = mobileRefresh });
        var refreshedToken = (await refreshed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("refreshToken").GetString()!;
        secrets.Add(refreshedToken);

        (await client.PostAsJsonAsync("/auth/forgot-password", new { email })).EnsureSuccessStatusCode();
        var (_, resetQuery) = FakeEmailTransport.ParseLink(await factory.Emails.WaitForEmailAsync(email, count: 2));
        secrets.Add(resetQuery["token"]);
        (await client.PostAsJsonAsync("/auth/reset-password",
            new { userId, token = resetQuery["token"], newPassword = NewPassword })).EnsureSuccessStatusCode();

        (await mobileClient.PostAsJsonAsync("/auth/logout", new { refreshToken = refreshedToken })).EnsureSuccessStatusCode();
        await client.PostAsJsonAsync("/auth/login", new { email, password = "parola-gresita-pentru-log", clientType = "web" });
        secrets.Add("parola-gresita-pentru-log");

        // Login cu Google (change-ul login-google): ID token-ul, valid sau respins, nu apare în loguri.
        var googleSub = Guid.NewGuid().ToString("N");
        var googleToken = factory.GoogleTokens.Create(googleSub, $"g{googleSub}@gmail.com", DateTimeOffset.UtcNow);
        var rejectedGoogleToken = factory.GoogleTokens.Create(
            googleSub, $"g{googleSub}@gmail.com", DateTimeOffset.UtcNow, audience: "alta.apps.googleusercontent.com");
        var google = await mobileClient.GoogleLoginAsync(googleToken, "mobile");
        var googleBody = await google.Content.ReadFromJsonAsync<JsonElement>();
        secrets.Add(googleToken);
        secrets.Add(rejectedGoogleToken);
        secrets.Add(googleBody.GetProperty("accessToken").GetString()!);
        secrets.Add(googleBody.GetProperty("refreshToken").GetString()!);
        await mobileClient.GoogleLoginAsync(rejectedGoogleToken, "mobile");

        // Și hash-urile salvate în baza de date.
        secrets.AddRange(secrets.Where(s => s.Length >= 40 && !s.Contains('.', StringComparison.Ordinal))
            .Select(RefreshTokenSecret.Hash).ToList());
        secrets.Add(await PasswordHashAsync(email));

        Assert.NotEmpty(logs.Messages);
        foreach (var secret in secrets.Distinct())
        {
            var leak = logs.Messages.FirstOrDefault(m => m.Contains(secret, StringComparison.Ordinal));
            Assert.True(leak is null, $"Un log conține o valoare secretă: {leak}");
        }
    }

    [Fact]
    public async Task Parola_in_baza_de_date_e_doar_hash()
    {
        using var client = factory.CreateHttpsClient();
        var email = AuthTestHelpers.NewEmail();

        await client.RegisterAsync(email, Password);

        var hash = await PasswordHashAsync(email);
        Assert.DoesNotContain(Password, hash, StringComparison.Ordinal);

        // Formatul Identity v3: PBKDF2 cu sare aleatoare, codat Base64 (începe cu octetul de format 0x01).
        var bytes = Convert.FromBase64String(hash);
        Assert.Equal(0x01, bytes[0]);
        Assert.True(bytes.Length > 32);
    }

    private async Task<string> PasswordHashAsync(string email)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """SELECT "PasswordHash" FROM "AspNetUsers" WHERE "NormalizedEmail" = @email""", connection);
        command.Parameters.AddWithValue("email", email.ToUpperInvariant());
        return (string)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<string> AccessTokenAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;

    private static string CookieValue(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single().Split(';')[0]["itinerar_rt=".Length..];

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        public ConcurrentQueue<string> Messages { get; } = new();

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, Messages);

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(string category, ConcurrentQueue<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
            {
                messages.Enqueue($"{category} [scope] {state}");
                return null;
            }

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                messages.Enqueue($"{category} [{logLevel}] {formatter(state, exception)} {exception}");
        }
    }
}
