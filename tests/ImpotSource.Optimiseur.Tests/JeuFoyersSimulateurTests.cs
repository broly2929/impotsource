using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Core.Tests;
using ImpotSource.Optimiseur;

namespace ImpotSource.Optimiseur.Tests;

/// <summary>
/// Le jeu <c>tools/simulateur/foyers/optimiseur.json</c> (campagne J9, soumis au simulateur officiel) doit contenir EXACTEMENT les saisies que l'optimiseur produit :
/// chaque foyer est comparé à la variante (ou au point d'effet marginal) de même identifiant, calculée sur la situation saisie de son cas « Base ».
/// </summary>
public class JeuFoyersSimulateurTests
{
    private static readonly string Chemin = Path.Combine(AppContext.BaseDirectory, "Foyers", "optimiseur.json");

    private static List<JsonElement> Foyers() => JsonDocument.Parse(File.ReadAllText(Chemin)).RootElement.GetProperty("Foyers").EnumerateArray().ToList();

    internal static AlternativesSaisies Alternatives(JsonElement foyer)
    {
        if (!foyer.TryGetProperty("Alternatives", out var a))
        {
            return new AlternativesSaisies();
        }

        decimal? Nombre(string cle) => a.TryGetProperty(cle, out var v) ? v.GetDecimal() : null;
        ResultatReel2044? reel = null;
        if (a.TryGetProperty("ResultatReelFoncier", out var r))
        {
            reel = new ResultatReel2044(SaisieCases.Cle(r, "Case4BA"), SaisieCases.Cle(r, "Case4BB"), SaisieCases.Cle(r, "Case4BC"), SaisieCases.Cle(r, "Case4BD"));
        }

        return new AlternativesSaisies(Nombre("FraisReelsDeclarant1"), Nombre("FraisReelsDeclarant2"), Nombre("RecettesMicroFoncier"), reel);
    }

    internal static Variante Trouver(ResultatOptimisation r, string identifiant) =>
        r.Variantes.Concat(r.EffetsMarginaux.SelectMany(e => e.Points.Select(p => p.Variante))).Single(v => v.Identifiant == identifiant);

    [Fact]
    public void Tous_les_foyers_sont_fictifs_avec_annee_de_naissance_et_cas_uniques()
    {
        var foyers = Foyers();
        Assert.True(foyers.Count >= 5);
        Assert.All(foyers, f => Assert.True(f.GetProperty("FoyerFictif").GetBoolean()));
        Assert.All(foyers, f => Assert.True(f.GetProperty("Saisie").TryGetProperty("0DA", out _)));
        Assert.Equal(foyers.Count, foyers.Select(f => f.GetProperty("Cas").GetString()).Distinct(StringComparer.Ordinal).Count());
        Assert.All(foyers, f => Assert.Contains(foyers, b => b.GetProperty("Cas").GetString() == f.GetProperty("Base").GetString()));
    }

    [Fact]
    public void Chaque_foyer_du_jeu_est_exactement_la_variante_de_l_optimiseur()
    {
        var foyers = Foyers();
        foreach (var f in foyers)
        {
            var cas = f.GetProperty("Cas").GetString()!;
            var saisieBase = foyers.Single(b => b.GetProperty("Cas").GetString() == f.GetProperty("Base").GetString()).GetProperty("Saisie");
            var r = Outils.Optimiser(SaisieCases.Construire(saisieBase), Alternatives(f));
            var variante = Trouver(r, f.GetProperty("Variante").GetString()!);
            var refusAdmis = f.TryGetProperty("RefusAdmis", out var ra) && ra.GetBoolean();
            if (refusAdmis)
            {
                Assert.False(variante.Calculable, cas);
                continue;
            }

            Assert.True(variante.Calculable, cas);
            var attendu = SaisieCases.Construire(f.GetProperty("Saisie"));
            var produit = variante.Foyer!;
            Assert.Equal(attendu.Situation, produit.Situation);
            Assert.Equal(attendu.Declarant1, produit.Declarant1);
            Assert.Equal(attendu.Declarant2, produit.Declarant2);
            Assert.Equal(attendu.Capitaux, produit.Capitaux);
            Assert.Equal(attendu.PlusValues, produit.PlusValues);
            Assert.Equal(attendu.Fonciers, produit.Fonciers);
            Assert.Equal(attendu.ReductionsCredits, produit.ReductionsCredits);
            Assert.Equal(attendu.PrelevementSource, produit.PrelevementSource);
            Assert.Equal(attendu.Charges?.PerDeclarant1, produit.Charges?.PerDeclarant1);
            Assert.Equal(attendu.Charges?.PerDeclarant2, produit.Charges?.PerDeclarant2);
            Assert.Equal(attendu.Charges?.Mutualisation ?? false, produit.Charges?.Mutualisation ?? false);
            Assert.True(Outils.TraceMoteur(ImpotFoyer.Calculer(attendu, Outils.Params)).SequenceEqual(variante.Trace), cas);
        }
    }

    [Fact]
    public void Le_jeu_couvre_les_leviers_de_l_optimiseur()
    {
        var variantes = Foyers().Select(f => f.GetProperty("Variante").GetString()!).ToList();
        Assert.Contains(variantes, v => v.Contains("FR1:reels", StringComparison.Ordinal));
        Assert.Contains(variantes, v => v.Contains("2OP:oui", StringComparison.Ordinal));
        Assert.Contains(variantes, v => v.Contains("FONC:reel", StringComparison.Ordinal));
        Assert.Contains(variantes, v => v.StartsWith("marginal:DONS:", StringComparison.Ordinal));
        Assert.Contains(variantes, v => v.StartsWith("marginal:PER1:", StringComparison.Ordinal));
        Assert.Contains(variantes, v => v.Contains("FR1:reels|FR2:reels|2OP:oui|FONC:reel", StringComparison.Ordinal));
    }

    [Fact]
    public void Les_effets_marginaux_du_jeu_sont_au_plafond_disponible_lu_dans_le_moteur()
    {
        var foyers = Foyers();
        foreach (var (levier, plafond) in new[] { ("DONS", "OPT4a"), ("PER1", "OPT5a") })
        {
            var f = foyers.Single(x => x.GetProperty("Cas").GetString() == plafond);
            var effet = Outils.Optimiser(SaisieCases.Construire(f.GetProperty("Saisie"))).EffetsMarginaux.Single(e => e.Levier == levier);
            Assert.Contains(foyers, x => x.GetProperty("Variante").GetString() == $"marginal:{levier}:+{effet.PlafondDisponible:0}");
        }
    }
}
