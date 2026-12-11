using System.Net.Http.Json;
using System.Text.Json.Serialization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Itinerar.Application.Abstractions.Email;
using Itinerar.Infrastructure.Email;
using Microsoft.Extensions.Options;

namespace Itinerar.IntegrationTests.Email;

/// <summary>Trimiterea reală prin SMTP, către un Mailpit pornit în container.</summary>
public sealed class MailKitEmailTransportTests : IAsyncLifetime
{
    private const int SmtpPort = 1025;
    private const int ApiPort = 8025;

    private readonly IContainer _mailpit = new ContainerBuilder("axllent/mailpit:latest")
        .WithPortBinding(SmtpPort, assignRandomHostPort: true)
        .WithPortBinding(ApiPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPath("/livez").ForPort(ApiPort)))
        .Build();

    public Task InitializeAsync() => _mailpit.StartAsync();

    public async Task DisposeAsync() => await _mailpit.DisposeAsync();

    [Fact]
    public async Task Emailul_trimis_ajunge_in_Mailpit_cu_subiectul_si_destinatarul_corect()
    {
        var transport = new MailKitEmailTransport(Options.Create(new SmtpOptions
        {
            Host = _mailpit.Hostname,
            Port = _mailpit.GetMappedPublicPort(SmtpPort),
            FromAddress = "no-reply@itinerar.test",
        }));

        await transport.SendAsync(
            new EmailMessage("ana@example.com", "Bun venit în Itinerar", "text", "<p>html</p>"),
            CancellationToken.None);

        using var http = new HttpClient { BaseAddress = new Uri($"http://{_mailpit.Hostname}:{_mailpit.GetMappedPublicPort(ApiPort)}") };
        var result = await http.GetFromJsonAsync<MailpitMessages>(new Uri("/api/v1/messages", UriKind.Relative));

        var message = Assert.Single(result!.Messages);
        Assert.Equal("Bun venit în Itinerar", message.Subject);
        Assert.Equal("ana@example.com", Assert.Single(message.To).Address);
        Assert.Equal("no-reply@itinerar.test", message.From.Address);
    }

    private sealed record MailpitMessages([property: JsonPropertyName("messages")] IReadOnlyList<MailpitMessage> Messages);

    private sealed record MailpitMessage(
        [property: JsonPropertyName("Subject")] string Subject,
        [property: JsonPropertyName("From")] MailpitAddress From,
        [property: JsonPropertyName("To")] IReadOnlyList<MailpitAddress> To);

    private sealed record MailpitAddress([property: JsonPropertyName("Address")] string Address);
}
