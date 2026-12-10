namespace Itinerar.Application.Abstractions.Email;

/// <summary>
/// Acceptă un email spre trimitere. Implementarea îl pune într-o coadă și se întoarce imediat,
/// ca durata cererii HTTP să nu depindă de serverul de email (design.md, decizia 7).
/// </summary>
public interface IEmailSender
{
    ValueTask SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
