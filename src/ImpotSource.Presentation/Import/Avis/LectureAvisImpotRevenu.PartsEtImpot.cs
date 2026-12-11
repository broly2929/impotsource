using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Avis;

/// <summary>
/// Nombre de parts, entiers de la rangée de valeurs du cadre de la situation, impôt net et impôt dû de l'avis d'impôt sur le revenu (J39b, parties 1 et 2 ; D58, D53 choix 7). <b>Réserve</b> : aucun intitulé du cadre n'est
/// lisible dans le PDF (seules les positions horizontales de deux valeurs sont connues, relevées une fois par le propriétaire d'un avis, hors dépôt) et aucune source admise ne décrit ces lignes ; les emplacements ci-dessous sont
/// donc calibrés sur un seul avis. Rien n'est jamais deviné : valeur ambiguë, hors zone ou absente = « non trouvé ».
/// </summary>
internal static partial class LectureAvisImpotRevenu
{
    /// <summary>
    /// Abscisse (bord gauche, points PDF) du nombre de parts sous « NOMBRE DE PARTS » : <b>calibrée sur un seul avis, réserve</b> (relevé du 2026-12-08, hors dépôt). Le centre de la zone horizontale de la colonne : un nombre
    /// qui commence à moins de <see cref="DemiLargeurZoneDesParts"/> de cette abscisse est « dans la zone ».
    /// </summary>
    internal const double AbscisseDesParts = 497;

    /// <summary>Demi-largeur (points) de la zone des parts autour de <see cref="AbscisseDesParts"/> : 20 points, soit la largeur d'un nombre « 2,50 » imprimé à 9 points ; calibrée sur un seul avis, réserve.</summary>
    internal const double DemiLargeurZoneDesParts = 20;

    /// <summary>
    /// Abscisse (bord gauche, points PDF) de l'entier de la rangée de valeurs sous « enfants mineurs ou handicapés » de la résidence exclusive : <b>calibrée sur un seul avis, réserve</b>. Les abscisses des autres colonnes du cadre
    /// sont inconnues : un entier à toute autre position est de « colonne non déterminée ».
    /// </summary>
    internal const double AbscisseEntierResidenceExclusive = 153;

    /// <summary>Demi-largeur (points) de la zone de l'entier de la résidence exclusive autour de <see cref="AbscisseEntierResidenceExclusive"/> ; calibrée sur un seul avis, réserve.</summary>
    internal const double DemiLargeurZoneEntier = 12;

    /// <summary>Abscisse minimale (points) d'un montant du récapitulatif (« Impôt sur le revenu AAAA dû ») : le libellé, son renvoi surélevé et son « : » sont à gauche (x ≈ 136 à 143), le montant à x ≈ 508 ; calibrée sur un seul avis, réserve.</summary>
    internal const double AbscisseMinimaleMontantRecapitulatif = 300;

    /// <summary>Demi-largeur (points) de la colonne « Total » du détail des revenus autour de l'abscisse de son en-tête (« Décl. 2 » est à plus de 150 points) ; calibrée sur un seul avis, réserve.</summary>
    internal const double DemiLargeurColonneTotal = 40;

    /// <summary>Nombre maximal d'entiers de colonne non déterminée rendus (plafond anti-hostile : une rangée réelle compte cinq colonnes).</summary>
    private const int MaxEntiersNonDetermines = 8;

    private const string ReservePositions =
        "emplacement calibré sur un seul avis (réserve) : aucun intitulé du cadre n'est lisible dans le PDF, relevé non sourcé officiellement ; à vérifier";

    private const string ReserveImpot = "périmètre non établi par une source admise ; non comparé au recalcul";

    private const string RappelPartsEtImpot =
        "Le nombre de parts est lu par sa position dans le cadre de la situation (emplacement calibré sur un seul avis, réserve) ; l'impôt net et l'impôt dû sont montrés sans comparaison au recalcul (périmètre non établi par une source admise).";

    private static string Imprimer(decimal valeur) => Formater(valeur);

    private static ValeurAvis NonTrouveOuAmbigu(string id, string libelle, NiveauValeurAvis niveau, string motif, int page, IReadOnlyList<decimal> candidats, Contexte c) =>
        new(id, "controle." + id, libelle, null, niveau, c.Precedent ? Motifs(motif, c.MotifRevenusPrecedents) : motif, page, candidats, false, true);

    // --- Nombre de parts et entiers de la rangée ------------------------------------------------------------------------------------------------

