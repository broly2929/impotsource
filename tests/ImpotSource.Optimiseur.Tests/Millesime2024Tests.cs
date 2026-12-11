using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Optimiseur;
using ImpotSource.Regles;

namespace ImpotSource.Optimiseur.Tests;

/// <summary>
/// L'optimiseur sur le millésime revenus 2024 / imposition 2025 (J52 passe 2c, D62) : il n'a aucune règle propre au millésime, il lit les paramètres qu'on lui passe.
/// La comparaison rattachement / pension / aucun des deux est confrontée, sans tolérance, à l'impôt (IRTOTAL) du simulateur officiel des revenus 2024
/// (golden <c>simulateur-j52-AR*.json</c>, foyers fictifs) ; plafond de la pension 2024 : 6 794 €. Les totaux de la comparaison sont les impôts dus plus les prélèvements
/// sociaux dus, nuls dans ces foyers sans revenu du patrimoine.
/// </summary>
public class Millesime2024Tests
{
    private static readonly ParametresFoyer Params2024 = FabriqueParametres.Foyer(2024);

    private static readonly string Dossier = Path.Combine(AppContext.BaseDirectory, "Golden2024");

    private static decimal ImpotOfficiel(string cas)
    {
        var racine = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, $"simulateur-j52-{cas}.json"))).RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean(), cas);
        Assert.Equal("revenus 2024 / imposition 2025", racine.GetProperty("Millesime").GetString());
        return racine.GetProperty("Resultat").GetProperty("IRTOTAL").GetDecimal();
    }

    private static Foyer Parents()
        => new(
            new SituationFoyer(SituationFamiliale.Marie), new RevenusPersonne(Salaires: 40_000m), new RevenusPersonne(Salaires: 30_000m),
            reductionsCredits: new ReductionsCreditsFoyer(Case0DA: 1975, Case0DB: 1977));

    private static EnfantRattache Enfant() => new(SituationRattache.CelibataireSansEnfant, 2004, revenus: new RevenusPersonne(Salaires: 8_000m));

    private static ResultatComparaisonRattachement Comparer(decimal? pension, ParametresFoyer p)
        => ComparaisonRattachement.Comparer(new EntreeComparaisonRattachement(Parents(), Enfant(), pension), p);

    private static OptionRattachement Option(ResultatComparaisonRattachement r, string code) => r.Options.Single(o => o.Code == code);

    [Fact]
    public void Les_golden_AR_2024_sont_presents()
    {
        foreach (var cas in new[] { "AR02", "AR10", "AR11a", "AR11b", "AR11c", "AR12a", "AR12b", "AR12c" })
        {
            Assert.True(File.Exists(Path.Combine(Dossier, $"simulateur-j52-{cas}.json")), cas);
        }
    }

    [Fact]
    public void Pension_6855_saisie__les_trois_options_egalent_le_simulateur_2024_et_la_pension_deduite_est_plafonnee_a_6794()
    {
        var r = Comparer(6_855m, Params2024);

        var a = Option(r, CodesOptionRattachement.Rattachement);
        Assert.True(a.Calculable, a.Motif);
        Assert.Equal(ImpotOfficiel("AR02"), a.TotalParents);
        Assert.Equal(0m, a.TotalEnfant);

        var b = Option(r, CodesOptionRattachement.Pension);
        Assert.True(b.Calculable, b.Motif);
        Assert.Equal(6_855m, b.PensionSaisie);
        Assert.Equal(6_794m, b.PensionDeduite);
        Assert.Equal(6_794m, b.PensionPercueParEnfant);
        Assert.Equal(ImpotOfficiel("AR11a"), b.TotalParents);
        Assert.Equal(ImpotOfficiel("AR12a"), b.TotalEnfant);

        var c = Option(r, CodesOptionRattachement.AucunDesDeux);
        Assert.True(c.Calculable, c.Motif);
        Assert.Equal(ImpotOfficiel("AR10"), c.TotalParents);
        Assert.Equal(ImpotOfficiel("AR12a"), c.TotalEnfant);

        Assert.Equal(new[] { CodesOptionRattachement.Pension }, r.OptionsAuTotalLePlusBas);
    }

    [Fact]
    public void Pension_au_dessus_du_plafond_8000__parents_egaux_a_AR11c_et_enfant_nul_comme_AR12b()
    {
        // Le simulateur (AR12b) reçoit 6 855 en 1AO ; l'optimiseur y met la pension déduite, 6 794 : l'impôt de l'enfant est nul dans les deux cas.
        var b = Option(Comparer(8_000m, Params2024), CodesOptionRattachement.Pension);
        Assert.Equal(8_000m, b.PensionSaisie);
        Assert.Equal(6_794m, b.PensionDeduite);
        Assert.Equal(ImpotOfficiel("AR11c"), b.TotalParents);
        Assert.Equal(ImpotOfficiel("AR12b"), b.TotalEnfant);
    }

    [Fact]
    public void Pension_sous_le_plafond_4000__parents_egaux_a_AR11b_et_enfant_nul_comme_AR12c()
    {
        var b = Option(Comparer(4_000m, Params2024), CodesOptionRattachement.Pension);
        Assert.Equal(4_000m, b.PensionDeduite);
        Assert.Equal(ImpotOfficiel("AR11b"), b.TotalParents);
        Assert.Equal(ImpotOfficiel("AR12c"), b.TotalEnfant);
    }

    [Fact]
    public void Les_totaux_2024_different_de_ceux_de_2025_pour_le_meme_foyer()
    {
        var a2025 = Option(Comparer(6_855m, FabriqueParametres.Foyer(2025)), CodesOptionRattachement.Pension);
        var a2024 = Option(Comparer(6_855m, Params2024), CodesOptionRattachement.Pension);
        // 3 624 : impôt officiel du golden 2025 correspondant (tests/ImpotSource.Core.Tests/Golden/2025/simulateur-j51-R11a.json, IRTOTAL), foyer R11a = AR11a en 2025.
        Assert.Equal(3_624m, a2025.TotalParents);
        Assert.Equal(3_653m, a2024.TotalParents);
        Assert.NotEqual(a2025.PensionDeduite, a2024.PensionDeduite);
    }

    [Fact]
    public void Dons__l_effet_marginal_lit_les_parametres_2024_egal_au_moteur_2024_et_different_de_2025()
    {
        var foyer = new Foyer(new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(Salaires: 60_000m));
        var options = new OptionsEffetMarginal(2_000m);
        var r2024 = Optimiseur.Optimiser(new EntreeOptimisation(foyer, new AlternativesSaisies(), options), Params2024);
        var r2025 = Optimiseur.Optimiser(new EntreeOptimisation(foyer, new AlternativesSaisies(), options), FabriqueParametres.Foyer(2025));

        var dons2024 = r2024.EffetsMarginaux.Single(e => e.Levier == "DONS");
        var dons2025 = r2025.EffetsMarginaux.Single(e => e.Levier == "DONS");
        Assert.NotEmpty(dons2024.Points);
        foreach (var p in dons2024.Points)
        {
            var moteur = ImpotFoyer.Calculer(p.Variante.Foyer!, Params2024);
            Assert.True(p.Variante.Calculable);
            Assert.Equal(moteur.ImpotNet, p.Variante.ImpotNet);
            Assert.True(Outils.TraceMoteur(moteur).SequenceEqual(p.Variante.Trace));
        }

        Assert.NotEqual(r2025.SituationSaisie.ImpotNet, r2024.SituationSaisie.ImpotNet);
        Assert.Equal(ImpotFoyer.Calculer(foyer, Params2024).ImpotNet, r2024.SituationSaisie.ImpotNet);
        Assert.Equal(ImpotFoyer.Calculer(foyer, FabriqueParametres.Foyer(2025)).ImpotNet, r2025.SituationSaisie.ImpotNet);
        Assert.NotEqual(dons2025.Points[0].Variante.ImpotNet, dons2024.Points[0].Variante.ImpotNet);
    }
}
