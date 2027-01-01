using Itinerar.Application.Planning;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Itinerar.IntegrationTests.Planning;

[Collection(ApiCollection.Name)]
public class VignetteConfigurationTests(ItinerarApiFactory factory)
{
    [Fact]
    public void Tabelul_rovinietei_din_appsettings_se_incarca_complet()
    {
        var options = factory.Services.GetRequiredService<IOptions<VignetteOptions>>().Value;

        Assert.Equal(5, options.Variants.Count);
        var tenDays = options.Variants.Single(v => v.Days == 10);
        Assert.Equal("10 zile", tenDays.Name);
        Assert.Equal(30m, tenDays.Prices[EmissionClass.EuroVI]);
        Assert.Equal(39m, tenDays.Prices[EmissionClass.EuroUpToIII]);
        Assert.NotEqual(default, options.PricesCheckedOn);
    }
}
