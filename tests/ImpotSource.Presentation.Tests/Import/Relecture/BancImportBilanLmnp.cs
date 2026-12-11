using ImpotSource.Core;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>Banc commun aux tests de l'import d'un bilan de cabinet (J40, étape 2) : coquille, module Location meublée, document du foyer et dialogues scriptés ; PDF fictifs en mémoire.</summary>
internal sealed class BancImportBilanLmnp
{
    private const string CheminPdf = "/memoire/Telechargements/bilan.pdf";

    public BancImportBilanLmnp()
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

    public RelectureImport Relecture => Assert.Single(Dialogues.RelecturesRecues);

    /// <summary>Prépare le choix du PDF et la réponse de la relecture ; <paramref name="geste"/> : gestes de l'utilisateur avant la réponse.</summary>
    public BancImportBilanLmnp Preparer(byte[] pdf, Action<RelectureImport>? geste = null, bool appliquer = true)
    {
        Stockage.Fichiers[CheminPdf] = pdf;
        Dialogues.FichiersPdf.Enqueue(CheminPdf);
        Dialogues.Relectures.Enqueue(appliquer);
        Dialogues.ActionRelecture = geste;
        return this;
    }

    public Task<bool> Importer() => Document.ImporterDocumentAsync([.. RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.LocationMeublee)]);

    public string Serialise() => System.Convert.ToHexString(ContenuFoyer.Serialiser(Vm.Formulaire, Vm.SectionsFichier));

    /// <summary>Choisit le premier logement et coche la confirmation.</summary>
    public static void Confirmer(RelectureImport r)
    {
        r.Choix!.Selection = r.Choix.Options[0];
        r.Choix.Confirme = true;
    }

    public static LigneRelecture Ligne(RelectureImport r, string poste) => r.Lignes.Single(l => l.PosteId == poste);

    public static ImmobilisationSaisie Immo(BienSaisie b, NatureImmobilisation nature) => b.Immobilisations.First(i => i.Nature == nature);

    /// <summary>Logement fictif du guide G4 : terrain et construction en service à la date donnée ; agencements et mobilier à la demande.</summary>
    public static BienSaisie Studio(ModuleLmnp m, string miseEnService = "01/04/2022", bool agencements = false, bool mobilier = false, bool terrain = true)
    {
        using (m.GrouperModifications())
        {
            var b = m.AjouterBien();
            b.Libelle.Texte = "Studio rue des Acacias";
            if (terrain)
            {
                Ajouter(b, "Terrain", NatureImmobilisation.Terrain, miseEnService);
            }

            Ajouter(b, "Constructions", NatureImmobilisation.Construction, miseEnService);
            if (agencements)
            {
                Ajouter(b, "Agencements", NatureImmobilisation.AgencementsTravaux, miseEnService);
            }

            if (mobilier)
            {
                Ajouter(b, "Mobilier", NatureImmobilisation.Mobilier, miseEnService);
            }

            return b;
        }
    }

    private static void Ajouter(BienSaisie b, string libelle, NatureImmobilisation nature, string miseEnService)
    {
        var i = b.AjouterImmobilisation();
        i.Libelle.Texte = libelle;
        i.Nature = nature;
        i.MiseEnService.Texte = miseEnService;
    }
}
