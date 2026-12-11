using ImpotSource.Presentation;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Import.Bilan;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Bilan;

/// <summary>
/// Aiguillage depuis <see cref="DocumentFoyer.ImporterDocumentAsync"/> (J40, étape 1, D59) : les descripteurs du module Location meublée (liasse 2033 et bilan de cabinet) passent par l'adaptateur de lecture du bilan ;
/// un PDF qui contient la liasse et les pages du cabinet n'est plus refusé pour « plusieurs formats », et un PDF qui ne contient ni l'une ni les autres reçoit la phrase fixe. Aucune valeur n'est écrite à cette étape pour le cabinet.
/// </summary>
public sealed class AiguillageBilanLmnpTests
{
    private const string CheminPdf = "/memoire/Telechargements/bilan.pdf";

    private static readonly IReadOnlyList<DescripteurDocument> Descripteurs = RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.LocationMeublee).ToList();

    private sealed class Banc
    {
        public Banc()
        {
            var vm = new MainViewModel(Outils.Parametres);
            Coquille = new Coquille(vm);
            Document = Coquille.AttacherDocument(Stockage, new CompteSimule("alice"), Dialogues);
        }

        public Coquille Coquille { get; }

        public StockageMemoire Stockage { get; } = new();

        public DialoguesScriptes Dialogues { get; } = new();

        public DocumentFoyer Document { get; }

        public Task<bool> Importer(byte[] pdf)
        {
            Stockage.Fichiers[CheminPdf] = pdf;
            Dialogues.FichiersPdf.Enqueue(CheminPdf);
            Dialogues.Relectures.Enqueue(true);
            return Document.ImporterDocumentAsync(Descripteurs);
        }
    }

    [Fact]
    public void Le_lecteur_par_defaut_aiguille_la_liasse_et_le_cabinet_vers_l_adaptateur_du_bilan()
    {
        var banc = new Banc();
        var pdf = new BilanCabinetFictif { Liasse = new LiasseFictive() }.Pdf();

        var r = banc.Document.LecteurDocument(ExtracteurPdf.ExtraireMotsDiagnostiques(pdf), Descripteurs);

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal("liasse-2033-2026", r.Document!.Descripteur.Id);
        Assert.Equal(4, r.Document.ControlesCroises.Count);
    }

    [Fact]
    public async Task Un_pdf_sans_liasse_ni_cabinet_donne_la_phrase_fixe_et_aucune_relecture()
    {
        var banc = new Banc();

        // J54 (D73) : une déclaration ou un avis est refusé en nommant son bouton (RefusNommesParBoutonTests) ; un PDF inconnu garde la phrase fixe.
        var applique = await banc.Importer(PdfDeTest.Creer(["Texte quelconque", "sans aucun repère connu"]));

        Assert.False(applique);
        Assert.Empty(banc.Dialogues.RelecturesRecues);
        var erreur = banc.Document.DerniereErreurImport!;
        Assert.Equal(MotifImport.DocumentNonReconnu, erreur.Motif);
        Assert.Equal(TextesBilanLmnp.AucunDocument, erreur.Message);
    }

    [Fact]
    public async Task Les_pages_du_cabinet_seules_ouvrent_la_relecture_avec_trois_lignes_applicables_mais_aucune_cochable_sans_logement_choisi()
    {
        var banc = new Banc();

        var applique = await banc.Importer(new BilanCabinetFictif().Pdf());

        Assert.False(applique);
        var relecture = Assert.Single(banc.Dialogues.RelecturesRecues);
        Assert.Equal("Bilan et compte de résultat du cabinet comptable, exercice clos en 2025", relecture.Titre);
        Assert.Equal(13, relecture.Lignes.Count);
        Assert.Equal(10, relecture.Lignes.Count(l => l.EstControleSeul));
        Assert.Equal(3, relecture.LignesAffichees.Count);
        Assert.All(relecture.Lignes, l => Assert.False(l.PeutRetenir));
        Assert.True(relecture.ADesControlesSeuls);
    }

    [Fact]
    public async Task La_liasse_et_le_cabinet_ouvrent_la_relecture_de_la_liasse_avec_les_controles_croises()
    {
        var banc = new Banc();

        await banc.Importer(new BilanCabinetFictif { Liasse = new LiasseFictive() }.Pdf());

        var relecture = Assert.Single(banc.Dialogues.RelecturesRecues);
        Assert.Contains("Liasse fiscale 2033", relecture.Titre, StringComparison.Ordinal);
        Assert.Equal(4, relecture.Controles.Count(c => c.Phrase.Contains("liasse", StringComparison.Ordinal) && c.Phrase.Contains("cabinet", StringComparison.Ordinal)));
        Assert.Contains(relecture.Lignes, l => l.PosteId == "cabinet-resultat-exercice" && l.EstControleSeul);
        Assert.Contains(relecture.Lignes, l => l.PosteId == "c-420" && !l.EstControleSeul);
    }
}
