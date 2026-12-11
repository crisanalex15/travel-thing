using Itinerar.Infrastructure.Identity;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Itinerar.IntegrationTests;

/// <summary>Valorile efective din configurarea Identity corespund specificației „conturi”.</summary>
[Collection(ApiCollection.Name)]
public class IdentityConfigurationTests(ItinerarApiFactory factory)
{
    [Fact]
    public void Parola_blocarea_si_confirmarea_respecta_specificatia()
    {
        var options = factory.Services.GetRequiredService<IOptions<IdentityOptions>>().Value;

        Assert.Equal(10, options.Password.RequiredLength);
        Assert.Equal(5, options.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(15), options.Lockout.DefaultLockoutTimeSpan);
        Assert.True(options.Lockout.AllowedForNewUsers);
        Assert.True(options.User.RequireUniqueEmail);
        Assert.True(options.SignIn.RequireConfirmedEmail);
    }

    [Fact]
    public void Linkul_de_confirmare_expira_in_24_de_ore_iar_cel_de_resetare_intr_o_ora()
    {
        var identity = factory.Services.GetRequiredService<IOptions<IdentityOptions>>().Value;
        var confirmation = factory.Services.GetRequiredService<IOptions<EmailConfirmationTokenProviderOptions>>().Value;
        var reset = factory.Services.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value;

        Assert.Equal(identity.Tokens.EmailConfirmationTokenProvider, confirmation.Name);
        Assert.Equal(TimeSpan.FromHours(24), confirmation.TokenLifespan);

        Assert.Equal(TokenOptions.DefaultProvider, identity.Tokens.PasswordResetTokenProvider);
        Assert.Equal(TimeSpan.FromHours(1), reset.TokenLifespan);
    }
}