    private sealed record NombreSitue(LigneLibre Ligne, NombreLibre Nombre, double X);

    private static bool EstDecimal(NombreLibre n) => n.Lisible && n.Texte.Contains(',', StringComparison.Ordinal);

    private static double Abscisse(LigneLibre l, NombreLibre n) => l.Abscisses is { } a && n.Debut < a.Count ? a[n.Debut] : double.NaN;

    private static bool DansLaZone(double x, double centre, double demiLargeur) => Math.Abs(x - centre) <= demiLargeur;

    private static void PartsEtEntiers(SectionLue section, Contexte c, List<ValeurAvis> valeurs)
    {
        const string Id = "parts";
        const string Libelle = "Nombre de parts";
        ValeurAvis Absent(NiveauValeurAvis niveau, string motif, int page = 0, IReadOnlyList<decimal>? candidats = null) => NonTrouveOuAmbigu(Id, Libelle, niveau, motif, page, candidats ?? [], c);

        if (section.Erreur is not null)
        {
            valeurs.Add(Absent(NiveauValeurAvis.NonTrouve, "cadre de la situation non lu : " + section.Erreur));
            return;
        }

        var candidates = section.Lignes.Where(l => l.Nombres.Any(EstDecimal)).ToList();
        if (candidates.Count == 0)
        {
            valeurs.Add(Absent(NiveauValeurAvis.NonTrouve, "rangée de valeurs absente : aucun nombre à virgule dans le cadre de la situation (une part entière s'imprime « 2,00 », un entier sans virgule n'est jamais pris pour les parts)"));
            return;
        }

        if (candidates.Count > 1)
        {
            var tous = candidates.SelectMany(l => l.Nombres.Where(EstDecimal).Select(n => n.Valeur)).Distinct().Take(5).ToList();
            valeurs.Add(Absent(NiveauValeurAvis.Ambigu, "ambigu : plusieurs lignes du cadre de la situation portent un nombre à virgule", candidates[0].Page, tous));
            return;
        }

        var rangee = candidates[0];
        var dansLaZone = rangee.Nombres.Where(n => EstDecimal(n) && DansLaZone(Abscisse(rangee, n), AbscisseDesParts, DemiLargeurZoneDesParts)).ToList();
        if (dansLaZone.Count == 0)
        {
            valeurs.Add(Absent(NiveauValeurAvis.NonTrouve, "nombre à virgule hors de la zone de la colonne « Nombre de parts » : non retenu", rangee.Page));
        }
        else if (dansLaZone.Count > 1)
        {
            valeurs.Add(Absent(NiveauValeurAvis.Ambigu, "ambigu : plusieurs nombres à virgule dans la zone de la colonne « Nombre de parts »", rangee.Page, dansLaZone.Select(n => n.Valeur).Distinct().Take(5).ToList()));
        }
        else
        {
            var parts = new ValeurAvis(Id, c.Precedent ? "controle." + Id : "tf.situation.parts", Libelle, dansLaZone[0].Valeur, NiveauValeurAvis.AVerifier, c.Precedent ? Motifs(ReservePositions, c.MotifRevenusPrecedents) : ReservePositions, rangee.Page, [], false, c.Precedent, dansLaZone[0].Texte);
            valeurs.Add(parts);
        }

        Entiers(rangee, c, valeurs);
    }

