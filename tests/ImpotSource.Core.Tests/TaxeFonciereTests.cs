using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Taxe foncière sur les propriétés bâties 2026 (jalon J25, D47) : recalcul et contrôle d'un avis. Cas construits, foyers et communes fictifs ; lecture retenue de V132 (arrondi par collectivité,
/// frais par catégorie sur la somme des cotisations arrondies) et de V133 (seuil de 12 € sur le total de l'avis, frais compris). Aucun simulateur officiel : les valeurs sont celles d'un calcul écrit.
/// </summary>
public class TaxeFonciereTests
{
    private static readonly ParametresTaxeFonciere Parametres = FabriqueParametres.TaxeFonciere(2025);

    private static LigneCollectiviteTaxeFonciere L(CollectiviteTaxeFonciere c, decimal baseNette, decimal tauxPourcent, decimal? avis = null) => new(c, baseNette, tauxPourcent, avis);

    private static ResultatTaxeFonciere Calcul(decimal revenuNet, params LigneCollectiviteTaxeFonciere[] lignes)
        => CalculTaxeFonciere.Calculer(new AvisTaxeFonciere(revenuNet, lignes), Parametres);

    private static ResultatTaxeFonciere Calcul(AvisTaxeFonciere avis) => CalculTaxeFonciere.Calculer(avis, Parametres);

    // ---- calcul ----

    [Fact]
    public void Commune_seule_cotisation_frais_a_3_pour_cent_et_total()
    {
        var r = Calcul(4000m, L(CollectiviteTaxeFonciere.Commune, 4000m, 25m));
        Assert.Equal(1000m, r.Ligne(CodesTrace.TfCotisationCommune).Recalcul);
        Assert.Equal(30m, r.Ligne(CodesTrace.TfFraisTfpbGemapi).Recalcul);
        Assert.Equal(1030m, r.Total);
        Assert.Equal(1030m, r.MontantAPayer);
        Assert.False(r.NonMisEnRecouvrement);
    }

    [Fact]
    public void La_cotisation_est_arrondie_a_l_euro_le_plus_proche_sans_arrondi_du_taux()
    {
        // 3 217 × 23,45 % = 754,3865 -> 754 ; frais 3 % × 754 = 22,62 -> 23 ; total 777
        var r = Calcul(3217m, L(CollectiviteTaxeFonciere.Commune, 3217m, 23.45m));
        Assert.Equal(754m, r.Ligne(CodesTrace.TfCotisationCommune).Recalcul);
        Assert.Equal(23m, r.Ligne(CodesTrace.TfFraisTfpbGemapi).Recalcul);
        Assert.Equal(777m, r.Total);
    }

    [Fact]
    public void Une_fraction_egale_a_0_50_est_comptee_pour_1_sur_la_cotisation_et_sur_les_frais()
    {
        // 1 001 × 50 % = 500,50 -> 501 ; frais 3 % × 501 = 15,03 -> 15
        var r = Calcul(1001m, L(CollectiviteTaxeFonciere.Commune, 1001m, 50m));
        Assert.Equal(501m, r.Ligne(CodesTrace.TfCotisationCommune).Recalcul);
        // 50 × 3 % = 1,50 -> 2
        var f = Calcul(100m, L(CollectiviteTaxeFonciere.Commune, 100m, 50m));
        Assert.Equal(50m, f.Ligne(CodesTrace.TfCotisationCommune).Recalcul);
        Assert.Equal(2m, f.Ligne(CodesTrace.TfFraisTfpbGemapi).Recalcul);
    }

