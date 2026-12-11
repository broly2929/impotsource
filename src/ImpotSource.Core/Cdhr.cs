using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>
/// Éléments fournis par l'appelant pour la CDHR (CGI art. 224). Les montants retraités (IV A et IV B) ne sont pas calculés par le moteur.
/// </summary>
/// <param name="Revenu">Revenu R au sens du II de l'art. 224 (déjà retraité).</param>
/// <param name="ImpositionCommune">Vrai pour les mariés ou pacsés soumis à imposition commune.</param>
/// <param name="PersonnesACharge">Nombre de personnes à charge (au sens de l'art. 224 III 2°).</param>
/// <param name="ImpotRetraite">Impôt sur le revenu retraité (IV A), après déduction des réductions et crédits visés, excédent du plafonnement global des avantages fiscaux compris (D8) ; peut être négatif (V71, D22).</param>
/// <param name="CehrRetraitee">CEHR retraitée (IV B), sans lissage.</param>
/// <param name="PrelevementsLiberatoires">Prélèvements libératoires (IV).</param>
/// <param name="PrelevementForfaitaireUnique">Part « impôt sur le revenu » du prélèvement forfaitaire unique, arrondie à l'euro (J5, simulateur : comprise dans B).</param>
public sealed record EntreeCdhr(
    decimal Revenu, bool ImpositionCommune, int PersonnesACharge, decimal ImpotRetraite, decimal CehrRetraitee, decimal PrelevementsLiberatoires,
    decimal PrelevementForfaitaireUnique = 0m);

/// <summary>Résultat de la CDHR.</summary>
/// <param name="Applicable">Vrai si le revenu dépasse le seuil (« dépasse », strict).</param>
/// <param name="ImpotMinimum">0,20 × R, avant décote CDHR et avant arrondi ; calculé aussi hors champ, à titre informatif (D8, simulateur : COTTAUX), sans effet sur la contribution.</param>
/// <param name="DecoteCdhrApplicable">Vrai si R ≤ plafond de la décote CDHR.</param>
/// <param name="MontantA">A : impôt minimum, après décote CDHR le cas échéant, arrondi à l'euro avant la différence (J5).</param>
/// <param name="MontantB">B : impôts déjà acquittés (fournis, excédent du plafonnement global compris : D8) et majorations ; calculé aussi hors champ, à titre informatif (simulateur : IMPCDHR).</param>
/// <param name="ContributionAvantArrondi">max(0 ; A − B), non arrondie.</param>
/// <param name="Contribution">CDHR arrondie à l'euro (inférence art. 1657, 1, non sourcée explicitement).</param>
public sealed record ResultatCdhr(
    bool Applicable, decimal ImpotMinimum, bool DecoteCdhrApplicable, decimal MontantA, decimal MontantB,
    decimal ContributionAvantArrondi, decimal Contribution, IReadOnlyList<LigneTrace> Trace);

/// <summary>Contribution différentielle sur les hauts revenus (CGI art. 224, version applicable aux revenus 2025). Fonction pure.</summary>
public static class Cdhr
{
    /// <summary>Référence des éléments de B (impôt, CEHR et prélèvements retraités), sans paramètre propre.</summary>
    private const string ReferenceElementsB = "CGI art. 224 IV (LEGIARTI000051200465, version applicable aux revenus 2025)";

