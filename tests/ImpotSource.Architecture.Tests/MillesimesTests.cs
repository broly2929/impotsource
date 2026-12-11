using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Garde-fous du multi-millésime (J52 passe 2c, D62) : le moteur et l'optimiseur n'ont aucune année littérale dans leur code (tout vient des paramètres du millésime) ;
/// l'interface reste figée sur le millésime exposé (revenus 2025) et n'expose pas le millésime 2024 ; les dossiers de paramètres de chaque millésime sont complets et sourcés.
/// </summary>
public class MillesimesTests
{
    private static readonly Regex Annee = new(@"(?<![\w.])20[0-9]{2}(?![0-9A-Za-z_])|(?<![\w.])20[0-9]{2}[mMuUlLdDfF]{1,2}(?!\w)", RegexOptions.CultureInvariant);

    private static readonly Regex AppelFabrique = new(@"FabriqueParametres\.\w+\([^)]*\)", RegexOptions.CultureInvariant);

    private static string Racine => SourcesAppTests.RacineDuDepot();

    private static IEnumerable<string> Fichiers(string projet, params string[] extensions)
    {
        var dossier = Path.Combine(Racine, "src", projet);
        var exclus = new[] { Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar };
        return Directory.EnumerateFiles(dossier, "*", SearchOption.AllDirectories)
            .Where(f => extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
            .Where(f => !exclus.Any(e => f.Contains(e, StringComparison.Ordinal)))
            .OrderBy(f => f, StringComparer.Ordinal);
    }

    private static string Relatif(string fichier) => Path.GetRelativePath(Path.Combine(Racine, "src"), fichier).Replace('\\', '/');

    /// <summary>Années littérales du code (hors commentaires et littéraux) d'un projet : « fichier:ligne: année » et texte de la ligne.</summary>
    private static List<(string Fichier, int Ligne, string Annee, string Texte)> AnneesDuCode(string projet)
    {
        var resultat = new List<(string, int, string, string)>();
        foreach (var fichier in Fichiers(projet, ".cs"))
        {
            var lignes = AnalyseurCode.Code(File.ReadAllText(fichier)).Split('\n');
            for (var n = 0; n < lignes.Length; n++)
            {
                foreach (Match m in Annee.Matches(lignes[n]))
                {
                    resultat.Add((Relatif(fichier), n + 1, m.Value, lignes[n].Trim()));
                }
            }
        }

        return resultat;
    }

    private static string Liste(IEnumerable<(string Fichier, int Ligne, string Annee, string Texte)> a)
        => string.Join(Environment.NewLine, a.Select(x => $"{x.Fichier}:{x.Ligne}: {x.Annee} : {x.Texte}"));

    // ---- 2a. Moteur et optimiseur : aucune année littérale dans le code.

    /// <summary>
    /// Seule exception du moteur : les bornes de vraisemblance de l'année des revenus à la construction des paramètres (validation d'entrée, aucun millésime n'y est codé ;
    /// un millésime 2024 ou 2025 comme tout millésime futur jusqu'en 2100 est accepté).
    /// </summary>
    private static readonly (string Fichier, string Fragment)[] AnneesAdmisesMoteur =
    [
        ("ImpotSource.Core/ParametresReductionsCredits.cs", "anneeRevenus < 2000 || anneeRevenus > 2100"),
    ];

    [Theory]
    [InlineData("ImpotSource.Core")]
    [InlineData("ImpotSource.Optimiseur")]
    public void Le_moteur_et_l_optimiseur_n_ont_aucune_annee_litterale_dans_leur_code(string projet)
    {
        Assert.NotEmpty(Fichiers(projet, ".cs"));
        var trouvees = AnneesDuCode(projet);
        var hors = trouvees.Where(t => !AnneesAdmisesMoteur.Any(a => a.Fichier == t.Fichier && t.Texte.Contains(a.Fragment, StringComparison.Ordinal))).ToList();
        Assert.True(hors.Count == 0, "Années littérales dans le code (à porter par les paramètres du millésime) :" + Environment.NewLine + Liste(hors));
        foreach (var (fichier, fragment) in AnneesAdmisesMoteur.Where(a => a.Fichier.StartsWith(projet + "/", StringComparison.Ordinal)))
        {
            Assert.True(trouvees.Any(t => t.Fichier == fichier && t.Texte.Contains(fragment, StringComparison.Ordinal)), $"Entrée périmée : {fichier} / {fragment}");
        }
    }

    private static readonly Regex Identifiant = new(@"\b[A-Za-z_]\w*\b", RegexOptions.CultureInvariant);

    private static readonly Regex IdentifiantAvecAnnee = new(@"[A-Za-z_]20[0-9]{2}$", RegexOptions.CultureInvariant);

    /// <summary>Seul identifiant admis, comparé en entier : le résultat du formulaire 2044 (revenus fonciers au réel), un numéro de formulaire et non un millésime.</summary>
    private static readonly string[] IdentifiantsAdmis = ["ResultatReel2044"];

    [Theory]
    [InlineData("ImpotSource.Core")]
    [InlineData("ImpotSource.Optimiseur")]
    public void Aucun_identifiant_du_moteur_ou_de_l_optimiseur_ne_contient_une_annee(string projet)
    {
        var trouves = new List<(string Fichier, int Ligne, string Identifiant)>();
        foreach (var fichier in Fichiers(projet, ".cs"))
        {
            var lignes = AnalyseurCode.Code(File.ReadAllText(fichier)).Split('\n');
            for (var n = 0; n < lignes.Length; n++)
            {
                foreach (Match m in Identifiant.Matches(lignes[n]))
                {
                    if (IdentifiantAvecAnnee.IsMatch(m.Value))
                    {
                        trouves.Add((Relatif(fichier), n + 1, m.Value));
                    }
                }
            }
        }

        var hors = trouves.Where(t => !IdentifiantsAdmis.Contains(t.Identifiant, StringComparer.Ordinal)).ToList();
        Assert.True(hors.Count == 0, "Identifiants contenant une année :" + Environment.NewLine + string.Join(Environment.NewLine, hors.Select(t => $"{t.Fichier}:{t.Ligne}: {t.Identifiant}")));
        if (projet == "ImpotSource.Optimiseur")
        {
            foreach (var admis in IdentifiantsAdmis)
            {
                Assert.Contains(trouves, t => t.Identifiant == admis);
            }
        }
    }

    [Fact]
    public void L_analyseur_ignore_commentaires_et_litteraux_et_voit_le_code()
    {
        const string source = """"
            // 2025 en commentaire
            /// <summary>2025 en documentation</summary>
            /* 2025 en bloc
               2025 sur deux lignes */
            var a = "2025";
            var b = @"2025 ""2025"" verbatim";
            var c = $"revenus {x} 2025 {{2025}}";
            var d = '2';
            var e = """
                2025 brute
                """;
            var f = 2025;
            var g = 2025m + Foo(2024);
            var h = $"annee {2026} fin";
            var i = Annee2025 + x2025;
            """";
        var code = AnalyseurCode.Code(source);
        var trouvees = Annee.Matches(code).Select(m => m.Value).ToList();
        Assert.Equal(new[] { "2025", "2025m", "2024", "2026" }, trouvees);
        Assert.Equal(source.Count(c => c == '\n'), code.Count(c => c == '\n'));
    }

    // ---- 2b. Presentation et App : interface figée sur le millésime exposé.

    /// <summary>
    /// Liste blanche des années littérales du code de Presentation : fichier et fragment de la ligne. Chaque entrée doit être trouvée (aucune entrée périmée) et chaque année
    /// littérale du code doit y figurer. Les trois constructeurs par défaut sont figés sur le millésime exposé à l'écran, revenus 2025 (D62 : le millésime 2024 n'est pas exposé).
    /// </summary>
    private static readonly (string Fichier, string Fragment, string Justification)[] AnneesAdmisesPresentation =
    [
        ("ImpotSource.Presentation/MainViewModel.cs", "FabriqueParametres.Foyer(2025)", "constructeur par défaut du modèle de vue : paramètres du millésime exposé, revenus 2025"),
        ("ImpotSource.Presentation/Modules/Lmnp/ModuleLmnp.cs", "FabriqueParametres.Lmnp(2025)", "constructeur par défaut du module location meublée : millésime exposé, revenus 2025"),
        ("ImpotSource.Presentation/Modules/TaxeFonciere/ModuleTaxeFonciere.cs", "FabriqueParametres.TaxeFonciere(2025)", "constructeur par défaut du module taxe foncière : millésime exposé, 2025"),
        ("ImpotSource.Presentation/Catalogue.cs", "AnneeOrigine5Ga = 2015", "première année d'origine des déficits 5GA de la déclaration des revenus 2025 (dix ans avant l'année des revenus, D42 R5) : donnée du formulaire exposé, 2025"),
        ("ImpotSource.Presentation/Import/Avis/LectureAvisImpotRevenu.cs", "PremiereAnneeCinqGa = 2015", "même année d'origine 5GA, lue sur l'avis de la déclaration des revenus 2025 (V177)"),
        ("ImpotSource.Presentation/Import/AnalyseDeclaration.cs", "PlafondObservations = 2000", "pas une année : nombre maximal d'observations distinctes d'une analyse de PDF"),
    ];

    /// <summary>Appels de <c>FabriqueParametres</c> admis dans Presentation : les trois constructeurs par défaut figés sur 2025 et les appels dont l'année vient du millésime déjà chargé.</summary>
    private static readonly (string Fichier, string Appel, string Justification)[] AppelsAdmisPresentation =
    [
        ("ImpotSource.Presentation/MainViewModel.cs", "FabriqueParametres.Foyer(2025)", "constructeur par défaut, millésime exposé"),
        ("ImpotSource.Presentation/MainViewModel.cs", "FabriqueParametres.Lmnp(Formulaire.AnneeRevenus)", "année du formulaire déjà chargé, jamais une année littérale"),
        ("ImpotSource.Presentation/Modules/Coquille.cs", "FabriqueParametres.TaxeFonciere(ir.AnneeRevenus)", "année du module IR déjà construit"),
        ("ImpotSource.Presentation/Modules/Lmnp/ModuleLmnp.cs", "FabriqueParametres.Lmnp(2025)", "constructeur par défaut, millésime exposé"),
        ("ImpotSource.Presentation/Modules/TaxeFonciere/ModuleTaxeFonciere.cs", "FabriqueParametres.TaxeFonciere(2025)", "constructeur par défaut, millésime exposé"),
        ("ImpotSource.Presentation/Modules/TaxeFonciere/ModuleTaxeFonciere.cs", "FabriqueParametres.DispositifsTaxeFonciere(parametres?.AnneeRevenus ?? 0)", "année des paramètres déjà chargés"),
    ];

    [Fact]
    public void Presentation_n_a_que_les_annees_litterales_de_sa_liste_blanche()
    {
        var trouvees = AnneesDuCode("ImpotSource.Presentation");
        var hors = trouvees.Where(t => !AnneesAdmisesPresentation.Any(a => a.Fichier == t.Fichier && t.Texte.Contains(a.Fragment, StringComparison.Ordinal))).ToList();
        Assert.True(hors.Count == 0, "Années littérales hors liste blanche dans Presentation :" + Environment.NewLine + Liste(hors));
        foreach (var (fichier, fragment, _) in AnneesAdmisesPresentation)
        {
            Assert.True(trouvees.Any(t => t.Fichier == fichier && t.Texte.Contains(fragment, StringComparison.Ordinal)), $"Entrée périmée de la liste blanche : {fichier} / {fragment}");
        }

        Assert.DoesNotContain(trouvees, t => t.Annee.StartsWith("2024", StringComparison.Ordinal));
    }

    [Fact]
    public void Presentation_n_appelle_FabriqueParametres_que_par_les_appels_admis()
    {
        var trouves = new List<(string Fichier, string Appel)>();
        foreach (var fichier in Fichiers("ImpotSource.Presentation", ".cs"))
        {
            foreach (Match m in AppelFabrique.Matches(AnalyseurCode.Code(File.ReadAllText(fichier))))
            {
                trouves.Add((Relatif(fichier), Regex.Replace(m.Value, @"\s+", " ")));
            }
        }

        var admis = AppelsAdmisPresentation.Select(a => (a.Fichier, a.Appel)).ToList();
        var inconnus = trouves.Except(admis).ToList();
        Assert.True(inconnus.Count == 0, "Appels de FabriqueParametres hors liste blanche :" + Environment.NewLine + string.Join(Environment.NewLine, inconnus.Select(x => $"{x.Fichier} : {x.Appel}")));
        var perimes = admis.Except(trouves).ToList();
        Assert.True(perimes.Count == 0, "Appels admis introuvables : " + string.Join(" ; ", perimes.Select(x => $"{x.Fichier} : {x.Appel}")));
    }

    [Theory]
    [InlineData("ImpotSource.Presentation")]
    [InlineData("ImpotSource.App")]
    public void Le_millesime_2024_n_est_pas_expose_a_l_ecran__aucun_2024_dans_le_code(string projet)
    {
        Assert.NotEmpty(Fichiers(projet, ".cs"));
        var trouvees = AnneesDuCode(projet).Where(t => t.Annee.StartsWith("2024", StringComparison.Ordinal)).ToList();
        Assert.True(trouvees.Count == 0, "Millésime 2024 en code :" + Environment.NewLine + Liste(trouvees));
    }

    [Fact]
    public void Le_millesime_2024_n_apparait_pas_dans_le_xaml_hors_commentaires()
    {
        var trouvees = new List<string>();
        foreach (var fichier in Fichiers("ImpotSource.App", ".xaml").Concat(Fichiers("ImpotSource.Presentation", ".xaml")))
        {
            var texte = Regex.Replace(File.ReadAllText(fichier), @"<!--.*?-->", string.Empty, RegexOptions.Singleline | RegexOptions.CultureInvariant);
            if (texte.Contains("2024", StringComparison.Ordinal))
            {
                trouvees.Add(Relatif(fichier));
            }
        }

        Assert.True(trouvees.Count == 0, "2024 dans le XAML : " + string.Join(" ; ", trouvees));
    }

    // ---- 2c. Regles : dossiers de millésimes complets et sourcés.

    /// <summary>Règles sourcées sans valeur numérique : la règle d'arrondi du barème (mode fixe, article 1657 du CGI), présente dans chaque millésime.</summary>
    private static readonly string[] SansValeur = ["bareme.json/arrondi"];

    private static readonly string[] AbsentsDe2024 = ["taxe-fonciere-dispositifs.json", "taxe-fonciere.json"];

    private static string DossierMillesimes => Path.Combine(Racine, "src", "ImpotSource.Regles", "Millesimes");

    private static string[] NomsDeMillesimes()
        => Directory.GetDirectories(DossierMillesimes).Select(Path.GetFileName).OfType<string>().OrderBy(n => n, StringComparer.Ordinal).ToArray();

    public static TheoryData<string> Millesimes()
    {
        var d = new TheoryData<string>();
        foreach (var dossier in NomsDeMillesimes())
        {
            d.Add(dossier);
        }

        return d;
    }

    private static string[] NomsDeFichiers(string annee)
        => Directory.GetFiles(Path.Combine(DossierMillesimes, annee), "*.json").Select(Path.GetFileName).OfType<string>().OrderBy(n => n, StringComparer.Ordinal).ToArray();

    [Fact]
    public void Les_millesimes_publies_sont_2024_et_2025()
        => Assert.Equal(new[] { "2024", "2025" }, NomsDeMillesimes());

    [Fact]
    public void Les_dossiers_2024_et_2025_ont_les_memes_fichiers_aux_exceptions_declarees()
    {
        var f2024 = NomsDeFichiers("2024");
        var f2025 = NomsDeFichiers("2025");
        Assert.Empty(f2024.Except(f2025));
        Assert.Equal(AbsentsDe2024, f2025.Except(f2024).ToArray());
        Assert.Equal(17, f2024.Length);
        Assert.Equal(19, f2025.Length);
    }

    [Theory]
    [MemberData(nameof(Millesimes))]
    public void Chaque_parametre_porte_valeur_millesime_coherent_reference_et_date(string annee)
    {
        var attendu = $"revenus {annee} / imposition {int.Parse(annee, CultureInfo.InvariantCulture) + 1}";
        var sansValeurVus = 0;
        foreach (var nom in NomsDeFichiers(annee))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(DossierMillesimes, annee, nom)));
            var n = 0;
            foreach (var (chemin, objet) in Sources(doc.RootElement, nom))
            {
                n++;
                Assert.True(objet.TryGetProperty("millesime", out var mill), chemin + " : millésime absent");
                // Les fichiers de taxe foncière précisent l'année de l'avis : « revenus N / imposition N+1 (taxe foncière N+1) ».
                var admis = nom.StartsWith("taxe-fonciere", StringComparison.Ordinal) ? new[] { attendu, $"{attendu} (taxe foncière {int.Parse(annee, CultureInfo.InvariantCulture) + 1})" } : new[] { attendu };
                Assert.Contains(mill.GetString(), admis);
                Assert.True(objet.TryGetProperty("reference", out var reference) && reference.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(reference.GetString()), chemin + " : référence vide");
                Assert.True(objet.TryGetProperty("dateVerification", out var date) && date.ValueKind == JsonValueKind.String, chemin + " : date absente");
                Assert.True(
                    DateOnly.TryParseExact(date.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _), chemin + " : date non AAAA-MM-JJ : " + date.GetString());
                if (SansValeur.Contains(chemin, StringComparer.Ordinal))
                {
                    sansValeurVus++;
                }
                else
                {
                    Assert.True(objet.EnumerateObject().Any(p => p.Name is not ("millesime" or "reference" or "dateVerification")), chemin + " : aucune valeur");
                }
            }

