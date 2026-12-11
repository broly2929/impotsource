using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.Avis.AvisIr;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Avis d'impôt sur le revenu des <b>revenus 2024</b> (J39b, partie 2 ; D58, V178) : PDF fictif reconstitué d'après les seules positions relevées par Broly sur son avis (copie hors dépôt, non sourcée officiellement ; montants
/// et mots inventés, « zorg » pour un mot masqué). Le constat porte sur la <b>mise en page</b> : signe collé au montant, points collés, impôt dû à l'année au milieu du libellé, trois déficits, explication des taux plus longue.
/// Aucune de ces lectures n'est confirmée par une source officielle : toute valeur applicable reste « à vérifier ».
/// </summary>
public class AvisImpotRevenu2024Tests
{
    private const string MotifReserve = "mise en page constatée sur un avis des revenus 2025 seulement, correspondance non confirmée : à vérifier";

    private const string MotifRevenusPrecedents = "revenus 2024 : ne sont pas ceux des revenus 2025";

    private static ResultatAvisImpotRevenu Lu(AvisImpotRevenu2024Fictif avis)
    {
        var r = LectureAvisImpotRevenu.Lire(avis.Extraction());
        Assert.True(r.EstReconnu, "Avis attendu reconnu, refus : " + r.Motif + " " + r.Message);
        return r;
    }

    [Fact]
    public void L_avis_des_revenus_2024_reconstitue_est_reconnu_comme_celui_des_revenus_precedents()
    {
        var r = Lu(new AvisImpotRevenu2024Fictif());

        Assert.Equal(NatureAvisImpotRevenu.MillesimePrecedent, r.Nature);
        Assert.Equal(2024, r.AnneeRevenus);
    }

    // --- Déficits : trois années, points collés à l'année, en-tête « en 2025 à … en 2026 » -----------------------------------------------------------------

    [Fact]
    public void Les_trois_deficits_reportables_visent_5GH_5GI_5GJ_a_verifier_avec_l_en_tete_de_la_declaration_2025()
    {
        var r = Lu(new AvisImpotRevenu2024Fictif());

        var deficits = Deficits(r).OrderBy(v => v.PosteId, StringComparer.Ordinal).ToList();
        Assert.Equal(["deficit-2022", "deficit-2023", "deficit-2024"], deficits.Select(v => v.PosteId).ToArray());
        Assert.Equal([1100m, 2200m, 3300m], deficits.Select(v => v.Valeur!.Value).ToArray());
        Assert.Equal(["5GH", "5GI", "5GJ"], deficits.Select(v => v.Cle).ToArray());
        Assert.All(deficits, v =>
        {
            Assert.False(v.ControleSeul);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Equal(MotifReserve, v.Motif);
            Assert.Equal(3, v.Page);
        });
        Assert.True(C(r, "entete-deficits").Reussi);
        Assert.Contains("première année lue 2025, attendue 2025", C(r, "entete-deficits").Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_en_tete_en_2026_a_la_place_de_en_2025_met_les_trois_deficits_a_verifier_avec_le_motif_de_l_en_tete_sans_aucune_case_5G()
    {
        var pdf = Lu(new AvisImpotRevenu2024Fictif { AnneeEnTeteDeficits = 2026 });

        var deficits = Deficits(pdf).ToList();
        Assert.Equal(3, deficits.Count);
        Assert.All(deficits, v =>
        {
            Assert.True(v.ControleSeul);
            Assert.StartsWith("controle.", v.Cle, StringComparison.Ordinal);
            Assert.Contains("en-tête des déficits non confirmé : aucune case 5G visée", v.Motif, StringComparison.Ordinal);
        });
        Assert.False(C(pdf, "entete-deficits").Reussi);
    }

    [Fact]
    public void La_ligne_des_deficits_anterieurs_imputes_de_la_page_2_n_est_jamais_un_deficit_reportable()
    {
        var r = Lu(new AvisImpotRevenu2024Fictif());

        // Page 2 : « Déficits des locations meublées … antérieurs imputés en 2024…. » (valeur x = 430, ici 1 050) : hors de la page de synthèse, jamais lue.
        Assert.DoesNotContain(r.Valeurs, v => v.Valeur == 1050m);
        Assert.Equal(3, Deficits(r).Count());
    }

    // --- Plafonds : signes collés aux montants dans un même segment, colonnes x 339/419 (signe) et 342/422 (sans signe) ------------------------------------

    [Fact]
    public void Les_plafonds_des_deux_declarants_a_signes_colles_visent_6PS_et_6PT_a_verifier_et_les_sommes_concordent()
    {
        var r = Lu(new AvisImpotRevenu2024Fictif());

        var p1 = V(r, "plafond-declarant-1");
        var p2 = V(r, "plafond-declarant-2");
        Assert.Equal(10000m, p1.Valeur);
        Assert.Equal(7000m, p2.Valeur);
        Assert.Equal("6PS", p1.Cle);
        Assert.Equal("6PT", p2.Cle);
        Assert.All(new[] { p1, p2 }, v =>
        {
            Assert.False(v.ControleSeul);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Equal(MotifReserve, v.Motif);
        });
        // 1 000 (sans signe) + 2 000 (« + 2 000 ») + 3 000 (« + 3 000 ») + 4 000 (« + 4 000 ») = 10 000 ; « = 10 000 » : le signe collé n'est pas un montant.
        Assert.True(C(r, "somme-plafond-declarant-1").Reussi);
        Assert.True(C(r, "somme-plafond-declarant-2").Reussi);
        Assert.True(C(r, "annee-cotisations").Reussi);
        Assert.Equal(12000m, V(r, "plafond-total-declarant-1").Valeur);
        Assert.Equal(11000m, V(r, "plafond-total-declarant-2").Valeur);
    }

    [Fact]
    public void Un_plafond_a_signe_colle_faux_met_la_somme_en_echec_et_le_plafond_a_verifier_avec_le_motif_de_la_somme()
    {
        var avis = new AvisImpotRevenu2024Fictif { NonUtilise2023 = ["2 500", "1 500"] };

        var r = Lu(avis);

        Assert.False(C(r, "somme-plafond-declarant-1").Reussi);
        Assert.Contains("somme des plafonds non utilisés et du plafond sur les revenus (10500) différente du plafond lu", V(r, "plafond-declarant-1").Motif, StringComparison.Ordinal);
        Assert.True(C(r, "somme-plafond-declarant-2").Reussi);
    }

    [Fact]
    public void Le_repere_de_fin_du_plafond_repris_dans_l_explication_d_un_taux_ne_rend_plus_le_bloc_illisible_avec_la_version_3_et_l_ancienne_version_l_atteste()
    {
        var avis = new AvisImpotRevenu2024Fictif();
        var v2 = RegistreDescripteurs.ToutesLesVersions().Single(d => d.Id == AvisImpotRevenuFictif.IdDescripteur && d.Version == 2);

        var ancien = LectureAvisImpotRevenu.Lire(avis.Extraction(), [v2]);

        Assert.True(ancien.EstReconnu);
        var p = V(ancien, "plafond-declarant-1");
        Assert.Null(p.Valeur);
        Assert.Contains("repère de fin présent sur plusieurs lignes", p.Motif, StringComparison.Ordinal);
        Assert.Equal(3, RegistreDescripteurs.Tous().Single(d => d.Id == AvisImpotRevenuFictif.IdDescripteur).Version);
        Assert.Equal(10000m, V(Lu(avis), "plafond-declarant-1").Valeur);
    }

    // --- Texte explicatif à nombres, pagination, renvois, lignes de solde : jamais lus ---------------------------------------------------------------------

    [Fact]
    public void Aucun_nombre_du_texte_explicatif_de_la_pagination_des_renvois_ni_des_lignes_de_solde_n_est_lu()
    {
        var r = Lu(new AvisImpotRevenu2024Fictif());

        Assert.Equal(
            ["deficit-2022", "deficit-2023", "deficit-2024", "enfants-residence-exclusive", "impot-du", "impot-net", "parts", "plafond-declarant-1", "plafond-declarant-2", "plafond-total-declarant-1", "plafond-total-declarant-2", "rfr", "taux-marginal", "taux-moyen"],
            r.Valeurs.Select(v => v.PosteId).Order(StringComparer.Ordinal).ToArray());
        // Page 1 (échéancier, taux de 12,5 %), explication des taux (1 234, 9 876, 7,5, 500, 300, 11 498, 29 315, 83 823, 41, 1 500, 2025), retenue à la source (777), solde (321), total à payer (654), réductions (300, 500).
        decimal[] interdits = [1234m, 411m, 4399m, 9876m, 7.5m, 500m, 300m, 11498m, 29315m, 29316m, 83823m, 41m, 1500m, 777m, 321m, 654m, 11m, 50000m, 45000m, 4600m, 1050m, 2025m, 2024m];
        Assert.All(r.Valeurs.Where(v => v.PosteId != "rfr"), v => Assert.DoesNotContain(v.Valeur ?? -1m, interdits));
    }

    // --- Revenu fiscal de référence et taux : non applicables à un avis des revenus précédents ---------------------------------------------------------------

    [Fact]
    public void Le_revenu_fiscal_de_reference_et_les_deux_taux_de_l_avis_2024_sont_lus_en_controle_seul_avec_le_motif_revenus_precedents()
    {
        var r = Lu(new AvisImpotRevenu2024Fictif());

        var rfr = V(r, "rfr");
        Assert.Equal(45678m, rfr.Valeur);
        Assert.True(rfr.ControleSeul);
        Assert.Equal("controle.rfr", rfr.Cle);
        Assert.Equal(MotifRevenusPrecedents, rfr.Motif);
        var moyen = V(r, "taux-moyen");
        var marginal = V(r, "taux-marginal");
        Assert.Equal(12.5m, moyen.Valeur);
        Assert.Equal(30m, marginal.Valeur);
        Assert.All(new[] { moyen, marginal }, v =>
        {
            Assert.True(v.ControleSeul);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Equal(LectureAvisImpotRevenuTests.MotifTaux + " ; " + MotifRevenusPrecedents, v.Motif);
        });
    }

    [Fact]
    public void Une_phrase_d_explication_qui_cite_le_taux_d_imposition_et_le_taux_de_prelevement_n_est_pas_une_ligne_de_taux()
    {
        // L'explication contient « Le taux … d'imposition … du taux de prélèvement à la … » (nombres : 7,5 %) : elle ne commence pas par « Taux », il n'y a que deux lignes de taux.
        var r = Lu(new AvisImpotRevenu2024Fictif());

        Assert.Equal(NiveauValeurAvis.AVerifier, V(r, "taux-moyen").Niveau);
        Assert.Equal(NiveauValeurAvis.AVerifier, V(r, "taux-marginal").Niveau);
        Assert.Equal(12.5m, V(r, "taux-moyen").Valeur);
    }

    // --- Parts, entiers et impôt : non applicables aux revenus 2025, contrôle seul ---------------------------------------------------------------------------

    [Fact]
    public void Les_parts_et_l_enfant_de_la_rangee_d_un_avis_2024_sont_de_controle_seul_et_jamais_ecrits()
    {
        var r = Lu(new AvisImpotRevenu2024Fictif());

        var parts = V(r, "parts");
        Assert.Equal(2.00m, parts.Valeur);
        Assert.True(parts.ControleSeul);
        Assert.Equal("controle.parts", parts.Cle);
        Assert.Equal(NiveauValeurAvis.AVerifier, parts.Niveau);
        Assert.Contains(MotifRevenusPrecedents, parts.Motif, StringComparison.Ordinal);
        Assert.Equal(2, parts.Page);
        var enfants = V(r, "enfants-residence-exclusive");
        Assert.Equal(1m, enfants.Valeur);
        Assert.True(enfants.ControleSeul);
        Assert.Contains(MotifRevenusPrecedents, enfants.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void L_impot_net_de_la_colonne_total_et_l_impot_du_a_l_annee_au_milieu_sont_lus_en_controle_seul_et_concordent()
    {
        var r = Lu(new AvisImpotRevenu2024Fictif { ImpotNet = "4 100", ImpotDu = "4 100" });

        var net = V(r, "impot-net");
        var du = V(r, "impot-du");
        // « Impôt sur le revenu 2024 dû » : l'année (2024), le renvoi surélevé (1) et le « : » ne sont pas des montants ; « Total de l'impôt sur le revenu net……. » est un seul segment.
        Assert.Equal(4100m, net.Valeur);
        Assert.Equal(4100m, du.Valeur);
        Assert.Equal(2, net.Page);
        Assert.Equal(3, du.Page);
        Assert.All(new[] { net, du }, v =>
        {
            Assert.True(v.ControleSeul);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Contains("périmètre non établi par une source admise ; non comparé au recalcul", v.Motif, StringComparison.Ordinal);
            Assert.Contains(MotifRevenusPrecedents, v.Motif, StringComparison.Ordinal);
        });
        Assert.True(C(r, "coherence-impot-net-et-impot-du").Reussi);
    }

    [Fact]
    public void Un_impot_du_different_de_l_impot_net_affiche_l_ecart_sur_les_deux_lignes_sans_rien_choisir()
    {
        var r = Lu(new AvisImpotRevenu2024Fictif { ImpotNet = "4 100", ImpotDu = "3 900" });

        Assert.False(C(r, "coherence-impot-net-et-impot-du").Reussi);
        Assert.Contains("écart de 200", V(r, "impot-net").Motif, StringComparison.Ordinal);
        Assert.Contains("écart de 200", V(r, "impot-du").Motif, StringComparison.Ordinal);
        Assert.Equal(4100m, V(r, "impot-net").Valeur);
        Assert.Equal(3900m, V(r, "impot-du").Valeur);
    }
}