    [Fact]
    public void Chaque_cotisation_est_arrondie_avant_la_somme_et_non_le_seul_total()
    {
        // 1 002 × 20 % = 200,4 -> 200 ; 502 × 20 % = 100,4 -> 100 ; somme arrondie 300 (le total exact 300,8 donnerait 301)
        var r = Calcul(1002m, L(CollectiviteTaxeFonciere.Commune, 1002m, 20m), L(CollectiviteTaxeFonciere.EpciFiscalitePropre, 502m, 20m));
        Assert.Equal(200m, r.Ligne(CodesTrace.TfCotisationCommune).Recalcul);
        Assert.Equal(100m, r.Ligne(CodesTrace.TfCotisationEpci).Recalcul);
        Assert.Equal(300m, r.TotalCotisations);
        Assert.Equal(9m, r.Ligne(CodesTrace.TfFraisTfpbGemapi).Recalcul);
        Assert.Equal(309m, r.Total);
    }

    [Fact]
    public void Les_frais_d_une_categorie_portent_sur_la_somme_des_cotisations_arrondies_commune_epci_et_gemapi_a_3_pour_cent()
    {
        // 50 + 50 + 50 = 150 -> 3 % = 4,5 -> 5 (et non 2 + 2 + 2 = 6)
        var r = Calcul(
            100m, L(CollectiviteTaxeFonciere.Commune, 100m, 50m), L(CollectiviteTaxeFonciere.EpciFiscalitePropre, 100m, 50m), L(CollectiviteTaxeFonciere.Gemapi, 100m, 50m));
        Assert.Equal(5m, r.Ligne(CodesTrace.TfFraisTfpbGemapi).Recalcul);
        Assert.Equal(155m, r.Total);
    }

    [Fact]
    public void Syndicat_et_taxe_Ile_de_France_a_8_pour_cent_TSE_a_9_pour_cent()
    {
        // syndicat 100 + IDF 50 = 150 -> 8 % = 12 ; TSE 1 000 × 1 % = 10 -> 9 % = 0,9 -> 1
        var r = Calcul(
            1000m, L(CollectiviteTaxeFonciere.Syndicat, 1000m, 10m), L(CollectiviteTaxeFonciere.TaxeAdditionnelleIleDeFrance, 1000m, 5m), L(CollectiviteTaxeFonciere.Tse, 1000m, 1m));
        Assert.Equal(12m, r.Ligne(CodesTrace.TfFraisSyndicatsTaxeIdf).Recalcul);
        Assert.Equal(1m, r.Ligne(CodesTrace.TfFraisTse).Recalcul);
        Assert.Equal(150m + 10m + 12m + 1m, r.Total);
    }

    [Fact]
    public void Chaque_categorie_de_frais_n_apparait_que_si_elle_contient_une_taxe()
    {
        var r = Calcul(4000m, L(CollectiviteTaxeFonciere.Commune, 4000m, 25m));
        Assert.Null(r.LigneOuNull(CodesTrace.TfFraisTse));
        Assert.Null(r.LigneOuNull(CodesTrace.TfFraisSyndicatsTaxeIdf));
        Assert.Null(r.LigneOuNull(CodesTrace.TfFraisTeom));
        Assert.Null(r.LigneOuNull(CodesTrace.TfBaseTeom));
    }

    // ---- TEOM ----

    private static AvisTaxeFonciere AvisTeom(decimal revenuNet, TeomTaxeFonciere teom, params LigneCollectiviteTaxeFonciere[] lignes) => new(revenuNet, lignes, teom);

    [Fact]
    public void TEOM_cas_general_frais_a_8_pour_cent_et_lecture_alternative_de_V132()
    {
        // 4 000 × 4,25 % = 170 ; frais 8 % × 170 = 13,60 -> 14 (taux total) ; par composante 6,12 -> 6 et 7,48 -> 7 = 13 (lecture alternative, V132)
        var r = Calcul(AvisTeom(4000m, new TeomTaxeFonciere(4.25m)));
        Assert.Equal(4000m, r.Ligne(CodesTrace.TfBaseTeom).Recalcul);
        Assert.Equal(170m, r.Ligne(CodesTrace.TfCotisationTeom).Recalcul);
        Assert.Equal(14m, r.Ligne(CodesTrace.TfFraisTeom).Recalcul);
        Assert.Equal(184m, r.Total);
        Assert.Equal(13m, r.TotalFraisAlternatif);
        Assert.Equal(183m, r.TotalAlternatif);
        Assert.Contains(r.Trace, t => t.Code == CodesTrace.TfFraisAlternatif && t.Montant == 13m);
    }

