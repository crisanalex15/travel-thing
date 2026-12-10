using System.ComponentModel.DataAnnotations;

namespace Itinerar.Infrastructure.Persistence;

/// <summary>Conexiunea la PostgreSQL, citită din ConnectionStrings:Default (în user-secrets).</summary>
public sealed class DatabaseOptions
{
    public const string ConnectionStringName = "Default";

    [Required(ErrorMessage = "Lipsește conexiunea la baza de date (ConnectionStrings:Default). Setează-o cu dotnet user-secrets.")]
    public string ConnectionString { get; set; } = string.Empty;
}
