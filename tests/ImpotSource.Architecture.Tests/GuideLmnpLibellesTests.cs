using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Libellés d'écran cités par le guide du module Location meublée (J34, retour de Broly du 02/12) : dans les sections pas à pas (« Comment l'écran est organisé », partie A, partie B), le gras est réservé aux libellés d'écran
/// (onglet, bouton, champ, zone, menu, colonne) ; l'emphase et les termes du lexique s'écrivent sans gras. Chaque libellé en gras doit exister à l'écran : texte visible (Content, Header, Text, Title) d'un .xaml de <c>src/ImpotSource.App</c>, ou chaîne de
/// <c>src/ImpotSource.Presentation</c> qui atteint l'écran (libellé passé à une fabrique de champ, option de liste, constante de texte, onglets, en-tête de zone) ; ni clé JSON, ni nom interne, ni phrase d'aide ou de trace. Aucune liste d'exclusion de libellés du guide.
/// Un libellé peut être suivi à l'écran de « (facultatif) », d'une étoile ou de deux-points ; une précision entre parenthèses n'est admise que pour les <see cref="TitresAPrecision"/>.
/// L'année du libellé du cumul du comptable est calculée à l'exécution (exercice moins un) : elle est comparée sous la forme « AAAA ».
/// </summary>
public class GuideLmnpLibellesTests
{
    private static readonly Regex Gras = new(@"\*\*(?<t>[^*\r\n]+?)\*\*", RegexOptions.CultureInvariant);
    private const string Chaine = @"""(?<s>(?:[^""\\\r\n]|\\.)*)""";

    /// <summary>Littéraux C# de Presentation qui atteignent l'écran : premier argument d'une fabrique de champ, option de liste « new(Enum.Valeur, "texte") », constante de texte nommée Libelle/Texte/Titre/Legende, en-tête de zone « EnTete ».</summary>
    private static readonly Regex[] LitterauxAffiches =
    [
        new(@"\bNouveau\(\s*" + Chaine + @"(?<suite>\s*\+\s*\()?", RegexOptions.CultureInvariant),
        new(@"\bnew ChampLmnp\(\s*" + Chaine, RegexOptions.CultureInvariant),
        new(@"\bnew\(\w+\.\w+,\s*" + Chaine + @"\)", RegexOptions.CultureInvariant),
        new(@"\bconst string (?:Libelle|Texte|Titre|Legende)\w*\s*=\s*" + Chaine, RegexOptions.CultureInvariant),
        new(@"string EnTete\(int \w+\)\s*=>\s*\w+ == 0\s*\?\s*" + Chaine, RegexOptions.CultureInvariant),
    ];

    private static readonly Regex LitteralTous = new(Chaine, RegexOptions.CultureInvariant);

    /// <summary>
    /// Titres d'écran dont le texte porte une précision entre parenthèses, citée dans le guide sans cette précision : « Cas particuliers » (« (2 renseignés) » calculé) et « Par titulaire » (« (limite de l'article 39 C du CGI, …) »).
    /// Liste exacte de titres d'écran, pas une exclusion de libellés du guide : tout autre libellé doit exister tel quel.
    /// </summary>
    internal static readonly IReadOnlyList<string> TitresAPrecision = ["Cas particuliers", "Par titulaire"];

    private static readonly Regex AttributXaml = new(@"\b(?:Content|Header|Text|Title)=""(?<s>[^""{][^""]*)""", RegexOptions.CultureInvariant);
    private static readonly Regex TexteXaml = new(@">(?<s>[^<>{]+)<", RegexOptions.CultureInvariant);
    private static readonly Regex Annee = new(@"\b20[12]\d\b", RegexOptions.CultureInvariant);

    private static string Racine() => SourcesAppTests.RacineDuDepot();

    private static string Normaliser(string s)
    {
        var t = s.Replace(' ', ' ').Replace(' ', ' ').Replace('’', '\'').Replace("&apos;", "'", StringComparison.Ordinal).Replace("&quot;", "\"", StringComparison.Ordinal)
            .Replace("\\\"", "\"", StringComparison.Ordinal).Replace("_", string.Empty, StringComparison.Ordinal);
        return Regex.Replace(t, @"\s+", " ", RegexOptions.CultureInvariant).Trim();
    }

