using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Fermeture des fenêtres non modales d'App (J34, retour de Broly du 02/12) : WPF ne ferme sur <c>IsCancel</c> que les fenêtres ouvertes par <c>ShowDialog</c>. Une fenêtre ouverte par <c>Show()</c> doit donc fermer
/// explicitement, par le clic du bouton (<c>Click</c> ou <c>Command</c>) et par Échap (<c>Key.Escape</c> dans le code-behind). Les fenêtres concernées sont détectées par leur mode d'ouverture dans les sources, sans liste en dur.
/// </summary>
public class FermetureFenetresAppTests
{
    private static string DossierApp() => Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App");

    private static readonly Regex Bouton = new(@"<Button\b[^>]*?/?>", RegexOptions.CultureInvariant | RegexOptions.Singleline);

    /// <summary>
    /// Appels non modaux « Show() » (jamais « ShowDialog() », ni « MessageBox.Show(...) » qui prend des arguments) sous trois formes : « new Fenetre(…) { … }.Show() », appel qualifié « x.Show() » / « this.Show() » (la variable est résolue par son
    /// affectation « x = new Fenetre(…) » dans le même fichier), appel sans qualificatif (la fenêtre est la classe du code-behind).
    /// </summary>
    private static readonly Regex AppelShow = new(
        @"new\s+(?<classe>\w+)\s*(\([^)]*\))?\s*(\{[^}]*\})?\s*\.Show\(\)|(?<q>[\w.]+|[)}\]])\s*\??\.Show\(\)|(?<![\w.)}\]?])Show\(\)",
        RegexOptions.CultureInvariant);

    /// <summary>
    /// Analyse d'un fichier C# d'App : classes de fenêtre ouvertes par Show(), et appels Show() dont la fenêtre n'est pas identifiable (qui échapperaient au contrôle : le test échoue plutôt que de les ignorer).
    /// </summary>
    internal static (IReadOnlyList<string> Classes, IReadOnlyList<string> NonIdentifies) AppelsShow(string nomFichier, string texte)
    {
        var classes = new List<string>();
        var nonIdentifies = new List<string>();
        var proprie = nomFichier.EndsWith(".xaml.cs", StringComparison.Ordinal) ? nomFichier[..^".xaml.cs".Length] : null;
        foreach (Match m in AppelShow.Matches(texte))
        {
            if (m.Groups["classe"].Success)
            {
                classes.Add(m.Groups["classe"].Value);
            }
            else if (m.Groups["q"].Success)
            {
                var q = m.Groups["q"].Value;
                if (q == "MessageBox")
                {
                    continue;
                }

                var affectees = q == "this" ? [] : Regex.Matches(texte, @"(?<![\w.])" + Regex.Escape(q) + @"\s*=\s*new\s+(?<c>\w+)", RegexOptions.CultureInvariant).Select(a => a.Groups["c"].Value).Distinct().ToList();
                if (q == "this" && proprie is not null)
                {
                    classes.Add(proprie);
                }
                else if (affectees.Count > 0)
                {
                    classes.AddRange(affectees);
                }
                else
                {
                    nonIdentifies.Add($"{nomFichier} : « {m.Value} »");
                }
            }
            else if (proprie is not null)
            {
                classes.Add(proprie);
            }
            else
            {
                nonIdentifies.Add($"{nomFichier} : « {m.Value} »");
            }
        }

        return (classes, nonIdentifies);
    }

    private static List<(string Fichier, string Texte)> CodesDApp(string dossier) =>
        Directory.EnumerateFiles(dossier, "*.cs").Where(f => !f.Contains("obj", StringComparison.Ordinal)).Select(f => (Fichier: f, Texte: File.ReadAllText(f))).ToList();

    /// <summary>Classes de fenêtre ouvertes par Show() : nom de classe → code-behind, XAML.</summary>
    internal static IReadOnlyDictionary<string, (string Code, string Xaml)> FenetresNonModales(string dossier)
    {
        var fenetres = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
        var codes = CodesDApp(dossier);
        foreach (var (fichier, texte) in codes)
        {
            foreach (var classe in AppelsShow(Path.GetFileName(fichier), texte).Classes)
            {
                var xaml = Path.Combine(dossier, classe + ".xaml");
                if (File.Exists(xaml))
                {
                    fenetres[classe] = (codes.Single(c => c.Fichier == Path.Combine(dossier, classe + ".xaml.cs")).Texte, File.ReadAllText(xaml));
                }
            }
        }

        return fenetres;
    }

    /// <summary>Appels Show() d'App dont la fenêtre n'est pas identifiable, ou dont la classe n'a pas de XAML.</summary>
    internal static IReadOnlyList<string> ShowNonIdentifies(string dossier)
    {
        var resultat = new List<string>();
        foreach (var (fichier, texte) in CodesDApp(dossier))
        {
            var (classes, nonIdentifies) = AppelsShow(Path.GetFileName(fichier), texte);
            resultat.AddRange(nonIdentifies);
            resultat.AddRange(classes.Where(c => !File.Exists(Path.Combine(dossier, c + ".xaml"))).Select(c => $"{Path.GetFileName(fichier)} : classe « {c} » sans XAML"));
        }

        return resultat;
    }

    /// <summary>Boutons du XAML qui reposent sur IsCancel sans Click ni Command.</summary>
    internal static IReadOnlyList<string> BoutonsIsCancelSeul(string xaml) =>
        Bouton.Matches(xaml).Select(m => m.Value)
            .Where(b => b.Contains("IsCancel=\"True\"", StringComparison.Ordinal) && !Regex.IsMatch(b, @"\b(Click|Command)=""", RegexOptions.CultureInvariant))
            .ToList();

