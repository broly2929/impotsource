using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Rejeu de bout en bout du détail des revenus de l'avis du millésime (J54, étape 2a ; D73 partie 2) sur le banc d'import : les cases proposées arrivent <b>non cochées</b> ; rien n'est écrit sans « Appliquer » ; cochées et
/// appliquées, elles sont écrites avec la marque « importé, à vérifier ». Le module Location meublée du foyer et une résidence alternée saisie empêchent les propositions qu'ils rendent fausses. Foyer fictif.
/// </summary>
public class ImportDetailRevenusAvisImpotRevenuTests
{
    private const string Marque = "importé, à vérifier";

    private static readonly string[] CasesProposees = ["1AJ", "1BJ", "1BK", "5NI", "7EA", "7EC", "0CF", "Situation"];

    private static LigneRelecture Ligne(RelectureImport r, string code) => r.Lignes.Single(l => l.Code == code);

    private static void CocherTout(RelectureImport r)
    {
        foreach (var ligne in r.Lignes.Where(l => l.PeutRetenir))
        {
            ligne.Retenir = true;
        }
    }

    [Fact]
    public async Task Les_cases_du_detail_arrivent_non_cochees_avec_leur_motif_et_rien_n_est_ecrit_sans_appliquer()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(AvisImpotRevenuFictif.FoyerFictifJ54().Pdf(), appliquer: false);

        Assert.False(await b.Importer());

        var r = b.Relecture;
        foreach (var code in CasesProposees)
        {
            var ligne = Ligne(r, code);
            Assert.True(ligne.PeutRetenir, code);
            Assert.False(ligne.Retenir, code);
            Assert.Equal("à vérifier", ligne.ConfianceAffichee);
            Assert.NotEmpty(ligne.Motif);
        }

        Assert.Equal("45000", Ligne(r, "1AJ").Valeur);
        Assert.Equal("M", Ligne(r, "Situation").Valeur);
        Assert.Equal("2", Ligne(r, "0CF").Valeur);
        foreach (var code in new[] { "5GJ", "8HV", "8IV", "1AS", "0DA", "0DB" })
        {
            Assert.DoesNotContain(r.Lignes, l => l.Code == code);
        }

        // J55 (amendé) : la déduction égale au forfait n'a aucune case à saisir, mais la relecture le dit sur une ligne visible et non cochable, sans montant.
        var forfait = Ligne(r, "1AK");
        Assert.False(forfait.PeutRetenir);
        Assert.Equal("non proposée : déduction égale au forfait de 10 %, aucune case à saisir", forfait.Motif);

