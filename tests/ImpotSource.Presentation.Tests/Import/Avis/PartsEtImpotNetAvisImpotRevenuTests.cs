using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.Avis.AvisIr;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Nombre de parts, entier de la rangée de valeurs, impôt net et impôt dû de l'avis d'impôt sur le revenu (J39b, parties 1 et 2 ; D58). Aucun intitulé du cadre de la situation n'est lisible dans le PDF : seules les positions
/// horizontales de deux valeurs sont connues (copie du propriétaire d'un avis, hors dépôt, non sourcée officiellement) ; les positions des autres colonnes de ces tests sont inventées. PDF fictifs générés en mémoire,
/// montants inventés.
/// </summary>
public class PartsEtImpotNetAvisImpotRevenuTests
{
    private const string ReserveImpot = "périmètre non établi par une source admise ; non comparé au recalcul";

    private static AvisImpotRevenuFictif Avis() => new() { AvecSituation = true };

    // --- Nombre de parts : le nombre à virgule de la rangée de valeurs, rattaché à sa colonne par sa position ---------------------------------------

    public static TheoryData<string, decimal> PartsImprimees => new()
    {
        { "2,00", 2.00m },
        { "2,50", 2.50m },
        { "1,25", 1.25m },
    };

    [Theory]
    [MemberData(nameof(PartsImprimees))]
    public void Le_nombre_a_virgule_de_la_rangee_est_le_nombre_de_parts_propose_au_champ_de_la_taxe_fonciere_a_verifier(string imprime, decimal attendu)
    {
        var avis = Avis();
        avis.Parts = imprime;

        var v = V(Reconnu(avis), "parts");

        Assert.Equal(attendu, v.Valeur);
        Assert.Equal(imprime, v.TexteLu);
        Assert.Equal("tf.situation.parts", v.Cle);
        Assert.False(v.ControleSeul);
        Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
        Assert.Equal(2, v.Page);
        Assert.Equal("Nombre de parts", v.Libelle);
        Assert.Contains("calibré sur un seul avis", v.Motif, StringComparison.Ordinal);
        Assert.Contains("réserve", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_part_entiere_s_imprime_avec_ses_decimales_et_un_entier_sans_virgule_n_est_jamais_pris_pour_les_parts()
    {
        var avis = Avis();
        avis.Parts = "2";

        var r = Reconnu(avis);

        var v = V(r, "parts");
        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
        Assert.True(v.ControleSeul);
        Assert.Contains("nombre à virgule", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_nombres_de_pagination_et_les_dates_de_naissance_ne_sont_jamais_lus_et_une_rangee_sans_parts_donne_non_trouve()
    {
        var avis = Avis();
        avis.Parts = null;

        var r = Reconnu(avis);

        var v = V(r, "parts");
        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
        Assert.True(v.ControleSeul);
        Assert.DoesNotContain(r.Valeurs, x => x.PosteId.StartsWith("entier-", StringComparison.Ordinal) || x.PosteId == "enfants-residence-exclusive");
    }

    [Fact]
    public void Sans_rangee_de_valeurs_les_parts_sont_non_trouvees_et_aucun_entier_n_est_rendu()
    {
        var avis = Avis();
        avis.AvecRangeeDeValeurs = false;

        var r = Reconnu(avis);

        var v = V(r, "parts");
        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
        Assert.Contains("rangée", v.Motif, StringComparison.Ordinal);
        Assert.DoesNotContain(r.Valeurs, x => x.PosteId.StartsWith("entier-", StringComparison.Ordinal) || x.PosteId == "enfants-residence-exclusive");
    }

    [Fact]
    public void Sans_cadre_de_la_situation_les_parts_sont_non_trouvees_sans_exception()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        var v = V(r, "parts");
        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
        Assert.True(v.ControleSeul);
    }

    [Fact]
    public void Un_nombre_a_virgule_hors_de_la_zone_de_la_colonne_des_parts_n_est_pas_pris_pour_les_parts()
    {
        var avis = Avis();
        avis.XDesParts = 300;

        var v = V(Reconnu(avis), "parts");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
        Assert.Contains("hors", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Deux_nombres_a_virgule_dans_la_zone_rendent_les_parts_ambigues_sans_valeur_retenue()
    {
        var avis = Avis();
        avis.XDesParts = 506;
        avis.AutresNombresDeLaRangee.Add((478, "3,00"));

        var v = V(Reconnu(avis), "parts");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.Ambigu, v.Niveau);
        Assert.Equal([3.00m, 2.00m], v.Candidats.ToArray());
        Assert.True(v.ControleSeul);
    }

    [Fact]
    public void Deux_lignes_portant_un_nombre_a_virgule_rendent_les_parts_ambigues_sans_valeur_retenue()
    {
        var avis = Avis();
        avis.SecondeLigneADecimaux = (497, 650, "1,50");

        var v = V(Reconnu(avis), "parts");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.Ambigu, v.Niveau);
        Assert.Contains("plusieurs lignes", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_nombre_a_virgule_hors_zone_sur_la_meme_rangee_ne_perturbe_pas_les_parts_lues_dans_la_zone()
    {
        var avis = Avis();
        avis.AutresNombresDeLaRangee.Add((300, "1,50"));

        var v = V(Reconnu(avis), "parts");

        Assert.Equal(2.00m, v.Valeur);
    }

    // --- Entiers de la rangée : colonne connue seulement à la position relevée -------------------------------------------------------------------------

    [Fact]
    public void Un_entier_a_la_position_relevee_est_etiquete_enfants_mineurs_ou_handicapes_en_residence_exclusive_a_verifier_jamais_ecrit_et_non_compare()
    {
        var avis = Avis();
        avis.EnfantsResidenceExclusive = "2";

        var r = Reconnu(avis);

        var v = V(r, "enfants-residence-exclusive");
        Assert.Equal(2m, v.Valeur);
        Assert.Equal("Enfants mineurs ou handicapés (résidence exclusive)", v.Libelle);
        Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
        Assert.True(v.ControleSeul);
        Assert.Equal("controle.enfants-residence-exclusive", v.Cle);
        Assert.Contains("non comparé au recalcul", v.Motif, StringComparison.Ordinal);
        Assert.Equal(2m, V(r, "parts").Valeur);
    }

    [Fact]
    public void Un_entier_a_une_autre_position_est_de_colonne_non_determinee_a_verifier_jamais_ecrit_et_les_parts_sont_inchangees()
    {
        var avis = Avis();
        avis.AutresNombresDeLaRangee.Add((340, "1"));

        var r = Reconnu(avis);

        Assert.DoesNotContain(r.Valeurs, x => x.PosteId == "enfants-residence-exclusive");
        var v = V(r, "entier-colonne-non-determinee-1");
        Assert.Equal(1m, v.Valeur);
        Assert.Contains("colonne non déterminée", v.Libelle, StringComparison.Ordinal);
        Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
        Assert.True(v.ControleSeul);
        Assert.Equal(2.00m, V(r, "parts").Valeur);
    }

    [Fact]
    public void Un_entier_en_residence_exclusive_et_un_autre_ailleurs_sont_rendus_chacun_a_sa_place_dans_l_ordre_des_positions()
    {
        var avis = Avis();
        avis.EnfantsResidenceExclusive = "3";
        avis.AutresNombresDeLaRangee.Add((340, "1"));

        var r = Reconnu(avis);

        Assert.Equal(3m, V(r, "enfants-residence-exclusive").Valeur);
        Assert.Equal(1m, V(r, "entier-colonne-non-determinee-1").Valeur);
        Assert.Equal(2.00m, V(r, "parts").Valeur);
    }

    [Fact]
    public void Des_nombres_dans_les_colonnes_des_enfants_majeurs_ou_des_personnes_recueillies_ne_perturbent_pas_les_parts_et_ne_sont_pas_pris_pour_la_residence_exclusive()
    {
        var avis = Avis();
        avis.AutresNombresDeLaRangee.Add((212, "1"));
        avis.AutresNombresDeLaRangee.Add((430, "2"));

        var r = Reconnu(avis);

        Assert.Equal(2.00m, V(r, "parts").Valeur);
        Assert.DoesNotContain(r.Valeurs, x => x.PosteId == "enfants-residence-exclusive");
        Assert.Equal([1m, 2m], r.Valeurs.Where(x => x.PosteId.StartsWith("entier-colonne-non-determinee-", StringComparison.Ordinal)).Select(x => x.Valeur!.Value).ToArray());
    }

    [Fact]
    public void Deux_entiers_dans_la_zone_de_la_residence_exclusive_sont_ambigus_sans_valeur_retenue()
    {
        var avis = Avis();
        avis.EnfantsResidenceExclusive = "2";
        avis.AutresNombresDeLaRangee.Add((160, "4"));

        var v = V(Reconnu(avis), "enfants-residence-exclusive");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.Ambigu, v.Niveau);
        Assert.True(v.ControleSeul);
    }

    // --- Avis des revenus précédents : parts non applicables -------------------------------------------------------------------------------------

    [Fact]
    public void Sur_un_avis_des_revenus_precedents_les_parts_sont_lues_mais_non_applicables_avec_le_motif_revenus_precedents()
    {
        var avis = Avis();
        avis.Annee = 2024;
        avis.EnfantsResidenceExclusive = "1";

        var r = Reconnu(avis);

        var v = V(r, "parts");
        Assert.Equal(2.00m, v.Valeur);
        Assert.True(v.ControleSeul);
        Assert.Equal("controle.parts", v.Cle);
        Assert.Contains("revenus 2024 : ne sont pas ceux des revenus 2025", v.Motif, StringComparison.Ordinal);
        Assert.True(V(r, "enfants-residence-exclusive").ControleSeul);
    }

    // --- Impôt net : « Total de l'impôt sur le revenu net », colonne Total, par position ----------------------------------------------------------

    [Fact]
    public void Le_total_de_l_impot_sur_le_revenu_net_est_lu_dans_la_colonne_Total_a_verifier_en_controle_seul_avec_la_reserve_de_perimetre()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        var v = V(r, "impot-net");

        Assert.Equal(4100m, v.Valeur);
        Assert.Equal("4 100", v.TexteLu);
        Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
        Assert.True(v.ControleSeul);
        Assert.Equal("controle.impot-net", v.Cle);
        Assert.Equal(2, v.Page);
        Assert.Contains(ReserveImpot, v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_libelle_colle_a_ses_points_de_conduite_en_un_seul_mot_est_lu_de_la_meme_facon()
    {
        var v = V(Reconnu(new AvisImpotRevenuFictif { PointsCollesALImpotNet = true, ImpotNetTotal = "5 321" }), "impot-net");

        Assert.Equal(5321m, v.Valeur);
        Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
    }

    [Fact]
    public void La_ligne_titre_IMPOT_NET_n_est_jamais_prise_meme_si_un_nombre_y_est_place()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { NombreSurLeTitreImpotNet = "9 999" });

        Assert.Equal(4100m, V(r, "impot-net").Valeur);
        Assert.DoesNotContain(r.Valeurs, x => x.Valeur == 9999m);
    }

    [Fact]
    public void Une_ligne_net_sans_montant_dans_la_colonne_Total_est_non_trouvee_meme_avec_un_nombre_sur_le_titre_et_des_montants_dans_les_colonnes_des_declarants()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { ImpotNetTotal = null, NombreSurLeTitreImpotNet = "9 999" });

        var v = V(r, "impot-net");
        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
        Assert.True(v.ControleSeul);
        Assert.Contains("colonne Total", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_la_ligne_du_total_de_l_impot_net_le_poste_est_non_trouve_sans_exception()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { AvecImpotNet = false });

        var v = V(r, "impot-net");
        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
        Assert.Contains("non trouvée", v.Motif, StringComparison.Ordinal);
    }

    // --- Version 1 du descripteur (figée) : sans les sections de la version 2, rien n'est lu et rien ne lève ----------------------------------------

    [Fact]
    public void Avec_la_version_1_du_descripteur_qui_n_a_pas_les_sections_les_parts_et_l_impot_sont_non_trouves_sans_exception_et_le_reste_est_inchange()
    {
        var v1 = RegistreDescripteurs.ToutesLesVersions().Single(d => d.Id == AvisImpotRevenuFictif.IdDescripteur && d.Version == 1);
        var avis = Avis();
        avis.AvecRecapitulatif = true;

        var r = LectureAvisImpotRevenu.Lire(avis.Extraction(), [v1]);

        Assert.True(r.EstReconnu);
        foreach (var id in new[] { "parts", "impot-net", "impot-du" })
        {
            var v = V(r, id);
            Assert.Null(v.Valeur);
            Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
            Assert.Contains("section absente du descripteur", v.Motif, StringComparison.Ordinal);
        }

        Assert.Equal(45678m, V(r, "rfr").Valeur);
        Assert.Equal(4, Deficits(r).Count());
        Assert.False(C(r, "coherence-impot-net-et-impot-du").Evaluable);
    }

    // --- Impôt dû : « Impôt sur le revenu AAAA dû » (page 3) --------------------------------------------------------------------------------------

    [Fact]
    public void L_impot_sur_le_revenu_dû_est_le_montant_a_droite_apres_du_ni_l_annee_ni_le_renvoi_du_libelle_ne_sont_des_montants()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { AvecRecapitulatif = true, ImpotDu = "5 555" });

