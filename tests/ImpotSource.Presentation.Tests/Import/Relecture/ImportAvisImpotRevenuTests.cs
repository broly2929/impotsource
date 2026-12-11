using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Import de l'avis d'impôt sur le revenu dans le module Impôt sur le revenu (J39, passe B ; D58, D40) : la cible d'import de l'avis (hors des espaces des modules) écrit les reports d'un avis des revenus 2024 dans les cases 5GA à
/// 5GJ et 6PS / 6PT, et propose le revenu fiscal de référence d'un avis des revenus 2025 au champ de la zone « Ma situation » du module Taxe foncière ; marque « importé, à vérifier », confirmation de chaque remplacement, aucune
/// écriture dans le module Location meublée, fichier du foyer identique à la saisie manuelle. PDF fictifs générés en mémoire (montants inventés).
/// </summary>
public class ImportAvisImpotRevenuTests
{
    private const string Marque = "importé, à vérifier";

    private static LigneRelecture Ligne(RelectureImport r, string poste) => r.Lignes.Single(l => l.PosteId == poste);

    // --- La commande du module ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Sans_foyer_ouvert_la_commande_est_inactive_avec_son_infobulle_et_n_ouvre_rien()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var ir = coquille.Modules.OfType<ModuleIr>().Single();

        Assert.False(ir.PeutImporterAvis);
        Assert.Equal("Aucun foyer ouvert : ouvrez ou créez un foyer avant d'importer une déclaration ou un avis d'impôt.", ir.InfobulleImporterAvis);
        Assert.False(await ir.ImporterAvisAsync());
    }

    [Fact]
    public void Avec_un_foyer_ouvert_la_commande_est_active_avec_l_infobulle_de_son_effet_et_le_signale()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var ir = coquille.Modules.OfType<ModuleIr>().Single();
        var signaux = new List<string?>();
        ir.PropertyChanged += (_, e) => signaux.Add(e.PropertyName);

        coquille.AttacherDocument(new Enregistrement.StockageMemoire(), new Enregistrement.CompteSimule("alice"), new Enregistrement.DialoguesScriptes());

        Assert.True(ir.PeutImporterAvis);
        Assert.Equal(
            "Lit une déclaration de revenus ou un avis d'impôt sur le revenu au format PDF, vous montre les valeurs lues, puis complète les champs que vous cochez ; un avis de l'année propose des cases, jamais cochées d'office ; rien n'est écrit avant « Appliquer », aucune copie du PDF n'est conservée.",
            ir.InfobulleImporterAvis);
        Assert.Contains(nameof(ModuleIr.PeutImporterAvis), signaux);
        Assert.Contains(nameof(ModuleIr.InfobulleImporterAvis), signaux);
    }

    [Fact]
    public void Le_libelle_du_bouton_est_celui_de_la_consigne()
    {
        // J54 (D73) : un seul bouton pour la déclaration et l'avis ; même forme que « Importer une liasse ou un bilan (PDF)… » (constante, version « _ », nom accessible).
        Assert.Equal("Importer une déclaration ou un avis d'impôt (PDF)…", TextesImportAvisImpotRevenu.LibelleImporterAvis);
        Assert.Equal("_Importer une déclaration ou un avis d'impôt (PDF)…", TextesImportAvisImpotRevenu.BoutonImporterAvis);
    }

    // --- Avis des revenus 2024 : les reports sont écrits dans les cases de l'IR, à vérifier --------------------------------------------------------

    [Fact]
    public async Task Un_avis_2024_ecrit_les_deficits_dans_5GA_a_5GJ_et_les_plafonds_dans_6PS_et_6PT_avec_la_marque()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());

        Assert.True(await b.Importer());

        var attendu = new Dictionary<string, string>
        {
            ["5GA"] = "100", ["5GB"] = "200", ["5GC"] = "300", ["5GD"] = "400", ["5GE"] = "500", ["5GF"] = "600", ["5GG"] = "700", ["5GH"] = "800", ["5GI"] = "900", ["5GJ"] = "1000",
            ["6PS"] = "10000", ["6PT"] = "7000",
        };
        foreach (var (code, texte) in attendu)
        {
            Assert.Equal(texte, b.Vm.Formulaire[code].Texte);
            Assert.Equal(Marque, b.Vm.Formulaire[code].LibelleAVerifier);
            Assert.True(b.Vm.Formulaire[code].AVerifier);
        }

        Assert.True(b.Document.Modifie);
    }

    [Fact]
    public async Task Un_avis_2024_ne_touche_aucune_autre_case_ni_le_module_Taxe_fonciere_ni_le_module_Location_meublee()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());

        Assert.True(await b.Importer());

        var ecrites = b.Vm.Formulaire.Champs.Where(c => !c.EstVide && c.Code != "Situation").Select(c => c.Code).Order().ToArray();
        Assert.Equal(["5GA", "5GB", "5GC", "5GD", "5GE", "5GF", "5GG", "5GH", "5GI", "5GJ", "6PS", "6PT"], ecrites);
        Assert.True(b.Tf.EstVide);
        Assert.Empty(b.Lmnp.Biens);
    }

    [Fact]
    public async Task La_relecture_d_un_avis_2024_porte_le_titre_lisible_et_ne_montre_que_les_reports_applicables_a_verifier_et_cochees()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());

        await b.Importer();

        var r = b.Relecture;
        Assert.Equal("Avis d'impôt sur le revenu 2025 (revenus 2024)", r.Titre);
        Assert.Equal("Revenus 2024", r.MillesimeAffiche);
        Assert.Equal(12, r.LignesAffichees.Count);
        Assert.All(r.LignesAffichees, l => Assert.True(l.Retenir, l.PosteId));
        Assert.All(r.LignesAffichees, l => Assert.Equal(NiveauConfiance.AVerifier, l.Confiance));
        Assert.True(Ligne(r, "rfr").EstControleSeul);
        Assert.True(r.ADeChoix is false);
    }

    [Fact]
    public async Task Un_avis_2024_sans_plafond_n_ecrit_que_les_deficits()
    {
        var b = new ImportAvisImpotRevenuBanc();
        var avis = ImportAvisImpotRevenuBanc.Avis2024();
        avis.PlafondVide = true;
        b.Preparer(avis.Pdf());

        Assert.True(await b.Importer());

        Assert.Equal("100", b.Vm.Formulaire["5GA"].Texte);
        Assert.True(b.Vm.Formulaire["6PS"].EstVide);
        Assert.True(b.Vm.Formulaire["6PT"].EstVide);
    }

    [Fact]
    public async Task Un_remplacement_d_une_valeur_differente_est_confirme_et_un_refus_laisse_la_case_et_n_ecrit_pas_la_marque()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Vm.Formulaire["5GD"].Texte = "300";
        b.Dialogues.ConfirmationsRemplacement.Enqueue(false);
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());

        Assert.True(await b.Importer());

        var remplacement = Assert.Single(b.Dialogues.RemplacementsPresentes);
        Assert.Equal(b.Vm.Formulaire["5GD"].Libelle, remplacement.Champ);
        Assert.Equal("300", remplacement.Ancienne);
        Assert.Equal("400", remplacement.Nouvelle);
        Assert.Equal("300", b.Vm.Formulaire["5GD"].Texte);
        Assert.False(b.Vm.Formulaire["5GD"].AVerifier);
        Assert.Equal("100", b.Vm.Formulaire["5GA"].Texte);
    }

    [Fact]
    public async Task Un_remplacement_confirme_ecrit_la_nouvelle_valeur_avec_la_marque()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Vm.Formulaire["5GD"].Texte = "300";
        b.Dialogues.ConfirmationsRemplacement.Enqueue(true);
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());

        Assert.True(await b.Importer());

        Assert.Equal("400", b.Vm.Formulaire["5GD"].Texte);
        Assert.True(b.Vm.Formulaire["5GD"].AVerifier);
    }

    [Fact]
    public async Task Une_valeur_identique_n_est_ni_confirmee_ni_ecrite_ni_marquee()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Vm.Formulaire["5GD"].Texte = "400";
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());

        Assert.True(await b.Importer());

        Assert.Empty(b.Dialogues.RemplacementsPresentes);
        Assert.Equal("400", b.Vm.Formulaire["5GD"].Texte);
        Assert.False(b.Vm.Formulaire["5GD"].AVerifier);
        Assert.True(b.Vm.Formulaire["5GE"].AVerifier);
    }

    [Fact]
    public async Task L_annulation_de_la_relecture_ne_change_rien()
    {
        var b = new ImportAvisImpotRevenuBanc();
        var avant = b.Serialise();
        var modifie = b.Document.Modifie;
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf(), appliquer: false);

        Assert.False(await b.Importer());

        // La relecture a bien été montrée (des lignes cochées), puis annulée : aucun effet.
        Assert.Equal(12, b.Relecture.NombreRetenues);
        Assert.Equal(avant, b.Serialise());
        Assert.Equal(modifie, b.Document.Modifie);
        Assert.Empty(b.Dialogues.RemplacementsPresentes);
        Assert.All(b.Vm.Formulaire.Champs, c => Assert.False(c.AVerifier, c.Code));
    }

    [Fact]
    public async Task Le_fichier_du_foyer_importe_est_identique_octet_pour_octet_a_la_saisie_manuelle_des_memes_valeurs()
    {
        var importe = new ImportAvisImpotRevenuBanc();
        importe.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());
        Assert.True(await importe.Importer());

        var manuel = new ImportAvisImpotRevenuBanc();
        var codes = new[] { "5GA", "5GB", "5GC", "5GD", "5GE", "5GF", "5GG", "5GH", "5GI", "5GJ" };
        for (var i = 0; i < codes.Length; i++)
        {
            manuel.Vm.Formulaire[codes[i]].Texte = (100 * (i + 1)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        manuel.Vm.Formulaire["6PS"].Texte = "10000";
        manuel.Vm.Formulaire["6PT"].Texte = "7000";

        Assert.Equal(manuel.Serialise(), importe.Serialise());
        Assert.DoesNotContain("importé", importe.Texte(), StringComparison.Ordinal);
    }

    // --- Avis des revenus 2025 : le revenu fiscal de référence est proposé à la taxe foncière ----------------------------------------------------------

    [Fact]
    public async Task Un_avis_2025_propose_le_revenu_fiscal_de_reference_au_champ_de_la_zone_Ma_situation_de_la_taxe_fonciere_avec_la_marque()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif().Pdf());

        Assert.True(await b.Importer());

        var r = b.Relecture;
        Assert.Equal("Avis d'impôt sur le revenu 2026 (revenus 2025)", r.Titre);
        var rfr = Ligne(r, "rfr");
        Assert.Equal(NiveauConfiance.Lu, rfr.Confiance);
        Assert.True(rfr.Retenir);
        Assert.Equal("45678", b.Tf.Situation.Rfr.Texte);
        Assert.True(b.Tf.Situation.Rfr.AVerifier);
        Assert.Equal(Marque, b.Tf.Situation.Rfr.LibelleAVerifier);
        Assert.Equal(string.Empty, b.Tf.MentionOrigineReprise);
        // L'avis 2025 n'écrit que la taxe foncière : le document est tout de même modifié (à enregistrer).
        Assert.True(b.Document.Modifie);
    }

    [Fact]
    public async Task Un_avis_2025_n_ecrit_jamais_les_parts_les_reports_ni_une_case_de_l_IR_ni_le_module_Location_meublee()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif().Pdf());

        Assert.True(await b.Importer());

        Assert.True(b.Tf.Situation.Parts.EstVide);
        Assert.All(b.Vm.Formulaire.Champs.Where(c => c.Code != "Situation"), c => Assert.True(c.EstVide, c.Code));
        Assert.Empty(b.Lmnp.Biens);
        var r = b.Relecture;
        // J54 (étape 2a, amendé) : l'avis de l'année propose désormais les salaires du détail des revenus, mais NON COCHÉS : sans geste de l'utilisateur, aucune case de l'impôt sur le revenu n'est écrite (assertion plus haut).
        Assert.Equal(["rfr", "detail-salaires-declarant-1", "detail-salaires-declarant-2"], r.LignesAffichees.Select(l => l.PosteId).Where(p => !p.StartsWith("detail-etat-", StringComparison.Ordinal)).ToArray());
        // Valeur en dur : cet avis fictif n'a ni ligne de déduction (1AK, 1BK « intitulé absent ») ni cadre de la situation lisible (Situation, 0CF).
        Assert.Equal(["detail-etat-1ak", "detail-etat-1bk", "detail-etat-situation", "detail-etat-0cf"], r.LignesAffichees.Select(l => l.PosteId).Where(p => p.StartsWith("detail-etat-", StringComparison.Ordinal)).ToArray());
        // J55 (amendé) : ce que l'avis ne donne pas (déduction, situation…) est dit sur des lignes visibles « non lue » ou « non proposée », jamais cochables.
        Assert.All(r.LignesAffichees.Where(l => l.PosteId.StartsWith("detail-etat-", StringComparison.Ordinal)), l =>
        {
            Assert.False(l.PeutRetenir, l.PosteId);
            Assert.Matches("^non (lue|proposée) : ", l.Motif);
        });
        Assert.False(Ligne(r, "detail-salaires-declarant-1").Retenir);
        Assert.False(Ligne(r, "detail-salaires-declarant-2").Retenir);
        Assert.True(Ligne(r, "deficit-2022").EstControleSeul);
        Assert.True(Ligne(r, "plafond-declarant-1").EstControleSeul);
        Assert.Contains(r.Lignes, l => l.PosteId == "plafond-declarant-2");
    }

    [Fact]
    public async Task Un_revenu_fiscal_de_reference_different_deja_saisi_est_confirme_avant_d_etre_remplace()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Tf.Situation.Rfr.Texte = "40000";
        b.Dialogues.ConfirmationsRemplacement.Enqueue(false);
        b.Preparer(new AvisImpotRevenuFictif().Pdf());

        Assert.False(await b.Importer());

        var remplacement = Assert.Single(b.Dialogues.RemplacementsPresentes);
        Assert.Equal(b.Tf.Situation.Rfr.Libelle, remplacement.Champ);
        Assert.Equal("40000", remplacement.Ancienne);
        Assert.Equal("45678", remplacement.Nouvelle);
        Assert.Equal("40000", b.Tf.Situation.Rfr.Texte);
        Assert.False(b.Tf.Situation.Rfr.AVerifier);
    }

    [Fact]
    public async Task Un_revenu_fiscal_de_reference_different_confirme_est_remplace_avec_la_marque()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Tf.Situation.Rfr.Texte = "40000";
        b.Dialogues.ConfirmationsRemplacement.Enqueue(true);
        b.Preparer(new AvisImpotRevenuFictif().Pdf());

        Assert.True(await b.Importer());

        Assert.Equal("45678", b.Tf.Situation.Rfr.Texte);
        Assert.True(b.Tf.Situation.Rfr.AVerifier);
        Assert.Equal(string.Empty, b.Tf.MentionOrigineReprise);
    }

    [Fact]
    public async Task Un_avis_2025_d_un_seul_declarant_propose_le_meme_revenu_fiscal_de_reference_et_aucun_plafond_n_est_applicable()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif { DeuxDeclarants = false }.Pdf());

        Assert.True(await b.Importer());

        Assert.Equal("45678", b.Tf.Situation.Rfr.Texte);
        var r = b.Relecture;
        // J54 (étape 2a, amendé) : les salaires du détail des revenus sont proposés, non cochés.
        Assert.Equal(["rfr", "detail-salaires-declarant-1", "detail-salaires-declarant-2"], r.LignesAffichees.Select(l => l.PosteId).Where(p => !p.StartsWith("detail-etat-", StringComparison.Ordinal)).ToArray());
        // Valeur en dur : cet avis fictif n'a ni ligne de déduction (1AK, 1BK « intitulé absent ») ni cadre de la situation lisible (Situation, 0CF).
        Assert.Equal(["detail-etat-1ak", "detail-etat-1bk", "detail-etat-situation", "detail-etat-0cf"], r.LignesAffichees.Select(l => l.PosteId).Where(p => p.StartsWith("detail-etat-", StringComparison.Ordinal)).ToArray());
        // J55 (amendé) : ce que l'avis ne donne pas (déduction, situation…) est dit sur des lignes visibles « non lue » ou « non proposée », jamais cochables.
        Assert.All(r.LignesAffichees.Where(l => l.PosteId.StartsWith("detail-etat-", StringComparison.Ordinal)), l =>
        {
            Assert.False(l.PeutRetenir, l.PosteId);
            Assert.Matches("^non (lue|proposée) : ", l.Motif);
        });
        Assert.False(Ligne(r, "detail-salaires-declarant-1").Retenir);
        Assert.True(Ligne(r, "plafond-declarant-1").EstControleSeul);
        Assert.True(Ligne(r, "plafond-declarant-2").EstControleSeul);
        Assert.True(b.Vm.Formulaire["6PS"].EstVide);
        Assert.True(b.Vm.Formulaire["6PT"].EstVide);
    }

    [Fact]
    public async Task Un_revenu_fiscal_de_reference_identique_n_est_ni_confirme_ni_marque()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Tf.Situation.Rfr.Texte = "45678";
        b.Preparer(new AvisImpotRevenuFictif().Pdf());

        Assert.False(await b.Importer());

        // La ligne est proposée (cochée), mais la valeur est déjà celle du champ : ni confirmation, ni écriture, ni marque.
        Assert.True(Ligne(b.Relecture, "rfr").Retenir);
        Assert.Empty(b.Dialogues.RemplacementsPresentes);
        Assert.False(b.Tf.Situation.Rfr.AVerifier);
    }

    [Fact]
    public async Task Le_fichier_du_foyer_d_un_avis_2025_est_identique_a_la_saisie_manuelle_du_revenu_fiscal_de_reference()
    {
        var importe = new ImportAvisImpotRevenuBanc();
        importe.Preparer(new AvisImpotRevenuFictif().Pdf());
        Assert.True(await importe.Importer());

        var manuel = new ImportAvisImpotRevenuBanc();
        manuel.Tf.Situation.Rfr.Texte = "45678";

        Assert.Equal(manuel.Serialise(), importe.Serialise());
        Assert.DoesNotContain("importé", importe.Texte(), StringComparison.Ordinal);
    }

    // --- Refus : rien n'est écrit -----------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Un_avis_d_une_autre_annee_est_refuse_en_citant_l_annee_lue_et_rien_n_est_ecrit()
    {
        var b = new ImportAvisImpotRevenuBanc();
        var avant = b.Serialise();
        b.Preparer(new AvisImpotRevenuFictif { Annee = 2023 }.Pdf());

        Assert.False(await b.Importer());

        Assert.StartsWith("Cet avis est celui des revenus 2023 : ", Assert.Single(b.Dialogues.Erreurs), StringComparison.Ordinal);
        Assert.Equal(MotifImport.MillesimeDifferent, b.Document.DerniereErreurImport!.Motif);
        Assert.Empty(b.Dialogues.RelecturesRecues);
        Assert.Equal(avant, b.Serialise());
    }

    [Fact]
    public async Task Un_autre_document_est_refuse_et_rien_n_est_ecrit()
    {
        var b = new ImportAvisImpotRevenuBanc();
        var avant = b.Serialise();
        // J54 (D73) : un document d'un autre type connu (liasse, déclaration…) est refusé en nommant son bouton (RefusNommesParBoutonTests) ; un PDF inconnu garde ce message.
        b.Preparer(PdfDeTest.Creer(["Texte quelconque", "sans aucun repère connu"]));

        Assert.False(await b.Importer());

        Assert.Equal("Ce document n'est pas un avis d'impôt sur le revenu : aucun nombre n'a été lu.", Assert.Single(b.Dialogues.Erreurs));
        Assert.Equal(MotifImport.DocumentNonReconnu, b.Document.DerniereErreurImport!.Motif);
        Assert.Equal(avant, b.Serialise());
    }

    // --- J53 étape 4 : une phrase dit ce que l'avis fait et ne fait pas (constat de la recette 0.40.0 ; amendée en J54 étape 2a : l'avis propose aussi des cases de l'impôt sur le revenu, non cochées) ---------------------------------------------

    private const string PhraseAvisDeLAnnee =
        "Cet avis propose des cases : le revenu fiscal de référence et le nombre de parts au module Taxe foncière (comparés au calcul du module Impôt sur le revenu), et des cases de l'impôt sur le revenu, non cochées, à vérifier une à une ; l'impôt de l'avis est lu sans être comparé. Après « Appliquer », un contrôle de bouclage compare le revenu imposable et l'impôt avant réductions recalculés avec votre saisie à ceux de l'avis. La déclaration de revenus reste le document le plus complet à importer.";

    [Fact]
    public async Task La_relecture_d_un_avis_2025_porte_une_phrase_unique_sur_ce_qui_est_fait_et_ce_qui_ne_l_est_pas()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif().Pdf());

        await b.Importer();

        Assert.Equal(PhraseAvisDeLAnnee, b.Relecture.Rappels[0]);
        Assert.Single(b.Relecture.Rappels, r => r == PhraseAvisDeLAnnee);
    }

    [Fact]
    public async Task La_relecture_d_un_avis_2024_ne_porte_pas_cette_phrase()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf());

        await b.Importer();

        Assert.DoesNotContain(PhraseAvisDeLAnnee, b.Relecture.Rappels);
    }
}
