using System.Text.Json;
using Itinerar.Application.Abstractions.Google;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Itinerar.Infrastructure.Auth.Google;

/// <summary>
/// Verifică ID token-urile Google cu <see cref="JsonWebTokenHandler"/> (design.md, decizia 2): semnătura RSA,
/// emitentul, audiența (client ID-urile noastre), expirarea și emailul verificat.
/// </summary>
internal sealed partial class GoogleIdTokenValidator(
    IOptions<GoogleAuthOptions> options,
    IGoogleSigningKeyProvider signingKeys,
    TimeProvider clock,
    ILogger<GoogleIdTokenValidator> logger) : IGoogleIdTokenValidator
{
    /// <summary>Google folosește ambele forme ale emitentului.</summary>
    public static readonly string[] Issuers = ["https://accounts.google.com", "accounts.google.com"];

    private readonly JsonWebTokenHandler _handler = new();

    public async Task<GoogleTokenValidation> ValidateAsync(string idToken, CancellationToken cancellationToken)
    {
        var clientIds = options.Value.ClientIds;
        if (clientIds.Length == 0)
        {
            return new GoogleTokenValidation.NotConfigured();
        }

        IReadOnlyCollection<SecurityKey> keys;
        try
        {
            keys = await signingKeys.GetKeysAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Fără cheile Google nu putem verifica nimic; login-ul cu parolă merge în continuare.
            LogKeysUnavailable(logger, ex);
            return new GoogleTokenValidation.Invalid();
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var parameters = new TokenValidationParameters
        {
            ValidIssuers = Issuers,
            ValidAudiences = clientIds,
            IssuerSigningKeys = keys,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = JwtAuthenticationSetup.ClockSkew,
            // Ceasul vine din TimeProvider, ca expirarea să poată fi testată.
            LifetimeValidator = (notBefore, expires, _, p) =>
                expires is { } exp && now < exp + p.ClockSkew && (notBefore is not { } nbf || nbf - p.ClockSkew <= now),
        };

        var result = await _handler.ValidateTokenAsync(idToken, parameters);
        if (!result.IsValid || result.SecurityToken is not JsonWebToken token)
        {
            // Doar tipul erorii, niciodată token-ul.
            LogRejected(logger, result.Exception?.GetType().Name ?? "necunoscut");
            return new GoogleTokenValidation.Invalid();
        }

        if (!token.TryGetPayloadValue<string>(JwtRegisteredClaimNames.Sub, out var subject) || string.IsNullOrWhiteSpace(subject)
            || !token.TryGetPayloadValue<string>(JwtRegisteredClaimNames.Email, out var email) || string.IsNullOrWhiteSpace(email))
        {
            LogRejected(logger, "fără sub sau email");
            return new GoogleTokenValidation.Invalid();
        }

        if (!IsEmailVerified(token))
        {
            return new GoogleTokenValidation.EmailNotVerified();
        }

        token.TryGetPayloadValue<string>("name", out var name);
        return new GoogleTokenValidation.Valid(
            new GoogleIdentity(subject, email.Trim(), string.IsNullOrWhiteSpace(name) ? null : name.Trim()));
    }

    /// <summary>Google trimite <c>email_verified</c> ca boolean; în token-uri mai vechi apare ca text.</summary>
    private static bool IsEmailVerified(JsonWebToken token)
    {
        if (!token.TryGetPayloadValue<object>("email_verified", out var value))
        {
            return false;
        }

        return value switch
        {
            bool b => b,
            string s => bool.TryParse(s, out var parsed) && parsed,
            JsonElement { ValueKind: JsonValueKind.True } => true,
            JsonElement { ValueKind: JsonValueKind.String } e => bool.TryParse(e.GetString(), out var parsed) && parsed,
            _ => false,
        };
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Cheile de semnare Google nu sunt disponibile.")]
    private static partial void LogKeysUnavailable(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "ID token Google respins: {Reason}.")]
    private static partial void LogRejected(ILogger logger, string reason);
}
