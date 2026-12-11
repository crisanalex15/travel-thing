using System.Net.Http.Json;
using Itinerar.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Itinerar.IntegrationTests.Infrastructure;

/// <summary>Pași comuni pentru testele de conturi.</summary>
public static class AuthTestHelpers
{
    public const string ValidPassword = "parola-buna-123";

    public static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    public static Task<HttpResponseMessage> RegisterAsync(
        this HttpClient client, string email, string password = ValidPassword, string displayName = "Ana") =>
        client.PostAsJsonAsync("/auth/register", new { email, password, displayName });

    public static Task<HttpResponseMessage> LoginAsync(
        this HttpClient client, string email, string clientType, string password = ValidPassword) =>
        client.PostAsJsonAsync("/auth/login", new { email, password, clientType });

    public static Task<HttpResponseMessage> GoogleLoginAsync(this HttpClient client, string idToken, string clientType) =>
        client.PostAsJsonAsync("/auth/google", new { idToken, clientType });

    /// <summary>Client prin HTTPS, ca cookie-ul Secure de refresh să fie păstrat și retrimis.</summary>
    public static HttpClient CreateHttpsClient<TEntryPoint>(this WebApplicationFactory<TEntryPoint> factory)
        where TEntryPoint : class =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    public static Task<HttpResponseMessage> ConfirmEmailAsync(this HttpClient client, string userId, string token) =>
        client.PostAsJsonAsync("/auth/confirm-email", new { userId, token });

    public static Task<HttpResponseMessage> ResendConfirmationAsync(this HttpClient client, string email) =>
        client.PostAsJsonAsync("/auth/resend-confirmation", new { email });

    /// <summary>Înregistrează un cont și întoarce parametrii linkului de confirmare din email.</summary>
    public static async Task<(string UserId, string Token)> RegisterAndGetConfirmationLinkAsync(
        this HttpClient client, ItinerarApiFactory factory, string email, string password = ValidPassword)
    {
        var response = await client.RegisterAsync(email, password);
        response.EnsureSuccessStatusCode();
        var message = await factory.Emails.WaitForEmailAsync(email);
        var (_, query) = FakeEmailTransport.ParseLink(message);
        return (query["userId"], query["token"]);
    }

    /// <summary>Înregistrează și confirmă un cont, gata de login.</summary>
    public static async Task RegisterConfirmedAsync(
        this HttpClient client, ItinerarApiFactory factory, string email, string password = ValidPassword)
    {
        var (userId, token) = await client.RegisterAndGetConfirmationLinkAsync(factory, email, password);
        (await client.ConfirmEmailAsync(userId, token)).EnsureSuccessStatusCode();
    }

    public static async Task<ApplicationUser?> FindUserAsync<TEntryPoint>(this WebApplicationFactory<TEntryPoint> factory, string email)
        where TEntryPoint : class
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        return await users.FindByEmailAsync(email);
    }
}