    /// <summary>Entiers (sans virgule) de la rangée de valeurs : la colonne n'est connue qu'à la position relevée ; jamais écrits ni comparés au recalcul (le module Impôt sur le revenu ne calcule pas le nombre d'enfants).</summary>
    private static void Entiers(LigneLibre rangee, Contexte c, List<ValeurAvis> valeurs)
    {
        var entiers = rangee.Nombres.Where(n => n.Lisible && !EstDecimal(n)).ToList();
        var exclusive = entiers.Where(n => DansLaZone(Abscisse(rangee, n), AbscisseEntierResidenceExclusive, DemiLargeurZoneEntier)).ToList();
        const string IdExclusive = "enfants-residence-exclusive";
        const string LibelleExclusive = "Enfants mineurs ou handicapés (résidence exclusive)";
        const string MotifExclusive = "colonne déduite de la seule position relevée sur un avis, sans intitulé lisible : à vérifier ; jamais écrit ; non comparé au recalcul (le module Impôt sur le revenu ne calcule pas le nombre d'enfants)";
        if (exclusive.Count == 1)
        {
            valeurs.Add(Entier(IdExclusive, LibelleExclusive, exclusive[0], rangee, MotifExclusive, c));
        }
        else if (exclusive.Count > 1)
        {
            valeurs.Add(NonTrouveOuAmbigu(IdExclusive, LibelleExclusive, NiveauValeurAvis.Ambigu, "ambigu : plusieurs entiers dans la zone de la résidence exclusive", rangee.Page, exclusive.Select(n => n.Valeur).Distinct().Take(5).ToList(), c));
        }

        var autres = entiers.Except(exclusive).Take(MaxEntiersNonDetermines).ToList();
        for (var k = 0; k < autres.Count; k++)
        {
            valeurs.Add(Entier(
                "entier-colonne-non-determinee-" + (k + 1).ToString(CultureInfo.InvariantCulture),
                "Nombre entier de la rangée de la situation (colonne non déterminée)",
                autres[k],
                rangee,
                "colonne non déterminée : aucune position connue pour cette colonne ; à vérifier ; jamais écrit ; non comparé au recalcul",
                c));
        }
    }

    private static ValeurAvis Entier(string id, string libelle, NombreLibre n, LigneLibre ligne, string motif, Contexte c) =>
        new(id, "controle." + id, libelle, n.Valeur, NiveauValeurAvis.AVerifier, c.Precedent ? Motifs(motif, c.MotifRevenusPrecedents) : motif, ligne.Page, [], false, true, n.Texte);

    // --- Impôt net et impôt dû ----------------------------------------------------------------------------------------------------------------------

    private static string SansPoints(string jeton) => jeton.TrimEnd('.', '…', ':', ';', ' ');

