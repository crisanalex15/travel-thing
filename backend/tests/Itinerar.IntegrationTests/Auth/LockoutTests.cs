using System.Net;
using Itinerar.Infrastructure.Identity;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Itinerar.IntegrationTests.Auth;

/// <summary>Cerința „Blocare temporară după încercări eșuate”.</summary>
[Collection(ApiCollection.Name)]
public class LockoutTests(ItinerarApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateHttpsClient();

    [Fact]
    public async Task Prea_multe_incercari_blocheaza_15_minute_chiar_si_cu_parola_corecta()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);

        for (var i = 1; i <= 5; i++)
        {
            var wrong = await _client.LoginAsync(email, "mobile", password: $"parola-gresita-{i}");
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        var locked = await _client.LoginAsync(email, "mobile");

        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
        var retryAfter = locked.Headers.RetryAfter?.Delta;
        Assert.NotNull(retryAfter);
        Assert.InRange(retryAfter.Value, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));

        // UserManager nu folosește TimeProvider: simulăm trecerea celor 15 minute mutând sfârșitul blocării în trecut.
        await MoveLockoutEndToPastAsync(email);

        var afterLockout = await _client.LoginAsync(email, "mobile");
        Assert.Equal(HttpStatusCode.OK, afterLockout.StatusCode);
    }

    [Fact]
    public async Task Autentificarea_reusita_reseteaza_numarul_de_incercari()
    {
        var email = AuthTestHelpers.NewEmail();
        await _client.RegisterConfirmedAsync(factory, email);

        for (var i = 1; i <= 4; i++)
        {
            await _client.LoginAsync(email, "mobile", password: $"parola-gresita-{i}");
        }

        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email, "mobile")).StatusCode);

        // Încă 4 greșeli nu blochează contul, pentru că numărătoarea a început de la zero.
        for (var i = 1; i <= 4; i++)
        {
            await _client.LoginAsync(email, "mobile", password: $"parola-gresita-{i}");
        }

        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email, "mobile")).StatusCode);
    }

    private async Task MoveLockoutEndToPastAsync(string email)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        Assert.True(await users.IsLockedOutAsync(user!));
        await users.SetLockoutEndDateAsync(user!, DateTimeOffset.UtcNow.AddSeconds(-1));
    }
}
