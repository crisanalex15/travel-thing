using System.Net;
using Itinerar.Infrastructure.Identity;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Itinerar.IntegrationTests.Auth;

/// <summary>Cerința „Confirmarea emailului”.</summary>
[Collection(ApiCollection.Name)]
public class EmailConfirmationTests(ItinerarApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Confirmare_reusita()
    {
        var email = AuthTestHelpers.NewEmail();
        var (userId, token) = await _client.RegisterAndGetConfirmationLinkAsync(factory, email);

        var response = await _client.ConfirmEmailAsync(userId, token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True((await factory.FindUserAsync(email))!.EmailConfirmed);
    }

    [Fact]
    public async Task Link_modificat_e_refuzat()
    {
        var email = AuthTestHelpers.NewEmail();
        var (userId, token) = await _client.RegisterAndGetConfirmationLinkAsync(factory, email);

        var response = await _client.ConfirmEmailAsync(userId, token[..^4] + "AAAA");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.False((await factory.FindUserAsync(email))!.EmailConfirmed);
    }

    [Fact]
    public async Task Link_folosit_a_doua_oara_e_refuzat()
    {
        var email = AuthTestHelpers.NewEmail();
        var (userId, token) = await _client.RegisterAndGetConfirmationLinkAsync(factory, email);
        (await _client.ConfirmEmailAsync(userId, token)).EnsureSuccessStatusCode();

        var second = await _client.ConfirmEmailAsync(userId, token);

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Link_pentru_alt_cont_e_refuzat()
    {
        var (_, token) = await _client.RegisterAndGetConfirmationLinkAsync(factory, AuthTestHelpers.NewEmail());
        var otherEmail = AuthTestHelpers.NewEmail();
        var (otherUserId, _) = await _client.RegisterAndGetConfirmationLinkAsync(factory, otherEmail);

        var response = await _client.ConfirmEmailAsync(otherUserId, token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False((await factory.FindUserAsync(otherEmail))!.EmailConfirmed);
    }

    [Fact]
    public async Task Link_expirat_e_refuzat()
    {
        // Durata reală (24 h) e verificată în IdentityConfigurationTests; aici linkul expiră imediat.
        using var expiring = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.Configure<EmailConfirmationTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.Zero)));
        using var client = expiring.CreateClient();
        var email = AuthTestHelpers.NewEmail();
        var (userId, token) = await client.RegisterAndGetConfirmationLinkAsync(factory, email);

        var response = await client.ConfirmEmailAsync(userId, token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False((await factory.FindUserAsync(email))!.EmailConfirmed);
    }
}