        Assert.True(b.Vm.Formulaire["1AJ"].EstVide);
        Assert.True(b.Vm.Formulaire["0CF"].EstVide);
        Assert.False(b.Document.Modifie);
    }

    [Fact]
    public async Task Cochees_et_appliquees_les_cases_sont_ecrites_avec_la_marque_importe_a_verifier()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(AvisImpotRevenuFictif.FoyerFictifJ54().Pdf(), CocherTout);

        Assert.True(await b.Importer());

        var attendu = new Dictionary<string, string>
        {
            ["1AJ"] = "45000", ["1BJ"] = "30000", ["1BK"] = "4000", ["5NI"] = "5000", ["7EA"] = "1", ["7EC"] = "1", ["0CF"] = "2", ["Situation"] = "M",
        };
        foreach (var (code, texte) in attendu)
        {
            Assert.Equal(texte, b.Vm.Formulaire[code].Texte);
            Assert.Equal(Marque, b.Vm.Formulaire[code].LibelleAVerifier);
        }

        foreach (var code in new[] { "1AK", "5GA", "5GJ", "8HV", "8IV", "1AS", "0DA", "0DB", "7EF", "8EA" })
        {
            Assert.True(b.Vm.Formulaire[code].EstVide, code);
        }

        Assert.True(b.Document.Modifie);
        Assert.Empty(b.Lmnp.Biens);
    }

    [Fact]
    public async Task Le_message_apres_appliquer_dit_que_des_cases_de_l_impot_sur_le_revenu_ont_ete_ecrites()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(AvisImpotRevenuFictif.FoyerFictifJ54().Pdf(), CocherTout);

        Assert.True(await b.Importer());

        Assert.Contains("Cases de l'impôt sur le revenu écrites, à vérifier.", b.Ir.MessageImport, StringComparison.Ordinal);
        Assert.DoesNotContain("Impôt sur le revenu inchangé", b.Ir.MessageImport, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Le_message_apres_appliquer_d_une_seule_case_de_l_impot_sur_le_revenu_dit_que_la_taxe_fonciere_est_inchangee()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(
            AvisImpotRevenuFictif.FoyerFictifJ54().Pdf(),
            r =>
            {
                // Le revenu fiscal de référence et les parts sont cochés d'office : on les décoche pour n'écrire qu'une case de l'impôt sur le revenu.
                Ligne(r, "tf.situation.rfr").Retenir = false;
                Ligne(r, "tf.situation.parts").Retenir = false;
                Ligne(r, "1AJ").Retenir = true;
            });

        Assert.True(await b.Importer());

        Assert.StartsWith("Avis appliqué : cases de l'impôt sur le revenu écrites, à vérifier. Taxe foncière inchangée. Contrôle :", b.Ir.MessageImport, StringComparison.Ordinal);
        Assert.Equal("45000", b.Vm.Formulaire["1AJ"].Texte);
        Assert.True(b.Vm.Formulaire["1BJ"].EstVide);
    }

    private const string BouclageEgal = "Contrôle : le revenu imposable et l'impôt avant réductions recalculés avec votre saisie sont ceux de l'avis.";

    private const string BouclageEcart =
        "Contrôle : l'impôt recalculé avec votre saisie diffère de celui de l'avis (revenu imposable ou impôt avant réductions) : votre saisie est sans doute incomplète. La déclaration de revenus est le document le plus complet à importer : utilisez le même bouton.";

    private const string BouclageNonEvaluable =
        "Contrôle : le revenu imposable et l'impôt avant réductions n'ont pas pu être comparés à ceux de l'avis (valeur non lue ou saisie incomplète). La déclaration de revenus est le document le plus complet à importer : utilisez le même bouton.";

    [Fact]
    public async Task Toutes_les_cases_cochees_et_la_saisie_completee_le_controle_de_bouclage_dit_que_l_impot_est_celui_de_l_avis()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Vm.Formulaire["0DA"].Texte = "1980";
        b.Vm.Formulaire["0DB"].Texte = "1982";
        b.Vm.Formulaire["5GJ"].Texte = "1000"; // le report des déficits n'est jamais proposé par l'avis : il fait partie du foyer fictif saisi
        b.Preparer(AvisImpotRevenuFictif.FoyerFictifJ54().Pdf(), CocherTout);

        Assert.True(await b.Importer());

        var resultat = b.Vm.Resultat!;
        Assert.Equal(68000m, resultat.Moteur.RevenuImposable.RevenuImposable);
        Assert.Equal(3652m, resultat.Moteur.Impot.ImpotApresDecote);
        Assert.EndsWith(BouclageEgal, b.Ir.MessageImport, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sans_le_report_des_deficits_saisi_le_controle_de_bouclage_signale_un_ecart()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Vm.Formulaire["0DA"].Texte = "1980";
        b.Vm.Formulaire["0DB"].Texte = "1982";
        b.Preparer(AvisImpotRevenuFictif.FoyerFictifJ54().Pdf(), CocherTout);

        Assert.True(await b.Importer());

        Assert.EndsWith(BouclageEcart, b.Ir.MessageImport, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Seules_les_salaires_cochees_le_controle_de_bouclage_signale_un_ecart()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Vm.Formulaire["Situation"].Texte = "M";
        b.Vm.Formulaire["0DA"].Texte = "1980";
        b.Vm.Formulaire["0DB"].Texte = "1982";
        b.Preparer(
            AvisImpotRevenuFictif.FoyerFictifJ54().Pdf(),
            r =>
            {
                Ligne(r, "1AJ").Retenir = true;
                Ligne(r, "1BJ").Retenir = true;
            });

        Assert.True(await b.Importer());

        Assert.EndsWith(BouclageEcart, b.Ir.MessageImport, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Une_saisie_incomplete_rend_le_controle_de_bouclage_non_evaluable_meme_si_seul_le_rfr_est_applique()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(AvisImpotRevenuFictif.FoyerFictifJ54().Pdf());

        Assert.True(await b.Importer());

        Assert.EndsWith(BouclageNonEvaluable, b.Ir.MessageImport, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_avis_2024_n_affiche_aucun_controle_de_bouclage_et_dit_en_tete_que_seuls_les_reports_sont_repris()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());

        Assert.True(await b.Importer());

        Assert.Equal(string.Empty, b.Ir.MessageImport);
        Assert.Equal(
            "Cet avis porte sur les revenus 2024 : seuls les reports (déficits des locations meublées, plafond d'épargne retraite) sont repris. Pour remplir vos revenus 2025, importez la déclaration ou l'avis 2026.",
            b.Relecture.Rappels[0]);
        Assert.Single(b.Relecture.Rappels, r => r.StartsWith("Cet avis", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Un_logement_dans_le_module_Location_meublee_empeche_de_proposer_5NI()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Lmnp.AjouterBien();
        b.Preparer(AvisImpotRevenuFictif.FoyerFictifJ54().Pdf(), CocherTout);

        Assert.True(await b.Importer());

        var ligne = Ligne(b.Relecture, "5NI");
        Assert.False(ligne.PeutRetenir);
        Assert.StartsWith("non proposée : un logement existe déjà dans la Location meublée", ligne.Erreur, StringComparison.Ordinal);
        Assert.True(b.Vm.Formulaire["5NI"].EstVide);
        Assert.Equal("45000", b.Vm.Formulaire["1AJ"].Texte);
    }

    [Fact]
    public async Task Une_residence_alternee_saisie_empeche_de_proposer_la_scolarite()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Vm.Formulaire["0CH"].Texte = "1";
        b.Preparer(AvisImpotRevenuFictif.FoyerFictifJ54().Pdf(), CocherTout);

        Assert.True(await b.Importer());

        foreach (var code in new[] { "7EA", "7EC" })
        {
            var ligne = Ligne(b.Relecture, code);
            Assert.False(ligne.PeutRetenir, code);
            Assert.StartsWith("non proposée : un enfant en résidence alternée est saisi", ligne.Erreur, StringComparison.Ordinal);
            Assert.True(b.Vm.Formulaire[code].EstVide, code);
        }
    }

    [Fact]
    public async Task Le_remplacement_d_une_valeur_saisie_est_confirme_et_un_refus_laisse_la_case()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Vm.Formulaire["1AJ"].Texte = "40000";
        b.Dialogues.ConfirmationsRemplacement.Enqueue(false);
        b.Preparer(AvisImpotRevenuFictif.FoyerFictifJ54().Pdf(), CocherTout);

        await b.Importer();

        Assert.Equal("40000", b.Vm.Formulaire["1AJ"].Texte);
        Assert.Equal("30000", b.Vm.Formulaire["1BJ"].Texte);
    }

    [Fact]
    public async Task Un_avis_2024_ne_propose_aucune_de_ces_cases()
    {
        var temoin = new ImportAvisImpotRevenuBanc();
        temoin.Preparer(AvisImpotRevenuFictif.FoyerFictifJ54().Pdf(), appliquer: false);
        await temoin.Importer();
        Assert.Contains(temoin.Relecture.Lignes, l => l.Code == "1AJ"); // témoin : l'avis 2025 propose la case

        var b = new ImportAvisImpotRevenuBanc();
        var avis = AvisImpotRevenuFictif.FoyerFictifJ54();
        avis.Annee = 2024;
        avis.Deficits.Clear();
        b.Preparer(avis.Pdf(), CocherTout);

        await b.Importer();

        foreach (var code in new[] { "1AJ", "1BJ", "1BK", "1AK", "5NI", "7EA", "7EC", "0CF", "Situation", "8EA" })
        {
            Assert.DoesNotContain(b.Relecture.Lignes, l => l.Code == code);
            Assert.True(b.Vm.Formulaire[code].EstVide || code == "Situation", code);
        }
    }
}
