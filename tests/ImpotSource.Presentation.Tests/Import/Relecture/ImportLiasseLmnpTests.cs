using ImpotSource.Core;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Import de la liasse 2033 dans le module Location meublée (J37, étape 2b, D56) : le module est la cible du descripteur <c>liasse-2033-2026</c> ; la liasse est établie par entreprise, le logement visé est
/// choisi et confirmé dans la relecture (rien n'est jamais réparti) ; 4 postes cibles (420, 430, 570, 522) sous conditions ; marque « importé, à vérifier » ; fichier du foyer identique à la saisie à la main.
/// PDF fictifs générés en mémoire (montants inventés du foyer fictif G4).
/// </summary>
public class ImportLiasseLmnpTests
{
    private const string CheminPdf = "/memoire/Telechargements/liasse.pdf";
    private const string Marque = "importé, à vérifier";

    private sealed class Banc
    {
        public Banc()
        {
            Vm = new MainViewModel(Outils.Parametres);
            Coquille = new Coquille(Vm);
            Lmnp = Coquille.Modules.OfType<ModuleLmnp>().Single();
            Document = Coquille.AttacherDocument(Stockage, new CompteSimule("alice"), Dialogues);
        }

        public MainViewModel Vm { get; }

        public Coquille Coquille { get; }

        public ModuleLmnp Lmnp { get; }

        public StockageMemoire Stockage { get; } = new();

        public DialoguesScriptes Dialogues { get; } = new();

        public DocumentFoyer Document { get; }

        /// <summary>Prépare le choix du PDF et la relecture ; <paramref name="geste"/> : gestes de l'utilisateur (choix du logement, confirmation, cases) avant la réponse.</summary>
        public Banc Preparer(byte[] pdf, Action<RelectureImport>? geste = null, bool appliquer = true)
        {
            Stockage.Fichiers[CheminPdf] = pdf;
            Dialogues.FichiersPdf.Enqueue(CheminPdf);
            Dialogues.Relectures.Enqueue(appliquer);
            Dialogues.ActionRelecture = geste;
            return this;
        }

        public Task<bool> Importer() => Document.ImporterDocumentAsync([.. RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.LocationMeublee)]);