            Assert.True(n > 0, nom + " : aucun paramètre sourcé");
        }

        Assert.Equal(SansValeur.Length, sansValeurVus);
    }

    /// <summary>Objets sourcés (portant « millesime », « reference » ou « dateVerification ») ; un objet à moitié sourcé est lui aussi renvoyé, pour échouer.</summary>
    private static IEnumerable<(string Chemin, JsonElement Objet)> Sources(JsonElement e, string chemin)
    {
        if (e.ValueKind == JsonValueKind.Object)
        {
            if (e.TryGetProperty("millesime", out _) || e.TryGetProperty("reference", out _) || e.TryGetProperty("dateVerification", out _))
            {
                yield return (chemin, e);
            }
            else
            {
                foreach (var p in e.EnumerateObject())
                {
                    foreach (var s in Sources(p.Value, chemin + "/" + p.Name))
                    {
                        yield return s;
                    }
                }
            }
        }
        else if (e.ValueKind == JsonValueKind.Array)
        {
            var i = 0;
            foreach (var x in e.EnumerateArray())
            {
                foreach (var s in Sources(x, chemin + "[" + i++ + "]"))
                {
                    yield return s;
                }
            }
        }
    }

    [Fact]
    public void Chaque_ressource_incorporee_de_Regles_correspond_a_un_fichier_et_chaque_fichier_est_incorpore()
    {
        var csproj = XDocument.Load(Path.Combine(Racine, "src", "ImpotSource.Regles", "ImpotSource.Regles.csproj"));
        var incorporees = csproj.Descendants("EmbeddedResource")
            .Select(e => (Include: ((string?)e.Attribute("Include") ?? string.Empty).Replace('\\', '/'), Logique: (string?)e.Attribute("LogicalName")))
            .Where(r => r.Include.StartsWith("Millesimes/", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(incorporees.Count, incorporees.Select(r => r.Include).Distinct(StringComparer.Ordinal).Count());
        foreach (var (include, logique) in incorporees)
        {
            Assert.True(File.Exists(Path.Combine(Racine, "src", "ImpotSource.Regles", include)), "Fichier absent : " + include);
            Assert.Equal("ImpotSource.Regles." + include.Replace('/', '.'), logique);
        }

        var fichiers = Directory.GetFiles(DossierMillesimes, "*", SearchOption.AllDirectories).Select(f => "Millesimes/" + Path.GetRelativePath(DossierMillesimes, f).Replace('\\', '/')).ToList();
        Assert.Empty(fichiers.Except(incorporees.Select(r => r.Include)));
        Assert.Equal(36, incorporees.Count);
    }
}