    /// <summary>
    /// Calcule la CDHR : si le revenu dépasse le seuil (strict), A = 0,20 × R diminué de la décote CDHR (R ≤ plafond), B = IR retraité +
    /// CEHR retraitée + prélèvement forfaitaire unique + prélèvements libératoires + majorations ; A est arrondi à l'euro avant la différence
    /// (simulateur officiel, cas V41b : B est composé de montants entiers) ; CDHR = max(0 ; A − B), arrondie à l'euro (inférence de l'art. 1657, 1 :
    /// NON SOURCÉE explicitement). Les montants retraités sont fournis par l'appelant ; la liste du IV A de l'art. 224 n'est pas codée.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Montant ou nombre de personnes à charge négatif.</exception>
    public static ResultatCdhr Calculer(EntreeCdhr entree, ParametresCdhr parametres)
    {
        ArgumentNullException.ThrowIfNull(entree);
        ArgumentNullException.ThrowIfNull(parametres);
        Positif(entree.Revenu, nameof(entree.Revenu));
        // L'impôt retraité peut être négatif (réductions et crédits supérieurs à l'impôt) : simulateur officiel, campagne J8, cas V71 ; D22.
        Positif(entree.CehrRetraitee, nameof(entree.CehrRetraitee));
        Positif(entree.PrelevementsLiberatoires, nameof(entree.PrelevementsLiberatoires));
        Positif(entree.PrelevementForfaitaireUnique, nameof(entree.PrelevementForfaitaireUnique));
        if (entree.PersonnesACharge < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(entree), entree.PersonnesACharge, "Le nombre de personnes à charge ne peut pas être négatif.");
        }

        if (!parametres.Applicable)
        {
            // Millésime sans CDHR (revenus 2024) : aucune contribution, aucun calcul des éléments A et B.
            var source = parametres.SourceSansObjet!;
            var traceSansObjet = new List<LigneTrace>
            {
                new("Contribution différentielle sur les hauts revenus non applicable pour ce millésime : aucune CDHR", entree.Revenu, 0m, 0m, source.Reference),
            };
            return new ResultatCdhr(false, 0m, false, 0m, 0m, 0m, 0m, traceSansObjet);
        }

