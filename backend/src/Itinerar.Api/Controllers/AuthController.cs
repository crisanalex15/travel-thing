using System.Globalization;
using Itinerar.Api.Auth;
using Itinerar.Api.Contracts.Auth;
using Itinerar.Application.Abstractions.Accounts;
using Itinerar.Application.Accounts;
using Itinerar.Application.Sessions;
using Itinerar.Domain.Sessions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Itinerar.Api.Controllers;

/// <summary>Conturi și sesiuni (specificația „conturi”).</summary>
[ApiController]
[Route("auth")]
public sealed class AuthController(AccountService accounts, SessionService sessions, TimeProvider clock) : ControllerBase
{
    /// <summary>
    /// Creează un cont neconfirmat și trimite emailul de confirmare. Răspunsul e 202 și când emailul
    /// era deja folosit, ca să nu dezvăluie ce adrese au cont.
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var outcome = await accounts.RegisterAsync(request.Email, request.Password, request.DisplayName, cancellationToken);
        if (outcome.IsAccepted)
        {
            return Accepted();
        }

        foreach (var (field, messages) in outcome.Errors!)
        {
            foreach (var message in messages)
            {
                ModelState.AddModelError(field, message);
            }
        }

        return ValidationProblem(ModelState);
    }

    /// <summary>Confirmă emailul pe baza linkului primit (folosibil o singură dată, valabil 24 de ore).</summary>
    [HttpPost("confirm-email")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        if (await accounts.ConfirmEmailAsync(request.UserId, request.Token, cancellationToken))
        {
            return NoContent();
        }

        return Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Linkul de confirmare este invalid, a expirat sau a fost deja folosit.");
    }

    /// <summary>Retrimite emailul de confirmare. Răspunsul e 202 indiferent de adresă.</summary>
    [HttpPost("resend-confirmation")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ResendConfirmation(EmailRequest request, CancellationToken cancellationToken)
    {
        await accounts.ResendConfirmationAsync(request.Email, cancellationToken);
        return Accepted();
    }

    /// <summary>Trimite linkul de resetare a parolei. Răspunsul e 202 indiferent de adresă.</summary>
    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ForgotPassword(EmailRequest request, CancellationToken cancellationToken)
    {
        await accounts.ForgotPasswordAsync(request.Email, cancellationToken);
        return Accepted();
    }

    /// <summary>
    /// Alege o parolă nouă pe baza linkului (valabil o oră, folosibil o singură dată).
    /// Toate sesiunile existente ale contului se închid.
    /// </summary>
    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await accounts.ResetPasswordAsync(request.UserId, request.Token, request.NewPassword, cancellationToken);
        switch (result)
        {
            case PasswordResetResult.Success:
                RefreshTokenCookie.Delete(Response);
                return NoContent();

            case PasswordResetResult.Invalid(var errors):
                foreach (var (field, messages) in errors)
                {
                    foreach (var message in messages)
                    {
                        ModelState.AddModelError(field == "password" ? "newPassword" : field, message);
                    }
                }

                return ValidationProblem(ModelState);

            default:
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Linkul de resetare este invalid, a expirat sau a fost deja folosit.");
        }
    }

    /// <summary>
    /// Deschide o sesiune nouă. Web: refresh token-ul vine doar în cookie-ul httpOnly.
    /// Mobil: refresh token-ul vine în corpul răspunsului.
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType<SessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var clientType = request.ClientType == ClientKind.Mobile ? ClientType.Mobile : ClientType.Web;
        var outcome = await sessions.LoginAsync(request.Email, request.Password, clientType, cancellationToken);

        return outcome switch
        {
            LoginOutcome.Success(var tokens) => Session(tokens),
            LoginOutcome.EmailNotConfirmed => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Emailul nu este confirmat.",
                detail: "Deschide linkul din emailul de confirmare sau cere retrimiterea lui."),
            LoginOutcome.LockedOut(var until) => LockedOut(until),
            _ => Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Email sau parolă greșită."),
        };
    }

    /// <summary>
    /// Deschide o sesiune pe baza unui ID token Google. Contul se creează sau se leagă după emailul verificat de Google.
    /// Răspunsul e același ca la <c>POST /auth/login</c>.
    /// </summary>
    [HttpPost("google")]
    [ProducesResponseType<SessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Google(GoogleLoginRequest request, CancellationToken cancellationToken)
    {
        var clientType = request.ClientType == ClientKind.Mobile ? ClientType.Mobile : ClientType.Web;
        var outcome = await sessions.LoginWithGoogleAsync(request.IdToken, clientType, cancellationToken);

        return outcome switch
        {
            GoogleLoginOutcome.Success(var tokens) => Session(tokens),
            GoogleLoginOutcome.EmailNotVerified => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Emailul contului Google nu este verificat.",
                detail: "Verifică adresa de email în contul Google sau intră cu email și parolă."),
            GoogleLoginOutcome.NotConfigured => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Autentificarea cu Google nu este activată."),
            _ => Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Autentificarea cu Google a eșuat."),
        };
    }

    /// <summary>
    /// Reînnoiește sesiunea: refresh token-ul vine din cookie (web) sau din corp (mobil), iar cel nou pleacă
    /// pe canalul sesiunii. Fiecare token se poate folosi o singură dată.
    /// </summary>
    [HttpPost("refresh")]
    [ProducesResponseType<SessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshTokenRequest? request,
        CancellationToken cancellationToken)
    {
        var refreshToken = IncomingRefreshToken(request);
        if (refreshToken is null)
        {
            return SessionEnded();
        }

        var outcome = await sessions.RefreshAsync(refreshToken, cancellationToken);
        return outcome.Succeeded ? Session(outcome.Tokens!) : SessionEnded();
    }

    /// <summary>Închide sesiunea de pe dispozitivul curent. Celelalte sesiuni rămân active.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshTokenRequest? request,
        CancellationToken cancellationToken)
    {
        var refreshToken = IncomingRefreshToken(request);
        if (refreshToken is not null)
        {
            await sessions.LogoutAsync(refreshToken, cancellationToken);
        }

        RefreshTokenCookie.Delete(Response);
        return NoContent();
    }

    /// <summary>Închide toate sesiunile contului, pe toate dispozitivele.</summary>
    [Authorize]
    [HttpPost("logout-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        await sessions.RevokeAllAsync(CurrentUserId(), RevocationReason.LogoutAll, cancellationToken);
        RefreshTokenCookie.Delete(Response);
        return NoContent();
    }

    /// <summary>Contul utilizatorului autentificat.</summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType<MeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(CurrentUserId(), cancellationToken);
        return account is null
            ? Unauthorized()
            : Ok(new MeResponse(account.Id, account.Email, account.DisplayName));
    }

    /// <summary>Cookie-ul are prioritate (web); altfel, corpul cererii (mobil).</summary>
    private string? IncomingRefreshToken(RefreshTokenRequest? request) =>
        RefreshTokenCookie.Read(Request) ?? (string.IsNullOrWhiteSpace(request?.RefreshToken) ? null : request.RefreshToken);

    private ObjectResult SessionEnded()
    {
        RefreshTokenCookie.Delete(Response);
        return Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Sesiunea a expirat sau nu mai este validă.",
            detail: "Autentifică-te din nou.");
    }

    private Guid CurrentUserId() => Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);

    /// <summary>Răspunsul cu token-uri, pe canalul potrivit tipului de client.</summary>
    private OkObjectResult Session(SessionTokens tokens)
    {
        var isWeb = tokens.ClientType == ClientType.Web;
        if (isWeb)
        {
            RefreshTokenCookie.Write(Response, tokens.RefreshToken, tokens.RefreshTokenExpiresAt);
        }

        return Ok(new SessionResponse(
            tokens.AccessToken.Value,
            tokens.AccessToken.ExpiresAt,
            isWeb ? null : tokens.RefreshToken,
            tokens.RefreshTokenExpiresAt));
    }

    private ObjectResult LockedOut(DateTimeOffset until)
    {
        var seconds = Math.Max(1, (int)Math.Ceiling((until - clock.GetUtcNow()).TotalSeconds));
        Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        return Problem(
            statusCode: StatusCodes.Status429TooManyRequests,
            title: "Prea multe încercări eșuate.",
            detail: "Autentificarea cu parolă pe acest cont e blocată temporar. Încearcă din nou peste 15 minute.");
    }
}
