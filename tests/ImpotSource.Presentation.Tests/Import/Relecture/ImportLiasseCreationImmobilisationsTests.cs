using ImpotSource.Core;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Import.Lecture;
using static ImpotSource.Presentation.Tests.Import.Relecture.BancImportBilanLmnp;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Création des immobilisations depuis l'import de la liasse 2033 (J53, étape 2a ; D60 point 5, amendement de D59) et correctifs des conditions du cumul (570) et de la dotation (522) (amendement de D56).
/// PDF fictifs générés en mémoire (foyer fictif G4 : terrain 18 000, construction 72 000, cumul 3 960, dotation 1 440).
/// </summary>
public class ImportLiasseCreationImmobilisationsTests
{
    private const string Marque = "importé, à vérifier";

    private const string DebutRemarque = "ajoutez dans l'onglet Logements vos immobilisations en choisissant leur nature";

    private static void ChoisirNouveau(RelectureImport r, string nom = "Studio du port")
    {
        r.Choix!.Selection = r.Choix.Options.Single();
        r.Choix.NomNouveau = nom;
        r.Choix.Confirme = true;
    }

    private static int Occurrences(string texte, string motif)
    {
        var n = 0;
        for (var i = texte.IndexOf(motif, StringComparison.Ordinal); i >= 0; i = texte.IndexOf(motif, i + motif.Length, StringComparison.Ordinal))
        {
            n++;
        }

        return n;
    }

    /// <summary>Tout le texte que l'écran de relecture peut afficher à l'utilisateur.</summary>
    private static string TextesAffiches(RelectureImport r) =>
        string.Join("\n", r.Lignes.Where(l => !l.EstControleSeul).SelectMany(l => new[] { l.Motif, l.Erreur ?? string.Empty }).Concat(r.Rappels).Concat(r.Remarques).Concat(r.Creations.SelectMany(c => new[] { c.Motif, c.PhraseACompleter })).Append(r.PhraseBlocage ?? string.Empty));

    // --- Remarque triplée (constat de la recette 0.40.0) ----------------------------------------------------------------------------------------------

