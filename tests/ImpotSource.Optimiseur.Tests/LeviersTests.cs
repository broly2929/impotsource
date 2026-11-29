using ImpotSource.Core;
using ImpotSource.Optimiseur;

namespace ImpotSource.Optimiseur.Tests;

public class LeviersTests
{
    // Levier 1 : frais réels ou déduction forfaitaire de 10 %, par déclarant.

    [Fact]
    public void Frais_reels_superieurs_au_forfait_changent_le_resultat()
    {
        // 1AJ 40 000 : déduction de 10 % = 4 000 ; frais réels 6 000.
        var r = Outils.Optimiser(Outils.Celibataire(40_000m), new AlternativesSaisies(FraisReelsDeclarant1: 6_000m));
        Assert.Equal(new[] { "FR1:reels", "FR1:forfait" }, r.Variantes.Select(v => v.Identifiant));
        var reels = Outils.Variante(r, "FR1:reels");
        Assert.Equal(6_000m, reels.Foyer!.Declarant1.FraisReels);
        Assert.True(reels.Ecart < 0m);
        Assert.Equal(0m, Outils.Variante(r, "FR1:forfait").Ecart);
        Assert.True(Outils.Variante(r, "FR1:forfait").EstSituationSaisie);
        Assert.Null(Outils.Variante(r, "FR1:forfait").Foyer!.Declarant1.FraisReels);
    }

    [Fact]
    public void Frais_reels_inferieurs_au_forfait_ne_changent_rien()
    {
        var r = Outils.Optimiser(Outils.Celibataire(40_000m), new AlternativesSaisies(FraisReelsDeclarant1: 3_000m));
        Assert.Equal(2, r.Variantes.Count);
        Assert.All(r.Variantes, v => Assert.Equal(0m, v.Ecart));
        Assert.Equal(r.Variantes[0].TotalPaye, r.Variantes[1].TotalPaye);
    }

    [Fact]
    public void Les_frais_reels_du_foyer_saisi_sont_la_situation_saisie_et_le_forfait_la_variante()
    {
        var r = Outils.Optimiser(Outils.Celibataire(40_000m, fraisReels: 6_000m));
        Assert.True(Outils.Variante(r, "FR1:reels").EstSituationSaisie);
        Assert.Equal(0m, Outils.Variante(r, "FR1:reels").Ecart);
        Assert.True(Outils.Variante(r, "FR1:forfait").Ecart > 0m);
    }

    [Fact]
    public void Les_frais_reels_du_foyer_priment_sur_ceux_des_alternatives()
    {
        var r = Outils.Optimiser(Outils.Celibataire(40_000m, fraisReels: 6_000m), new AlternativesSaisies(FraisReelsDeclarant1: 9_000m));
        Assert.Equal(6_000m, Outils.Variante(r, "FR1:reels").Foyer!.Declarant1.FraisReels);
    }

    [Fact]
    public void Le_declarant_2_a_son_propre_levier_de_frais_reels()
    {
        var r = Outils.Optimiser(Outils.EnCouple(40_000m, 30_000m), new AlternativesSaisies(FraisReelsDeclarant1: 6_000m, FraisReelsDeclarant2: 5_000m));
        Assert.Equal(4, r.Variantes.Count);
        Assert.Equal(
            new[] { "FR1:forfait|FR2:forfait", "FR1:forfait|FR2:reels", "FR1:reels|FR2:forfait", "FR1:reels|FR2:reels" }.Order(StringComparer.Ordinal),
            r.Variantes.Select(v => v.Identifiant).Order(StringComparer.Ordinal));
        Assert.Equal(5_000m, Outils.Variante(r, "FR1:forfait|FR2:reels").Foyer!.Declarant2!.FraisReels);
        Assert.Null(Outils.Variante(r, "FR1:forfait|FR2:reels").Foyer!.Declarant1.FraisReels);
    }

    [Fact]
    public void Les_frais_reels_du_declarant_2_sont_ignores_hors_couple()
    {
        var r = Outils.Optimiser(Outils.Celibataire(40_000m), new AlternativesSaisies(FraisReelsDeclarant2: 5_000m));
        Assert.Single(r.Variantes);
    }

    // Levier 2 : option pour le barème (2OP) ou PFU.

