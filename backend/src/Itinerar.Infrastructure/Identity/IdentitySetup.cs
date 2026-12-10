using Itinerar.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Itinerar.Infrastructure.Identity;

/// <summary>
/// Identity se folosește doar pentru parole, blocare și token-urile din emailuri (design.md, decizia 3).
/// Valorile vin din specificația „conturi”.
/// </summary>
internal static class IdentitySetup
{
    public const string EmailConfirmationTokenProvider = "EmailConfirmation";

    public static readonly TimeSpan EmailConfirmationLinkLifetime = TimeSpan.FromHours(24);
    public static readonly TimeSpan PasswordResetLinkLifetime = TimeSpan.FromHours(1);

    public static IServiceCollection AddItinerarIdentity(this IServiceCollection services)
    {
        services.AddDataProtection()
            .SetApplicationName("Itinerar")
            .PersistKeysToDbContext<ItinerarDbContext>();

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                // Doar lungimea minimă; fără reguli de compoziție (cifre, simboluri), conform recomandărilor NIST SP 800-63B.
                options.Password.RequiredLength = 10;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 1;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;

                options.Tokens.EmailConfirmationTokenProvider = EmailConfirmationTokenProvider;
            })
            .AddEntityFrameworkStores<ItinerarDbContext>()
            .AddDefaultTokenProviders()
            .AddTokenProvider<EmailConfirmationTokenProvider>(EmailConfirmationTokenProvider);

        // Furnizorul implicit (folosit la resetarea parolei): linkul expiră după o oră.
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = PasswordResetLinkLifetime);

        // Furnizorul pentru confirmarea emailului: linkul expiră după 24 de ore.
        services.Configure<EmailConfirmationTokenProviderOptions>(o =>
        {
            o.Name = EmailConfirmationTokenProvider;
            o.TokenLifespan = EmailConfirmationLinkLifetime;
        });

        return services;
    }
}

/// <summary>Opțiuni separate, ca linkul de confirmare să aibă altă durată decât cel de resetare.</summary>
public sealed class EmailConfirmationTokenProviderOptions : DataProtectionTokenProviderOptions;

internal sealed class EmailConfirmationTokenProvider(
    IDataProtectionProvider dataProtectionProvider,
    IOptions<EmailConfirmationTokenProviderOptions> options,
    ILogger<DataProtectorTokenProvider<ApplicationUser>> logger)
    : DataProtectorTokenProvider<ApplicationUser>(dataProtectionProvider, options, logger);
