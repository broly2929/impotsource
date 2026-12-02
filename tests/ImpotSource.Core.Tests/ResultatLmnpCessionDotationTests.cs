using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Jalon J20, V123 : dotation de l'exercice de cession prorata temporis (BOI-BIC-AMT-20-10-20120912 § 250, al. 1 : amortissement de la période d'utilisation jusqu'à la date de cession). Jour de
/// cession non compté (convention de V105, comme une sortie), dénominateur 365 / 366. La VNC à la date de cession n'est pas une charge du résultat (plus-value hors périmètre : V128). Foyers fictifs.
/// </summary>
public class ResultatLmnpCessionDotationTests
{
    private static DateOnly D(int a, int m, int j) => new(a, m, j);

    /// <summary>Construction de 60 000 sur 20 ans mise en service le 2020-01-01 : dotation annuelle 3 000, cumul au 31/12/2024 = 15 000.</summary>
    private static BienMeuble Bien(params Immobilisation[] autres)
        => new("A", "Bien A", TitulaireLmnp.Declarant1, 0m, [new Immobilisation("Construction", NatureImmobilisation.Construction, 60000m, 20, D(2020, 1, 1)), .. autres]);

    private static Immobilisation Mobilier(DateOnly miseEnService, DateOnly? sortie = null) => new("Mobilier", NatureImmobilisation.Mobilier, 1000m, 10, miseEnService, sortie);

    private static ExerciceBienMeuble Ex(DateOnly cession, DateOnly? debut = null, DateOnly? fin = null, params AmortissementDiffere[] differes)
        => new("A", 10000m, 0m, [new ChargeLmnp("charge", NatureChargeLmnp.AutresChargesExternes, 2000m)], differes, false, debut, fin, cession);

    private static ResultatLmnpReel Calcul(BienMeuble bien, ExerciceBienMeuble exercice)
        => CalculResultatLmnp.Calculer([bien], OptionFraisAcquisition.Incorporation, 2025, [exercice], false);

    [Fact]
    public void La_dotation_de_l_exercice_de_cession_est_calculee_jusqu_a_la_veille_de_la_cession()
    {
        // Cession le 2025-03-15 : 31 + 28 + 14 = 73 jours ; 60 000 × 73 / (20 × 365) = 600 (cas C17).
        var r = Calcul(Bien(), Ex(D(2025, 3, 15), differes: new AmortissementDiffere(2023, 1000m)));
        var b = r.Biens[0];
        Assert.Equal(600m, b.Dotation);
        Assert.Equal(7400m, b.ResultatFiscal);
        Assert.Equal(15600m, b.CumulPratique);
        Assert.Equal(14600m, b.CumulAdmis);
        Assert.Equal(73, r.Amortissements.Biens[0].Immobilisations[0].Jours);
        Assert.Equal(7400m, r.Liasses[0].Exactes.ResultatFiscal);
    }

    [Fact]
    public void Le_jour_de_cession_n_est_pas_compte_bornes_du_premier_et_du_dernier_jour()
    {
        Assert.Equal(0m, Calcul(Bien(), Ex(D(2025, 1, 1))).Biens[0].Dotation);
        Assert.Equal(60000m * 364m / (20m * 365m), Calcul(Bien(), Ex(D(2025, 12, 31))).Biens[0].Dotation);
    }

    [Fact]
    public void La_vnc_a_la_cession_n_est_pas_une_charge_du_resultat_et_la_trace_le_dit()
    {
        var r = Calcul(Bien(Mobilier(D(2020, 1, 1))), Ex(D(2025, 3, 15)));
        Assert.Equal(0m, r.Biens[0].VncSorties);
        Assert.Equal(0m, r.Amortissements.VncSorties);
        Assert.Equal(0m, r.Liasses[0].Exactes.VncSorties);
        Assert.Equal(2000m, r.Biens[0].AutresCharges);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("VNC à la cession : hors résultat (plus-value hors périmètre)", StringComparison.Ordinal));
        Assert.DoesNotContain(r.Trace, l => l.Code == CodesTrace.LmnpResVncSorties);
        // Le mobilier (1 000 sur 10 ans, 100 par an) est amorti lui aussi jusqu'à la veille de la cession : 1 000 × 73 / (10 × 365) = 20.
        Assert.Equal(620m, r.Biens[0].Dotation);
    }

    [Fact]
    public void Un_composant_sorti_avant_la_cession_garde_sa_sortie_et_sa_vnc_en_charge()
    {
        var r = Calcul(Bien(Mobilier(D(2020, 1, 1), D(2025, 2, 1))), Ex(D(2025, 3, 15)));
        var mobilier = r.Amortissements.Biens[0].Immobilisations[1];
        Assert.Equal(31, mobilier.Jours);
        Assert.Equal(1000m - (500m + 1000m * 31m / 3650m), r.Biens[0].VncSorties, 20);
        Assert.Contains(r.Trace, l => l.Code == CodesTrace.LmnpResVncSorties);
    }

    [Fact]
    public void Un_composant_dont_la_sortie_est_posterieure_a_la_cession_est_amorti_jusqu_a_la_cession_sans_vnc_en_charge()
    {
        var r = Calcul(Bien(Mobilier(D(2020, 1, 1), D(2025, 6, 1))), Ex(D(2025, 3, 15)));
        Assert.Equal(73, r.Amortissements.Biens[0].Immobilisations[1].Jours);
        Assert.Equal(0m, r.Biens[0].VncSorties);
    }

    [Fact]
    public void Une_immobilisation_mise_en_service_a_partir_de_la_cession_est_exclue_de_l_exercice()
    {
        // Attendu modifié en J21 (V130) : l'immobilisation n'apparaît plus (auparavant une ligne à 0 jour et à dotation nulle, avec augmentation et diminution dans la 2033-C).
        var r = Calcul(Bien(Mobilier(D(2025, 3, 15))), Ex(D(2025, 3, 15)));
        Assert.Single(r.Amortissements.Biens[0].Immobilisations);
        Assert.Equal(0m, r.Biens[0].VncSorties);
        Assert.Equal(0m, r.Amortissements.Totaux.AutresImmobilisationsCorporelles.Augmentations);
        var apres = Calcul(Bien(Mobilier(D(2025, 3, 16))), Ex(D(2025, 3, 15)));
        Assert.Single(apres.Amortissements.Biens[0].Immobilisations);
        var veille = Calcul(Bien(Mobilier(D(2025, 3, 14))), Ex(D(2025, 3, 15)));
        Assert.Equal(1, veille.Amortissements.Biens[0].Immobilisations[1].Jours);
    }

    [Fact]
    public void La_periode_de_location_retenue_pour_la_limite_s_arrete_a_la_veille_de_la_cession()
    {
        Assert.Equal(73, Calcul(Bien(), Ex(D(2025, 3, 15))).Biens[0].JoursLoues);
        Assert.Equal(73, Calcul(Bien(), Ex(D(2025, 3, 15), fin: D(2025, 12, 31))).Biens[0].JoursLoues);
        Assert.Equal(42, Calcul(Bien(), Ex(D(2025, 3, 15), debut: D(2025, 2, 1))).Biens[0].JoursLoues);
        Assert.Equal(10, Calcul(Bien(), Ex(D(2025, 3, 15), fin: D(2025, 1, 10))).Biens[0].JoursLoues);
        // Toute la dotation de la période d'utilisation est dans la période de location : aucune fraction hors limite.
        Assert.Equal(0m, Calcul(Bien(), Ex(D(2025, 3, 15))).Biens[0].DotationHorsLimite);
    }
}
