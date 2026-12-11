using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.Avis.AvisIr;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Refus de tout autre document par l'adaptateur de l'avis d'impôt sur le revenu, tests croisés avec l'avis de taxe foncière et la liasse (aucun ne doit être pris pour l'autre), aiguillage de l'import de document par
/// identifiant de descripteur, garde des postes, sections et tableaux attendus (J39, étape 1, passe A ; D58).
/// </summary>
public class RefusEtAiguillageAvisImpotRevenuTests
{
    private const string PhraseNonAvis = "Ce document n'est pas un avis d'impôt sur le revenu : aucun nombre n'a été lu.";

    private static ExtractionMots Extraire(byte[] pdf) => ExtracteurPdf.ExtraireMotsDiagnostiques(pdf);

    [Fact]
    public void Un_avis_de_taxe_fonciere_fictif_est_refuse_sans_aucun_nombre_lu()
    {
        var r = LectureAvisImpotRevenu.Lire(Extraire(new AvisTaxeFonciereFictif().Pdf()));

        Assert.False(r.EstReconnu);
        Assert.Equal(PhraseNonAvis, r.Message);
        Assert.Empty(r.Valeurs);
        Assert.Empty(r.Controles);
    }

    [Fact]
    public void Une_liasse_fictive_est_refusee_sans_aucun_nombre_lu()
    {
        var r = LectureAvisImpotRevenu.Lire(Extraire(new LiasseFictive().Pdf()));

        Assert.False(r.EstReconnu);
        Assert.Equal(PhraseNonAvis, r.Message);
        Assert.Empty(r.Valeurs);
    }

    [Fact]
    public void Une_declaration_fictive_est_refusee_sans_aucun_nombre_lu()
    {
        var r = LectureAvisImpotRevenu.Lire(Extraire(PdfDeTest.DeclarationStandard()));

        Assert.False(r.EstReconnu);
        Assert.Equal(PhraseNonAvis, r.Message);
        Assert.Empty(r.Valeurs);
    }

    [Fact]
    public void Un_pdf_quelconque_est_refuse_sans_aucun_nombre_lu()
    {
        var r = LectureAvisImpotRevenu.Lire(Extraire(PdfDeTest.Creer(["Courrier fictif sans rapport", "Montant de 1 234 euros au 15/10/2026"])));

        Assert.False(r.EstReconnu);
        Assert.Equal(PhraseNonAvis, r.Message);
        Assert.Empty(r.Valeurs);
    }

    [Fact]
    public void Un_avis_d_impot_sur_le_revenu_n_est_pas_lu_par_les_descripteurs_des_autres_documents_meme_ensemble()
    {
        var extraction = new AvisImpotRevenuFictif().Extraction();
        var tous = RegistreDescripteurs.Tous().ToList();

        var lecture = MoteurLecture.Lire(extraction, tous);

        // Les trois descripteurs publiés ensemble : seul celui de l'avis correspond, aucun format concurrent.
        Assert.True(lecture.EstReconnu, lecture.Message);
        Assert.Equal("avis-impot-revenu-2026", lecture.Document!.Descripteur.Id);
    }

    [Fact]
    public void Un_pdf_sans_texte_ou_a_glyphes_illisibles_garde_la_phrase_du_moteur()
    {
        var vide = new ExtractionMots([], []);

        var r = LectureAvisImpotRevenu.Lire(vide);

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.PdfSansTexte, r.Motif);
    }

    // --- Aiguillage ------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Seul_un_ensemble_de_descripteurs_d_avis_d_impot_sur_le_revenu_du_module_IR_est_aiguille_vers_l_adaptateur()
    {
        var avis = AvisImpotRevenuFictif.Descripteur();

        Assert.True(LectureAvisImpotRevenu.Concerne([avis]));
        Assert.False(LectureAvisImpotRevenu.Concerne([]));
        Assert.False(LectureAvisImpotRevenu.Concerne([LiasseFictive.Descripteur()]));
        Assert.False(LectureAvisImpotRevenu.Concerne([AvisTaxeFonciereFictif.Descripteur()]));
        Assert.False(LectureAvisImpotRevenu.Concerne([avis, LiasseFictive.Descripteur()]));
        Assert.False(LectureAvisImpotRevenu.Concerne([avis with { Module = ModuleCible.TaxeFonciere }]));
        Assert.False(LectureAvisImpotRevenu.Concerne([avis with { Id = "liasse-demo" }]));
        Assert.False(LectureAvisTaxeFonciere.Concerne([avis]));
    }

    [Fact]
    public void L_import_de_document_passe_par_l_adaptateur_de_l_avis_et_son_refus_cite_les_annees()
    {
        var dialogues = new DialoguesScriptes();
        var document = new Coquille(new MainViewModel(Outils.Parametres)).AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), dialogues);
        var pdf = new AvisImpotRevenuFictif { Annee = 2023 }.Pdf();

        var lu = document.LecteurDocument(ExtracteurPdf.ExtraireMotsDiagnostiques(pdf), [AvisImpotRevenuFictif.Descripteur()]);

        Assert.False(lu.EstReconnu);
        Assert.Equal(MotifImport.MillesimeDifferent, lu.Motif);
        Assert.Equal(2023, lu.AnneeLue);
        Assert.Contains("revenus 2023", lu.Message, StringComparison.Ordinal);
        Assert.Contains("2024", lu.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void L_import_de_document_lit_un_avis_2025_et_un_avis_2024_par_l_aiguillage()
    {
        var dialogues = new DialoguesScriptes();
        var document = new Coquille(new MainViewModel(Outils.Parametres)).AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), dialogues);

        var lu2025 = document.LecteurDocument(ExtracteurPdf.ExtraireMotsDiagnostiques(new AvisImpotRevenuFictif().Pdf()), [AvisImpotRevenuFictif.Descripteur()]);
        var lu2024 = document.LecteurDocument(ExtracteurPdf.ExtraireMotsDiagnostiques(new AvisImpotRevenuFictif { Annee = 2024 }.Pdf()), [AvisImpotRevenuFictif.Descripteur()]);

        Assert.True(lu2025.EstReconnu, lu2025.Message);
        Assert.Equal(2025, lu2025.Document!.Millesime);
        Assert.True(lu2024.EstReconnu, lu2024.Message);
        Assert.Equal(2024, lu2024.Document!.Millesime);
        Assert.Equal(45678m, Assert.Single(lu2024.Document.Valeurs, v => v.PosteId == "rfr").Valeur);
    }

    // --- Garde du registre -----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Chaque_descripteur_aiguille_vers_l_adaptateur_de_l_avis_d_impot_sur_le_revenu_porte_postes_sections_et_tableaux_attendus()
    {
        var aiguilles = RegistreDescripteurs.Tous().Where(d => LectureAvisImpotRevenu.Concerne([d])).ToList();

        // Contrôles positifs : l'avis 2026 est bien aiguillé, les listes sont complètes et sans doublon (sinon la garde serait vacueusement verte).
        Assert.Contains(aiguilles, d => d.Id == "avis-impot-revenu-2026");
        Assert.Equal(["rfr"], LectureAvisImpotRevenu.PostesAttendus);
        Assert.Equal(["deficits", "plafond", "autres"], LectureAvisImpotRevenu.SectionsAttendues);
        Assert.Equal(["plafond", "plafond-seul"], LectureAvisImpotRevenu.TableauxAttendus);

        foreach (var d in aiguilles)
        {
            var postes = d.Postes.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
            var sections = d.Sections.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
            var tableaux = d.Tableaux.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
            var absents = LectureAvisImpotRevenu.PostesAttendus.Where(p => !postes.Contains(p)).Select(p => "poste " + p)
                .Concat(LectureAvisImpotRevenu.SectionsAttendues.Where(s => !sections.Contains(s)).Select(s => "section " + s))
                .Concat(LectureAvisImpotRevenu.TableauxAttendus.Where(t => !tableaux.Contains(t)).Select(t => "tableau " + t))
                .ToList();
            Assert.True(absents.Count == 0, $"{d.Id} v{d.Version} ne porte pas ce que l'adaptateur attend : {string.Join(", ", absents)}.");
        }
    }

    [Fact]
    public void Un_descripteur_sans_section_ni_tableau_attendus_donne_des_blocs_non_trouves_et_jamais_une_exception()
    {
        var nu = AvisImpotRevenuFictif.Descripteur() with { Sections = [], Tableaux = [] };
        // Descripteur tronqué : les pages restent (identité), mais sections et tableaux sont absents.
        nu = nu with { Pages = nu.Pages };
        var extraction = new AvisImpotRevenuFictif().Extraction();

        var r = Record.Exception(() => LectureAvisImpotRevenu.Lire(extraction, [nu]));

        Assert.Null(r);
        var lu = LectureAvisImpotRevenu.Lire(extraction, [nu]);
        Assert.True(lu.EstReconnu, lu.Message);
        Assert.Empty(Deficits(lu));
        Assert.Equal(NiveauValeurAvis.NonTrouve, V(lu, "plafond-declarant-1").Niveau);
        Assert.Equal(NiveauValeurAvis.NonTrouve, V(lu, "taux-moyen").Niveau);
        Assert.Equal(45678m, V(lu, "rfr").Valeur);
    }
}
