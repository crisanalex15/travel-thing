using System.Net;
using Itinerar.Application.Abstractions.Email;
using Itinerar.Application.Common;
using Microsoft.Extensions.Options;

namespace Itinerar.Application.Accounts;

/// <summary>
/// Emailurile legate de cont. Linkurile duc la paginile aplicației web, care apelează apoi API-ul
/// (design.md, decizia 8). Parametrii din linkuri se codează pentru URL, iar numele afișat
/// (introdus de utilizator) se codează pentru HTML.
/// </summary>
public sealed class AccountEmails(IOptions<WebOptions> web)
{
    public const string ConfirmationPath = "/confirmare";
    public const string ResetPasswordPath = "/resetare";
    public const string ForgotPasswordPath = "/parola-uitata";

    private string BaseUrl => web.Value.BaseUrl.TrimEnd('/');

    public EmailMessage EmailConfirmation(string to, string displayName, Guid userId, string token)
    {
        var link = Link(ConfirmationPath, ("userId", userId.ToString()), ("token", token));
        return Compose(
            to,
            "Confirmă-ți adresa de email",
            displayName,
            "Mulțumim că ți-ai creat un cont Itinerar. Confirmă-ți adresa de email deschizând linkul de mai jos.",
            link,
            "Confirmă emailul",
            "Linkul este valabil 24 de ore. Dacă nu tu ți-ai creat contul, ignoră acest mesaj.");
    }

    public EmailMessage AccountAlreadyExists(string to, string displayName)
    {
        var link = Link(ForgotPasswordPath);
        return Compose(
            to,
            "Ai deja un cont Itinerar",
            displayName,
            "Cineva a încercat să creeze un cont nou cu această adresă de email, dar ai deja unul. Dacă ți-ai uitat parola, o poți reseta de aici.",
            link,
            "Resetează parola",
            "Dacă nu tu ai încercat să te înregistrezi, ignoră acest mesaj: contul tău nu a fost modificat.");
    }

    public EmailMessage PasswordReset(string to, string displayName, Guid userId, string token)
    {
        var link = Link(ResetPasswordPath, ("userId", userId.ToString()), ("token", token));
        return Compose(
            to,
            "Resetarea parolei",
            displayName,
            "Ai cerut resetarea parolei pentru contul tău Itinerar. Alege o parolă nouă deschizând linkul de mai jos.",
            link,
            "Alege o parolă nouă",
            "Linkul este valabil o oră și poate fi folosit o singură dată. Dacă nu tu ai cerut resetarea, ignoră acest mesaj.");
    }

    private string Link(string path, params (string Name, string Value)[] query)
    {
        var queryString = string.Join("&", query.Select(q => $"{q.Name}={Uri.EscapeDataString(q.Value)}"));
        return queryString.Length == 0 ? $"{BaseUrl}{path}" : $"{BaseUrl}{path}?{queryString}";
    }

    private static EmailMessage Compose(
        string to, string subject, string displayName, string intro, string link, string action, string footer)
    {
        var greeting = string.IsNullOrWhiteSpace(displayName) ? "Salut," : $"Salut, {displayName},";

        var text = $"""
            {greeting}

            {intro}

            {action}: {link}

            {footer}

            Echipa Itinerar
            """;

        var html = $"""
            <p>{WebUtility.HtmlEncode(greeting)}</p>
            <p>{WebUtility.HtmlEncode(intro)}</p>
            <p><a href="{WebUtility.HtmlEncode(link)}">{WebUtility.HtmlEncode(action)}</a></p>
            <p style="color:#666">{WebUtility.HtmlEncode(footer)}</p>
            <p>Echipa Itinerar</p>
            """;

        return new EmailMessage(to, subject, text, html);
    }
}