        var v = V(r, "impot-du");
        Assert.Equal(5555m, v.Valeur);
        Assert.Equal("5 555", v.TexteLu);
        Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
        Assert.True(v.ControleSeul);
        Assert.Equal("controle.impot-du", v.Cle);
        Assert.Equal(3, v.Page);
        Assert.Contains(ReserveImpot, v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_le_repere_du_recapitulatif_l_impot_du_est_non_trouve_sans_exception()
    {
        var v = V(Reconnu(new AvisImpotRevenuFictif()), "impot-du");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
        Assert.True(v.ControleSeul);
    }

    [Fact]
    public void Une_ligne_dû_sans_montant_est_non_trouvee_et_l_annee_n_est_pas_prise_pour_le_montant()
    {
        var v = V(Reconnu(new AvisImpotRevenuFictif { AvecRecapitulatif = true, ImpotDu = null }), "impot-du");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
    }

    [Fact]
    public void Les_lignes_de_retenue_de_solde_et_de_total_a_payer_ne_sont_pas_lues()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { AvecRecapitulatif = true });

        Assert.DoesNotContain(r.Valeurs, x => x.Valeur is 777m or 321m or 654m or -777m);
        Assert.Equal(
            ["deficit-2021", "deficit-2022", "deficit-2023", "deficit-2024", "impot-du", "impot-net", "parts", "plafond-declarant-1", "plafond-declarant-2", "plafond-total-declarant-1", "plafond-total-declarant-2", "rfr", "taux-marginal", "taux-moyen"],
            r.Valeurs.Select(v => v.PosteId).Order(StringComparer.Ordinal).ToArray());
    }

    // --- Cohérence des deux lignes : égalité stricte -----------------------------------------------------------------------------------------------

    [Fact]
    public void Deux_montants_egaux_donnent_un_controle_reussi_et_les_deux_lignes_restent_a_verifier_sans_ecart()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { AvecRecapitulatif = true });

        var c = C(r, "coherence-impot-net-et-impot-du");
        Assert.True(c.Evaluable);
        Assert.True(c.Reussi);
        Assert.All(new[] { V(r, "impot-net"), V(r, "impot-du") }, v =>
        {
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.DoesNotContain("écart", v.Motif, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Deux_montants_differents_donnent_un_controle_en_echec_et_les_deux_lignes_affichent_l_ecart()
    {
        var r = Reconnu(new AvisImpotRevenuFictif { AvecRecapitulatif = true, ImpotDu = "4 150" });

        var c = C(r, "coherence-impot-net-et-impot-du");
        Assert.True(c.Evaluable);
        Assert.False(c.Reussi);
        Assert.Contains("4100", c.Detail.Replace(" ", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.Contains("4150", c.Detail.Replace(" ", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.All(new[] { V(r, "impot-net"), V(r, "impot-du") }, v =>
        {
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Contains("écart de 50", v.Motif, StringComparison.Ordinal);
            Assert.NotNull(v.Valeur);
        });
    }

    [Fact]
    public void Une_ligne_absente_rend_le_controle_non_evaluable_sans_ecart_affiche()
    {
        var r = Reconnu(new AvisImpotRevenuFictif());

        var c = C(r, "coherence-impot-net-et-impot-du");
        Assert.False(c.Evaluable);
        Assert.DoesNotContain("écart", V(r, "impot-net").Motif ?? string.Empty, StringComparison.Ordinal);
    }

    // --- Avis des revenus précédents : impôt montré avec le motif revenus précédents -----------------------------------------------------------------

    [Fact]
    public void Sur_un_avis_des_revenus_precedents_l_impot_net_porte_le_motif_revenus_precedents()
    {
        var avis = new AvisImpotRevenuFictif { Annee = 2024 };

        var v = V(Reconnu(avis), "impot-net");

        Assert.Equal(4100m, v.Valeur);
        Assert.True(v.ControleSeul);
        Assert.Contains("revenus 2024 : ne sont pas ceux des revenus 2025", v.Motif, StringComparison.Ordinal);
    }
}
