namespace Itinerar.Application.FuelPrices;

/// <summary>
/// Cele 41 de județe și Bucureștiul, în forma fără diacritice folosită de peco-online.ro la căutarea pe județ.
/// Un nume greșit nu dă eroare, ci o listă goală, deci job-ul loghează județele fără rezultate.
/// </summary>
public static class Counties
{
    public static IReadOnlyList<string> All { get; } =
    [
        "Alba", "Arad", "Arges", "Bacau", "Bihor", "Bistrita-Nasaud", "Botosani", "Braila", "Brasov", "Bucuresti",
        "Buzau", "Calarasi", "Caras-Severin", "Cluj", "Constanta", "Covasna", "Dambovita", "Dolj", "Galati", "Giurgiu",
        "Gorj", "Harghita", "Hunedoara", "Ialomita", "Iasi", "Ilfov", "Maramures", "Mehedinti", "Mures", "Neamt",
        "Olt", "Prahova", "Salaj", "Satu Mare", "Sibiu", "Suceava", "Teleorman", "Timis", "Tulcea", "Valcea",
        "Vaslui", "Vrancea",
    ];
}
