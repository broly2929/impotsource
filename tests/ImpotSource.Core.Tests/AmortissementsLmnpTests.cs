using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Immobilisations et amortissements de la location meublée au réel (jalon J17, D43). Foyers fictifs ; cas construits sauf O1 et O2 (exemples officiels BOFiP, voir les golden
/// <c>lmnp-amort-*.json</c>). Règles non sourcées : V104 (départ), V105 (prorata en jours et dernière année résiduelle), V113 (ventilation des frais), docs/fiscal/a-verifier-simulateur.md.
/// </summary>
public class AmortissementsLmnpTests
{
    private static DateOnly D(int a, int m, int j) => new(a, m, j);

    private static Immobilisation Immo(string libelle, NatureImmobilisation nature, decimal valeur, int? duree, DateOnly mes, DateOnly? sortie = null)
        => new(libelle, nature, valeur, duree, mes, sortie);

    private static BienMeuble Bien(string id, decimal frais, params Immobilisation[] immobilisations)
        => new(id, "Bien " + id, TitulaireLmnp.Declarant1, frais, immobilisations);

    private static ResultatAmortissementsLmnp Calcul(int exercice, OptionFraisAcquisition option, params BienMeuble[] biens)
        => CalculAmortissementsLmnp.Calculer(biens, option, exercice);

    private static AmortissementImmobilisation Premiere(ResultatAmortissementsLmnp r, int bien = 0, int i = 0) => r.Biens[bien].Immobilisations[i];

    // ---- validations ----

    [Fact]
    public void Une_valeur_d_origine_negative_est_refusee()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Immo("x", NatureImmobilisation.Mobilier, -1m, 5, D(2025, 1, 1)));

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-3)]
    public void Une_duree_manquante_ou_inferieure_a_1_est_refusee_hors_terrain(int? duree)
    {
        var e = Assert.Throws<ArgumentException>(() => Immo("x", NatureImmobilisation.Construction, 1000m, duree, D(2025, 1, 1)));
        Assert.Contains("durée", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_duree_sur_un_terrain_est_refusee()
    {
        var e = Assert.Throws<ArgumentException>(() => Immo("t", NatureImmobilisation.Terrain, 1000m, 10, D(2025, 1, 1)));
        Assert.Contains("terrain", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_sortie_avant_la_mise_en_service_est_refusee()
        => Assert.Throws<ArgumentException>(() => Immo("x", NatureImmobilisation.Mobilier, 1000m, 5, D(2025, 6, 1), D(2025, 5, 31)));

    [Fact]
    public void Un_libelle_vide_et_des_frais_negatifs_sont_refuses()
    {
        Assert.Throws<ArgumentException>(() => Immo(" ", NatureImmobilisation.Mobilier, 1000m, 5, D(2025, 1, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Bien("A", -1m));
    }

    [Fact]
    public void Deux_biens_de_meme_identifiant_sont_refuses()
        => Assert.Throws<ArgumentException>(() => Calcul(2025, OptionFraisAcquisition.Charge, Bien("A", 0m), Bien("A", 0m)));

    [Fact]
    public void Des_frais_incorpores_sans_terrain_ni_construction_sont_refuses_avec_un_message()
    {
        var bien = Bien("A", 1000m, Immo("meubles", NatureImmobilisation.Mobilier, 5000m, 5, D(2025, 1, 1)));
        var e = Assert.Throws<ArgumentException>(() => Calcul(2025, OptionFraisAcquisition.Incorporation, bien));
        Assert.Contains("terrain", e.Message, StringComparison.Ordinal);
        Assert.Contains("construction", e.Message, StringComparison.Ordinal);
        // Passés en charge, les mêmes frais n'ont besoin d'aucune immobilisation.
        Assert.Equal(1000m, Calcul(2025, OptionFraisAcquisition.Charge, bien).FraisPassesEnCharge);
    }

    // ---- exemples officiels (O1, O2) ----

    [Fact]
    public void O1_160000_sur_4_ans_depuis_le_1er_janvier_donne_40000_et_la_derniere_annee_est_2028()
    {
        var bien = Bien("A", 0m, Immo("O1", NatureImmobilisation.AgencementsTravaux, 160000m, 4, D(2025, 1, 1)));
        var i = Premiere(Calcul(2025, OptionFraisAcquisition.Charge, bien));
        Assert.Equal(40000m, i.Dotation);
        Assert.Equal(40000m, i.CumulFin);
        Assert.Equal(120000m, i.Vnc);
        Assert.Equal(40000m, Premiere(Calcul(2028, OptionFraisAcquisition.Charge, bien)).Dotation);
        Assert.Equal(160000m, Premiere(Calcul(2028, OptionFraisAcquisition.Charge, bien)).CumulFin);
        var apres = Premiere(Calcul(2029, OptionFraisAcquisition.Charge, bien));
        Assert.Equal(0m, apres.Dotation);
        Assert.Equal(0m, apres.Vnc);
    }

    [Fact]
    public void O2_construction_350000_sur_50_ans_donne_7000()
    {
        var bien = Bien("A", 0m, Immo("O2", NatureImmobilisation.Construction, 350000m, 50, D(2025, 1, 1)));
        Assert.Equal(7000m, Premiere(Calcul(2025, OptionFraisAcquisition.Charge, bien)).Dotation);
    }

    // ---- terrain, prorata, résiduel, sortie ----

    [Fact]
    public void Un_terrain_n_est_jamais_amorti_mais_figure_au_brut()
    {
        var bien = Bien("A", 0m, Immo("terrain", NatureImmobilisation.Terrain, 50000m, null, D(2020, 3, 1)));
        var r = Calcul(2025, OptionFraisAcquisition.Charge, bien);
        var t = Premiere(r);
        Assert.Equal(0m, t.Dotation);
        Assert.Equal(0m, t.CumulDebut);
        Assert.Equal(50000m, t.Vnc);
        Assert.Equal(50000m, r.Totaux.Terrains.BrutDebut);
        Assert.Equal(50000m, r.Totaux.Terrains.BrutFin);
        Assert.Equal(0m, r.Totaux.Terrains.Dotations);
    }

    [Fact]
    public void C1_prorata_en_jours_dans_l_annee_de_mise_en_service()
    {
        var bien = Bien("A", 0m,
            Immo("terrain", NatureImmobilisation.Terrain, 50000m, null, D(2025, 10, 20)),
            Immo("structure", NatureImmobilisation.Construction, 200000m, 40, D(2025, 10, 20)));
        var r = Calcul(2025, OptionFraisAcquisition.Charge, bien);
        Assert.Equal(73, Premiere(r, 0, 1).Jours);
        Assert.Equal(1000m, Premiere(r, 0, 1).Dotation);
        Assert.Equal(199000m, Premiere(r, 0, 1).Vnc);
        Assert.Equal(0m, Premiere(r, 0, 0).Dotation);
    }

    [Fact]
    public void C3_derniere_annee_residuelle_et_annee_bissextile_de_mise_en_service()
    {
        var bien = Bien("A", 0m, Immo("mobilier", NatureImmobilisation.Mobilier, 10000m, 5, D(2020, 7, 2)));
        Assert.Equal(1000m, Premiere(Calcul(2020, OptionFraisAcquisition.Charge, bien)).Dotation);
        Assert.Equal(183, Premiere(Calcul(2020, OptionFraisAcquisition.Charge, bien)).Jours);
        for (var a = 2021; a <= 2024; a++)
        {
            Assert.Equal(2000m, Premiere(Calcul(a, OptionFraisAcquisition.Charge, bien)).Dotation);
        }

        var r = Calcul(2025, OptionFraisAcquisition.Charge, bien);
        var i = Premiere(r);
        Assert.Equal(9000m, i.CumulDebut);
        Assert.Equal(1000m, i.Dotation);
        Assert.Equal(10000m, i.CumulFin);
        Assert.Equal(0m, i.Vnc);
        Assert.NotEqual(10000m * 182m / (5m * 365m), i.Dotation);
    }

    [Fact]
    public void C5_sortie_en_cours_d_annee_et_remplacement_de_composant()
    {
        var bien = Bien("A", 0m,
            Immo("toiture", NatureImmobilisation.Construction, 20000m, 20, D(2015, 1, 1), D(2025, 5, 27)),
            Immo("nouvelle toiture", NatureImmobilisation.Construction, 25000m, 25, D(2025, 5, 27)));
        var r = Calcul(2025, OptionFraisAcquisition.Charge, bien);
        var ancienne = Premiere(r, 0, 0);
        Assert.Equal(10000m, ancienne.CumulDebut);
        Assert.Equal(146, ancienne.Jours);
        Assert.Equal(400m, ancienne.Dotation);
        Assert.Equal(10400m, ancienne.CumulFin);
        Assert.Equal(9600m, ancienne.Vnc);
        Assert.True(ancienne.SortieDansExercice);
        Assert.Equal(9600m, r.VncSorties);
        var nouvelle = Premiere(r, 0, 1);
        Assert.Equal(219, nouvelle.Jours);
        Assert.Equal(600m, nouvelle.Dotation);
        // 2033-C : la sortie est une diminution du brut et des amortissements.
        Assert.Equal(20000m, r.Totaux.Constructions.BrutDebut);
        Assert.Equal(25000m, r.Totaux.Constructions.Augmentations);
        Assert.Equal(20000m, r.Totaux.Constructions.Diminutions);
        Assert.Equal(25000m, r.Totaux.Constructions.BrutFin);
        Assert.Equal(10000m, r.Totaux.Constructions.AmortDebut);
        Assert.Equal(1000m, r.Totaux.Constructions.Dotations);
        Assert.Equal(10400m, r.Totaux.Constructions.AmortDiminutions);
        Assert.Equal(600m, r.Totaux.Constructions.AmortFin);
        // Les années suivantes, l'ancienne toiture est sortie de l'exercice (exclue) ; avant 2025 la nouvelle n'existe pas.
        Assert.Single(Calcul(2026, OptionFraisAcquisition.Charge, bien).Biens[0].Immobilisations);
        Assert.Single(Calcul(2024, OptionFraisAcquisition.Charge, bien).Biens[0].Immobilisations);
    }

    [Fact]
    public void Une_mise_en_service_apres_l_exercice_ou_une_sortie_avant_l_exercice_exclut_l_immobilisation()
    {
        var bien = Bien("A", 0m,
            Immo("future", NatureImmobilisation.Mobilier, 3000m, 3, D(2026, 1, 1)),
            Immo("sortie", NatureImmobilisation.Mobilier, 2000m, 4, D(2020, 1, 1), D(2024, 12, 31)),
            Immo("sortie le 1er janvier", NatureImmobilisation.Mobilier, 2000m, 4, D(2020, 1, 1), D(2025, 1, 1)));
        var r = Calcul(2025, OptionFraisAcquisition.Charge, bien);
        // Sortie le 1er janvier N : présente (diminution), aucun jour de l'exercice.
        Assert.Single(r.Biens[0].Immobilisations);
        Assert.Equal("sortie le 1er janvier", Premiere(r).Libelle);
        Assert.Equal(0, Premiere(r).Jours);
        Assert.Equal(0m, Premiere(r).Dotation);
        Assert.Equal(2000m, r.Totaux.AutresImmobilisationsCorporelles.Diminutions);
        Assert.Equal(0m, r.Totaux.AutresImmobilisationsCorporelles.BrutFin);
    }

    [Fact]
    public void Le_29_fevrier_de_mise_en_service_donne_une_fin_de_plan_au_28_fevrier()
    {
        var bien = Bien("A", 0m, Immo("m", NatureImmobilisation.Mobilier, 10000m, 3, D(2024, 2, 29)));
        Assert.Equal(D(2027, 2, 28), CalculAmortissementsLmnp.FinDuPlan(D(2024, 2, 29), 3));
        Assert.Equal(D(2028, 2, 29), CalculAmortissementsLmnp.FinDuPlan(D(2024, 2, 29), 4));
        var r2027 = Premiere(Calcul(2027, OptionFraisAcquisition.Charge, bien));
        Assert.Equal(58, r2027.Jours);
        Assert.Equal(10000m, r2027.CumulFin);
        Assert.Equal(0m, Premiere(Calcul(2028, OptionFraisAcquisition.Charge, bien)).Dotation);
    }

    [Fact]
    public void Quotient_non_decimal_fini_la_dotation_est_calculee_en_une_seule_division()
    {
        var bien = Bien("A", 0m, Immo("m", NatureImmobilisation.Mobilier, 10000m, 3, D(2025, 3, 10)));
        var i = Premiere(Calcul(2025, OptionFraisAcquisition.Charge, bien));
        Assert.Equal(297, i.Jours);
        Assert.Equal(2712.3287671232876712328767123m, i.Dotation);
        Assert.NotEqual(decimal.Truncate(i.Dotation), i.Dotation);
    }

    [Theory]
    [InlineData("2025-01-01", 4)]
    [InlineData("2020-07-02", 5)]
    [InlineData("2024-02-29", 7)]
    [InlineData("2023-03-10", 3)]
    [InlineData("2021-12-31", 1)]
    [InlineData("2022-11-15", 40)]
    public void Invariants_somme_des_dotations_egale_la_base_cumul_borne_dotation_positive(string mes, int duree)
    {
        var depart = DateOnly.Parse(mes, System.Globalization.CultureInfo.InvariantCulture);
        var bien = Bien("A", 0m, Immo("m", NatureImmobilisation.Mobilier, 12345.67m, duree, depart));
        var somme = 0m;
        for (var a = depart.Year; a <= depart.Year + duree + 2; a++)
        {
            var i = Premiere(Calcul(a, OptionFraisAcquisition.Charge, bien));
            Assert.True(i.Dotation >= 0m);
            Assert.Equal(somme, i.CumulDebut);
            somme += i.Dotation;
            Assert.True(somme <= 12345.67m);
            Assert.Equal(somme, i.CumulFin);
        }

        Assert.Equal(12345.67m, somme);
    }

    [Fact]
    public void Un_bien_ou_deux_biens_sans_frais_donnent_les_memes_totaux()
    {
        var a = Immo("structure", NatureImmobilisation.Construction, 200000m, 40, D(2025, 10, 20));
        var b = Immo("mobilier", NatureImmobilisation.Mobilier, 10000m, 5, D(2020, 7, 2));
        var un = Calcul(2025, OptionFraisAcquisition.Charge, Bien("A", 0m, a, b));
        var deux = Calcul(2025, OptionFraisAcquisition.Charge, Bien("A", 0m, a), Bien("B", 0m, b));
        Assert.Equal(un.Totaux, deux.Totaux);
        Assert.Equal(2, deux.Biens.Count);
        Assert.Equal(1000m, deux.Biens[0].Totaux.Total.Dotations);
        Assert.Equal(1000m, deux.Biens[1].Totaux.Total.Dotations);
    }

    // ---- frais d'acquisition (V113) ----

    [Fact]
    public void C2_frais_incorpores_ventiles_au_prorata_terrain_construction()
    {
        var bien = Bien("A", 12500m,
            Immo("terrain", NatureImmobilisation.Terrain, 50000m, null, D(2025, 10, 20)),
            Immo("structure", NatureImmobilisation.Construction, 200000m, 40, D(2025, 10, 20)));
        var r = Calcul(2025, OptionFraisAcquisition.Incorporation, bien);
        Assert.Equal(2500m, Premiere(r, 0, 0).FraisIncorpores);
        Assert.Equal(10000m, Premiere(r, 0, 1).FraisIncorpores);
        Assert.Equal(52500m, Premiere(r, 0, 0).Base);
        Assert.Equal(210000m, Premiere(r, 0, 1).Base);
        Assert.Equal(1050m, Premiere(r, 0, 1).Dotation);
        Assert.Equal(208950m, Premiere(r, 0, 1).Vnc);
        Assert.Equal(0m, r.FraisPassesEnCharge);
    }

    [Fact]
    public void Frais_en_charge_ne_changent_pas_les_immobilisations_et_sont_exposes()
    {
        var bien = Bien("A", 12500m,
            Immo("terrain", NatureImmobilisation.Terrain, 50000m, null, D(2025, 10, 20)),
            Immo("structure", NatureImmobilisation.Construction, 200000m, 40, D(2025, 10, 20)));
        var r = Calcul(2025, OptionFraisAcquisition.Charge, bien);
        Assert.Equal(12500m, r.FraisPassesEnCharge);
        Assert.Equal(12500m, r.Biens[0].FraisPassesEnCharge);
        Assert.Equal(0m, Premiere(r, 0, 1).FraisIncorpores);
        Assert.Equal(200000m, Premiere(r, 0, 1).Base);
    }

    [Fact]
    public void La_ventilation_laisse_le_reste_au_dernier_terrain_ou_construction_et_epargne_mobilier_et_travaux()
    {
        var bien = Bien("A", 100m,
            Immo("terrain", NatureImmobilisation.Terrain, 1000m, null, D(2025, 1, 1)),
            Immo("travaux", NatureImmobilisation.AgencementsTravaux, 5000m, 10, D(2025, 1, 1)),
            Immo("structure", NatureImmobilisation.Construction, 1000m, 30, D(2025, 1, 1)),
            Immo("toiture", NatureImmobilisation.Construction, 1000m, 30, D(2025, 1, 1)),
            Immo("meubles", NatureImmobilisation.Mobilier, 500m, 5, D(2025, 1, 1)));
        var r = Calcul(2025, OptionFraisAcquisition.Incorporation, bien);
        var f = r.Biens[0].Immobilisations.Select(i => i.FraisIncorpores).ToArray();
        Assert.Equal(new[] { 100m * 1000m / 3000m, 0m, 100m * 1000m / 3000m, 100m - 2m * (100m * 1000m / 3000m), 0m }, f);
        Assert.Equal(100m, f.Sum());
    }

    // ---- 2033-C par nature (C4) ----

    [Fact]
    public void C4_totaux_2033_C_par_nature_de_deux_biens()
    {
        var a = Bien("A", 0m,
            Immo("terrain", NatureImmobilisation.Terrain, 50000m, null, D(2025, 10, 20)),
            Immo("structure", NatureImmobilisation.Construction, 200000m, 40, D(2025, 10, 20)));
        var b = Bien("B", 0m, Immo("mobilier", NatureImmobilisation.Mobilier, 10000m, 5, D(2020, 7, 2)));
        var t = Calcul(2025, OptionFraisAcquisition.Charge, a, b).Totaux;
        Assert.Equal(new LigneImmobilisations2033C(0m, 50000m, 0m, 50000m, 0m, 0m, 0m, 0m), t.Terrains);
        Assert.Equal(new LigneImmobilisations2033C(0m, 200000m, 0m, 200000m, 0m, 1000m, 0m, 1000m), t.Constructions);
        Assert.Equal(new LigneImmobilisations2033C(0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m), t.Agencements);
        Assert.Equal(new LigneImmobilisations2033C(10000m, 0m, 0m, 10000m, 9000m, 1000m, 0m, 10000m), t.AutresImmobilisationsCorporelles);
        Assert.Equal(new LigneImmobilisations2033C(10000m, 250000m, 0m, 260000m, 9000m, 2000m, 0m, 11000m), t.Total);
    }

    [Fact]
    public void La_trace_porte_libelle_montant_et_reference_pour_chaque_calcul()
    {
        var bien = Bien("A", 0m, Immo("structure", NatureImmobilisation.Construction, 200000m, 40, D(2025, 10, 20)));
        var trace = Calcul(2025, OptionFraisAcquisition.Charge, bien).Trace;
        Assert.NotEmpty(trace);
        Assert.All(trace, l => { Assert.False(string.IsNullOrWhiteSpace(l.Libelle)); Assert.False(string.IsNullOrWhiteSpace(l.Reference)); });
        Assert.Contains(trace, l => l.Montant == 1000m && l.Reference.Contains("V105", StringComparison.Ordinal));
    }

    // ---- bornes de sortie et durée (J18, reviewer J17) ----

    [Fact]
    public void Sortie_avant_la_fin_du_plan_dans_l_annee_de_fin_du_plan_prorata_sans_residuel()
    {
        // Mise en service 2020-07-02, durée 5 ans : fin du plan 2025-07-02 ; sortie le 2025-03-01 (avant la fin).
        var bien = Bien("A", 0m, Immo("m", NatureImmobilisation.Mobilier, 10000m, 5, D(2020, 7, 2), D(2025, 3, 1)));
        var i = Premiere(Calcul(2025, OptionFraisAcquisition.Charge, bien));
        Assert.Equal(9000m, i.CumulDebut);
        Assert.Equal(59, i.Jours);
        Assert.Equal(323.28767123287671232876712329m, i.Dotation);
        Assert.True(i.SortieDansExercice);
        Assert.NotEqual(0m, i.Vnc);
    }

    [Fact]
    public void Sortie_egale_a_la_fin_du_plan_recoit_le_residuel()
    {
        var bien = Bien("A", 0m, Immo("m", NatureImmobilisation.Mobilier, 10000m, 5, D(2020, 7, 2), D(2025, 7, 2)));
        var i = Premiere(Calcul(2025, OptionFraisAcquisition.Charge, bien));
        Assert.Equal(182, i.Jours);
        Assert.Equal(1000m, i.Dotation);
        Assert.Equal(10000m, i.CumulFin);
        Assert.Equal(0m, i.Vnc);
        Assert.True(i.SortieDansExercice);
    }

    [Fact]
    public void Sortie_egale_a_la_mise_en_service_donne_zero_jour_dotation_nulle_et_vnc_egale_a_la_base()
    {
        var bien = Bien("A", 0m, Immo("m", NatureImmobilisation.Mobilier, 5000m, 5, D(2025, 5, 10), D(2025, 5, 10)));
        var r = Calcul(2025, OptionFraisAcquisition.Charge, bien);
        var i = Premiere(r);
        Assert.Equal(0, i.Jours);
        Assert.Equal(0m, i.Dotation);
        Assert.Equal(5000m, i.Vnc);
        Assert.True(i.SortieDansExercice);
        Assert.Equal(5000m, r.VncSorties);
    }

    [Fact]
    public void Duree_d_un_an_en_cours_d_annee_deux_exercices_le_second_recoit_le_residuel()
    {
        var bien = Bien("A", 0m, Immo("m", NatureImmobilisation.Mobilier, 3650m, 1, D(2025, 7, 1)));
        var premier = Premiere(Calcul(2025, OptionFraisAcquisition.Charge, bien));
        Assert.Equal(184, premier.Jours);
        Assert.Equal(1840m, premier.Dotation);
        var second = Premiere(Calcul(2026, OptionFraisAcquisition.Charge, bien));
        Assert.Equal(181, second.Jours);
        Assert.Equal(1810m, second.Dotation);
        Assert.Equal(3650m, second.CumulFin);
        Assert.Equal(0m, Premiere(Calcul(2027, OptionFraisAcquisition.Charge, bien)).Dotation);
    }

    [Fact]
    public void Une_duree_dont_la_fin_du_plan_depasse_l_an_9999_est_refusee_avec_un_message_clair()
    {
        var e = Assert.Throws<ArgumentException>(() => Immo("x", NatureImmobilisation.Construction, 1000m, 8000, D(2025, 1, 1)));
        Assert.Contains("9999", e.Message, StringComparison.Ordinal);
        // Borne incluse : la fin du plan tombe en 9999.
        var ok = Immo("x", NatureImmobilisation.Construction, 1000m, 7974, D(2025, 1, 1));
        Assert.Equal(7974, ok.DureeAnnees);
    }

    [Fact]
    public void La_date_d_acquisition_du_bien_est_facultative()
    {
        var sans = new BienMeuble("A", "Bien A", TitulaireLmnp.Declarant1, 0m, Array.Empty<Immobilisation>());
        Assert.Null(sans.DateAcquisition);
        var avec = new BienMeuble("A", "Bien A", TitulaireLmnp.Declarant1, 0m, Array.Empty<Immobilisation>(), D(2024, 9, 15));
        Assert.Equal(D(2024, 9, 15), avec.DateAcquisition);
    }

    [Fact]
    public void La_trace_porte_les_totaux_2033_C_par_nature_et_le_total()
    {
        var a = Bien("A", 0m,
            Immo("terrain", NatureImmobilisation.Terrain, 50000m, null, D(2025, 10, 20)),
            Immo("structure", NatureImmobilisation.Construction, 200000m, 40, D(2025, 10, 20)));
        var b = Bien("B", 0m, Immo("mobilier", NatureImmobilisation.Mobilier, 10000m, 5, D(2020, 7, 2)));
        var trace = Calcul(2025, OptionFraisAcquisition.Charge, a, b).Trace;
        var terrains = Assert.Single(trace, l => l.Code == CodesTrace.LmnpAmortTotalTerrains);
        Assert.Equal(50000m, terrains.Base);
        Assert.Equal(0m, terrains.Montant);
        var constructions = Assert.Single(trace, l => l.Code == CodesTrace.LmnpAmortTotalConstructions);
        Assert.Equal(200000m, constructions.Base);
        Assert.Equal(1000m, constructions.Montant);
        Assert.Contains("1000", constructions.Libelle, StringComparison.Ordinal);
        Assert.Single(trace, l => l.Code == CodesTrace.LmnpAmortTotalAgencements);
        var mobilier = Assert.Single(trace, l => l.Code == CodesTrace.LmnpAmortTotalMobilier);
        Assert.Equal(10000m, mobilier.Base);
        Assert.Equal(1000m, mobilier.Montant);
        Assert.Contains("10000", mobilier.Libelle, StringComparison.Ordinal);
        var total = Assert.Single(trace, l => l.Code == CodesTrace.LmnpAmortTotal);
        Assert.Equal(260000m, total.Base);
        Assert.Equal(2000m, total.Montant);
        Assert.Contains("11000", total.Libelle, StringComparison.Ordinal);
        Assert.All(trace.Where(l => l.Code.StartsWith("lmnp-amort.total", StringComparison.Ordinal)), l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }

    [Fact]
    public void La_trace_signale_chaque_immobilisation_exclue_de_l_exercice()
    {
        var bien = Bien("A", 0m,
            Immo("future", NatureImmobilisation.Mobilier, 3000m, 3, D(2026, 1, 1)),
            Immo("ancienne", NatureImmobilisation.Mobilier, 2000m, 4, D(2020, 1, 1), D(2024, 12, 31)),
            Immo("presente", NatureImmobilisation.Mobilier, 1000m, 4, D(2025, 1, 1)));
        var exclues = Calcul(2025, OptionFraisAcquisition.Charge, bien).Trace.Where(l => l.Code == CodesTrace.LmnpAmortExclue).ToList();
        Assert.Equal(2, exclues.Count);
        Assert.Contains(exclues, l => l.Libelle.Contains("future", StringComparison.Ordinal) && l.Libelle.Contains("postérieure", StringComparison.Ordinal));
        Assert.Contains(exclues, l => l.Libelle.Contains("ancienne", StringComparison.Ordinal) && l.Libelle.Contains("antérieure", StringComparison.Ordinal));
        Assert.All(exclues, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }

    [Fact]
    public void Le_resultat_d_une_immobilisation_porte_sa_duree_d_amortissement_et_aucune_pour_un_terrain()
    {
        // J23b : la durée sert à l'affichage de contrôle du cumul repris du comptable (annuité pleine = base / durée) ; aucun calcul n'en dépend.
        var r = Calcul(
            2025, OptionFraisAcquisition.Incorporation,
            Bien("A", 0m, Immo("Terrain", NatureImmobilisation.Terrain, 20000m, null, D(2020, 1, 1)), Immo("Murs", NatureImmobilisation.Construction, 60000m, 30, D(2020, 1, 1))));
        Assert.Null(Premiere(r, 0, 0).DureeAnnees);
        Assert.Equal(30, Premiere(r, 0, 1).DureeAnnees);
        Assert.Equal(2000m, Premiere(r, 0, 1).Dotation);
    }
}
