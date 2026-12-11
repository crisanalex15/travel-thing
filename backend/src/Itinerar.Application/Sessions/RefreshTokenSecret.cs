using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Itinerar.Application.Sessions;

/// <summary>
/// Valoarea unui refresh token: 32 de octeți aleatori, codați Base64Url. În baza de date ajunge doar
/// hash-ul SHA-256. E suficient fără sare sau algoritm lent: valoarea are 256 de biți de entropie și
/// nu poate fi ghicită dintr-un dicționar, ca o parolă (design.md, decizia 5).
/// </summary>
public static class RefreshTokenSecret
{
    private const int SizeInBytes = 32;

    public static string Generate() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(SizeInBytes));

    public static string Hash(string token) =>
        Base64Url.EncodeToString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