    [Fact]
    public void L_option_2OP_change_le_resultat_avec_des_revenus_de_capitaux()
    {
        var foyer = Outils.Celibataire(40_000m, capitaux: new RevenusCapitaux(Case2DC: 20_000m));
        var r = Outils.Optimiser(foyer);
        Assert.Equal(new HashSet<string> { "2OP:non", "2OP:oui" }, r.Variantes.Select(v => v.Identifiant).ToHashSet());
        Assert.True(Outils.Variante(r, "2OP:non").EstSituationSaisie);
        Assert.False(Outils.Variante(r, "2OP:non").Foyer!.Capitaux.OptionBareme);
        Assert.True(Outils.Variante(r, "2OP:oui").Foyer!.Capitaux.OptionBareme);
        Assert.NotEqual(0m, Outils.Variante(r, "2OP:oui").Ecart);
    }

    [Fact]
    public void Sans_revenu_de_capitaux_le_levier_2OP_ne_s_applique_pas()
    {
        var r = Outils.Optimiser(Outils.Celibataire(40_000m));
        Assert.DoesNotContain(r.Variantes, v => v.Identifiant.Contains("2OP", StringComparison.Ordinal));
    }

    [Fact]
    public void Les_plus_values_ouvrent_le_levier_2OP_et_3SG_sans_option_est_refuse_par_le_moteur()
    {
        // 3SG exige 2OP (cas V27-refus) : la variante « 2OP:non » est refusée à la construction du foyer.
        var foyer = Outils.Celibataire(40_000m, capitaux: new RevenusCapitaux(OptionBareme: true), plusValues: new PlusValuesMobilieres(Case3VG: 10_000m, Case3SG: 5_000m));
        var r = Outils.Optimiser(foyer);
        var refusee = Outils.Variante(r, "2OP:non");
        Assert.False(refusee.Calculable);
        Assert.Null(refusee.Foyer);
        Assert.Contains("3SG", refusee.MessageRefus, StringComparison.Ordinal);
        Assert.Equal(0m, refusee.TotalPaye);
        Assert.Empty(refusee.Trace);
        Assert.True(Outils.Variante(r, "2OP:oui").Calculable);
        Assert.Equal("2OP:oui", r.Variantes[0].Identifiant);
        Assert.Equal("2OP:non", r.Variantes[^1].Identifiant);
    }

    // Levier 3 : micro-foncier ou régime réel.

