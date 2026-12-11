using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Tests.Import.Lecture;
using static ImpotSource.Presentation.Tests.Import.Avis.AvisIr;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Règles propres à l'avis d'impôt sur le revenu (J39, étape 1, passe A ; D58) : lignes de déficit en nombre variable et en-tête « en AAAA à … en AAAA », plafond par déclarant (contrôle arithmétique par colonne, colonne vide,
/// foyer d'un déclarant), taux imprimés (ordre, nombres d'explication jamais lus). PDF fictifs générés en mémoire.
/// </summary>
public class ReglesAvisImpotRevenuTests
{
    // --- Déficits ----------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_en_tete_dont_la_premiere_annee_n_est_pas_l_annee_de_l_avis_plus_un_met_tous_les_deficits_a_verifier()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { AnneeEnTeteDeficits = 2025 });

        Assert.All(Deficits(r), v =>
        {
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Contains("en-tête", v.Motif, StringComparison.Ordinal);
            Assert.NotNull(v.Valeur);
        });
        var c = C(r, "entete-deficits");
        Assert.True(c.Evaluable);
        Assert.False(c.Reussi);
        Assert.Contains("2025", c.Detail, StringComparison.Ordinal);
        Assert.Contains("2026", c.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_en_tete_absent_met_tous_les_deficits_a_verifier_et_le_controle_est_non_evaluable()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { AvecEnTeteDeficits = false });

        Assert.All(Deficits(r), v =>
        {
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Contains("en-tête", v.Motif, StringComparison.Ordinal);
        });
        Assert.False(C(r, "entete-deficits").Evaluable);
    }

    [Fact]
    public void Un_en_tete_correct_laisse_les_deficits_lus()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        Assert.All(Deficits(r), v => Assert.Equal(NiveauValeurAvis.Lu, v.Niveau));
        var c = C(r, "entete-deficits");
        Assert.True(c.Evaluable);
        Assert.True(c.Reussi);
    }

    [Fact]
    public void Une_annee_d_origine_en_double_rend_les_deux_lignes_ambigues_sans_valeur()
    {
        var avis = new AvisImpotRevenuFictif();
        avis.Deficits.Clear();
        avis.Deficits.AddRange([(2022, "100"), (2023, "300"), (2022, "200")]);

        var r = Reconnu(avis);

        var doubles = Deficits(r).Where(v => v.PosteId == "deficit-2022").ToList();
        Assert.Equal(2, doubles.Count);
        Assert.All(doubles, v =>
        {
            Assert.Equal(NiveauValeurAvis.Ambigu, v.Niveau);
            Assert.Null(v.Valeur);
            Assert.Equal([100m, 200m], v.Candidats.Order().ToArray());
            Assert.Contains("plusieurs lignes", v.Motif, StringComparison.Ordinal);
        });
        Assert.Equal(300m, Deficits(r).Single(v => v.PosteId == "deficit-2023").Valeur);
    }

    [Fact]
    public void Un_bloc_sans_aucune_ligne_ne_rend_aucun_deficit_et_aucune_exception()
    {
        var avis = new AvisImpotRevenuFictif();
        avis.Deficits.Clear();

        var r = Reconnu(avis);

        Assert.Empty(Deficits(r));
        Assert.DoesNotContain(r.Controles, c => c.Id == "entete-deficits");
        Assert.Equal(10000m, V(r, "plafond-declarant-1").Valeur);
    }

    [Fact]
    public void Un_avis_sans_bloc_de_deficits_ne_rend_aucun_deficit_et_le_dit_dans_les_rappels()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { AvecBlocDeficits = false });

        Assert.Empty(Deficits(r));
        Assert.Contains(r.Rappels, x => x.Contains("bloc des déficits", StringComparison.Ordinal) && x.Contains("aucun déficit n'est lu ni deviné", StringComparison.Ordinal));
        Assert.Equal(45678m, V(r, "rfr").Valeur);
    }

    [Fact]
    public void Dix_lignes_de_deficit_sont_toutes_lues_et_le_bloc_du_plafond_decale_reste_lu()
    {
        var avis = new AvisImpotRevenuFictif();
        avis.Deficits.Clear();
        for (var an = 2016; an <= 2025; an++)
        {
            avis.Deficits.Add((an, (10 * (an - 2015)).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        var r = Reconnu(avis);

        var deficits = Deficits(r).ToList();
        Assert.Equal(10, deficits.Count);
        Assert.Equal([10m, 20m, 30m, 40m, 50m, 60m, 70m, 80m, 90m, 100m], deficits.Select(v => v.Valeur!.Value).ToArray());
        Assert.Equal(10000m, V(r, "plafond-declarant-1").Valeur);
        Assert.Equal(12.5m, V(r, "taux-moyen").Valeur);
    }

    [Fact]
    public void Des_points_de_conduite_separes_de_l_annee_donnent_les_memes_deficits()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { PointsCollesALAnnee = false });

        Assert.Equal([1200m, 3400m, 560m, 7800m], Deficits(r).Select(v => v.Valeur!.Value).ToArray());
    }

    [Fact]
    public void Une_ligne_d_explication_qui_cite_une_annee_d_origine_sans_commencer_par_deficits_n_est_jamais_un_deficit()
    {
        var avis = new AvisImpotRevenuFictif();
        avis.Parasites.Add((15, 603, "Remarque : le report de l'année 2022 plafonne à 999 € au titre de de l'année 2022"));

        var r = Reconnu(avis);

        Assert.Equal(4, Deficits(r).Count());
        Assert.Equal(3400m, Deficits(r).Single(v => v.PosteId == "deficit-2022").Valeur);
    }

    // --- Plafond d'épargne retraite -----------------------------------------------------------------------------------------------------------

    [Fact]
    public void Une_somme_qui_ne_retrouve_pas_le_plafond_met_la_ligne_a_verifier_avec_la_somme_lue_dans_le_motif()
    {
        var avis = new AvisImpotRevenuFictif();
        avis.Plafond.Cotisations = ["10 001", "7 000"];

        var r = Reconnu(avis);

        var p1 = V(r, "plafond-declarant-1");
        Assert.Equal(10001m, p1.Valeur);
        Assert.Equal(NiveauValeurAvis.AVerifier, p1.Niveau);
        Assert.Contains("(10000)", p1.Motif, StringComparison.Ordinal);
        var c = C(r, "somme-plafond-declarant-1");
        Assert.True(c.Evaluable);
        Assert.False(c.Reussi);
        // L'autre colonne reste lue : le contrôle est par colonne.
        Assert.Equal(NiveauValeurAvis.Lu, V(r, "plafond-declarant-2").Niveau);
        Assert.True(C(r, "somme-plafond-declarant-2").Reussi);
    }

    [Fact]
    public void Un_terme_manquant_met_la_ligne_a_verifier_et_le_controle_non_evaluable()
    {
        var avis = new AvisImpotRevenuFictif();
        avis.Plafond.NonUtilise2 = ["", "1 500"];

        var r = Reconnu(avis);

        var p1 = V(r, "plafond-declarant-1");
        Assert.Equal(10000m, p1.Valeur);
        Assert.Equal(NiveauValeurAvis.AVerifier, p1.Niveau);
        Assert.Contains("non évaluable", p1.Motif, StringComparison.Ordinal);
        Assert.False(C(r, "somme-plafond-declarant-1").Evaluable);
        Assert.Equal(NiveauValeurAvis.Lu, V(r, "plafond-declarant-2").Niveau);
    }

    [Fact]
    public void Le_plafond_total_est_montre_en_controle_seul_et_n_entre_pas_dans_la_somme()
    {
        var avis = new AvisImpotRevenuFictif();
        avis.Plafond.Total = ["99 999", "99 998"];

        var r = Reconnu(avis);

        var total = V(r, "plafond-total-declarant-1");
        Assert.Equal(99999m, total.Valeur);
        Assert.True(total.ControleSeul);
        Assert.True(C(r, "somme-plafond-declarant-1").Reussi);
        Assert.Equal(NiveauValeurAvis.Lu, V(r, "plafond-declarant-1").Niveau);
    }

    [Fact]
    public void Une_seconde_colonne_vide_donne_non_trouve_sans_erreur_et_sans_controle()
    {
        var avis = new AvisImpotRevenuFictif();
        avis.Plafond.Total = ["12 000", ""];
        avis.Plafond.NonUtilise1 = ["1 000", ""];
        avis.Plafond.NonUtilise2 = ["2 000", ""];
        avis.Plafond.NonUtilise3 = ["3 000", ""];
        avis.Plafond.SurLesRevenus = ["4 000", ""];
        avis.Plafond.Cotisations = ["10 000", ""];

        var r = Reconnu(avis);

        var p2 = V(r, "plafond-declarant-2");
        Assert.Null(p2.Valeur);
        Assert.Equal(NiveauValeurAvis.NonTrouve, p2.Niveau);
        Assert.True(p2.Vide);
        Assert.DoesNotContain(r.Controles, c => c.Id == "somme-plafond-declarant-2");
        Assert.Equal(10000m, V(r, "plafond-declarant-1").Valeur);
    }

    [Fact]
    public void Un_foyer_d_un_declarant_sans_en_tete_de_seconde_colonne_lit_la_premiere_et_laisse_la_seconde_non_trouvee()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { DeuxDeclarants = false });

        Assert.Equal(10000m, V(r, "plafond-declarant-1").Valeur);
        var p2 = V(r, "plafond-declarant-2");
        Assert.Null(p2.Valeur);
        Assert.True(p2.Vide);
        Assert.Equal(NiveauValeurAvis.NonTrouve, p2.Niveau);
        Assert.True(C(r, "somme-plafond-declarant-1").Reussi);
    }

    [Fact]
    public void Un_bloc_plafond_sans_aucun_montant_donne_deux_non_trouves_sans_erreur()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { PlafondVide = true });

        foreach (var id in new[] { "plafond-declarant-1", "plafond-declarant-2" })
        {
            var v = V(r, id);
            Assert.Null(v.Valeur);
            Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
            Assert.True(v.Vide);
        }

        Assert.DoesNotContain(r.Controles, c => c.Id.StartsWith("somme-plafond", StringComparison.Ordinal));
        Assert.Equal(45678m, V(r, "rfr").Valeur);
    }

    [Fact]
    public void Une_annee_de_cotisations_qui_n_est_pas_l_annee_de_l_avis_plus_un_met_les_plafonds_a_verifier()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { AnneeCotisations = 2027 });

        foreach (var id in new[] { "plafond-declarant-1", "plafond-declarant-2" })
        {
            var v = V(r, id);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Contains("2026", v.Motif, StringComparison.Ordinal);
        }

        var c = C(r, "annee-cotisations");
        Assert.True(c.Evaluable);
        Assert.False(c.Reussi);
    }

    // --- Taux imprimés -----------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_nombre_d_explication_sur_la_ligne_du_taux_n_est_jamais_lu_a_la_place_du_taux()
    {
        var avis = new AvisImpotRevenuFictif();
        // Placés avant la valeur du taux (x = 255) sur la même ligne, donc lus avant elle par un lecteur qui prendrait le premier nombre.
        avis.Parasites.Add((180, 290, "pour 2025"));
        avis.Parasites.Add((180, 202, "soit 1 234 €"));

        var r = Reconnu(avis);

        Assert.Equal(12.5m, V(r, "taux-moyen").Valeur);
        Assert.Equal(30m, V(r, "taux-marginal").Valeur);
    }

    [Fact]
    public void Un_taux_sans_valeur_lisible_est_non_trouve_et_l_autre_reste_lu()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { TauxSecond = "n.c." });

        Assert.Equal(12.5m, V(r, "taux-moyen").Valeur);
        var second = V(r, "taux-marginal");
        Assert.Null(second.Valeur);
        Assert.Equal(NiveauValeurAvis.NonTrouve, second.Niveau);
    }

    [Fact]
    public void Un_avis_sans_ligne_de_taux_donne_deux_non_trouves_sans_erreur()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { AvecTaux = false });

        foreach (var id in new[] { "taux-moyen", "taux-marginal" })
        {
            var v = V(r, id);
            Assert.Null(v.Valeur);
            Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
        }

        Assert.Equal(45678m, V(r, "rfr").Valeur);
    }

    [Fact]
    public void Une_troisieme_ligne_de_taux_rend_les_deux_valeurs_ambigues_car_l_ordre_n_est_plus_etabli()
    {
        var avis = new AvisImpotRevenuFictif();
        avis.Parasites.Add((15, 150, "Taux gamma d'imposition......."));
        avis.Parasites.Add((255, 150, "41%"));

        var r = Reconnu(avis);

        foreach (var id in new[] { "taux-moyen", "taux-marginal" })
        {
            var v = V(r, id);
            Assert.Null(v.Valeur);
            Assert.Equal(NiveauValeurAvis.Ambigu, v.Niveau);
        }
    }

    [Fact]
    public void Les_taux_ne_sont_jamais_compares_aucun_controle_ne_les_porte()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        Assert.DoesNotContain(r.Controles, c => c.Id.Contains("taux", StringComparison.Ordinal));
    }

    // --- Avis 2024 : échec fermé (J39 1A, retour du reviewer) --------------------------------------------------------------------------------

    private static AvisImpotRevenuFictif Avis2024()
    {
        var avis = new AvisImpotRevenuFictif { Annee = 2024 };
        avis.Deficits.Clear();
        avis.Deficits.AddRange([(2018, "400"), (2020, "600")]);
        return avis;
    }

    [Theory]
    [InlineData(2024)]
    [InlineData(2026)]
    public void Sur_un_avis_2024_une_annee_de_cotisations_differente_de_2025_ne_vise_ni_6PS_ni_6PT(int annee)
    {
        var avis = Avis2024();
        avis.AnneeCotisations = annee;

        var r = Reconnu(avis);

        foreach (var id in new[] { "plafond-declarant-1", "plafond-declarant-2" })
        {
            var v = V(r, id);
            Assert.True(v.ControleSeul);
            Assert.Equal("controle." + id, v.Cle);
            Assert.Contains("année des cotisations lue différente de 2025 / introuvable : non applicable", v.Motif, StringComparison.Ordinal);
            Assert.NotNull(v.Valeur);
        }
    }

    [Fact]
    public void Sur_un_avis_2024_une_annee_de_cotisations_introuvable_ne_vise_ni_6PS_ni_6PT()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { Annee = 2024, AnneeCotisationsAbsente = true });

        var v = V(r, "plafond-declarant-1");
        Assert.True(v.ControleSeul);
        Assert.Equal("controle.plafond-declarant-1", v.Cle);
        Assert.Contains("introuvable : non applicable", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Sur_un_avis_2024_l_echec_du_controle_de_somme_reste_applicable_a_verifier()
    {
        var avis = new AvisImpotRevenuFictif { Annee = 2024 };
        avis.Plafond.Cotisations = ["10 001", "7 000"];

        var v = V(Reconnu(avis), "plafond-declarant-1");

        Assert.False(v.ControleSeul);
        Assert.Equal("6PS", v.Cle);
        Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
        // L'échec de la somme est dit dans le motif (la réserve de mise en page seule ne le dit pas) ; l'autre colonne n'en porte pas.
        Assert.Contains("(10000) différente du plafond lu", v.Motif, StringComparison.Ordinal);
        Assert.DoesNotContain("différente du plafond lu", V(Reconnu(avis), "plafond-declarant-2").Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Sur_un_avis_2024_un_en_tete_de_deficits_qui_ne_donne_pas_2025_ne_vise_aucune_case_5G()
    {
        foreach (var (entete, avecEntete) in new (int?, bool)[] { (2024, true), (2026, true), (null, false) })
        {
            var avis = Avis2024();
            avis.AnneeEnTeteDeficits = entete;
            avis.AvecEnTeteDeficits = avecEntete;

            var deficits = Deficits(Reconnu(avis)).ToList();

            Assert.Equal(2, deficits.Count);
            Assert.All(deficits, v =>
            {
                Assert.True(v.ControleSeul);
                Assert.Equal("controle." + v.PosteId, v.Cle);
                Assert.Contains("en-tête", v.Motif, StringComparison.Ordinal);
                Assert.NotNull(v.Valeur);
            });
        }
    }

    [Fact]
    public void Sur_un_avis_2024_un_en_tete_en_double_ne_vise_aucune_case_5G()
    {
        var avis = Avis2024();
        avis.Parasites.Add((15, 614, "en 2025 à zorg en 2026"));

        var deficits = Deficits(Reconnu(avis)).ToList();

        Assert.All(deficits, v => Assert.True(v.ControleSeul));
    }

    [Fact]
    public void Sur_un_avis_2024_un_en_tete_correct_vise_les_cases_5G()
    {
        var deficits = Deficits(Reconnu(Avis2024())).ToList();

        Assert.Equal(["5GD", "5GF"], deficits.Select(v => v.Cle).ToArray());
    }

    // --- Colonnes du plafond : montants à droite de la colonne 1, chiffres parasites ---------------------------------------------------------

    [Fact]
    public void Des_montants_en_seconde_colonne_sans_en_tete_reperable_ne_disent_pas_un_seul_declarant()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { AvecEnTeteDeclarant2 = false });

        foreach (var id in new[] { "plafond-declarant-1", "plafond-declarant-2" })
        {
            var v = V(r, id);
            Assert.Null(v.Valeur);
            Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
            Assert.False(v.Vide);
            Assert.Contains("seconde colonne non repérée alors que des montants y figurent", v.Motif, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Un_deux_parasite_dans_la_zone_des_en_tetes_d_un_foyer_d_un_declarant_ne_propose_aucune_valeur_en_6PT()
    {
        var avis = new AvisImpotRevenuFictif { Annee = 2024, DeuxDeclarants = false };
        avis.Parasites.Add((417, 510, "2"));

        var r = Reconnu(avis);

        var p2 = V(r, "plafond-declarant-2");
        Assert.Null(p2.Valeur);
        Assert.NotEqual("6PT", p2.Cle);
    }

    [Fact]
    public void Un_deux_parasite_ailleurs_dans_le_bloc_rend_le_tableau_illisible_et_aucun_plafond()
    {
        var avis = new AvisImpotRevenuFictif { Annee = 2024, DeuxDeclarants = false };
        avis.Parasites.Add((200, 532, "2"));
        avis.Parasites.Add((417, 510, "2"));

        var r = Reconnu(avis);

        Assert.All(new[] { "plafond-declarant-1", "plafond-declarant-2" }, id =>
        {
            Assert.Null(V(r, id).Valeur);
            Assert.NotEqual(id == "plafond-declarant-1" ? "6PS" : "6PT", V(r, id).Cle);
        });
    }

    [Fact]
    public void Un_chiffre_isole_sur_la_ligne_du_plafond_d_un_foyer_d_un_declarant_n_est_jamais_propose_en_6PT()
    {
        var avis = new AvisImpotRevenuFictif { Annee = 2024 };
        avis.Plafond.Total = ["12 000", ""];
        avis.Plafond.NonUtilise1 = ["1 000", ""];
        avis.Plafond.NonUtilise2 = ["2 000", ""];
        avis.Plafond.NonUtilise3 = ["3 000", ""];
        avis.Plafond.SurLesRevenus = ["4 000", ""];
        avis.Plafond.Cotisations = ["10 000", "2"];

        var p2 = V(Reconnu(avis), "plafond-declarant-2");

        Assert.Null(p2.Valeur);
        Assert.NotEqual("6PT", p2.Cle);
    }

    [Fact]
    public void Trois_plafonds_non_utilises_vides_avec_le_plafond_sur_les_revenus_et_la_ligne_egale_servis_laissent_la_colonne_lue_a_verifier()
    {
        // Non-régression (retour du reviewer de la passe A) : colonne 1 servie sur « sur les revenus » et « = » seulement, les trois plafonds non utilisés ne portent rien : somme non évaluable, jamais « lu ».
        var avis = new AvisImpotRevenuFictif();
        avis.Plafond.NonUtilise1 = ["", "2 000"];
        avis.Plafond.NonUtilise2 = ["", "1 500"];
        avis.Plafond.NonUtilise3 = ["", "500"];

        var r = Reconnu(avis);

        var p1 = V(r, "plafond-declarant-1");
        Assert.Equal(10000m, p1.Valeur);
        Assert.Equal(NiveauValeurAvis.AVerifier, p1.Niveau);
        Assert.Contains("contrôle arithmétique du plafond non évaluable", p1.Motif, StringComparison.Ordinal);
        Assert.False(C(r, "somme-plafond-declarant-1").Evaluable);
        Assert.Equal(NiveauValeurAvis.Lu, V(r, "plafond-declarant-2").Niveau);
    }
}
