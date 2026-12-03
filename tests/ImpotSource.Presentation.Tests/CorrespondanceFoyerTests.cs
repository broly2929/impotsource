using ImpotSource.Core;
using ImpotSource.Presentation;

namespace ImpotSource.Presentation.Tests;

/// <summary>Correspondance des champs vers le <see cref="Foyer"/> du Core : mêmes cases présentes ou absentes que la conversion de référence des tests du moteur.</summary>
public class CorrespondanceFoyerTests
{
    private static Foyer Construire(params (string, string)[] saisie)
    {
        var f = Outils.Remplir(new FormulaireSaisie(2025), saisie);
        Assert.True(f.EstValide, string.Join(" ; ", f.Erreurs.Select(e => e.Code + " " + e.Message)));
        return CorrespondanceFoyer.Construire(f, Outils.Parametres);
    }

    [Theory]
    [InlineData("1960", true)]
    [InlineData("1959", true)]
    [InlineData("1961", false)]
    [InlineData("2000", false)]
    public void Plus_de_65_ans_si_naissance_au_plus_egale_a_l_annee_des_revenus_moins_l_age_du_millesime(string naissance, bool attendu)
    {
        var foyer = Construire(("0DA", naissance), ("1AS", "20000"));
        Assert.Equal(attendu, foyer.Declarant1.PlusDe65Ans);
        Assert.Equal(naissance, foyer.ReductionsCredits.Case0DA!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void L_age_vient_des_parametres_du_millesime()
    {
        var p = Outils.Parametres.ReductionsCredits;
        Assert.Equal(1960, p.AnneeRevenus - (int)p.SalarieDomicileAgeMajoration.Valeur);
    }

    [Fact]
    public void Situations_et_declarant_2()
    {
        Assert.Equal(SituationFamiliale.Celibataire, Construire(("0DA", "1980")).Situation.Situation);
        Assert.Equal(SituationFamiliale.Divorce, Construire(("0DA", "1980"), ("Situation", "D")).Situation.Situation);
        Assert.Equal(SituationFamiliale.Veuf, Construire(("0DA", "1980"), ("Situation", "V")).Situation.Situation);
        Assert.Null(Construire(("0DA", "1980")).Declarant2);
        foreach (var s in new[] { "M", "O" })
        {
            var foyer = Construire(("0DA", "1980"), ("0DB", "1950"), ("Situation", s), ("1BJ", "12 000"), ("1BS", "5000"));
            Assert.Equal(SituationFamiliale.Marie, foyer.Situation.Situation);
            Assert.Equal(12000m, foyer.Declarant2!.Salaires);
            Assert.Equal(5000m, foyer.Declarant2.Pensions);
            Assert.True(foyer.Declarant2.PlusDe65Ans);
            Assert.False(foyer.Declarant1.PlusDe65Ans);
            Assert.Equal(1950, foyer.ReductionsCredits.Case0DB);
        }
    }

    [Fact]
    public void Frais_reels_vide_est_absent_et_zero_est_present()
    {
        Assert.Null(Construire(("0DA", "1980"), ("1AJ", "30000")).Declarant1.FraisReels);
        Assert.Equal(0m, Construire(("0DA", "1980"), ("1AJ", "30000"), ("1AK", "0")).Declarant1.FraisReels);
        Assert.Equal(4500m, Construire(("0DA", "1980"), ("1AJ", "30000"), ("1AK", "4 500")).Declarant1.FraisReels);
    }

    [Fact]
    public void Les_charges_n_existent_que_si_une_case_de_charge_est_presente()
    {
        Assert.Null(Construire(("0DA", "1980")).Charges);
        Assert.NotNull(Construire(("0DA", "1980"), ("6DE", "0")).Charges);
        Assert.Null(Construire(("0DA", "1980"), ("6EL", "")).Charges);
    }

    [Fact]
    public void Les_versements_PER_sont_presents_si_6NS_ou_6PS_l_est()
    {
        Assert.Null(Construire(("0DA", "1980"), ("6DE", "100")).Charges!.PerDeclarant1);
        var seul6Ns = Construire(("0DA", "1980"), ("6NS", "1000")).Charges!.PerDeclarant1!;
        Assert.Equal((1000m, (decimal?)null), (seul6Ns.Cotisations, seul6Ns.PlafondAnnee));
        var seul6Ps = Construire(("0DA", "1980"), ("6PS", "5000")).Charges!.PerDeclarant1!;
        Assert.Equal((0m, (decimal?)5000m), (seul6Ps.Cotisations, seul6Ps.PlafondAnnee));
        var plafondZero = Construire(("0DA", "1980"), ("6NS", "1000"), ("6PS", "0")).Charges!.PerDeclarant1!;
        Assert.Equal((1000m, (decimal?)0m), (plafondZero.Cotisations, plafondZero.PlafondAnnee));
        var couple = Construire(("0DA", "1980"), ("0DB", "1981"), ("Situation", "M"), ("6NT", "200"), ("6PT", "3000"), ("6QR", "oui")).Charges!;
        Assert.Equal((200m, (decimal?)3000m), (couple.PerDeclarant2!.Cotisations, couple.PerDeclarant2.PlafondAnnee));
        Assert.True(couple.Mutualisation);
        Assert.Null(couple.PerDeclarant1);
    }

    [Fact]
    public void La_case_6QR_a_non_seule_ne_change_pas_le_resultat_du_moteur()
    {
        // Choix de présentation : 6QR « non » (ou vide) seule n'ouvre pas de charges (Charges null), alors que la conversion de référence des tests du moteur crée
        // des charges dès que la clé 6QR est présente. Les deux foyers donnent exactement le même résultat : la différence est sans effet.
        var saisie = new (string, string)[] { ("0DA", "1980"), ("1AJ", "40000") };
        var presentation = Construire(saisie.Append(("6QR", "non")).ToArray());
        Assert.Null(presentation.Charges);
        var reference = new Foyer(
            presentation.Situation, presentation.Declarant1, presentation.Declarant2, presentation.PersonnesACharge, new ChargesDeductibles(0m, null, 0m, null, null, false),
            presentation.Capitaux, presentation.PlusValues, presentation.Fonciers, presentation.ReductionsCredits, presentation.PrelevementSource);
        var a = ImpotFoyer.Calculer(presentation, Outils.Parametres);
        var b = ImpotFoyer.Calculer(reference, Outils.Parametres);
        Assert.Equal(b.ImpotNet, a.ImpotNet);
        Assert.Equal(b.RfrRetenu, a.RfrRetenu);
        Assert.Equal(b.PrelevementSource!.TauxFoyer.Taux, a.PrelevementSource!.TauxFoyer.Taux);
        Assert.Equal(b.Trace.Select(l => (l.Code, l.Montant)), a.Trace.Select(l => (l.Code, l.Montant)));
    }

    [Fact]
    public void Les_pensions_a_un_enfant_majeur_nulles_sont_ignorees()
    {
        var charges = Construire(("0DA", "1980"), ("6EL", "0"), ("6EM", "2000"), ("6GU", "300")).Charges!;
        var pension = Assert.Single(charges.PensionsEnfantsMajeurs!);
        Assert.Equal(2000m, pension.Montant);
        Assert.Equal(300m, charges.AutresPensionsAlimentaires);
    }

    [Fact]
    public void Cases_a_cocher_enfants_et_conditions_personnelles()
    {
        var foyer = Construire(("0DA", "1980"), ("0CF", "2"), ("0CG", "1"), ("0CH", "1"), ("0CI", "1"), ("0BT", "oui"), ("0AP", "oui"), ("2OP", "oui"), ("7DQ", "oui"), ("7DG", "oui"), ("7DL", "2"));
        Assert.True(foyer.Situation.CaseT);
        Assert.Equal((2, 1, 1, 1), (foyer.Situation.EnfantsExclusifs, foyer.Situation.EnfantsResidenceAlternee, foyer.Situation.InvalidesExclusifs, foyer.Situation.InvalidesResidenceAlternee));
        Assert.Equal(ConditionPersonnelle.Invalidite, foyer.Situation.ConditionDeclarant);
        Assert.Equal(ConditionPersonnelle.Aucune, foyer.Situation.ConditionConjoint);
        Assert.True(foyer.Capitaux.OptionBareme);
        Assert.True(foyer.ReductionsCredits.Case7DQ);
        Assert.True(foyer.ReductionsCredits.Case7DG);
        Assert.Equal(2, foyer.ReductionsCredits.Case7DL);
    }

    [Fact]
    public void Montants_des_categories_et_du_pas()
    {
        var foyer = Construire(
            ("0DA", "1980"), ("0CF", "1"), ("1AJ", "40 000"), ("2DC", "1000"), ("3VG", "500"), ("4BE", "9000"), ("7UF", "200"), ("7GA", "300"), ("7AC", "100"), ("8EA", "50"), ("8HV", "700"), ("8HW", "80"), ("8HX", "9"));
        Assert.Equal(40000m, foyer.Declarant1.Salaires);
        Assert.Equal(1000m, foyer.Capitaux.Case2DC);
        Assert.Equal(500m, foyer.PlusValues.Case3VG);
        Assert.Equal(9000m, foyer.Fonciers.Case4BE);
        Assert.Equal((200m, 300m, 100m, 50m), (foyer.ReductionsCredits.Case7UF, foyer.ReductionsCredits.Case7GA, foyer.ReductionsCredits.Case7AC, foyer.ReductionsCredits.Case8EA));
        Assert.Equal((700m, 80m, 9m), (foyer.PrelevementSource.Case8HV, foyer.PrelevementSource.Case8HW, foyer.PrelevementSource.Case8HX));
    }

    [Fact]
    public void Un_formulaire_invalide_est_refuse()
    {
        var f = new FormulaireSaisie(2025);
        Assert.Throws<InvalidOperationException>(() => CorrespondanceFoyer.Construire(f, Outils.Parametres));
    }

    [Fact]
    public void Alternatives_de_l_optimiseur()
    {
        var f = Outils.Remplir(new FormulaireSaisie(2025), ("0DA", "1980"));
        var vide = CorrespondanceFoyer.Alternatives(f);
        Assert.Null(vide.FraisReelsDeclarant1);
        Assert.Null(vide.FraisReelsDeclarant2);
        Assert.Null(vide.RecettesMicroFoncier);
        Assert.Null(vide.ResultatReelFoncier);

        Outils.Remplir(f, ("AltFraisReels1", "0"), ("AltRecettesMicroFoncier", "8 000"), ("Alt4BA", "2000"), ("Alt4BC", "500"));
        var a = CorrespondanceFoyer.Alternatives(f);
        Assert.Equal(0m, a.FraisReelsDeclarant1);
        Assert.Equal(8000m, a.RecettesMicroFoncier);
        Assert.Equal(new Optimiseur.ResultatReel2044(2000m, 0m, 500m, 0m), a.ResultatReelFoncier);
    }
}
