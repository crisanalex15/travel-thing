using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Itinerar.IntegrationTests;

/// <summary>API-ul nu pornește dacă îi lipsește configurarea obligatorie (tasks 2.2).</summary>
public class StartupConfigurationTests
{
    [Fact]
    public void Fara_cheie_JWT_API_ul_refuza_sa_porneasca_cu_mesaj_clar()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            // Nu e nevoie de o bază reală: pornirea pică înainte de orice conexiune.
            TestSettings.Apply(builder, "Host=localhost;Database=nu_exista");
            builder.UseSetting("Jwt:SigningKey", string.Empty);
        });

        var ex = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("Jwt:SigningKey", ex.ToString(), StringComparison.Ordinal);
    }
}
