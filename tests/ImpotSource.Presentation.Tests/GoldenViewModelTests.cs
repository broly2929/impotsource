using System.Globalization;
using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Core.Tests;
using ImpotSource.Presentation;

namespace ImpotSource.Presentation.Tests;

/// <summary>
/// Rejeu de la campagne J8 (simulateur officiel) par le ViewModel : les <c>Texte</c> des champs sont remplis comme le ferait l'utilisateur, l'impôt net doit égaler
/// celui du simulateur (IINETIR / IRESTIR, comme <c>GoldenCampagneJ8Tests</c>), et pour tous les golden dont la saisie a 0DA (et 0DB pour un couple) le ViewModel
/// doit donner le même impôt net, le même RFR et le même taux de PAS que le moteur appelé sur <see cref="SaisieCases.Construire"/>. Les fichiers sont ceux de
/// <c>Core.Tests/Golden/2025</c>, liés et non dupliqués.
/// </summary>
public class GoldenViewModelTests
{
    internal static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden");

    /// <summary>Golden rejoués contre les valeurs du simulateur : célibataire salarié, couples avec enfants, pensions (bornes de 65 ans), RCM au PFU et option 2OP,
    /// foncier micro et réel, réductions et crédits, PAS et acomptes, restitutions.</summary>
    private static readonly string[] CasChoisis =
    [
        "B06", "A04", "A12", "B21", "B22", "B38", "A05", "B30", "T24", "A20", "A07", "T30", "T16", "B32", "T10", "D6d", "T03", "T14", "V73a", "T04", "V73b", "T08", "T23", "A09",
    ];

    public static TheoryData<string> Choisis => new(CasChoisis);

