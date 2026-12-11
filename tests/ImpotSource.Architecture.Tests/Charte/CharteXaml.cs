using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>Un écart à la charte d'interface (docs/cadrage-ergonomie.md § 3.1) : la clé est stable (sans numéro de ligne), le numéro de ligne et le détail ne servent qu'au message d'échec.</summary>
internal sealed record Ecart(string Fichier, string Element, string Repere, int Ligne, string Detail = "")
{
    internal string CleDeBase => Fichier + "|" + Element + "|" + Repere;
}

/// <summary>
/// Socle des tests de la charte d'interface (J42, § 3.5) : chargement de tous les XAML d'App comme documents XML (sans rendu WPF, donc sous Linux), clé d'exception stable, budgets, comparaison
/// dans les deux sens des écarts trouvés et de la liste d'exceptions (<see cref="ExceptionsCharte"/>).
/// </summary>
internal static class CharteXaml
{
    internal static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>1000 (largeur minimale) - 16 (bords) - 210 (barre latérale).</summary>
    internal const int BudgetModule = 774;

    /// <summary>1000 (largeur minimale) - 16 (bords).</summary>
    internal const int BudgetFenetre = 984;

    /// <summary>Hauteur d'écran minimale prise en charge.</summary>
    internal const int HauteurMinimale = 600;

    /// <summary>Les règles connues de la charte : toute exception de <see cref="ExceptionsCharte"/> doit viser l'une d'elles (la garde le vérifie).</summary>
    internal static readonly IReadOnlyList<string> RèglesConnues = new[]
    {
        "C1a", "C1b", "C2a", "C2b", "C2c", "C2d", "C3", "C4", "C5", "C6", "C7", "C10a", "C10b", "C10c", "C11a", "C11b", "C12a", "C12b", "C12c", "C12d", "C14a", "C14b", "C8",
    };

    private static readonly Lazy<IReadOnlyDictionary<string, XDocument>> DocumentsChargés = new(Charger);

    /// <summary>Tous les src/ImpotSource.App/*.xaml, par nom de fichier (ordre ordinal).</summary>
    internal static IReadOnlyDictionary<string, XDocument> Documents => DocumentsChargés.Value;

    private static IReadOnlyDictionary<string, XDocument> Charger()
    {
        var app = Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App");
        var resultat = new SortedDictionary<string, XDocument>(StringComparer.Ordinal);
        foreach (var f in Directory.EnumerateFiles(app, "*.xaml", SearchOption.TopDirectoryOnly))
        {
            resultat[Path.GetFileName(f)] = XDocument.Load(f, LoadOptions.SetLineInfo);
        }

        return resultat;
    }

    internal static IEnumerable<(string Fichier, XDocument Doc)> Fichiers() => Documents.Select(d => (d.Key, d.Value));

    /// <summary>Tous les éléments de tous les fichiers, dans l'ordre du document.</summary>
    internal static IEnumerable<(string Fichier, XElement E)> Elements() =>
        Fichiers().SelectMany(f => f.Doc.Root!.DescendantsAndSelf().Select(e => (f.Fichier, e)));

    internal static string Fichier(this XElement e) => Documents.First(d => ReferenceEquals(d.Value, e.Document)).Key;

    internal static string Nom(this XElement e) => e.Name.LocalName;

    /// <summary>Valeur d'un attribut comparé par nom local (les propriétés attachées gardent leur point : ToolTipService.ShowOnDisabled ; x:Key et x:Name se lisent Key et Name).</summary>
    internal static string? Attr(this XElement e, string local) => e.Attributes().FirstOrDefault(a => a.Name.LocalName == local)?.Value;

    internal static bool EstLie(string? valeur) => valeur is not null && valeur.StartsWith("{Binding", StringComparison.Ordinal);

    internal static int Ligne(this XElement e) => ((IXmlLineInfo)e).LineNumber;

    internal static bool EstDans(this XElement e, string nomAncetre) => e.Ancestors().Any(a => a.Nom() == nomAncetre);

    internal static bool EstDansGabarit(this XElement e) => e.Ancestors().Any(a => a.Nom() is "DataTemplate" or "ControlTemplate");

