using Itinerar.Infrastructure.Persistence;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Itinerar.IntegrationTests;

[Collection(ApiCollection.Name)]
public class MigrationTests(ItinerarApiFactory factory)
{
    [Fact]
    public async Task La_pornire_pe_o_baza_goala_se_aplica_toate_migrarile()
    {
        using var client = factory.CreateClient(); // pornește API-ul, deci și migrarea

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ItinerarDbContext>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
        Assert.True(await db.RefreshTokens.CountAsync() >= 0); // tabelul există; baza e comună tuturor testelor din colecție
    }
}
