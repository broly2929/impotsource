using ImpotSource.Core;
using ImpotSource.Optimiseur;

namespace ImpotSource.Optimiseur.Tests;

public class EffetsMarginauxTests
{
    private static readonly OptionsEffetMarginal Pas2000 = new(2_000m);

    /// <summary>Plafond des dons lu dans le moteur seul : max(0 ; Limite − Base66Brute) de la saisie, tronqué à l'euro.</summary>
    private static decimal PlafondMoteur(ReductionsCreditsFoyer cases, decimal salaires = 60_000m)
    {
        var dons = ImpotFoyer.Calculer(Outils.Celibataire(salaires, reductions: cases), Outils.Params).ReductionsCredits.Dons;
        return decimal.Floor(Math.Max(0m, dons.Limite - dons.Base66Brute));
    }

    private static decimal PlafondDons(decimal salaires, decimal dejaSaisi) => PlafondMoteur(new ReductionsCreditsFoyer(Case7UF: dejaSaisi), salaires);

    private static EffetMarginal Effet(ResultatOptimisation r, string levier) => r.EffetsMarginaux.Single(e => e.Levier == levier);

    // Dons (7UF) : plafond lu dans le moteur, max(0 ; Limite − Base66Brute) de la situation saisie.

    [Fact]
    public void Les_dons_sont_simules_jusqu_au_plafond_disponible_lu_dans_le_moteur_inclus()
    {
        var foyer = Outils.Celibataire(60_000m);
        var plafond = PlafondDons(60_000m, 0m);
        Assert.True(plafond > 10_000m && plafond < 12_000m, $"plafond {plafond}");

        var effet = Effet(Outils.Optimiser(foyer, options: Pas2000), "DONS");
        Assert.Equal(plafond, effet.PlafondDisponible);
        Assert.Equal(new[] { 2_000m, 4_000m, 6_000m, 8_000m, 10_000m, plafond }, effet.Points.Select(p => p.MontantSupplementaire));
        Assert.All(effet.Points, p => Assert.True(p.MontantSupplementaire <= plafond));
        Assert.Equal("marginal:DONS:+2000", effet.Points[0].Variante.Identifiant);
        Assert.Equal(2_000m, effet.Points[0].Variante.Foyer!.ReductionsCredits.Case7UF);
    }

    [Fact]
    public void Chaque_point_porte_la_meme_sortie_que_les_variantes_l_ecart_et_l_ecart_par_euro()
    {
        var foyer = Outils.Celibataire(60_000m);
        var r = Outils.Optimiser(foyer, options: Pas2000);
        var saisie = r.SituationSaisie;
        foreach (var p in Effet(r, "DONS").Points)
        {
            var moteur = ImpotFoyer.Calculer(p.Variante.Foyer!, Outils.Params);
            var regularisation = moteur.PrelevementSource!.Regularisation;
            Assert.True(p.Variante.Calculable);
            Assert.Equal(moteur.ImpotNet, p.Variante.ImpotNet);
            Assert.Equal(regularisation.ImpotDu + regularisation.PrelevementsSociauxDus, p.Variante.TotalPaye);
            Assert.Equal(p.Variante.TotalPaye - saisie.TotalPaye, p.Variante.Ecart);
            Assert.True(Outils.TraceMoteur(moteur).SequenceEqual(p.Variante.Trace));
            Assert.Equal(Math.Round(p.Variante.Ecart / p.MontantSupplementaire, 4, MidpointRounding.AwayFromZero), p.EcartParEuro);
            Assert.True(p.Variante.Ecart < 0m);
        }
    }

    [Fact]
    public void Un_don_deja_saisi_reduit_le_plafond_disponible()
    {
        var sans = Outils.Optimiser(Outils.Celibataire(60_000m), options: Pas2000);
        var avec = Outils.Optimiser(Outils.Celibataire(60_000m, reductions: new ReductionsCreditsFoyer(Case7UF: 3_000m)), options: Pas2000);
        Assert.Equal(PlafondDons(60_000m, 0m) - 3_000m, Effet(avec, "DONS").PlafondDisponible);
        Assert.Equal(PlafondDons(60_000m, 3_000m), Effet(avec, "DONS").PlafondDisponible);
        Assert.Equal(Effet(sans, "DONS").PlafondDisponible - 3_000m, Effet(avec, "DONS").PlafondDisponible);
        Assert.Equal(3_000m + 2_000m, Effet(avec, "DONS").Points[0].Variante.Foyer!.ReductionsCredits.Case7UF);
    }

