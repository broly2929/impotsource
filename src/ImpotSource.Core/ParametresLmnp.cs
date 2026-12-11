using System;

namespace ImpotSource.Core;

/// <summary>
/// Paramètres de la location meublée non professionnelle (jalon J15, D42) : micro-BIC (CGI art. 50-0, 1), seuil du loueur en meublé professionnel
/// (art. 155 IV 2) et durée du report des déficits (art. 156 I 1° ter). Les taux de prélèvements sociaux sont ceux de <see cref="ParametresPrelevementsSociaux"/> (D18 A5).
/// </summary>
public sealed record ParametresLmnp
{
    /// <summary>
    /// Forme des revenus 2025 : trois groupes de taux (tourisme classé et chambres d'hôtes, longue durée : abattement de 50 % ; tourisme non classé : 30 %), seuil propre aux
    /// meublés de tourisme non classés (alerte).
    /// </summary>
    public ParametresLmnp(
        int anneeRevenus, ParametreFiscal seuilMicroRecettes, ParametreFiscal seuilMicroTourismeNonClasse, ParametreFiscal tauxAbattement50,
        ParametreFiscal tauxAbattement30, ParametreFiscal minimumAbattement, ParametreFiscal seuilLmp, ParametreFiscal dureeReportAnnees, ParametreFiscal seuilCotisationsSociales)
        : this(
            anneeRevenus, seuilMicroRecettes, seuilMicroTourismeNonClasse, null, tauxAbattement50, tauxAbattement30, tauxAbattement50, minimumAbattement, seuilLmp, dureeReportAnnees,
            seuilCotisationsSociales)
    {
    }

    private ParametresLmnp(
        int anneeRevenus, ParametreFiscal seuilMicroRecettes, ParametreFiscal? seuilMicroTourismeNonClasse, ParametreFiscal? seuilMicroTourismeClasse,
        ParametreFiscal tauxClasse, ParametreFiscal tauxNonClasse, ParametreFiscal tauxAutres, ParametreFiscal minimumAbattement, ParametreFiscal seuilLmp,
        ParametreFiscal dureeReportAnnees, ParametreFiscal seuilCotisationsSociales)
    {
        if (anneeRevenus < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(anneeRevenus), anneeRevenus, "L'année des revenus doit être strictement positive.");
        }

