using System.Threading.Channels;
using Itinerar.Application.Abstractions.Email;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Itinerar.Infrastructure.Email;

/// <summary>Coada în memorie dintre cereri și serviciul care trimite emailurile.</summary>
public sealed class EmailQueue
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateUnbounded<EmailMessage>(
        new UnboundedChannelOptions { SingleReader = true });

    public ValueTask EnqueueAsync(EmailMessage message, CancellationToken cancellationToken) =>
        _channel.Writer.WriteAsync(message, cancellationToken);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

/// <summary>Pune emailul în coadă și se întoarce imediat (design.md, decizia 7).</summary>
public sealed class QueuedEmailSender(EmailQueue queue) : IEmailSender
{
    public ValueTask SendAsync(EmailMessage message, CancellationToken cancellationToken = default) =>
        queue.EnqueueAsync(message, cancellationToken);
}

/// <summary>
/// Golește coada în fundal. O eroare la un email se loghează și nu oprește trimiterea celorlalte.
/// Nu logăm conținutul: linkurile din emailuri conțin token-uri.
/// </summary>
public sealed partial class EmailDispatcher(EmailQueue queue, IEmailTransport transport, ILogger<EmailDispatcher> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await transport.SendAsync(message, stoppingToken);
                LogSent(logger, message.Subject);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // Orice eroare de trimitere trebuie prinsă, altfel serviciul s-ar opri.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                LogFailed(logger, ex, message.Subject);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Email trimis: {Subject}")]
    private static partial void LogSent(ILogger logger, string subject);

    [LoggerMessage(Level = LogLevel.Error, Message = "Emailul „{Subject}” nu a putut fi trimis.")]
    private static partial void LogFailed(ILogger logger, Exception exception, string subject);
}
