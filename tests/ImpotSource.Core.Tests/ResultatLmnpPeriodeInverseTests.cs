using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Jalon J20 : une fin de période de location antérieure au début est refusée avec un message explicite ; fin = début est admis (un jour loué).</summary>
public class ResultatLmnpPeriodeInverseTests
{
    private static DateOnly D(int a, int m, int j) => new(a, m, j);

    private static ExerciceBienMeuble Ex(DateOnly debut, DateOnly fin, string? libelle = null)
        => new("A", 1000m, 0m, [], [], false, debut, fin, null, libelle);

    [Fact]
    public void Une_fin_egale_au_debut_est_admise_et_compte_un_jour_loue()
    {
        var bien = new BienMeuble("A", "Bien A", TitulaireLmnp.Declarant1, 0m, [new Immobilisation("Construction", NatureImmobilisation.Construction, 73000m, 20, D(2020, 1, 1))]);
        var r = CalculResultatLmnp.Calculer([bien], OptionFraisAcquisition.Incorporation, 2025, [Ex(D(2025, 6, 1), D(2025, 6, 1))], false);
        Assert.Equal(1, r.Biens[0].JoursLoues);
    }

    [Fact]
    public void Une_fin_la_veille_du_debut_est_refusee_avec_le_libelle_du_bien_et_les_deux_dates()
    {
        var e = Assert.Throws<ArgumentException>(() => Ex(D(2025, 6, 1), D(2025, 5, 31), "Studio"));
        Assert.StartsWith("La fin de la période de location du bien « Studio » (2025-05-31) est antérieure à son début (2025-06-01).", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_libelle_le_message_cite_l_identifiant_du_bien()
    {
        var e = Assert.Throws<ArgumentException>(() => Ex(D(2025, 6, 1), D(2025, 5, 31)));
        Assert.StartsWith("La fin de la période de location du bien « A » (2025-05-31) est antérieure à son début (2025-06-01).", e.Message, StringComparison.Ordinal);
    }
}
