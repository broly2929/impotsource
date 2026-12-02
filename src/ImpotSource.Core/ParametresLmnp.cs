using System;

namespace ImpotSource.Core;

/// <summary>
/// Paramètres de la location meublée non professionnelle (jalon J15, D42) : micro-BIC (CGI art. 50-0, 1), seuil du loueur en meublé professionnel
/// (art. 155 IV 2) et durée du report des déficits (art. 156 I 1° ter). Les taux de prélèvements sociaux sont ceux de <see cref="ParametresPrelevementsSociaux"/> (D18 A5).
/// </summary>
public sealed record ParametresLmnp
{
    public ParametresLmnp(
        int anneeRevenus, ParametreFiscal seuilMicroRecettes, ParametreFiscal seuilMicroTourismeNonClasse, ParametreFiscal tauxAbattement50,
        ParametreFiscal tauxAbattement30, ParametreFiscal minimumAbattement, ParametreFiscal seuilLmp, ParametreFiscal dureeReportAnnees, ParametreFiscal seuilCotisationsSociales)
    {
        if (anneeRevenus < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(anneeRevenus), anneeRevenus, "L'année des revenus doit être strictement positive.");
        }

        AnneeRevenus = anneeRevenus;
        SeuilMicroRecettes = ValidationParametres.StrictementPositif(seuilMicroRecettes, nameof(seuilMicroRecettes));
        SeuilMicroTourismeNonClasse = ValidationParametres.StrictementPositif(seuilMicroTourismeNonClasse, nameof(seuilMicroTourismeNonClasse));
        TauxAbattement50 = ValidationParametres.TauxOuvert(tauxAbattement50, nameof(tauxAbattement50));
        TauxAbattement30 = ValidationParametres.TauxOuvert(tauxAbattement30, nameof(tauxAbattement30));
        MinimumAbattement = ValidationParametres.StrictementPositif(minimumAbattement, nameof(minimumAbattement));
        SeuilLmp = ValidationParametres.StrictementPositif(seuilLmp, nameof(seuilLmp));
        DureeReportAnnees = ValidationParametres.StrictementPositif(dureeReportAnnees, nameof(dureeReportAnnees));
        SeuilCotisationsSociales = ValidationParametres.StrictementPositif(seuilCotisationsSociales, nameof(seuilCotisationsSociales));
        if (DureeReportAnnees.Valeur != decimal.Truncate(DureeReportAnnees.Valeur))
        {
            throw new ArgumentOutOfRangeException(nameof(dureeReportAnnees), dureeReportAnnees.Valeur, "La durée du report est un nombre entier d'années.");
        }
    }

    /// <summary>Année des revenus du millésime (2025 pour revenus 2025 / imposition 2026) ; 5GA a pour année d'origine <c>AnneeRevenus − DureeReportAnnees</c>.</summary>
    public int AnneeRevenus { get; }

    /// <summary>Recettes maximales d'une personne au micro-BIC (toutes catégories) : 77 700 € ; alerte seulement.</summary>
    public ParametreFiscal SeuilMicroRecettes { get; }

    /// <summary>Recettes maximales des meublés de tourisme non classés (5NH + 5NK) d'une personne : 15 000 € ; alerte seulement.</summary>
    public ParametreFiscal SeuilMicroTourismeNonClasse { get; }

    /// <summary>Abattement du micro-BIC de 50 % (tourisme classé, chambres d'hôtes, longue durée).</summary>
    public ParametreFiscal TauxAbattement50 { get; }

    /// <summary>Abattement du micro-BIC de 30 % (tourisme non classé).</summary>
    public ParametreFiscal TauxAbattement30 { get; }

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