        AnneeRevenus = anneeRevenus;
        SeuilMicroRecettes = ValidationParametres.StrictementPositif(seuilMicroRecettes, nameof(seuilMicroRecettes));
        SeuilTourismeNonClasseApplicable = seuilMicroTourismeNonClasse is not null;
        SeuilMicroTourismeNonClasse = seuilMicroTourismeNonClasse is null
            ? SeuilMicroRecettes
            : ValidationParametres.StrictementPositif(seuilMicroTourismeNonClasse, nameof(seuilMicroTourismeNonClasse));
        SeuilMicroTourismeClasse = seuilMicroTourismeClasse is null ? null : ValidationParametres.StrictementPositif(seuilMicroTourismeClasse, nameof(seuilMicroTourismeClasse));
        TauxTourismeClasse = ValidationParametres.TauxOuvert(tauxClasse, nameof(tauxClasse));
        TauxTourismeNonClasse = ValidationParametres.TauxOuvert(tauxNonClasse, nameof(tauxNonClasse));
        TauxAutres = ValidationParametres.TauxOuvert(tauxAutres, nameof(tauxAutres));
        MinimumAbattement = ValidationParametres.StrictementPositif(minimumAbattement, nameof(minimumAbattement));
        SeuilLmp = ValidationParametres.StrictementPositif(seuilLmp, nameof(seuilLmp));
        DureeReportAnnees = ValidationParametres.StrictementPositif(dureeReportAnnees, nameof(dureeReportAnnees));
        SeuilCotisationsSociales = ValidationParametres.StrictementPositif(seuilCotisationsSociales, nameof(seuilCotisationsSociales));
        if (DureeReportAnnees.Valeur != decimal.Truncate(DureeReportAnnees.Valeur))
        {
            throw new ArgumentOutOfRangeException(nameof(dureeReportAnnees), dureeReportAnnees.Valeur, "La durée du report est un nombre entier d'années.");
        }
    }

    /// <summary>
    /// Forme des revenus 2024 (CGI art. 50-0 dans sa rédaction antérieure à la loi n° 2023-1322, loi n° 2024-1039 art. 7 III) : deux groupes de taux seulement, les chambres d'hôtes et
    /// meublés de tourisme classés (seuil et taux propres) et le cas général, qui comprend la longue durée et le tourisme non classé (même taux, même seuil, même abattement minimal) ;
    /// le seuil propre aux meublés de tourisme non classés n'existe pas.
    /// </summary>
    public static ParametresLmnp DeuxGroupes(
        int anneeRevenus, ParametreFiscal seuilMicroCasGeneral, ParametreFiscal seuilMicroTourismeClasse, ParametreFiscal tauxTourismeClasse, ParametreFiscal tauxCasGeneral,
        ParametreFiscal minimumAbattement, ParametreFiscal seuilLmp, ParametreFiscal dureeReportAnnees, ParametreFiscal seuilCotisationsSociales)
    {
        ArgumentNullException.ThrowIfNull(seuilMicroTourismeClasse);
        ArgumentNullException.ThrowIfNull(tauxCasGeneral);
        return new ParametresLmnp(
            anneeRevenus, seuilMicroCasGeneral, null, seuilMicroTourismeClasse, tauxTourismeClasse, tauxCasGeneral, tauxCasGeneral, minimumAbattement, seuilLmp, dureeReportAnnees,
            seuilCotisationsSociales);
    }

    /// <summary>Année des revenus du millésime (2025 pour revenus 2025 / imposition 2026) ; 5GA a pour année d'origine <c>AnneeRevenus − DureeReportAnnees</c>.</summary>
    public int AnneeRevenus { get; }

    /// <summary>Recettes maximales d'une personne au micro-BIC (toutes catégories) : 77 700 € ; alerte seulement.</summary>
    public ParametreFiscal SeuilMicroRecettes { get; }

    /// <summary>Recettes maximales des meublés de tourisme non classés (5NH + 5NK) d'une personne : 15 000 € ; alerte seulement. Sans objet si <see cref="SeuilTourismeNonClasseApplicable"/> est faux (revenus 2024 : valeur du cas général, sans alerte propre).</summary>
    public ParametreFiscal SeuilMicroTourismeNonClasse { get; }

    /// <summary>Vrai si les meublés de tourisme non classés ont un seuil propre (revenus 2025) ; faux en 2024, où ils relèvent du cas général.</summary>
    public bool SeuilTourismeNonClasseApplicable { get; }

    /// <summary>Recettes maximales des chambres d'hôtes et meublés de tourisme classés d'une personne : 188 700 € (revenus 2024) ; null en 2025 (seuil unique de <see cref="SeuilMicroRecettes"/>) ; alerte seulement.</summary>
    public ParametreFiscal? SeuilMicroTourismeClasse { get; }

    /// <summary>Abattement du micro-BIC des chambres d'hôtes et meublés de tourisme classés (5NG, 5NJ) : 50 % en 2025, 71 % en 2024.</summary>
    public ParametreFiscal TauxTourismeClasse { get; }

    /// <summary>Abattement du micro-BIC des meublés de tourisme non classés (5NH, 5NK) : 30 % en 2025 ; en 2024, celui du cas général (50 %).</summary>
    public ParametreFiscal TauxTourismeNonClasse { get; }

    /// <summary>Abattement du micro-BIC des autres locations, longue durée (5NI, 5NL) : 50 %.</summary>
    public ParametreFiscal TauxAutres { get; }

    /// <summary>Abattement du micro-BIC de 50 % (alias de <see cref="TauxAutres"/>, nom de la forme des revenus 2025).</summary>
    public ParametreFiscal TauxAbattement50 => TauxAutres;

    /// <summary>Abattement du micro-BIC des meublés de tourisme non classés (alias de <see cref="TauxTourismeNonClasse"/>, nom de la forme des revenus 2025 : 30 %).</summary>
    public ParametreFiscal TauxAbattement30 => TauxTourismeNonClasse;

    /// <summary>Abattement minimal du micro-BIC : 305 €, apprécié par personne et par groupe de taux.</summary>
    public ParametreFiscal MinimumAbattement { get; }

    /// <summary>Seuil de recettes du loueur en meublé professionnel : 23 000 € ; alerte seulement.</summary>
    public ParametreFiscal SeuilLmp { get; }

    /// <summary>
    /// Seuil de recettes de l'affiliation des loueurs en meublé aux cotisations sociales des non-salariés : 23 000 € (CSS art. L. 611-1, 6°), distinct de <see cref="SeuilLmp"/> (CGI art. 155 IV 2) bien que de
    /// même montant ; alerte d'information seulement (J19, V125).
    /// </summary>
    public ParametreFiscal SeuilCotisationsSociales { get; }

    /// <summary>Durée du report des déficits : 10 ans.</summary>
    public ParametreFiscal DureeReportAnnees { get; }
}
