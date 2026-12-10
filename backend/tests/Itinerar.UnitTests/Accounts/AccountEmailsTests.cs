using System.Text.RegularExpressions;
using Itinerar.Application.Accounts;
using Itinerar.Application.Common;
using Microsoft.Extensions.Options;

namespace Itinerar.UnitTests.Accounts;

public sealed partial class AccountEmailsTests
{
    // Token-urile Identity sunt Base64 și pot conține + / =, care trebuie codate în URL.
    private const string Token = "CfDJ8+abc/def==";
    private static readonly Guid UserId = Guid.Parse("7f1c2a52-0000-4000-8000-000000000001");

    private readonly AccountEmails _emails = new(Options.Create(new WebOptions { BaseUrl = "https://itinerar.test/" }));

    [Fact]
    public void Confirmarea_contine_linkul_spre_pagina_web_cu_parametrii_codati()
    {
        var message = _emails.EmailConfirmation("ana@example.com", "Ana", UserId, Token);

        var link = LinkFromText(message.TextBody);
        Assert.Equal(
            $"https://itinerar.test/confirmare?userId={UserId}&token=CfDJ8%2Babc%2Fdef%3D%3D",
            link);
        Assert.Equal("ana@example.com", message.To);

        var query = System.Web.HttpUtility.ParseQueryString(new Uri(link).Query);
        Assert.Equal(Token, query["token"]);
        Assert.Equal(UserId.ToString(), query["userId"]);
    }

    [Fact]
    public void Resetarea_contine_linkul_spre_pagina_de_resetare()
    {
        var message = _emails.PasswordReset("ana@example.com", "Ana", UserId, Token);

        Assert.StartsWith("https://itinerar.test/resetare?userId=", LinkFromText(message.TextBody), StringComparison.Ordinal);
        Assert.Contains("o oră", message.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public void Contul_existent_trimite_spre_pagina_de_parola_uitata_fara_token()
    {
        var message = _emails.AccountAlreadyExists("ana@example.com", "Ana");

        Assert.Equal("https://itinerar.test/parola-uitata", LinkFromText(message.TextBody));
    }

    [Fact]
    public void Numele_afisat_e_codat_in_HTML()
    {
        var message = _emails.EmailConfirmation("ana@example.com", "<script>alert(1)</script>", UserId, Token);

        Assert.DoesNotContain("<script>", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("&lt;script&gt;", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("CfDJ8%2Babc%2Fdef%3D%3D", message.HtmlBody, StringComparison.Ordinal);
    }

    private static string LinkFromText(string text) => LinkPattern().Match(text).Value;

    [GeneratedRegex(@"https://\S+")]
    private static partial Regex LinkPattern();
}
