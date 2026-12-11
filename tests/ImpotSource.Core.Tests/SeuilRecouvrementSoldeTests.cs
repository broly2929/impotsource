using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Seuil de recouvrement du solde (J52, passe 2b ; CGI art. 1657, 2 ; BOI-IR-LIQ-20-20-40 § 60) : total net à payer (impôt et prélèvements sociaux, après PAS, acomptes, crédits et avance 8EA)
/// strictement compris entre 0 et 12 € : non recouvré ; restitutions sans seuil. Foyers fictifs des sondes du simulateur officiel (AS7a, AS12a à AS12g, BS7).
/// Impôt 2024 de « C 1980, 1AJ 30 000 » : 1 588 ; impôt 2025 : 1 564.
/// </summary>
public class SeuilRecouvrementSoldeTests
{
    private static ResultatRegularisation Regul(int millesime, string saisieJson)
    {
        var s = JsonDocument.Parse(saisieJson).RootElement;
        var foyer = SaisieCases.Construire(s, millesime);
        return ImpotFoyer.Calculer(foyer, FabriqueParametres.Foyer(millesime)).PrelevementSource!.Regularisation;
    }

    private static ResultatRegularisation Seul(int millesime, int hv) => Regul(millesime, $$"""{"Situation":"C","0DA":1980,"1AJ":30000,"8HV":{{hv}}}""");

    [Theory]
    [InlineData(2024, 1588, 1, 0)]
    [InlineData(2024, 1588, 6, 0)]
    [InlineData(2024, 1588, 11, 0)]
    [InlineData(2024, 1588, 12, 12)]
    [InlineData(2024, 1588, 13, 13)]
    [InlineData(2024, 1588, 20, 20)]
    [InlineData(2025, 1564, 6, 0)]
    [InlineData(2025, 1564, 11, 0)]
    [InlineData(2025, 1564, 12, 12)]
    public void Solde_d_impot_seul_non_recouvre_sous_12_euros_recouvre_des_12(int millesime, int impot, int solde, int attendu)
    {
        var r = Seul(millesime, impot - solde);
        Assert.Equal(attendu, r.MontantRestantAPayerTotal);
        Assert.Equal(solde, r.MontantAPayer); // le solde de l'impôt (NAPTIRNET) reste affiché
        Assert.Equal(0m, r.MontantRembourse);
    }

    [Fact]
    public void Le_seuil_s_applique_au_total_impot_et_prelevements_sociaux_ensemble()
    {
        // IR net 6 + PS 121 : 127 (S12b) ; IR net -10 + PS 121 : compensation, 111 (S12c).
        Assert.Equal(127m, Regul(2024, """{"Situation":"C","0DA":1980,"1AJ":30000,"4BE":1000,"8HV":1693}""").MontantRestantAPayerTotal);
        var c = Regul(2024, """{"Situation":"C","0DA":1980,"1AJ":30000,"4BE":1000,"8HV":1709}""");
        Assert.Equal(111m, c.MontantRestantAPayerTotal);
        Assert.Equal(0m, c.MontantRembourse);
        // IR net 0 + PS nets 6 (acomptes 8HW 115) : 0 (S12e).
        Assert.Equal(0m, Regul(2024, """{"Situation":"C","0DA":1980,"1AJ":30000,"4BE":1000,"8HV":1699,"8HW":115}""").MontantRestantAPayerTotal);
    }

    [Fact]
    public void Le_seuil_s_applique_apres_un_credit_d_impot_et_apres_l_avance_8EA()
    {
        Assert.Equal(0m, Regul(2024, """{"Situation":"C","0DA":1980,"1AJ":30000,"7DB":3164}""").MontantRestantAPayerTotal);
        Assert.Equal(0m, Regul(2024, """{"Situation":"C","0DA":1980,"1AJ":30000,"8HV":1588,"8EA":6}""").MontantRestantAPayerTotal);
    }

    [Fact]
    public void Une_restitution_n_a_aucun_seuil()
    {
        var r = Seul(2024, 1594);
        Assert.Equal(6m, r.MontantRembourse);
        Assert.Equal(0m, r.MontantRestantAPayerTotal);
    }

    [Fact]
    public void Sans_parametre_de_recouvrement_aucun_seuil_n_est_applique()
    {
        var s = JsonDocument.Parse("""{"Situation":"C","0DA":1980,"1AJ":30000,"8HV":1582}""").RootElement;
        var p = FabriqueParametres.Foyer(2024);
        var sans = new ParametresFoyer(p.Impot, p.RevenuImposable, p.Cehr, p.Cdhr, p.Categories, p.ReductionsCredits, p.Pas, p.Rattachement);
        Assert.Equal(6m, ImpotFoyer.Calculer(SaisieCases.Construire(s, 2024), sans).PrelevementSource!.Regularisation.MontantRestantAPayerTotal);
    }

    // Taux individualisé : impôt du conjoint faible sous 61 € ramené à 0 (V226). A = 60 n'est pas atteignable au pas de 1 € de salaire : 59, 61 et 62.
    [Theory]
    [InlineData(19366, 59, 0.0)]
    [InlineData(19376, 61, 0.3)]
    [InlineData(19386, 62, 0.3)]
    public void Taux_individualise_du_conjoint_faible_nul_si_son_impot_est_inferieur_a_61(int salaireConjoint, int impotConjoint, double tauxAttendu)
    {
        var s = JsonDocument.Parse($$"""{"Situation":"M","0DA":1980,"0DB":1982,"1AJ":40000,"1BJ":{{salaireConjoint}},"8HV":0}""").RootElement;
        var r = ImpotFoyer.Calculer(SaisieCases.Construire(s, 2024), FabriqueParametres.Foyer(2024)).PrelevementSource!;
        var ligne = Assert.Single(r.Trace, l => l.Libelle.StartsWith("Taux individualisé — Conjoint faible : Impôt après décote", StringComparison.Ordinal));
        Assert.Equal(impotConjoint, ligne.Montant);
        Assert.Equal((decimal)tauxAttendu, r.Individualises!.TauxDeclarant2);
        var ramene = r.Trace.Count(l => l.Libelle.Contains("ramené à 0", StringComparison.Ordinal) && l.Libelle.Contains("Conjoint faible", StringComparison.Ordinal));
        Assert.Equal(impotConjoint < 61 ? 1 : 0, ramene);
    }

    [Fact]
    public void Aucune_ligne_ramene_a_0_quand_l_impot_du_conjoint_est_deja_nul()
    {
        var s = JsonDocument.Parse("""{"Situation":"M","0DA":1980,"0DB":1982,"1AJ":40000,"1BJ":5000,"8HV":0}""").RootElement;
        var r = ImpotFoyer.Calculer(SaisieCases.Construire(s, 2024), FabriqueParametres.Foyer(2024)).PrelevementSource!;
        var ligne = Assert.Single(r.Trace, l => l.Libelle.StartsWith("Taux individualisé — Conjoint faible : Impôt après décote", StringComparison.Ordinal));
        Assert.Equal(0m, ligne.Montant);
        Assert.DoesNotContain(r.Trace, l => l.Libelle.Contains("ramené à 0", StringComparison.Ordinal) && l.Libelle.Contains("Conjoint faible", StringComparison.Ordinal));
    }
}
