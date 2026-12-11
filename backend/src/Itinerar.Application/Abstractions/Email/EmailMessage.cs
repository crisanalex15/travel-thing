namespace Itinerar.Application.Abstractions.Email;

/// <summary>Un email gata de trimis, cu variantă text și HTML.</summary>
public sealed record EmailMessage(string To, string Subject, string TextBody, string HtmlBody);
