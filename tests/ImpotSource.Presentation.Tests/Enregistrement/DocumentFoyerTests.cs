using System.ComponentModel;
using System.Reflection;
using System.Text;
using ImpotSource.Presentation.Enregistrement;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>Orchestration (D28) : Ouvrir, Enregistrer, Enregistrer sous, titre, indicateur « modifié », confirmations, annulations, échecs sans effet.</summary>
public class DocumentFoyerTests
{
    private static readonly string TitreBase = "ImpotSource " + InformationsApplication.Version + " — Revenus 2025 — imposition 2026";
    private const string Chemin = "/memoire/ImpotSource/foyer.impotsource";
    private const string MotDePasse = "un mot de passe";

    private sealed class Banc
    {
        public Banc()
        {
            Vm = new MainViewModel(Outils.Parametres);
            Compte = new CompteSimule("alice");
            Document = Vm.AttacherDocument(Stockage, Compte, Dialogues);
        }

        public MainViewModel Vm { get; }

        public StockageMemoire Stockage { get; } = new();

        public DialoguesScriptes Dialogues { get; } = new();

        public CompteSimule Compte { get; }

        public DocumentFoyer Document { get; }

        public Banc Saisir(params (string, string)[] saisie)
        {
            Outils.Remplir(Vm, saisie);
            return this;
        }

        /// <summary>Un second ViewModel, vierge, attaché au même stockage : simule la réouverture.</summary>
        public Banc Autre(string compte = "alice") => new(Stockage, compte);

        private Banc(StockageMemoire stockage, string compte)
        {
            Stockage = stockage;
            Vm = new MainViewModel(Outils.Parametres);
            Compte = new CompteSimule(compte);
            Document = Vm.AttacherDocument(Stockage, Compte, Dialogues);
        }
    }

    private static readonly (string, string)[] Salarie = [("0DA", "1980"), ("1AJ", "40000"), ("Situation", "C")];

    private static string[] Textes(MainViewModel vm) => vm.Formulaire.Champs.Concat(vm.Formulaire.ChampsVariantes).Select(c => c.Code + "=" + c.Texte).ToArray();

    private static (string[] Textes, EtatCalcul Etat, int Lignes, string Titre, string? Chemin, bool Modifie, ModeProtection? Mode) Instantane(Banc b) =>
        (Textes(b.Vm), b.Vm.Etat, b.Vm.Lignes.Count, b.Vm.TitreFenetre, b.Document.CheminCourant, b.Document.Modifie, b.Document.Mode);

    private static void AssertInchange(Banc b, (string[] Textes, EtatCalcul Etat, int Lignes, string Titre, string? Chemin, bool Modifie, ModeProtection? Mode) avant)
    {
        var apres = Instantane(b);
        Assert.Equal(avant.Textes, apres.Textes);
        Assert.Equal(avant.Etat, apres.Etat);
        Assert.Equal(avant.Lignes, apres.Lignes);
        Assert.Equal(avant.Titre, apres.Titre);
        Assert.Equal(avant.Chemin, apres.Chemin);
        Assert.Equal(avant.Modifie, apres.Modifie);
        Assert.Equal(avant.Mode, apres.Mode);
    }

    private static ChoixProtection Compte() => new(ModeProtection.CompteWindows, null, null);

    private static ChoixProtection Mot(string motDePasse = MotDePasse, string? confirmation = null) => new(ModeProtection.MotDePasse, motDePasse, confirmation ?? motDePasse);

    // --- Titre et indicateur « modifié » ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Sans_document_attache_le_titre_est_celui_de_J10()
    {
        var vm = new MainViewModel(Outils.Parametres);
        Assert.Null(vm.Document);
        Assert.Equal(TitreBase, vm.TitreFenetre);
    }

    [Fact]
    public void Document_attache_titre_sans_titre_non_modifie_et_une_seule_attache()
    {
        var b = new Banc();
        Assert.Same(b.Document, b.Vm.Document);
        Assert.Equal("Sans titre — " + TitreBase, b.Vm.TitreFenetre);
        Assert.False(b.Document.Modifie);
        Assert.Null(b.Document.CheminCourant);
        Assert.Null(b.Document.Mode);
        Assert.Null(b.Document.DerniereErreur);
        Assert.Throws<InvalidOperationException>(() => b.Vm.AttacherDocument(b.Stockage, b.Compte, b.Dialogues));
    }

