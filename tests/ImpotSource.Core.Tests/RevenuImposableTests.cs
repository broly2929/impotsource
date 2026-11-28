using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class RevenuImposableTests
{
    private static readonly ParametresRevenuImposable Params = ParametresJ4Tests.Parametres();

    private static SituationFoyer Seul(int enfants = 0, ConditionPersonnelle condition = ConditionPersonnelle.Aucune)
        => new(SituationFamiliale.Celibataire, enfants, conditionDeclarant: condition);

    private static SituationFoyer Couple(int enfants = 0, ConditionPersonnelle conjoint = ConditionPersonnelle.Aucune)
        => new(SituationFamiliale.Marie, enfants, conditionConjoint: conjoint);

    private static ResultatRevenuImposable Calc(Foyer foyer) => RevenuImposable.Calculer(foyer, Params);

    [Theory]
    [InlineData("1597.30", "1597")]
    [InlineData("1597.50", "1598")]
    [InlineData("1597.75", "1598")]
    [InlineData("0.49", "0")]
    public void Arrondi_a_l_euro_le_plus_proche_NON_SOURCE(string entree, string attendu)
    {
        var r = RevenuImposable.Arrondir(decimal.Parse(entree, System.Globalization.CultureInfo.InvariantCulture), Params);
        Assert.Equal(decimal.Parse(attendu, System.Globalization.CultureInfo.InvariantCulture), r.Montant);
        Assert.Contains("art. 193", r.Ligne.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Salaire_simple_du_simulateur_111111_NON_SOURCE()
    {
        var r = Calc(new Foyer(Seul(), new RevenusPersonne(111_111m)));
        Assert.Equal(100_000m, r.SalairesNets);
        Assert.Equal(100_000m, r.RevenuBrutGlobal);
        Assert.Equal(0m, r.TotalCharges);
        Assert.Equal(100_000m, r.RevenuNetGlobal);
        Assert.Equal(0m, r.AbattementSpecial);
        Assert.Equal(100_000m, r.RevenuImposable);
    }

    [Fact]
    public void Couple_de_deux_plus_de_65_ans_doublement_157_bis_NON_SOURCE()
    {
        var foyer = new Foyer(Couple(), new RevenusPersonne(Pensions: 20_000m, PlusDe65Ans: true), new RevenusPersonne(Pensions: 10_000m, PlusDe65Ans: true));
        var r = Calc(foyer);
        Assert.Equal(27_000m, r.PensionsNettes); // 18 000 + 9 000
        Assert.Equal(27_000m, r.RevenuBrutGlobal);
        Assert.Equal(2_822m, r.AbattementSpecial); // 2 × 1 411
        Assert.Equal(24_178m, r.RevenuImposable);
    }

    [Fact]
    public void Seuil_du_157_bis_lu_apres_les_charges_NON_SOURCE()
    {
        var sans = Calc(new Foyer(Seul(), new RevenusPersonne(Pensions: 20_000m, PlusDe65Ans: true)));
        Assert.Equal(18_000m, sans.RevenuNetGlobal);
        Assert.Equal(1_411m, sans.AbattementSpecial);
        Assert.Equal(16_589m, sans.RevenuImposable);

        var avec = Calc(new Foyer(
            Seul(), new RevenusPersonne(Pensions: 20_000m, PlusDe65Ans: true), charges: new ChargesDeductibles(AutresPensionsAlimentaires: 500m)));
        Assert.Equal(17_500m, avec.RevenuNetGlobal);
        Assert.Equal(2_822m, avec.AbattementSpecial);
        Assert.Equal(14_678m, avec.RevenuImposable);
    }

    [Fact]
    public void Invalidite_du_declarant_ouvre_le_157_bis_sans_plus_de_65_ans_NON_SOURCE()
    {
        var r = Calc(new Foyer(Seul(condition: ConditionPersonnelle.Invalidite), new RevenusPersonne(20_000m)));
        Assert.Equal(1_411m, r.AbattementSpecial);
        Assert.Equal(16_589m, r.RevenuImposable);
    }

    [Fact]
    public void Ancien_combattant_n_ouvre_pas_le_157_bis_NON_SOURCE()
    {
        var r = Calc(new Foyer(Seul(condition: ConditionPersonnelle.AncienCombattant), new RevenusPersonne(20_000m)));
        Assert.Equal(0m, r.AbattementSpecial);
    }

    [Fact]
    public void Un_seul_conjoint_eligible_pas_de_doublement_NON_SOURCE()
    {
        var seulD1 = Calc(new Foyer(Couple(), new RevenusPersonne(Pensions: 20_000m, PlusDe65Ans: true), new RevenusPersonne()));
        Assert.Equal(1_411m, seulD1.AbattementSpecial);
        var invaliditeConjoint = Calc(new Foyer(Couple(conjoint: ConditionPersonnelle.Invalidite), new RevenusPersonne(20_000m), new RevenusPersonne()));
        Assert.Equal(1_411m, invaliditeConjoint.AbattementSpecial);
        var deux = Calc(new Foyer(
            Couple(conjoint: ConditionPersonnelle.Invalidite), new RevenusPersonne(20_000m, PlusDe65Ans: true), new RevenusPersonne(10_000m)));
        Assert.Equal(2_822m, deux.AbattementSpecial); // RNG 18 000 + 9 000 = 27 000 : 2 × 1 411
    }

    [Fact]
    public void Personne_a_charge_jamais_eligible_au_157_bis_et_revenus_agreges_NON_SOURCE()
    {
        var foyer = new Foyer(
            Couple(enfants: 1), new RevenusPersonne(30_000m), new RevenusPersonne(),
            new[] { new RevenusPersonne(6_000m, PlusDe65Ans: true) });
        var r = Calc(foyer);
        Assert.Equal(32_400m, r.SalairesNets); // 27 000 + 0 + 5 400
        Assert.Equal(32_400m, r.RevenuBrutGlobal);
        Assert.Equal(0m, r.AbattementSpecial);
        Assert.Equal(32_400m, r.RevenuImposable);
    }

    [Fact]
    public void Frais_reels_superieurs_au_salaire_s_imputent_sur_les_autres_revenus_NON_SOURCE()
    {
        var r = Calc(new Foyer(Couple(), new RevenusPersonne(10_000m, FraisReels: 15_000m), new RevenusPersonne(30_000m)));
        Assert.Equal(22_000m, r.SalairesNets); // -5 000 + 27 000
        Assert.Equal(22_000m, r.RevenuBrutGlobal);
        Assert.Equal(22_000m, r.RevenuImposable);
    }

    [Fact]
    public void Revenu_brut_global_plancher_a_zero_NON_SOURCE()
    {
        var r = Calc(new Foyer(Seul(), new RevenusPersonne(10_000m, FraisReels: 25_000m)));
        Assert.Equal(-15_000m, r.SalairesNets);
        Assert.Equal(0m, r.RevenuBrutGlobal);
        Assert.Equal(0m, r.RevenuImposable);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("plancher", StringComparison.Ordinal));
    }

    [Fact]
    public void Plafond_foyer_des_pensions_applique_a_deux_pensionnes_NON_SOURCE()
    {
        var r = Calc(new Foyer(Couple(), new RevenusPersonne(Pensions: 30_000m), new RevenusPersonne(Pensions: 30_000m)));
        Assert.Equal(55_561m, r.PensionsNettes);
        Assert.Equal(55_561m, r.RevenuBrutGlobal);
        Assert.Equal(55_561m, r.RevenuImposable);
    }

    [Fact]
    public void Salaires_et_pensions_du_meme_foyer_sont_additionnes_NON_SOURCE()
    {
        var r = Calc(new Foyer(Couple(), new RevenusPersonne(40_000m), new RevenusPersonne(Pensions: 20_000m)));
        Assert.Equal(36_000m, r.SalairesNets);
        Assert.Equal(18_000m, r.PensionsNettes);
        Assert.Equal(54_000m, r.RevenuBrutGlobal);
    }

    [Fact]
    public void Salaire_arrondi_a_0_50_NON_SOURCE()
    {
        var r = Calc(new Foyer(Seul(), new RevenusPersonne(5_105m)));
        Assert.Equal(4_594m, r.RevenuImposable);
    }

    [Fact]
    public void Pension_enfant_majeur_plafonnee_simple_et_doublee_NON_SOURCE()
    {
        var simple = Calc(new Foyer(Seul(), new RevenusPersonne(60_000m), charges: new ChargesDeductibles(PensionsEnfantsMajeurs: new[] { new PensionEnfantMajeur(8_000m) })));
        Assert.Equal(6_855m, simple.TotalCharges);
        Assert.Equal(47_145m, simple.RevenuNetGlobal); // 54 000 - 6 855
        var doublee = Calc(new Foyer(Seul(), new RevenusPersonne(60_000m), charges: new ChargesDeductibles(PensionsEnfantsMajeurs: new[] { new PensionEnfantMajeur(14_000m, true) })));
        Assert.Equal(13_710m, doublee.TotalCharges);
        Assert.Equal(40_290m, doublee.RevenuImposable);
    }

    [Fact]
    public void Per_sans_et_avec_mutualisation_NON_SOURCE()
    {
        var per1 = new VersementsPer(5_000m, 2_000m);
        var per2 = new VersementsPer(0m, 8_000m);
        var sans = Calc(new Foyer(Couple(), new RevenusPersonne(50_000m), new RevenusPersonne(50_000m), charges: new ChargesDeductibles(PerDeclarant1: per1, PerDeclarant2: per2)));
        Assert.Equal(90_000m, sans.RevenuBrutGlobal);
        Assert.Equal(2_000m, sans.TotalCharges);
        Assert.Equal(88_000m, sans.RevenuImposable);
        var avec = Calc(new Foyer(Couple(), new RevenusPersonne(50_000m), new RevenusPersonne(50_000m), charges: new ChargesDeductibles(PerDeclarant1: per1, PerDeclarant2: per2, Mutualisation: true)));
        Assert.Equal(5_000m, avec.TotalCharges);
        Assert.Equal(85_000m, avec.RevenuImposable);
    }

    [Fact]
    public void Per_du_declarant_2_seul_sans_declarant_1_NON_SOURCE()
    {
        var r = Calc(new Foyer(Couple(), new RevenusPersonne(50_000m), new RevenusPersonne(50_000m), charges: new ChargesDeductibles(PerDeclarant2: new VersementsPer(1_000m, 3_000m))));
        Assert.Equal(1_000m, r.TotalCharges);
    }

    [Fact]
    public void Charges_limitees_au_revenu_brut_global_NON_SOURCE()
    {
        var charges = new ChargesDeductibles(CsgDeductible: 1_000m, AutresPensionsAlimentaires: 20_000m);
        var r = Calc(new Foyer(Seul(), new RevenusPersonne(20_000m), charges: charges));
        Assert.Equal(18_000m, r.RevenuBrutGlobal);
        Assert.Equal(18_000m, r.TotalCharges); // 21 000 limités à 18 000 : aucun déficit créé
        Assert.Equal(0m, r.RevenuNetGlobal);
        Assert.Equal(0m, r.RevenuImposable);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("limitation", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Charges_sous_le_revenu_brut_global_sans_ligne_de_limitation_NON_SOURCE()
    {
        var r = Calc(new Foyer(Seul(), new RevenusPersonne(20_000m), charges: new ChargesDeductibles(CsgDeductible: 1_000m)));
        Assert.Equal(1_000m, r.TotalCharges);
        Assert.Equal(17_000m, r.RevenuImposable);
        Assert.DoesNotContain(r.Trace, l => l.Libelle.Contains("limitation", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Abattement_special_limite_au_revenu_net_global_NON_SOURCE()
    {
        var r = Calc(new Foyer(Seul(), new RevenusPersonne(Pensions: 454m, PlusDe65Ans: true)));
        Assert.Equal(0m, r.RevenuNetGlobal); // minimum 454 limité à la pension
        Assert.Equal(0m, r.AbattementSpecial);
        Assert.Equal(0m, r.RevenuImposable);
    }

    [Fact]
    public void Trace_par_personne_puis_foyer_NON_SOURCE()
    {
        var foyer = new Foyer(
            Couple(enfants: 1), new RevenusPersonne(30_000m, Pensions: 2_000m), new RevenusPersonne(20_000m),
            new[] { new RevenusPersonne(6_000m) }, new ChargesDeductibles(CsgDeductible: 500m));
        var r = Calc(foyer);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));

        int Premier(string prefixe) => r.Trace.ToList().FindIndex(l => l.Libelle.StartsWith(prefixe, StringComparison.Ordinal));
        int Dernier(string prefixe) => r.Trace.ToList().FindLastIndex(l => l.Libelle.StartsWith(prefixe, StringComparison.Ordinal));
        var d1 = Dernier("Déclarant 1 — ");
        var d2 = Premier("Déclarant 2 — ");
        var c1 = Premier("Personne à charge 1 — ");
        var f = Premier("Foyer — ");
        Assert.True(Premier("Déclarant 1 — ") == 0);
        Assert.True(d1 < d2 && Dernier("Déclarant 2 — ") < c1 && Dernier("Personne à charge 1 — ") < f, "Ordre : déclarant 1, déclarant 2, personnes à charge, foyer");
        Assert.Equal(r.Trace.Count - 1, Dernier("Foyer — "));
        Assert.StartsWith("Foyer — Revenu imposable", r.Trace[^1].Libelle, StringComparison.Ordinal);
        Assert.Equal(r.RevenuImposable, r.Trace[^1].Montant);
    }

    [Fact]
    public void Arguments_nuls_rejetes()
    {
        Assert.Throws<ArgumentNullException>(() => RevenuImposable.Calculer(null!, Params));
        Assert.Throws<ArgumentNullException>(() => RevenuImposable.Calculer(new Foyer(Seul(), new RevenusPersonne()), null!));
        Assert.Throws<ArgumentNullException>(() => RevenuImposable.Arrondir(1m, null!));
    }

    [Fact]
    public void References_du_foyer_ne_citent_pas_l_article_83_et_la_limitation_cite_156_NON_SOURCE()
    {
        // salaires nets 9 000 (10 000 − 1 000) ; CSG 20 000 > revenu brut global : limitation ; plancher non atteint
        var r = Calc(new Foyer(Seul(), new RevenusPersonne(10_000m), charges: new ChargesDeductibles(CsgDeductible: 20_000m)));
        var limitation = Assert.Single(r.Trace, l => l.Libelle.Contains("Limitation des charges", StringComparison.Ordinal));
        Assert.Contains("156", limitation.Reference, StringComparison.Ordinal);
        foreach (var mot in new[] { "Revenu brut global", "Revenu net global", "Limitation" })
        {
            Assert.All(
                r.Trace.Where(l => l.Libelle.StartsWith("Foyer — " + mot, StringComparison.Ordinal)),
                l => Assert.DoesNotContain("83 3°", l.Reference, StringComparison.Ordinal));
        }

        // plancher : frais réels supérieurs aux salaires
        var plancher = Calc(new Foyer(Seul(), new RevenusPersonne(1_000m, 5_000m)));
        var ligne = Assert.Single(plancher.Trace, l => l.Libelle.Contains("ramené à 0", StringComparison.Ordinal));
        Assert.DoesNotContain("83 3°", ligne.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Ligne_revenu_imposable_a_pour_base_le_revenu_net_global_moins_l_abattement_special_NON_SOURCE()
    {
        var r = Calc(new Foyer(Seul(), new RevenusPersonne(Pensions: 20_000m, PlusDe65Ans: true)));
        Assert.True(r.AbattementSpecial > 0m);
        var ligne = r.Trace[^1];
        Assert.Equal(r.RevenuNetGlobal - r.AbattementSpecial, ligne.Base);
        Assert.Equal(r.RevenuImposable, ligne.Montant);
    }
}