    private static bool Commence(LigneLibre l, params string[] mots)
    {
        if (l.Jetons.Count < mots.Length)
        {
            return false;
        }

        for (var i = 0; i < mots.Length; i++)
        {
            var jeton = i == mots.Length - 1 ? SansPoints(l.Jetons[i]) : l.Jetons[i];
            if (!string.Equals(jeton, mots[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static void ImpotNetEtImpotDu(SectionLue detail, SectionLue recapitulatif, Contexte c, List<ValeurAvis> valeurs, List<ControleAvis> controles)
    {
        var net = ImpotNet(detail, c);
        var du = ImpotDu(recapitulatif, c);
        var evaluable = net.Valeur is not null && du.Valeur is not null;
        var egal = evaluable && net.Valeur == du.Valeur;
        if (evaluable && !egal)
        {
            var ecart = Math.Abs(net.Valeur!.Value - du.Valeur!.Value);
            var motif = $"écart de {Imprimer(ecart)} entre « Total de l'impôt sur le revenu net » ({Imprimer(net.Valeur!.Value)}) et « Impôt sur le revenu dû » ({Imprimer(du.Valeur!.Value)}) : à vérifier";
            net = net with { Motif = Motifs(net.Motif, motif) };
            du = du with { Motif = Motifs(du.Motif, motif) };
        }

        valeurs.Add(net);
        valeurs.Add(du);
        controles.Add(new ControleAvis(
            "coherence-impot-net-et-impot-du",
            "« Total de l'impôt sur le revenu net » égal à « Impôt sur le revenu dû » (égalité stricte)",
            evaluable,
            egal,
            evaluable
                ? $"impôt net lu {Imprimer(net.Valeur!.Value)} ; impôt dû lu {Imprimer(du.Valeur!.Value)}"
                : "non évaluable : une des deux lignes n'a pas été lue"));
    }

    private static ValeurAvis Montant(string id, string libelle, decimal valeur, string texte, int page, Contexte c) =>
        new(id, "controle." + id, libelle, valeur, NiveauValeurAvis.AVerifier, c.Precedent ? Motifs(ReserveImpot, c.MotifRevenusPrecedents) : ReserveImpot, page, [], false, true, texte);

    private static ValeurAvis ImpotNet(SectionLue section, Contexte c)
    {
        const string Id = "impot-net";
        const string Libelle = "Total de l'impôt sur le revenu net (imprimé)";
        ValeurAvis Absent(NiveauValeurAvis niveau, string motif, int page = 0, IReadOnlyList<decimal>? candidats = null) => NonTrouveOuAmbigu(Id, Libelle, niveau, motif, page, candidats ?? [], c);

        if (section.Erreur is not null)
        {
            return Absent(NiveauValeurAvis.NonTrouve, "détail des revenus non lu : " + section.Erreur);
        }

        // Colonne « Total » : repérée par l'en-tête de la ligne « Détail des revenus » (jamais par le rang des nombres ni par une abscisse supposée).
        var entetes = section.Lignes.Where(l => IndexDe(l.Jetons, "detail", "des", "revenus") >= 0 && l.Jetons.Count(j => SansPoints(j) == "total") == 1).ToList();
        if (entetes.Count != 1 || entetes[0].Abscisses is null)
        {
            return Absent(NiveauValeurAvis.NonTrouve, "colonne Total introuvable : en-tête « Total » absent ou ambigu sur la ligne « Détail des revenus »");
        }

        var xTotal = entetes[0].Abscisses![entetes[0].Jetons.ToList().FindIndex(j => SansPoints(j) == "total")];
        var lignes = section.Lignes.Where(l => Commence(l, "total", "de", "l'impot", "sur", "le", "revenu", "net")).ToList();
        if (lignes.Count != 1)
        {
            return Absent(lignes.Count == 0 ? NiveauValeurAvis.NonTrouve : NiveauValeurAvis.Ambigu, lignes.Count == 0 ? "ligne « Total de l'impôt sur le revenu net » non trouvée" : "ambigu : plusieurs lignes « Total de l'impôt sur le revenu net »");
        }

        var ligne = lignes[0];
        var dansLaColonne = ligne.Nombres.Where(n => n.Debut >= 7 && DansLaZone(Abscisse(ligne, n), xTotal, DemiLargeurColonneTotal)).ToList();
        return Resultat(dansLaColonne, ligne, Id, Libelle, "aucun montant dans la colonne Total de la ligne « Total de l'impôt sur le revenu net »", c);
    }

    private static ValeurAvis ImpotDu(SectionLue section, Contexte c)
    {
        const string Id = "impot-du";
        const string Libelle = "Impôt sur le revenu dû (imprimé)";
        ValeurAvis Absent(NiveauValeurAvis niveau, string motif, int page = 0) => NonTrouveOuAmbigu(Id, Libelle, niveau, motif, page, [], c);

        if (section.Erreur is not null)
        {
            return Absent(NiveauValeurAvis.NonTrouve, "récapitulatif non lu : " + section.Erreur);
        }

        // « Impôt sur le revenu AAAA dû » : l'année est au milieu du libellé ; ni elle ni le renvoi surélevé ni le « : » du libellé ne sont des montants (le montant est à droite de « dû »).
        var lignes = section.Lignes.Where(l => Commence(l, "impot", "sur", "le", "revenu") && l.Jetons.Count > 5 && Annee(l.Jetons[4]) is not null && SansPoints(l.Jetons[5]) == "du").ToList();
        if (lignes.Count != 1)
        {
            return Absent(lignes.Count == 0 ? NiveauValeurAvis.NonTrouve : NiveauValeurAvis.Ambigu, lignes.Count == 0 ? "ligne « Impôt sur le revenu dû » non trouvée" : "ambigu : plusieurs lignes « Impôt sur le revenu dû »");
        }

        var ligne = lignes[0];
        var apres = ligne.Nombres.Where(n => n.Debut > 5 && Abscisse(ligne, n) >= AbscisseMinimaleMontantRecapitulatif).ToList();
        return Resultat(apres, ligne, Id, Libelle, "aucun montant à droite de « dû »", c);
    }

    private static ValeurAvis Resultat(List<NombreLibre> montants, LigneLibre ligne, string id, string libelle, string motifAbsent, Contexte c)
    {
        if (montants.Count == 0)
        {
            return NonTrouveOuAmbigu(id, libelle, NiveauValeurAvis.NonTrouve, motifAbsent, ligne.Page, [], c);
        }

        if (montants.Count > 1)
        {
            return NonTrouveOuAmbigu(id, libelle, NiveauValeurAvis.Ambigu, "ambigu : plusieurs montants sur la ligne", ligne.Page, montants.Where(n => n.Lisible).Select(n => n.Valeur).Distinct().Take(5).ToList(), c);
        }

        return montants[0].Lisible
            ? Montant(id, libelle, montants[0].Valeur, montants[0].Texte, ligne.Page, c)
            : NonTrouveOuAmbigu(id, libelle, NiveauValeurAvis.NonTrouve, "valeur illisible", ligne.Page, [], c);
    }
}