    /// <summary>Valeur lisible et stable : liaison réduite à son chemin, x:Static réduit à son membre, texte tel quel.</summary>
    internal static string Normaliser(string valeur)
    {
        if (valeur.StartsWith("{x:Static", StringComparison.Ordinal))
        {
            var s = Regex.Match(valeur, @"\.(\w+)\s*\}$", RegexOptions.CultureInvariant);
            return s.Success ? s.Groups[1].Value : valeur;
        }

        if (valeur.StartsWith("{Binding", StringComparison.Ordinal))
        {
            var b = Regex.Match(valeur, @"^\{Binding\s+(?:Path=)?([^,}\s]+)", RegexOptions.CultureInvariant);
            return b.Success ? "{Binding " + b.Groups[1].Value + "}" : "{Binding}";
        }

        return valeur;
    }

    /// <summary>Repère de l'élément dans sa clé : Content, Text, Header ou Title (normalisé), sinon x:Name, sinon la source d'items du premier descendant, sinon vide. Heuristique : le repère est le premier de ces indices, pas une identité de l'élément.</summary>
    internal static string Repere(this XElement e)
    {
        foreach (var n in new[] { "Content", "Text", "Header", "Title" })
        {
            var v = e.Attr(n);
            if (!string.IsNullOrEmpty(v))
            {
                return Normaliser(v);
            }
        }

        var nom = e.Attr("Name");
        if (!string.IsNullOrEmpty(nom))
        {
            return nom;
        }

        var source = e.DescendantsAndSelf().Select(d => d.Attr("ItemsSource")).FirstOrDefault(v => !string.IsNullOrEmpty(v));
        return source is null ? "" : Normaliser(source);
    }

    internal static Ecart VersEcart(this XElement e, string? repere = null, string detail = "") =>
        new(e.Fichier(), e.Nom(), repere ?? e.Repere(), e.Ligne(), detail);

    /// <summary>
    /// <paramref name="controles"/> est le nombre d'éléments contrôlés par la règle : 0 fait échouer (un filtre vidé ne doit pas rendre la règle vide donc verte).
    /// Compare dans les DEUX sens les écarts trouvés et les exceptions de la règle : un écart sans exception fait échouer (« écart nouveau »), une exception sans écart aussi (« exception à retirer »).
    /// Deux écarts de même clé (même fichier, même élément, même repère) sont distingués par un rang « #n » à partir du deuxième, dans l'ordre du document.
    /// </summary>
    internal static void Verifier(string regle, IEnumerable<Ecart> ecarts, int controles)
    {
        Assert.True(controles > 0, "Charte " + regle + " : aucun élément contrôlé (règle vide, filtre ou fichier introuvable).");
        var trouves = new List<(string Cle, Ecart E)>();
        var rangs = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var e in ecarts)
        {
            rangs[e.CleDeBase] = rangs.GetValueOrDefault(e.CleDeBase) + 1;
            var rang = rangs[e.CleDeBase];
            trouves.Add((rang == 1 ? e.CleDeBase : e.CleDeBase + "#" + rang.ToString(CultureInfo.InvariantCulture), e));
        }

        var attendues = ExceptionsCharte.Toutes.Where(x => x.Regle == regle).Select(x => x.Cle).ToList();
        var messages = new List<string>();
        messages.AddRange(trouves.Where(t => !attendues.Contains(t.Cle, StringComparer.Ordinal))
            .Select(t => $"écart nouveau : {regle} | {t.Cle} ({t.E.Fichier}:{t.E.Ligne.ToString(CultureInfo.InvariantCulture)}) {t.E.Detail}".TrimEnd()));
        messages.AddRange(attendues.Where(a => !trouves.Any(t => t.Cle == a)).Select(a => $"exception à retirer : {regle} | {a}"));