    [Fact]
    public void TEOM_pendant_les_cinq_premieres_annees_de_la_part_incitative_frais_a_3_pour_cent_sur_toute_la_TEOM_part_fixe_comprise()
    {
        // part fixe 4 000 × 3 % = 120 + part incitative saisie 170 = 290 ; frais 3 % × 290 = 8,70 -> 9
        var r = Calcul(AvisTeom(4000m, new TeomTaxeFonciere(3m, PartIncitative: 170m, CinqPremieresAnnees: true)));
        Assert.Equal(290m, r.Ligne(CodesTrace.TfCotisationTeom).Recalcul);
        Assert.Equal(9m, r.Ligne(CodesTrace.TfFraisTeom).Recalcul);
        Assert.Equal(299m, r.Total);
    }

    [Fact]
    public void TEOM_avec_part_incitative_apres_les_cinq_premieres_annees_reste_a_8_pour_cent()
    {
        var r = Calcul(AvisTeom(4000m, new TeomTaxeFonciere(3m, PartIncitative: 170m)));
        Assert.Equal(290m, r.Ligne(CodesTrace.TfCotisationTeom).Recalcul);
        Assert.Equal(23m, r.Ligne(CodesTrace.TfFraisTeom).Recalcul); // 23,20
    }

    [Fact]
    public void La_base_TEOM_est_le_revenu_net_de_l_article_1388_meme_quand_une_collectivite_a_un_abattement()
    {
        var r = Calcul(AvisTeom(4000m, new TeomTaxeFonciere(4m), L(CollectiviteTaxeFonciere.Commune, 2000m, 20m)));
        Assert.Equal(4000m, r.Ligne(CodesTrace.TfBaseTeom).Recalcul);
        Assert.Equal(160m, r.Ligne(CodesTrace.TfCotisationTeom).Recalcul);
        Assert.Equal(400m, r.Ligne(CodesTrace.TfCotisationCommune).Recalcul);
    }

    // ---- seuil de 12 euros (V133) ----

    [Theory]
    [InlineData(10, 0, true)]
    [InlineData(11, 0, true)]
    [InlineData(12, 12, false)]
    [InlineData(13, 13, false)]
    public void Le_seuil_de_12_euros_est_strict_sous_12_le_montant_a_payer_est_nul(int base1, int aPayer, bool nonMis)
    {
        // taux 100 % : cotisation = base ; frais 3 % < 0,50 pour ces montants : total = base
        var r = Calcul(base1, L(CollectiviteTaxeFonciere.Commune, base1, 100m));
        Assert.Equal(base1, r.Total);
        Assert.Equal(aPayer, r.MontantAPayer);
        Assert.Equal(nonMis, r.NonMisEnRecouvrement);
        Assert.Equal(nonMis, r.Trace.Any(t => t.Code == CodesTrace.TfSeuil && t.Libelle.Contains("non mis en recouvrement (art. 1657, 2)", StringComparison.Ordinal)));
    }

    [Fact]
    public void Le_seuil_s_apprecie_sur_le_total_de_l_avis_frais_compris()
    {
        // cotisation 11 ; frais 3 % × 11 = 0,33 -> 0 : total 11 < 12 -> 0. Avec une taxe à 100 % de 11 et une TSE, total de l'avis
        var sous = Calcul(1000m, L(CollectiviteTaxeFonciere.Commune, 1000m, 1.1m)); // 11
        Assert.Equal(11m, sous.Total);
        Assert.Equal(0m, sous.MontantAPayer);
        var avec = Calcul(1000m, L(CollectiviteTaxeFonciere.Commune, 1000m, 1.1m), L(CollectiviteTaxeFonciere.Syndicat, 1000m, 0.1m)); // 11 + 1 + frais 0 + 0
        Assert.Equal(12m, avec.Total);
        Assert.Equal(12m, avec.MontantAPayer);
    }

