using Microsoft.AspNetCore.Identity;

namespace Itinerar.Infrastructure.Identity;

/// <summary>
/// Contul unui utilizator. Identity se ocupă de email, hash-ul parolei, blocare și token-urile din emailuri;
/// ținem clasa în Infrastructure ca Domain să nu depindă de ASP.NET Core.
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
