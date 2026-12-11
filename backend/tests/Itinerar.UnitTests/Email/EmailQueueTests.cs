using System.Collections.Concurrent;
using Itinerar.Application.Abstractions.Email;
using Itinerar.Infrastructure.Email;
using Microsoft.Extensions.Logging.Abstractions;

namespace Itinerar.UnitTests.Email;

public sealed class EmailQueueTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task Trimiterea_se_termina_fara_sa_astepte_serverul_de_email()
    {
        var transport = new BlockingTransport();
        var queue = new EmailQueue();
        var sender = new QueuedEmailSender(queue);
        using var dispatcher = new EmailDispatcher(queue, transport, NullLogger<EmailDispatcher>.Instance);
        await dispatcher.StartAsync(CancellationToken.None);

        // Transportul e blocat, dar trimiterea din cerere se încheie imediat.
        var first = sender.SendAsync(Message("a@example.com"));
        var second = sender.SendAsync(Message("b@example.com"));
        Assert.True(first.IsCompletedSuccessfully);
        Assert.True(second.IsCompletedSuccessfully);
        Assert.Empty(transport.Delivered);

        transport.Release();
        await transport.WaitForAsync(2, Timeout);
        Assert.Equal(["a@example.com", "b@example.com"], transport.Delivered.Select(m => m.To));

        await dispatcher.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Un_email_care_esueaza_nu_opreste_trimiterea_celorlalte()
    {
        var transport = new FailingOnceTransport();
        var queue = new EmailQueue();
        var sender = new QueuedEmailSender(queue);
        using var dispatcher = new EmailDispatcher(queue, transport, NullLogger<EmailDispatcher>.Instance);
        await dispatcher.StartAsync(CancellationToken.None);

        await sender.SendAsync(Message("esec@example.com"));
        await sender.SendAsync(Message("ok@example.com"));

        await transport.WaitForAsync(1, Timeout);
        Assert.Equal("ok@example.com", Assert.Single(transport.Delivered).To);

        await dispatcher.StopAsync(CancellationToken.None);
    }

    private static EmailMessage Message(string to) => new(to, "Subiect", "text", "<p>html</p>");

    private class RecordingTransport : IEmailTransport
    {
        private readonly ConcurrentQueue<EmailMessage> _delivered = new();
        private readonly SemaphoreSlim _signal = new(0);

        public IReadOnlyList<EmailMessage> Delivered => [.. _delivered];

        public virtual Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            _delivered.Enqueue(message);
            _signal.Release();
            return Task.CompletedTask;
        }

        public async Task WaitForAsync(int count, TimeSpan timeout)
        {
            for (var i = 0; i < count; i++)
            {
                Assert.True(await _signal.WaitAsync(timeout), $"Așteptam {count} emailuri, au ajuns {i}.");
            }
        }
    }

    private sealed class BlockingTransport : RecordingTransport
    {
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Release() => _gate.SetResult();

        public override async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            await _gate.Task.WaitAsync(cancellationToken);
            await base.SendAsync(message, cancellationToken);
        }
    }

    private sealed class FailingOnceTransport : RecordingTransport
    {
        private int _calls;

        public override Task SendAsync(EmailMessage message, CancellationToken cancellationToken) =>
            Interlocked.Increment(ref _calls) == 1
                ? throw new InvalidOperationException("SMTP indisponibil")
                : base.SendAsync(message, cancellationToken);
    }
}
