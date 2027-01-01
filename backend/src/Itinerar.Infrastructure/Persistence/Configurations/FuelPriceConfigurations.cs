using Itinerar.Domain.FuelPrices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Itinerar.Infrastructure.Persistence.Configurations;

internal sealed class NationalFuelPriceConfiguration : IEntityTypeConfiguration<NationalFuelPrice>
{
    public void Configure(EntityTypeBuilder<NationalFuelPrice> builder)
    {
        builder.ToTable("NationalFuelPrices");
        builder.HasKey(p => p.FuelType);
        builder.Property(p => p.FuelType).HasConversion<string>().HasMaxLength(32);
        builder.Property(p => p.Price).HasPrecision(6, 3);
    }
}

internal sealed class CountyFuelPriceConfiguration : IEntityTypeConfiguration<CountyFuelPrice>
{
    public void Configure(EntityTypeBuilder<CountyFuelPrice> builder)
    {
        builder.ToTable("CountyFuelPrices");
        builder.HasKey(p => new { p.FuelType, p.County });
        builder.Property(p => p.FuelType).HasConversion<string>().HasMaxLength(32);
        builder.Property(p => p.County).HasMaxLength(64);

        // Mediana unui număr par de benzinării poate avea trei zecimale (8,925); se rotunjește la afișare.
        builder.Property(p => p.Price).HasPrecision(6, 3);
    }
}

internal sealed class FuelPriceJobRunConfiguration : IEntityTypeConfiguration<FuelPriceJobRun>
{
    public void Configure(EntityTypeBuilder<FuelPriceJobRun> builder)
    {
        builder.ToTable("FuelPriceJobRuns");
        builder.HasKey(r => r.Job);
        builder.Property(r => r.Job).HasConversion<string>().HasMaxLength(32);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(r => r.ResumeFrom).HasConversion<string>().HasMaxLength(32);
    }
}
