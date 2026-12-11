using System.Reflection;
using System.Text.RegularExpressions;
using ImpotSource.Presentation;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des liaisons des vues WPF (D27) : une faute de nom dans un <c>{Binding Xxx}</c> ne casse pas la compilation du XAML et n'est vue qu'à l'exécution
/// (sous Windows). Les fichiers .xaml d'<c>ImpotSource.App</c> sont donc lus depuis la racine du dépôt : chaque chemin de liaison (premier niveau) doit exister
/// comme propriété publique d'un des types de Presentation susceptibles d'être <c>DataContext</c>, chaque <c>x:Static</c> vers <c>Libelles</c> comme constante
/// publique, et chaque valeur de déclencheur sur <c>Type</c> ou <c>Section</c> comme membre de l'énumération correspondante.
/// <para>
/// Limites connues : seul le premier niveau d'un chemin est contrôlé (« Formulaire.EstCouple » : « Formulaire » seulement ; le type de chaque niveau suivant n'est pas
/// suivi) ; les noms sont comparés à l'union des propriétés de tous les types de contexte possibles, sans déterminer le <c>DataContext</c> réel d'un élément (une
/// propriété qui existe sur un autre type passe) ; les liaisons construites hors de la forme <c>{Binding ...}</c> (code, <c>MultiBinding</c>, <c>RelativeSource</c> sur un autre
/// type) ne sont pas vues ; un déclencheur est lu sur le seul élément <c>&lt;DataTrigger ...&gt;</c> (attributs <c>Binding</c> et <c>Value</c> dans n'importe quel ordre,
/// mais une liaison écrite en élément enfant n'est pas lue).
/// </para>
/// </summary>
public class LiaisonsXamlTests
{
    private static readonly Type[] TypesContexte =
    [
        typeof(MainViewModel), typeof(GroupeChamps), typeof(ChampSaisie), typeof(OptionChoix), typeof(LigneResultat), typeof(LigneTraceAffichee), typeof(LigneVariante),
        typeof(EffetMarginalAffiche), typeof(PointMarginalAffiche), typeof(LmnpAffiche), typeof(ReportAffiche), typeof(ErreurSaisie), typeof(FormulaireSaisie), typeof(APropos),
        typeof(ImpotSource.Presentation.Modules.Coquille), typeof(ImpotSource.Presentation.Modules.IModule), typeof(ImpotSource.Presentation.Modules.Ir.ModuleIr),
        typeof(ImpotSource.Presentation.Modules.Lmnp.ModuleLmnp), typeof(ImpotSource.Presentation.Modules.TaxeFonciere.ModuleTaxeFonciere),
        typeof(ImpotSource.Presentation.Modules.Lmnp.BienSaisie), typeof(ImpotSource.Presentation.Modules.Lmnp.ImmobilisationSaisie), typeof(ImpotSource.Presentation.Modules.Lmnp.ChargeSaisie),
        typeof(ImpotSource.Presentation.Modules.Lmnp.DiffereSaisie), typeof(ImpotSource.Presentation.Modules.Lmnp.DeficitSaisie), typeof(ImpotSource.Presentation.Modules.Lmnp.TitulaireSaisie),
        typeof(ImpotSource.Presentation.Modules.Lmnp.ChampLmnp), typeof(ImpotSource.Presentation.Modules.Lmnp.DeductionDuree), typeof(ImpotSource.Presentation.Modules.Lmnp.ErreurLmnp), typeof(ImpotSource.Presentation.Modules.Lmnp.ResultatBienAffiche),
        typeof(ImpotSource.Presentation.Modules.Lmnp.ResultatTitulaireAffiche), typeof(ImpotSource.Presentation.Modules.Lmnp.Ligne2033CAffichee), typeof(ImpotSource.Presentation.Modules.Lmnp.SuiviDifferesAffiche),
        typeof(ImpotSource.Presentation.Modules.Lmnp.OrigineAffichee), typeof(ImpotSource.Presentation.Modules.Lmnp.StockBienAffiche), typeof(ImpotSource.Presentation.Modules.Lmnp.DeficitAffiche),
        typeof(ImpotSource.Presentation.Modules.Lmnp.RepriseAffichee), typeof(ImpotSource.Presentation.Modules.Lmnp.ChoixLmnp<>), typeof(ImpotSource.Presentation.Modules.Lmnp.ControleCumulAffiche),
        typeof(ImpotSource.Presentation.Modules.BlocAide), typeof(ImpotSource.Presentation.Modules.BlocTitre), typeof(ImpotSource.Presentation.Modules.BlocParagraphe),
        typeof(ImpotSource.Presentation.Modules.BlocListe), typeof(ImpotSource.Presentation.Modules.ElementListeAide), typeof(ImpotSource.Presentation.Modules.BlocTableau),
        typeof(ImpotSource.Presentation.Modules.LigneTableauAide), typeof(ImpotSource.Presentation.Modules.CelluleAide), typeof(ImpotSource.Presentation.Modules.BlocCitation),
        typeof(ImpotSource.Presentation.Modules.Lmnp.GroupeOngletsLmnp), typeof(ImpotSource.Presentation.Parcours.ParcoursBase), typeof(ImpotSource.Presentation.Modules.Ir.Parcours.ParcoursIr), typeof(ImpotSource.Presentation.Parcours.Question),
        typeof(ImpotSource.Presentation.Parcours.SectionParcours), typeof(ImpotSource.Presentation.Parcours.RenvoiVueExperte), typeof(ImpotSource.Presentation.Parcours.ElementLectureSeule),
        typeof(ImpotSource.Presentation.Parcours.Glossaire), typeof(ImpotSource.Presentation.Parcours.EntreeGlossaire), typeof(ImpotSource.Presentation.Parcours.RechercheGlossaire), typeof(ImpotSource.Presentation.Modules.Ir.Phrases.BlocPhrasesIr), typeof(ImpotSource.Presentation.Modules.Ir.Phrases.PhraseResultat),
        typeof(ImpotSource.Presentation.Modules.TaxeFonciere.Parcours.ParcoursTaxeFonciere), typeof(ImpotSource.Presentation.Modules.TaxeFonciere.Phrases.BlocPhrasesTaxeFonciere), typeof(ImpotSource.Presentation.Modules.TaxeFonciere.Phrases.PhraseTaxeFonciere),
        typeof(ImpotSource.Presentation.Modules.Lmnp.Parcours.ParcoursLmnp), typeof(ImpotSource.Presentation.Modules.Lmnp.Parcours.PartieLmnp), typeof(ImpotSource.Presentation.Modules.Lmnp.Parcours.LogementProposeLmnp),
        typeof(ImpotSource.Presentation.Parcours.GroupeRepetable), typeof(ImpotSource.Presentation.Parcours.LigneGroupe), typeof(ImpotSource.Presentation.Modules.Lmnp.Phrases.BlocPhrasesLmnp),
        typeof(ImpotSource.Presentation.Modules.Lmnp.Phrases.PhraseLmnp),
        typeof(ImpotSource.Presentation.Import.RevueImport), typeof(ImpotSource.Presentation.Import.LigneRevue), typeof(ImpotSource.Presentation.Import.Empreinte.ApercuEmpreinte),
        // J36 : fenêtre de relecture d'un document importé (en-tête, contrôles, lignes modifiables).
        typeof(ImpotSource.Presentation.Import.Relecture.RelectureImport), typeof(ImpotSource.Presentation.Import.Relecture.LigneRelecture), typeof(ImpotSource.Presentation.Import.Relecture.LigneControle), typeof(ImpotSource.Presentation.Import.Relecture.CreationImport),
        // J33 : fenêtre des foyers types fictifs (titre et phrase de chaque exemple).
        typeof(ImpotSource.Presentation.Exemples.ExempleFictif),
        // J47 : page d'accueil (tâches, étapes conseillées, emplacements d'import).
        typeof(ImpotSource.Presentation.Modules.Accueil.ModuleAccueil), typeof(ImpotSource.Presentation.Modules.Accueil.TacheAccueil), typeof(ImpotSource.Presentation.Modules.Accueil.EtapeAccueil), typeof(ImpotSource.Presentation.Modules.Accueil.EmplacementImport),
    ];

