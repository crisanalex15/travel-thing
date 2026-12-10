using System.ComponentModel.DataAnnotations;

namespace Itinerar.Api.Contracts.Auth;

public sealed record RegisterRequest
{
    [Required(ErrorMessage = "Adresa de email este obligatorie.")]
    [EmailAddress(ErrorMessage = "Adresa de email nu este validă.")]
    [MaxLength(256, ErrorMessage = "Adresa de email este prea lungă.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Parola este obligatorie.")]
    [MinLength(10, ErrorMessage = "Parola trebuie să aibă cel puțin 10 caractere.")]
    public string Password { get; init; } = string.Empty;

    [Required(ErrorMessage = "Numele afișat este obligatoriu.")]
    [MaxLength(100, ErrorMessage = "Numele afișat poate avea cel mult 100 de caractere.")]
    public string DisplayName { get; init; } = string.Empty;
}

public sealed record ConfirmEmailRequest
{
    [Required]
    public Guid UserId { get; init; }

    [Required]
    public string Token { get; init; } = string.Empty;
}

public sealed record EmailRequest
{
    [Required(ErrorMessage = "Adresa de email este obligatorie.")]
    [EmailAddress(ErrorMessage = "Adresa de email nu este validă.")]
    public string Email { get; init; } = string.Empty;
}

public sealed record ResetPasswordRequest
{
    [Required]
    public Guid UserId { get; init; }

    [Required]
    public string Token { get; init; } = string.Empty;

    [Required(ErrorMessage = "Parola nouă este obligatorie.")]
    [MinLength(10, ErrorMessage = "Parola trebuie să aibă cel puțin 10 caractere.")]
    public string NewPassword { get; init; } = string.Empty;
}
