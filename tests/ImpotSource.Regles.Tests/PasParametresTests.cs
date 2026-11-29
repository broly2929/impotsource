using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Valeurs et sources des paramètres 2025 du prélèvement à la source (jalon J7, fiche J7, D21).</summary>
public class PasParametresTests
{
    private static readonly Regex FormatDate = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant);
    private const string Mill = "revenus 2025 / imposition 2026";

    private static void SourceComplete(string nom, SourceFiscale s, params string[] fragments)
    {
        Assert.Equal(Mill, s.Millesime);
        Assert.False(string.IsNullOrWhiteSpace(s.Reference), nom);
        Assert.Matches(FormatDate, s.DateVerification);
        Assert.True(DateOnly.TryParseExact(s.DateVerification, "yyyy-MM-dd", out _), nom);
        Assert.Equal("2026-11-28", s.DateVerification);
        Assert.DoesNotContain("BOFiP", s.Reference, StringComparison.Ordinal);
        foreach (var f in fragments)
        {
            Assert.Contains(f, s.Reference, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Arrondis_valeurs_et_sources()
    {
        var p = FabriqueParametres.Pas(2025);
        Assert.Equal(1m, p.ArrondiTauxDecimales.Valeur);
        Assert.Equal(0m, p.ArrondiNumerateurDecimales.Valeur);
        Assert.Equal(0m, p.ArrondiAcomptesDecimales.Valeur);
        SourceComplete("taux", p.ArrondiTauxDecimales.Source, "CGI art. 204 H I-3", "LEGIARTI000054373568", "0,50");
        SourceComplete("numerateur", p.ArrondiNumerateurDecimales.Source, "taux_pas.php", "simulateur officiel");
        SourceComplete("acomptes", p.ArrondiAcomptesDecimales.Source, "CGI art. 204 G", "LEGIARTI000046860858", "V82");
    }

    [Fact]
    public void Seuils_et_ponderation_valeurs_et_sources()
    {
        var p = FabriqueParametres.Pas(2025);
        Assert.Equal(29_310m, p.SeuilTauxNulParPart.Valeur);
        Assert.Equal(0.05m, p.SeuilModulationBaisse.Valeur);
        Assert.Equal(2m, p.PonderationNumerateurJanvierAout.Valeur);
        Assert.Equal(3m, p.PonderationDenominateur.Valeur);
        Assert.Equal(5m, p.SeuilVersementAcompte.Valeur);
        SourceComplete("nul", p.SeuilTauxNulParPart.Source, "CGI art. 204 H II", "LEGIARTI000054373568", "28 792");
        SourceComplete("modulation", p.SeuilModulationBaisse.Source, "CGI art. 204 J III-1", "LEGIARTI000046860839");
        SourceComplete("ponderation", p.PonderationNumerateurJanvierAout.Source, "CGI art. 204 J III-4", "2/3", "paraphrase, texte exact non relu", "à confirmer");
        SourceComplete("denominateur", p.PonderationDenominateur.Source, "CGI art. 204 J III-4", "paraphrase, texte exact non relu", "à confirmer");
        SourceComplete("seuil5", p.SeuilVersementAcompte.Source, "CGI art. 1663 C", "LEGIARTI000037985908");
    }

    [Fact]
    public void Periodicite_des_acomptes_valeurs_et_sources()
    {
        var p = FabriqueParametres.Pas(2025);
        Assert.Equal(12m, p.AcomptesParAnMensuel.Valeur);
        Assert.Equal(4m, p.AcomptesParAnTrimestriel.Valeur);
        SourceComplete("mensuel", p.AcomptesParAnMensuel.Source, "CGI art. 204 C", "LEGIARTI000046860880", "15 de chaque mois");
        SourceComplete("trimestriel", p.AcomptesParAnTrimestriel.Source, "CGI art. 204 C", "15 février");
    }

    [Fact]
    public void Six_grilles_trois_zones_deux_periodes_de_vingt_lignes()
    {
        var p = FabriqueParametres.Pas(2025);
        Assert.Equal(6, p.Grilles.Count);
        foreach (var zone in Enum.GetValues<ZoneGrille>())
        {
            var grilles = p.Grilles.Where(g => g.Zone == zone).OrderBy(g => g.ApplicableDepuis).ToArray();
            Assert.Equal(2, grilles.Length);
            Assert.Equal(new DateOnly(2026, 1, 1), grilles[0].ApplicableDepuis);
            Assert.Equal(new DateOnly(2026, 5, 1), grilles[1].ApplicableDepuis);
            Assert.All(grilles, g => Assert.Equal(20, g.Lignes.Count));
            SourceComplete("grille 2025", grilles[0].Source, "CGI art. 204 H III", "LEGIARTI000051765116");
            SourceComplete("grille LF 2026", grilles[1].Source, "CGI art. 204 H III", "LEGIARTI000054373568", "2026-103", "art. 4 I.C", "art. 4 II.B", "V81");
        }
    }

    [Theory]
    [InlineData(ZoneGrille.Metropole, 2, 2025, 1635, 0.005)]
    [InlineData(ZoneGrille.Metropole, 8, 2025, 2315, 0.053)]
    [InlineData(ZoneGrille.Metropole, 20, 2025, 55558, 0.43)]
    [InlineData(ZoneGrille.GuadeloupeMartiniqueReunion, 2, 2025, 1875, 0.005)]
    [InlineData(ZoneGrille.GuyaneMayotte, 2, 2025, 2008, 0.005)]
    [InlineData(ZoneGrille.GuyaneMayotte, 20, 2025, 64341, 0.43)]
    public void Grille_LF_2026_lignes_du_texte_de_loi(ZoneGrille zone, int numero, int millesime, decimal borne, decimal taux)
    {
        var grille = FabriqueParametres.Pas(millesime).Grilles.Single(g => g.Zone == zone && g.ApplicableDepuis == new DateOnly(2026, 5, 1));
        var ligne = grille.Lignes[numero - 1];
        Assert.Equal(borne, ligne.Borne);
        Assert.Equal(taux, ligne.Taux);
    }

    [Theory]
    [InlineData(ZoneGrille.Metropole, 2, 1620, 0.005)]
    [InlineData(ZoneGrille.Metropole, 20, 55062, 0.43)]
    [InlineData(ZoneGrille.GuadeloupeMartiniqueReunion, 2, 1858, 0.005)]
    [InlineData(ZoneGrille.GuyaneMayotte, 2, 1990, 0.005)]
    public void Grille_2025_lignes_du_texte_de_loi(ZoneGrille zone, int numero, decimal borne, decimal taux)
    {
        var grille = FabriqueParametres.Pas(2025).Grilles.Single(g => g.Zone == zone && g.ApplicableDepuis == new DateOnly(2026, 1, 1));
        Assert.Equal(0m, grille.Lignes[0].Borne);
        Assert.Equal(0m, grille.Lignes[0].Taux);
        Assert.Equal(borne, grille.Lignes[numero - 1].Borne);
        Assert.Equal(taux, grille.Lignes[numero - 1].Taux);
    }

    [Fact]
    public void Millesime_sans_parametres_rejete()
        => Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Pas(2019));

    [Fact]
    public void Le_taux_des_prelevements_sociaux_fonciers_n_est_pas_duplique()
    {
        var f = FabriqueParametres.Foyer(2025);
        Assert.NotNull(f.Pas);
        var ps = f.Categories.PrelevementsSociaux;
        Assert.Equal(0.172m, ps.TauxCsgRevenusFonciers.Valeur + ps.TauxCrds.Valeur + ps.TauxSolidarite.Valeur);
    }
}
