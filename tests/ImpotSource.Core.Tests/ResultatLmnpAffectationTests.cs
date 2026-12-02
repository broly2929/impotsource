using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Jalon J19, passe A : affectation du résultat de chaque titulaire aux cases de la 2042 C PRO selon le choix saisi « recettes soumises aux cotisations sociales » (5NM / 5OM / 5PM, 5WE / 5XE / 5YE)
/// ou non (5NA / 5OA / 5PA, 5NY / 5OY / 5PY), et alerte d'information au-delà de 23 000 € de recettes (CSS art. L. 611-1, 6°). Foyers fictifs. Lectures non sourcées : V124, V125.
/// </summary>
public class ResultatLmnpAffectationTests
{
    private static readonly ParametresLmnp P = FabriqueParametres.Lmnp(2025);

    private static BienMeuble Bien(string id, TitulaireLmnp titulaire)
        => new(id, "Bien " + id, titulaire, 0m, [new Immobilisation("Construction", NatureImmobilisation.Construction, 20000m, 20, new DateOnly(2020, 1, 1))]);

    private static ExerciceBienMeuble Ex(string id, decimal loyers, decimal charges = 0m)
        => new(id, loyers, 0m, charges > 0m ? [new ChargeLmnp("charge", NatureChargeLmnp.AutresChargesExternes, charges)] : [], []);

    private static ResultatLmnpReel Calcul(TitulaireLmnp titulaire, decimal loyers, decimal charges, bool cotisations, ParametresLmnp? parametres = null)
        => CalculResultatLmnp.Calculer([Bien("A", titulaire)], OptionFraisAcquisition.Incorporation, 2025, [Ex("A", loyers, charges)], false,
            [new ExerciceTitulaireLmnp(titulaire, [], cotisations)], parametres);

    [Theory]
    [InlineData(TitulaireLmnp.Declarant1, false, "5NA")]
    [InlineData(TitulaireLmnp.Declarant1, true, "5NM")]
    [InlineData(TitulaireLmnp.Declarant2, false, "5OA")]
    [InlineData(TitulaireLmnp.Declarant2, true, "5OM")]
    [InlineData(TitulaireLmnp.PersonnesACharge, false, "5PA")]
    [InlineData(TitulaireLmnp.PersonnesACharge, true, "5PM")]
    public void Un_benefice_va_en_5xA_ou_5xM_selon_le_choix_saisi(TitulaireLmnp titulaire, bool cotisations, string caseAttendue)
    {
        var a = Calcul(titulaire, 12000m, 0m, cotisations).Liasses[0].Affectation;
        Assert.Equal(caseAttendue, a.Case);
        Assert.True(a.Benefice);
        Assert.Equal(cotisations, a.SoumisCotisationsSociales);
        Assert.Equal(11000m, a.Montant);
    }

    [Theory]
    [InlineData(TitulaireLmnp.Declarant1, false, "5NY")]
    [InlineData(TitulaireLmnp.Declarant1, true, "5WE")]
    [InlineData(TitulaireLmnp.Declarant2, false, "5OY")]
    [InlineData(TitulaireLmnp.Declarant2, true, "5XE")]
    [InlineData(TitulaireLmnp.PersonnesACharge, false, "5PY")]
    [InlineData(TitulaireLmnp.PersonnesACharge, true, "5YE")]
    public void Un_deficit_va_en_5xY_ou_5x_E_selon_le_choix_saisi(TitulaireLmnp titulaire, bool cotisations, string caseAttendue)
    {
        var a = Calcul(titulaire, 100m, 3000m, cotisations).Liasses[0].Affectation;
        Assert.Equal(caseAttendue, a.Case);
        Assert.False(a.Benefice);
        Assert.Equal(2900m, a.Montant);
    }

    [Fact]
    public void Sans_choix_saisi_les_recettes_ne_sont_pas_soumises_aux_cotisations_sociales()
    {
        var r = CalculResultatLmnp.Calculer([Bien("A", TitulaireLmnp.Declarant1)], OptionFraisAcquisition.Incorporation, 2025, [Ex("A", 12000m)], false);
        Assert.Equal("5NA", r.Liasses[0].Affectation.Case);
        Assert.False(r.Liasses[0].Affectation.SoumisCotisationsSociales);
    }

    [Fact]
    public void Le_montant_affecte_est_celui_de_la_liasse_arrondie_et_le_choix_est_propre_a_chaque_titulaire()
    {
        var biens = new[] { Bien("A", TitulaireLmnp.Declarant1), Bien("B", TitulaireLmnp.Declarant2) };
        var ex = new[] { Ex("A", 5000.50m), Ex("B", 5000.50m) };
        var r = CalculResultatLmnp.Calculer(biens, OptionFraisAcquisition.Incorporation, 2025, ex, false,
            [new ExerciceTitulaireLmnp(TitulaireLmnp.Declarant2, [], true)]);
        Assert.Equal("5NA", r.Liasses[0].Affectation.Case);
        Assert.Equal("5OM", r.Liasses[1].Affectation.Case);
        Assert.Equal(r.Liasses[0].Arrondies.L352Benefice, r.Liasses[0].Affectation.Montant);
        Assert.Equal(4001m, r.Liasses[1].Affectation.Montant);
    }