    [Fact]
    public async Task Sur_un_nouveau_logement_la_remarque_des_immobilisations_a_ajouter_n_est_affichee_qu_une_fois()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r => ChoisirNouveau(r), appliquer: false);

        await b.Importer();

        Assert.Equal(1, Occurrences(TextesAffiches(b.Relecture), DebutRemarque));
    }

    [Fact]
    public async Task Sur_un_bilan_de_cabinet_seul_la_remarque_des_immobilisations_a_ajouter_n_est_affichee_qu_une_fois()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new BilanCabinetFictif().Pdf(), r => ChoisirNouveau(r), appliquer: false);

        await b.Importer();

        Assert.Equal(1, Occurrences(TextesAffiches(b.Relecture), DebutRemarque));
    }

    // --- Cumul 570 : autres lignes d'amortissement (V239) ------------------------------------------------------------------------------------------

    private static LiasseFictive LiasseAutreAmortissement(int code)
    {
        var liasse = new LiasseFictive();
        liasse.C[code] = "400";
        liasse.C[520] = "3 560";
        liasse.C[526] = "5 000";
        return liasse;
    }

    [Theory]
    [InlineData(495)]
    [InlineData(500)]
    [InlineData(530)]
    [InlineData(550)]
    public async Task Un_amortissement_de_fonds_commercial_incorporel_installations_ou_transport_lu_met_le_cumul_a_verifier(int code)
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp);
        b.Preparer(LiasseAutreAmortissement(code).Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        var cumul = Ligne(b.Relecture, "c-570");
        Assert.Equal(NiveauConfiance.AVerifier, cumul.Confiance);
        Assert.Contains(code.ToString(System.Globalization.CultureInfo.InvariantCulture), cumul.Motif, StringComparison.Ordinal);
        Assert.Contains("terrain et une construction", cumul.Motif, StringComparison.Ordinal);
        Assert.True(cumul.PeutRetenir);
    }

    [Theory]
    [InlineData(495)]
    [InlineData(500)]
    [InlineData(530)]
    [InlineData(550)]
    public async Task Un_amortissement_de_ces_lignes_non_lu_met_le_cumul_a_verifier_echec_ferme(int code)
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp);
        var liasse = new LiasseFictive();
        liasse.C[code] = "n/a";
        b.Preparer(liasse.Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        Assert.Equal(string.Empty, Ligne(b.Relecture, "c-" + code).Valeur);
        var cumul = Ligne(b.Relecture, "c-570");
        Assert.Equal(NiveauConfiance.AVerifier, cumul.Confiance);
        Assert.Contains("amortissement d'une autre ligne illisible : vérifiez le cumul", cumul.Motif, StringComparison.Ordinal);
        Assert.Contains(code.ToString(System.Globalization.CultureInfo.InvariantCulture), cumul.Motif, StringComparison.Ordinal);
    }

    // --- Dotation 522 : augmentation 432 (V238) -------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("1 000", "Aucune durée proposée : une entrée, une sortie ou une reprise a modifié la ligne Constructions pendant l'exercice ; la dotation n'est pas celle d'une année pleine.")]
    [InlineData("n/a", "Aucune durée proposée : la ligne 432 de la liasse n'a pas été lue.")]
    public async Task La_dotation_n_est_pas_proposee_si_les_augmentations_de_la_valeur_brute_des_constructions_ne_sont_pas_lues_a_zero(string montant432, string phrase)
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp);
        var liasse = new LiasseFictive();
        liasse.C[432] = montant432;
        b.Preparer(liasse.Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        var ligne = Ligne(b.Relecture, "c-522");
        Assert.False(ligne.PeutRetenir);
        Assert.Contains(phrase, ligne.Erreur, StringComparison.Ordinal);
        Assert.True(Ligne(b.Relecture, "c-570").PeutRetenir);
    }

    // --- « Saisie incomplète » : le logement, l'immobilisation et le champ sont nommés -----------------------------------------------------------

    [Fact]
    public void Le_message_de_saisie_incomplete_nomme_le_logement_l_immobilisation_et_le_champ_manquant()
    {
        var b = new BancImportBilanLmnp();
        var bien = b.Lmnp.AjouterBien();
        bien.Libelle.Texte = "Studio du port";
        var construction = bien.AjouterImmobilisation();
        construction.Libelle.Texte = "Constructions";
        construction.Nature = NatureImmobilisation.Construction;
        construction.Valeur.Texte = "72000";

        var erreur = Assert.Single(b.Lmnp.Erreurs, e => e.Contexte.Contains("Mise en service", StringComparison.Ordinal));

        Assert.Equal("Logement « Studio du port » — Immobilisation 1 « Constructions » — Mise en service", erreur.Contexte);
    }

    // --- Cases « Créer le terrain » et « Créer la construction » (D60 point 5) ----------------------------------------------------------------------------

    private static CreationImport Terrain(RelectureImport r) => r.Creations.Single(c => c.Code == CreationImport.CodeTerrain);

    private static CreationImport Construction(RelectureImport r) => r.Creations.Single(c => c.Code == CreationImport.CodeConstruction);

    private static void CocherLesDeux(RelectureImport r)
    {
        Terrain(r).Cochee = true;
        Construction(r).Cochee = true;
    }

    private static string Serialiser(BancImportBilanLmnp b) => b.Serialise();

    [Fact]
    public async Task Sur_un_nouveau_logement_les_deux_cases_sont_proposees_non_cochees_et_les_lignes_restent_non_cochables()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r => ChoisirNouveau(r), appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        Assert.Equal(["Créer le terrain", "Créer la construction"], r.Creations.Select(c => c.Libelle));
        Assert.All(r.Creations, c =>
        {
            Assert.True(c.Visible);
            Assert.True(c.Proposee);
            Assert.False(c.Cochee);
            Assert.Equal(string.Empty, c.Motif);
            Assert.Equal(string.Empty, c.PhraseACompleter);
        });
        Assert.All(new[] { "c-420", "c-430", "c-522" }, p => Assert.False(Ligne(r, p).PeutRetenir, p));
        Assert.True(Ligne(r, "c-570").PeutRetenir);
    }

    [Fact]
    public async Task Cocher_les_cases_rend_les_lignes_420_430_et_522_cochables_et_cochees()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            CocherLesDeux(r);
            Assert.True(Ligne(r, "c-420").PeutRetenir);
            Assert.True(Ligne(r, "c-420").Retenir);
            Assert.Equal("18000", Ligne(r, "c-420").Valeur);
            Assert.True(Ligne(r, "c-430").Retenir);
            Assert.Equal("72000", Ligne(r, "c-430").Valeur);
            var dotation = Ligne(r, "c-522");
            Assert.True(dotation.PeutRetenir);
            Assert.True(dotation.Retenir); // J55 (D74 partie 2) : cochée d'office, la durée exige toujours « Utiliser cette durée »
            Assert.Equal(NiveauConfiance.AVerifier, dotation.Confiance);
            Assert.Contains("Utiliser cette durée", dotation.Motif, StringComparison.Ordinal);
            Assert.DoesNotContain("Cochez-la", dotation.Motif, StringComparison.Ordinal);
            Assert.Equal(4, r.NombreRetenues);
        }, appliquer: false);

        await b.Importer();
    }

    [Fact]
    public async Task Rien_n_est_cree_avant_Appliquer_et_Annuler_ne_cree_rien()
    {
        var b = new BancImportBilanLmnp();
        var avant = Serialiser(b);
        var biensPendant = -1;
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            CocherLesDeux(r);
            biensPendant = b.Lmnp.Biens.Count;
        }, appliquer: false);

        Assert.False(await b.Importer());

        Assert.Equal(0, biensPendant);
        Assert.Empty(b.Lmnp.Biens);
        Assert.Equal(avant, Serialiser(b));
        Assert.False(b.Document.Modifie);
    }

    [Fact]
    public async Task Appliquer_avec_les_deux_cases_cree_le_logement_le_terrain_et_la_construction_sans_date_ni_duree_et_le_module_dit_ce_qui_manque()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            CocherLesDeux(r);
        });

        Assert.True(await b.Importer());

        var bien = Assert.Single(b.Lmnp.Biens);
        Assert.Equal(2, bien.Immobilisations.Count);
        var terrain = bien.Immobilisations[0];
        var construction = bien.Immobilisations[1];
        Assert.Equal((NatureImmobilisation.Terrain, "Terrain", "18000"), (terrain.Nature, terrain.Libelle.Texte, terrain.Valeur.Texte));
        Assert.Equal((NatureImmobilisation.Construction, "Constructions", "72000"), (construction.Nature, construction.Libelle.Texte, construction.Valeur.Texte));
        Assert.True(terrain.MiseEnService.EstVide);
        Assert.True(construction.MiseEnService.EstVide);
        Assert.True(construction.DureeAnnees.EstVide);
        Assert.Equal("1440", construction.DeductionDuree.Dotation.Texte); // J55 : dotation cochée d'office, la durée reste vide jusqu'à « Utiliser cette durée »
        Assert.Equal("3960", bien.CumulComptable.Texte);
        Assert.Equal(Marque, terrain.Valeur.LibelleAVerifier);
        Assert.Equal(Marque, construction.Valeur.LibelleAVerifier);
        Assert.True(b.Lmnp.EstIncomplet);
        Assert.StartsWith("Saisie incomplète", b.Lmnp.MessageEtat, StringComparison.Ordinal);
        Assert.Contains(b.Lmnp.Erreurs, e => e.Contexte.Contains("Studio du port", StringComparison.Ordinal) && e.Contexte.Contains("« Terrain »", StringComparison.Ordinal) && e.Contexte.Contains("Mise en service", StringComparison.Ordinal));
        Assert.Contains(b.Lmnp.Erreurs, e => e.Contexte.Contains("« Constructions »", StringComparison.Ordinal) && e.Contexte.Contains("Mise en service", StringComparison.Ordinal));
        Assert.Contains(b.Lmnp.Erreurs, e => e.Contexte.Contains("« Constructions »", StringComparison.Ordinal) && e.Contexte.Contains("Durée", StringComparison.Ordinal));
        Assert.DoesNotContain(b.Lmnp.Erreurs, e => e.Contexte.Contains("« Terrain »", StringComparison.Ordinal) && e.Contexte.Contains("Durée", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Le_fichier_du_foyer_apres_import_avec_creation_est_identique_a_la_meme_saisie_faite_a_la_main()
    {
        var importe = new BancImportBilanLmnp();
        importe.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            CocherLesDeux(r);
        });
        Assert.True(await importe.Importer());

        var manuel = new BancImportBilanLmnp();
        var bien = manuel.Lmnp.AjouterBien();
        bien.Libelle.Texte = "Studio du port";
        var t = bien.AjouterImmobilisation();
        t.Libelle.Texte = "Terrain";
        t.Nature = NatureImmobilisation.Terrain;
        t.Valeur.Texte = "18000";
        var c = bien.AjouterImmobilisation();
        c.Libelle.Texte = "Constructions";
        c.Nature = NatureImmobilisation.Construction;
        c.Valeur.Texte = "72000";
        bien.CumulComptable.Texte = "3960";

        Assert.Equal(manuel.Serialise(), importe.Serialise());
    }

    [Fact]
    public async Task Sans_case_cochee_seul_le_cumul_est_ecrit_aucune_immobilisation_n_est_creee()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r => ChoisirNouveau(r));

        Assert.True(await b.Importer());

        Assert.Equal(2, b.Relecture.Creations.Count);
        Assert.All(b.Relecture.Creations, c => Assert.False(c.Cochee));
        var bien = Assert.Single(b.Lmnp.Biens);
        Assert.Empty(bien.Immobilisations);
        Assert.Equal("3960", bien.CumulComptable.Texte);
    }

    [Fact]
    public async Task Une_seule_case_cochee_ne_cree_que_cette_immobilisation()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            Terrain(r).Cochee = true;
        });

        Assert.True(await b.Importer());

        var immo = Assert.Single(Assert.Single(b.Lmnp.Biens).Immobilisations);
        Assert.Equal(NatureImmobilisation.Terrain, immo.Nature);
        Assert.Equal("18000", immo.Valeur.Texte);
    }

    [Fact]
    public async Task Une_case_cochee_dont_la_ligne_est_decochee_ne_cree_rien()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            Terrain(r).Cochee = true;
            Ligne(r, "c-420").Retenir = false;
        });

        Assert.True(await b.Importer());

        Assert.Empty(Assert.Single(b.Lmnp.Biens).Immobilisations);
    }

    [Fact]
    public async Task Sur_un_logement_existant_sans_terrain_seule_la_case_du_terrain_est_montree_et_creer_ajoute_le_terrain_a_ce_logement()
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp, terrain: false);
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            Confirmer(r);
            Assert.True(Terrain(r).Visible);
            Assert.False(Construction(r).Visible);
            Assert.Contains("Créer le terrain", Ligne(r, "c-420").Erreur, StringComparison.Ordinal);
            Terrain(r).Cochee = true;
        });

        Assert.True(await b.Importer());

        Assert.Equal(2, bien.Immobilisations.Count);
        Assert.Equal(NatureImmobilisation.Terrain, bien.Immobilisations[1].Nature);
        Assert.Equal("18000", bien.Immobilisations[1].Valeur.Texte);
        Assert.Equal("72000", Immo(bien, NatureImmobilisation.Construction).Valeur.Texte);
    }

    [Fact]
    public async Task Un_logement_qui_a_deja_son_terrain_et_sa_construction_n_a_aucune_case()
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        Assert.Equal(2, b.Relecture.Creations.Count);
        Assert.All(b.Relecture.Creations, c => Assert.False(c.Visible));
        Assert.False(b.Relecture.ABlocCreations);
    }

    [Fact]
    public async Task Changer_de_logement_decoche_les_cases_et_retirer_la_confirmation_les_masque()
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp, terrain: false);
        var second = b.Lmnp.AjouterBien();
        second.Libelle.Texte = "Studio du port";
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            r.Choix!.Selection = r.Choix.Options[0];
            r.Choix.Confirme = true;
            Terrain(r).Cochee = true;
            Assert.True(Ligne(r, "c-420").Retenir);
            r.Choix.Selection = r.Choix.Options[1];
            Assert.False(Terrain(r).Visible);
            Assert.False(Terrain(r).Cochee);
            r.Choix.Confirme = true;
            Assert.True(Terrain(r).Visible);
            Assert.False(Terrain(r).Cochee);
            Assert.True(Construction(r).Visible);
            Terrain(r).Cochee = true;
            r.Choix.Confirme = false;
            Assert.False(Terrain(r).Visible);
            Assert.False(Terrain(r).Cochee);
        }, appliquer: false);

        await b.Importer();
    }

    // --- Conditions de proposition (fiche du verificateur-fiscal du 2026-12-09, V236) --------------------------------------------------------------

    [Theory]
    [InlineData("420", "0")]
    [InlineData("420", "n/a")]
    [InlineData("422", "500")]
    [InlineData("422", "n/a")]
    [InlineData("424", "500")]
    [InlineData("510", "500")]
    [InlineData("512", "500")]
    [InlineData("512", "n/a")]
    public async Task Le_terrain_n_est_pas_propose_si_420_n_est_pas_positif_ou_si_une_ligne_du_terrain_n_est_pas_lue_a_zero_et_la_raison_est_donnee(string code, string montant)
    {
        var b = new BancImportBilanLmnp();
        var liasse = new LiasseFictive();
        liasse.C[int.Parse(code, System.Globalization.CultureInfo.InvariantCulture)] = montant;
        b.Preparer(liasse.Pdf(), r => ChoisirNouveau(r), appliquer: false);

        await b.Importer();

        var terrain = Terrain(b.Relecture);
        Assert.True(terrain.Visible);
        Assert.False(terrain.Proposee);
        Assert.Contains(code, terrain.Motif, StringComparison.Ordinal);
        terrain.Cochee = true;
        Assert.False(terrain.Cochee);
        Assert.True(Construction(b.Relecture).Proposee);
    }

    [Theory]
    [InlineData("430", "0")]
    [InlineData("430", "n/a")]
    [InlineData("432", "1 000")]
    [InlineData("432", "n/a")]
    [InlineData("434", "1 000")]
    [InlineData("434", "n/a")]
    public async Task La_construction_n_est_pas_proposee_si_430_n_est_pas_positif_ou_si_432_ou_434_n_est_pas_lu_a_zero_et_la_raison_est_donnee(string code, string montant)
    {
        var b = new BancImportBilanLmnp();
        var liasse = new LiasseFictive();
        liasse.C[int.Parse(code, System.Globalization.CultureInfo.InvariantCulture)] = montant;
        b.Preparer(liasse.Pdf(), r => ChoisirNouveau(r), appliquer: false);

        await b.Importer();

        var construction = Construction(b.Relecture);
        Assert.True(construction.Visible);
        Assert.False(construction.Proposee);
        Assert.Contains(code, construction.Motif, StringComparison.Ordinal);
        Assert.True(Terrain(b.Relecture).Proposee);
    }

    [Theory]
    [InlineData(495, "fonds commercial")]
    [InlineData(497, "fonds commercial")]
    [InlineData(500, "autres immobilisations incorporelles")]
    [InlineData(502, "autres immobilisations incorporelles")]
    [InlineData(530, "installations techniques")]
    [InlineData(532, "installations techniques")]
    [InlineData(540, "installations générales")]
    [InlineData(542, "installations générales")]
    [InlineData(550, "matériel de transport")]
    [InlineData(552, "matériel de transport")]
    [InlineData(560, "autres immobilisations corporelles")]
    [InlineData(562, "autres immobilisations corporelles")]
    public async Task Une_autre_ligne_d_immobilisation_renseignee_empeche_la_creation_de_la_construction_seule_et_nomme_la_ligne(int code, string intitule)
    {
        var b = new BancImportBilanLmnp();
        var liasse = new LiasseFictive();
        liasse.C[code] = "400";
        b.Preparer(liasse.Pdf(), r => ChoisirNouveau(r), appliquer: false);

        await b.Importer();

        var construction = Construction(b.Relecture);
        Assert.False(construction.Proposee);
        Assert.Contains(intitule, construction.Motif, StringComparison.Ordinal);
        Assert.Contains("(ligne " + code.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")", construction.Motif, StringComparison.Ordinal);
        Assert.Contains("onglet Logements", construction.Motif, StringComparison.Ordinal);
        Assert.Contains("lignes 400 à 416 et 440 à 486", construction.Motif, StringComparison.Ordinal);
        Assert.True(Terrain(b.Relecture).Proposee);
    }

    [Fact]
    public async Task Une_autre_ligne_d_immobilisation_non_lue_empeche_aussi_la_creation_de_la_construction_echec_ferme()
    {
        var b = new BancImportBilanLmnp();
        var liasse = new LiasseFictive();
        liasse.C[540] = "n/a";
        b.Preparer(liasse.Pdf(), r => ChoisirNouveau(r), appliquer: false);

        await b.Importer();

        Assert.False(Construction(b.Relecture).Proposee);
        Assert.Contains("(ligne 540)", Construction(b.Relecture).Motif, StringComparison.Ordinal);
        Assert.Contains("non lue", Construction(b.Relecture).Motif, StringComparison.Ordinal);
    }

    // --- Dotation 522 sur une construction créée (V237) ----------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_dotation_d_une_construction_creee_ecrite_sur_demande_ouvre_Je_n_ai_pas_la_duree_sans_inventer_la_duree()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            CocherLesDeux(r);
            Ligne(r, "c-522").Retenir = true;
        });

        Assert.True(await b.Importer());

        var construction = Assert.Single(b.Lmnp.Biens).Immobilisations[1];
        Assert.Equal("1440", construction.DeductionDuree.Dotation.Texte);
        Assert.True(construction.DeductionDuree.Ouverte);
        Assert.Equal(Marque, construction.DeductionDuree.Dotation.LibelleAVerifier);
        Assert.True(construction.DureeAnnees.EstVide);
        Assert.True(construction.MiseEnService.EstVide);
    }

    [Theory]
    [InlineData(520, "0", "Aucune durée proposée : aucun amortissement n'existait au début de l'exercice ; la dotation de la première année est réduite selon la date de mise en service.")]
    [InlineData(526, "80 000", "Aucune durée proposée : la construction est entièrement amortie ; la dernière dotation n'est que le solde.")]
    [InlineData(526, "72 000", "Aucune durée proposée : la construction est entièrement amortie ; la dernière dotation n'est que le solde.")]
    [InlineData(524, "700", "Aucune durée proposée : une entrée, une sortie ou une reprise a modifié la ligne Constructions pendant l'exercice ; la dotation n'est pas celle d'une année pleine.")]
    [InlineData(524, "n/a", "Aucune durée proposée : la ligne 524 de la liasse n'a pas été lue.")]
    [InlineData(520, "n/a", "Aucune durée proposée : la ligne 520 de la liasse n'a pas été lue.")]
    public async Task La_dotation_d_une_construction_creee_n_est_pas_proposee_et_dit_pourquoi_sans_exiger_la_date(int code, string montant, string phrase)
    {
        var b = new BancImportBilanLmnp();
        var liasse = new LiasseFictive();
        liasse.C[code] = montant;
        b.Preparer(liasse.Pdf(), r =>
        {
            ChoisirNouveau(r);
            CocherLesDeux(r);
        }, appliquer: false);

        await b.Importer();

        var ligne = Ligne(b.Relecture, "c-522");
        Assert.False(ligne.PeutRetenir);
        Assert.Contains(phrase, ligne.Erreur, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sans_construction_cochee_la_dotation_dit_qu_il_n_y_a_pas_de_construction_et_nomme_la_case()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r => ChoisirNouveau(r), appliquer: false);

        await b.Importer();

        var ligne = Ligne(b.Relecture, "c-522");
        Assert.False(ligne.PeutRetenir);
        Assert.Contains("Créer la construction", ligne.Erreur, StringComparison.Ordinal);
    }

    // --- Phrases « à compléter » et remarques --------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Une_case_cochee_dit_ce_que_la_liasse_ne_donne_pas_et_l_effet_tant_que_les_champs_sont_vides()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            Assert.DoesNotContain(r.Remarques, x => x.Contains("Tant que ces champs sont vides", StringComparison.Ordinal));
            CocherLesDeux(r);
            Assert.Equal("Date de mise en service à saisir.", Terrain(r).PhraseACompleter);
            var phrase = Construction(r).PhraseACompleter;
            Assert.Contains("La liasse ne donne ni la date de mise en service, ni la durée d'amortissement, ni le découpage en composants.", phrase, StringComparison.Ordinal);
            Assert.Contains("« Date de mise en service » et « Durée d'amortissement (années) »", phrase, StringComparison.Ordinal);
            Assert.Contains("« Je n'ai pas la durée »", phrase, StringComparison.Ordinal);
            Assert.Contains("tableau des immobilisations et des amortissements de votre comptable", phrase, StringComparison.Ordinal);
            Assert.Contains("Tant que ces champs sont vides, le module n'affiche aucun résultat, ni le contrôle du cumul, ni la reprise vers l'impôt sur le revenu.", r.Remarques);
            Terrain(r).Cochee = false;
            Construction(r).Cochee = false;
            Assert.Equal(string.Empty, Terrain(r).PhraseACompleter);
            Assert.DoesNotContain(r.Remarques, x => x.Contains("Tant que ces champs sont vides", StringComparison.Ordinal));
        }, appliquer: false);

        await b.Importer();
    }

    [Fact]
    public async Task La_remarque_des_immobilisations_a_ajouter_mentionne_les_cases_et_disparait_quand_toutes_les_lignes_concernees_sont_creees()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            var remarque = Assert.Single(r.Remarques, x => x.Contains(DebutRemarque, StringComparison.Ordinal));
            Assert.Contains("« Créer le terrain »", remarque, StringComparison.Ordinal);
            Assert.Contains("« Créer la construction »", remarque, StringComparison.Ordinal);
            Terrain(r).Cochee = true;
            Assert.Single(r.Remarques, x => x.Contains(DebutRemarque, StringComparison.Ordinal));
            Construction(r).Cochee = true;
            Assert.DoesNotContain(r.Remarques, x => x.Contains(DebutRemarque, StringComparison.Ordinal));
            Assert.Equal(0, Occurrences(TextesAffiches(r), DebutRemarque));
            Construction(r).Cochee = false;
            Assert.Equal(1, Occurrences(TextesAffiches(r), DebutRemarque));
        }, appliquer: false);

        await b.Importer();
    }

    [Fact]
    public async Task La_remarque_reste_quand_la_construction_ne_peut_pas_etre_creee_meme_si_le_terrain_l_est()
    {
        var b = new BancImportBilanLmnp();
        var liasse = new LiasseFictive();
        liasse.C[432] = "1 000";
        b.Preparer(liasse.Pdf(), r =>
        {
            ChoisirNouveau(r);
            Terrain(r).Cochee = true;
            Assert.Equal(1, Occurrences(TextesAffiches(r), DebutRemarque));
        }, appliquer: false);

        await b.Importer();
    }

    [Fact]
    public async Task Sur_un_bilan_de_cabinet_seul_aucune_case_de_creation_n_est_montree()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new BilanCabinetFictif().Pdf(), r => ChoisirNouveau(r), appliquer: false);

        await b.Importer();

        Assert.Empty(b.Relecture.Creations);
    }

    [Fact]
    public async Task Quand_seules_les_cases_peuvent_faire_reprendre_une_valeur_la_phrase_de_blocage_les_nomme()
    {
        var b = new BancImportBilanLmnp();
        var liasse = new LiasseFictive();
        liasse.C[570] = "n/a";
        b.Preparer(liasse.Pdf(), r =>
        {
            ChoisirNouveau(r);
            Ligne(r, "c-570").Retenir = false;
            Assert.False(r.PeutAppliquer);
            Assert.Contains("Créer le terrain", r.PhraseBlocage, StringComparison.Ordinal);
            Assert.Contains("Créer la construction", r.PhraseBlocage, StringComparison.Ordinal);
        }, appliquer: false);

        await b.Importer();
    }

    [Fact]
    public async Task Le_rappel_des_frais_d_acquisition_dit_que_430_est_une_valeur_brute()
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), appliquer: false);

        await b.Importer();

        var rappels = string.Join("\n", b.Relecture.Rappels);
        Assert.Contains("La ligne 430 est une valeur brute", rappels, StringComparison.Ordinal);
        Assert.Contains("les compterait deux fois", rappels, StringComparison.Ordinal);
    }

    // --- Retouche après revue : une immobilisation « sera créée » si la case est cochée ET sa ligne retenue ----------------------------------------------

    private const string EffetChampsVides = "Tant que ces champs sont vides";

    [Fact]
    public async Task Une_case_cochee_dont_la_ligne_est_decochee_n_affiche_ni_la_phrase_a_completer_ni_l_effet_et_la_remarque_reste_vraie()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            Terrain(r).Cochee = true;
            Assert.Equal("Date de mise en service à saisir.", Terrain(r).PhraseACompleter);
            Assert.Contains(r.Remarques, x => x.Contains(EffetChampsVides, StringComparison.Ordinal));
            Ligne(r, "c-420").Retenir = false;
            Assert.Equal(string.Empty, Terrain(r).PhraseACompleter);
            Assert.False(Terrain(r).APhrase);
            Assert.DoesNotContain(r.Remarques, x => x.Contains(EffetChampsVides, StringComparison.Ordinal));
            Assert.DoesNotContain("Date de mise en service à saisir.", TextesAffiches(r), StringComparison.Ordinal);
            Ligne(r, "c-420").Retenir = true;
            Assert.Equal("Date de mise en service à saisir.", Terrain(r).PhraseACompleter);
            Assert.True(Terrain(r).APhrase);
            Assert.Contains(r.Remarques, x => x.Contains(EffetChampsVides, StringComparison.Ordinal));
        }, appliquer: false);

        await b.Importer();
    }

    [Fact]
    public async Task Avec_les_deux_cases_cochees_et_la_ligne_420_decochee_la_remarque_des_immobilisations_a_ajouter_reste_affichee()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            CocherLesDeux(r);
            Assert.Equal(0, Occurrences(TextesAffiches(r), DebutRemarque));
            Ligne(r, "c-420").Retenir = false;
            Assert.Equal(1, Occurrences(TextesAffiches(r), DebutRemarque));
            Assert.Contains(r.Remarques, x => x.Contains(EffetChampsVides, StringComparison.Ordinal));
            Ligne(r, "c-420").Retenir = true;
            Assert.Equal(0, Occurrences(TextesAffiches(r), DebutRemarque));
        }, appliquer: false);

        await b.Importer();
    }

    [Fact]
    public async Task Une_case_cochee_dont_la_ligne_est_decochee_laisse_la_phrase_de_blocage_dire_qu_aucune_ligne_n_est_cochee()
    {
        var b = new BancImportBilanLmnp();
        var liasse = new LiasseFictive();
        liasse.C[570] = "n/a";
        b.Preparer(liasse.Pdf(), r =>
        {
            ChoisirNouveau(r);
            Terrain(r).Cochee = true;
            Ligne(r, "c-420").Retenir = false;
            Assert.False(r.PeutAppliquer);
            Assert.Equal("Aucune ligne cochée : cochez au moins une ligne à reprendre.", r.PhraseBlocage);
            Assert.DoesNotContain(EffetChampsVides, TextesAffiches(r), StringComparison.Ordinal);
            Assert.DoesNotContain("Date de mise en service à saisir.", TextesAffiches(r), StringComparison.Ordinal);
        }, appliquer: false);

        await b.Importer();
    }

    [Fact]
    public async Task La_dotation_d_une_construction_a_creer_n_est_cochable_que_si_la_ligne_430_est_retenue_et_le_dit()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            CocherLesDeux(r);
            Assert.True(Ligne(r, "c-522").PeutRetenir);
            Ligne(r, "c-430").Retenir = false;
            var dotation = Ligne(r, "c-522");
            Assert.False(dotation.PeutRetenir);
            Assert.False(dotation.Retenir);
            Assert.Contains("430", dotation.Erreur, StringComparison.Ordinal);
            Assert.Contains("Dotation non proposée", dotation.Erreur, StringComparison.Ordinal);
            Assert.Equal(string.Empty, Construction(r).PhraseACompleter);
            Ligne(r, "c-430").Retenir = true;
            Assert.True(Ligne(r, "c-522").PeutRetenir);
            Assert.True(Ligne(r, "c-522").Retenir);
        }, appliquer: false);

        await b.Importer();
    }

    [Fact]
    public async Task Decocher_la_ligne_430_decoche_la_dotation_deja_retenue_et_Appliquer_ne_cree_pas_de_construction_sans_valeur_brute()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            CocherLesDeux(r);
            Ligne(r, "c-522").Retenir = true;
            Assert.True(Ligne(r, "c-522").Retenir);
            Ligne(r, "c-430").Retenir = false;
            Assert.False(Ligne(r, "c-522").Retenir);
        });

        Assert.True(await b.Importer());

        var immo = Assert.Single(Assert.Single(b.Lmnp.Biens).Immobilisations);
        Assert.Equal(NatureImmobilisation.Terrain, immo.Nature);
    }

    [Fact]
    public async Task Une_case_construction_cochee_dont_la_ligne_430_est_decochee_ne_cree_rien()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            Construction(r).Cochee = true;
            Ligne(r, "c-430").Retenir = false;
        });

        Assert.True(await b.Importer());

        Assert.Empty(Assert.Single(b.Lmnp.Biens).Immobilisations);
    }

    // --- Bornes de proposition (V236, V237) ---------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("420")]
    [InlineData("430")]
    public async Task Une_valeur_brute_de_un_euro_suffit_a_proposer_la_creation(string code)
    {
        var b = new BancImportBilanLmnp();
        var liasse = new LiasseFictive();
        liasse.C[int.Parse(code, System.Globalization.CultureInfo.InvariantCulture)] = "1";
        b.Preparer(liasse.Pdf(), r => ChoisirNouveau(r), appliquer: false);

        await b.Importer();

        Assert.All(b.Relecture.Creations, c => Assert.True(c.Proposee, c.Motif));
    }

    [Fact]
    public async Task Un_euro_d_amortissements_au_debut_de_l_exercice_suffit_a_proposer_la_dotation_d_une_construction_creee()
    {
        var b = new BancImportBilanLmnp();
        var liasse = new LiasseFictive();
        liasse.C[520] = "1";
        b.Preparer(liasse.Pdf(), r =>
        {
            ChoisirNouveau(r);
            CocherLesDeux(r);
        }, appliquer: false);

        await b.Importer();

        var dotation = Ligne(b.Relecture, "c-522");
        Assert.True(dotation.PeutRetenir, dotation.Erreur);
        Assert.True(dotation.Retenir);
    }
}
