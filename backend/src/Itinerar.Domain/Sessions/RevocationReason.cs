namespace Itinerar.Domain.Sessions;

public enum RevocationReason
{
    /// <summary>Utilizatorul s-a deconectat de pe acest dispozitiv.</summary>
    Logout = 1,

    /// <summary>Utilizatorul s-a deconectat de pe toate dispozitivele.</summary>
    LogoutAll = 2,

    /// <summary>Un token deja rotit a fost folosit din nou: posibil furt, se închide toată sesiunea.</summary>
    ReuseDetected = 3,

    /// <summary>Parola a fost resetată: se închid toate sesiunile.</summary>
    PasswordReset = 4,
}
