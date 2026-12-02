using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Jalon J21 (remarques du reviewer sur J20) : exercice en double avec cession, début de location à partir de la cession (refus), fin de location ramenée à la veille (trace), sortie de
/// composant le jour de la cession (V129 : absorbée par la cession), immobilisation mise en service à partir de la cession (V130 : exclue de l'exercice). Foyers fictifs.
/// Lectures V129 et V130 non sourcées (docs/fiscal/a-verifier-simulateur.md).
/// </summary>
public class ResultatLmnpFinitionsJ21Tests
{
    private static DateOnly D(int a, int m, int j) => new(a, m, j);

    private static Immobilisation Construction() => new("Construction", NatureImmobilisation.Construction, 60000m, 20, D(2020, 1, 1));

    private static Immobilisation Cuisine(DateOnly? sortie) => new("Cuisine", NatureImmobilisation.Mobilier, 5000m, 10, D(2020, 1, 1), sortie);

    private static BienMeuble Bien(params Immobilisation[] immobilisations) => new("A", "Bien A", TitulaireLmnp.Declarant1, 0m, immobilisations);

    private static ExerciceBienMeuble Ex(DateOnly? cession, DateOnly? debut = null, DateOnly? fin = null)
        => new("A", 10000m, 0m, [new ChargeLmnp("charge", NatureChargeLmnp.AutresChargesExternes, 2000m)], [], false, debut, fin, cession, "Bien A");

    private static ResultatLmnpReel Calcul(BienMeuble bien, ExerciceBienMeuble exercice)
        => CalculResultatLmnp.Calculer([bien], OptionFraisAcquisition.Incorporation, 2025, [exercice], false);

    // Point 3 : exercice en double.
    [Fact]
    public void Deux_jeux_d_exercice_du_meme_bien_avec_cession_donnent_le_message_francais_de_doublon()
    {
        var e = Assert.Throws<ArgumentException>(() => CalculResultatLmnp.Calculer(
            [Bien(Construction())], OptionFraisAcquisition.Incorporation, 2025, [Ex(D(2025, 3, 15)), Ex(D(2025, 6, 1))], false));
        Assert.Contains("plusieurs jeux de données d'exercice", e.Message, StringComparison.Ordinal);
    }

