using System;

namespace ImpotSource.Core;

/// <summary>
/// Paramètres du rattachement d'un enfant majeur (jalon J51) : limites d'âge (CGI art. 6-3), majorité, abattement par personne rattachée
/// (art. 196 B, alinéa 2) et année des revenus (les âges s'apprécient au 1er janvier de cette année ; Core n'utilise jamais l'horloge).
/// </summary>
public sealed record ParametresRattachement
{
    public ParametresRattachement(
        ParametreFiscal ageLimiteRattachement, ParametreFiscal ageLimiteRattachementEtudes, ParametreFiscal ageMajorite,
        ParametreFiscal abattementParPersonne, ParametreFiscal forfaitHebergementEnfantMajeur,
        ParametreFiscal coefficientForfaitHebergementEnfantMarie, int anneeRevenus)
    {
        ArgumentNullException.ThrowIfNull(ageLimiteRattachement);
        ArgumentNullException.ThrowIfNull(ageLimiteRattachementEtudes);
        ArgumentNullException.ThrowIfNull(ageMajorite);
        ArgumentNullException.ThrowIfNull(abattementParPersonne);
        ArgumentNullException.ThrowIfNull(forfaitHebergementEnfantMajeur);
        ArgumentNullException.ThrowIfNull(coefficientForfaitHebergementEnfantMarie);
        ValidationParametres.StrictementPositif(ageMajorite, nameof(ageMajorite));
        ValidationParametres.StrictementPositif(abattementParPersonne, nameof(abattementParPersonne));
        ValidationParametres.StrictementPositif(forfaitHebergementEnfantMajeur, nameof(forfaitHebergementEnfantMajeur));
        ValidationParametres.StrictementPositif(coefficientForfaitHebergementEnfantMarie, nameof(coefficientForfaitHebergementEnfantMarie));
        if (ageLimiteRattachement.Valeur <= ageMajorite.Valeur)
        {
            throw new ArgumentException("La limite d'âge du rattachement doit dépasser l'âge de la majorité.", nameof(ageLimiteRattachement));
        }

        if (ageLimiteRattachementEtudes.Valeur <= ageLimiteRattachement.Valeur)
        {
            throw new ArgumentException("La limite d'âge avec poursuite d'études doit dépasser la limite d'âge sans études.", nameof(ageLimiteRattachementEtudes));
        }

        AgeLimiteRattachement = ageLimiteRattachement;
        AgeLimiteRattachementEtudes = ageLimiteRattachementEtudes;
        AgeMajorite = ageMajorite;
        AbattementParPersonne = abattementParPersonne;
        ForfaitHebergementEnfantMajeur = forfaitHebergementEnfantMajeur;
        CoefficientForfaitHebergementEnfantMarie = coefficientForfaitHebergementEnfantMarie;
        AnneeRevenus = anneeRevenus;
    }

    /// <summary>Âge au 1er janvier de l'année des revenus en deçà duquel un majeur est rattachable (moins de 21 ans : nés du 1.1.2004 au 31.12.2006 pour les revenus 2025).</summary>
    public ParametreFiscal AgeLimiteRattachement { get; }

    /// <summary>Même limite pour l'enfant qui poursuit ses études (moins de 25 ans).</summary>
    public ParametreFiscal AgeLimiteRattachementEtudes { get; }

    /// <summary>Âge de la majorité (18 ans) : un enfant né l'année précédant la limite de majorité est encore mineur au 1er janvier et se déclare en case F.</summary>
    public ParametreFiscal AgeMajorite { get; }

    /// <summary>Abattement du revenu net global par personne prise en charge (CGI art. 196 B, alinéa 2).</summary>
    public ParametreFiscal AbattementParPersonne { get; }

    /// <summary>Forfait d'hébergement d'un enfant majeur logé toute l'année chez le parent, déductible à titre de pension sans justificatif (hypothèse de l'optimiseur, année entière, sans prorata mensuel).</summary>
    public ParametreFiscal ForfaitHebergementEnfantMajeur { get; }

    /// <summary>Coefficient du forfait d'hébergement pour un enfant marié ou pacsé.</summary>
    public ParametreFiscal CoefficientForfaitHebergementEnfantMarie { get; }

    /// <summary>
    /// Forfait d'hébergement annuel d'un enfant majeur logé toute l'année : <see cref="ForfaitHebergementEnfantMajeur"/>, multiplié par <see cref="CoefficientForfaitHebergementEnfantMarie"/>
    /// pour un enfant marié ou pacsé seulement (brochure pratique IR 2026, « Charges déductibles » p. 228, qui ne vise que « marié ou pacsé » ; BOFiP BOI-IR-BASE-20-30-20-20-20200529
    /// § 220-250). Le doublement pour un enfant chargé de famille n'est pas établi (V224). Année entière, sans prorata mensuel.
    /// </summary>
    public decimal ForfaitHebergement(SituationRattache situation)
        => ForfaitHebergementEnfantMajeur.Valeur * (situation == SituationRattache.MarieOuPacse ? CoefficientForfaitHebergementEnfantMarie.Valeur : 1m);

    /// <summary>Année des revenus du millésime (2025).</summary>
    public int AnneeRevenus { get; }
}
