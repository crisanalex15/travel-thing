namespace Itinerar.Domain.Sessions;

/// <summary>
/// Tipul clientului care a deschis sesiunea. Decide canalul refresh token-ului:
/// cookie httpOnly pentru web, corpul răspunsului pentru mobil (design.md, decizia 6).
/// </summary>
public enum ClientType
{
    Web = 1,
    Mobile = 2,
}