    internal static bool GereEchapExplicitement(string code, string xaml) =>
        code.Contains("Key.Escape", StringComparison.Ordinal) && code.Contains("Close()", StringComparison.Ordinal)
        && Regex.IsMatch(xaml, @"<Window\b[^>]*\bPreviewKeyDown=""", RegexOptions.CultureInvariant | RegexOptions.Singleline);

    [Fact]
    public void Les_fenetres_ouvertes_par_Show_sont_detectees()
    {
        var fenetres = FenetresNonModales(DossierApp());
        Assert.Contains("FenetreAide", fenetres.Keys);
        Assert.Contains("FenetreAideTaxeFonciere", fenetres.Keys);
        // Les fenêtres modales (ShowDialog) ne sont pas concernées.
        Assert.DoesNotContain("FenetreExemples", fenetres.Keys);
        Assert.DoesNotContain("FenetreAPropos", fenetres.Keys);
    }

    [Fact]
    public void Tout_appel_Show_d_App_ouvre_une_fenetre_identifiee_donc_controlee()
    {
        var inconnus = ShowNonIdentifies(DossierApp());
        Assert.True(inconnus.Count == 0, "Appel Show() dont la fenêtre n'est pas identifiable (elle échapperait au contrôle de fermeture) : " + string.Join(" ; ", inconnus));
    }

    [Fact]
    public void Le_controle_signale_un_Show_non_identifie_et_ignore_MessageBox()
    {
        Assert.Empty(AppelsShow("App.xaml.cs", "MessageBox.Show(texte, titre);").NonIdentifies);
        Assert.Equal(["FenetreX"], AppelsShow("A.cs", "new FenetreX(1) { Owner = o }.Show();").Classes);
        Assert.Equal(["FenetreY"], AppelsShow("A.cs", "_f = new FenetreY(); _f.Show();").Classes);
        Assert.Equal(["FenetreZ"], AppelsShow("FenetreZ.xaml.cs", "void Afficher() => Show();").Classes);
        Assert.Equal(["FenetreZ"], AppelsShow("FenetreZ.xaml.cs", "this.Show();").Classes);
        Assert.Single(AppelsShow("A.cs", "var f = Creer(); f.Show();").NonIdentifies);
        Assert.Single(AppelsShow("A.cs", "Fabrique.Creer().Show();").NonIdentifies);
        Assert.Single(AppelsShow("A.cs", "Show();").NonIdentifies);
    }

    [Fact]
    public void Aucune_fenetre_non_modale_n_a_de_bouton_qui_repose_sur_IsCancel_seul()
    {
        foreach (var (classe, (_, xaml)) in FenetresNonModales(DossierApp()))
        {
            var seuls = BoutonsIsCancelSeul(xaml);
            Assert.True(seuls.Count == 0, $"{classe} : bouton IsCancel sans Click ni Command (ne ferme rien hors ShowDialog) : {string.Join(" ; ", seuls)}");
        }
    }

    [Fact]
    public void Chaque_fenetre_non_modale_a_un_bouton_Fermer_qui_ferme_par_son_clic()
    {
        foreach (var (classe, (code, xaml)) in FenetresNonModales(DossierApp()))
        {
            var fermer = Bouton.Matches(xaml).Select(m => m.Value).Where(b => b.Contains("Content=\"Fermer\"", StringComparison.Ordinal)).ToList();
            Assert.True(fermer.Count == 1, $"{classe} : un bouton Fermer attendu.");
            var gestionnaire = Regex.Match(fermer[0], @"\bClick=""(?<nom>\w+)""", RegexOptions.CultureInvariant);
            Assert.True(gestionnaire.Success, $"{classe} : le bouton Fermer n'a pas de Click.");
            Assert.Matches(@"void\s+" + gestionnaire.Groups["nom"].Value + @"\s*\([^)]*\)\s*(=>\s*Close\(\)|\{\s*Close\(\);)", code);
        }
    }

    [Fact]
    public void Chaque_fenetre_non_modale_gere_Echap_explicitement()
    {
        foreach (var (classe, (code, xaml)) in FenetresNonModales(DossierApp()))
        {
            Assert.True(GereEchapExplicitement(code, xaml), $"{classe} : Échap n'est pas géré explicitement (PreviewKeyDown sur la fenêtre, Key.Escape, Close()).");
        }
    }

    [Fact]
    public void Le_controle_detecte_un_IsCancel_seul_et_un_Echap_absent()
    {
        Assert.Single(BoutonsIsCancelSeul("<Button Content=\"Fermer\" IsCancel=\"True\" />"));
        Assert.Empty(BoutonsIsCancelSeul("<Button Content=\"Fermer\" IsCancel=\"True\" Click=\"SurFermer\" />"));
        Assert.Empty(BoutonsIsCancelSeul("<Button Content=\"Fermer\" Click=\"SurFermer\" />"));
        Assert.False(GereEchapExplicitement("void X() => Close();", "<Window PreviewKeyDown=\"SurTouche\">"));
        Assert.False(GereEchapExplicitement("if (e.Key == Key.Escape) Close();", "<Window Title=\"t\">"));
        Assert.True(GereEchapExplicitement("if (e.Key == Key.Escape) Close();", "<Window Title=\"t\" PreviewKeyDown=\"SurTouche\">"));
    }
}
