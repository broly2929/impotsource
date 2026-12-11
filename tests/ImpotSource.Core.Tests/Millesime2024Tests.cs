using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Millésime des revenus 2024 (imposition 2025), jalon J52 passe 2a : le moteur rejoue les cas officiels de la brochure pratique IR 2025 et les foyers fictifs F1 à F8
/// saisis au simulateur officiel des revenus 2024 (consulté le 2026-12-09, fiche de vérification J52). Les règles propres à 2024 sont portées par le millésime.
/// </summary>
public class Millesime2024Tests
{
    private static readonly ParametresFoyer P = FabriqueParametres.Foyer(2024);

    private static Foyer Seul(RevenusPersonne d, RevenusCapitaux? capitaux = null, RevenusFonciers? fonciers = null, ReductionsCreditsFoyer? reductions = null, LocationMeubleeFoyer? meuble = null)
        => new(new SituationFoyer(SituationFamiliale.Celibataire), d, capitaux: capitaux, fonciers: fonciers, reductionsCredits: reductions, locationMeublee: meuble);

    private static LocationMeubleeFoyer Meuble(LocationMeubleePersonne p) => new(Declarant1: p);

    private static ResultatImpotFoyer Calcul(Foyer f) => ImpotFoyer.Calculer(f, P);

    // ---- Cas officiels de la brochure pratique IR 2025 (revenus 2024), « Calcul de l'impôt » p. 361, 364 et 368.

    [Fact]
    public void Brochure_une_part_revenu_imposable_27000_impot_1588()
        => Assert.Equal(1_588m, ImpotBrut.Calculer(27_000m, new SituationFoyer(SituationFamiliale.Celibataire), P.Impot).ImpotApresDecote);

    [Fact]
    public void Brochure_couple_3_parts_revenu_imposable_54000_impot_brut_2146()
    {
        var r = ImpotBrut.Calculer(54_000m, new SituationFoyer(SituationFamiliale.Marie, enfantsExclusifs: 2), P.Impot);
        Assert.Equal(3m, r.QuotientFamilial.NombreParts);
        Assert.Equal(2_146m, r.ImpotAvantDecote);
    }

    [Fact]
    public void Brochure_decote_couple_impot_avant_decote_2140_decote_502_impot_1638()
    {
        var r = Decote.Calculer(2_140m, new SituationFoyer(SituationFamiliale.Marie), P.Impot.Decote);
        Assert.Equal(502m, r.Decote);
        Assert.Equal(1_638m, r.ImpotApresDecote);
    }

    [Theory]
    [InlineData(105_000, 14_249)]
    [InlineData(110_000, 15_749)]
    [InlineData(108_000, 15_149)]
    public void Brochure_maries_3_parts_plafonnement_du_quotient_familial_a_1791_par_demi_part(int revenu, int impot)
    {
        var r = ImpotBrut.Calculer(revenu, new SituationFoyer(SituationFamiliale.Marie, enfantsExclusifs: 2), P.Impot);
        Assert.Equal(1_791m, P.Impot.QuotientFamilial.PlafondDemiPart.Valeur);
        Assert.Equal(impot, r.ImpotApresDecote);
    }

    // ---- Foyers fictifs du simulateur officiel des revenus 2024.

    [Fact]
    public void Temoin_celibataire_1AJ_30000_impot_1588()
    {
        var r = Calcul(Seul(new RevenusPersonne(30_000m)));
        Assert.Equal(27_000m, r.RevenuImposable.RevenuImposable);
        Assert.Equal(1_705m, r.Impot.ImpotAvantDecote);
        Assert.Equal(117m, r.Impot.Decote.Decote);
        Assert.Equal(1_588m, r.ImpotNet);
    }

    [Fact]
    public void F1_5ND_10000_micro_bic_general_50_pour_cent_avec_prelevements_sociaux()
    {
        var r = Calcul(Seul(new RevenusPersonne(30_000m), meuble: Meuble(new LocationMeubleePersonne(RecettesAutres: 10_000m))));
        Assert.Equal(5_000m, r.RevenuImposable.Lmnp!.Resultat);
        Assert.Equal(32_000m, r.RevenuImposable.RevenuImposable);
        Assert.Equal(2_765m, r.ImpotNet);
        Assert.Equal(860m, r.PrelevementsSociaux.Total);
    }