    [Fact]
    public void Les_frais_arrondis_font_franchir_le_seuil_cotisations_11_frais_1_total_12_a_payer_12()
    {
        // TSE : 1 000 × 1,1 % = 11 (sous 12 hors frais) ; frais 9 % × 11 = 0,99 -> 1 ; total 12 : mis en recouvrement
        var r = Calcul(1000m, L(CollectiviteTaxeFonciere.Tse, 1000m, 1.1m));
        Assert.Equal(11m, r.TotalCotisations);
        Assert.Equal(1m, r.Ligne(CodesTrace.TfFraisTse).Recalcul);
        Assert.Equal(12m, r.Total);
        Assert.False(r.NonMisEnRecouvrement);
        Assert.Equal(12m, r.MontantAPayer);
    }

    [Fact]
    public void Quand_le_total_frais_compris_reste_a_11_le_montant_a_payer_est_nul()
    {
        // TSE : 1 000 × 1,0 % = 10 ; frais 9 % × 10 = 0,9 -> 1 ; total 11 < 12
        var r = Calcul(1000m, L(CollectiviteTaxeFonciere.Tse, 1000m, 1m));
        Assert.Equal(10m, r.TotalCotisations);
        Assert.Equal(11m, r.Total);
        Assert.True(r.NonMisEnRecouvrement);
        Assert.Equal(0m, r.MontantAPayer);
    }

    // ---- invariants ----

    [Fact]
    public void Invariants_total_somme_des_lignes_et_frais_egaux_au_taux_total_sur_les_cotisations_arrondies()
    {
        var r = Calcul(
            AvisTeom(
                3217m, new TeomTaxeFonciere(7.13m, PartIncitative: 25m),
                L(CollectiviteTaxeFonciere.Commune, 3217m, 23.45m), L(CollectiviteTaxeFonciere.EpciFiscalitePropre, 3000m, 4.9m), L(CollectiviteTaxeFonciere.Gemapi, 3217m, 0.4m),
                L(CollectiviteTaxeFonciere.Syndicat, 3217m, 1.87m), L(CollectiviteTaxeFonciere.Tse, 3217m, 0.31m), L(CollectiviteTaxeFonciere.TaxeAdditionnelleIleDeFrance, 3217m, 0.2m)));
        var cotisations = new[] { CodesTrace.TfCotisationCommune, CodesTrace.TfCotisationEpci, CodesTrace.TfCotisationGemapi, CodesTrace.TfCotisationSyndicat, CodesTrace.TfCotisationTse, CodesTrace.TfCotisationTaxeIdf, CodesTrace.TfCotisationTeom }
            .Select(c => r.Ligne(c).Recalcul).ToArray();
        var frais = new[] { CodesTrace.TfFraisTfpbGemapi, CodesTrace.TfFraisSyndicatsTaxeIdf, CodesTrace.TfFraisTse, CodesTrace.TfFraisTeom }.Select(c => r.Ligne(c).Recalcul).ToArray();
        Assert.Equal(cotisations.Sum() + frais.Sum(), r.Total);
        Assert.Equal(cotisations.Sum(), r.TotalCotisations);
        Assert.Equal(frais.Sum(), r.TotalFrais);
        Assert.Equal(r.Total, r.Ligne(CodesTrace.TfTotal).Recalcul);
        Assert.Equal(Math.Round((cotisations[0] + cotisations[1] + cotisations[2]) * 0.03m, 0, MidpointRounding.AwayFromZero), r.Ligne(CodesTrace.TfFraisTfpbGemapi).Recalcul);
        Assert.Equal(Math.Round((cotisations[3] + cotisations[5]) * 0.08m, 0, MidpointRounding.AwayFromZero), r.Ligne(CodesTrace.TfFraisSyndicatsTaxeIdf).Recalcul);
        Assert.Equal(Math.Round(cotisations[4] * 0.09m, 0, MidpointRounding.AwayFromZero), r.Ligne(CodesTrace.TfFraisTse).Recalcul);
        Assert.Equal(Math.Round(cotisations[6] * 0.08m, 0, MidpointRounding.AwayFromZero), r.Ligne(CodesTrace.TfFraisTeom).Recalcul);
        Assert.Equal(r.Total, r.MontantAPayer);
    }