    [Fact]
    public void Un_resultat_nul_n_affecte_aucun_montant()
    {
        var nul = CalculResultatLmnp.Calculer([Bien("A", TitulaireLmnp.Declarant1)], OptionFraisAcquisition.Incorporation, 2025, [Ex("A", 0m)], false);
        Assert.Equal(0m, nul.Liasses[0].Affectation.Montant);
    }

    [Theory]
    [InlineData("23000", false)]
    [InlineData("23000.01", true)]
    [InlineData("40000", true)]
    public void Une_alerte_d_information_est_emise_au_dela_de_23000_euros_de_recettes_du_titulaire_sans_effet_de_calcul(string recettes, bool alerte)
    {
        var montant = decimal.Parse(recettes, System.Globalization.CultureInfo.InvariantCulture);
        var avec = Calcul(TitulaireLmnp.Declarant1, montant, 0m, false, P);
        var sans = Calcul(TitulaireLmnp.Declarant1, montant, 0m, false);
        Assert.Equal(alerte, avec.Liasses[0].Affectation.RecettesAuDessusSeuil);
        Assert.Equal(alerte, avec.Trace.Any(l => l.Code == CodesTrace.LmnpResAlerteCotisations));
        Assert.False(sans.Liasses[0].Affectation.RecettesAuDessusSeuil);
        Assert.Equal(sans.Liasses[0].Exactes.ResultatFiscal, avec.Liasses[0].Exactes.ResultatFiscal);
        Assert.Equal(sans.Liasses[0].Affectation.Case, avec.Liasses[0].Affectation.Case);
    }

    [Fact]
    public void L_alerte_lit_le_parametre_des_cotisations_sociales_et_non_le_seuil_du_loueur_professionnel()
    {
        var autre = new ParametresLmnp(
            2025, P.SeuilMicroRecettes, P.SeuilMicroTourismeNonClasse, P.TauxAbattement50, P.TauxAbattement30, P.MinimumAbattement, P.SeuilLmp, P.DureeReportAnnees,
            new ParametreFiscal(30000m, new SourceFiscale("revenus 2025 / imposition 2026", "CSS art. L. 611-1, 6° (test)", "2026-11-30")));
        var r = Calcul(TitulaireLmnp.Declarant1, 25000m, 0m, false, autre);
        Assert.False(r.Liasses[0].Affectation.RecettesAuDessusSeuil);
        Assert.DoesNotContain(r.Trace, l => l.Code == CodesTrace.LmnpResAlerteCotisations);
        Assert.True(Calcul(TitulaireLmnp.Declarant1, 31000m, 0m, false, autre).Liasses[0].Affectation.RecettesAuDessusSeuil);
    }

    [Fact]
    public void L_alerte_porte_sur_les_recettes_de_chaque_titulaire_avec_un_libelle_neutre_et_sa_source()
    {
        var biens = new[] { Bien("A", TitulaireLmnp.Declarant1), Bien("B", TitulaireLmnp.Declarant2) };
        var r = CalculResultatLmnp.Calculer(biens, OptionFraisAcquisition.Incorporation, 2025, [Ex("A", 30000m), Ex("B", 10000m)], false, null, P);
        Assert.True(r.Liasses[0].Affectation.RecettesAuDessusSeuil);
        Assert.False(r.Liasses[1].Affectation.RecettesAuDessusSeuil);
        var ligne = Assert.Single(r.Trace, l => l.Code == CodesTrace.LmnpResAlerteCotisations);
        Assert.Contains("L. 611-1", ligne.Reference, StringComparison.Ordinal);
        Assert.Contains("Declarant1", ligne.Libelle, StringComparison.Ordinal);
        Assert.DoesNotContain("conseill", ligne.Libelle, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("recommand", ligne.Libelle, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("aucun effet de calcul", ligne.Libelle, StringComparison.Ordinal);
    }

    [Fact]
    public void L_affectation_est_tracee()
    {
        var r = Calcul(TitulaireLmnp.Declarant1, 12000m, 0m, true);
        var ligne = Assert.Single(r.Trace, l => l.Code == CodesTrace.LmnpResAffectation);
        Assert.Contains("5NM", ligne.Libelle, StringComparison.Ordinal);
        Assert.Contains("L. 611-1", ligne.Reference, StringComparison.Ordinal);
    }
}