    // Bloquant 1 : le plafond lu est exactement celui au-delà duquel le moteur ne retient plus rien (moteur seul).

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(3_000, 0, 0)]
    [InlineData(0, 1_500, 0)] // 7UD de 1 500 : excédent de 500 basculé à 66 % (V94)
    [InlineData(2_000, 1_500, 0)]
    [InlineData(0, 0, 2_000)] // reliquat 7XS
    [InlineData(1_000, 1_500, 2_000)]
    public void Au_plafond_lu_tout_est_retenu_et_un_euro_de_plus_est_reportable(int uf, int ud, int xs)
    {
        decimal Dons(decimal supplement) => ImpotFoyer.Calculer(
            Outils.Celibataire(60_000m, reductions: new ReductionsCreditsFoyer(Case7UD: ud, Case7UF: uf + supplement, Case7XS: xs)), Outils.Params).ReductionsCredits.Dons.ReportGenere;

        var plafond = PlafondMoteur(new ReductionsCreditsFoyer(Case7UD: ud, Case7UF: uf, Case7XS: xs));
        Assert.True(plafond > 0m);
        var auPlafond = ImpotFoyer.Calculer(
            Outils.Celibataire(60_000m, reductions: new ReductionsCreditsFoyer(Case7UD: ud, Case7UF: uf + plafond, Case7XS: xs)), Outils.Params).ReductionsCredits.Dons;
        Assert.Equal(auPlafond.Base66Brute, auPlafond.Base66Retenue);
        Assert.Equal(0m, Dons(plafond));
        Assert.Equal(1m, Dons(plafond + 1m));
    }

    [Fact]
    public void L_optimiseur_lit_le_meme_plafond_avec_un_excedent_7UD_et_un_reliquat_7XS()
    {
        var cases = new ReductionsCreditsFoyer(Case7UD: 1_500m, Case7UF: 1_000m, Case7XS: 2_000m);
        var effet = Effet(Outils.Optimiser(Outils.Celibataire(60_000m, reductions: cases), options: Pas2000), "DONS");
        Assert.Equal(PlafondMoteur(cases), effet.PlafondDisponible);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    public void Bornes_du_plafond_des_dons_un_point_en_dessous_aucun_effet_a_partir_du_plafond(int decalage, int points)
    {
        var plafond = PlafondDons(60_000m, 0m);
        var foyer = Outils.Celibataire(60_000m, reductions: new ReductionsCreditsFoyer(Case7UF: plafond + decalage));
        var effets = Outils.Optimiser(foyer).EffetsMarginaux.Where(e => e.Levier == "DONS").ToList();
        Assert.Equal(points, effets.Count);
        if (points == 1)
        {
            Assert.Equal(new[] { 1m }, effets[0].Points.Select(p => p.MontantSupplementaire));
            Assert.Equal(1m, effets[0].PlafondDisponible);
        }
    }

    // Bloquant 2 : bornes de la génération des points (API publique, PER).

    private static EffetMarginal EffetPer(decimal plafond, decimal pas)
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(0m, plafond));
        return Effet(Outils.Optimiser(Outils.Celibataire(60_000m, charges: charges), options: new OptionsEffetMarginal(pas)), "PER1");
    }

    private static decimal[] Montants(EffetMarginal e) => e.Points.Select(p => p.MontantSupplementaire).ToArray();

    [Fact]
    public void Plafond_multiple_exact_du_pas_sans_doublon_le_dernier_point_est_le_plafond()
    {
        var e = EffetPer(3_000m, 1_000m);
        Assert.Equal(new[] { 1_000m, 2_000m, 3_000m }, Montants(e));
        Assert.Equal(1_000m, e.PasEffectif);
    }

    [Fact]
    public void Plafond_inferieur_au_pas_un_seul_point_egal_au_plafond()
    {
        var e = EffetPer(300m, 500m);
        Assert.Equal(new[] { 300m }, Montants(e));
        Assert.Equal(500m, e.PasEffectif);
    }

    [Fact]
    public void Plafond_egal_au_pas_un_seul_point()
    {
        Assert.Equal(new[] { 500m }, Montants(EffetPer(500m, 500m)));
    }

    [Fact]
    public void Plafond_egal_a_20_fois_le_pas_donne_20_points_sans_relevement()
    {
        var e = EffetPer(10_000m, 500m);
        Assert.Equal(20, e.Points.Count);
        Assert.Equal(500m, e.PasEffectif);
        Assert.Equal(10_000m, e.Points[^1].MontantSupplementaire);
        Assert.Equal(Enumerable.Range(1, 20).Select(i => i * 500m), Montants(e));
    }

    [Fact]
    public void Plafond_egal_a_20_fois_le_pas_plus_1_releve_le_pas_au_quotient_arrondi_au_superieur()
    {
        var e = EffetPer(10_001m, 500m);
        Assert.Equal(501m, e.PasEffectif);
        Assert.Equal(20, e.Points.Count);
        Assert.Equal(10_001m, e.Points[^1].MontantSupplementaire);
        Assert.Equal(501m * 19m, e.Points[^2].MontantSupplementaire);
        Assert.Equal(Montants(e).Distinct().Count(), e.Points.Count);
    }

    [Fact]
    public void Un_pas_plus_grand_que_le_quotient_est_conserve_comme_pas_effectif()
    {
        Assert.Equal(2_000m, Effet(Outils.Optimiser(Outils.Celibataire(60_000m), options: Pas2000), "DONS").PasEffectif);
    }

    [Fact]
    public void L_ecart_par_euro_d_un_point_milieu_est_arrondi_a_4_decimales()
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(0m, 5_000m));
        var effet = Effet(Outils.Optimiser(Outils.Celibataire(60_000m, charges: charges), options: new OptionsEffetMarginal(1_234m)), "PER1");
        Assert.Equal(new[] { 1_234m, 2_468m, 3_702m, 4_936m, 5_000m }, Montants(effet));
        var milieu = effet.Points[1];
        var exact = milieu.Variante.Ecart / 2_468m;
        Assert.NotEqual(exact, milieu.EcartParEuro);
        Assert.Equal(Math.Round(exact, 4, MidpointRounding.AwayFromZero), milieu.EcartParEuro);
    }

    [Fact]
    public void Le_pas_par_defaut_est_de_500_et_au_plus_20_points_sont_produits()
    {
        Assert.Equal(500m, new OptionsEffetMarginal().Pas);
        var effet = Effet(Outils.Optimiser(Outils.Celibataire(60_000m)), "DONS");
        Assert.InRange(effet.Points.Count, 2, 20);
        Assert.Equal(effet.PlafondDisponible, effet.Points[^1].MontantSupplementaire);
        Assert.Equal(effet.Points.Select(p => p.MontantSupplementaire).Order(), effet.Points.Select(p => p.MontantSupplementaire));
    }

    [Fact]
    public void Un_pas_inferieur_au_plafond_sur_vingt_est_releve_pour_ne_pas_depasser_20_points()
    {
        var effet = Effet(Outils.Optimiser(Outils.Celibataire(60_000m), options: new OptionsEffetMarginal(100m)), "DONS");
        Assert.Equal(20, effet.Points.Count);
        Assert.Equal(effet.PlafondDisponible, effet.Points[^1].MontantSupplementaire);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    public void Un_pas_non_positif_est_refuse(int pas)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new OptionsEffetMarginal(pas));
    }

    // PER (6NS / 6NT) : plafond disponible = plafond de l'année + reliquats N-1 à N-3, moins les cotisations déjà saisies.

    [Fact]
    public void Le_PER_du_declarant_1_est_simule_jusqu_au_plafond_disponible_avec_reliquats()
    {
        var per = new VersementsPer(1_000m, 6_000m, NonUtilisesN1: 500m, NonUtilisesN2: 300m, NonUtilisesN3: 200m);
        var foyer = Outils.Celibataire(60_000m, charges: new ChargesDeductibles(PerDeclarant1: per));
        var effet = Effet(Outils.Optimiser(foyer, options: new OptionsEffetMarginal(2_500m)), "PER1");
        Assert.Equal(7_000m - 1_000m, effet.PlafondDisponible);
        Assert.Equal(new[] { 2_500m, 5_000m, 6_000m }, effet.Points.Select(p => p.MontantSupplementaire));
        Assert.Equal("marginal:PER1:+2500", effet.Points[0].Variante.Identifiant);
        Assert.Equal(3_500m, effet.Points[0].Variante.Foyer!.Charges!.PerDeclarant1!.Cotisations);
        Assert.Equal(6_000m, effet.Points[0].Variante.Foyer!.Charges!.PerDeclarant1!.PlafondAnnee);
        Assert.All(effet.Points, p => Assert.True(p.Variante.Ecart < 0m));
        // Au plafond, un euro de plus n'apporterait rien : le dernier point est le dernier à produire un écart.
        Assert.True(effet.Points[^1].Variante.Ecart <= effet.Points[^2].Variante.Ecart);
    }

    [Fact]
    public void Le_PER_du_declarant_2_a_son_propre_plafond()
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(0m, 5_000m), PerDeclarant2: new VersementsPer(800m, 3_000m));
        var r = Outils.Optimiser(Outils.EnCouple(50_000m, 40_000m, charges: charges), options: new OptionsEffetMarginal(1_000m));
        Assert.Equal(5_000m, Effet(r, "PER1").PlafondDisponible);
        Assert.Equal(2_200m, Effet(r, "PER2").PlafondDisponible);
        Assert.Equal(new[] { 1_000m, 2_000m, 2_200m }, Effet(r, "PER2").Points.Select(p => p.MontantSupplementaire));
        Assert.Equal("marginal:PER2:+1000", Effet(r, "PER2").Points[0].Variante.Identifiant);
        Assert.Equal(1_800m, Effet(r, "PER2").Points[0].Variante.Foyer!.Charges!.PerDeclarant2!.Cotisations);
    }

    [Fact]
    public void Avec_la_mutualisation_6QR_le_plafond_est_la_somme_des_disponibles_moins_la_somme_des_cotisations()
    {
        var charges = new ChargesDeductibles(
            PerDeclarant1: new VersementsPer(1_000m, 5_000m), PerDeclarant2: new VersementsPer(500m, 4_000m, NonUtilisesN1: 200m), Mutualisation: true);
        var r = Outils.Optimiser(Outils.EnCouple(50_000m, 40_000m, charges: charges), options: new OptionsEffetMarginal(3_000m));
        var effet = Effet(r, "PER1");
        Assert.Equal(9_200m - 1_500m, effet.PlafondDisponible);
        Assert.DoesNotContain(r.EffetsMarginaux, e => e.Levier == "PER2");
        Assert.Equal(new[] { 3_000m, 6_000m, 7_700m }, effet.Points.Select(p => p.MontantSupplementaire));
        Assert.True(effet.Points[0].Variante.Foyer!.Charges!.Mutualisation);
    }

    [Fact]
    public void Sans_plafond_PER_saisi_ou_plafond_atteint_aucun_effet_PER()
    {
        Assert.DoesNotContain(
            Outils.Optimiser(Outils.Celibataire(60_000m, charges: new ChargesDeductibles(CsgDeductible: 100m))).EffetsMarginaux,
            e => e.Levier.StartsWith("PER", StringComparison.Ordinal));
        var plein = new ChargesDeductibles(PerDeclarant1: new VersementsPer(6_000m, 6_000m));
        Assert.DoesNotContain(Outils.Optimiser(Outils.Celibataire(60_000m, charges: plein)).EffetsMarginaux, e => e.Levier == "PER1");
    }

    // Hors classement.

    [Fact]
    public void Aucune_variante_d_effet_marginal_n_entre_dans_le_classement()
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(0m, 6_000m));
        var r = Outils.Optimiser(Outils.Celibataire(60_000m, charges: charges), new AlternativesSaisies(FraisReelsDeclarant1: 8_000m), Pas2000);
        Assert.Equal(2, r.Variantes.Count);
        Assert.DoesNotContain(r.Variantes, v => v.Identifiant.StartsWith("marginal", StringComparison.Ordinal));
        Assert.Equal(new[] { "DONS", "PER1" }, r.EffetsMarginaux.Select(e => e.Levier));
    }

    [Fact]
    public void L_effet_marginal_part_de_la_situation_saisie_avec_ses_choix()
    {
        var r = Outils.Optimiser(Outils.Celibataire(60_000m, fraisReels: 8_000m), options: Pas2000);
        Assert.All(Effet(r, "DONS").Points, p => Assert.Equal(8_000m, p.Variante.Foyer!.Declarant1.FraisReels));
    }
}
