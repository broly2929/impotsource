using System.Globalization;
using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>Garde de la liste d'exceptions à la charte (J42) : elle ne peut que décroître, jalon par jalon, et doit être vide en 0.52.0.</summary>
public class GardeExceptionsCharteTests
{
    private static (int Majeure, int Mineure) VersionApplicative()
    {
        var props = File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "Directory.Build.props"));
        var m = Regex.Match(props, @"<Version>(\d+)\.(\d+)\.\d+</Version>", RegexOptions.CultureInvariant);
        Assert.True(m.Success, "Version introuvable dans Directory.Build.props.");
        return (int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture));
    }

    private static int NumeroDeJalon(ExceptionCharte e)
    {
        var m = Regex.Match(e.Jalon, @"^J(\d+)$", RegexOptions.CultureInvariant);
        Assert.True(m.Success, "Jalon mal formé : " + e.Jalon + " (" + e.Regle + " | " + e.Cle + ")");
        return int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Aucune_exception_ne_vise_un_jalon_au_dela_de_J50_et_toutes_sont_datees()
    {
        var hors = ExceptionsCharte.Toutes.Where(e => NumeroDeJalon(e) > 50).Select(e => e.Regle + " | " + e.Cle + " : " + e.Jalon).ToList();
        Assert.True(hors.Count == 0, "Jalon au-delà de J50 : " + string.Join(" ; ", hors));

        var sansDate = ExceptionsCharte.Toutes.Where(e => !Regex.IsMatch(e.Date, @"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant)).Select(e => e.Cle).ToList();
        Assert.True(sansDate.Count == 0, "Exception sans date AAAA-MM-JJ : " + string.Join(" ; ", sansDate));
    }

    [Fact]
    public void Echeance_une_exception_du_jalon_Jnn_echoue_des_la_version_0_nn_0()
    {
        var (majeure, mineure) = VersionApplicative();
        var echues = ExceptionsCharte.Toutes
            .Where(e => majeure > 0 || mineure >= NumeroDeJalon(e))
            .Select(e => e.Regle + " | " + e.Cle + " (" + e.Jalon + ")").ToList();
        Assert.True(echues.Count == 0,
            string.Create(CultureInfo.InvariantCulture, $"Version {majeure}.{mineure}.x : exceptions échues, à lever ou à retirer : ") + string.Join(" ;\n  ", echues));
    }

    /// <summary>
    /// Plafonds figés (état du 2026-12-09 : J42 étape 1, puis établissement initial de C8 à l'étape 2 : +24 exceptions, toutes J48 ; J47 : 14 levées, « Appliquer » de la revue sans touche d'accès par choix (D69, 2026-12-10), d'où J47 = 0, J48 = 0 en 0.48.0, total 33 ; J49 étape 1 : 30 levées (C10a, C10c, C12a, C12b, C12c), étape 2 : 3 levées (C12d), J49 = 0, total 0) : le nombre d'exceptions de chaque jalon est ÉGAL à son plafond. Un jalon qui lève des exceptions
    /// DOIT donc abaisser son plafond dans le même changement, et aucune exception ne peut être ajoutée (C8 est établie : plus d'ajout permis).
    /// </summary>
    private const int PlafondTotal = 0;

    private static readonly IReadOnlyDictionary<string, int> PlafondsParJalon = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["J43"] = 0, ["J44"] = 0, ["J45"] = 0, ["J46"] = 0, ["J47"] = 0, ["J48"] = 0, ["J49"] = 0,
    };

    [Fact]
    public void Plafonds_figes_le_nombre_d_exceptions_de_chaque_jalon_est_egal_a_son_plafond()
    {
        var messages = new List<string>();
        var total = ExceptionsCharte.Toutes.Count;
        if (total != PlafondTotal)
        {
            messages.Add(string.Create(CultureInfo.InvariantCulture, $"total {total} != plafond {PlafondTotal}"));
        }

        var parJalon = ExceptionsCharte.Toutes.GroupBy(e => e.Jalon, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        foreach (var jalon in parJalon.Keys.Union(PlafondsParJalon.Keys, StringComparer.Ordinal).OrderBy(j => j, StringComparer.Ordinal))
        {
            var n = parJalon.GetValueOrDefault(jalon);
            if (!PlafondsParJalon.TryGetValue(jalon, out var plafond))
            {
                messages.Add("jalon sans plafond : " + jalon);
            }
            else if (n != plafond)
            {
                messages.Add(string.Create(CultureInfo.InvariantCulture, $"{jalon} : {n} exceptions != plafond {plafond}"));
            }
        }

        Assert.True(messages.Count == 0,
            "Plafonds : le nombre d'exceptions de chaque jalon doit être égal à son plafond (ajout interdit ; chaque jalon ABAISSE son plafond en levant ses exceptions) : " + string.Join(" ; ", messages));
    }

    [Fact]
    public void Chaque_exception_vise_une_regle_connue()
    {
        var inconnues = ExceptionsCharte.Toutes.Where(e => !CharteXaml.RèglesConnues.Contains(e.Regle, StringComparer.Ordinal)).Select(e => e.Regle + " | " + e.Cle).ToList();
        Assert.True(inconnues.Count == 0, "Règle inconnue : " + string.Join(" ; ", inconnues));
    }

    [Fact]
    public void Socle_les_XAML_et_les_fichiers_nommes_par_les_regles_sont_charges()
    {
        var docs = CharteXaml.Documents;
        Assert.True(docs.Count >= 22, "XAML chargés : " + docs.Count.ToString(CultureInfo.InvariantCulture) + " (22 attendus au moins).");
        var fenetres = docs.Values.Count(d => d.Root!.Nom() == "Window");
        Assert.True(fenetres >= 10, "Window chargées : " + fenetres.ToString(CultureInfo.InvariantCulture) + " (10 attendues au moins).");

        var nommes = new[]
        {
            "App.xaml", "MainWindow.xaml", "PanneauResultatIr.xaml", "FenetreRelectureImport.xaml", "FenetreRevueImport.xaml", "FenetreExemples.xaml", "FenetreMotDePasse.xaml", "FenetreProtection.xaml",
            "VueCadreIr.xaml", "VueCadreLmnp.xaml", "VueCadreTaxeFonciere.xaml", "VueModuleIr.xaml", "VueModuleLmnp.xaml", "VueModuleTaxeFonciere.xaml",
        };
        var absents = nommes.Where(n => !docs.ContainsKey(n)).ToList();
        Assert.True(absents.Count == 0, "Fichiers nommés par les règles introuvables : " + string.Join(", ", absents));
    }

    [Fact]
    public void Les_cles_d_exception_sont_uniques()
    {
        var doublons = ExceptionsCharte.Toutes.GroupBy(e => e.Regle + " || " + e.Cle, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Assert.True(doublons.Count == 0, "Clés en double : " + string.Join(" ; ", doublons));
    }
}
