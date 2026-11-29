using ImpotSource.Core;
using ImpotSource.Optimiseur;

namespace ImpotSource.Optimiseur.Tests;

/// <summary>Libellés neutres : aucun verbe ni adjectif de conseil dans ce que produit l'optimiseur (variantes, effets marginaux).</summary>
public class LibellesTests
{
    private static readonly string[] MotsInterdits =
    {
        "choisi", "optez", "opter", "recommand", "meilleur", "conseil", "économis", "economis", "privilégi", "privilegi", "avantag", "gagn", "profit",
        "intéressant", "interessant", "devez", "devriez", "il faut", "mieux", "optimal", "idéal", "ideal", "préférable", "preferable", "bénéfic", "benefic",
        "épargnez", "epargnez", "faites", "pensez", "nous vous",
    };

    private static IEnumerable<string> Trouves(string texte) =>
        MotsInterdits.Where(m => texte.Contains(m, StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<string> Libelles(ResultatOptimisation r)
    {
        foreach (var v in r.Variantes)
        {
            yield return v.Identifiant;
            yield return v.Description;
        }

        foreach (var e in r.EffetsMarginaux)
        {
            yield return e.Levier;
            yield return e.Description;
            foreach (var p in e.Points)
            {
                yield return p.Variante.Identifiant;
                yield return p.Variante.Description;
            }
        }
    }

    [Fact]
    public void Le_balayage_detecte_un_mot_de_conseil()
    {
        Assert.Contains("optez", Trouves("Optez pour les frais réels"));
        Assert.Contains("meilleur", Trouves("la meilleure variante"));
        Assert.Contains("économis", Trouves("Économisez 300 €"));
        Assert.Empty(Trouves("variante : déduction forfaitaire de 10 % ; écart de -300 €"));
    }

    [Fact]
    public void Les_libelles_et_descriptions_produits_ne_contiennent_aucun_mot_de_conseil()
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(0m, 6_000m), PerDeclarant2: new VersementsPer(0m, 4_000m));
        var foyer = Outils.EnCouple(
            40_000m, 30_000m, capitaux: new RevenusCapitaux(Case2DC: 15_000m), fonciers: new RevenusFonciers(Case4BE: 10_000m), charges: charges);
        var r = Outils.Optimiser(
            foyer, new AlternativesSaisies(FraisReelsDeclarant1: 6_000m, FraisReelsDeclarant2: 2_000m, ResultatReelFoncier: new ResultatReel2044(Case4BA: 2_000m)));
        var libelles = Libelles(r).ToList();
        Assert.True(libelles.Count > 40);
        Assert.All(libelles, l => Assert.Empty(Trouves(l)));
    }

    // Aucun paramètre fiscal (taux, seuil, plafond) n'est écrit en dur dans un libellé produit : seuls figurent des montants repris de la saisie.
    [Fact]
    public void Aucun_libelle_ne_contient_de_taux_ni_de_montant_fiscal_ecrit_en_dur()
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(0m, 6_000m), PerDeclarant2: new VersementsPer(0m, 4_000m));
        var foyer = Outils.EnCouple(
            40_000m, 30_000m, capitaux: new RevenusCapitaux(Case2DC: 15_000m), fonciers: new RevenusFonciers(Case4BE: 10_000m), charges: charges);
        var r = Outils.Optimiser(
            foyer, new AlternativesSaisies(FraisReelsDeclarant1: 6_000m, FraisReelsDeclarant2: 2_000m, ResultatReelFoncier: new ResultatReel2044(Case4BA: 2_000m)));
        var descriptions = Libelles(r).Where(l => !l.StartsWith("marginal:", StringComparison.Ordinal)).ToList();
        Assert.Contains(descriptions, l => l.Contains("forfaitaire", StringComparison.Ordinal));
        // Aucun taux (« % »), seuil de mise en recouvrement ni plafond de micro-foncier ou de déficit.
        string[] interdits = { "%", "61", "15000", "15 000", "21400", "21 400" };
        Assert.All(descriptions, l => Assert.DoesNotContain(interdits, v => l.Contains(v, StringComparison.Ordinal)));
    }
}