    // ---- trace ----

    [Fact]
    public void Chaque_ligne_de_calcul_alimente_la_trace_avec_libelle_montant_et_reference()
    {
        var r = Calcul(AvisTeom(4000m, new TeomTaxeFonciere(4.25m), L(CollectiviteTaxeFonciere.Commune, 4000m, 25m)));
        foreach (var code in new[] { CodesTrace.TfCotisationCommune, CodesTrace.TfBaseTeom, CodesTrace.TfCotisationTeom, CodesTrace.TfFraisTfpbGemapi, CodesTrace.TfFraisTeom, CodesTrace.TfTotal, CodesTrace.TfAPayer })
        {
            var t = Assert.Single(r.Trace, x => x.Code == code);
            Assert.False(string.IsNullOrWhiteSpace(t.Libelle));
            Assert.False(string.IsNullOrWhiteSpace(t.Reference));
            Assert.Equal(r.Ligne(code).Recalcul, t.Montant);
            Assert.Equal(r.Ligne(code).Reference, t.Reference);
        }

        Assert.Contains("CGI art. 1657, 1", r.Ligne(CodesTrace.TfCotisationCommune).Reference, StringComparison.Ordinal);
        Assert.Contains("CGI art. 1522, I", r.Ligne(CodesTrace.TfBaseTeom).Reference, StringComparison.Ordinal);
        Assert.Contains("CGI art. 1641", r.Ligne(CodesTrace.TfFraisTeom).Reference, StringComparison.Ordinal);
        Assert.Contains("V132", r.Ligne(CodesTrace.TfFraisTeom).Reference, StringComparison.Ordinal);
        Assert.Contains("CGI art. 1657, 2", r.Ligne(CodesTrace.TfAPayer).Reference, StringComparison.Ordinal);
    }

    // ---- contrôle de l'avis ----

    [Fact]
    public void Sans_valeur_d_avis_aucun_ecart_ni_indicateur()
    {
        var r = Calcul(4000m, L(CollectiviteTaxeFonciere.Commune, 4000m, 25m));
        var l = r.Ligne(CodesTrace.TfCotisationCommune);
        Assert.Null(l.Avis);
        Assert.Null(l.Ecart);
        Assert.Null(l.Conforme);
        Assert.Null(r.Conforme);
        Assert.Equal(0m, r.EcartGlobal);
    }

    [Fact]
    public void Un_avis_conforme_a_tolerance_zero()
    {
        var avis = new AvisTaxeFonciere(
            4000m, [L(CollectiviteTaxeFonciere.Commune, 4000m, 25m, 1000m)], null, new FraisAvisTaxeFonciere(TfpbEtGemapi: 30m), TotalAvis: 1030m, MontantAPayerAvis: 1030m);
        var r = Calcul(avis);
        Assert.True(r.Conforme);
        Assert.Equal(0m, r.EcartGlobal);
        Assert.All(r.Lignes, l => Assert.True(l.Conforme));
        Assert.Equal(1000m, r.Ligne(CodesTrace.TfCotisationCommune).Avis);
        Assert.Equal(0m, r.Ligne(CodesTrace.TfTotal).Ecart);
    }