        Assert.True(messages.Count == 0, "Charte " + regle + " : " + string.Join(" ;\n  ", messages));
    }

    // ---- Largeurs (C1) --------------------------------------------------------------------------------------------------------------------------------------------------------------------

    internal static double Nombre(string? v) =>
        v is not null && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0;

    /// <summary>Somme horizontale (gauche + droite) d'un Margin ou d'un Padding (1, 2 ou 4 valeurs).</summary>
    internal static double Horizontal(string? v)
    {
        if (string.IsNullOrWhiteSpace(v) || v.StartsWith('{'))
        {
            return 0;
        }

        var p = v.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => Nombre(x)).ToArray();
        return p.Length switch { 1 => 2 * p[0], 2 => 2 * p[0], 4 => p[0] + p[2], _ => 0 };
    }

    /// <summary>Recherche unique d'une ressource par x:Key (le fichier de l'élément d'abord, puis tous les fichiers), éventuellement limitée à un nom d'élément (Style, DataTemplate…).</summary>
    internal static XElement? Ressource(XElement depuis, string cle, string? nomElement = null)
    {
        bool Correspond(XElement x) => x.Attr("Key") == cle && (nomElement is null || x.Nom() == nomElement);
        return depuis.Document!.Descendants().FirstOrDefault(Correspond) ?? Documents.Values.SelectMany(d => d.Descendants()).FirstOrDefault(Correspond);
    }

    internal static XElement? StyleDe(XElement depuis, string cle) => Ressource(depuis, cle, "Style");

    private static XElement? Resoudre(XElement depuis, string? reference)
    {
        var m = reference is null ? null : Regex.Match(reference, @"^\{StaticResource\s+(\w+)\}$", RegexOptions.CultureInvariant);
        if (m is null || !m.Success)
        {
            return null;
        }

        return Ressource(depuis, m.Groups[1].Value);
    }

    private static IEnumerable<XElement> Enfants(XElement e)
    {
        foreach (var c in e.Elements())
        {
            var n = c.Nom();
            var point = n.IndexOf('.', StringComparison.Ordinal);
            if (point < 0)
            {
                yield return c;
            }
            else if (n[(point + 1)..] is "ItemTemplate" or "ContentTemplate" or "CellTemplate" or "Content")
            {
                foreach (var g in c.Elements())
                {
                    yield return g;
                }
            }
        }

        foreach (var a in new[] { "ItemTemplate", "ContentTemplate" })
        {
            var gabarit = Resoudre(e, e.Attr(a));
            if (gabarit is not null)
            {
                yield return gabarit;
            }
        }
    }

    /// <summary>
    /// Largeur horizontale minimale d'un élément (chaîne la plus large) : sa largeur propre max(Width, MinWidth), ou celle de son contenu, plus ses marges et remplissages horizontaux ; une Grid ajoute les largeurs
    /// numériques des autres colonnes, un DockPanel les frères ancrés à gauche ou à droite, un StackPanel horizontal la somme de ses enfants. Un DataGrid est ignoré (il a le droit de défiler). Seule
    /// la vue PanneauResultatIr est résolue d'un fichier à l'autre ; les gabarits (StaticResource ItemTemplate et ContentTemplate) le sont aussi.
    /// </summary>
    internal static double Largeur(XElement e)
    {
        var nom = e.Nom();
        if (nom == "DataGrid")
        {
            return 0;
        }

        var enfants = Enfants(e).ToList();
        if (nom == "PanneauResultatIr" && Documents.TryGetValue("PanneauResultatIr.xaml", out var panneau) && !ReferenceEquals(panneau, e.Document))
        {
            enfants.Add(panneau.Root!);
        }

        double contenu;
        if (nom == "Grid")
        {
            var colonnes = e.Element(Wpf + "Grid.ColumnDefinitions")?.Elements()
                .Select(d => Math.Max(Nombre(d.Attr("Width")), Nombre(d.Attr("MinWidth")))).ToList() ?? new List<double>();
            var total = colonnes.Sum();
            contenu = total;
            foreach (var c in enfants)
            {
                var debut = (int)Nombre(c.Attr("Grid.Column"));
                var travee = Math.Max(1, (int)Nombre(c.Attr("Grid.ColumnSpan")));
                var siens = colonnes.Skip(debut).Take(travee).Sum();
                contenu = Math.Max(contenu, Math.Max(Largeur(c), siens) + (total - siens));
            }
        }
        else if (nom == "DockPanel")
        {
            double cote = 0, reste = 0;
            for (var i = 0; i < enfants.Count; i++)
            {
                var dock = enfants[i].Attr("DockPanel.Dock") ?? (i == enfants.Count - 1 ? "Fill" : "Left");
                var l = Largeur(enfants[i]);
                if (dock is "Left" or "Right")
                {
                    cote += l;
                }
                else
                {
                    reste = Math.Max(reste, l);
                }
            }

            contenu = cote + reste;
        }
        else if (nom == "StackPanel" && e.Attr("Orientation") == "Horizontal")
        {
            contenu = enfants.Sum(Largeur);
        }
        else
        {
            contenu = enfants.Select(Largeur).DefaultIfEmpty(0).Max();
        }

        var propre = Math.Max(Nombre(e.Attr("Width")), Nombre(e.Attr("MinWidth")));
        return Horizontal(e.Attr("Margin")) + Horizontal(e.Attr("Padding")) + Math.Max(propre, contenu);
    }
}
