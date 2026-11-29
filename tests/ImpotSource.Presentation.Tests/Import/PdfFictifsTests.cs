using System.Text;
using System.Text.Json;
using ImpotSource.Core.Tests;
using ImpotSource.OutilPdfFictif;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>
/// PDF fictifs (D32) : fixtures versionnées identiques à la sortie de l'outil <c>tools/pdf-fictif</c>, aller-retour sur tous les golden J8 (PDF généré → import → champs égaux à la
/// <c>Saisie</c>), cas d'erreur, case inconnue. Foyers fictifs seulement ; aucun vrai PDF.
/// </summary>
public class PdfFictifsTests
{
    private const string CheminPdf = "/memoire/Telechargements/declaration.pdf";

    private static string DossierFixtures => Path.Combine(DossierTemporaire.RacineDuDepot(), "tests", "ImpotSource.Presentation.Tests", "Import", "PdfFictifs");

    private static IReadOnlyList<PdfFictif> Fixtures => GenerateurPdf.Fixtures(GoldenViewModelTests.Dossier);

    public static TheoryData<string> NomsFixtures
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var f in GenerateurPdf.Fixtures(GoldenViewModelTests.Dossier))
            {
                data.Add(f.NomFichier);
            }

            return data;
        }
    }

    public static TheoryData<string> Declarations2025
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var cas in GenerateurPdf.CasDeclaration)
            {
                data.Add(cas);
            }

            return data;
        }
    }

    private static byte[] Fixture(string nom) => File.ReadAllBytes(Path.Combine(DossierFixtures, nom));

    private static ResultatAnalyse Analyser(byte[] pdf, int millesime = 2025) => AnalyseDeclaration.Analyser(ExtracteurPdf.Extraire(pdf), millesime);

    // --- (a) Fixtures identiques à la sortie de l'outil ----------------------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(NomsFixtures))]
    public void Chaque_fixture_versionnee_est_identique_octet_pour_octet_a_la_sortie_de_l_outil(string nom)
    {
        var attendu = Fixtures.Single(f => f.NomFichier == nom).Octets;
        var chemin = Path.Combine(DossierFixtures, nom);

        Assert.True(File.Exists(chemin), "Fixture absente : régénérer (dotnet run --project tools/pdf-fictif) : " + nom);
        Assert.True(attendu.AsSpan().SequenceEqual(File.ReadAllBytes(chemin)), "Fixture différente de la sortie de l'outil : " + nom);
    }

    [Fact]
    public void Le_dossier_ne_contient_que_les_fixtures_generees()
    {
        var presents = Directory.EnumerateFiles(DossierFixtures).Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(Fixtures.Select(f => f.NomFichier).Order(StringComparer.Ordinal).ToArray(), presents);
        Assert.All(presents, n => Assert.EndsWith(".pdf", n, StringComparison.Ordinal));
        Assert.DoesNotContain(presents, n => n.StartsWith("avis", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void La_generation_est_deterministe()
    {
        var premiere = Fixtures;
        var seconde = Fixtures;

        Assert.Equal(premiere.Select(f => f.NomFichier), seconde.Select(f => f.NomFichier));
        for (var i = 0; i < premiere.Count; i++)
        {
            Assert.True(premiere[i].Octets.AsSpan().SequenceEqual(seconde[i].Octets), premiere[i].NomFichier);
        }
    }

    [Theory]
    [MemberData(nameof(NomsFixtures))]
    public void Chaque_fixture_porte_le_marqueur_en_clair_et_la_mention_visible(string nom)
    {
        var octets = Fixtures.Single(f => f.NomFichier == nom).Octets;
        var texte = Encoding.Latin1.GetString(octets);

        Assert.Contains("ImpotSource-FoyerFictif", texte, StringComparison.Ordinal);
        Assert.Matches(@"/Producer \(ImpotSource-FoyerFictif\)", texte);
        Assert.Contains("/Title (", texte, StringComparison.Ordinal);
        Assert.StartsWith("%PDF-", texte, StringComparison.Ordinal);
        Assert.Matches(@"/ID \[ <[0-9A-F]{32}> <[0-9A-F]{32}> \]", texte);

        // Mention visible sur chaque page : en texte, sauf pour la page sans texte (tracé vectoriel, vérifié plus bas).
        if (nom != "erreur-sans-texte.pdf" && nom != "erreur-chiffre.pdf")
        {
            using var document = UglyToad.PdfPig.PdfDocument.Open(octets);
            Assert.All(document.GetPages(), p => Assert.Contains("FOYER FICTIF - document genere par ImpotSource", p.Text, StringComparison.Ordinal));
        }
    }

    [Theory]
    [MemberData(nameof(NomsFixtures))]
    public void Les_decalages_de_la_table_xref_sont_exacts_et_le_fichier_est_bien_forme(string nom)
    {
        // PdfPig reconstruit une table xref fausse en mode tolérant : on contrôle donc les décalages à la main (lecteurs stricts).
        var octets = Fixtures.Single(f => f.NomFichier == nom).Octets;
        var texte = Encoding.Latin1.GetString(octets);

        var debut = int.Parse(System.Text.RegularExpressions.Regex.Match(texte, @"startxref\n(\d+)\n%%EOF\n$").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.StartsWith("xref\n0 ", texte[debut..], StringComparison.Ordinal);
        var entete = System.Text.RegularExpressions.Regex.Match(texte[debut..], @"^xref\n0 (\d+)\n");
        var nombre = int.Parse(entete.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        var entrees = debut + entete.Length;
        Assert.Equal("0000000000 65535 f \n", texte.Substring(entrees, 20));
        for (var numero = 1; numero < nombre; numero++)
        {
            var entree = texte.Substring(entrees + (20 * numero), 20);
            Assert.Matches(@"^\d{10} 00000 n \n$", entree);
            var decalage = int.Parse(entree[..10], System.Globalization.CultureInfo.InvariantCulture);
            Assert.StartsWith($"{numero} 0 obj\n", texte[decalage..], StringComparison.Ordinal);
        }

        Assert.Contains($"/Size {nombre} ", texte, StringComparison.Ordinal);
    }

    [Fact]
    public void La_page_sans_texte_n_a_aucun_texte_mais_une_mention_tracee()
    {
        using var document = UglyToad.PdfPig.PdfDocument.Open(Fixture("erreur-sans-texte.pdf"));

        var page = Assert.Single(document.GetPages());
        Assert.Equal(string.Empty, page.Text);
        Assert.NotEmpty(page.Operations);
    }

    [Fact]
    public void Les_fixtures_declarent_des_noms_sans_avis_et_aucune_donnee_reelle()
    {
        Assert.All(Fixtures, f => Assert.False(f.NomFichier.StartsWith("avis", StringComparison.OrdinalIgnoreCase), f.NomFichier));
        Assert.All(Fixtures, f => Assert.True(f.Octets.Length < 20_000, f.NomFichier + " : taille inattendue"));
    }

    // --- Couverture ----------------------------------------------------------------------------------------------------------------------------------

    private static IEnumerable<JsonElement> SaisiesJ8() =>
        Directory.EnumerateFiles(GoldenViewModelTests.Dossier, "simulateur-j8-*.json").Order(StringComparer.Ordinal)
            .Select(f => JsonDocument.Parse(File.ReadAllText(f)).RootElement.GetProperty("Saisie").Clone());

    [Fact]
    public void Les_fixtures_couvrent_tous_les_codes_et_toutes_les_situations_des_Saisie_J8()
    {
        var voulus = new HashSet<string>(StringComparer.Ordinal);
        foreach (var saisie in SaisiesJ8())
        {
            foreach (var p in saisie.EnumerateObject())
            {
                voulus.Add(p.Name == "Situation" ? "Situation=" + p.Value.GetString() : p.Name);
            }
        }

        var couverts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var cas in GenerateurPdf.CasDeclaration)
        {
            foreach (var p in GenerateurPdf.Saisie(GoldenViewModelTests.Dossier, cas).EnumerateObject())
            {
                couverts.Add(p.Name == "Situation" ? "Situation=" + p.Value.GetString() : p.Name);
            }
        }

        Assert.True(voulus.Count > 50, "garde-fou : golden J8 non lus");
        Assert.Empty(voulus.Except(couverts));
        Assert.Equal(GenerateurPdf.CasDeclaration.Count, GenerateurPdf.CasDeclaration.Distinct().Count());
    }

    [Fact]
    public void Le_generateur_sait_imprimer_toutes_les_cases_a_code_du_catalogue()
    {
        var attendu = Catalogue.Champs.Where(c => c.Section != SectionSaisie.Foyer).Select(c => c.Code).Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(attendu, GenerateurPdf.CodesImprimables.Order(StringComparer.Ordinal).ToArray());
    }

    // --- (b) Aller-retour : tous les golden J8 -------------------------------------------------------------------------------------------------------

    public static TheoryData<string> TousLesCas => GoldenViewModelTests.Tous;

    private static async Task<(MainViewModel Vm, DocumentFoyer Document, DialoguesScriptes Dialogues)> Importer(byte[] pdf)
    {
        var stockage = new StockageMemoire();
        var dialogues = new DialoguesScriptes();
        var vm = new MainViewModel(Outils.Parametres);
        var document = vm.AttacherDocument(stockage, new CompteSimule("alice"), dialogues);
        stockage.Fichiers[CheminPdf] = pdf;
        dialogues.FichiersPdf.Enqueue(CheminPdf);
        dialogues.Revues.Enqueue(true);
        Assert.True(await document.ImporterDeclarationAsync(), document.DerniereErreurImport?.Message);
        return (vm, document, dialogues);
    }

    private static string[] Textes(MainViewModel vm) => vm.Formulaire.Champs.Concat(vm.Formulaire.ChampsVariantes).Select(c => c.Code + "=" + c.Texte).ToArray();

    [Theory]
    [MemberData(nameof(TousLesCas))]
    public async Task Aller_retour_le_pdf_genere_puis_importe_redonne_exactement_la_Saisie_du_golden(string cas)
    {
        using var golden = GoldenViewModelTests.Lire(cas);
        var saisie = golden.RootElement.GetProperty("Saisie");
        Assert.True(golden.RootElement.GetProperty("FoyerFictif").GetBoolean());

        var (vm, _, dialogues) = await Importer(GenerateurPdf.Declaration(cas, 2025, saisie));

        // Cases et valeurs : exactement la Saisie (les autres champs restent à leur valeur initiale).
        Assert.Equal(Textes(GoldenViewModelTests.Rejouer(saisie)), Textes(vm));

        // Statuts : cases de la rubrique foyer reprises, toutes les autres à vérifier ; rien d'ignoré dans un PDF généré.
        var revue = Assert.Single(dialogues.RevuesRecues);
        Assert.Equal(0, revue.NombreIgnores);
        Assert.Equal(saisie.EnumerateObject().Count(), revue.Lignes.Count);
        foreach (var ligne in revue.Lignes)
        {
            var foyer = Catalogue.Champs.Single(c => c.Code == ligne.Code).Section == SectionSaisie.Foyer;
            Assert.Equal(foyer ? StatutImport.Repris : StatutImport.AVerifier, ligne.StatutBrut);
        }
    }

    [Theory]
    [MemberData(nameof(Declarations2025))]
    public async Task Aller_retour_des_fixtures_versionnees(string cas)
    {
        var saisie = GenerateurPdf.Saisie(GoldenViewModelTests.Dossier, cas);

        var (vm, _, _) = await Importer(Fixture($"declaration-2025-{cas}.pdf"));

        Assert.Equal(Textes(GoldenViewModelTests.Rejouer(saisie)), Textes(vm));
    }

    [Fact]
    public async Task La_fixture_du_millesime_precedent_ignore_les_cases_au_sens_changeant()
    {
        var saisie = GenerateurPdf.Saisie(GoldenViewModelTests.Dossier, GenerateurPdf.CasAnneePrecedente);
        Assert.True(saisie.TryGetProperty("7UD", out _));

        var (vm, _, dialogues) = await Importer(Fixture($"declaration-2024-{GenerateurPdf.CasAnneePrecedente}.pdf"));

        var revue = Assert.Single(dialogues.RevuesRecues);
        Assert.Equal(2024, revue.Millesime);
        Assert.True(revue.AnneePrecedente);
        var ud = Assert.Single(revue.Lignes, l => l.Code == "7UD");
        Assert.Equal(StatutImport.Ignore, ud.StatutBrut);
        Assert.Contains("sens différent", ud.Motif, StringComparison.Ordinal);
        Assert.Equal(string.Empty, vm.Formulaire["7UD"].Texte);
        Assert.Equal("1200", vm.Formulaire["7UF"].Texte);
        Assert.Equal("année précédente, à vérifier", vm.Formulaire["7UF"].LibelleAVerifier);
        Assert.Equal("année précédente, à vérifier", Assert.Single(revue.Lignes, l => l.Code == "7UF").Statut);
        Assert.Equal("1956", vm.Formulaire["0DA"].Texte);
    }

    // --- (c) Cas d'erreur ----------------------------------------------------------------------------------------------------------------------------

    private static void AssertMotif(MotifImport motif, Func<ResultatAnalyse> action)
    {
        var r = action();
        Assert.False(r.EstReussi);
        Assert.Equal(motif, r.Erreur!.Motif);
    }

    [Fact]
    public void Le_pdf_chiffre_donne_PdfChiffre()
    {
        var e = Assert.Throws<ImportException>(() => ExtracteurPdf.Extraire(Fixture("erreur-chiffre.pdf")));

        Assert.Equal(MotifImport.PdfChiffre, e.Motif);
    }

    [Fact]
    public void Le_pdf_sans_texte_donne_PdfSansTexte()
    {
        AssertMotif(MotifImport.PdfSansTexte, () => Analyser(Fixture("erreur-sans-texte.pdf")));
    }

    [Fact]
    public void Le_formulaire_2044_donne_AutreFormulaire()
    {
        AssertMotif(MotifImport.AutreFormulaire, () => Analyser(Fixture("erreur-autre-formulaire-2044.pdf")));
    }

    [Fact]
    public void Le_document_d_impot_donne_AutreFormulaire_avec_renvoi_a_D7()
    {
        var r = Analyser(Fixture("erreur-document-impot.pdf"));

        Assert.Equal(MotifImport.AutreFormulaire, r.Erreur!.Motif);
        Assert.Contains("D7", r.Erreur.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_millesime_2023_donne_MillesimeDifferent()
    {
        var r = Analyser(Fixture("erreur-millesime-2023.pdf"));

        Assert.Equal(MotifImport.MillesimeDifferent, r.Erreur!.Motif);
        Assert.Contains("2023", r.Erreur.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Les_cas_d_erreur_passent_par_le_document_sans_rien_changer()
    {
        var attendus = new Dictionary<string, MotifImport>
        {
            ["erreur-chiffre.pdf"] = MotifImport.PdfChiffre,
            ["erreur-sans-texte.pdf"] = MotifImport.PdfSansTexte,
            ["erreur-autre-formulaire-2044.pdf"] = MotifImport.AutreFormulaire,
            ["erreur-document-impot.pdf"] = MotifImport.AutreFormulaire,
            ["erreur-millesime-2023.pdf"] = MotifImport.MillesimeDifferent,
        };
        foreach (var (nom, motif) in attendus)
        {
            var stockage = new StockageMemoire();
            var dialogues = new DialoguesScriptes();
            var vm = new MainViewModel(Outils.Parametres);
            var document = vm.AttacherDocument(stockage, new CompteSimule("alice"), dialogues);
            stockage.Fichiers[CheminPdf] = Fixture(nom);
            dialogues.FichiersPdf.Enqueue(CheminPdf);
            var avant = Textes(vm);

            Assert.False(await document.ImporterDeclarationAsync(), nom);

            Assert.Equal(motif, document.DerniereErreurImport!.Motif);
            Assert.Equal(avant, Textes(vm));
            Assert.False(document.Modifie);
            Assert.Empty(dialogues.RevuesRecues);
        }
    }

    // --- (d) Case inconnue ---------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Une_case_inconnue_est_ignoree_et_listee_les_autres_sont_reprises()
    {
        var r = Analyser(Fixture("erreur-case-inconnue.pdf"));

        var import = r.Import!;
        var ignorees = import.Lignes.Where(l => l.Statut == StatutImport.Ignore).Select(l => (l.Code, l.Valeur)).ToArray();
        Assert.Equal([("1CJ", "500"), ("0IF", "12")], ignorees);
        Assert.All(import.Lignes.Where(l => l.Statut == StatutImport.Ignore), l => Assert.Equal("case non gérée par ImpotSource", l.Motif));
        var saisie = GenerateurPdf.Saisie(GoldenViewModelTests.Dossier, "A09");
        Assert.Equal(saisie.EnumerateObject().Count(), import.LignesAppliquees.Count());
    }

    [Fact]
    public async Task Une_case_inconnue_n_est_pas_appliquee_et_apparait_dans_la_revue()
    {
        var (vm, _, dialogues) = await Importer(Fixture("erreur-case-inconnue.pdf"));

        var saisie = GenerateurPdf.Saisie(GoldenViewModelTests.Dossier, "A09");
        Assert.Equal(Textes(GoldenViewModelTests.Rejouer(saisie)), Textes(vm));
        var revue = Assert.Single(dialogues.RevuesRecues);
        Assert.Equal(2, revue.NombreIgnores);
        Assert.Contains(revue.Lignes, l => l.Code == "1CJ" && l.Statut == "ignoré");
        Assert.Contains(revue.Lignes, l => l.Code == "0IF" && l.Statut == "ignoré");
    }
}
