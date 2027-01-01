using System.ComponentModel.DataAnnotations;

namespace Itinerar.Infrastructure.FuelPrices;

public sealed class FuelPriceOptions
{
    public const string SectionName = "FuelPrices";

    /// <summary>Pornește job-ul care citește peco-online.ro. Oprit implicit, ca testele să nu trimită cereri.</summary>
    public bool Enabled { get; set; }

    /// <summary>Pauza dintre două căutări pe județ: site-ul limitează căutările dese.</summary>
    [Range(typeof(TimeSpan), "00:00:00", "01:00:00")]
    public TimeSpan CountySearchDelay { get; set; } = TimeSpan.FromSeconds(75);
}
