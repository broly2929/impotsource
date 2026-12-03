using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>Motif typé du refus du calcul des versements d'épargne retraite sans plafond saisi (D51, J31). Aucune analyse de chaîne pour savoir quel message afficher.</summary>
public enum MotifRefusEpargneRetraite
{
    /// <summary>Versements du déclarant 1 (6NS) sans plafond (6PS) : message M1.</summary>
    PlafondDeclarant1Manquant,

    /// <summary>Versements du déclarant 2 (6NT) sans plafond (6PT) : message M2.</summary>
    PlafondDeclarant2Manquant,

    /// <summary>Mise en commun des plafonds (6QR) demandée sans les deux plafonds : message M3 (prime sur M1 et M2).</summary>
    MiseEnCommunSansLesDeuxPlafonds,
}

/// <summary>
/// Refus du calcul : versements d'épargne retraite sans plafond saisi, ou mise en commun des plafonds sans les deux plafonds (simulateur officiel 2026, cas V147, D51). Dérive d'<see cref="ArgumentException"/>
/// comme les autres refus du moteur (D42 R6, 5EY) ; <see cref="Motifs"/> porte les motifs typés (M1 puis M2 si les deux plafonds manquent sans mise en commun), <see cref="Message"/> leurs textes séparés par une espace.
/// </summary>
public sealed class RefusEpargneRetraiteException : ArgumentException
{
    private const string TexteM1 =
        "Le calcul n'est pas fait : vos versements sur un plan d'épargne retraite sont saisis sans la limite de leur déduction (plafond de déduction). Indiquez cette limite telle qu'elle est imprimée sur votre déclaration préremplie, dans la rubrique épargne retraite (case 6PS).";

    private const string TexteM2 =
        "Le calcul n'est pas fait : les versements de votre conjoint ou partenaire sur un plan d'épargne retraite sont saisis sans la limite de leur déduction (plafond de déduction). Indiquez sa limite telle qu'elle est imprimée sur votre déclaration préremplie, dans la rubrique épargne retraite (case 6PT).";

    private const string TexteM3 =
        "Le calcul n'est pas fait : la mise en commun des limites de déduction du couple est demandée (mutualisation des plafonds, case 6QR) sans les deux limites (plafonds de déduction). Indiquez la vôtre et celle de votre conjoint ou partenaire, telles qu'elles sont imprimées sur votre déclaration préremplie, dans la rubrique épargne retraite (cases 6PS et 6PT).";

    public RefusEpargneRetraiteException(IReadOnlyList<MotifRefusEpargneRetraite> motifs)
        : base(string.Join(" ", (motifs ?? throw new ArgumentNullException(nameof(motifs))).Select(Texte)))
    {
        Motifs = motifs.ToArray();
    }

    /// <summary>Motifs du refus, dans l'ordre d'affichage.</summary>
    public IReadOnlyList<MotifRefusEpargneRetraite> Motifs { get; }

    /// <summary>Texte du message du motif (rapport du verificateur-fiscal du 2026-12-03, M1, M2, M3 ; brochure pratique IR 2026, p. 67 et p. 232).</summary>
    public static string Texte(MotifRefusEpargneRetraite motif) => motif switch
    {
        MotifRefusEpargneRetraite.PlafondDeclarant1Manquant => TexteM1,
        MotifRefusEpargneRetraite.PlafondDeclarant2Manquant => TexteM2,
        MotifRefusEpargneRetraite.MiseEnCommunSansLesDeuxPlafonds => TexteM3,
        _ => throw new ArgumentOutOfRangeException(nameof(motif), motif, "Motif de refus inconnu."),
    };
}
