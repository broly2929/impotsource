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
/// PDF fictifs (D32, D35) : fixtures versionnées identiques à la sortie de l'outil <c>tools/pdf-fictif</c>, structure réelle (pages 1 et 2 du cerfa par coordonnées, récapitulatif linéaire),
/// aller-retour en mémoire sur tous les golden J8, cas d'erreur, fixture principale et variantes. Foyers fictifs seulement ; aucun vrai PDF.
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

    private static byte[] Fixture(string nom) => File.ReadAllBytes(Path.Combine(DossierFixtures, nom));

    private static ResultatAnalyse Analyser(byte[] pdf, int millesime = 2025) => AnalyseDeclaration.Analyser(ExtracteurPdf.ExtraireMots(pdf), millesime);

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

    // --- (b) Aller-retour : tous les golden J8, rejoués en mémoire -----------------------------------------------------------------------------------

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

    /// <summary>Cases du récapitulatif que l'import ne reprend pas (D35) : cases à cocher (format de leur valeur inconnu). Les années de naissance 0DA et 0DB sont lues par position depuis D39 (page 1).</summary>
    private static bool NonImportee(string code) => Catalogue.Champs.Single(c => c.Code == code) is { Type: TypeChamp.Case, Section: not SectionSaisie.Foyer };

    private static JsonElement Filtree(JsonElement saisie)
    {
        using var flux = new MemoryStream();
        using (var ecrivain = new Utf8JsonWriter(flux))
        {
            ecrivain.WriteStartObject();
            foreach (var p in saisie.EnumerateObject().Where(p => !NonImportee(p.Name)))
            {
                p.WriteTo(ecrivain);
            }

            ecrivain.WriteEndObject();
        }

        return JsonDocument.Parse(flux.ToArray()).RootElement;
    }

    [Theory]
    [MemberData(nameof(TousLesCas))]
    public async Task Aller_retour_le_pdf_genere_puis_importe_redonne_la_Saisie_du_golden_hors_cases_non_importees(string cas)
    {
        using var golden = GoldenViewModelTests.Lire(cas);
        var saisie = golden.RootElement.GetProperty("Saisie");
        Assert.True(golden.RootElement.GetProperty("FoyerFictif").GetBoolean());

        var (vm, _, dialogues) = await Importer(GenerateurPdf.Declaration(cas, 2025, saisie));

        var attendue = Filtree(saisie);
        Assert.Equal(Textes(GoldenViewModelTests.Rejouer(attendue)), Textes(vm));

        // Statuts : cases de la rubrique foyer reprises, les autres à vérifier ; seules les cases non importées sont ignorées (et signalées).
        var revue = Assert.Single(dialogues.RevuesRecues);
        var appliquees = revue.Lignes.Where(l => l.StatutBrut != StatutImport.Ignore).ToList();
        Assert.Equal(attendue.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal), appliquees.Select(l => l.Code).Order(StringComparer.Ordinal));
        foreach (var ligne in appliquees)
        {
            var foyer = Catalogue.Champs.Single(c => c.Code == ligne.Code).Section == SectionSaisie.Foyer;
            Assert.Equal(foyer ? StatutImport.Repris : StatutImport.AVerifier, ligne.StatutBrut);
        }

        var attenduIgnore = saisie.EnumerateObject().Where(p => NonImportee(p.Name)).Select(p => p.Name).ToList();
        Assert.All(attenduIgnore, code => Assert.Contains(revue.Lignes, l => l.Code == code && l.StatutBrut == StatutImport.Ignore));
        // Plus 0DA et 0DB (D39 : repris), plus une ligne d'années des enfants (NaissanceEnfants/F conforme ou signalement générique) s'il y a des personnes à charge.
        Assert.Equal(attenduIgnore.Count + (appliquees.Any(l => l.Code is "0CF" or "0CG" or "0CH" or "0CI" && l.Valeur != "0") ? 1 : 0), revue.NombreIgnores);
    }

    // --- Fixture principale et variantes (D35) -------------------------------------------------------------------------------------------------------

    private static ImportDeclaration Import(string nom, int millesime = 2025) => Analyser(Fixture(nom), millesime).Import!;

    private static string[] AVerifier(ImportDeclaration import) => import.Lignes.Where(l => l.Statut == StatutImport.AVerifier).Select(l => l.Code + "=" + l.Valeur).Order(StringComparer.Ordinal).ToArray();

    [Fact]
    public void La_fixture_principale_donne_exactement_les_cinq_montants_a_verifier()
    {
        var import = Import("declaration-2025-principale.pdf");

        Assert.Equal(["1AJ=12345", "1BJ=4567", "7EA=1", "8HV=1234", "8IV=567"], AVerifier(import));
        Assert.False(import.AnneePrecedente);
        Assert.Equal(2025, import.Millesime);
    }

    [Fact]
    public void La_fixture_principale_ne_double_compte_rien_et_ne_tire_aucune_case_des_pieges()
    {
        var import = Import("declaration-2025-principale.pdf");

        // (a) détail 1AJ), SIRET, retenue, total ; (b) avance de 60 % ; (d) réponse « NON » : aucune case, aucune valeur.
        Assert.Single(import.Lignes, l => l.Code == "1AJ");
        var valeurs = import.Lignes.Select(l => l.Valeur).ToArray();
        Assert.DoesNotContain("12345678901234", valeurs);
        Assert.DoesNotContain("123", valeurs);
        Assert.DoesNotContain("1234", valeurs.Where((_, i) => import.Lignes[i].Code != "8HV"));
        Assert.DoesNotContain(import.Lignes, l => l.Valeur.Contains("ENTREPRISE", StringComparison.Ordinal) || l.Libelle.Contains("Total", StringComparison.Ordinal) || l.Libelle.Contains("NON", StringComparison.Ordinal));
        Assert.Equal(import.Lignes.Count, import.Lignes.Select(l => l.Code).Distinct().Count());
    }

    [Fact]
    public void La_fixture_principale_liste_le_code_inconnu_sans_valeur()
    {
        var import = Import("declaration-2025-principale.pdf");

        var inconnu = Assert.Single(import.Lignes, l => l.Code == "5XY");
        Assert.Equal(StatutImport.Ignore, inconnu.Statut);
        Assert.Equal(string.Empty, inconnu.Valeur);
        Assert.Contains("code non reconnu", inconnu.Motif, StringComparison.Ordinal);
        Assert.DoesNotContain("7777", inconnu.Libelle + inconnu.Valeur + inconnu.Motif, StringComparison.Ordinal);
    }

    // --- Cases de location meublée (J15, D42) ----------------------------------------------------------------------------------------------------------

    private const string FixtureLocationMeublee = "declaration-2025-location-meublee.pdf";

    private static readonly string[] SixCasesLmnp = ["5GH=1500", "5GI=800", "5NA=9000", "5NM=2500", "5NY=1200", "5WE=600"];

    [Fact]
    public void La_fixture_location_meublee_donne_les_six_cases_LMNP_reconnues_a_verifier()
    {
        var import = Import(FixtureLocationMeublee);

        // Les montants sont « à vérifier » (D32) : appliqués au formulaire, jamais « repris » comme la situation de famille.
        Assert.Equal(["1AJ=30000", .. SixCasesLmnp], AVerifier(import).Order(StringComparer.Ordinal).ToArray());
        Assert.DoesNotContain(import.Lignes, l => l.Statut == StatutImport.Ignore && l.Code.StartsWith('5'));
        Assert.Equal(["0DA=1975", "Situation=C"], Repris(import));
        Assert.False(import.AnneePrecedente);
    }

    [Fact]
    public async Task L_import_de_la_fixture_location_meublee_renseigne_les_six_cases_et_calcule_le_resultat_LMNP()
    {
        var (vm, _, dialogues) = await Importer(Fixture(FixtureLocationMeublee));

        Assert.Equal("9000", vm.Formulaire["5NA"].Texte);
        Assert.Equal("2500", vm.Formulaire["5NM"].Texte);
        Assert.Equal("1200", vm.Formulaire["5NY"].Texte);
        Assert.Equal("600", vm.Formulaire["5WE"].Texte);
        Assert.Equal("1500", vm.Formulaire["5GH"].Texte);
        Assert.Equal("800", vm.Formulaire["5GI"].Texte);
        Assert.All(SixCasesLmnp.Select(c => c[..3]), code => Assert.True(vm.Formulaire[code].AVerifier, code));
        Assert.True(vm.EstCalcule, vm.MessageEtat);
        // S = 9 000 − 1 200 = 7 800 ; C = 2 500 − 600 = 1 900 ; R = 9 700 ; imputé 1 500 + 800 = 2 300 ; résultat 7 400.
        Assert.Equal(7400m, vm.Lmnp!.Resultat.Valeur);
        var revue = Assert.Single(dialogues.RevuesRecues);
        Assert.Equal(SixCasesLmnp.Length + 1, revue.Lignes.Count(l => l.StatutBrut == StatutImport.AVerifier));
    }

    [Fact]
    public void La_fixture_principale_reprend_la_situation_M_les_deux_annees_et_deux_enfants_et_signale_leurs_annees()
    {
        var import = Import("declaration-2025-principale.pdf");

        Assert.Equal(["0CF=2", "0DA=1971", "0DB=1968", "Situation=M"], Repris(import));
        Assert.Equal(["5XY", "NaissanceEnfants/F"], import.Lignes.Where(l => l.Statut == StatutImport.Ignore).Select(l => l.Code).Order(StringComparer.Ordinal).ToArray());
        Assert.Contains("2 années lues, conformes à la case", Assert.Single(import.Lignes, l => l.Code == "NaissanceEnfants/F").Motif, StringComparison.Ordinal);
        // Les années des enfants et l'identité fictive ne sont nulle part dans la revue ; les années des adultes seulement comme valeur reprise de 0DA et 0DB (jour et mois jamais).
        var tout = string.Join('|', import.Lignes.SelectMany(l => new[] { l.Code, l.Libelle, l.Valeur, l.Motif ?? string.Empty }));
        foreach (var donnee in GenerateurPdf.DonneesPersonnellesFictives.Concat(["2012", "2015"]))
        {
            Assert.DoesNotContain(donnee, tout, StringComparison.OrdinalIgnoreCase);
        }

        var ignorees = string.Join('|', import.Lignes.Where(l => l.Statut == StatutImport.Ignore).SelectMany(l => new[] { l.Valeur, l.Motif ?? string.Empty }));
        Assert.DoesNotContain("1971", ignorees, StringComparison.Ordinal);
        Assert.DoesNotContain("1968", ignorees, StringComparison.Ordinal);
    }

    [Fact]
    public async Task La_fixture_principale_est_appliquee_telle_quelle_par_le_document()
    {
        var (vm, _, dialogues) = await Importer(Fixture("declaration-2025-principale.pdf"));

        var attendu = new MainViewModel(Outils.Parametres);
        Outils.Remplir(attendu, ("Situation", "M"), ("0DA", "1971"), ("0DB", "1968"), ("0CF", "2"), ("1AJ", "12345"), ("1BJ", "4567"), ("7EA", "1"), ("8HV", "1234"), ("8IV", "567"));
        Assert.Equal(Textes(attendu), Textes(vm));
        var revue = Assert.Single(dialogues.RevuesRecues);
        Assert.Equal(4, revue.NombreRepris);
        Assert.Equal(5, revue.NombreAVerifier);
        Assert.Equal(2, revue.NombreIgnores);   // 5XY et NaissanceEnfants/F (D39 : 0DA et 0DB sont repris)
    }

    [Fact]
    public void La_variante_C_sans_enfant_donne_la_situation_C_et_aucune_personne_a_charge()
    {
        var import = Import("declaration-2025-sans-enfant.pdf");

        Assert.Equal(["0DA=1980", "Situation=C"], Repris(import));
        Assert.Equal(["1AJ=30000"], AVerifier(import));
        Assert.DoesNotContain(import.Lignes, l => l.Code is "0CF" or "0CG" or "0CH" or "0CI" or "NaissanceEnfants");
    }

    [Fact]
    public void La_variante_ambigue_n_importe_pas_la_situation_et_la_signale()
    {
        var import = Import("declaration-2025-situation-ambigue.pdf");

        Assert.DoesNotContain(import.LignesAppliquees, l => l.Code == "Situation");
        var situation = Assert.Single(import.Lignes, l => l.Code == "Situation");
        Assert.Equal(StatutImport.Ignore, situation.Statut);
        Assert.Contains("signalé", situation.Motif, StringComparison.Ordinal);
        Assert.Contains("plusieurs situations cochées", situation.Motif, StringComparison.Ordinal);
        // Le reste du foyer est lu normalement.
        Assert.Contains(import.LignesAppliquees, l => l.Code == "0CF" && l.Valeur == "2");
        Assert.Equal(["1AJ=12345", "1BJ=4567", "7EA=1", "8HV=1234", "8IV=567"], AVerifier(import));
    }

    [Fact]
    public async Task La_variante_ambigue_laisse_la_situation_du_document_a_saisir()
    {
        var (vm, _, _) = await Importer(Fixture("declaration-2025-situation-ambigue.pdf"));

        // Situation non importée (D36) : le champ est vidé (jamais « C » ni M ou D, les deux cases cochées de la fixture) et marqué « À saisir ».
        Assert.Equal(string.Empty, vm.Formulaire["Situation"].Texte);
        Assert.Equal("À saisir", vm.Formulaire["Situation"].LibelleAVerifier);
        Assert.Equal("12345", vm.Formulaire["1AJ"].Texte);
    }

    [Fact]
    public async Task La_fixture_du_millesime_precedent_ignore_les_cases_au_sens_changeant()
    {
        var (vm, _, dialogues) = await Importer(Fixture("declaration-2024-principale.pdf"));

        var revue = Assert.Single(dialogues.RevuesRecues);
        Assert.Equal(2024, revue.Millesime);
        Assert.True(revue.AnneePrecedente);
        var ud = Assert.Single(revue.Lignes, l => l.Code == "7UD");
        Assert.Equal(StatutImport.Ignore, ud.StatutBrut);
        Assert.Contains("sens différent", ud.Motif, StringComparison.Ordinal);
        Assert.Equal(string.Empty, vm.Formulaire["7UD"].Texte);
        Assert.Equal("100", vm.Formulaire["7UF"].Texte);
        Assert.Equal("année précédente, à vérifier", vm.Formulaire["7UF"].LibelleAVerifier);
        Assert.Equal("M", vm.Formulaire["Situation"].Texte);
    }

    [Fact]
    public void L_ordre_du_flux_de_la_fixture_n_est_pas_celui_de_la_lecture()
    {
        // Le X de la situation est écrit après sa lettre dans le flux, et plus haut en y ; la page 3 n'est pas dans l'ordre des lignes.
        using var document = UglyToad.PdfPig.PdfDocument.Open(Fixture("declaration-2025-principale.pdf"));
        var flux = document.GetPage(3).Letters.Select(l => l.StartBaseLine.Y).ToArray();
        var page2 = document.GetPage(2).Letters.ToList();

        Assert.NotEqual(flux.OrderByDescending(y => y).ToArray(), flux);
        // Page 2 : le « X » de la situation M (y = 780) vient après la lettre M (y = 778) dans le flux.
        var indexX = page2.FindIndex(l => l.Value == "X" && Math.Abs(l.StartBaseLine.Y - 780) < 0.5);
        var indexM = page2.FindLastIndex(l => l.Value == "M" && Math.Abs(l.StartBaseLine.Y - 778) < 0.5);
        Assert.True(indexM >= 0 && indexX > indexM);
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
        var e = Assert.Throws<ImportException>(() => ExtracteurPdf.ExtraireMots(Fixture("erreur-chiffre.pdf")));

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
    public void Le_document_d_impot_donne_AutreFormulaire_avec_renvoi_a_la_commande_d_import_d_avis()
    {
        var r = Analyser(Fixture("erreur-document-impot.pdf"));

        Assert.Equal(MotifImport.AutreFormulaire, r.Erreur!.Motif);
        Assert.Equal("Ce document est un avis d'impôt, et non la déclaration de revenus : importez-le par « Importer une déclaration ou un avis d'impôt (PDF)… » du module Impôt sur le revenu, ou importez la déclaration de revenus (formulaire 2042).", r.Erreur.Message);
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
            // J54 (D73) : par le bouton unique, ni la 2044 ni l'avis fictif sans repères ne sont des déclarations : ils sont lus comme un avis d'impôt et refusés (document non reconnu, ou repère d'identité de l'avis manquant).
            ["erreur-autre-formulaire-2044.pdf"] = MotifImport.DocumentNonReconnu,
            ["erreur-document-impot.pdf"] = MotifImport.RepereIdentiteManquant,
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

    // --- Marque de case (D36) ------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("x-minuscule")]
    [InlineData("coche")]
    [InlineData("carre")]
    [InlineData("zapf")]
    [InlineData("wingdings")]
    public void Chaque_forme_de_marque_du_cadre_A_donne_la_situation_M(string marque)
    {
        var import = Import($"declaration-2025-marque-{marque}.pdf");

        Assert.Equal(["0CF=2", "0DA=1971", "0DB=1968", "Situation=M"], Repris(import));
    }

    [Fact]
    public void Sans_marque_la_situation_est_signalee_et_non_importee()
    {
        var import = Import("declaration-2025-sans-marque.pdf");

        var situation = Assert.Single(import.Lignes, l => l.Code == "Situation");
        Assert.Equal(StatutImport.Ignore, situation.Statut);
        Assert.Contains("aucune situation cochée", situation.Motif, StringComparison.Ordinal);
        Assert.Contains(import.LignesAppliquees, l => l.Code == "0CF" && l.Valeur == "2");
    }

    [Fact]
    public void Deux_marques_signalent_la_situation()
    {
        var import = Import("declaration-2025-deux-marques.pdf");

        var situation = Assert.Single(import.Lignes, l => l.Code == "Situation");
        Assert.Equal(StatutImport.Ignore, situation.Statut);
        Assert.Contains("plusieurs situations cochées", situation.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_cadre_C_hors_ordre_donne_F_egal_3()
    {
        // Valeur de F à x = 557, y = 709, écrite dans le flux avant la lettre et le libellé.
        var octets = Fixture(GenerateurPdf.NomCadreCHorsOrdre);
        var mots = ExtracteurPdf.ExtraireMots(octets);
        var trois = Assert.Single(mots, m => m.Page == 2 && m.Texte == "3");
        Assert.Equal(557, trois.X, 0);
        Assert.Equal(709, trois.Y, 0);

        var import = Import(GenerateurPdf.NomCadreCHorsOrdre);

        Assert.Equal(["0CF=3", "0DA=1971", "0DB=1968", "Situation=M"], Repris(import));
    }

    [Theory]
    [InlineData("x-minuscule", "x", "Helvetica")]
    [InlineData("coche", "\u2713", "Helvetica")]
    [InlineData("carre", "\u25A0", "Helvetica")]
    [InlineData("zapf", "\u2714", "ZapfDingbats")]
    [InlineData("wingdings", "\u00FC", "Wingdings")]
    public void L_extraction_donne_le_texte_et_la_police_de_chaque_marque(string marque, string texte, string police)
    {
        var mots = ExtracteurPdf.ExtraireMots(Fixture($"declaration-2025-marque-{marque}.pdf"));

        var m = Assert.Single(mots, w => w.Page == 2 && Math.Abs(w.X - 147) < 0.5 && Math.Abs(w.Y - 780) < 0.5);
        Assert.Equal(texte, m.Texte);
        Assert.Equal(police, m.Police);
    }

    // --- PDF fidèle au PDF réel (D37) ----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void La_fixture_fidele_au_pdf_reel_a_ses_particularites_d_extraction()
    {
        var mots = ExtracteurPdf.ExtraireMots(Fixture(GenerateurPdf.NomPdfReel)).Where(m => m.Page == 2).ToList();

        // Police du cerfa distincte de celle de la saisie ; points de conduite espacés ; M et C sur une même ligne ; X à x = 147 ; ordonnées non entières ; F = 3.
        Assert.Equal("Times-Roman", AnalyseDeclaration.PoliceDuCerfa(mots));
        var x = Assert.Single(mots, m => m.Texte == "X");
        Assert.Equal("Helvetica", x.Police);
        Assert.Equal(147, x.X, 1);
        Assert.Equal(780.4, x.Y, 1);
        var m1 = Assert.Single(mots, m => m.Texte == "M");
        var c = Assert.Single(mots, m => m.Texte == "C" && m.X > 200);
        Assert.Equal(m1.Y, c.Y, 1);
        Assert.Equal(777.6, m1.Y, 1);
        Assert.True(mots.Count(w => w.Texte == "." && Math.Abs(w.Y - m1.Y) < 0.5) >= 10, "points de conduite espacés (un mot par point)");
        var trois = Assert.Single(mots, m => m.Texte == "3");
        Assert.Equal(557, trois.X, 1);
        Assert.Equal(709.4, trois.Y, 1);
        Assert.Equal("Helvetica", trois.Police);
        // La saisie est écrite après tout le texte du cerfa : X et 3 sont les deux derniers éléments du flux de la page 2 ; le tri de l'extracteur ne le montre pas, la lecture brute oui.
        using var document = UglyToad.PdfPig.PdfDocument.Open(Fixture(GenerateurPdf.NomPdfReel));
        var derniers = document.GetPage(2).Letters.TakeLast(2).Select(l => l.Value).ToArray();
        Assert.Equal(["X", "3"], derniers);
    }

    [Fact]
    public void La_fixture_fidele_au_pdf_reel_donne_la_situation_M_et_0CF_3()
    {
        var import = Import(GenerateurPdf.NomPdfReel);

        Assert.Equal(["0CF=3", "0DA=1971", "0DB=1968", "Situation=M"], Repris(import));
    }

    [Fact]
    public void La_fixture_fidele_au_pdf_reel_a_la_page_1_de_D39()
    {
        var mots = ExtracteurPdf.ExtraireMots(Fixture(GenerateurPdf.NomPdfReel)).Where(m => m.Page == 1).ToList();

        // Intitulés des déclarants, libellé en police du cerfa, dates en police de saisie distincte (trois mots par déclarant).
        Assert.Equal(90, Assert.Single(mots, m => m.Texte == "DÉCLARANT" && m.X < 200).X, 0);
        Assert.Equal(323, Assert.Single(mots, m => m.Texte == "DÉCLARANT" && m.X > 200).X, 0);
        Assert.All(mots.Where(m => m.Texte == "DÉCLARANT"), m => Assert.Equal(614, m.Y, 0));
        var libelle = Assert.Single(mots, m => m.Texte == "Date");
        Assert.Equal(31, libelle.X, 0);
        Assert.Equal(564, libelle.Y, 0);
        var dates = mots.Where(m => m.Y is > 565 and < 567).OrderBy(m => m.X).ToList();
        Assert.Equal([96, 117, 138, 334, 355, 377], dates.Select(m => Math.Round(m.X)).ToArray());
        Assert.All(dates, m => Assert.Equal("Helvetica", m.Police));
        Assert.NotEqual(libelle.Police, dates[0].Police);
        // Saisies écrites après tout le texte du cerfa : les six derniers mots du flux sont les dates.
        using var document = UglyToad.PdfPig.PdfDocument.Open(Fixture(GenerateurPdf.NomPdfReel));
        var lettres = document.GetPage(1).Letters.TakeLast(10).Select(l => l.Value).ToArray();
        Assert.All(lettres, l => Assert.True(l.All(char.IsAsciiDigit), "dernières lettres du flux de la page 1 : chiffres des dates"));
    }

    [Fact]
    public void La_fixture_fidele_au_pdf_reel_signale_trois_annees_d_enfants_conformes_sans_les_afficher()
    {
        var import = Import(GenerateurPdf.NomPdfReel);

        var enfants = Assert.Single(import.Lignes, l => l.Code == "NaissanceEnfants/F");
        Assert.Equal(StatutImport.Ignore, enfants.Statut);
        Assert.Equal("3", enfants.Valeur);
        Assert.Contains("3 années lues, conformes à la case", enfants.Motif, StringComparison.Ordinal);
        Assert.Contains("à saisir (pas de champ dans ImpotSource)", enfants.Motif, StringComparison.Ordinal);
        Assert.DoesNotContain(import.Lignes, l => l.Code == "NaissanceEnfants");
        var ignorees = string.Join('|', import.Lignes.Where(l => l.Statut == StatutImport.Ignore).Select(l => l.Valeur + l.Motif));
        foreach (var annee in new[] { "2010", "2012", "2014", "1971", "1968" })
        {
            Assert.DoesNotContain(annee, ignorees, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task La_fixture_fidele_au_pdf_reel_applique_situation_M_et_les_deux_annees_au_formulaire()
    {
        // Le Core refuse 0DB hors couple : l'ordre d'application ne doit pas faire échouer 0DB (D39).
        var (vm, _, _) = await Importer(Fixture(GenerateurPdf.NomPdfReel));

        Assert.Equal("M", vm.Formulaire["Situation"].Texte);
        Assert.Equal("1971", vm.Formulaire["0DA"].Texte);
        Assert.Equal("1968", vm.Formulaire["0DB"].Texte);
        Assert.False(vm.Formulaire["0DB"].HasErrors);
        Assert.False(vm.Formulaire["0DA"].HasErrors);
        Assert.DoesNotContain(vm.Erreurs, e => e.Code is "0DA" or "0DB");
    }

    private static string[] Repris(ImportDeclaration import) => import.Lignes.Where(l => l.Statut == StatutImport.Repris).Select(l => l.Code + "=" + l.Valeur).Order(StringComparer.Ordinal).ToArray();
}