    [Fact]
    public void F2_5NG_10000_tourisme_classe_71_pour_cent_avec_prelevements_sociaux()
    {
        var r = Calcul(Seul(new RevenusPersonne(30_000m), meuble: Meuble(new LocationMeubleePersonne(RecettesTourismeClasse: 10_000m))));
        Assert.Equal(2_900m, r.RevenuImposable.Lmnp!.Resultat);
        Assert.Equal(2_900m, r.RevenuImposable.Lmnp!.AssiettePs);
        Assert.Equal(29_900m, r.RevenuImposable.RevenuImposable);
        Assert.Equal(2_135m, r.ImpotNet);
        Assert.Equal(499m, r.PrelevementsSociaux.Total);
    }

    [Fact]
    public void F3_5NJ_10000_tourisme_classe_soumis_aux_cotisations_71_pour_cent_sans_prelevements_sociaux()
    {
        var r = Calcul(Seul(new RevenusPersonne(30_000m), meuble: Meuble(new LocationMeubleePersonne(RecettesTourismeClasseCotisations: 10_000m))));
        Assert.Equal(2_900m, r.RevenuImposable.Lmnp!.Resultat);
        Assert.Equal(0m, r.RevenuImposable.Lmnp!.AssiettePs);
        Assert.Equal(29_900m, r.RevenuImposable.RevenuImposable);
        Assert.Equal(2_135m, r.ImpotNet);
        Assert.Equal(0m, r.PrelevementsSociaux.Total);
    }

    [Fact]
    public void F4_5NW_10000_cas_general_soumis_aux_cotisations_50_pour_cent_sans_prelevements_sociaux()
    {
        var r = Calcul(Seul(new RevenusPersonne(30_000m), meuble: Meuble(new LocationMeubleePersonne(RecettesAutresCotisations: 10_000m))));
        Assert.Equal(5_000m, r.RevenuImposable.Lmnp!.Resultat);
        Assert.Equal(32_000m, r.RevenuImposable.RevenuImposable);
        Assert.Equal(2_765m, r.ImpotNet);
        Assert.Equal(0m, r.PrelevementsSociaux.Total);
    }

    [Fact]
    public void Location_meublee_2024_le_tourisme_non_classe_suit_le_cas_general_a_50_pour_cent_et_partage_le_minimum_de_305()
    {
        // Tourisme non classé et autres locations : un seul groupe à 50 % en 2024 (600 € x 50 % = 300 € < 305 € : un seul minimum) ; deux groupes donneraient 505 € d'abattement.
        var r = CalculLmnp.Calculer(Meuble(new LocationMeubleePersonne(RecettesTourismeNonClasse: 400m, RecettesAutres: 200m)), FabriqueParametres.Lmnp(2024));
        Assert.Equal(305m, r.Personnes[0].AbattementMicro);
        Assert.Equal(295m, r.Personnes[0].MicroNet);
    }

    [Fact]
    public void F5_4BE_10000_micro_foncier_prelevements_sociaux_a_taux_unique_de_17_2_pour_cent()
    {
        var r = Calcul(Seul(new RevenusPersonne(30_000m), fonciers: new RevenusFonciers(Case4BE: 10_000m)));
        Assert.Equal(34_000m, r.RevenuImposable.RevenuImposable);
        Assert.Equal(3_365m, r.ImpotNet);
        Assert.Equal(1_204m, r.PrelevementsSociaux.Total);
    }

    [Fact]
    public void F6a_ne_en_1959_abattement_157_bis_1398_et_plafond_majore_du_salarie_a_domicile()
    {
        var r = Calcul(Seul(new RevenusPersonne(30_000m, PlusDe65Ans: true), reductions: new ReductionsCreditsFoyer(Case7DB: 15_000m, Case0DA: 1959)));
        Assert.Equal(1_398m, r.RevenuImposable.AbattementSpecial);
        Assert.Equal(25_602m, r.RevenuImposable.RevenuImposable);
        Assert.Equal(1_365m, r.Impot.ImpotApresDecote);
        Assert.Equal(6_750m, r.CreditSalarieDomicile);
    }

