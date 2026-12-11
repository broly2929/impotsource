using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Plafonnement du quotient familial (J52, passe 2b) : la somme des plafonds est arrondie à l'euro (0,50 compté pour 1) avant la soustraction ; BOI-IR-LIQ-20-20-20 § 20 et exemple § 40 ;
/// sondes AQ0 (2024) et BQ0 (2025). Une ligne de trace n'est émise que si la somme n'est pas entière.
/// </summary>
public class QuotientFamilialPlafondArrondiTests
{
    private static ResultatImpotFoyer Calcul(int millesime, int ch, int salaire)
    {
        var s = JsonDocument.Parse($$"""{"Situation":"C","0DA":1985,"0CH":{{ch}},"1AJ":{{salaire}}}""").RootElement;
        return ImpotFoyer.Calculer(SaisieCases.Construire(s, millesime), FabriqueParametres.Foyer(millesime));
    }

    [Theory]
    [InlineData(2024, 1, 214426, 65837)]
    [InlineData(2025, 1, 214556, 65620)]
    [InlineData(2024, 2, 214426, 64942)]
    [InlineData(2025, 2, 214555, 64717)]
    public void Droits_simples_du_simulateur(int millesime, int ch, int salaire, int droits)
        => Assert.Equal(droits, Calcul(millesime, ch, salaire).Impot.QuotientFamilial.ImpotBrut);

    [Theory]
    [InlineData(2024, 1, 214426, 895.5, 896)]
    [InlineData(2025, 1, 214556, 903.5, 904)]
    public void Somme_des_plafonds_fractionnaire_arrondie_avec_une_ligne_de_trace_sourcee(int millesime, int ch, int salaire, double somme, int arrondie)
    {
        var q = Calcul(millesime, ch, salaire).Impot.QuotientFamilial;
        Assert.Equal((decimal)somme, q.Plafond);
        var ligne = Assert.Single(q.Trace, l => l.Libelle.Contains("somme des plafonds arrondie", StringComparison.Ordinal));
        Assert.Equal(arrondie, ligne.Montant);
        Assert.Contains("BOI-IR-LIQ-20-20-20", ligne.Reference, StringComparison.Ordinal);
        Assert.Contains("§ 20", ligne.Reference, StringComparison.Ordinal);
        Assert.Contains("§ 40", ligne.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Somme_des_plafonds_entiere_aucune_ligne_d_arrondi()
    {
        var q = Calcul(2024, 2, 214426).Impot.QuotientFamilial;
        Assert.DoesNotContain(q.Trace, l => l.Libelle.Contains("somme des plafonds arrondie", StringComparison.Ordinal));
    }
}
