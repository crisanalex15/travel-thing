using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Itinerar.Infrastructure.Auth.Google;

/// <summary>
/// Cheile publice cu care Google semnează ID token-urile. În teste se înlocuiește cu o cheie RSA locală
/// (design.md, decizia 8).
/// </summary>
internal interface IGoogleSigningKeyProvider
{
    Task<IReadOnlyCollection<SecurityKey>> GetKeysAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Descarcă cheile din metadatele OpenID ale Google și le ține în cache; <see cref="ConfigurationManager{T}"/>
/// le reîmprospătează periodic, deci rotirea cheilor la Google nu cere repornire.
/// </summary>
internal sealed class GoogleOpenIdSigningKeyProvider : IGoogleSigningKeyProvider
{
    public const string MetadataAddress = "https://accounts.google.com/.well-known/openid-configuration";

    private readonly ConfigurationManager<OpenIdConnectConfiguration> _configuration = new(
        MetadataAddress,
        new OpenIdConnectConfigurationRetriever(),
        new HttpDocumentRetriever { RequireHttps = true });

    public async Task<IReadOnlyCollection<SecurityKey>> GetKeysAsync(CancellationToken cancellationToken)
    {
        var configuration = await _configuration.GetConfigurationAsync(cancellationToken);
        return [.. configuration.SigningKeys];
    }
}
