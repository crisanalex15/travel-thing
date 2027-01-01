using Itinerar.Application.Abstractions.Accounts;
using Itinerar.Application.Abstractions.Email;
using Itinerar.Application.Abstractions.FuelPrices;
using Itinerar.Application.Abstractions.Google;
using Itinerar.Application.Abstractions.Planning;
using Itinerar.Application.Abstractions.Sessions;
using Itinerar.Infrastructure.Auth;
using Itinerar.Infrastructure.Auth.Google;
using Itinerar.Infrastructure.Email;
using Itinerar.Infrastructure.FuelPrices;
using Itinerar.Infrastructure.Routing;
using Itinerar.Infrastructure.Identity;
using Itinerar.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Itinerar.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Singura setare citită direct: decide dacă se înregistrează un serviciu, nu doar cum se comportă.
        if (configuration.GetValue<bool>("Database:MigrateOnStartup"))
        {
            services.AddHostedService<DatabaseMigrator>();
        }

        // Toate opțiunile se leagă leneș (din IConfiguration-ul din DI) și se validează la pornire,
        // ca API-ul să nu pornească pe jumătate configurat.
        services.AddOptions<DatabaseOptions>()
            .Configure<IConfiguration>((options, configuration) =>
                options.ConnectionString = configuration.GetConnectionString(DatabaseOptions.ConnectionStringName) ?? string.Empty)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<SmtpOptions>()
            .BindConfiguration(SmtpOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddDbContext<ItinerarDbContext>((sp, options) =>
            options.UseNpgsql(sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString));

        services.TryAddSingleton(TimeProvider.System);
        services.AddItinerarIdentity();
        services.AddScoped<IAccountStore, IdentityAccountStore>();
        services.AddScoped<IRefreshTokenStore, EfRefreshTokenStore>();
        services.AddScoped<IFuelPriceStore, EfFuelPriceStore>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        services.AddJwtAuthentication();

        services.AddOptions<GoogleAuthOptions>()
            .BindConfiguration(GoogleAuthOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IGoogleSigningKeyProvider, GoogleOpenIdSigningKeyProvider>();
        services.AddSingleton<IGoogleIdTokenValidator, GoogleIdTokenValidator>();

        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailSender, QueuedEmailSender>();
        services.AddSingleton<IEmailTransport, MailKitEmailTransport>();
        services.AddHostedService<EmailDispatcher>();

        services.AddOptions<GoogleMapsOptions>().BindConfiguration(GoogleMapsOptions.SectionName);
        services.AddHttpClient<IRouteProvider, GoogleRoutesProvider>(http => http.Timeout = TimeSpan.FromSeconds(20));

        services.AddOptions<FuelPriceOptions>()
            .BindConfiguration(FuelPriceOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddHttpClient<IFuelPriceSource, PecoOnlineClient>(http =>
            {
                http.BaseAddress = PecoOnlineClient.BaseAddress;
                http.Timeout = TimeSpan.FromSeconds(30);
                http.DefaultRequestHeaders.UserAgent.ParseAdd(PecoOnlineClient.UserAgent);
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                UseCookies = true,
                AutomaticDecompression = System.Net.DecompressionMethods.All,
            });

        // Ca la migrări: setarea decide dacă job-ul există, ca testele să nu trimită cereri la peco-online.
        if (configuration.GetValue<bool>($"{FuelPriceOptions.SectionName}:{nameof(FuelPriceOptions.Enabled)}"))
        {
            services.AddHostedService<FuelPriceWorker>();
        }

        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres");

        return services;
    }
}