    [Fact]
    public void Une_modification_marque_le_document_et_suffixe_le_titre_avec_notifications()
    {
        var b = new Banc();
        var titres = new List<string>();
        var documents = new List<string?>();
        b.Vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(MainViewModel.TitreFenetre)) { titres.Add(b.Vm.TitreFenetre); } };
        b.Document.PropertyChanged += (_, e) => documents.Add(e.PropertyName);

        b.Vm.Formulaire["1AJ"].Texte = "1000";
        Assert.True(b.Document.Modifie);
        Assert.Equal("Sans titre* — " + TitreBase, b.Vm.TitreFenetre);
        Assert.Equal(["Sans titre* — " + TitreBase], titres);
        Assert.Contains(nameof(DocumentFoyer.Modifie), documents);

        b.Vm.Formulaire["1AJ"].Texte = "2000";
        Assert.Single(titres);
    }

    // --- Enregistrer sous / Enregistrer ------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Enregistrer_sous_demande_fichier_puis_protection_ecrit_et_met_a_jour_chemin_titre_et_modifie()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Compte());

        Assert.True(await b.Document.EnregistrerSousAsync());

        Assert.Equal(["enregistrer", "protection"], b.Dialogues.Journal);
        Assert.Equal("/memoire/ImpotSource", b.Dialogues.DossierInitial);
        Assert.Equal("foyer.impotsource", b.Dialogues.NomSuggere);
        Assert.Null(b.Dialogues.MessagesProtection[0]);
        Assert.True(b.Stockage.Fichiers.ContainsKey(Chemin));
        Assert.Equal(Chemin, b.Document.CheminCourant);
        Assert.Equal("foyer.impotsource", b.Document.Nom);
        Assert.Equal(ModeProtection.CompteWindows, b.Document.Mode);
        Assert.False(b.Document.Modifie);
        Assert.Equal("foyer.impotsource — " + TitreBase, b.Vm.TitreFenetre);

        b.Vm.Formulaire["1AJ"].Texte = "41000";
        Assert.Equal("foyer.impotsource* — " + TitreBase, b.Vm.TitreFenetre);
    }

    [Fact]
    public async Task Le_fichier_enregistre_ne_contient_pas_la_saisie_en_clair()
    {
        var b = new Banc().Saisir(Salarie).Saisir(("1AJ", "40123"));
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Compte());
        Assert.True(await b.Document.EnregistrerSousAsync());
        var octets = b.Stockage.Fichiers[Chemin];
        Assert.DoesNotContain("40123", Encoding.UTF8.GetString(octets), StringComparison.Ordinal);
        Assert.DoesNotContain("1980", Encoding.UTF8.GetString(octets), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Enregistrer_sans_chemin_equivaut_a_enregistrer_sous()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Compte());
        Assert.True(await b.Document.EnregistrerAsync());
        Assert.Equal(["enregistrer", "protection"], b.Dialogues.Journal);
        Assert.Equal(Chemin, b.Document.CheminCourant);
    }

    [Fact]
    public async Task Enregistrer_reutilise_chemin_et_protection_sans_aucun_dialogue_mode_compte()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Compte());
        Assert.True(await b.Document.EnregistrerSousAsync());
        var premier = b.Stockage.Fichiers[Chemin];
        b.Dialogues.Journal.Clear();

        b.Saisir(("1AJ", "50000"));
        Assert.True(b.Document.Modifie);
        Assert.True(await b.Document.EnregistrerAsync());

        Assert.Empty(b.Dialogues.Journal);
        Assert.False(b.Document.Modifie);
        Assert.Equal(2, b.Stockage.Ecritures);
        Assert.NotEqual(premier, b.Stockage.Fichiers[Chemin]);
    }

    [Fact]
    public async Task Enregistrer_en_mode_mot_de_passe_ne_redemande_pas_le_mot_de_passe_et_le_fichier_s_ouvre_avec_le_meme()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Mot());
        Assert.True(await b.Document.EnregistrerSousAsync());
        Assert.Equal(ModeProtection.MotDePasse, b.Document.Mode);
        b.Dialogues.Journal.Clear();

        b.Saisir(("1AJ", "50000"));
        Assert.True(await b.Document.EnregistrerAsync());
        Assert.Empty(b.Dialogues.Journal);

        var autre = b.Autre("bob");
        autre.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        autre.Dialogues.MotsDePasse.Enqueue(MotDePasse);
        Assert.True(await autre.Document.OuvrirAsync());
        Assert.Equal("50000", autre.Vm.Formulaire["1AJ"].Texte);
    }

    [Fact]
    public async Task Enregistrer_sous_propose_le_nom_du_fichier_courant()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Compte());
        Assert.True(await b.Document.EnregistrerSousAsync());

        var autre = "/memoire/ImpotSource/archive/foyer2.impotsource";
        b.Dialogues.FichiersAEnregistrer.Enqueue(autre);
        b.Dialogues.Protections.Enqueue(Mot());
        Assert.True(await b.Document.EnregistrerSousAsync());
        Assert.Equal("foyer.impotsource", b.Dialogues.NomSuggere);
        Assert.Equal(autre, b.Document.CheminCourant);
        Assert.Equal(ModeProtection.MotDePasse, b.Document.Mode);
    }

    [Fact]
    public async Task Mot_de_passe_different_ou_trop_court_est_redemande_avec_le_message()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.MotDePasse, "premier mot", "second mot"));
        b.Dialogues.Protections.Enqueue(Mot("court"));
        b.Dialogues.Protections.Enqueue(Mot());

        Assert.True(await b.Document.EnregistrerSousAsync());

        Assert.Equal(3, b.Dialogues.MessagesProtection.Count);
        Assert.Null(b.Dialogues.MessagesProtection[0]);
        Assert.Equal("Les deux saisies du mot de passe sont différentes.", b.Dialogues.MessagesProtection[1]);
        Assert.Equal("Le mot de passe doit comporter au moins 8 caractères.", b.Dialogues.MessagesProtection[2]);
        Assert.Empty(b.Dialogues.Erreurs);
    }

    [Fact]
    public async Task Mot_de_passe_avec_un_caractere_non_valide_est_redemande_avec_le_message()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Mot("\uD800abcdefg"));
        b.Dialogues.Protections.Enqueue(Mot());

        Assert.True(await b.Document.EnregistrerSousAsync());

        Assert.Equal(2, b.Dialogues.MessagesProtection.Count);
        Assert.Equal("Le mot de passe contient un caractère non valide.", b.Dialogues.MessagesProtection[1]);
        Assert.Empty(b.Dialogues.Erreurs);
    }

    [Fact]
    public async Task Mot_de_passe_d_ouverture_avec_un_caractere_non_valide_est_traite_comme_incorrect_avec_redemande()
    {
        var source = new Banc().Saisir(Salarie);
        source.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        source.Dialogues.Protections.Enqueue(Mot());
        Assert.True(await source.Document.EnregistrerSousAsync());

        var cible = source.Autre();
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        cible.Dialogues.MotsDePasse.Enqueue("\uD800abcdefg");
        cible.Dialogues.MotsDePasse.Enqueue(MotDePasse);

        Assert.True(await cible.Document.OuvrirAsync());
        Assert.Equal("Mot de passe incorrect.", cible.Dialogues.MessagesMotDePasse[1]);
        Assert.Empty(cible.Dialogues.Erreurs);
    }

    [Fact]
    public async Task Enregistrer_sur_un_chemin_courant_hors_du_dossier_ImpotSource_bascule_sur_enregistrer_sous_sans_erreur()
    {
        var source = await Enregistre(Salarie);
        var ailleurs = "/ailleurs/foyer.impotsource";
        var cible = source.Autre();
        cible.Stockage.Fichiers[ailleurs] = source.Stockage.Fichiers[Chemin];
        cible.Dialogues.FichiersAOuvrir.Enqueue(ailleurs);
        Assert.True(await cible.Document.OuvrirAsync());
        Assert.Equal(ailleurs, cible.Document.CheminCourant);
        cible.Saisir(("1AJ", "41000"));
        cible.Dialogues.Journal.Clear();
        cible.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        cible.Dialogues.Protections.Enqueue(Compte());

        Assert.True(await cible.Document.EnregistrerAsync());

        Assert.Equal(["enregistrer", "protection"], cible.Dialogues.Journal);
        Assert.Empty(cible.Dialogues.Erreurs);
        Assert.Equal(Chemin, cible.Document.CheminCourant);
        Assert.False(cible.Document.Modifie);
    }

    [Theory]
    [InlineData(MotifErreur.FichierIntrouvableOuIllisible)]
    [InlineData(MotifErreur.EcritureImpossible)]
    [InlineData(MotifErreur.FormatNonReconnu)]
    public async Task Enregistrer_traduit_tout_autre_refus_de_verification_par_l_echec_generique(MotifErreur motif)
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Compte());
        Assert.True(await b.Document.EnregistrerSousAsync());
        b.Saisir(("1AJ", "1"));
        var avant = Instantane(b);
        b.Dialogues.Journal.Clear();
        b.Stockage.EchecVerification = motif;

        Assert.False(await b.Document.EnregistrerAsync());

        Assert.Equal(["erreur"], b.Dialogues.Journal);
        Assert.Equal(motif, b.Document.DerniereErreur!.Motif);
        Assert.Single(b.Dialogues.Erreurs);
        AssertInchange(b, avant);
    }

    [Fact]
    public async Task Bascule_de_enregistrer_vers_enregistrer_sous_puis_annulation_de_la_protection_laisse_chemin_et_mode_inchanges()
    {
        var source = await Enregistre(Salarie);
        var ailleurs = "/ailleurs/foyer.impotsource";
        var cible = source.Autre();
        cible.Stockage.Fichiers[ailleurs] = source.Stockage.Fichiers[Chemin];
        cible.Dialogues.FichiersAOuvrir.Enqueue(ailleurs);
        Assert.True(await cible.Document.OuvrirAsync());
        cible.Saisir(("1AJ", "41000"));
        var avant = Instantane(cible);
        var ecrituresAvant = cible.Stockage.Ecritures;
        cible.Dialogues.Journal.Clear();
        cible.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        cible.Dialogues.Protections.Enqueue(null);

        Assert.False(await cible.Document.EnregistrerAsync());

        Assert.Equal(["enregistrer", "protection"], cible.Dialogues.Journal);
        AssertInchange(cible, avant);
        Assert.Equal(ailleurs, cible.Document.CheminCourant);
        Assert.Equal(ModeProtection.CompteWindows, cible.Document.Mode);
        Assert.True(cible.Document.Modifie);
        Assert.Empty(cible.Dialogues.Erreurs);
        Assert.Null(cible.Document.DerniereErreur);
        Assert.Equal(ecrituresAvant, cible.Stockage.Ecritures);
    }

    [Fact]
    public async Task Le_dialogue_de_protection_recoit_le_mode_courant_du_document_puis_le_dernier_choix()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Mot("court"));
        b.Dialogues.Protections.Enqueue(Mot());
        Assert.True(await b.Document.EnregistrerSousAsync());
        // Sans document : compte par défaut ; après un choix « mot de passe » refusé, la présélection suit le dernier choix.
        Assert.Equal([ModeProtection.CompteWindows, ModeProtection.MotDePasse], b.Dialogues.ModesProposes);

        b.Dialogues.ModesProposes.Clear();
        b.Dialogues.FichiersAEnregistrer.Enqueue("/memoire/ImpotSource/autre.impotsource");
        b.Dialogues.Protections.Enqueue(Compte());
        Assert.True(await b.Document.EnregistrerSousAsync());
        Assert.Equal([ModeProtection.MotDePasse], b.Dialogues.ModesProposes);

        b.Dialogues.ModesProposes.Clear();
        b.Dialogues.FichiersAEnregistrer.Enqueue("/memoire/ImpotSource/autre2.impotsource");
        b.Dialogues.Protections.Enqueue(null);
        Assert.False(await b.Document.EnregistrerSousAsync());
        Assert.Equal([ModeProtection.CompteWindows], b.Dialogues.ModesProposes);
    }

    [Fact]
    public void ChoixProtection_ne_revele_ni_le_mot_de_passe_ni_la_confirmation_par_ToString()
    {
        var texte = new ChoixProtection(ModeProtection.MotDePasse, "secret-unique-123", "confirmation-unique-456").ToString();
        Assert.DoesNotContain("secret-unique-123", texte, StringComparison.Ordinal);
        Assert.DoesNotContain("confirmation-unique-456", texte, StringComparison.Ordinal);
        Assert.Contains("MotDePasse", texte, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Annulation_a_chaque_etape_de_l_enregistrement_est_sans_effet()
    {
        var b = new Banc().Saisir(Salarie);
        var avant = Instantane(b);

        // Annulation du choix de fichier.
        b.Dialogues.FichiersAEnregistrer.Enqueue(null);
        Assert.False(await b.Document.EnregistrerSousAsync());
        Assert.Equal(["enregistrer"], b.Dialogues.Journal);
        AssertInchange(b, avant);

        // Annulation du choix de protection.
        b.Dialogues.Journal.Clear();
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(null);
        Assert.False(await b.Document.EnregistrerSousAsync());
        Assert.Equal(["enregistrer", "protection"], b.Dialogues.Journal);
        AssertInchange(b, avant);

        // Annulation pendant la redemande du mot de passe.
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Mot("court"));
        b.Dialogues.Protections.Enqueue(null);
        Assert.False(await b.Document.EnregistrerSousAsync());
        AssertInchange(b, avant);

        Assert.Empty(b.Stockage.Fichiers);
        Assert.Empty(b.Dialogues.Erreurs);
        Assert.Null(b.Document.DerniereErreur);

        // « Enregistrer » sans chemin, annulé : même effet.
        b.Dialogues.FichiersAEnregistrer.Enqueue(null);
        Assert.False(await b.Document.EnregistrerAsync());
        AssertInchange(b, avant);
    }

    [Fact]
    public async Task Annulation_de_enregistrer_sous_conserve_le_chemin_et_la_protection_courants()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Mot());
        Assert.True(await b.Document.EnregistrerSousAsync());
        b.Saisir(("1AJ", "1"));
        var avant = Instantane(b);

        b.Dialogues.FichiersAEnregistrer.Enqueue("/memoire/ImpotSource/autre.impotsource");
        b.Dialogues.Protections.Enqueue(null);
        Assert.False(await b.Document.EnregistrerSousAsync());
        AssertInchange(b, avant);
        Assert.Equal(Chemin, b.Document.CheminCourant);
        Assert.Equal(ModeProtection.MotDePasse, b.Document.Mode);
        Assert.True(b.Document.Modifie);
    }

    [Fact]
    public async Task Emplacement_refuse_affiche_l_erreur_sans_demander_la_protection_et_sans_effet()
    {
        var b = new Banc().Saisir(Salarie);
        var avant = Instantane(b);
        b.Dialogues.FichiersAEnregistrer.Enqueue("/ailleurs/foyer.impotsource");

        Assert.False(await b.Document.EnregistrerSousAsync());

        Assert.Equal(["enregistrer", "erreur"], b.Dialogues.Journal);
        Assert.StartsWith("Emplacement refusé", Assert.Single(b.Dialogues.Erreurs), StringComparison.Ordinal);
        Assert.Equal(MotifErreur.EmplacementRefuse, b.Document.DerniereErreur!.Motif);
        AssertInchange(b, avant);
        Assert.Empty(b.Stockage.Fichiers);
    }

    [Fact]
    public async Task Ecriture_en_echec_affiche_l_erreur_et_laisse_le_document_modifie_et_sans_chemin()
    {
        var b = new Banc().Saisir(Salarie);
        var avant = Instantane(b);
        b.Stockage.EcritureEnEchec = true;
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Compte());

        Assert.False(await b.Document.EnregistrerSousAsync());

        Assert.StartsWith("Écriture impossible", Assert.Single(b.Dialogues.Erreurs), StringComparison.Ordinal);
        Assert.Equal(MotifErreur.EcritureImpossible, b.Document.DerniereErreur!.Motif);
        AssertInchange(b, avant);
        Assert.True(b.Document.Modifie);
    }

    [Fact]
    public async Task Enregistrer_en_echec_sur_un_chemin_courant_le_conserve_et_reste_modifie()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Compte());
        Assert.True(await b.Document.EnregistrerSousAsync());
        b.Saisir(("1AJ", "1"));
        b.Stockage.EcritureEnEchec = true;

        Assert.False(await b.Document.EnregistrerAsync());

        Assert.True(b.Document.Modifie);
        Assert.Equal(Chemin, b.Document.CheminCourant);
        Assert.Single(b.Dialogues.Erreurs);
        b.Stockage.EcritureEnEchec = false;
        Assert.True(await b.Document.EnregistrerAsync());
        Assert.False(b.Document.Modifie);
        Assert.Null(b.Document.DerniereErreur);
    }

    [Fact]
    public async Task Protection_du_compte_indisponible_a_l_ecriture_est_signalee()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var dialogues = new DialoguesScriptes();
        var document = vm.AttacherDocument(new StockageMemoire(), new CompteQuiRefuse(), dialogues);
        dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        dialogues.Protections.Enqueue(Compte());
        Assert.False(await document.EnregistrerSousAsync());
        Assert.Equal(MotifErreur.ProtectionCompteIndisponible, document.DerniereErreur!.Motif);
        Assert.Single(dialogues.Erreurs);
    }

    private sealed class CompteQuiRefuse : IProtectionCompte
    {
        public byte[] Proteger(byte[] donnees) => throw new System.Security.Cryptography.CryptographicException("refus");

        public byte[] Deproteger(byte[] donnees) => throw new System.Security.Cryptography.CryptographicException("refus");
    }

    // --- Ouvrir -------------------------------------------------------------------------------------------------------------------------------------------

    private static async Task<Banc> Enregistre(params (string, string)[] saisie)
    {
        var source = new Banc().Saisir(saisie);
        source.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        source.Dialogues.Protections.Enqueue(Compte());
        Assert.True(await source.Document.EnregistrerSousAsync());
        return source;
    }

    [Fact]
    public async Task Ouvrir_charge_la_saisie_en_une_seule_revalidation_et_un_seul_recalcul()
    {
        var source = await Enregistre(("0DA", "1980"), ("1AJ", "40000"), ("Situation", "M"), ("0DB", "1982"), ("1BJ", "20000"), ("0CF", "2"), ("AltFraisReels1", "3000"));
        var cible = source.Autre();
        var recalculs = 0;
        var saisies = 0;
        cible.Vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(MainViewModel.Etat)) { recalculs++; } };
        cible.Vm.Formulaire.SaisieModifiee += (_, _) => saisies++;
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);

        Assert.True(await cible.Document.OuvrirAsync());

        Assert.Equal(1, recalculs);
        Assert.Equal(1, saisies);
        Assert.Equal(Textes(source.Vm), Textes(cible.Vm));
        Assert.Equal(source.Vm.Lignes.Select(l => (l.Cle, l.Valeur)), cible.Vm.Lignes.Select(l => (l.Cle, l.Valeur)));
        Assert.Equal(Chemin, cible.Document.CheminCourant);
        Assert.False(cible.Document.Modifie);
        Assert.Equal(ModeProtection.CompteWindows, cible.Document.Mode);
        Assert.Equal("foyer.impotsource — " + TitreBase, cible.Vm.TitreFenetre);
        Assert.Equal(["ouvrir"], cible.Dialogues.Journal);
    }

    [Fact]
    public async Task Ouvrir_remet_a_leur_valeur_initiale_les_champs_absents_du_fichier()
    {
        var source = await Enregistre(("0DA", "1980"), ("1AJ", "40000"));
        var cible = source.Autre().Saisir(("0DA", "1970"), ("1AJ", "10"), ("1AK", "99"), ("Situation", "M"), ("0DB", "1971"), ("AltFraisReels2", "5"));
        cible.Dialogues.Confirmations.Enqueue(true);
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await cible.Document.OuvrirAsync());
        Assert.Equal(Textes(source.Vm), Textes(cible.Vm));
        Assert.Equal("C", cible.Vm.Formulaire["Situation"].Texte);
        Assert.Equal(string.Empty, cible.Vm.Formulaire["1AK"].Texte);
    }

    [Fact]
    public async Task Ouvrir_un_fichier_dont_la_saisie_est_invalide_la_reproduit_avec_ses_erreurs()
    {
        var source = await Enregistre(("0DA", "1980"), ("1AJ", "abc"));
        var cible = source.Autre();
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await cible.Document.OuvrirAsync());
        Assert.Equal("abc", cible.Vm.Formulaire["1AJ"].Texte);
        Assert.False(cible.Vm.Formulaire.EstValide);
        Assert.Equal(EtatCalcul.Incomplet, cible.Vm.Etat);
    }

    [Fact]
    public async Task Ouvrir_sans_modification_ne_demande_aucune_confirmation_et_Ouvrir_modifie_en_demande_une()
    {
        var source = await Enregistre(Salarie);

        var propre = source.Autre();
        propre.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await propre.Document.OuvrirAsync());
        Assert.DoesNotContain("confirmer", propre.Dialogues.Journal);

        var modifie = source.Autre().Saisir(("1AJ", "7"));
        modifie.Dialogues.Confirmations.Enqueue(true);
        modifie.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await modifie.Document.OuvrirAsync());
        Assert.Equal(["confirmer", "ouvrir"], modifie.Dialogues.Journal);
        Assert.Equal("40000", modifie.Vm.Formulaire["1AJ"].Texte);
        Assert.False(modifie.Document.Modifie);
    }

    [Fact]
    public async Task Refus_de_l_abandon_des_modifications_n_ouvre_rien_et_ne_change_rien()
    {
        var source = await Enregistre(Salarie);
        var cible = source.Autre().Saisir(("1AJ", "7"), ("0DA", "1990"));
        var avant = Instantane(cible);
        cible.Dialogues.Confirmations.Enqueue(false);

        Assert.False(await cible.Document.OuvrirAsync());

        Assert.Equal(["confirmer"], cible.Dialogues.Journal);
        AssertInchange(cible, avant);
        Assert.True(cible.Document.Modifie);
    }

    [Fact]
    public async Task Annulation_a_chaque_etape_de_l_ouverture_est_sans_effet()
    {
        var source = await Enregistre(Salarie);
        var motDePasse = new Banc().Saisir(Salarie);
        motDePasse.Dialogues.FichiersAEnregistrer.Enqueue("/memoire/ImpotSource/mdp.impotsource");
        motDePasse.Dialogues.Protections.Enqueue(Mot());
        Assert.True(await motDePasse.Document.EnregistrerSousAsync());

        var cible = new Banc().Autre().Saisir(("1AJ", "7"), ("0DA", "1990"));
        cible.Stockage.Fichiers[Chemin] = source.Stockage.Fichiers[Chemin];
        cible.Stockage.Fichiers["/memoire/ImpotSource/mdp.impotsource"] = motDePasse.Stockage.Fichiers["/memoire/ImpotSource/mdp.impotsource"];
        var avant = Instantane(cible);

        // Annulation de la confirmation.
        cible.Dialogues.Confirmations.Enqueue(false);
        Assert.False(await cible.Document.OuvrirAsync());
        AssertInchange(cible, avant);

        // Annulation du choix de fichier.
        cible.Dialogues.Confirmations.Enqueue(true);
        cible.Dialogues.FichiersAOuvrir.Enqueue(null);
        Assert.False(await cible.Document.OuvrirAsync());
        AssertInchange(cible, avant);

        // Annulation de la demande de mot de passe.
        cible.Dialogues.Confirmations.Enqueue(true);
        cible.Dialogues.FichiersAOuvrir.Enqueue("/memoire/ImpotSource/mdp.impotsource");
        cible.Dialogues.MotsDePasse.Enqueue(null);
        Assert.False(await cible.Document.OuvrirAsync());
        AssertInchange(cible, avant);

        Assert.Empty(cible.Dialogues.Erreurs);
        Assert.Null(cible.Document.DerniereErreur);
    }

    [Fact]
    public async Task Mot_de_passe_incorrect_est_redemande_avec_un_message_puis_accepte()
    {
        var source = new Banc().Saisir(Salarie);
        source.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        source.Dialogues.Protections.Enqueue(Mot());
        Assert.True(await source.Document.EnregistrerSousAsync());

        var cible = source.Autre();
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        cible.Dialogues.MotsDePasse.Enqueue("mauvais");
        cible.Dialogues.MotsDePasse.Enqueue(MotDePasse);

        Assert.True(await cible.Document.OuvrirAsync());

        Assert.Equal(2, cible.Dialogues.MessagesMotDePasse.Count);
        Assert.Null(cible.Dialogues.MessagesMotDePasse[0]);
        Assert.Equal("Mot de passe incorrect.", cible.Dialogues.MessagesMotDePasse[1]);
        Assert.Empty(cible.Dialogues.Erreurs);
        Assert.Equal(ModeProtection.MotDePasse, cible.Document.Mode);
        Assert.Equal(Textes(source.Vm), Textes(cible.Vm));
    }

    [Fact]
    public async Task Mot_de_passe_incorrect_puis_abandon_laisse_le_ViewModel_inchange_sans_message_d_erreur()
    {
        var source = new Banc().Saisir(Salarie);
        source.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        source.Dialogues.Protections.Enqueue(Mot());
        Assert.True(await source.Document.EnregistrerSousAsync());

        var cible = source.Autre().Saisir(("1AJ", "7"));
        var avant = Instantane(cible);
        cible.Dialogues.Confirmations.Enqueue(true);
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        cible.Dialogues.MotsDePasse.Enqueue("mauvais");
        cible.Dialogues.MotsDePasse.Enqueue("encore faux");
        cible.Dialogues.MotsDePasse.Enqueue(null);

        Assert.False(await cible.Document.OuvrirAsync());

        Assert.Equal(3, cible.Dialogues.MessagesMotDePasse.Count);
        AssertInchange(cible, avant);
        Assert.Empty(cible.Dialogues.Erreurs);
    }

    [Fact]
    public async Task Fichier_d_un_autre_compte_donne_protection_du_compte_indisponible_et_ViewModel_inchange()
    {
        var source = await Enregistre(Salarie);
        var cible = source.Autre("bob").Saisir(("1AJ", "7"));
        var avant = Instantane(cible);
        cible.Dialogues.Confirmations.Enqueue(true);
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);

        Assert.False(await cible.Document.OuvrirAsync());

        Assert.Equal(MotifErreur.ProtectionCompteIndisponible, cible.Document.DerniereErreur!.Motif);
        Assert.Contains("compte", Assert.Single(cible.Dialogues.Erreurs), StringComparison.Ordinal);
        AssertInchange(cible, avant);
    }

    public static TheoryData<string, MotifErreur> OuverturesEnEchec => new()
    {
        { "absent", MotifErreur.FichierIntrouvableOuIllisible },
        { "texte", MotifErreur.FormatNonReconnu },
        { "version", MotifErreur.VersionFormatInconnue },
        { "mode", MotifErreur.ModeProtectionInconnu },
        { "falsifie", MotifErreur.FichierCorrompu },
        { "tronque", MotifErreur.FichierCorrompu },
    };

    [Theory]
    [MemberData(nameof(OuverturesEnEchec))]
    public async Task Chaque_motif_d_echec_d_ouverture_est_affiche_en_francais_et_laisse_le_ViewModel_inchange(string cas, MotifErreur motif)
    {
        var source = await Enregistre(Salarie);
        var cible = source.Autre().Saisir(("1AJ", "7"));
        var valide = source.Stockage.Fichiers[Chemin];
        var fichier = cas switch
        {
            "texte" => Encoding.UTF8.GetBytes("Un simple fichier texte, bien assez long pour un en-tête."),
            "version" => [.. valide[..8], 2, 0, .. valide[10..]],
            "mode" => [.. valide[..10], 9, .. valide[11..]],
            "falsifie" => [.. valide[..^1], (byte)(valide[^1] ^ 1)],
            "tronque" => valide[..^5],
            _ => null,
        };
        if (fichier is not null)
        {
            cible.Stockage.Fichiers[Chemin] = fichier;
        }
        else
        {
            cible.Stockage.Fichiers.Remove(Chemin);
        }

        var avant = Instantane(cible);
        cible.Dialogues.Confirmations.Enqueue(true);
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);

        Assert.False(await cible.Document.OuvrirAsync());

        Assert.Equal(motif, cible.Document.DerniereErreur!.Motif);
        var message = Assert.Single(cible.Dialogues.Erreurs);
        Assert.Equal(cible.Document.DerniereErreur.Message, message);
        Assert.Matches("^[A-ZÉ]", message);
        AssertInchange(cible, avant);
    }

    [Theory]
    [InlineData("{\"contenu\":2,\"millesime\":2025,\"champs\":{}}")]
    [InlineData("{\"contenu\":1,\"millesime\":2024,\"champs\":{}}")]
    [InlineData("{\"contenu\":1,\"millesime\":2025,\"champs\":{\"1AJ\":\"5\",\"9ZZ\":\"1\"}}")]
    [InlineData("pas du json")]
    public async Task Contenu_invalide_dans_un_fichier_authentique_laisse_le_ViewModel_inchange(string json)
    {
        var cible = new Banc().Saisir(("1AJ", "7"));
        var fichier = FormatFichier.Ecrire(Encoding.UTF8.GetBytes(json), ProtectionDocument.Compte(), cible.Compte);
        cible.Stockage.Fichiers[Chemin] = fichier;
        var avant = Instantane(cible);
        cible.Dialogues.Confirmations.Enqueue(true);
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);

        Assert.False(await cible.Document.OuvrirAsync());

        Assert.Equal(MotifErreur.ContenuInvalide, cible.Document.DerniereErreur!.Motif);
        Assert.Single(cible.Dialogues.Erreurs);
        AssertInchange(cible, avant);
    }

    [Fact]
    public async Task Une_ouverture_reussie_efface_la_derniere_erreur()
    {
        var source = await Enregistre(Salarie);
        var cible = source.Autre();
        cible.Dialogues.FichiersAOuvrir.Enqueue("/memoire/ImpotSource/absent.impotsource");
        Assert.False(await cible.Document.OuvrirAsync());
        Assert.NotNull(cible.Document.DerniereErreur);
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await cible.Document.OuvrirAsync());
        Assert.Null(cible.Document.DerniereErreur);
    }

    [Fact]
    public async Task Apres_ouverture_Enregistrer_reecrit_au_meme_chemin_avec_la_meme_protection_sans_dialogue()
    {
        var source = await Enregistre(Salarie);
        var cible = source.Autre();
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await cible.Document.OuvrirAsync());
        cible.Dialogues.Journal.Clear();
        cible.Saisir(("1AJ", "41000"));

        Assert.True(await cible.Document.EnregistrerAsync());

        Assert.Empty(cible.Dialogues.Journal);
        var relu = source.Autre();
        relu.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await relu.Document.OuvrirAsync());
        Assert.Equal("41000", relu.Vm.Formulaire["1AJ"].Texte);
    }

    // --- Fermeture ----------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void PeutFermer_sans_modification_ne_demande_rien()
    {
        var b = new Banc();
        Assert.True(b.Document.PeutFermer());
        Assert.Empty(b.Dialogues.Journal);
    }

    [Fact]
    public void PeutFermer_modifie_demande_confirmation_et_respecte_la_reponse()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.Confirmations.Enqueue(false);
        Assert.False(b.Document.PeutFermer());
        b.Dialogues.Confirmations.Enqueue(true);
        Assert.True(b.Document.PeutFermer());
        Assert.Equal(["confirmer", "confirmer"], b.Dialogues.Journal);
        Assert.True(b.Document.Modifie);
    }

    [Fact]
    public async Task PeutFermer_apres_enregistrement_ne_demande_rien()
    {
        var b = await Enregistre(Salarie);
        b.Dialogues.Journal.Clear();
        Assert.True(b.Document.PeutFermer());
        Assert.Empty(b.Dialogues.Journal);
    }

    // --- Mot de passe non conservé ---------------------------------------------------------------------------------------------------------------------

    private static byte[] CleDe(DocumentFoyer document)
    {
        var protection = (ProtectionDocument)typeof(DocumentFoyer).GetField("_protection", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(document)!;
        return (byte[])typeof(ProtectionDocument).GetField("_cle", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(protection)!;
    }

    [Fact]
    public async Task La_protection_remplacee_par_un_enregistrement_reussi_est_effacee()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Mot());
        Assert.True(await b.Document.EnregistrerSousAsync());
        var ancienne = CleDe(b.Document);
        Assert.Contains(ancienne, o => o != 0);

        // Enregistrer réutilise la même protection : elle ne doit pas être effacée.
        b.Saisir(("1AJ", "1"));
        Assert.True(await b.Document.EnregistrerAsync());
        Assert.Contains(ancienne, o => o != 0);
        Assert.Same(ancienne, CleDe(b.Document));

        b.Dialogues.FichiersAEnregistrer.Enqueue("/memoire/ImpotSource/autre.impotsource");
        b.Dialogues.Protections.Enqueue(Compte());
        Assert.True(await b.Document.EnregistrerSousAsync());

        Assert.All(ancienne, o => Assert.Equal(0, o));
    }

    [Fact]
    public async Task La_protection_remplacee_par_une_ouverture_reussie_est_effacee()
    {
        var source = new Banc().Saisir(Salarie);
        source.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        source.Dialogues.Protections.Enqueue(Mot());
        Assert.True(await source.Document.EnregistrerSousAsync());
        var cible = source.Autre();
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        cible.Dialogues.MotsDePasse.Enqueue(MotDePasse);
        Assert.True(await cible.Document.OuvrirAsync());
        var ancienne = CleDe(cible.Document);
        Assert.Contains(ancienne, o => o != 0);

        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        cible.Dialogues.MotsDePasse.Enqueue(MotDePasse);
        Assert.True(await cible.Document.OuvrirAsync());

        Assert.All(ancienne, o => Assert.Equal(0, o));
        Assert.Contains(CleDe(cible.Document), o => o != 0);
    }

    [Fact]
    public async Task Une_ouverture_en_echec_ou_annulee_n_efface_pas_la_protection_courante()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Mot());
        Assert.True(await b.Document.EnregistrerSousAsync());
        var cle = CleDe(b.Document);
        b.Dialogues.FichiersAOuvrir.Enqueue("/memoire/ImpotSource/absent.impotsource");
        Assert.False(await b.Document.OuvrirAsync());
        b.Dialogues.FichiersAOuvrir.Enqueue(null);
        Assert.False(await b.Document.OuvrirAsync());
        Assert.Contains(cle, o => o != 0);
    }

    [Fact]
    public async Task Le_mot_de_passe_n_est_conserve_ni_par_le_document_ni_par_la_protection()
    {
        var b = new Banc().Saisir(Salarie);
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(Mot("secret-tres-particulier"));
        Assert.True(await b.Document.EnregistrerSousAsync());

        var cible = b.Autre();
        cible.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        cible.Dialogues.MotsDePasse.Enqueue("secret-tres-particulier");
        Assert.True(await cible.Document.OuvrirAsync());

        foreach (var document in new[] { b.Document, cible.Document })
        {
            Assert.DoesNotContain("secret-tres-particulier", Valeurs(document), StringComparer.Ordinal);
            Assert.DoesNotContain(Encoding.UTF8.GetBytes("secret-tres-particulier").ToHexString(), Valeurs(document), StringComparer.Ordinal);
        }
    }

    /// <summary>Représentation textuelle (chaînes et octets en hexadécimal) de tous les champs d'instance du graphe document → protection.</summary>
    private static IEnumerable<string> Valeurs(object racine)
    {
        var vus = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var pile = new Stack<object>([racine]);
        while (pile.Count > 0)
        {
            var o = pile.Pop();
            if (!vus.Add(o) || o is MainViewModel or IStockageFoyer or IProtectionCompte or IDialogues or Delegate)
            {
                continue;
            }

            foreach (var f in o.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            {
                switch (f.GetValue(o))
                {
                    case string s:
                        yield return s;
                        break;
                    case byte[] octets:
                        yield return octets.ToHexString();
                        yield return Encoding.UTF8.GetString(octets);
                        break;
                    case ProtectionDocument p:
                        pile.Push(p);
                        break;
                }
            }
        }
    }
}

internal static class ExtensionsOctets
{
    internal static string ToHexString(this byte[] octets) => Convert.ToHexString(octets);
}