    [Fact]
    public void Un_ecart_de_1_euro_est_detecte_sur_la_ligne_et_reporte_sur_le_total()
    {
        var avis = new AvisTaxeFonciere(
            4000m, [L(CollectiviteTaxeFonciere.Commune, 4000m, 25m, 1001m)], null, new FraisAvisTaxeFonciere(TfpbEtGemapi: 30m), TotalAvis: 1031m, MontantAPayerAvis: 1031m);
        var r = Calcul(avis);
        var l = r.Ligne(CodesTrace.TfCotisationCommune);
        Assert.Equal(-1m, l.Ecart);
        Assert.False(l.Conforme);
        Assert.Equal(-1m, r.Ligne(CodesTrace.TfTotal).Ecart);
        Assert.Equal(-1m, r.Ligne(CodesTrace.TfAPayer).Ecart);
        Assert.True(r.Ligne(CodesTrace.TfFraisTfpbGemapi).Conforme);
        Assert.False(r.Conforme);
        Assert.Equal(3m, r.EcartGlobal); // somme des écarts en valeur absolue : cotisation 1, total 1, à payer 1
    }

    [Fact]
    public void Le_montant_a_payer_de_l_avis_est_compare_au_montant_recalcule_apres_le_seuil()
    {
        var avis = new AvisTaxeFonciere(10m, [L(CollectiviteTaxeFonciere.Commune, 10m, 100m)], null, null, TotalAvis: 10m, MontantAPayerAvis: 10m);
        var r = Calcul(avis);
        Assert.Equal(0m, r.Ligne(CodesTrace.TfAPayer).Recalcul);
        Assert.Equal(-10m, r.Ligne(CodesTrace.TfAPayer).Ecart);
        Assert.True(r.Ligne(CodesTrace.TfTotal).Conforme);
    }

    [Fact]
    public void Base_et_cotisation_TEOM_de_l_avis_sont_controlees()
    {
        var avis = new AvisTaxeFonciere(4000m, [], new TeomTaxeFonciere(4.25m, BaseAvis: 3900m, CotisationAvis: 170m));
        var r = Calcul(avis);
        Assert.Equal(100m, r.Ligne(CodesTrace.TfBaseTeom).Ecart);
        Assert.False(r.Ligne(CodesTrace.TfBaseTeom).Conforme);
        Assert.True(r.Ligne(CodesTrace.TfCotisationTeom).Conforme);
    }

    [Fact]
    public void Une_valeur_de_frais_lue_sur_l_avis_sans_taxe_dans_la_categorie_est_controlee_contre_zero()
    {
        var avis = new AvisTaxeFonciere(4000m, [L(CollectiviteTaxeFonciere.Commune, 4000m, 25m)], null, new FraisAvisTaxeFonciere(Tse: 5m));
        var r = Calcul(avis);
        var l = r.Ligne(CodesTrace.TfFraisTse);
        Assert.Equal(0m, l.Recalcul);
        Assert.Equal(-5m, l.Ecart);
    }

    // ---- entrées invalides ----

    private static void Refuse(AvisTaxeFonciere avis, string fragment)
    {
        var e = Assert.ThrowsAny<ArgumentException>(() => CalculTaxeFonciere.Calculer(avis, Parametres));
        Assert.Contains(fragment, e.Message, StringComparison.Ordinal);
    }

    private static AvisTaxeFonciere Commune(decimal baseNette, decimal taux, decimal revenuNet = 4000m) => new(revenuNet, [L(CollectiviteTaxeFonciere.Commune, baseNette, taux)]);

    [Fact]
    public void Le_revenu_net_negatif_ou_non_entier_est_refuse()
    {
        Refuse(Commune(0m, 10m, -1m), "revenu net");
        Refuse(Commune(0m, 10m, 100.5m), "revenu net");
    }

    [Fact]
    public void Une_base_negative_ou_non_entiere_est_refusee() 
    {
        Refuse(Commune(-1m, 10m), "La base de la commune doit être positive ou nulle");
        Refuse(Commune(100.5m, 10m), "La base de la commune doit être un nombre entier d'euros");
    }

