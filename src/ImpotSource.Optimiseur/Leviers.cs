using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Optimiseur;

/// <summary>Parties du foyer que les leviers du classement modifient ; le reste du foyer saisi est repris à l'identique.</summary>
internal sealed record Composants(RevenusPersonne Declarant1, RevenusPersonne? Declarant2, RevenusCapitaux Capitaux, RevenusFonciers Fonciers)
{
    internal static Composants De(Foyer foyer) => new(foyer.Declarant1, foyer.Declarant2, foyer.Capitaux, foyer.Fonciers);

    /// <summary>Reconstruit un foyer (validé par le constructeur de <see cref="Foyer"/>) à partir du foyer saisi et de ces parties.</summary>
    internal Foyer VersFoyer(Foyer saisi) => new(
        saisi.Situation, Declarant1, Declarant2, saisi.PersonnesACharge, saisi.Charges, Capitaux, saisi.PlusValues, Fonciers, saisi.ReductionsCredits, saisi.PrelevementSource,
        enfantsRattaches: saisi.EnfantsRattaches);
}

/// <summary>Un choix possible d'un levier : code de l'identifiant, libellé neutre, transformation des parties du foyer.</summary>
internal sealed record Choix(string Code, string Libelle, Func<Composants, Composants> Appliquer);

/// <summary>Levier du classement (D24) : ses choix, dans l'ordre de génération, et l'indice du choix qui reproduit la situation saisie.</summary>
internal sealed record Levier(string Code, IReadOnlyList<Choix> Choix, int IndiceSaisie);

/// <summary>Détermination des leviers applicables à une entrée : frais réels, option 2OP, micro-foncier ou réel. Aucune règle fiscale, seulement la présence des données.</summary>
internal static class Leviers
{
    internal static IReadOnlyList<Levier> Determiner(EntreeOptimisation entree)
    {
        var saisi = entree.Saisi;
        var alt = entree.Alternatives;
        var leviers = new List<Levier>();
        AjouterFraisReels(leviers, "FR1", "déclarant 1", saisi.Declarant1, alt.FraisReelsDeclarant1, c => c.Declarant1, (c, d) => c with { Declarant1 = d });
        if (saisi.Declarant2 is { } declarant2)
        {
            AjouterFraisReels(
                leviers, "FR2", "déclarant 2", declarant2, alt.FraisReelsDeclarant2, c => c.Declarant2!, (c, d) => c with { Declarant2 = d });
        }

        AjouterOption2Op(leviers, saisi);
        AjouterFoncier(leviers, saisi, alt);
        return leviers;
    }

    private static void AjouterFraisReels(
        List<Levier> leviers, string code, string nom, RevenusPersonne personne, decimal? alternative, Func<Composants, RevenusPersonne> lire,
        Func<Composants, RevenusPersonne, Composants> ecrire)
    {
        var montant = personne.FraisReels ?? alternative;
        if (montant is null)
        {
            return;
        }

        var reels = new Choix(
            "reels", $"{nom} : frais réels ({Euros(montant.Value)})", c => ecrire(c, lire(c) with { FraisReels = montant }));
        var forfait = new Choix("forfait", $"{nom} : déduction forfaitaire", c => ecrire(c, lire(c) with { FraisReels = null }));
        leviers.Add(new Levier(code, new[] { reels, forfait }, personne.FraisReels is null ? 1 : 0));
    }

    private static void AjouterOption2Op(List<Levier> leviers, Foyer saisi)
    {
        var k = saisi.Capitaux;
        var revenus = k.Case2DC + k.Case2FU + k.Case2TS + k.Case2TR + k.Case2CG + k.Case2BH + k.Case2DF + saisi.PlusValues.Case3VG;
        if (revenus <= 0m)
        {
            return;
        }

        var oui = new Choix("oui", "revenus de capitaux : imposition au barème (option 2OP)", c => c with { Capitaux = c.Capitaux with { OptionBareme = true } });
        var non = new Choix("non", "revenus de capitaux : prélèvement forfaitaire unique (PFU)", c => c with { Capitaux = c.Capitaux with { OptionBareme = false } });
        leviers.Add(new Levier("2OP", new[] { oui, non }, k.OptionBareme ? 0 : 1));
    }

    private static void AjouterFoncier(List<Levier> leviers, Foyer saisi, AlternativesSaisies alt)
    {
        var f = saisi.Fonciers;
        var microSaisi = f.Case4BE > 0m;
        // 4BD seul n'indique pas le régime réel : le moteur l'admet avec 4BE (sans effet en micro-foncier).
        var reelSaisi = f.Case4BA > 0m || f.Case4BB > 0m || f.Case4BC > 0m;
        if (!microSaisi && !reelSaisi)
        {
            return;
        }

        var recettes = microSaisi ? f.Case4BE : alt.RecettesMicroFoncier ?? 0m;
        var reel = reelSaisi ? new ResultatReel2044(f.Case4BA, f.Case4BB, f.Case4BC, f.Case4BD) : alt.ResultatReelFoncier;
        if (recettes <= 0m || reel is null)
        {
            return;
        }

        var micro = new Choix("micro", $"revenus fonciers : micro-foncier (recettes de {Euros(recettes)})", c => c with { Fonciers = new RevenusFonciers(Case4BE: recettes, Case4BD: microSaisi ? f.Case4BD : 0m) });
        var regimeReel = new Choix(
            "reel", "revenus fonciers : régime réel (résultat de la déclaration 2044)",
            c => c with { Fonciers = new RevenusFonciers(Case4BA: reel.Case4BA, Case4BB: reel.Case4BB, Case4BC: reel.Case4BC, Case4BD: reel.Case4BD) });
        leviers.Add(new Levier("FONC", new[] { micro, regimeReel }, microSaisi ? 0 : 1));
    }

    /// <summary>Produit cartésien dans l'ordre fixe : le premier levier varie le plus lentement, les choix dans leur ordre de déclaration. Une entrée sans levier donne la seule situation saisie.</summary>
    internal static IReadOnlyList<(string Identifiant, string Description, Func<Composants, Composants> Appliquer, bool EstSaisie)> Combiner(IReadOnlyList<Levier> leviers)
    {
        var resultat = new List<(string, string, Func<Composants, Composants>, bool)>();
        if (leviers.Count == 0)
        {
            resultat.Add((Optimiseur.IdentifiantSaisie, "situation saisie", c => c, true));
            return resultat;
        }

        var indices = new int[leviers.Count];
        while (true)
        {
            var choix = leviers.Select((l, i) => (Levier: l, Choix: l.Choix[indices[i]])).ToList();
            var identifiant = string.Join('|', choix.Select(x => x.Levier.Code + ":" + x.Choix.Code));
            var description = string.Join(" ; ", choix.Select(x => x.Choix.Libelle));
            var estSaisie = choix.All(x => x.Levier.Choix[x.Levier.IndiceSaisie] == x.Choix);
            var fonctions = choix.Select(x => x.Choix.Appliquer).ToList();
            resultat.Add((identifiant, description, c => fonctions.Aggregate(c, (acc, f) => f(acc)), estSaisie));

            var position = leviers.Count - 1;
            while (position >= 0 && ++indices[position] == leviers[position].Choix.Count)
            {
                indices[position] = 0;
                position--;
            }

            if (position < 0)
            {
                return resultat;
            }
        }
    }

    internal static string Euros(decimal montant) => montant.ToString("0", CultureInfo.InvariantCulture) + " €";
}
