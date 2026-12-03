using ImpotSource.Presentation.Modules.Ir.Phrases;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Cas ouverts de D50 (J30). V147 (versements d'épargne retraite sans plafond) : refus ou calcul comme le simulateur officiel 2026 (D51, J31, option (b) ; cas V147A à V147Q). V148 (intérêts sans 2BH ni 2CK) :
/// constat du moteur. Foyers fictifs ; résultats du simulateur officiel 2026 (consulté le 2026-12-03) dans docs/fiscal/a-verifier-simulateur.md.
/// </summary>
public class ParcoursIrCasOuvertsTests
{
    private static (decimal Rni, decimal Impot, decimal Ps, decimal Rfr) Calculer(params (string Code, string Texte)[] saisie)
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Outils.Remplir(vm, [("Situation", "C"), ("0DA", "1990"), ("1AJ", "30000"), .. saisie]);
        Assert.True(vm.EstCalcule, vm.MessageEtat);
        var r = vm.Resultat!;
        return (r.Ligne(ClesResultat.RevenuNetImposable).Valeur, r.Ligne(ClesResultat.ImpotNet).Valeur, r.Ligne(ClesResultat.PrelevementsSociaux).Valeur, r.Ligne(ClesResultat.Rfr).Valeur);
    }

    [Fact]
    public void V147_sans_6NS_le_moteur_donne_le_revenu_et_l_impot_du_simulateur()
    {
        var (rni, impot, _, _) = Calculer();
        Assert.Equal(27000m, rni);
        Assert.Equal(1564m, impot);
    }

    private const string M1 = "Le calcul n'est pas fait : vos versements sur un plan d'épargne retraite sont saisis sans la limite de leur déduction (plafond de déduction). Indiquez cette limite telle qu'elle est imprimée sur votre déclaration préremplie, dans la rubrique épargne retraite (case 6PS).";
    private const string M2 = "Le calcul n'est pas fait : les versements de votre conjoint ou partenaire sur un plan d'épargne retraite sont saisis sans la limite de leur déduction (plafond de déduction). Indiquez sa limite telle qu'elle est imprimée sur votre déclaration préremplie, dans la rubrique épargne retraite (case 6PT).";
    private const string M3 = "Le calcul n'est pas fait : la mise en commun des limites de déduction du couple est demandée (mutualisation des plafonds, case 6QR) sans les deux limites (plafonds de déduction). Indiquez la vôtre et celle de votre conjoint ou partenaire, telles qu'elles sont imprimées sur votre déclaration préremplie, dans la rubrique épargne retraite (cases 6PS et 6PT).";

    private static MainViewModel Essayer(bool couple, params (string Code, string Texte)[] saisie)
    {
        var (vm, _) = OutilsParcours.Nouveau();
        (string, string)[] socle = couple
            ? [("Situation", "M"), ("0DA", "1990"), ("0DB", "1991"), ("1AJ", "30000"), ("1BJ", "20000")]
            : [("Situation", "C"), ("0DA", "1990"), ("1AJ", "30000")];
        Outils.Remplir(vm, [.. socle, .. saisie]);
        return vm;
    }

    private static void VerifierRefus(MainViewModel vm, params string[] messages)
    {
        Assert.True(vm.EstRefuse, vm.MessageEtat);
        Assert.Null(vm.Resultat);
        Assert.Equal(string.Join(" ", messages), vm.MessageRefus);
        Assert.Equal(messages, vm.MessagesRefusMoteur);
        var phrases = ResultatEnPhrases.Construire(vm.Resultat, OutilsParcours.Annee, vm.MessagesRefusMoteur);
        Assert.False(phrases.EstCalcule);
        Assert.Equal(messages, phrases.Phrases.Select(x => x.Texte).ToArray());
        Assert.DoesNotContain(ResultatEnPhrases.PhraseNeutre, phrases.Phrases.Select(x => x.Texte));
    }

    private static void VerifierCalcul(MainViewModel vm, decimal rnicol, decimal? idrs2, decimal iinetir, decimal revkire)
    {
        Assert.True(vm.EstCalcule, vm.MessageEtat);
        var r = vm.Resultat!;
        Assert.Equal(rnicol, r.Ligne(ClesResultat.RevenuNetImposable).Valeur);
        if (idrs2 is { } d)
        {
            Assert.Equal(d, r.Ligne(ClesResultat.DroitsSimples).Valeur);
        }

        Assert.Equal(iinetir, r.Ligne(ClesResultat.ImpotNet).Valeur);
        Assert.Equal(revkire, r.Ligne(ClesResultat.Rfr).Valeur);
        Assert.Empty(vm.MessagesRefusMoteur);
    }

    [Fact]
    public void V147A_versement_6NS_sans_plafond_6PS_le_calcul_est_refuse_comme_au_simulateur_M1()
        => VerifierRefus(Essayer(false, ("6NS", "2000")), M1);

    [Fact]
    public void V147H_6PS_laisse_vide_vaut_une_case_absente_M1()
        => VerifierRefus(Essayer(false, ("6NS", "2000"), ("6PS", "")), M1);

    [Fact]
    public void V147C_versement_6NT_sans_plafond_6PT_le_calcul_est_refuse_M2()
        => VerifierRefus(Essayer(true, ("6NT", "2000")), M2);

    [Fact]
    public void V147F_mise_en_commun_et_6PS_manquant_M3_prime()
        => VerifierRefus(Essayer(true, ("6NS", "2000"), ("6PT", "4000"), ("6QR", "oui")), M3);

    [Fact]
    public void V147G_6NS_sans_6PS_avec_6PT_sans_mise_en_commun_M1()
        => VerifierRefus(Essayer(true, ("6NS", "2000"), ("6PT", "4000")), M1);

    [Fact]
    public void V147J_mise_en_commun_et_6PT_manquant_M3()
        => VerifierRefus(Essayer(true, ("6NS", "2000"), ("6PS", "1000"), ("6QR", "oui")), M3);

    [Fact]
    public void V147N_mise_en_commun_seule_M3()
        => VerifierRefus(Essayer(true, ("6QR", "oui")), M3);

    [Fact]
    public void V147P_deux_plafonds_manquants_sans_mise_en_commun_M1_puis_M2()
        => VerifierRefus(Essayer(true, ("6NS", "2000"), ("6NT", "1000")), M1, M2);

    [Fact]
    public void V147B_versement_6NS_avec_plafond_6PS_donne_le_revenu_et_l_impot_du_simulateur()
        => VerifierCalcul(Essayer(false, ("6NS", "2000"), ("6PS", "4710")), 25000m, 1474m, 1244m, 27000m);

    [Fact]
    public void V147D_plafond_6PS_saisi_a_0_calcule_sans_deduction()
        => VerifierCalcul(Essayer(false, ("6NS", "2000"), ("6PS", "0")), 27000m, 1694m, 1564m, 27000m);

    [Fact]
    public void V147E_plafond_6PT_saisi_a_0_calcule_sans_deduction()
        => VerifierCalcul(Essayer(true, ("6NT", "2000"), ("6PT", "0")), 45000m, 2398m, 2000m, 45000m);

    [Fact]
    public void V147I_deux_versements_avec_deux_plafonds()
        => VerifierCalcul(Essayer(true, ("6NS", "2000"), ("6PS", "3000"), ("6NT", "1000"), ("6PT", "4000")), 42000m, 2068m, 1521m, 45000m);

    [Fact]
    public void V147K_mise_en_commun_avec_les_deux_plafonds()
        => VerifierCalcul(Essayer(true, ("6NS", "2000"), ("6PS", "1000"), ("6PT", "4000"), ("6QR", "oui")), 43000m, 2178m, 1681m, 45000m);

    [Fact]
    public void V147L_mise_en_commun_avec_un_plafond_saisi_a_0()
        => VerifierCalcul(Essayer(true, ("6NS", "2000"), ("6PS", "1000"), ("6PT", "0"), ("6QR", "oui")), 44000m, 2288m, 1840m, 45000m);

    [Fact]
    public void V147M_plafond_6PS_sans_versement_calcule_sans_deduction()
        => VerifierCalcul(Essayer(false, ("6PS", "4710")), 27000m, 1694m, 1564m, 27000m);

    [Fact]
    public void V147O_versement_6NS_saisi_a_0_sans_plafond_calcule()
        => VerifierCalcul(Essayer(false, ("6NS", "0")), 27000m, 1694m, 1564m, 27000m);

    [Fact]
    public void V147Q_mise_en_commun_avec_deux_plafonds_sans_versement_calcule()
        => VerifierCalcul(Essayer(true, ("6PS", "1000"), ("6PT", "4000"), ("6QR", "oui")), 45000m, 2398m, 2000m, 45000m);

    [Fact]
    public void Un_autre_refus_du_moteur_garde_la_phrase_neutre_sans_message_de_plafond()
    {
        var vm = Essayer(false, ("5EY", "100"));
        Assert.True(vm.EstRefuse, vm.MessageEtat);
        Assert.Empty(vm.MessagesRefusMoteur);
        Assert.Equal(ResultatEnPhrases.PhraseNeutre, Assert.Single(ResultatEnPhrases.Construire(vm.Resultat, OutilsParcours.Annee, vm.MessagesRefusMoteur).Phrases).Texte);
    }

    [Fact]
    public void V148A_interets_2TR_sans_2BH_ni_2CK_le_moteur_donne_l_impot_les_prelevements_sociaux_et_le_revenu_fiscal_de_reference_du_simulateur()
    {
        var (_, impot, ps, rfr) = Calculer(("2TR", "1000"));
        Assert.Equal(1692m, impot);
        Assert.Equal(186m, ps);
        Assert.Equal(28000m, rfr);
    }

    [Fact]
    public void V148B_interets_2TR_avec_2BH_et_2CK_le_moteur_donne_l_impot_et_les_prelevements_sociaux_du_simulateur()
    {
        var (_, impot, ps, _) = Calculer(("2TR", "1000"), ("2BH", "1000"), ("2CK", "128"));
        Assert.Equal(1564m, impot);
        Assert.Equal(0m, ps);
    }
}
