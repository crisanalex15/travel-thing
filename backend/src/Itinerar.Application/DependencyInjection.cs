using Itinerar.Application.Accounts;
using Itinerar.Application.Common;
using Itinerar.Application.FuelPrices;
using Itinerar.Application.Planning;
using Itinerar.Application.Sessions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Itinerar.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddOptions<WebOptions>()
            .BindConfiguration(WebOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<VignetteOptions>()
            .BindConfiguration(VignetteOptions.SectionName)
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<VignetteOptions>, VignetteOptionsValidator>());
        services.AddSingleton<VignettePricing>();

        services.AddSingleton<AccountEmails>();
        services.AddScoped<AccountService>();
        services.AddScoped<SessionService>();
        services.AddScoped<FuelPriceQuery>();
        services.AddScoped<FuelPriceRefresher>();
        services.AddScoped<TripEstimator>();

        return services;
    }
}