    private static bool HorsBinObj(string f) => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
        && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    /// <summary>Chaînes affichées : valeurs des .xaml d'App, chaînes C# de Presentation (racine, Modules, Modules/Lmnp hors Parcours).</summary>
    internal static IReadOnlySet<string> ChainesDEcran(string racine)
    {
        var chaines = new HashSet<string>(StringComparer.Ordinal);
        foreach (var f in Directory.EnumerateFiles(Path.Combine(racine, "src", "ImpotSource.App"), "*.xaml", SearchOption.AllDirectories).Where(HorsBinObj))
        {
            var xaml = Regex.Replace(File.ReadAllText(f), @"<!--.*?-->", string.Empty, RegexOptions.Singleline | RegexOptions.CultureInvariant);
            foreach (Match m in AttributXaml.Matches(xaml).Concat(TexteXaml.Matches(xaml)))
            {
                chaines.Add(Normaliser(m.Groups["s"].Value));
            }
        }

        var presentation = Path.Combine(racine, "src", "ImpotSource.Presentation");
        var parcours = Path.Combine(presentation, "Modules", "Lmnp", "Parcours") + Path.DirectorySeparatorChar;
        var dossiers = new[] { (presentation, SearchOption.TopDirectoryOnly), (Path.Combine(presentation, "Modules"), SearchOption.TopDirectoryOnly), (Path.Combine(presentation, "Modules", "Lmnp"), SearchOption.AllDirectories) };
        foreach (var (dossier, option) in dossiers)
        {
            foreach (var f in Directory.EnumerateFiles(dossier, "*.cs", option).Where(HorsBinObj).Where(f => !f.StartsWith(parcours, StringComparison.Ordinal)))
            {
                var code = File.ReadAllText(f);
                foreach (var m in LitterauxAffiches.SelectMany(r => r.Matches(code)))
                {
                    var s = Normaliser(m.Groups["s"].Value);
                    // Libellé suivi d'une année calculée (« … au 31/12/" + (exercice - 1) ») : forme « AAAA ».
                    chaines.Add(m.Groups["suite"].Success ? s + "AAAA" : s);
                }

                // Noms des onglets : tous les littéraux de OngletsLmnp.
                if (Path.GetFileName(f) == "OngletsLmnp.cs")
                {
                    foreach (Match m in LitteralTous.Matches(code))
                    {
                        chaines.Add(Normaliser(m.Groups["s"].Value));
                    }
                }
            }
        }

        return chaines;
    }

    /// <summary>Texte des sections pas à pas : de « Comment l'écran est organisé » à la fin de la partie B (avant « ## Lexique »), hors partie « Avant de commencer » qui précède.</summary>
    internal static string SectionsPasAPas(string guide)
    {
        var g = guide.Replace("\r\n", "\n", StringComparison.Ordinal);
        var ecran = g.IndexOf("### Comment l'écran est organisé", StringComparison.Ordinal);
        var partieA = g.IndexOf("## Partie A", StringComparison.Ordinal);
        var lexique = g.IndexOf("## Lexique", StringComparison.Ordinal);
        Assert.True(ecran >= 0 && partieA > ecran && lexique > partieA, "Sections du guide introuvables.");
        return g.Substring(ecran, lexique - ecran);
    }

    internal static IReadOnlyList<string> LibellesInconnus(string sections, IReadOnlySet<string> chaines)
    {
        var inconnus = new List<string>();
        foreach (Match m in Gras.Matches(sections))
        {
            var libelle = Annee.Replace(Normaliser(m.Groups["t"].Value), "AAAA");
            // Variantes d'affichage admises : « (facultatif) », étoile, deux-points ; précision entre parenthèses seulement pour les titres de TitresAPrecision.
            var present = new[] { libelle, libelle + " (facultatif)", libelle + " *", libelle + " :", libelle + "*", libelle + ":" }.Any(chaines.Contains)
                || (TitresAPrecision.Contains(libelle) && chaines.Any(c => c.StartsWith(libelle + " (", StringComparison.Ordinal)));
            if (!present && !inconnus.Contains(libelle))
            {
                inconnus.Add(libelle);
            }
        }

        return inconnus;
    }

    [Fact]
    public void Chaque_libelle_en_gras_des_sections_pas_a_pas_du_guide_existe_a_l_ecran()
    {
        var chaines = ChainesDEcran(Racine());
        Assert.True(chaines.Count > 150, "Trop peu de chaînes d'écran (" + chaines.Count + ") : le contrôle ne prouve rien.");
        var sections = SectionsPasAPas(File.ReadAllText(Path.Combine(Racine(), "docs", "guide", "guide-lmnp.md")));
        Assert.True(Gras.Matches(sections).Count >= 30, "Trop peu de libellés en gras : le contrôle ne prouve rien.");
        var inconnus = LibellesInconnus(sections, chaines);
        Assert.True(inconnus.Count == 0, "Gras sans libellé d'écran correspondant (libellé inexact, ou emphase à écrire sans gras) : " + string.Join(" | ", inconnus));
    }

    [Fact]
    public void Le_controle_detecte_un_libelle_absent_et_accepte_les_variantes_d_affichage()
    {
        var chaines = new HashSet<string>(StringComparer.Ordinal) { "Charges", "Loyers de l'année", "Cumul au 31/12/AAAA", "Durée d'amortissement (années)" };
        Assert.Empty(LibellesInconnus("**Charges** et **Loyers de l'année**, **Cumul au 31/12/2024**", chaines));
        Assert.Equal(["Loyers", "Charges du bien", "Durée"], LibellesInconnus("**Loyers** puis **Charges du bien** puis **Durée** puis **Charges**", chaines));
        Assert.Empty(LibellesInconnus("**Durée**", new HashSet<string>(StringComparer.Ordinal) { "Durée *" }));
        Assert.Empty(LibellesInconnus("**Cas particuliers**", new HashSet<string>(StringComparer.Ordinal) { "Cas particuliers (2 renseignés)" }));
        Assert.Empty(LibellesInconnus("**Par titulaire**", new HashSet<string>(StringComparer.Ordinal) { "Par titulaire (limite de l'article 39 C du CGI, case d'affectation)" }));
        // « X » n'est plus accepté quand l'écran ne porte que « X (autre chose) » (hors titres à précision dynamique).
        Assert.Equal(["Durée"], LibellesInconnus("**Durée**", new HashSet<string>(StringComparer.Ordinal) { "Durée (années)" }));
        Assert.Equal(["Terrain"], LibellesInconnus("**Terrain**", new HashSet<string>(StringComparer.Ordinal) { "Terrain (non amorti)" }));
    }
}