    public static TheoryData<string> Tous
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var f in Directory.EnumerateFiles(Dossier, "simulateur-j8-*.json").OrderBy(f => f, StringComparer.Ordinal))
            {
                data.Add(Path.GetFileNameWithoutExtension(f)["simulateur-j8-".Length..]);
            }

            return data;
        }
    }

    internal static JsonDocument Lire(string cas) => JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, $"simulateur-j8-{cas}.json")));

    private static bool ACouple(JsonElement saisie) => saisie.GetProperty("Situation").GetString() is "M" or "O";

    /// <summary>Vrai si la saisie porte 0DA (et 0DB pour un couple) : seules ces saisies sont rejouées (D27 : année de naissance obligatoire).</summary>
    internal static bool AAnnees(JsonElement saisie) => saisie.TryGetProperty("0DA", out _) && (!ACouple(saisie) || saisie.TryGetProperty("0DB", out _));

    /// <summary>Remplit les champs avec le texte que l'utilisateur taperait (nombre JSON tel qu'écrit, « oui » pour une case cochée).</summary>
    internal static MainViewModel Rejouer(JsonElement saisie)
    {
        var vm = new MainViewModel(Outils.Parametres);
        using (vm.GrouperModifications())
        {
            foreach (var p in saisie.EnumerateObject())
            {
                var champ = vm.Formulaire[p.Name];
                champ.Texte = p.Value.ValueKind switch
                {
                    JsonValueKind.Number => p.Value.GetRawText(),
                    JsonValueKind.True => "oui",
                    JsonValueKind.False => "non",
                    JsonValueKind.String => p.Value.GetString()!,
                    _ => throw new InvalidOperationException("valeur de saisie inattendue : " + p.Name),
                };
            }
        }

        return vm;
    }

    private static decimal Page(JsonElement resultat, string champ) => resultat.TryGetProperty(champ, out var v) ? v.GetDecimal() : 0m;

    [Theory]
    [MemberData(nameof(Choisis))]
    public void L_impot_net_du_ViewModel_egale_celui_du_simulateur(string cas)
    {
        using var document = Lire(cas);
        var racine = document.RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        var saisie = racine.GetProperty("Saisie");
        Assert.True(AAnnees(saisie));
        var vm = Rejouer(saisie);
        Assert.True(vm.EstCalcule, vm.MessageEtat);
        var net = vm.Resultat!.Ligne(ClesResultat.ImpotNet).Valeur;
        var resultat = racine.GetProperty("Resultat");
        Assert.Equal(Page(resultat, "IINETIR"), Math.Max(0m, net));
        Assert.Equal(Page(resultat, "IRESTIR"), Math.Min(0m, net));
    }

    [Fact]
    public void Les_golden_choisis_couvrent_les_familles_demandees()
    {
        var cas = CasChoisis.ToList();
        Assert.True(cas.Count >= 8);
        Assert.Equal(cas.Count, cas.Distinct(StringComparer.Ordinal).Count());
        var saisies = cas.Select(c =>
        {
            using var d = Lire(c);
            return d.RootElement.GetProperty("Saisie").Clone();
        }).ToList();
        Assert.Contains(saisies, s => !ACouple(s) && s.TryGetProperty("1AJ", out _));
        Assert.Contains(saisies, s => ACouple(s) && s.TryGetProperty("0CF", out _));
        Assert.Contains(saisies, s => s.TryGetProperty("1AS", out _));
        Assert.Contains(saisies, s => s.TryGetProperty("2OP", out _));
        Assert.Contains(saisies, s => s.TryGetProperty("2DC", out _) && !s.TryGetProperty("2OP", out _));
        Assert.Contains(saisies, s => s.TryGetProperty("4BE", out _));
        Assert.Contains(saisies, s => s.TryGetProperty("4BA", out _));
        Assert.Contains(saisies, s => s.TryGetProperty("7DB", out _) || s.TryGetProperty("7GA", out _));
        Assert.Contains(saisies, s => s.TryGetProperty("8HW", out _) || s.TryGetProperty("8HX", out _));
        Assert.Contains(cas, c =>
        {
            using var d = Lire(c);
            return Page(d.RootElement.GetProperty("Resultat"), "IRESTIR") < 0m;
        });
    }

    [Theory]
    [MemberData(nameof(Tous))]
    public void Le_ViewModel_donne_comme_le_moteur_appele_sur_la_conversion_de_reference(string cas)
    {
        using var document = Lire(cas);
        var saisie = document.RootElement.GetProperty("Saisie");
        if (!AAnnees(saisie))
        {
            return;
        }

        var vm = Rejouer(saisie);
        ResultatImpotFoyer? attendu = null;
        try
        {
            attendu = ImpotFoyer.Calculer(SaisieCases.Construire(saisie), Outils.Parametres);
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            // Saisie refusée par le moteur (ou hors périmètre de la conversion) : le ViewModel ne doit afficher aucun résultat.
        }

        if (attendu is null)
        {
            Assert.False(vm.EstCalcule);
            Assert.Null(vm.Resultat);
            return;
        }

        Assert.True(vm.EstCalcule, vm.MessageEtat);
        Assert.Equal(attendu.ImpotNet, vm.Resultat!.Ligne(ClesResultat.ImpotNet).Valeur);
        Assert.Equal(attendu.RfrRetenu, vm.Resultat.Ligne(ClesResultat.Rfr).Valeur);
        Assert.Equal(attendu.PrelevementSource!.TauxFoyer.Taux, vm.Resultat.Ligne(ClesResultat.TauxPas).Valeur);
        Assert.Equal(attendu.RevenuImposable.RevenuImposable, vm.Resultat.Ligne(ClesResultat.RevenuNetImposable).Valeur);
        Assert.Equal(attendu.PrelevementSource.Regularisation.MontantAPayer, vm.Resultat.Ligne(ClesResultat.MontantAPayer).Valeur);
    }

    [Fact]
    public void Presque_tous_les_golden_J8_sont_rejoues_et_calcules_par_le_ViewModel()
    {
        var rejoues = 0;
        var calcules = 0;
        foreach (var fichier in Directory.EnumerateFiles(Dossier, "simulateur-j8-*.json"))
        {
            using var d = JsonDocument.Parse(File.ReadAllText(fichier));
            var saisie = d.RootElement.GetProperty("Saisie");
            if (!AAnnees(saisie))
            {
                continue;
            }

            rejoues++;
            calcules += Rejouer(saisie).EstCalcule ? 1 : 0;
        }

        // Les seuls golden sans résultat sont les refus du simulateur (V75a, V75b) : le moteur et le ViewModel les refusent aussi.
        Assert.True(rejoues >= 120, $"rejoués : {rejoues}");
        Assert.Equal(rejoues - 2, calcules);
    }

    [Fact]
    public void Tous_les_golden_J8_sont_presents_et_fictifs()
    {
        var fichiers = Directory.EnumerateFiles(Dossier, "simulateur-j8-*.json").ToList();
        Assert.True(fichiers.Count >= 120);
        foreach (var f in fichiers)
        {
            using var d = JsonDocument.Parse(File.ReadAllText(f));
            Assert.True(d.RootElement.GetProperty("FoyerFictif").GetBoolean(), f);
        }
    }
}