    [Fact]
    public void Un_taux_negatif_ou_superieur_a_100_est_refuse()
    {
        Refuse(Commune(100m, -0.01m), "Le taux de la commune doit être compris entre 0 et 100 %");
        Refuse(Commune(100m, 100.01m), "Le taux de la commune doit être compris entre 0 et 100 %");
        Assert.Equal(100m, Calcul(Commune(100m, 100m)).Ligne(CodesTrace.TfCotisationCommune).Recalcul);
    }

    [Fact]
    public void La_base_d_une_collectivite_superieure_au_revenu_net_est_refusee_inferieure_acceptee()
    {
        Refuse(Commune(4001m, 10m), "ne peut pas dépasser le revenu net");
        Assert.Equal(200m, Calcul(Commune(2000m, 10m)).Ligne(CodesTrace.TfCotisationCommune).Recalcul);
    }

    [Fact]
    public void Une_collectivite_en_double_est_refusee()
        => Refuse(new AvisTaxeFonciere(4000m, [L(CollectiviteTaxeFonciere.Commune, 100m, 10m), L(CollectiviteTaxeFonciere.Commune, 100m, 10m)]), "en double");

    [Fact]
    public void Un_montant_d_avis_negatif_est_refuse()
    {
        Refuse(new AvisTaxeFonciere(4000m, [L(CollectiviteTaxeFonciere.Commune, 100m, 10m, -1m)]), "montant lu sur l'avis");
        Refuse(new AvisTaxeFonciere(4000m, [L(CollectiviteTaxeFonciere.Commune, 100m, 10m)], null, new FraisAvisTaxeFonciere(Tse: -1m)), "montant lu sur l'avis");
        Refuse(new AvisTaxeFonciere(4000m, [L(CollectiviteTaxeFonciere.Commune, 100m, 10m)], null, null, TotalAvis: -1m), "montant lu sur l'avis");
        Refuse(new AvisTaxeFonciere(4000m, [L(CollectiviteTaxeFonciere.Commune, 100m, 10m)], null, null, MontantAPayerAvis: -1m), "montant lu sur l'avis");
        Refuse(new AvisTaxeFonciere(4000m, [], new TeomTaxeFonciere(4m, BaseAvis: -1m)), "montant lu sur l'avis");
        Refuse(new AvisTaxeFonciere(4000m, [], new TeomTaxeFonciere(4m, CotisationAvis: -1m)), "montant lu sur l'avis");
    }

    [Fact]
    public void Une_part_incitative_negative_ou_saisie_sans_TEOM_est_refusee()
    {
        Refuse(AvisTeom(4000m, new TeomTaxeFonciere(4m, PartIncitative: -1m)), "part incitative");
        Refuse(AvisTeom(4000m, new TeomTaxeFonciere(null, PartIncitative: 10m), L(CollectiviteTaxeFonciere.Commune, 100m, 10m)), "sans taux de TEOM");
        Refuse(AvisTeom(4000m, new TeomTaxeFonciere(null, CinqPremieresAnnees: true), L(CollectiviteTaxeFonciere.Commune, 100m, 10m)), "sans taux de TEOM");
    }

    [Fact]
    public void Un_avis_sans_aucune_taxe_est_refuse()
        => Refuse(new AvisTaxeFonciere(4000m, []), "au moins une");

    [Fact]
    public void Le_taux_de_TEOM_hors_intervalle_est_refuse()
        => Refuse(AvisTeom(4000m, new TeomTaxeFonciere(100.5m)), "Le taux de la TEOM doit être compris entre 0 et 100 %");

    [Fact]
    public void Une_collectivite_inconnue_est_refusee_par_un_ArgumentException_au_message_maitrise()
    {
        var inconnue = (CollectiviteTaxeFonciere)99;
        var e = Assert.Throws<ArgumentException>(() => CalculTaxeFonciere.Calculer(new AvisTaxeFonciere(4000m, [L(inconnue, 100m, 10m)]), Parametres));
        Assert.Equal("Collectivité inconnue.", e.Message);
        Assert.IsNotType<ArgumentOutOfRangeException>(e);
    }
}