        public RelectureImport Relecture => Assert.Single(Dialogues.RelecturesRecues);
    }

    /// <summary>Foyer fictif G4 avant l'import : studio, mise en service d'origine saisie, terrain et construction sans valeur, charges du guide, option des frais « charge ».</summary>
    private static BienSaisie Sacha(ModuleLmnp m, string miseEnService = "01/04/2022", bool terrain = true, bool secondeConstruction = false, bool agencements = false)
    {
        using (m.GrouperModifications())
        {
            m.OptionFrais = OptionFraisAcquisition.Charge;
            var b = m.AjouterBien();
            b.Libelle.Texte = "Studio rue des Acacias";
            b.Loyers.Texte = "7 200";
            if (terrain)
            {
                var t = b.AjouterImmobilisation();
                t.Libelle.Texte = "Terrain";
                t.Nature = NatureImmobilisation.Terrain;
                t.MiseEnService.Texte = miseEnService;
            }

            var c = b.AjouterImmobilisation();
            c.Libelle.Texte = "Constructions";
            c.Nature = NatureImmobilisation.Construction;
            c.MiseEnService.Texte = miseEnService;
            if (secondeConstruction)
            {
                var c2 = b.AjouterImmobilisation();
                c2.Libelle.Texte = "Toiture";
                c2.Nature = NatureImmobilisation.Construction;
                c2.MiseEnService.Texte = miseEnService;
            }

            if (agencements)
            {
                var a = b.AjouterImmobilisation();
                a.Libelle.Texte = "Agencements";
                a.Nature = NatureImmobilisation.AgencementsTravaux;
                a.MiseEnService.Texte = miseEnService;
            }

            Charge(b, "Intérêts d'emprunt", NatureChargeLmnp.ChargesFinancieres, "900");
            Charge(b, "Taxe foncière", NatureChargeLmnp.ImpotsTaxes, "700");
            Charge(b, "Charges de copropriété", NatureChargeLmnp.AutresChargesExternes, "800");
            Charge(b, "Assurance propriétaire non occupant", NatureChargeLmnp.AutresChargesExternes, "120");
            return b;
        }
    }

    private static void Charge(BienSaisie b, string libelle, NatureChargeLmnp nature, string montant)
    {
        var c = b.AjouterCharge();
        c.Libelle.Texte = libelle;
        c.Nature = nature;
        c.Montant.Texte = montant;
    }

    private static void Confirmer(RelectureImport r)
    {
        r.Choix!.Selection = r.Choix.Options[0];
        r.Choix.Confirme = true;
    }

    private static LigneRelecture Ligne(RelectureImport r, int code) => r.Lignes.Single(l => l.PosteId == "c-" + code);

    private static ImmobilisationSaisie Immo(BienSaisie b, NatureImmobilisation nature) => b.Immobilisations.First(i => i.Nature == nature);

    private static string Serialise(Banc b) => System.Convert.ToHexString(ContenuFoyer.Serialiser(b.Vm.Formulaire, b.Vm.SectionsFichier));

    // --- Chaîne complète ---------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_liasse_seule_ecrit_terrain_construction_cumul_et_dotation_avec_la_marque()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), Confirmer);

        Assert.True(await b.Importer());

        Assert.Equal("18000", Immo(bien, NatureImmobilisation.Terrain).Valeur.Texte);
        Assert.Equal("72000", Immo(bien, NatureImmobilisation.Construction).Valeur.Texte);
        Assert.Equal("3960", bien.CumulComptable.Texte);
        Assert.Equal("1440", Immo(bien, NatureImmobilisation.Construction).DeductionDuree.Dotation.Texte);
        Assert.Equal(string.Empty, Immo(bien, NatureImmobilisation.Construction).DureeAnnees.Texte);
        Assert.Equal("01/04/2022", Immo(bien, NatureImmobilisation.Construction).MiseEnService.Texte);
        Assert.Equal(string.Empty, bien.FraisAcquisition.Texte);
        Assert.All(new[] { Immo(bien, NatureImmobilisation.Terrain).Valeur, Immo(bien, NatureImmobilisation.Construction).Valeur, bien.CumulComptable, Immo(bien, NatureImmobilisation.Construction).DeductionDuree.Dotation },
            c => Assert.Equal(Marque, c.LibelleAVerifier));
        Assert.True(Immo(bien, NatureImmobilisation.Construction).DeductionDuree.Dotation.AVerifier);
        Assert.True(b.Document.Modifie);
        Assert.Null(b.Document.DerniereErreurImport);
    }

    [Fact]
    public async Task La_liasse_dans_un_bilan_de_33_pages_donne_les_memes_valeurs_malgre_les_pages_illisibles_du_cabinet()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp);
        b.Preparer(new LiasseFictive().Bilan(), Confirmer);

        Assert.True(await b.Importer());

        Assert.Equal("18000", Immo(bien, NatureImmobilisation.Terrain).Valeur.Texte);
        Assert.Equal("72000", Immo(bien, NatureImmobilisation.Construction).Valeur.Texte);
        Assert.Equal("3960", bien.CumulComptable.Texte);
    }

    [Fact]
    public async Task Des_nombres_de_la_liasse_en_police_sans_correspondance_sont_refuses_et_rien_n_est_ecrit()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp);
        var avant = Serialise(b);
        b.Preparer(new LiasseFictive().PdfChiffresSansUnicode(NomsDeGlyphes.Absents), Confirmer);

        Assert.False(await b.Importer());

        Assert.Equal(MotifImport.GlyphesIllisibles, b.Document.DerniereErreurImport!.Motif);
        Assert.Empty(b.Dialogues.RelecturesRecues);
        Assert.Equal(avant, Serialise(b));
        Assert.True(Immo(bien, NatureImmobilisation.Terrain).Valeur.EstVide);
    }

    [Fact]
    public async Task La_liasse_d_un_autre_millesime_est_refusee()
    {
        var b = new Banc();
        Sacha(b.Lmnp);
        var liasse = new LiasseFictive { EditionB = "2025", EditionC = "2025", Cloture = "31/12/2024" };
        b.Preparer(liasse.Pdf(), Confirmer);

        Assert.False(await b.Importer());

        Assert.Equal(MotifImport.MillesimeDifferent, b.Document.DerniereErreurImport!.Motif);
        Assert.Empty(b.Dialogues.RelecturesRecues);
    }

    [Fact]
    public async Task Un_document_sans_liasse_est_refuse()
    {
        var b = new Banc();
        Sacha(b.Lmnp);
        b.Preparer(new LiasseFictive().Bilan(sansLiasse: true), Confirmer);

        Assert.False(await b.Importer());

        Assert.Equal(MotifImport.DocumentNonReconnu, b.Document.DerniereErreurImport!.Motif);
        Assert.Empty(b.Dialogues.RelecturesRecues);
    }

    // --- Choix du logement et confirmation ---------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Sans_confirmation_du_logement_aucune_ligne_n_est_cochable_et_le_motif_le_dit()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), appliquer: false);

        Assert.False(await b.Importer());

        var r = b.Relecture;
        Assert.NotNull(r.Choix);
        Assert.False(r.Choix.Confirme);
        Assert.Equal(r.Choix.Options[0], r.Choix.Selection);
        foreach (var code in new[] { 420, 430, 570, 522 })
        {
            var ligne = Ligne(r, code);
            Assert.False(ligne.PeutRetenir, "c-" + code);
            Assert.False(ligne.Retenir);
            Assert.Contains("Cette liasse ne concerne que ce logement", ligne.Erreur, StringComparison.Ordinal);
        }

        Assert.False(r.PeutAppliquer);
        Assert.True(Immo(bien, NatureImmobilisation.Terrain).Valeur.EstVide);
    }

    [Fact]
    public async Task Appliquer_sans_logement_confirme_n_ecrit_rien_meme_si_l_ecran_repond_oui()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp);
        var avant = Serialise(b);
        var modifie = b.Document.Modifie;
        b.Preparer(new LiasseFictive().Pdf());

        Assert.False(await b.Importer());

        Assert.Equal(avant, Serialise(b));
        Assert.True(bien.CumulComptable.EstVide);
        Assert.Equal(modifie, b.Document.Modifie);
    }

    [Fact]
    public async Task Sans_aucun_logement_la_relecture_propose_un_nouveau_logement_a_nommer_et_rien_n_est_applicable_avant_le_nom_et_la_confirmation()
    {
        var b = new Banc();
        b.Preparer(new LiasseFictive().Pdf(), appliquer: false);

        Assert.False(await b.Importer());

        var r = b.Relecture;
        Assert.Equal("Nouveau logement", Assert.Single(r.Choix!.Options).Libelle);
        Assert.True(r.Choix.NouveauChoisi);
        Assert.Equal(string.Empty, r.Choix.Message);
        Assert.False(r.Choix.Pret);
        Assert.All(new[] { 420, 430, 570, 522 }, c => Assert.False(Ligne(r, c).PeutRetenir));
        Assert.Equal("Saisissez le nom du nouveau logement.", Ligne(r, 420).Erreur);
    }

    [Fact]
    public async Task Avec_deux_logements_la_valeur_n_est_ecrite_que_dans_le_logement_choisi_et_confirme()
    {
        var b = new Banc();
        var premier = Sacha(b.Lmnp);
        var second = Sacha(b.Lmnp);
        second.Libelle.Texte = "Studio du port";
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            Assert.Equal(2, r.Choix!.Options.Count);
            r.Choix.Selection = r.Choix.Options[1];
            r.Choix.Confirme = true;
        });

        Assert.True(await b.Importer());

        Assert.Equal("72000", Immo(second, NatureImmobilisation.Construction).Valeur.Texte);
        Assert.Equal("3960", second.CumulComptable.Texte);
        Assert.True(Immo(premier, NatureImmobilisation.Construction).Valeur.EstVide);
        Assert.True(premier.CumulComptable.EstVide);
        Assert.Contains("Studio du port", b.Relecture.Choix!.Options[1].Libelle, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Avec_deux_logements_la_preselection_est_le_logement_affiche_du_module_et_changer_de_logement_retire_la_confirmation()
    {
        var b = new Banc();
        Sacha(b.Lmnp);
        var second = Sacha(b.Lmnp);
        b.Lmnp.Parcours.AfficherLogement(1);
        Assert.Same(second, b.Lmnp.Parcours.LogementAffiche);
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            Assert.Same(second, r.Choix!.Selection!.Cle);
            r.Choix.Confirme = true;
            Assert.True(Ligne(r, 570).PeutRetenir);
            r.Choix.Selection = r.Choix.Options[0];
            Assert.False(r.Choix.Confirme);
            Assert.False(Ligne(r, 570).PeutRetenir);
            Assert.False(Ligne(r, 570).Retenir);
            Assert.False(r.PeutAppliquer);
        }, appliquer: false);

        Assert.False(await b.Importer());
    }

    [Fact]
    public async Task Les_lignes_cochables_apres_confirmation_sont_cochees_par_defaut_et_les_postes_de_controle_seul_ne_le_sont_jamais()
    {
        var b = new Banc();
        Sacha(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), Confirmer, appliquer: false);

        Assert.False(await b.Importer());

        var r = b.Relecture;
        Assert.All(new[] { 420, 430, 570, 522 }, c => Assert.True(Ligne(r, c).Retenir, "c-" + c));
        Assert.Equal(4, r.NombreRetenues);
        Assert.All(r.Lignes.Where(l => l.Code.Length == 0), l => Assert.False(l.PeutRetenir));
        Assert.Equal(53, r.Lignes.Count(l => l.Code.Length == 0));
    }

    // --- Terrain et construction -------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Sans_immobilisation_de_nature_terrain_la_ligne_est_non_cochable_et_rien_n_est_cree()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp, terrain: false);
        b.Preparer(new LiasseFictive().Pdf(), Confirmer);

        Assert.True(await b.Importer());

        var ligne = Ligne(b.Relecture, 420);
        Assert.False(ligne.PeutRetenir);
        Assert.Contains("Aucune immobilisation de nature « Terrain (non amorti) » dans ce logement : ajoutez-la dans l'onglet Logements, ou saisissez la valeur à la main.", ligne.Erreur, StringComparison.Ordinal);
        Assert.DoesNotContain(bien.Immobilisations, i => i.Nature == NatureImmobilisation.Terrain);
        Assert.Equal("72000", Immo(bien, NatureImmobilisation.Construction).Valeur.Texte);
    }

    [Fact]
    public async Task Avec_deux_constructions_la_ligne_est_non_cochable_et_aucune_n_est_devinee()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp, secondeConstruction: true);
        b.Preparer(new LiasseFictive().Pdf(), Confirmer);

        Assert.True(await b.Importer());

        var ligne = Ligne(b.Relecture, 430);
        Assert.False(ligne.PeutRetenir);
        Assert.Contains("Plusieurs immobilisations de nature « Construction » dans ce logement : saisissez la valeur à la main.", ligne.Erreur, StringComparison.Ordinal);
        Assert.All(bien.Immobilisations.Where(i => i.Nature == NatureImmobilisation.Construction), i => Assert.True(i.Valeur.EstVide));
        Assert.False(Ligne(b.Relecture, 522).PeutRetenir);
    }

    // --- Dotation d'une année pleine (522, V-E) ----------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_dotation_d_une_annee_pleine_est_toujours_a_verifier_jamais_lue_avec_le_rappel_de_l_exercice_de_12_mois()
    {
        var b = new Banc();
        Sacha(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        var ligne = Ligne(b.Relecture, 522);
        Assert.Equal(NiveauConfiance.Lu, LiasseFictive.Lire(new LiasseFictive()).Document!.Valeurs.Single(v => v.PosteId == "c-522").Confiance);
        Assert.Equal(NiveauConfiance.AVerifier, ligne.Confiance);
        Assert.Equal("à vérifier", ligne.ConfianceAffichee);
        Assert.Contains("exercice de 12 mois", ligne.Motif, StringComparison.Ordinal);
        Assert.Contains("dernière année du plan", ligne.Motif, StringComparison.Ordinal);
        Assert.Contains("BOI-BIC-AMT-20-10-20120912 § 220 à 250", ligne.Motif, StringComparison.Ordinal);
        Assert.Equal(NiveauConfiance.Lu, Ligne(b.Relecture, 420).Confiance);
    }

    [Theory]
    [InlineData("524", "700")]
    [InlineData("434", "1 000")]
    public async Task La_dotation_n_est_pas_proposee_si_une_diminution_est_lue(string code, string montant)
    {
        var b = new Banc();
        Sacha(b.Lmnp);
        var liasse = new LiasseFictive();
        liasse.C[int.Parse(code, System.Globalization.CultureInfo.InvariantCulture)] = montant;
        b.Preparer(liasse.Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        var ligne = Ligne(b.Relecture, 522);
        Assert.False(ligne.PeutRetenir);
        Assert.Contains("Aucune durée proposée : une entrée, une sortie ou une reprise a modifié la ligne Constructions pendant l'exercice ; la dotation n'est pas celle d'une année pleine.", ligne.Erreur, StringComparison.Ordinal);
        // Contrôle positif : sans diminution (test précédent), la même ligne est cochable.
        Assert.True(Ligne(b.Relecture, 570).PeutRetenir);
    }

    // J55 (D74, partie 2) : la date de mise en service n'est plus exigée pour proposer la ligne 522 ; voir ImportDureeProposeeLiasseTests.

    [Fact]
    public async Task La_dotation_est_proposee_si_la_construction_est_en_service_au_plus_tard_le_premier_janvier_de_l_exercice()
    {
        var b = new Banc();
        Sacha(b.Lmnp, "01/01/2025");
        b.Preparer(new LiasseFictive().Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        Assert.True(Ligne(b.Relecture, 522).PeutRetenir);
    }

    [Fact]
    public async Task L_import_n_ecrit_jamais_la_duree_et_utiliser_cette_duree_reste_le_seul_moyen_de_la_remplir()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), Confirmer);

        Assert.True(await b.Importer());

        var construction = Immo(bien, NatureImmobilisation.Construction);
        Assert.True(construction.DureeAnnees.EstVide);
        Assert.True(construction.DeductionDuree.PeutUtiliser);
        Assert.Equal(50, construction.DeductionDuree.DureeProposee);
        Assert.True(construction.DeductionDuree.Ouverte);
        construction.DeductionDuree.Utiliser();
        Assert.Equal("50", construction.DureeAnnees.Texte);
    }

    // --- Cumul comptable (570, V-C, V-J) -----------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Le_cumul_est_lu_sans_reserve_quand_le_logement_n_a_que_terrain_et_construction_et_qu_aucun_amortissement_de_terrain_n_est_lu()
    {
        var b = new Banc();
        Sacha(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        var ligne = Ligne(b.Relecture, 570);
        Assert.Equal(NiveauConfiance.Lu, ligne.Confiance);
        Assert.Equal("3960", ligne.Valeur);
        Assert.Equal(string.Empty, ligne.Motif);
    }

    [Theory]
    [InlineData(510)]
    [InlineData(512)]
    public async Task Un_amortissement_de_terrain_lu_met_le_cumul_a_verifier_avec_son_motif(int codeTerrain)
    {
        var b = new Banc();
        Sacha(b.Lmnp);
        var liasse = new LiasseFictive();
        // Totaux gardés cohérents : le contrôle de somme ne doit pas être la cause du niveau « à vérifier ».
        // « 600 » : un montant d'un seul jeton égal à un code du formulaire (500, par exemple) n'est jamais retenu par la lecture.
        liasse.C[codeTerrain] = "600";
        if (codeTerrain == 510)
        {
            liasse.C[520] = "3 360";
            liasse.C[526] = "4 800";
        }
        else
        {
            liasse.C[572] = "2 040";
            liasse.C[576] = "6 000";
        }

        b.Preparer(liasse.Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        var cumul = Ligne(b.Relecture, 570);
        Assert.Equal(NiveauConfiance.AVerifier, cumul.Confiance);
        Assert.Contains("terrain", cumul.Motif, StringComparison.Ordinal);
        Assert.Contains(codeTerrain.ToString(System.Globalization.CultureInfo.InvariantCulture), cumul.Motif, StringComparison.Ordinal);
        Assert.True(cumul.PeutRetenir);
        // Rien d'autre n'est écrit pour le terrain que sa valeur d'origine : il n'y a pas de ligne cible pour 510 ni 512.
        Assert.Equal(string.Empty, Ligne(b.Relecture, codeTerrain).Code);
    }

    [Theory]
    [InlineData(540)]
    [InlineData(560)]
    public async Task Un_amortissement_d_autres_immobilisations_lu_met_le_cumul_a_verifier_si_le_logement_n_a_que_terrain_et_construction(int code)
    {
        var b = new Banc();
        Sacha(b.Lmnp);
        var liasse = new LiasseFictive();
        liasse.C[code] = "400";
        liasse.C[520] = "3 560";
        liasse.C[526] = "5 000";
        b.Preparer(liasse.Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        var cumul = Ligne(b.Relecture, 570);
        Assert.Equal(NiveauConfiance.AVerifier, cumul.Confiance);
        Assert.Contains(code.ToString(System.Globalization.CultureInfo.InvariantCulture), cumul.Motif, StringComparison.Ordinal);
        Assert.Contains("terrain et une construction", cumul.Motif, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(510)]
    [InlineData(512)]
    [InlineData(540)]
    [InlineData(560)]
    public async Task Un_amortissement_d_une_autre_ligne_non_lu_met_le_cumul_a_verifier_echec_ferme(int code)
    {
        var b = new Banc();
        Sacha(b.Lmnp);
        var liasse = new LiasseFictive();
        liasse.C[code] = "n/a";
        b.Preparer(liasse.Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        // Précondition : le poste n'est pas lu (aucune valeur), ce n'est pas une lecture de zéro.
        Assert.Equal(string.Empty, Ligne(b.Relecture, code).Valeur);
        var cumul = Ligne(b.Relecture, 570);
        Assert.Equal(NiveauConfiance.AVerifier, cumul.Confiance);
        Assert.Contains("amortissement d'une autre ligne illisible : vérifiez le cumul", cumul.Motif, StringComparison.Ordinal);
        Assert.Contains(code.ToString(System.Globalization.CultureInfo.InvariantCulture), cumul.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Le_meme_amortissement_n_alerte_pas_quand_le_logement_a_aussi_des_agencements()
    {
        var b = new Banc();
        Sacha(b.Lmnp, agencements: true);
        var liasse = new LiasseFictive();
        liasse.C[540] = "400";
        liasse.C[520] = "3 560";
        liasse.C[526] = "5 000";
        b.Preparer(liasse.Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        Assert.Equal(NiveauConfiance.Lu, Ligne(b.Relecture, 570).Confiance);
    }

    // --- Remplacement, Annuler, fichier du foyer -----------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Un_remplacement_est_confirme_champ_par_champ_et_un_refus_laisse_ce_champ_inchange()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp);
        bien.CumulComptable.Texte = "1000";
        Immo(bien, NatureImmobilisation.Terrain).Valeur.Texte = "20000";
        b.Dialogues.ConfirmationsRemplacement.Enqueue(false);
        b.Dialogues.ConfirmationsRemplacement.Enqueue(true);
        b.Preparer(new LiasseFictive().Pdf(), Confirmer);

        Assert.True(await b.Importer());

        Assert.Equal(2, b.Dialogues.RemplacementsPresentes.Count);
        Assert.Contains("terrain", b.Dialogues.RemplacementsPresentes[0].Champ, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(("20000", "18000"), (b.Dialogues.RemplacementsPresentes[0].Ancienne, b.Dialogues.RemplacementsPresentes[0].Nouvelle));
        Assert.Equal("20000", Immo(bien, NatureImmobilisation.Terrain).Valeur.Texte);
        Assert.False(Immo(bien, NatureImmobilisation.Terrain).Valeur.AVerifier);
        Assert.Equal("3960", bien.CumulComptable.Texte);
        Assert.True(bien.CumulComptable.AVerifier);
        Assert.Equal("72000", Immo(bien, NatureImmobilisation.Construction).Valeur.Texte);
    }

    [Fact]
    public async Task Annuler_n_a_aucun_effet_sur_le_foyer_ni_sur_ses_marques()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp);
        var avant = Serialise(b);
        var modifie = b.Document.Modifie;
        b.Preparer(new LiasseFictive().Pdf(), Confirmer, appliquer: false);

        Assert.False(await b.Importer());

        Assert.Equal(avant, Serialise(b));
        Assert.Equal(modifie, b.Document.Modifie);
        Assert.False(bien.CumulComptable.AVerifier);
        Assert.True(bien.CumulComptable.EstVide);
        Assert.False(Immo(bien, NatureImmobilisation.Construction).DeductionDuree.Dotation.AVerifier);
        Assert.True(Immo(bien, NatureImmobilisation.Construction).DeductionDuree.Dotation.EstVide);
    }

    [Fact]
    public async Task Le_fichier_du_foyer_est_identique_octet_pour_octet_a_la_meme_saisie_faite_a_la_main()
    {
        var importe = new Banc();
        var bienImporte = Sacha(importe.Lmnp);
        importe.Preparer(new LiasseFictive().Pdf(), Confirmer);
        Assert.True(await importe.Importer());

        var manuel = new Banc();
        var bienManuel = Sacha(manuel.Lmnp);
        Immo(bienManuel, NatureImmobilisation.Terrain).Valeur.Texte = "18000";
        Immo(bienManuel, NatureImmobilisation.Construction).Valeur.Texte = "72000";
        bienManuel.CumulComptable.Texte = "3960";

        Assert.Equal(Serialise(manuel), Serialise(importe));
        var texte = System.Text.Encoding.UTF8.GetString(ContenuFoyer.Serialiser(importe.Vm.Formulaire, importe.Vm.SectionsFichier));
        Assert.Contains("18000", texte, StringComparison.Ordinal);
        Assert.DoesNotContain("vérifier", texte, StringComparison.Ordinal);
        Assert.DoesNotContain("1440", texte, StringComparison.Ordinal);
        Assert.NotNull(bienImporte);
    }

    // --- Marque « importé, à vérifier » ------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_marque_est_levee_a_la_premiere_modification_du_champ_et_pas_avant()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), Confirmer);
        Assert.True(await b.Importer());
        var terrain = Immo(bien, NatureImmobilisation.Terrain).Valeur;
        var notifications = new List<string?>();
        terrain.PropertyChanged += (_, e) => notifications.Add(e.PropertyName);

        Assert.True(terrain.AVerifier);
        terrain.Texte = "18500";

        Assert.False(terrain.AVerifier);
        Assert.Equal(string.Empty, terrain.LibelleAVerifier);
        Assert.Contains(nameof(ChampLmnp.AVerifier), notifications);
        Assert.True(bien.CumulComptable.AVerifier);
    }

    [Fact]
    public async Task La_marque_est_visible_dans_le_parcours_sur_les_questions_du_terrain_de_la_construction_et_du_cumul()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp);
        var p = b.Lmnp.Parcours;
        b.Preparer(new LiasseFictive().Pdf(), Confirmer);
        Assert.False(p["I20"].AVerifier);
        Assert.False(p["I22"].AVerifier);

        Assert.True(await b.Importer());

        foreach (var id in new[] { "I20", "I21", "I22" })
        {
            Assert.True(p[id].AVerifier, id);
            Assert.Equal(Marque, p[id].LibelleAVerifier);
        }

        p["I22"].Reponse = "3 961";
        Assert.False(p["I22"].AVerifier);
        Assert.True(p["I20"].AVerifier);
        Assert.NotNull(bien);
    }

    // --- Rappels, présentation ---------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_relecture_rappelle_ce_qui_reste_a_saisir_a_la_main()
    {
        var b = new Banc();
        Sacha(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), appliquer: false);

        await b.Importer();

        var rappels = string.Join("\n", b.Relecture.Rappels);
        Assert.Contains("établie par entreprise", rappels, StringComparison.Ordinal);
        Assert.Contains("date de mise en service", rappels, StringComparison.Ordinal);
        Assert.Contains("durée", rappels, StringComparison.Ordinal);
        Assert.Contains("contrôle sans effet sur le calcul", rappels, StringComparison.Ordinal);
        Assert.Contains("liasse sans centimes", rappels, StringComparison.Ordinal);
        Assert.Contains("Frais d'acquisition", rappels, StringComparison.Ordinal);
        Assert.Contains("amortissements différés (article 39 C)", rappels, StringComparison.Ordinal);
        Assert.Contains("déficits antérieurs", rappels, StringComparison.Ordinal);
        Assert.Contains("à saisir à la main", rappels, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Les_postes_de_controle_seul_sont_masques_par_defaut_et_montrables_sans_etre_applicables()
    {
        var b = new Banc();
        Sacha(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        Assert.True(r.ADesControlesSeuls);
        Assert.False(r.AfficherControlesSeuls);
        Assert.Equal(4, r.LignesAffichees.Count);
        r.AfficherControlesSeuls = true;
        Assert.Equal(57, r.LignesAffichees.Count);
        Assert.Equal(57, r.Lignes.Count);
        r.AfficherControlesSeuls = false;
        Assert.Equal(4, r.LignesAffichees.Count);
    }

    // --- Commande du module ------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_commande_du_module_importe_la_liasse_par_le_document_du_foyer()
    {
        var b = new Banc();
        var bien = Sacha(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), Confirmer);

        Assert.True(b.Lmnp.PeutImporterLiasse);
        Assert.True(await b.Lmnp.ImporterLiasseAsync());

        Assert.Equal("72000", Immo(bien, NatureImmobilisation.Construction).Valeur.Texte);
        Assert.Equal("Importer une liasse ou un bilan (PDF)…", TextesImportLmnp.LibelleImporterLiasse);
    }

    [Fact]
    public async Task Sans_document_attache_la_commande_du_module_n_est_pas_disponible()
    {
        var module = new ModuleLmnp(Tests.Modules.OutilsLmnp.Parametres);

        Assert.False(module.PeutImporterLiasse);
        Assert.False(await module.ImporterLiasseAsync());
    }
}