    [Fact]
    public void F6b_ne_en_1960_ni_abattement_157_bis_ni_majoration_du_plafond_du_salarie_a_domicile()
    {
        var r = Calcul(Seul(new RevenusPersonne(30_000m), reductions: new ReductionsCreditsFoyer(Case7DB: 15_000m, Case0DA: 1960)));
        Assert.Equal(0m, r.RevenuImposable.AbattementSpecial);
        Assert.Equal(27_000m, r.RevenuImposable.RevenuImposable);
        Assert.Equal(6_000m, r.CreditSalarieDomicile);
    }

    [Fact]
    public void F7_7UD_1500_plafonne_seul_a_1000_reductions_1080_impot_508()
    {
        var r = Calcul(Seul(new RevenusPersonne(30_000m), reductions: new ReductionsCreditsFoyer(Case7UD: 1_500m)));
        Assert.Equal(1_080m, r.Reductions);
        Assert.Equal(508m, r.ImpotNet);
    }

    [Fact]
    public void La_case_7UQ_n_existe_pas_pour_les_revenus_2024_et_est_refusee_avec_son_motif()
    {
        var ex = Assert.Throws<ArgumentException>(() => Calcul(Seul(new RevenusPersonne(30_000m), reductions: new ReductionsCreditsFoyer(Case7UQ: 500m))));
        Assert.Contains("Case 7UQ inexistante pour les revenus 2024", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void F8_2DC_400000_aucune_CDHR_en_2024_CEHR_4500_impot_55700()
    {
        var r = Calcul(Seul(new RevenusPersonne(), capitaux: new RevenusCapitaux(Case2DC: 400_000m)));
        Assert.False(r.Cdhr.Applicable);
        Assert.Equal(0m, r.Cdhr.Contribution);
        Assert.Equal(4_500m, r.Cehr.Contribution);
        Assert.Equal(51_200m, r.Pfu.Montant);
        Assert.Equal(55_700m, r.ImpotNet);
        Assert.Equal(68_800m, r.PrelevementsSociaux.Total);
        var ligne = Assert.Single(r.Trace, l => l.Libelle.Contains("CDHR", StringComparison.Ordinal) && l.Libelle.Contains("non applicable", StringComparison.Ordinal));
        Assert.Contains("art. 10 IV A", ligne.Reference, StringComparison.Ordinal);
        Assert.Equal(0m, ligne.Montant);
    }

    [Fact]
    public void La_CDHR_reste_applicable_en_2025_au_dela_du_seuil()
    {
        var r = ImpotFoyer.Calculer(Seul(new RevenusPersonne(), capitaux: new RevenusCapitaux(Case2DC: 400_000m)), FabriqueParametres.Foyer(2025));
        Assert.True(r.Cdhr.Applicable);
    }

    // ---- Rattachement : les âges se lisent avec l'année des revenus du millésime.

    private static Foyer CoupleAvecRattache(int naissance)
        => new(
            new SituationFoyer(SituationFamiliale.Marie, enfantsMajeursRattaches: 1), new RevenusPersonne(40_000m), new RevenusPersonne(30_000m),
            enfantsRattaches: new[] { new EnfantRattache(SituationRattache.CelibataireSansEnfant, naissance) });

    [Fact]
    public void Un_enfant_ne_en_2003_est_rattachable_sans_etudes_en_2024()
        => Assert.Equal(2.5m, Calcul(CoupleAvecRattache(2003)).Impot.QuotientFamilial.NombreParts);

    [Fact]
    public void Un_enfant_ne_en_2002_n_est_pas_rattachable_sans_etudes_en_2024()
    {
        var ex = Assert.Throws<ArgumentException>(() => Calcul(CoupleAvecRattache(2002)));
        Assert.Contains("né en 2002", ex.Message, StringComparison.Ordinal);
        Assert.Contains("1er janvier 2024", ex.Message, StringComparison.Ordinal);
    }

    // ---- Location meublée : seuils par groupe en 2024.

    [Fact]
    public void Alerte_micro_2024_le_seuil_de_188700_des_classes_et_celui_de_77700_du_cas_general_sont_distincts()
    {
        var p = FabriqueParametres.Lmnp(2024);
        Assert.Empty(CalculLmnp.Calculer(Meuble(new LocationMeubleePersonne(RecettesTourismeClasse: 188_700m)), p).Alertes.PersonnesAuDessusSeuilTourismeClasse);
        Assert.Equal(new[] { "Déclarant 1" }, CalculLmnp.Calculer(Meuble(new LocationMeubleePersonne(RecettesTourismeClasse: 188_701m)), p).Alertes.PersonnesAuDessusSeuilTourismeClasse);
        Assert.Empty(CalculLmnp.Calculer(Meuble(new LocationMeubleePersonne(RecettesTourismeClasse: 100_000m)), p).Alertes.PersonnesAuDessusSeuilMicro);
        Assert.Empty(CalculLmnp.Calculer(Meuble(new LocationMeubleePersonne(RecettesAutres: 77_700m)), p).Alertes.PersonnesAuDessusSeuilMicro);
        Assert.Equal(new[] { "Déclarant 1" }, CalculLmnp.Calculer(Meuble(new LocationMeubleePersonne(RecettesAutres: 77_701m)), p).Alertes.PersonnesAuDessusSeuilMicro);
    }

    [Fact]
    public void Alerte_2024_aucun_seuil_propre_au_tourisme_non_classe()
    {
        var r = CalculLmnp.Calculer(Meuble(new LocationMeubleePersonne(RecettesTourismeNonClasse: 20_000m)), FabriqueParametres.Lmnp(2024));
        Assert.Empty(r.Alertes.PersonnesAuDessusSeuilTourismeNonClasse);
        Assert.Empty(r.Alertes.PersonnesAuDessusSeuilMicro);
    }

    // ---- Prélèvement à la source : grilles appliquées en 2025 (taux exprimés en pour cent par le moteur).

    private static ResultatTauxNeutre Neutre(decimal baseMensuelle, ZoneGrille zone, int mois) => TauxPas.TauxNeutre(baseMensuelle, zone, 2025, mois, P.Pas!);

    [Theory]
    [InlineData(1_600, 3, 0.5)]
    [InlineData(1_600, 6, 0.0)]
    [InlineData(2_700, 3, 7.5)]
    [InlineData(2_700, 6, 5.3)]
    [InlineData(1_591, 3, 0.5)]
    public void Grille_metropole_2025_selon_la_date_d_application(int baseMensuelle, int mois, double taux)
        => Assert.Equal((decimal)taux, Neutre(baseMensuelle, ZoneGrille.Metropole, mois).Taux);

    [Fact]
    public void Grille_metropole_borne_de_1591_exclue_en_dessous()
        => Assert.Equal(0m, Neutre(1_590.99m, ZoneGrille.Metropole, 3).Taux);

    [Theory]
    [InlineData(ZoneGrille.GuadeloupeMartiniqueReunion, 1_850, 3, 0.5)]
    [InlineData(ZoneGrille.GuadeloupeMartiniqueReunion, 1_850, 6, 0.0)]
    [InlineData(ZoneGrille.GuyaneMayotte, 1_980, 3, 0.5)]
    [InlineData(ZoneGrille.GuyaneMayotte, 1_980, 6, 0.0)]
    public void Grilles_des_departements_d_outre_mer_2025(ZoneGrille zone, int baseMensuelle, int mois, double taux)
        => Assert.Equal((decimal)taux, Neutre(baseMensuelle, zone, mois).Taux);

    [Fact]
    public void Aucune_grille_avant_le_1er_janvier_2025_decembre_2024_refuse()
        => Assert.Throws<ArgumentOutOfRangeException>(() => TauxPas.TauxNeutre(1_600m, ZoneGrille.Metropole, 2024, 12, P.Pas!));
}
