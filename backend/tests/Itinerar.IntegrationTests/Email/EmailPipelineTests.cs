using Itinerar.Application.Abstractions.Email;
using Itinerar.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Itinerar.IntegrationTests.Email;

/// <summary>În API-ul pornit pentru teste, emailurile trec prin coada reală și ajung la transportul fals.</summary>
[Collection(ApiCollection.Name)]
public class EmailPipelineTests(ItinerarApiFactory factory)
{
    [Fact]
    public async Task Emailul_pus_in_coada_ajunge_la_transportul_de_test()
    {
        using var client = factory.CreateClient(); // pornește serviciile de fundal
        var sender = factory.Services.GetRequiredService<IEmailSender>();
        var to = $"{Guid.NewGuid():N}@example.com";

        await sender.SendAsync(new EmailMessage(to, "Test", "https://itinerar.test/confirmare?token=a%2Bb", "<p></p>"));

        var message = await factory.Emails.WaitForEmailAsync(to);
        var (path, query) = FakeEmailTransport.ParseLink(message);
        Assert.Equal("/confirmare", path);
        Assert.Equal("a+b", query["token"]);
    }
}