        var commune = entree.ImpositionCommune;
        var revenu = entree.Revenu;
        var seuil = commune ? parametres.SeuilImpositionCommune : parametres.SeuilPersonneSeule;
        var trace = new List<LigneTrace>();
        if (revenu <= seuil.Valeur)
        {
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"Revenu ne dépasse pas {seuil.Valeur:0.##} € : CDHR non applicable"),
                revenu, 0m, 0m, seuil.Source.Reference));
            // Hors champ : la contribution est nulle, mais le simulateur officiel affiche B (IMPCDHR) et 20 % × R (COTTAUX, tronqué à l'euro à l'affichage) ;
            // le moteur les expose à titre informatif, sans effet sur Applicable, A ni la contribution (campagne J8, D8 : cas B33).
            var impotMinimumHorsChamp = parametres.TauxMinimal.Valeur * revenu;
            trace.Add(new LigneTrace("Impôt minimum hors champ, informatif (taux minimal × revenu)", revenu, parametres.TauxMinimal.Valeur, impotMinimumHorsChamp, parametres.TauxMinimal.Source.Reference));
            var bHorsChamp = ComposerB(entree, parametres, commune, trace);
            return new ResultatCdhr(false, impotMinimumHorsChamp, false, 0m, bHorsChamp, 0m, 0m, trace);
        }

        var impotMinimum = parametres.TauxMinimal.Valeur * revenu;
        trace.Add(new LigneTrace("Impôt minimum (taux minimal × revenu)", revenu, parametres.TauxMinimal.Valeur, impotMinimum, parametres.TauxMinimal.Source.Reference));

        var plafond = commune ? parametres.PlafondDecoteImpositionCommune : parametres.PlafondDecotePersonneSeule;
        var decoteApplicable = revenu <= plafond.Valeur;
        var a = impotMinimum;
        if (decoteApplicable)
        {
            var decote = parametres.CoefficientDecote.Valeur * (revenu - seuil.Valeur);
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"Décote CDHR : {parametres.CoefficientDecote.Valeur:0.###} × (revenu − {seuil.Valeur:0.##} €), revenu ≤ {plafond.Valeur:0.##} €"),
                revenu - seuil.Valeur, parametres.CoefficientDecote.Valeur, decote, parametres.CoefficientDecote.Source.Reference));
            a = Math.Min(impotMinimum, decote);
        }
        else
        {
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"Pas de décote CDHR : revenu supérieur à {plafond.Valeur:0.##} €"),
                revenu, 0m, 0m, plafond.Source.Reference));
        }

        trace.Add(new LigneTrace("A : impôt minimum après décote CDHR, avant arrondi", impotMinimum, 0m, a, parametres.CoefficientDecote.Source.Reference));

        // J5 (simulateur officiel, cas V41b) : A est arrondi à l'euro AVANT la différence A − B, B étant composé de montants entiers.
        var arrondiA = Bareme.ArrondirImpot(a, parametres.Arrondi);
        a = arrondiA.Montant;
        trace.Add(arrondiA.Ligne with { Libelle = "A : " + arrondiA.Ligne.Libelle + " avant la différence A − B", Reference = Montants.ReferenceArrondi("V41a, V41b") });

        var b = ComposerB(entree, parametres, commune, trace);

        var contribution = Math.Max(0m, a - b);
        trace.Add(new LigneTrace("Contribution avant arrondi : max(0 ; A − B)", a, 0m, contribution, parametres.TauxMinimal.Source.Reference));
        var arrondi = Bareme.ArrondirImpot(contribution, parametres.Arrondi);
        trace.Add(arrondi.Ligne with { Libelle = "CDHR : " + arrondi.Ligne.Libelle + " (inférence de l'art. 1657, 1, non sourcée explicitement)" });
        return new ResultatCdhr(true, impotMinimum, decoteApplicable, a, b, contribution, arrondi.Montant, trace);
    }

    /// <summary>
    /// B : IR retraité (fourni, excédent du plafonnement global compris : D8) + CEHR retraitée + prélèvements libératoires + PFU + majorations ;
    /// ajoute les lignes de trace correspondantes.
    /// </summary>
    private static decimal ComposerB(EntreeCdhr entree, ParametresCdhr parametres, bool commune, List<LigneTrace> trace)
    {
        var b = entree.ImpotRetraite + entree.CehrRetraitee + entree.PrelevementsLiberatoires + entree.PrelevementForfaitaireUnique;
        trace.Add(new LigneTrace("B : impôt sur le revenu retraité (fourni)", entree.ImpotRetraite, 0m, entree.ImpotRetraite, ReferenceElementsB));
        trace.Add(new LigneTrace("B : CEHR retraitée, sans lissage (fournie)", entree.CehrRetraitee, 0m, entree.CehrRetraitee, ReferenceElementsB));
        trace.Add(new LigneTrace("B : prélèvements libératoires (fournis)", entree.PrelevementsLiberatoires, 0m, entree.PrelevementsLiberatoires, ReferenceElementsB));
        trace.Add(new LigneTrace("B : prélèvement forfaitaire unique, arrondi (fourni)", entree.PrelevementForfaitaireUnique, 0m, entree.PrelevementForfaitaireUnique, ReferenceElementsB));
        var majorationCharges = entree.PersonnesACharge * parametres.MajorationPersonneACharge.Valeur;
        b += majorationCharges;
        trace.Add(new LigneTrace(
            "B : majoration pour personnes à charge", entree.PersonnesACharge, parametres.MajorationPersonneACharge.Valeur, majorationCharges,
            parametres.MajorationPersonneACharge.Source.Reference));
        if (commune)
        {
            b += parametres.MajorationImpositionCommune.Valeur;
            trace.Add(new LigneTrace(
                "B : majoration pour imposition commune", 1m, 0m, parametres.MajorationImpositionCommune.Valeur, parametres.MajorationImpositionCommune.Source.Reference));
        }

        trace.Add(new LigneTrace("B : total", b, 0m, b, ReferenceElementsB));
        return b;
    }

    private static void Positif(decimal valeur, string nom)
    {
        if (valeur < 0m)
        {
            throw new ArgumentOutOfRangeException(nom, valeur, "Le montant ne peut pas être négatif.");
        }
    }
}