    [Fact]
    public void Micro_foncier_et_reel_equivalents_ne_changent_rien()
    {
        // Micro 10 000 : revenu foncier net 7 000 (abattement de 30 %) ; réel 4BA 7 000 : même revenu net.
        var foyer = Outils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m));
        var r = Outils.Optimiser(foyer, new AlternativesSaisies(ResultatReelFoncier: new ResultatReel2044(Case4BA: 7_000m)));
        Assert.Equal(2, r.Variantes.Count);
        Assert.All(r.Variantes, v => Assert.Equal(0m, v.Ecart));
        // Égalité de total : départage par identifiant, ordre ordinal.
        Assert.Equal(new[] { "FONC:micro", "FONC:reel" }, r.Variantes.Select(v => v.Identifiant));
        Assert.True(Outils.Variante(r, "FONC:micro").EstSituationSaisie);
        Assert.Equal(7_000m, Outils.Variante(r, "FONC:reel").Foyer!.Fonciers.Case4BA);
        Assert.Equal(0m, Outils.Variante(r, "FONC:reel").Foyer!.Fonciers.Case4BE);
    }

    [Fact]
    public void Un_regime_reel_plus_favorable_change_le_resultat()
    {
        var foyer = Outils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m));
        var r = Outils.Optimiser(foyer, new AlternativesSaisies(ResultatReelFoncier: new ResultatReel2044(Case4BA: 2_000m)));
        Assert.True(Outils.Variante(r, "FONC:reel").Ecart < 0m);
        Assert.Equal("FONC:reel", r.Variantes[0].Identifiant);
    }

    [Fact]
    public void Le_foyer_saisi_au_reel_est_compare_au_micro_fourni()
    {
        var foyer = Outils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BA: 2_000m));
        var r = Outils.Optimiser(foyer, new AlternativesSaisies(RecettesMicroFoncier: 10_000m));
        Assert.True(Outils.Variante(r, "FONC:reel").EstSituationSaisie);
        Assert.Equal(10_000m, Outils.Variante(r, "FONC:micro").Foyer!.Fonciers.Case4BE);
        Assert.Equal(0m, Outils.Variante(r, "FONC:micro").Foyer!.Fonciers.Case4BA);
        Assert.True(Outils.Variante(r, "FONC:micro").Ecart > 0m);
    }

    [Fact]
    public void Une_seule_saisie_fonciere_ne_cree_pas_de_levier()
    {
        Assert.Single(Outils.Optimiser(Outils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m))).Variantes);
        Assert.Single(Outils.Optimiser(Outils.Celibataire(40_000m), new AlternativesSaisies(RecettesMicroFoncier: 10_000m)).Variantes);
        Assert.Single(Outils.Optimiser(Outils.Celibataire(40_000m), new AlternativesSaisies(ResultatReelFoncier: new ResultatReel2044(Case4BA: 2_000m))).Variantes);
        // Sans aucun revenu foncier dans le foyer saisi, aucune des deux options n'est la situation saisie : pas de levier.
        Assert.Single(
            Outils.Optimiser(
                Outils.Celibataire(40_000m), new AlternativesSaisies(RecettesMicroFoncier: 10_000m, ResultatReelFoncier: new ResultatReel2044(Case4BA: 2_000m))).Variantes);
    }

    [Fact]
    public void Un_micro_foncier_au_dela_du_plafond_est_refuse_par_le_moteur_au_calcul()
    {
        var foyer = Outils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BA: 3_000m));
        var r = Outils.Optimiser(foyer, new AlternativesSaisies(RecettesMicroFoncier: 16_000m));
        var refusee = Outils.Variante(r, "FONC:micro");
        Assert.False(refusee.Calculable);
        Assert.NotNull(refusee.Foyer);
        Assert.Contains("4BE", refusee.MessageRefus, StringComparison.Ordinal);
        Assert.Equal("FONC:micro", r.Variantes[^1].Identifiant);
    }

    [Fact]
    public void Un_foyer_micro_avec_4BD_garde_le_micro_pour_situation_saisie_et_prend_le_reel_des_alternatives()
    {
        // 4BD seul n'indique pas le régime réel : il est admis avec 4BE.
        var foyer = Outils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m, Case4BD: 500m));
        var r = Outils.Optimiser(foyer, new AlternativesSaisies(ResultatReelFoncier: new ResultatReel2044(Case4BA: 2_000m)));
        Assert.Equal(2, r.Variantes.Count);
        Assert.True(Outils.Variante(r, "FONC:micro").EstSituationSaisie);
        Assert.Equal(500m, Outils.Variante(r, "FONC:micro").Foyer!.Fonciers.Case4BD);
        var reel = Outils.Variante(r, "FONC:reel").Foyer!.Fonciers;
        Assert.Equal((0m, 2_000m, 0m), (reel.Case4BE, reel.Case4BA, reel.Case4BD));
    }

    [Fact]
    public void Un_foyer_au_reel_avec_4BD_est_compare_au_micro_fourni_sans_4BD()
    {
        var foyer = Outils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BA: 2_000m, Case4BD: 500m));
        var r = Outils.Optimiser(foyer, new AlternativesSaisies(RecettesMicroFoncier: 10_000m));
        Assert.True(Outils.Variante(r, "FONC:reel").EstSituationSaisie);
        Assert.Equal(500m, Outils.Variante(r, "FONC:reel").Foyer!.Fonciers.Case4BD);
        var micro = Outils.Variante(r, "FONC:micro").Foyer!.Fonciers;
        Assert.Equal((10_000m, 0m, 0m), (micro.Case4BE, micro.Case4BA, micro.Case4BD));
    }

    // Produit cartésien, classement, cohérence, déterminisme.

    private static ResultatOptimisation Complet() => Outils.Optimiser(
        Outils.EnCouple(
            40_000m, 30_000m, capitaux: new RevenusCapitaux(Case2DC: 15_000m), fonciers: new RevenusFonciers(Case4BE: 10_000m)),
        new AlternativesSaisies(
            FraisReelsDeclarant1: 6_000m, FraisReelsDeclarant2: 2_000m, ResultatReelFoncier: new ResultatReel2044(Case4BA: 2_000m)));

    [Fact]
    public void Le_produit_cartesien_donne_seize_variantes_a_identifiants_stables_uniques()
    {
        var r = Complet();
        Assert.Equal(16, r.Variantes.Count);
        Assert.Equal(16, r.Variantes.Select(v => v.Identifiant).Distinct(StringComparer.Ordinal).Count());
        var combine = Outils.Variante(r, "FR1:reels|FR2:forfait|2OP:oui|FONC:micro");
        Assert.True(combine.Foyer!.Capitaux.OptionBareme);
        Assert.Equal(6_000m, combine.Foyer.Declarant1.FraisReels);
        Assert.Null(combine.Foyer.Declarant2!.FraisReels);
        Assert.Equal(10_000m, combine.Foyer.Fonciers.Case4BE);
        Assert.Equal("FR1:forfait|FR2:forfait|2OP:non|FONC:micro", r.Variantes.Single(v => v.EstSituationSaisie).Identifiant);
        Assert.Same(r.SituationSaisie, r.Variantes.Single(v => v.EstSituationSaisie));
    }

    [Fact]
    public void Le_classement_est_croissant_par_total_puis_par_identifiant_ordinal()
    {
        var r = Complet();
        for (var i = 1; i < r.Variantes.Count; i++)
        {
            var a = r.Variantes[i - 1];
            var b = r.Variantes[i];
            Assert.True(
                a.TotalPaye < b.TotalPaye || (a.TotalPaye == b.TotalPaye && string.CompareOrdinal(a.Identifiant, b.Identifiant) < 0), $"{a.Identifiant} avant {b.Identifiant}");
        }

        Assert.Contains(Enumerable.Range(1, r.Variantes.Count - 1), i => r.Variantes[i - 1].TotalPaye == r.Variantes[i].TotalPaye);
    }

    [Fact]
    public void L_ecart_est_le_total_de_la_variante_moins_le_total_de_la_situation_saisie()
    {
        var r = Complet();
        Assert.All(r.Variantes, v => Assert.Equal(v.TotalPaye - r.SituationSaisie.TotalPaye, v.Ecart));
    }

    [Fact]
    public void Chaque_variante_recalculee_isolement_donne_les_memes_montants_et_la_meme_trace()
    {
        var r = Complet();
        foreach (var v in r.Variantes)
        {
            var moteur = ImpotFoyer.Calculer(v.Foyer!, Outils.Params);
            var regularisation = moteur.PrelevementSource!.Regularisation;
            Assert.Equal(moteur.ImpotNet, v.ImpotNet);
            Assert.Equal(regularisation.PrelevementsSociauxDus, v.PrelevementsSociauxDus);
            Assert.Equal(regularisation.ImpotDu + regularisation.PrelevementsSociauxDus, v.TotalPaye);
            Assert.Equal(moteur.RfrRetenu, v.Rfr);
            Assert.Equal(moteur.PrelevementSource.TauxFoyer.Taux, v.TauxPasFoyer);
            Assert.True(Outils.TraceMoteur(moteur).SequenceEqual(v.Trace), v.Identifiant);
            Assert.NotEmpty(v.Trace);
        }
    }

    [Fact]
    public void Deux_appels_sur_la_meme_entree_donnent_le_meme_resultat()
    {
        var a = Complet();
        var b = Complet();
        Assert.Equal(a.Variantes.Select(v => v.Identifiant), b.Variantes.Select(v => v.Identifiant));
        Assert.Equal(a.Variantes.Select(v => (v.ImpotNet, v.PrelevementsSociauxDus, v.TotalPaye, v.Rfr, v.TauxPasFoyer, v.Ecart)), b.Variantes.Select(v => (v.ImpotNet, v.PrelevementsSociauxDus, v.TotalPaye, v.Rfr, v.TauxPasFoyer, v.Ecart)));
        for (var i = 0; i < a.Variantes.Count; i++)
        {
            Assert.True(a.Variantes[i].Trace.SequenceEqual(b.Variantes[i].Trace));
        }
    }
}
