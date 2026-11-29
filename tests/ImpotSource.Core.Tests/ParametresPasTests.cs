using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>Invariants de <see cref="ParametresPas"/> et de <see cref="GrilleTauxNeutre"/> construits à la main (J7).</summary>
public class ParametresPasTests
{
    private static readonly SourceFiscale Src = new("revenus 2025 / imposition 2026", "test J7", "2026-11-28");

    private static ParametreFiscal P(decimal v) => new(v, Src);

    private static LigneGrille L(decimal borne, decimal taux) => new(borne, taux);

    private static GrilleTauxNeutre Grille(ZoneGrille zone, string date, params LigneGrille[] lignes)
        => new(zone, DateOnly.ParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), lignes, Src);

    private static GrilleTauxNeutre[] Grilles()
        => Enum.GetValues<ZoneGrille>().Select(z => Grille(z, "2026-01-01", L(0m, 0m), L(1000m, 0.01m), L(2000m, 0.02m))).ToArray();

    private static ParametresPas Construire(
        decimal decTaux = 1m, decimal decNum = 0m, decimal nul = 29_310m, decimal modulation = 0.05m, decimal pondNum = 2m, decimal pondDen = 3m,
        decimal mensuel = 12m, decimal trimestriel = 4m, decimal decAcomptes = 0m, decimal seuil = 5m, IReadOnlyList<GrilleTauxNeutre>? grilles = null)
        => new(P(decTaux), P(decNum), P(nul), P(modulation), P(pondNum), P(pondDen), P(mensuel), P(trimestriel), P(decAcomptes), P(seuil), grilles ?? Grilles());

    [Fact]
    public void Parametres_valides_acceptes()
    {
        var p = Construire();
        Assert.Equal(1m, p.ArrondiTauxDecimales.Valeur);
        Assert.Equal(29_310m, p.SeuilTauxNulParPart.Valeur);
        Assert.Equal(3, p.Grilles.Count);
    }

    [Fact]
    public void Parametres_incoherents_rejetes()
    {
        Assert.ThrowsAny<ArgumentException>(() => Construire(decTaux: -1m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(decTaux: 1.5m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(decNum: 7m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(decAcomptes: -1m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(nul: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(modulation: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(modulation: 1m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(pondNum: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(pondNum: 3m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(pondNum: 2.5m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(pondDen: 2.5m, pondNum: 1m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(mensuel: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(trimestriel: 0.5m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(seuil: 0m));
    }

    [Fact]
    public void Parametre_nul_rejete()
    {
        Assert.Throws<ArgumentNullException>(() => new ParametresPas(null!, P(0m), P(29_310m), P(0.05m), P(2m), P(3m), P(12m), P(4m), P(0m), P(5m), Grilles()));
        Assert.Throws<ArgumentNullException>(() => new ParametresPas(P(1m), P(0m), P(29_310m), P(0.05m), P(2m), P(3m), P(12m), P(4m), P(0m), P(5m), null!));
    }

    [Fact]
    public void Grilles_manquantes_ou_en_double_rejetees()
    {
        var sansGuyane = Grilles().Where(g => g.Zone != ZoneGrille.GuyaneMayotte).ToArray();
        var ex = Assert.Throws<ArgumentException>(() => Construire(grilles: sansGuyane));
        Assert.Contains("GuyaneMayotte", ex.Message, StringComparison.Ordinal);
        var doublon = Grilles().Append(Grille(ZoneGrille.Metropole, "2026-01-01", L(0m, 0m), L(1500m, 0.01m))).ToArray();
        Assert.Throws<ArgumentException>(() => Construire(grilles: doublon));
        Assert.Throws<ArgumentException>(() => Construire(grilles: Array.Empty<GrilleTauxNeutre>()));
        Assert.Throws<ArgumentException>(() => Construire(grilles: Grilles().Append(null!).ToArray()));
    }

    [Fact]
    public void Grille_valide_acceptee_et_lignes_en_lecture_seule()
    {
        var g = Grille(ZoneGrille.Metropole, "2026-05-01", L(0m, 0m), L(1635m, 0.005m), L(55558m, 0.43m));
        Assert.Equal(3, g.Lignes.Count);
        Assert.Equal(new DateOnly(2026, 5, 1), g.ApplicableDepuis);
        Assert.Throws<NotSupportedException>(() => ((IList<LigneGrille>)g.Lignes).Add(L(60000m, 0.44m)));
    }

    [Fact]
    public void Grille_incoherente_rejetee()
    {
        Assert.Throws<ArgumentException>(() => Grille(ZoneGrille.Metropole, "2026-01-01"));
        Assert.Throws<ArgumentException>(() => Grille(ZoneGrille.Metropole, "2026-01-01", L(0m, 0m)));
        Assert.Throws<ArgumentException>(() => Grille(ZoneGrille.Metropole, "2026-01-01", L(100m, 0m), L(1000m, 0.01m)));
        Assert.Throws<ArgumentException>(() => Grille(ZoneGrille.Metropole, "2026-01-01", L(0m, 0.01m), L(1000m, 0.02m)));
        Assert.Throws<ArgumentException>(() => Grille(ZoneGrille.Metropole, "2026-01-01", L(0m, 0m), L(2000m, 0.01m), L(1000m, 0.02m)));
        Assert.Throws<ArgumentException>(() => Grille(ZoneGrille.Metropole, "2026-01-01", L(0m, 0m), L(1000m, 0.01m), L(2000m, 0.01m)));
        Assert.Throws<ArgumentException>(() => Grille(ZoneGrille.Metropole, "2026-01-01", L(0m, 0m), L(1000m, 1m)));
        Assert.Throws<ArgumentException>(() => Grille(ZoneGrille.Metropole, "2026-01-01", L(0m, 0m), L(1000m, -0.01m)));
        Assert.Throws<ArgumentException>(() => Grille(ZoneGrille.Metropole, "2026-01-01", L(0m, 0m), null!));
        Assert.Throws<ArgumentException>(() => new GrilleTauxNeutre((ZoneGrille)99, new DateOnly(2026, 1, 1), new[] { L(0m, 0m), L(1m, 0.1m) }, Src));
        Assert.Throws<ArgumentNullException>(() => new GrilleTauxNeutre(ZoneGrille.Metropole, new DateOnly(2026, 1, 1), null!, Src));
        Assert.Throws<ArgumentNullException>(() => new GrilleTauxNeutre(ZoneGrille.Metropole, new DateOnly(2026, 1, 1), new[] { L(0m, 0m), L(1m, 0.1m) }, null!));
    }

    [Fact]
    public void Parametres_du_foyer_exposent_le_pas()
    {
        var f = FabriqueParametres.Foyer(2025);
        var sans = new ParametresFoyer(f.Impot, f.RevenuImposable, f.Cehr, f.Cdhr, f.Categories, f.ReductionsCredits);
        Assert.Null(sans.Pas);
        Assert.NotNull(f.Pas);
    }
}