    private static IEnumerable<Type> TypesTaxeFonciere() =>
        typeof(ImpotSource.Presentation.Modules.TaxeFonciere.ModuleTaxeFonciere).Assembly.GetTypes().Where(t => t.Namespace == "ImpotSource.Presentation.Modules.TaxeFonciere" && t.IsPublic);

    /// <summary>J47 : « Header » est la propriété WPF du TabItem que lit le SelectedValuePath du TabControl de la vue experte de l'IR (onglet actif lié à OngletActif) ; ce n'est pas une propriété de Presentation.</summary>
    private const string ProprieteWpfDEnTete = "Header";

    private static readonly Regex Liaison = new(@"\{Binding(?<corps>[^}]*)\}", RegexOptions.CultureInvariant);
    private static readonly Regex AttributChemin = new(@"\b(?:DisplayMemberPath|SelectedValuePath)=""(?<nom>[^""]+)""", RegexOptions.CultureInvariant);
    private static readonly Regex StatiqueLibelles = new(@"\{x:Static\s+p:(?<classe>\w+)\.(?<membre>\w+)\s*\}", RegexOptions.CultureInvariant);
    private static readonly Regex Declencheur = new(@"<DataTrigger\b(?<attributs>[^>]*)>", RegexOptions.CultureInvariant);
    private static readonly Regex DeclencheurBinding = new(@"\bBinding=""\{Binding\s+(?<prop>\w+)\s*\}""", RegexOptions.CultureInvariant);
    private static readonly Regex DeclencheurValeur = new(@"\bValue=""(?<valeur>[^""]+)""", RegexOptions.CultureInvariant);

