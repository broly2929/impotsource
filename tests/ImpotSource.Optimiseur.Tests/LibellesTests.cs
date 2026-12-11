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

    // La comparaison du rattachement (J51 passe B) : libellés des options, synthèse (égalité comprise), motifs et liste « non pris en compte » sans verbe de conseil.
    // La mention légale (« sans valeur de conseil ») est reprise à l'identique de SPEC § 1 et reste hors balayage, comme pour les variantes.
    [Fact]
    public void Les_textes_de_la_comparaison_du_rattachement_ne_contiennent_aucun_mot_de_conseil()
    {
        var parents = new Foyer(
            new SituationFoyer(SituationFamiliale.Marie), new RevenusPersonne(Salaires: 40_000m), new RevenusPersonne(Salaires: 30_000m),
            reductionsCredits: new ReductionsCreditsFoyer(Case0DA: 1975, Case0DB: 1977));
        var enfant = new EnfantRattache(SituationRattache.CelibataireSansEnfant, 2004, revenus: new RevenusPersonne(Salaires: 8_000m));
        var egalite = new Foyer(
            new SituationFoyer(SituationFamiliale.Marie), new RevenusPersonne(Salaires: 10_000m), new RevenusPersonne(Salaires: 5_000m),
            reductionsCredits: new ReductionsCreditsFoyer(Case0DA: 1975, Case0DB: 1977));
        var resultats = new[]
        {
            ComparaisonRattachement.Comparer(new EntreeComparaisonRattachement(parents, enfant, 6_855m, hypotheseForfaitHebergement: true), Outils.Params),
            ComparaisonRattachement.Comparer(new EntreeComparaisonRattachement(parents, enfant with { }, null), Outils.Params),
            ComparaisonRattachement.Comparer(new EntreeComparaisonRattachement(egalite, enfant, 3_000m), Outils.Params),
            ComparaisonRattachement.Comparer(
                new EntreeComparaisonRattachement(parents, new EnfantRattache(SituationRattache.CelibataireSansEnfant, 2003), 6_855m), Outils.Params),
        };
        var textes = resultats
            .SelectMany(r => r.Options.Select(o => o.Libelle).Concat(r.Options.Select(o => o.Motif ?? string.Empty)).Concat(r.Options.Select(o => o.Code)).Append(r.Synthese).Concat(r.NonPrisEnCompte))
            .ToList();
        Assert.True(textes.Count > 40);
        Assert.Contains(textes, t => t.Contains("égalité", StringComparison.Ordinal));
        Assert.Contains(textes, t => t.Contains("hypothèse : forfait d'hébergement", StringComparison.Ordinal));
        Assert.Contains(textes, t => t.Contains("né en 2003", StringComparison.Ordinal));
        Assert.All(textes, t => Assert.Empty(Trouves(t)));
    }
}
