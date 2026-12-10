using Itinerar.Application.Accounts;
using Itinerar.Application.Common;
using Itinerar.Application.Sessions;
using Microsoft.Extensions.DependencyInjection;

namespace Itinerar.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddOptions<WebOptions>()
            .BindConfiguration(WebOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<AccountEmails>();
        services.AddScoped<AccountService>();
        services.AddScoped<SessionService>();

        return services;
    }
}