    private static readonly HashSet<string> Proprietes = TypesContexte.Concat(TypesTaxeFonciere())
        .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        .Select(p => p.Name)
        .ToHashSet(StringComparer.Ordinal);

    private static IEnumerable<(string Fichier, string Contenu)> FichiersXaml()
    {
        var app = Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App");
        return Directory.EnumerateFiles(app, "*.xaml", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Select(f => (Path.GetFileName(f), File.ReadAllText(f)))
            .ToList();
    }

    /// <summary>Premier niveau du chemin d'une liaison (« Formulaire.EstCouple » : « Formulaire » ; « Sections[0] » : « Sections ») ; null pour la liaison sur le contexte lui-même.</summary>
    internal static string? PremierNiveau(string corps)
    {
        string? chemin = null;
        var parties = corps.Split(',');
        for (var i = 0; i < parties.Length; i++)
        {
            var partie = parties[i].Trim();
            if (partie.StartsWith("Path=", StringComparison.Ordinal))
            {
                chemin = partie["Path=".Length..].Trim();
            }
            else if (i == 0 && partie.Length > 0 && !partie.Contains('=', StringComparison.Ordinal))
            {
                chemin = partie;
            }
        }

        if (string.IsNullOrEmpty(chemin) || chemin == ".")
        {
            return null;
        }

        var fin = chemin.IndexOfAny(['.', '[']);
        return fin < 0 ? chemin : chemin[..fin];
    }

    internal static IReadOnlyList<(string Fichier, string Nom)> ContenusLiaisons(IEnumerable<(string Fichier, string Contenu)> fichiers) =>
        fichiers.SelectMany(f => Liaison.Matches(f.Contenu).Where(m => !EstLiaisonSurUnElement(m.Groups["corps"].Value)).Select(m => PremierNiveau(m.Groups["corps"].Value)).Where(n => n is not null).Select(n => (f.Fichier, n!))).ToList();

    /// <summary>
    /// Liaison sur un autre élément de la vue (<c>ElementName=</c>) : elle vise une propriété WPF (« IsChecked » du bouton d'aide, J23c) et non le <c>DataContext</c> ; elle n'est pas contrôlée contre Presentation.
    /// J39b, resserré en J40 : seule est exemptée la liaison par <c>RelativeSource</c> dont l'ancêtre est un <c>ContextMenu</c> et dont le chemin est « PlacementTarget » (cible d'une commande d'un menu contextuel :
    /// propriété WPF et non de Presentation). Toute autre liaison <c>RelativeSource</c> est contrôlée comme une liaison ordinaire.
    /// Le nom de l'élément est contrôlé par <c>ErgonomieLmnpAppTests</c> (chaque bouton d'aide est référencé une fois).
    /// </summary>
    internal static bool EstLiaisonSurUnElement(string corps) => corps.Contains("ElementName=", StringComparison.Ordinal) || EstCibleDeMenuContextuel(corps);

    private static readonly Regex CibleMenu = new(@"^\s*(?:Path=)?PlacementTarget(?:\.\w+)*\s*,[^,]*\bRelativeSource=\{RelativeSource\s+AncestorType=ContextMenu\s*$", RegexOptions.CultureInvariant);

    private static bool EstCibleDeMenuContextuel(string corps) => CibleMenu.IsMatch(corps);

    internal static IReadOnlyList<string> Violations(IEnumerable<(string Fichier, string Contenu)> fichiers)
    {
        var violations = new List<string>();
        foreach (var (fichier, contenu) in fichiers)
        {
            foreach (var nom in ContenusLiaisons([(fichier, contenu)]).Select(l => l.Nom).Concat(AttributChemin.Matches(contenu).Select(m => m.Groups["nom"].Value).Where(n => n != ProprieteWpfDEnTete)))
            {
                if (!Proprietes.Contains(nom))
                {
                    violations.Add($"{fichier} : liaison vers « {nom} », propriété inconnue des types de Presentation");
                }
            }

            foreach (Match m in StatiqueLibelles.Matches(contenu))
            {
                var champ = m.Groups["classe"].Value == nameof(Libelles) ? typeof(Libelles).GetField(m.Groups["membre"].Value, BindingFlags.Public | BindingFlags.Static) : null;
                if (champ is null)
                {
                    violations.Add($"{fichier} : x:Static « {m.Groups["classe"].Value}.{m.Groups["membre"].Value} » inconnu dans Libelles");
                }
            }

            foreach (Match m in Declencheur.Matches(contenu))
            {
                var attributs = m.Groups["attributs"].Value;
                var binding = DeclencheurBinding.Match(attributs);
                var valeur = DeclencheurValeur.Match(attributs);
                if (!binding.Success || !valeur.Success || binding.Groups["prop"].Value is not ("Type" or "Section" or "StatutBrut"))
                {
                    continue;
                }

                var enumeration = binding.Groups["prop"].Value switch
                {
                    "Type" => typeof(TypeChamp),
                    "Section" => typeof(SectionSaisie),
                    _ => typeof(ImpotSource.Presentation.Import.StatutImport),
                };
                if (!Enum.GetNames(enumeration).Contains(valeur.Groups["valeur"].Value, StringComparer.Ordinal))
                {
                    violations.Add($"{fichier} : valeur de déclencheur « {valeur.Groups["valeur"].Value} » absente de {enumeration.Name}");
                }
            }
        }

        return violations;
    }

    [Fact]
    public void Les_liaisons_des_vues_existent_dans_Presentation()
    {
        var fichiers = FichiersXaml().ToList();
        Assert.Contains(fichiers, f => f.Fichier == "MainWindow.xaml");
        Assert.Contains(fichiers, f => f.Fichier == "VueParcoursTaxeFonciere.xaml");
        Assert.Contains(fichiers, f => f.Fichier == "VueCadreTaxeFonciere.xaml");
        Assert.Contains(fichiers, f => f.Fichier == "VueParcoursLmnp.xaml");
        Assert.Contains(fichiers, f => f.Fichier == "VueCadreLmnp.xaml");
        Assert.True(ContenusLiaisons(fichiers).Count >= 20, "Moins de 20 liaisons trouvées : le contrôle ne prouve rien.");
        Assert.Empty(Violations(fichiers));
    }

    [Fact]
    public void Les_liaisons_de_la_vue_LMNP_existent_dans_les_seuls_types_du_module_LMNP()
    {
        var lmnp = typeof(ImpotSource.Presentation.Modules.Lmnp.ModuleLmnp).Assembly.GetTypes()
            .Where(t => t.Namespace == "ImpotSource.Presentation.Modules.Lmnp" && t.IsPublic)
            .Concat([typeof(LigneTraceAffichee)])
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);
        var vue = FichiersXaml().Where(f => f.Fichier == "VueModuleLmnp.xaml").ToList();
        Assert.Single(vue);
        var liaisons = ContenusLiaisons(vue);
        Assert.True(liaisons.Count >= 60, "Moins de 60 liaisons dans la vue LMNP : le contrôle ne prouve rien.");
        var inconnues = liaisons.Select(l => l.Nom).Distinct(StringComparer.Ordinal).Where(n => !lmnp.Contains(n)).ToList();
        Assert.True(inconnues.Count == 0, "Liaisons inconnues du module LMNP : " + string.Join(", ", inconnues));
        Assert.Empty(Violations(vue));
    }

