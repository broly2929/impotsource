using ImpotSource.Presentation.Enregistrement;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>Dossier initial des dialogues (D31) : Documents au départ, puis dossier du dernier fichier ouvert ou enregistré avec succès ; un échec ne change rien.</summary>
public class DossierInitialTests
{
    private const string Documents = "/memoire/Documents";
    private const string Bureau = "/memoire/Bureau";
    private const string Telechargements = "/memoire/Téléchargements";

    private static readonly ChoixProtection Compte = new(ModeProtection.CompteWindows, null, null);

    private sealed class Banc
    {
        public Banc(StockageMemoire? stockage = null)
        {
            Stockage = stockage ?? new StockageMemoire();
            Vm = Outils.Remplir(new MainViewModel(Outils.Parametres), ("0DA", "1980"), ("1AJ", "40000"));
            Document = Vm.AttacherDocument(Stockage, new CompteSimule("alice"), Dialogues);
        }

        public StockageMemoire Stockage { get; }

        public MainViewModel Vm { get; }

        public DialoguesScriptes Dialogues { get; } = new();

        public DocumentFoyer Document { get; }

        public async Task<bool> EnregistrerSous(string chemin)
        {
            Dialogues.FichiersAEnregistrer.Enqueue(chemin);
            Dialogues.Protections.Enqueue(Compte);
            return await Document.EnregistrerSousAsync();
        }

        public async Task<bool> Ouvrir(string? chemin)
        {
            Dialogues.FichiersAOuvrir.Enqueue(chemin);
            return await Document.OuvrirAsync();
        }
    }

    [Fact]
    public async Task Au_depart_les_deux_dialogues_proposent_Documents()
    {
        var b = new Banc();

        Assert.False(await b.Ouvrir(null));
        Assert.Equal(Documents, b.Dialogues.DossierInitialOuverture);

        b.Dialogues.FichiersAEnregistrer.Enqueue(null);
        Assert.False(await b.Document.EnregistrerSousAsync());
        Assert.Equal(Documents, b.Dialogues.DossierInitial);
    }

    [Fact]
    public async Task Apres_un_enregistrement_reussi_les_deux_dialogues_proposent_le_dossier_du_fichier()
    {
        var b = new Banc();
        Assert.True(await b.EnregistrerSous(Bureau + "/foyer.impotsource"));

        Assert.False(await b.Ouvrir(null));
        Assert.Equal(Bureau, b.Dialogues.DossierInitialOuverture);

        b.Dialogues.FichiersAEnregistrer.Enqueue(null);
        Assert.False(await b.Document.EnregistrerSousAsync());
        Assert.Equal(Bureau, b.Dialogues.DossierInitial);
    }

    [Fact]
    public async Task Apres_une_ouverture_reussie_le_dossier_du_fichier_ouvert_est_propose_puis_celui_du_dernier_enregistrement()
    {
        var source = new Banc();
        Assert.True(await source.EnregistrerSous(Telechargements + "/ancien.impotsource"));

        var b = new Banc(source.Stockage);
        Assert.True(await b.Ouvrir(Telechargements + "/ancien.impotsource"));
        b.Dialogues.FichiersAEnregistrer.Enqueue(null);
        Assert.False(await b.Document.EnregistrerSousAsync());
        Assert.Equal(Telechargements, b.Dialogues.DossierInitial);

        Assert.True(await b.EnregistrerSous(Bureau + "/copie.impotsource"));
        Assert.False(await b.Ouvrir(null));
        Assert.Equal(Bureau, b.Dialogues.DossierInitialOuverture);
    }

    [Fact]
    public async Task Un_echec_d_ouverture_ne_change_pas_le_dossier()
    {
        var b = new Banc();
        Assert.True(await b.EnregistrerSous(Bureau + "/foyer.impotsource"));

        Assert.False(await b.Ouvrir(Telechargements + "/absent.impotsource"));
        Assert.Equal(MotifErreur.FichierIntrouvableOuIllisible, b.Document.DerniereErreur!.Motif);

        Assert.False(await b.Ouvrir(null));
        Assert.Equal(Bureau, b.Dialogues.DossierInitialOuverture);
        b.Dialogues.FichiersAEnregistrer.Enqueue(null);
        Assert.False(await b.Document.EnregistrerSousAsync());
        Assert.Equal(Bureau, b.Dialogues.DossierInitial);
    }

    [Fact]
    public async Task Un_echec_d_enregistrement_ne_change_pas_le_dossier_au_depart_comme_apres_un_succes()
    {
        var b = new Banc();

        // Échec avant tout succès : le dossier reste Documents.
        b.Stockage.EcritureEnEchec = true;
        Assert.False(await b.EnregistrerSous(Telechargements + "/foyer.impotsource"));
        Assert.False(await b.Ouvrir(null));
        Assert.Equal(Documents, b.Dialogues.DossierInitialOuverture);

        // Emplacement refusé : idem.
        b.Stockage.EcritureEnEchec = false;
        b.Dialogues.FichiersAEnregistrer.Enqueue("/depot-git/foyer.impotsource");
        Assert.False(await b.Document.EnregistrerSousAsync());
        Assert.False(await b.Ouvrir(null));
        Assert.Equal(Documents, b.Dialogues.DossierInitialOuverture);

        // Succès puis échec : le dossier du succès est conservé.
        Assert.True(await b.EnregistrerSous(Bureau + "/foyer.impotsource"));
        b.Stockage.EcritureEnEchec = true;
        Assert.False(await b.EnregistrerSous(Telechargements + "/autre.impotsource"));
        Assert.False(await b.Ouvrir(null));
        Assert.Equal(Bureau, b.Dialogues.DossierInitialOuverture);
    }

    [Fact]
    public async Task Une_annulation_ne_change_pas_le_dossier()
    {
        var b = new Banc();
        Assert.True(await b.EnregistrerSous(Bureau + "/foyer.impotsource"));

        b.Dialogues.FichiersAEnregistrer.Enqueue(Telechargements + "/autre.impotsource");
        b.Dialogues.Protections.Enqueue(null);
        Assert.False(await b.Document.EnregistrerSousAsync());

        Assert.False(await b.Ouvrir(null));
        Assert.Equal(Bureau, b.Dialogues.DossierInitialOuverture);
    }
}
