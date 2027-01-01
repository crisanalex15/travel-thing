using Itinerar.Application.Abstractions.Planning;
using Itinerar.Infrastructure.Auth.Google;
using Itinerar.Infrastructure.Email;
using Itinerar.Tests.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;

namespace Itinerar.IntegrationTests.Infrastructure;

/// <summary>
/// Pornește API-ul în memorie peste un PostgreSQL real (container Docker), o singură dată pe colecție de teste.
/// </summary>
public sealed class ItinerarApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestSigningKey = "cheie-de-test-doar-pentru-teste-0123456789abcdef";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    public string ConnectionString => _postgres.GetConnectionString();

    /// <summary>Emailurile trimise de API în timpul testelor.</summary>
    public FakeEmailTransport Emails { get; } = new();

    /// <summary>ID token-uri Google semnate cu cheia de test pe care API-ul o acceptă în locul cheilor Google.</summary>
    public GoogleTestTokens GoogleTokens { get; } = new();

    /// <summary>Traseele „calculate” în teste, în locul Google Routes.</summary>
    public FakeRouteProvider Routes { get; } = new();

    public Task InitializeAsync() => _postgres.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        TestSettings.Apply(builder, ConnectionString);
        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IEmailTransport>(Emails));
            services.Replace(ServiceDescriptor.Singleton<IGoogleSigningKeyProvider>(new TestGoogleSigningKeys(GoogleTokens)));
            services.RemoveAll<IRouteProvider>();
            services.AddSingleton<IRouteProvider>(Routes);
        });
    }
}

/// <summary>Configurarea minimă cu care API-ul pornește în teste.</summary>
public static class TestSettings
{
    public static void Apply(IWebHostBuilder builder, string connectionString)
    {
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Jwt:SigningKey", ItinerarApiFactory.TestSigningKey);
        builder.UseSetting("Web:BaseUrl", "http://localhost:5173");
        builder.UseSetting("Smtp:Host", "localhost");
        builder.UseSetting("Smtp:Port", "1025");
        builder.UseSetting("Smtp:FromAddress", "no-reply@itinerar.test");
        builder.UseSetting("Google:ClientIds:0", GoogleTestTokens.ClientId);

        // Toate testele trimit de pe aceeași „adresă”; limita reală are testul ei, cu o fabrică separată.
        builder.UseSetting("RateLimiting:TripEstimate:PermitLimit", "10000");
    }
}

/// <summary>Cheia de test în locul cheilor publice Google: testele nu vorbesc cu Google.</summary>
internal sealed class TestGoogleSigningKeys(GoogleTestTokens tokens) : IGoogleSigningKeyProvider
{
    public Task<IReadOnlyCollection<Microsoft.IdentityModel.Tokens.SecurityKey>> GetKeysAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyCollection<Microsoft.IdentityModel.Tokens.SecurityKey>>([tokens.PublicKey]);
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ItinerarApiFactory>
{
    public const string Name = "api";
}