    [Fact]
    public void Les_liaisons_de_la_vue_et_de_la_fenetre_d_aide_taxe_fonciere_existent_dans_les_seuls_types_du_module()
    {
        // Types du module Taxe foncière (espace Modules.TaxeFonciere, publics) + LigneTraceAffichee : le tableau « Trace » du module en lie les colonnes (Presentation, type commun à tous les modules).
        var module = TypesTaxeFonciere().Concat([typeof(LigneTraceAffichee)])
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);
        var vues = FichiersXaml().Where(f => f.Fichier is "VueModuleTaxeFonciere.xaml" or "FenetreAideTaxeFonciere.xaml").ToList();
        Assert.Equal(2, vues.Count);
        var liaisons = ContenusLiaisons(vues);
        Assert.True(liaisons.Count >= 40, "Moins de 40 liaisons dans la vue et la fenêtre d'aide : le contrôle ne prouve rien.");
        var inconnues = liaisons.Select(l => l.Nom).Distinct(StringComparer.Ordinal).Where(n => !module.Contains(n)).ToList();
        Assert.True(inconnues.Count == 0, "Liaisons inconnues du module Taxe foncière : " + string.Join(", ", inconnues));
        Assert.Empty(Violations(vues));
        // Le contrôle strict n'est pas vide de sens : un nom du seul module LMNP est refusé.
        Assert.DoesNotContain("ResultatsBiens", module);
    }

    [Fact]
    public void Les_liaisons_du_parcours_existent_dans_les_seuls_types_du_parcours_et_du_ViewModel_de_l_IR()
    {
        // J29 (D50) : liaisons strictes de la vue du parcours (contexte : ModuleIr, puis ParcoursIr, sections, questions, options, renvois, lecture seule, glossaire ; le panneau de résultat lie le MainViewModel).
        var types = new[]
        {
            typeof(ImpotSource.Presentation.Modules.Ir.ModuleIr), typeof(ImpotSource.Presentation.Modules.Ir.Parcours.ParcoursIr), typeof(ImpotSource.Presentation.Parcours.ParcoursBase),
            typeof(ImpotSource.Presentation.Parcours.SectionParcours), typeof(ImpotSource.Presentation.Parcours.Question), typeof(OptionChoix), typeof(ImpotSource.Presentation.Parcours.RenvoiVueExperte),
            typeof(ImpotSource.Presentation.Parcours.ElementLectureSeule), typeof(ImpotSource.Presentation.Parcours.Glossaire), typeof(ImpotSource.Presentation.Parcours.EntreeGlossaire), typeof(ImpotSource.Presentation.Parcours.RechercheGlossaire),
            typeof(ImpotSource.Presentation.Modules.Ir.Phrases.BlocPhrasesIr), typeof(ImpotSource.Presentation.Modules.Ir.Phrases.PhraseResultat),
        };
        var connus = types.SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)).Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        var vues = FichiersXaml().Where(f => f.Fichier is "VueParcoursIr.xaml" or "VueCadreIr.xaml").ToList();
        Assert.Equal(2, vues.Count);
        var liaisons = ContenusLiaisons(vues);
        Assert.True(liaisons.Count >= 25, "Moins de 25 liaisons dans le cadre et le parcours : le contrôle ne prouve rien.");
        var inconnues = liaisons.Select(l => l.Nom).Distinct(StringComparer.Ordinal).Where(n => !connus.Contains(n)).ToList();
        Assert.True(inconnues.Count == 0, "Liaisons inconnues du parcours : " + string.Join(", ", inconnues));
        Assert.Empty(Violations(vues));
        // Strict : un nom du seul ViewModel de l'IR (propre à la vue experte) est refusé.
        Assert.DoesNotContain("SectionFoyer", connus);
        // J30 : les liaisons du bloc des phrases existent sur le bloc et sur la phrase (pas seulement sur un autre type de la liste).
        var bloc = typeof(ImpotSource.Presentation.Modules.Ir.Phrases.BlocPhrasesIr).GetProperties().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        var phrase = typeof(ImpotSource.Presentation.Modules.Ir.Phrases.PhraseResultat).GetProperties().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        var parcours = vues.Single(v => v.Fichier == "VueParcoursIr.xaml").Contenu;
        Assert.Contains("{Binding Phrases}", parcours, StringComparison.Ordinal);
        foreach (var nom in new[] { "Titre", "Phrases", "MentionLegale", "MentionNeConseillePas" })
        {
            Assert.Contains(nom, bloc);
        }

        foreach (var nom in new[] { "Texte", "ADesOrigine", "TexteOrigine", "ATrace", "TexteTrace" })
        {
            Assert.Contains(nom, phrase);
            Assert.Contains("{Binding " + nom, parcours, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Les_vues_n_utilisent_ni_liaison_indexee_ni_titre_code_en_dur_ni_colonne_triable()
    {
        foreach (var (fichier, contenu) in FichiersXaml())
        {
            Assert.DoesNotContain("Sections[", contenu, StringComparison.Ordinal);
            if (fichier == "MainWindow.xaml")
            {
                Assert.Contains("Title=\"{Binding TitreFenetre}\"", contenu, StringComparison.Ordinal);
            }

            foreach (Match colonne in Regex.Matches(contenu, @"<DataGridTextColumn\b[^>]*>", RegexOptions.CultureInvariant))
            {
                var binding = Regex.Match(colonne.Value, @"\bBinding=""\{Binding(?<corps>[^}]*)\}""", RegexOptions.CultureInvariant);
                Assert.True(!binding.Success || binding.Groups["corps"].Value.Contains("Mode=OneWay", StringComparison.Ordinal), fichier + " : colonne sans Mode=OneWay : " + colonne.Value);
            }
        }
    }

    [Fact]
    public void Le_controle_detecte_une_liaison_fautive_un_x_Static_inconnu_et_un_declencheur_inconnu()
    {
        var fautif = new[]
        {
            ("a.xaml", "<TextBlock Text=\"{Binding Lignez}\"/><TextBlock Text=\"{Binding Path=Erreurr, Mode=OneWay}\"/><ComboBox DisplayMemberPath=\"NomInconnu\"/>"
                + "<TextBlock Text=\"{x:Static p:Libelles.Inconnu}\"/><DataTrigger Binding=\"{Binding Type}\" Value=\"Texte\"/>"
                + "<DataTrigger Value=\"Inconnue\" Binding=\"{Binding Section}\"/><DataTrigger Binding=\"{Binding StatutBrut}\" Value=\"Ignorer\"/>"),
        };
        Assert.Equal(7, Violations(fautif).Count);

        var correct = new[]
        {
            ("b.xaml", "<TextBlock Text=\"{Binding Lignes}\"/><TextBlock Text=\"{Binding Formulaire.EstCouple}\"/><Grid DataContext=\"{Binding Sections[0]}\"/>"
                + "<TextBlock Text=\"{Binding Code, StringFormat={}{0} — }\"/><TextBlock Text=\"{Binding}\"/><TextBlock Text=\"{x:Static p:Libelles.Variante}\"/>"
                + "<DataTrigger Binding=\"{Binding Type}\" Value=\"Case\"/><DataTrigger Value=\"Pas\" Binding=\"{Binding Section}\"/><DataTrigger Binding=\"{Binding StatutBrut}\" Value=\"Ignore\"/>"
                + "<TextBlock Visibility=\"{Binding IsChecked, ElementName=BoutonAide1, Converter={StaticResource C}}\"/>"
                + "<MenuItem CommandTarget=\"{Binding PlacementTarget, RelativeSource={RelativeSource AncestorType=ContextMenu}}\"/>"),
        };
        Assert.Empty(Violations(correct));
        Assert.DoesNotContain(ContenusLiaisons(correct), l => l.Nom == "IsChecked");
        Assert.DoesNotContain(ContenusLiaisons(correct), l => l.Nom == "PlacementTarget");
    }

    [Fact]
    public void Seule_la_liaison_de_la_cible_du_menu_contextuel_est_exemptee_parmi_les_RelativeSource()
    {
        var fautif = new[]
        {
            ("c.xaml", "<MenuItem CommandTarget=\"{Binding Inexistante, RelativeSource={RelativeSource AncestorType=ContextMenu}}\"/>"
                + "<MenuItem CommandTarget=\"{Binding PlacementTarget, RelativeSource={RelativeSource AncestorType=Window}}\"/>"
                + "<MenuItem CommandTarget=\"{Binding Path=PlacementTarget, RelativeSource={RelativeSource Self}}\"/>"
                + "<TextBlock Text=\"{Binding Fantome, RelativeSource={RelativeSource Self}}\"/>"),
        };
        Assert.Equal(4, Violations(fautif).Count);

        var correct = new[]
        {
            ("d.xaml", "<MenuItem CommandTarget=\"{Binding PlacementTarget, RelativeSource={RelativeSource AncestorType=ContextMenu}}\"/>"
                + "<MenuItem CommandTarget=\"{Binding Path=PlacementTarget.Tag, RelativeSource={RelativeSource AncestorType=ContextMenu}}\"/>"
                + "<MenuItem CommandTarget=\"{Binding Lignes, RelativeSource={RelativeSource Self}}\"/>"),
        };
        Assert.Empty(Violations(correct));
    }
}
