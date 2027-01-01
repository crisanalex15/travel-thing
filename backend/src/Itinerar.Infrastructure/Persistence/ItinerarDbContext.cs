using Itinerar.Domain.FuelPrices;
using Itinerar.Domain.Sessions;
using Itinerar.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Itinerar.Infrastructure.Persistence;

public sealed class ItinerarDbContext(DbContextOptions<ItinerarDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<NationalFuelPrice> NationalFuelPrices => Set<NationalFuelPrice>();

    public DbSet<CountyFuelPrice> CountyFuelPrices => Set<CountyFuelPrice>();

    public DbSet<FuelPriceJobRun> FuelPriceJobRuns => Set<FuelPriceJobRun>();

    /// <summary>Cheile Data Protection: semnează linkurile din emailuri, deci trebuie să supraviețuiască restartului.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ItinerarDbContext).Assembly);
    }
}