    // Point 4 : début de location à partir de la cession.
    [Fact]
    public void Un_debut_de_location_le_jour_de_la_cession_ou_apres_est_refuse_avec_un_message_explicite()
    {
        var e = Assert.Throws<ArgumentException>(() => Ex(D(2025, 3, 15), debut: D(2025, 3, 15)));
        Assert.Contains("Le début de la période de location du bien « Bien A » (2025-03-15) n'est pas antérieur à sa date de cession (2025-03-15).", e.Message, StringComparison.Ordinal);
        var apres = Assert.Throws<ArgumentException>(() => Ex(D(2025, 3, 15), debut: D(2025, 5, 1)));
        Assert.Contains("(2025-05-01) n'est pas antérieur à sa date de cession (2025-03-15).", apres.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_debut_de_location_la_veille_de_la_cession_est_admis_pour_un_jour()
    {
        var r = Calcul(Bien(Construction()), Ex(D(2025, 3, 15), debut: D(2025, 3, 14)));
        Assert.Equal(1, r.Biens[0].JoursLoues);
    }

    [Fact]
    public void Une_fin_de_location_apres_la_veille_de_la_cession_est_ramenee_a_la_veille_et_la_trace_le_dit()
    {
        var r = Calcul(Bien(Construction()), Ex(D(2025, 3, 15), fin: D(2025, 12, 31)));
        Assert.Equal(73, r.Biens[0].JoursLoues);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("fin de location saisie (2025-12-31) postérieure à la veille de la cession : ramenée au 2025-03-14", StringComparison.Ordinal));
        var implicite = Calcul(Bien(Construction()), Ex(D(2025, 3, 15)));
        Assert.Contains(implicite.Trace, l => l.Libelle.Contains("fin de location implicite (2025-12-31) postérieure à la veille de la cession : ramenée au 2025-03-14", StringComparison.Ordinal));
        var sans = Calcul(Bien(Construction()), Ex(D(2025, 3, 15), fin: D(2025, 3, 14)));
        Assert.DoesNotContain(sans.Trace, l => l.Libelle.Contains("ramenée au", StringComparison.Ordinal));
    }

    // Point 5 : sortie de composant le jour de la cession (V129).
    [Fact]
    public void V129_une_sortie_de_composant_le_jour_de_la_cession_est_absorbee_par_la_cession()
    {
        // Construction 60 000 / 20 ans et cuisine 5 000 / 10 ans, MES 2020-01-01, cession 2025-03-15 (73 jours) : dotations 600 + 100 = 700 ; VNC cuisine 5 000 − 2 600 = 2 400 hors résultat ;
        // résultat fiscal 10 000 − 2 000 − 700 = 7 300.
        var r = Calcul(Bien(Construction(), Cuisine(D(2025, 3, 15))), Ex(D(2025, 3, 15)));
        var cuisine = r.Amortissements.Biens[0].Immobilisations[1];
        Assert.True(cuisine.SortieParCession);
        Assert.Equal(2400m, cuisine.Vnc);
        Assert.Equal(0m, r.Biens[0].VncSorties);
        Assert.Equal(700m, r.Biens[0].Dotation);
        Assert.Equal(7300m, r.Biens[0].ResultatFiscal);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Cuisine — sortie saisie le jour de la cession : traitée comme la cession (VNC hors résultat)", StringComparison.Ordinal));
    }

    [Fact]
    public void V129_une_sortie_de_composant_la_veille_de_la_cession_reste_une_sortie_de_composant_vnc_en_charge()
    {
        // Cuisine sortie le 2025-03-14 : 72 jours, dotation 5 000 × 72 / 3 650 ≈ 98,63 ; VNC 5 000 − 2 500 − 98,63 ≈ 2 401,37 en charge ; résultat 4 900.
        var r = Calcul(Bien(Construction(), Cuisine(D(2025, 3, 14))), Ex(D(2025, 3, 15)));
        var cuisine = r.Amortissements.Biens[0].Immobilisations[1];
        Assert.False(cuisine.SortieParCession);
        Assert.Equal(72, cuisine.Jours);
        Assert.Equal(98.63m, Math.Round(cuisine.Dotation, 2, MidpointRounding.AwayFromZero));
        Assert.Equal(2401.37m, Math.Round(r.Biens[0].VncSorties, 2, MidpointRounding.AwayFromZero));
        Assert.Equal(4900m, r.Biens[0].ResultatFiscal, 20);
        Assert.DoesNotContain(r.Trace, l => l.Libelle.Contains("le jour de la cession", StringComparison.Ordinal));
    }

    [Fact]
    public void V129_une_sortie_posterieure_a_la_cession_est_tracee_comme_absorbee_et_la_trace_ne_se_repete_pas()
    {
        var r = Calcul(Bien(Construction(), Cuisine(D(2025, 6, 1))), Ex(D(2025, 3, 15)));
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Cuisine — sortie saisie le 2025-06-01 postérieure à la cession : traitée comme la cession (VNC hors résultat)", StringComparison.Ordinal));
        Assert.Equal(7300m, r.Biens[0].ResultatFiscal);
    }

    // Point 6 : mise en service à partir de la cession (V130).
    [Fact]
    public void V130_une_immobilisation_mise_en_service_a_partir_de_la_cession_est_exclue_de_l_exercice()
    {
        var mobilier = new Immobilisation("Mobilier neuf", NatureImmobilisation.Mobilier, 1000m, 10, D(2025, 3, 15));
        var r = Calcul(Bien(Construction(), Cuisine(D(2025, 3, 15)), mobilier), Ex(D(2025, 3, 15)));
        var lignes = r.Amortissements.Biens[0].Immobilisations;
        Assert.Equal(2, lignes.Count);
        Assert.DoesNotContain(lignes, l => l.Libelle == "Mobilier neuf");
        // 2033-C : seule la cuisine figure dans la ligne du mobilier (brut 5 000, aucune augmentation).
        var autres = r.Amortissements.Totaux.AutresImmobilisationsCorporelles;
        Assert.Equal(0m, autres.Augmentations);
        Assert.Equal(5000m, autres.BrutDebut);
        Assert.Equal(5000m, autres.Diminutions);
        Assert.Equal(7300m, r.Biens[0].ResultatFiscal);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Mobilier neuf", StringComparison.Ordinal) && l.Libelle.Contains("mise en service à partir de la date de cession", StringComparison.Ordinal)
            && l.Libelle.Contains("exclue de l'exercice 2025 (mise en service à partir de la date de cession (V130))", StringComparison.Ordinal));
        Assert.DoesNotContain(r.Trace, l => l.Libelle.Contains("exclue de l'exercice (V130)", StringComparison.Ordinal));
    }

    [Fact]
    public void V130_une_immobilisation_exclue_placee_avant_une_immobilisation_amortie_ne_decale_pas_les_index_de_la_limite()
    {
        // Mobilier exclu (index 0 de la liste) avant la construction et la cuisine amorties ; location du 2025-02-01 au 2025-03-14 : 42 jours loués sur 73 jours amortis.
        var mobilier = new Immobilisation("Mobilier neuf", NatureImmobilisation.Mobilier, 1000m, 10, D(2025, 3, 15));
        var r = Calcul(Bien(mobilier, Construction(), Cuisine(D(2025, 3, 15))), Ex(D(2025, 3, 15), debut: D(2025, 2, 1)));
        Assert.Equal(700m, r.Biens[0].Dotation);
        Assert.Equal(42, r.Biens[0].JoursLoues);
        Assert.Equal(700m * 31m / 73m, r.Biens[0].DotationHorsLimite, 20);
    }
}
