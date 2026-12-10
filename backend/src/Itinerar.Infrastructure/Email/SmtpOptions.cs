using System.ComponentModel.DataAnnotations;

namespace Itinerar.Infrastructure.Email;

/// <summary>Serverul SMTP. În dezvoltare e Mailpit (docker-compose.yml), fără autentificare și fără TLS.</summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    [Required]
    public string Host { get; init; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; init; } = 25;

    public SmtpSecurity Security { get; init; } = SmtpSecurity.None;

    public string? UserName { get; init; }

    public string? Password { get; init; }

    [Required, EmailAddress]
    public string FromAddress { get; init; } = string.Empty;

    [Required]
    public string FromName { get; init; } = "Itinerar";
}

public enum SmtpSecurity
{
    None,
    StartTls,
    SslOnConnect,
}
