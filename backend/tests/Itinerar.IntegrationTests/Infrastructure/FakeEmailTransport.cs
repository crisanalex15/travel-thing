using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Itinerar.Application.Abstractions.Email;
using Itinerar.Infrastructure.Email;

namespace Itinerar.IntegrationTests.Infrastructure;

/// <summary>
/// Înlocuiește SMTP-ul în teste: reține emailurile, ca testele să poată extrage linkurile.
/// Coada și serviciul de fundal rămân cele reale, deci emailurile ajung aici asincron.
/// </summary>
public sealed partial class FakeEmailTransport : IEmailTransport
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

    private readonly ConcurrentQueue<EmailMessage> _messages = new();
    private readonly SemaphoreSlim _arrived = new(0);

    public IReadOnlyList<EmailMessage> MessagesTo(string to) =>
        [.. _messages.Where(m => string.Equals(m.To, to, StringComparison.OrdinalIgnoreCase))];

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        _messages.Enqueue(message);
        _arrived.Release();
        return Task.CompletedTask;
    }

    /// <summary>Așteaptă al <paramref name="count"/>-lea email trimis către adresă.</summary>
    public async Task<EmailMessage> WaitForEmailAsync(string to, int count = 1, TimeSpan? timeout = null)
    {
        using var cts = new CancellationTokenSource(timeout ?? DefaultTimeout);
        while (MessagesTo(to).Count < count)
        {
            try
            {
                await _arrived.WaitAsync(TimeSpan.FromMilliseconds(100), cts.Token);
            }
            catch (OperationCanceledException)
            {
                throw new TimeoutException($"Nu a ajuns emailul #{count} către {to}.");
            }
        }

        return MessagesTo(to)[count - 1];
    }

    /// <summary>
    /// Verifică faptul că nu s-a mai trimis niciun email către adresă, peste cele <paramref name="expectedCount"/>
    /// deja primite. Așteaptă puțin, pentru că trimiterea e asincronă.
    /// </summary>
    public async Task AssertNoEmailAsync(string to, int expectedCount = 0)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        Assert.Equal(expectedCount, MessagesTo(to).Count);
    }

    /// <summary>Extrage parametrii linkului din corpul text al emailului.</summary>
    public static (string Path, IReadOnlyDictionary<string, string> Query) ParseLink(EmailMessage message)
    {
        var uri = new Uri(LinkPattern().Match(message.TextBody).Value);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        return (uri.AbsolutePath, query.AllKeys.ToDictionary(k => k!, k => query[k]!));
    }

    [GeneratedRegex(@"https?://\S+")]
    private static partial Regex LinkPattern();
}
