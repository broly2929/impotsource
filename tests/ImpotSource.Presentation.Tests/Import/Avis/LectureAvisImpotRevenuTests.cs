using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Tests.Import.Lecture;
using static ImpotSource.Presentation.Tests.Import.Avis.AvisIr;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Adaptateur de lecture de l'avis d'impôt sur le revenu (J39, étape 1, passe A ; D58) : avis des revenus du millésime (2025) et des revenus précédents (2024), revenu fiscal de référence, déficits par année d'origine,
/// plafonds par déclarant, taux imprimés (contrôle seul), refus de millésime. PDF fictifs générés en mémoire (<see cref="AvisImpotRevenuFictif"/>) ; aucun module n'est branché.
/// </summary>
public class LectureAvisImpotRevenuTests
{
    // --- Avis des revenus du millésime (2025) --------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_avis_2025_est_reconnu_avec_son_annee_et_sa_nature()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        Assert.Null(r.Motif);
        Assert.Equal(2025, r.AnneeRevenus);
        Assert.Equal(NatureAvisImpotRevenu.Millesime, r.Nature);
    }

    [Fact]
    public void Le_revenu_fiscal_de_reference_est_lu_sous_la_cle_provisoire_du_module_taxe_fonciere()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        var rfr = V(r, "rfr");
        Assert.Equal(45678m, rfr.Valeur);
        Assert.Equal(NiveauValeurAvis.Lu, rfr.Niveau);
        Assert.Equal("tf.situation.rfr", rfr.Cle);
        Assert.False(rfr.ControleSeul);
        Assert.Equal(3, rfr.Page);
        Assert.Null(rfr.Motif);
    }

    [Fact]
    public void Le_renvoi_surelevee_de_trois_points_au_dessus_de_la_ligne_du_revenu_fiscal_de_reference_n_est_pas_un_montant()
    {
        var avis = new AvisImpotRevenuFictif();
        avis.Parasites.Add((300, 678, "1"));

        var rfr = V(Reconnu(avis), "rfr");

        Assert.Equal(45678m, rfr.Valeur);
        Assert.Equal(NiveauValeurAvis.Lu, rfr.Niveau);
    }

    [Fact]
    public void Les_deficits_d_un_avis_2025_sont_lus_par_annee_d_origine_sans_jamais_etre_applicables()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        var deficits = Deficits(r).ToList();
        Assert.Equal(["deficit-2021", "deficit-2022", "deficit-2023", "deficit-2024"], deficits.Select(v => v.PosteId).ToArray());
        Assert.Equal([1200m, 3400m, 560m, 7800m], deficits.Select(v => v.Valeur!.Value).ToArray());
        Assert.All(deficits, v =>
        {
            Assert.True(v.ControleSeul);
            Assert.Equal("controle." + v.PosteId, v.Cle);
            Assert.Equal(NiveauValeurAvis.Lu, v.Niveau);
            Assert.Contains(MotifHorsMillesime, v.Motif, StringComparison.Ordinal);
            Assert.Equal(3, v.Page);
        });
    }

    [Fact]
    public void Les_plafonds_d_un_avis_2025_sont_lus_par_declarant_sans_jamais_etre_applicables()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        var p1 = V(r, "plafond-declarant-1");
        var p2 = V(r, "plafond-declarant-2");
        Assert.Equal(10000m, p1.Valeur);
        Assert.Equal(7000m, p2.Valeur);
        Assert.All(new[] { p1, p2 }, v =>
        {
            Assert.True(v.ControleSeul);
            Assert.Equal(NiveauValeurAvis.Lu, v.Niveau);
            Assert.Contains(MotifHorsMillesime, v.Motif, StringComparison.Ordinal);
            Assert.Equal(3, v.Page);
        });
        Assert.Equal("controle.plafond-declarant-1", p1.Cle);
        Assert.Equal("controle.plafond-declarant-2", p2.Cle);
        Assert.True(C(r, "somme-plafond-declarant-1").Reussi);
        Assert.True(C(r, "somme-plafond-declarant-2").Reussi);
    }

    [Fact]
    public void Les_deux_taux_imprimes_sont_lus_dans_l_ordre_en_controle_seul_toujours_a_verifier()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        var premier = V(r, "taux-moyen");
        var second = V(r, "taux-marginal");
        Assert.Equal(12.5m, premier.Valeur);
        Assert.Equal(30m, second.Valeur);
        Assert.Equal("Taux moyen d'imposition (imprimé)", premier.Libelle);
        Assert.Equal("Taux marginal d'imposition (imprimé)", second.Libelle);
        Assert.All(new[] { premier, second }, v =>
        {
            Assert.True(v.ControleSeul);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Equal("controle." + v.PosteId, v.Cle);
            // J39b : ordre moyen puis marginal confirmé par Broly (copie non sourcée officiellement) ; plus de « supposé d'après les explications ».
            Assert.Equal(MotifTaux, v.Motif);
            Assert.DoesNotContain("supposé", v.Motif, StringComparison.Ordinal);
            Assert.Equal(3, v.Page);
        });
    }

    [Fact]
    public void Les_explications_des_taux_a_nombres_sont_ignorees_et_celle_du_taux_moyen_qui_cite_d_imposition_sans_commencer_par_taux_n_est_pas_une_ligne_de_taux()
    {
        // Libellés d'explication copiés par Broly (revenus 2025), nombres inventés ajoutés ; la deuxième ligne contient « d'imposition » mais commence par « Le », pas par « Taux ».
        var avis = new AvisImpotRevenuFictif
        {
            ExplicationPremier =
            [
                "Il correspond au taux auquel l'ensemble des revenus de votre foyer fiscal déclarés pour 2025 est taxé : 1 234 € sur 9 876 €",
                "Le taux " + AvisImpotRevenuFictif.Masque + " d'imposition " + AvisImpotRevenuFictif.Masque + " du taux de prélèvement de 7,5 % et de 11 497 €",
            ],
            ExplicationSecond = ["Le taux marginal correspond au taux de la tranche la plus élevée du barème de 29 315 € à 83 823 € pour l'année 2025"],
        };

        var r = Reconnu(avis);

        var moyen = V(r, "taux-moyen");
        var marginal = V(r, "taux-marginal");
        Assert.Equal(12.5m, moyen.Valeur);
        Assert.Equal(30m, marginal.Valeur);
        Assert.Equal(NiveauValeurAvis.AVerifier, moyen.Niveau);
        Assert.Equal(NiveauValeurAvis.AVerifier, marginal.Niveau);
        Assert.Equal(MotifTaux, moyen.Motif);
        decimal[] interdits = [1234m, 9876m, 7.5m, 11497m, 29315m, 83823m, 11m];
        Assert.All(r.Valeurs.Where(v => v.PosteId is "taux-moyen" or "taux-marginal"), v => Assert.DoesNotContain(v.Valeur!.Value, interdits));
    }

    /// <summary>Réserve exacte des deux taux (J39b, V179) : libellés copiés par Broly, définition du taux moyen contradictoire entre la FAQ et l'avis.</summary>
    internal const string MotifTaux = "libellés copiés par Broly, non sourcés officiellement ; définition du taux moyen contradictoire entre FAQ et avis : jamais comparé ni saisi : à vérifier";

    [Fact]
    public void Un_taux_avec_son_signe_pourcent_separe_est_lu_comme_celui_qui_le_colle_au_nombre()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { TauxPremier = "12,5 %", TauxSecond = "30,0 %" });

        Assert.Equal(12.5m, V(r, "taux-moyen").Valeur);
        Assert.Equal(30.0m, V(r, "taux-marginal").Valeur);
    }

    [Fact]
    public void Aucune_valeur_ne_vient_de_la_page_1_ni_du_detail_des_revenus_hors_l_impot_net_et_seuls_les_postes_attendus_sont_rendus()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        // J39b : le total de l'impôt net (page 2, colonne Total) et les parts (cadre de la situation, absent de ce PDF) sont désormais lus ; tout le reste vient de la page 3 (ou n'est pas trouvé : page 0).
        Assert.All(r.Valeurs.Where(v => v.PosteId != "impot-net"), v => Assert.True(v.Page is 3 or 0, v.PosteId));
        Assert.Equal(2, V(r, "impot-net").Page);
        Assert.Equal(
            ["deficit-2021", "deficit-2022", "deficit-2023", "deficit-2024", "impot-du", "impot-net", "parts", "plafond-declarant-1", "plafond-declarant-2", "plafond-total-declarant-1", "plafond-total-declarant-2", "rfr", "taux-marginal", "taux-moyen"],
            r.Valeurs.Select(v => v.PosteId).Order(StringComparer.Ordinal).ToArray());
        // Aucun montant du texte explicatif, de l'échéancier, du détail des revenus (hors le total de l'impôt net, lu à part) ni de l'explication des taux.
        decimal[] interdits = [1234m, 411m, 4399m, 1500m, 11497m, 29315m, 83823m, 9876m, 50000m, 45000m, 4600m, 30000m, 20000m];
        Assert.All(r.Valeurs, v => Assert.DoesNotContain(v.Valeur ?? -1m, interdits));
    }

    [Fact]
    public void Les_rappels_disent_que_l_impot_et_les_taux_ne_sont_jamais_saisis_sans_nier_les_parts_ni_les_reports_et_que_le_taux_de_prelevement_n_est_pas_imprime()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        Assert.Contains(
            "L'impôt et les taux ne sont jamais saisis ; le taux de prélèvement à la source n'est pas imprimé sur l'avis.",
            r.Rappels);
        // Les parts sont proposées au module Taxe foncière : aucun rappel ne dit qu'elles ne sont jamais saisies.
        Assert.DoesNotContain(r.Rappels, x => x.Contains("parts et les taux", StringComparison.Ordinal));
        // L'avis des revenus précédents propose des reports dans des cases de l'impôt sur le revenu : le rappel fixe ne le nie pas.
        var precedent = Reconnu(new AvisImpotRevenuFictif { Annee = 2024 });
        Assert.DoesNotContain(precedent.Rappels, x => x.Contains("rien n'est écrit", StringComparison.Ordinal) || x.Contains("parts et les taux", StringComparison.Ordinal));
        Assert.Contains(r.Rappels, x => x.Contains("revenus 2026", StringComparison.Ordinal) && x.Contains("jamais saisis", StringComparison.Ordinal));
    }

    [Fact]
    public void Aucun_poste_de_prelevement_a_la_source_n_est_rendu_et_l_impot_et_les_parts_ne_sont_rendus_qu_en_controle_ou_a_verifier()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        // Le taux de prélèvement à la source n'est pas imprimé sur l'avis (D58) : aucun poste. L'impôt net / dû est de contrôle seul (J39b) ; les parts ne sont jamais « lues » sans position confirmée.
        Assert.DoesNotContain(r.Valeurs, v => v.PosteId.Contains("prelevement", StringComparison.Ordinal));
        Assert.All(r.Valeurs.Where(v => v.PosteId.StartsWith("impot", StringComparison.Ordinal)), v => Assert.True(v.ControleSeul && v.Niveau != NiveauValeurAvis.Lu, v.PosteId));
        Assert.NotEqual(NiveauValeurAvis.Lu, V(r, "parts").Niveau);
    }

    // --- Avis des revenus précédents (2024) : seuls les reports ---------------------------------------------------------------------------------

    private static AvisImpotRevenuFictif Avis2024()
    {
        var avis = new AvisImpotRevenuFictif { Annee = 2024 };
        avis.Deficits.Clear();
        for (var an = 2015; an <= 2024; an++)
        {
            avis.Deficits.Add((an, (100 * (an - 2014)).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        return avis;
    }

    [Fact]
    public void Un_avis_2024_est_reconnu_comme_celui_des_revenus_precedents()
    {
        var r = Reconnu(Avis2024());

        Assert.Equal(2024, r.AnneeRevenus);
        Assert.Equal(NatureAvisImpotRevenu.MillesimePrecedent, r.Nature);
        Assert.Contains(r.Rappels, x => x.Contains("revenus 2024", StringComparison.Ordinal) && x.Contains("reports", StringComparison.Ordinal));
    }

    [Fact]
    public void Les_deficits_d_un_avis_2024_de_2015_a_2024_visent_les_cases_5GA_a_5GJ_toujours_a_verifier()
    {
        var r = Reconnu(Avis2024());

        var deficits = Deficits(r).ToList();
        Assert.Equal(10, deficits.Count);
        Assert.Equal(["5GA", "5GB", "5GC", "5GD", "5GE", "5GF", "5GG", "5GH", "5GI", "5GJ"], deficits.Select(v => v.Cle).ToArray());
        Assert.Equal([100m, 200m, 300m, 400m, 500m, 600m, 700m, 800m, 900m, 1000m], deficits.Select(v => v.Valeur!.Value).ToArray());
        Assert.All(deficits, v =>
        {
            Assert.False(v.ControleSeul);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Contains("mise en page constatée sur un avis des revenus 2025 seulement", v.Motif, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Une_annee_d_origine_anterieure_a_2015_est_ignoree_pour_delai_de_dix_ans_expire()
    {
        var avis = Avis2024();
        avis.Deficits.Insert(0, (2014, "50"));

        var v = Deficits(Reconnu(avis)).Single(d => d.PosteId == "deficit-2014");

        Assert.True(v.ControleSeul);
        Assert.Equal("controle.deficit-2014", v.Cle);
        Assert.Contains("année antérieure à 2015 : hors des cases 5GA à 5GJ", v.Motif, StringComparison.Ordinal);
        Assert.Equal(50m, v.Valeur);
    }

    [Fact]
    public void Une_annee_d_origine_posterieure_a_2024_est_ignoree_comme_hors_millesime()
    {
        var avis = Avis2024();
        avis.Deficits.Add((2025, "60"));

        var v = Deficits(Reconnu(avis)).Single(d => d.PosteId == "deficit-2025");

        Assert.True(v.ControleSeul);
        Assert.Equal("controle.deficit-2025", v.Cle);
        Assert.Contains("hors millésime", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_plafond_des_cotisations_versees_en_2025_d_un_avis_2024_vise_6PS_et_6PT_toujours_a_verifier()
    {
        var r = Reconnu(Avis2024());

        var p1 = V(r, "plafond-declarant-1");
        var p2 = V(r, "plafond-declarant-2");
        Assert.Equal(("6PS", 10000m), (p1.Cle, p1.Valeur));
        Assert.Equal(("6PT", 7000m), (p2.Cle, p2.Valeur));
        Assert.All(new[] { p1, p2 }, v =>
        {
            Assert.False(v.ControleSeul);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Contains("mise en page constatée sur un avis des revenus 2025 seulement", v.Motif, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Le_revenu_fiscal_de_reference_et_les_taux_d_un_avis_2024_ne_sont_pas_applicables()
    {
        var r = Reconnu(Avis2024());

        foreach (var id in new[] { "rfr", "taux-moyen", "taux-marginal" })
        {
            var v = V(r, id);
            Assert.True(v.ControleSeul, id);
            Assert.Equal("controle." + id, v.Cle);
            Assert.Contains("revenus 2024 : ne sont pas ceux des revenus 2025", v.Motif, StringComparison.Ordinal);
            Assert.NotNull(v.Valeur);
        }
    }

    [Fact]
    public void L_annee_des_cotisations_et_de_l_entete_se_comparent_a_l_annee_de_l_avis_plus_un()
    {
        var r = Reconnu(Avis2024());

        // Avis 2024 : « en 2025 » (déficits) et « cotisations … en 2025 » (plafond) : aucun contrôle en échec.
        Assert.True(C(r, "entete-deficits").Reussi);
        Assert.True(C(r, "annee-cotisations").Reussi);
    }

    // --- Autres années : refus -----------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(2023)]
    [InlineData(2026)]
    [InlineData(2019)]
    public void Un_avis_d_une_autre_annee_est_refuse_par_une_phrase_qui_cite_l_annee_lue_et_les_annees_admises(int annee)
    {
        var r = Lire(new AvisImpotRevenuFictif { Annee = annee });

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Equal(annee, r.AnneeLue);
        Assert.Contains($"revenus {annee}", r.Message, StringComparison.Ordinal);
        Assert.Contains("2025", r.Message, StringComparison.Ordinal);
        Assert.Contains("2024", r.Message, StringComparison.Ordinal);
        Assert.Contains("aucun nombre n'a été lu", r.Message, StringComparison.Ordinal);
        Assert.Empty(r.Valeurs);
        Assert.Empty(r.Controles);
        Assert.Null(r.Nature);
    }

    [Fact]
    public void Un_avis_dont_l_annee_est_illisible_est_refuse_par_une_phrase_qui_le_dit()
    {
        var avis = new AvisImpotRevenuFictif();
        var pdf = avis.Extraction();
        var brouille = new ExtractionMots([.. pdf.Mots.Select(m => m.Texte == "2025" ? m with { Texte = "20X5" } : m)], pdf.PagesGlyphesNonResolus);

        var r = LectureAvisImpotRevenu.Lire(brouille);

        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Null(r.AnneeLue);
        Assert.Contains("illisible", r.Message, StringComparison.Ordinal);
        Assert.Contains("2025", r.Message, StringComparison.Ordinal);
        Assert.Empty(r.Valeurs);
    }
}
