using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// J23d, point 2 (capture du debugger) : les frais d'acquisition passés en charge exposés par <see cref="CalculAmortissementsLmnp"/> (<c>FraisPassesEnCharge</c>)
/// doivent être ceux que <see cref="CalculResultatLmnp"/> déduit (V110 : exercice d'acquisition seulement). Bien fictif : construction 20 000 sur 20 ans, frais 4 000, exercice 2025.
/// </summary>
public class AmortissementsLmnpFraisChargeDateTests
{
    private static BienMeuble Bien(DateOnly? acquisition) => new(
        "A", "Bien A", TitulaireLmnp.Declarant1, 4000m,
        [new Immobilisation("Murs", NatureImmobilisation.Construction, 20000m, 20, new DateOnly(2025, 1, 1), null)], acquisition);

    [Theory]
    [InlineData(2024, 0)]
    [InlineData(2025, 4000)]
    [InlineData(2026, 0)]
    public void Les_frais_passes_en_charge_exposes_par_les_amortissements_sont_ceux_deduits_par_le_resultat(int annee, int attendu)
    {
        var bien = Bien(new DateOnly(annee, 6, 1));
        var amort = CalculAmortissementsLmnp.Calculer([bien], OptionFraisAcquisition.Charge, 2025);
        var res = CalculResultatLmnp.Calculer([bien], OptionFraisAcquisition.Charge, 2025, [Ex()], false);
        Assert.Equal((decimal)attendu, res.Biens[0].FraisAcquisitionEnCharge);
        Assert.Equal(res.Biens[0].FraisAcquisitionEnCharge, amort.Biens[0].FraisPassesEnCharge);
        Assert.Equal(res.Biens[0].FraisAcquisitionEnCharge, amort.FraisPassesEnCharge);
        Assert.Equal(res.Biens[0].FraisAcquisitionEnCharge, res.Amortissements.FraisPassesEnCharge);
    }

    private static ExerciceBienMeuble Ex() => new("A", 9000m, 0m, [], []);
}
