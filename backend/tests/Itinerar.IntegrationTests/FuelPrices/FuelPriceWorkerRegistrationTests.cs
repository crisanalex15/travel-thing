using Itinerar.Application.Abstractions.FuelPrices;
using Itinerar.Infrastructure.FuelPrices;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Itinerar.IntegrationTests.FuelPrices;

[Collection(ApiCollection.Name)]
public class FuelPriceWorkerRegistrationTests(ItinerarApiFactory factory)
{
    [Fact]
    public void Jobul_de_preturi_lipseste_cand_e_dezactivat()
    {
        var hosted = factory.Services.GetServices<IHostedService>();

        Assert.DoesNotContain(hosted, h => h is FuelPriceWorker);
    }

    [Fact]
    public void Sursa_de_preturi_e_clientul_peco_online()
    {
        using var scope = factory.Services.CreateScope();

        Assert.IsType<PecoOnlineClient>(scope.ServiceProvider.GetRequiredService<IFuelPriceSource>());
    }
}
