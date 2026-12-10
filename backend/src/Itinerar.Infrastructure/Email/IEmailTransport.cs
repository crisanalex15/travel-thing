using Itinerar.Application.Abstractions.Email;

namespace Itinerar.Infrastructure.Email;

/// <summary>Trimite efectiv un email (SMTP). În teste se înlocuiește cu un transport fals.</summary>
public interface IEmailTransport
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
