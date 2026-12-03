using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Dispositifs personnels de la taxe foncière 2026 (jalon J27, D49) : exonérations des art. 1390 I, extension AAH (BOFiP) et 1391 I, maintien (1390 II, 1391 II), dégrèvement de 100 € de l'art. 1391 B.
/// Cas construits, foyers et avis fictifs ; avis de base « X » : revenu net 2 000, commune 40 %, EPCI 5 %, TEOM 10 % (total 1 143 ; part TFPB frais compris 927 ; TEOM et frais 216). Aucun simulateur officiel
/// (D47) : cas non sourcés V138 à V144.
/// </summary>
public class TaxeFonciereDispositifsTests
{
    private static readonly ParametresTaxeFonciere Parametres = FabriqueParametres.TaxeFonciere(2025);
    private static readonly ParametresDispositifsTaxeFonciere Dispositifs = FabriqueParametres.DispositifsTaxeFonciere(2025);
    private static readonly DateOnly Ne1949 = new(1949, 5, 10);
    private static readonly DateOnly Ne1959 = new(1959, 6, 1);

    private static AvisTaxeFonciere X(decimal net = 2000m) => new(
        net,
        [new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.Commune, net, 40m), new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.EpciFiscalitePropre, net, 5m)],
        new TeomTaxeFonciere(10m));

    private static SituationTaxeFonciere S(
        DateOnly? ne = null, bool aspa = false, bool aah = false, OccupationTaxeFonciere occ = OccupationTaxeFonciere.HabitationPrincipale,
        MaintienTaxeFonciere? maintien = null, decimal? qp = null, decimal? rfr = null, decimal? parts = null)
        => new(ne, aspa, aah, occ, maintien, qp, rfr, parts);

    private static ResultatTaxeFonciere R(SituationTaxeFonciere? s, AvisTaxeFonciere? avis = null) => CalculTaxeFonciere.Calculer(avis ?? X(), Parametres, s, Dispositifs);

    // ---- sans situation : identique à J25 ----

    [Fact]
    public void Sans_situation_le_resultat_est_celui_de_J25()
    {
        var a = CalculTaxeFonciere.Calculer(X(), Parametres);
        var b = CalculTaxeFonciere.Calculer(X(), Parametres, null, null);
        Assert.Equal(1143m, a.Total);
        Assert.Equal(a.Total, b.Total);
        Assert.Equal(a.Lignes.Select(l => (l.Code, l.Recalcul)), b.Lignes.Select(l => (l.Code, l.Recalcul)));
        Assert.Equal(a.Trace.Select(t => t.Code), b.Trace.Select(t => t.Code));
        Assert.Empty(b.Dispositifs);
        Assert.Empty(b.Mentions);
        Assert.Equal(1143m, b.TotalAvantDispositifs);
        Assert.Equal(0m, b.Exoneration);
        Assert.Equal(0m, b.Degrevement);
    }

    [Fact]
    public void Une_situation_vide_ne_change_aucune_ligne_ni_aucun_total()
    {
        var r = R(new SituationTaxeFonciere());
        Assert.Equal(1143m, r.Total);
        Assert.DoesNotContain(r.Lignes, l => l.Code is CodesTrace.TfExoneration or CodesTrace.TfDegrevement);
        Assert.Empty(r.Dispositifs);
    }

    [Fact]
    public void Une_situation_sans_les_parametres_des_dispositifs_est_refusee()
        => Assert.Throws<ArgumentNullException>(() => CalculTaxeFonciere.Calculer(X(), Parametres, S(), null));

    // ---- exonérations ----

    [Fact]
    public void E1_plus_de_75_ans_sous_le_seuil_immeuble_habite_exoneration_de_la_part_hors_TEOM()
    {
        var r = R(S(Ne1949, occ: OccupationTaxeFonciere.AutreLogementHabite, rfr: 12000m, parts: 1m));
        Assert.Equal(216m, r.Total);
        Assert.Equal(216m, r.MontantAPayer);
        Assert.Equal(927m, r.Exoneration);
        Assert.Equal(-927m, r.Ligne(CodesTrace.TfExoneration).Recalcul);
        Assert.Equal("Exonération (art. 1391, I)", r.Ligne(CodesTrace.TfExoneration).Libelle);
        Assert.Null(r.Ligne(CodesTrace.TfExoneration).Avis);
        Assert.Equal(1143m, r.TotalAvantDispositifs);
        Assert.Contains("1391", r.Ligne(CodesTrace.TfExoneration).Reference, StringComparison.Ordinal);
        var s = Assert.Single(r.Dispositifs, d => d.Code == CodesTrace.TfDispositif1391);
        Assert.True(s.Applique);
        Assert.Equal("conditions remplies d'après la saisie", s.Detail);
        Assert.Equal(927m, s.Montant);
        Assert.Contains(r.Trace, t => t.Code == CodesTrace.TfExoneration && t.Montant == -927m && t.Reference.Contains("1391", StringComparison.Ordinal));
    }

    [Fact]
    public void E2_ASPA_habitation_principale_aucune_condition_de_revenu_ni_d_age()
    {
        var r = R(S(new DateOnly(1980, 3, 3), aspa: true, rfr: 30000m, parts: 1m));
        Assert.Equal(216m, r.Total);
        Assert.Equal("Exonération (art. 1390, I)", r.Ligne(CodesTrace.TfExoneration).Libelle);
        Assert.True(Assert.Single(r.Dispositifs, d => d.Code == CodesTrace.TfDispositif1390).Applique);
        Assert.False(Assert.Single(r.Dispositifs, d => d.Code == CodesTrace.TfDispositifAge).Applique);
    }

    [Fact]
    public void ASPA_sans_RFR_ni_parts_est_exoneree_ASPA_hors_habitation_principale_ne_l_est_pas()
    {
        Assert.Equal(216m, R(S(aspa: true)).Total);
        var autre = R(S(aspa: true, occ: OccupationTaxeFonciere.AutreLogementHabite));
        Assert.Equal(1143m, autre.Total);
        var s = Assert.Single(autre.Dispositifs, d => d.Code == CodesTrace.TfDispositif1390);
        Assert.False(s.Applique);
        Assert.StartsWith("conditions non remplies d'après la saisie : ", s.Detail, StringComparison.Ordinal);
        Assert.Contains("habitation principale", s.Detail, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(19624, 216)]
    [InlineData(19625, 216)]
    [InlineData(19626, 1143)]
    public void E3_AAH_deux_parts_seuil_19625_limite_incluse(int rfr, int attendu)
    {
        var r = R(S(aah: true, rfr: rfr, parts: 2m));
        Assert.Equal(attendu, r.Total);
        Assert.Equal(attendu == 216, Assert.Single(r.Dispositifs, d => d.Code == CodesTrace.TfDispositifAah).Applique);
        Assert.Contains("BOFiP", Assert.Single(r.Dispositifs, d => d.Code == CodesTrace.TfDispositifAah).Reference, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(12792, 216)]
    [InlineData(12793, 216)]
    [InlineData(12794, 1143)]
    public void Art_1391_une_part_seuil_12793_limite_incluse(int rfr, int attendu)
        => Assert.Equal(attendu, R(S(Ne1949, rfr: rfr, parts: 1m)).Total);

    [Fact]
    public void Art_1391_RFR_au_dessus_du_seuil_motif_avec_la_valeur_en_cause()
    {
        var r = R(S(Ne1949, rfr: 13000m, parts: 1m));
        var s = Assert.Single(r.Dispositifs, d => d.Code == CodesTrace.TfDispositif1391);
        Assert.False(s.Applique);
        Assert.Equal("conditions non remplies d'après la saisie : revenu fiscal de référence de 13 000 € supérieur au seuil de 12 793 € pour 1 part", s.Detail);
        Assert.DoesNotContain(r.Lignes, l => l.Code == CodesTrace.TfExoneration);
    }

    [Fact]
    public void RFR_non_saisi_les_dispositifs_sous_condition_de_revenu_ne_sont_pas_appliques()
    {
        var r = R(S(Ne1949));
        Assert.Equal(1143m, r.Total);
        Assert.Equal("conditions non remplies d'après la saisie : revenu fiscal de référence non saisi", Assert.Single(r.Dispositifs, d => d.Code == CodesTrace.TfDispositif1391).Detail);
        var sansParts = R(S(Ne1949, rfr: 1000m));
        Assert.Contains("nombre de parts non saisi", Assert.Single(sansParts.Dispositifs, d => d.Code == CodesTrace.TfDispositif1391).Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Art_1391_exige_un_immeuble_habite_par_la_personne()
    {
        var nonHabite = R(S(Ne1949, occ: OccupationTaxeFonciere.NonHabite, rfr: 1000m, parts: 1m));
        Assert.Equal(1143m, nonHabite.Total);
        Assert.Contains("habité", Assert.Single(nonHabite.Dispositifs, d => d.Code == CodesTrace.TfDispositif1391).Detail, StringComparison.Ordinal);
        var inconnue = R(S(Ne1949, occ: OccupationTaxeFonciere.NonRenseignee, rfr: 1000m, parts: 1m));
        Assert.Equal(1143m, inconnue.Total);
        Assert.Contains("non renseignée", Assert.Single(inconnue.Dispositifs, d => d.Code == CodesTrace.TfDispositif1391).Detail, StringComparison.Ordinal);
    }

    // ---- âge (V138) ----

    [Theory]
    [InlineData("1950-12-31", 216)] // plus de 75 ans : 1391
    [InlineData("1951-01-01", 1043)] // 75 ans exactement : 1391 B
    [InlineData("1950-06-15", 216)] // V138
    [InlineData("1960-12-31", 1043)] // plus de 65 ans : 1391 B
    [InlineData("1961-01-01", 1143)] // 65 ans exactement : aucun dispositif
    public void Age_exact_au_1er_janvier_2026_V138(string naissance, int attendu)
    {
        var r = R(S(DateOnly.ParseExact(naissance, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), rfr: 12000m, parts: 1m));
        Assert.Equal(attendu, r.Total);
    }

    [Fact]
    public void A75_75_ans_exactement_1391_non_applicable_1391_B_applique()
    {
        var r = R(S(new DateOnly(1951, 1, 1), rfr: 12000m, parts: 1m));
        Assert.Equal(1043m, r.Total);
        Assert.DoesNotContain(r.Dispositifs, d => d.Code == CodesTrace.TfDispositif1391);
        Assert.True(Assert.Single(r.Dispositifs, d => d.Code == CodesTrace.TfDispositif1391B).Applique);
        Assert.Equal(-100m, r.Ligne(CodesTrace.TfDegrevement).Recalcul);
        Assert.Equal("Dégrèvement (art. 1391 B)", r.Ligne(CodesTrace.TfDegrevement).Libelle);
        Assert.Equal(100m, r.Degrevement);
    }

    [Fact]
    public void Un_age_sans_dispositif_est_signale_en_termes_neutres()
    {
        var r = R(S(new DateOnly(1980, 3, 3), rfr: 1000m, parts: 1m));
        var s = Assert.Single(r.Dispositifs);
        Assert.Equal(CodesTrace.TfDispositifAge, s.Code);
        Assert.False(s.Applique);
        Assert.Contains("45 ans", s.Detail, StringComparison.Ordinal);
    }

    // ---- 1391 B ----

    [Theory]
    [InlineData(12792, 1043)]
    [InlineData(12793, 1043)]
    [InlineData(12794, 1143)]
    public void B1_1391_B_une_part(int rfr, int attendu) => Assert.Equal(attendu, R(S(Ne1959, rfr: rfr, parts: 1m)).Total);

    [Theory]
    [InlineData(23040, 1043)]
    [InlineData(23041, 1043)]
    [InlineData(23042, 1143)]
    public void B2_1391_B_deux_parts_et_demie_seuil_23041(int rfr, int attendu) => Assert.Equal(attendu, R(S(Ne1959, rfr: rfr, parts: 2.5m)).Total);

    [Fact]
    public void B3_cotisation_inferieure_a_100_euros_le_degrevement_est_limite_frais_compris_V139()
    {
        var avis = new AvisTaxeFonciere(
            200m, [new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.Commune, 200m, 40m), new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.EpciFiscalitePropre, 200m, 5m)], new TeomTaxeFonciere(10m));
        var r = R(S(Ne1959, rfr: 5000m, parts: 1m), avis);
        Assert.Equal(115m, r.TotalAvantDispositifs);
        Assert.Equal(93m, r.Degrevement);
        Assert.Equal(22m, r.Total);
        Assert.Equal(22m, r.MontantAPayer);
    }

    [Fact]
    public void V140_le_seuil_de_12_euros_est_apprecie_apres_les_dispositifs()
    {
        var avis = new AvisTaxeFonciere(
            100m, [new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.Commune, 100m, 40m), new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.EpciFiscalitePropre, 100m, 5m)], new TeomTaxeFonciere(10m));
        Assert.Equal(57m, CalculTaxeFonciere.Calculer(avis, Parametres).Total);
        var r = R(S(Ne1959, rfr: 5000m, parts: 1m), avis);
        Assert.Equal(46m, r.Degrevement);
        Assert.Equal(11m, r.Total);
        Assert.True(r.NonMisEnRecouvrement);
        Assert.Equal(0m, r.MontantAPayer);
        Assert.Equal(0m, r.Ligne(CodesTrace.TfAPayer).Recalcul);
    }

    [Fact]
    public void V142_le_degrevement_de_100_euros_ignore_la_quote_part()
        => Assert.Equal(1043m, R(S(Ne1959, qp: 10m, rfr: 5000m, parts: 1m)).Total);

    [Fact]
    public void Le_degrevement_sans_cotisation_restante_est_nul_et_sans_ligne()
    {
        var r = R(S(Ne1959, aspa: true, rfr: 5000m, parts: 1m));
        Assert.Equal(216m, r.Total);
        Assert.Equal(0m, r.Degrevement);
        Assert.DoesNotContain(r.Lignes, l => l.Code == CodesTrace.TfDegrevement);
    }

    // ---- quote-part (V141) ----

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void V141_la_quote_part_s_applique_a_l_exoneration_frais_recalcules(bool aspa)
    {
        var r = R(aspa ? S(aspa: true, qp: 50m) : S(Ne1949, qp: 50m, rfr: 12000m, parts: 1m));
        Assert.Equal(680m, r.Total); // commune 400 + EPCI 50 + frais arrondi(3 % × 450 = 13,5) 14 + TEOM 216
        Assert.Equal(463m, r.Exoneration);
    }

    // ---- maintien ----

    [Theory]
    [InlineData(2025, 216)] // M1 année 1
    [InlineData(2024, 216)] // M2 année 2
    [InlineData(2023, 525)] // M3 année 3 : abattement de 2/3
    [InlineData(2022, 834)] // M4 année 4 : abattement de 1/3
    [InlineData(2021, 1143)] // année 5 : plus rien
    public void Maintien_exoneration_puis_abattement_sur_la_base(int derniere, int attendu)
    {
        var r = R(S(maintien: new MaintienTaxeFonciere(OrigineMaintienTaxeFonciere.Art1390, derniere)));
        Assert.Equal(attendu, r.Total);
        Assert.Contains(r.Dispositifs, d => d.Code == CodesTrace.TfDispositifMaintien && d.Applique == (derniere >= 2022));
    }

    [Fact]
    public void M3_abattement_de_2_tiers_base_667_cotisations_et_frais_sur_la_base_retenue()
    {
        var r = R(S(maintien: new MaintienTaxeFonciere(OrigineMaintienTaxeFonciere.Art1391, 2023)));
        Assert.Equal(267m, r.Ligne(CodesTrace.TfCotisationCommune).Recalcul);
        Assert.Equal(33m, r.Ligne(CodesTrace.TfCotisationEpci).Recalcul);
        Assert.Equal(9m, r.Ligne(CodesTrace.TfFraisTfpbGemapi).Recalcul);
        Assert.Equal(216m, r.Ligne(CodesTrace.TfFraisTeom).Recalcul + r.Ligne(CodesTrace.TfCotisationTeom).Recalcul);
        Assert.Equal(2000m, r.Ligne(CodesTrace.TfBaseTeom).Recalcul);
        Assert.Equal(525m, r.Total);
        Assert.Equal(1143m, r.TotalAvantDispositifs);
        Assert.Contains(r.Trace, t => t.Code == CodesTrace.TfMaintienBase && t.Montant == 667m);
        Assert.DoesNotContain(r.Lignes, l => l.Code == CodesTrace.TfExoneration);
    }

    [Fact]
    public void M3B_maintien_annee_3_puis_1391_B_sur_la_cotisation_restante_avec_la_mention_du_paragraphe_70()
    {
        var r = R(S(Ne1959, maintien: new MaintienTaxeFonciere(OrigineMaintienTaxeFonciere.Art1390, 2023), rfr: 12000m, parts: 1m));
        Assert.Equal(425m, r.Total);
        Assert.Equal(100m, r.Degrevement);
        var m = Assert.Single(r.Mentions, x => x.Code == CodesTrace.TfMentionMaintien1391B);
        Assert.Equal("dans ce cas, ce dégrèvement n'est pas accordé d'office (BOI-IF-TFB-10-55-30 § 70) : l'avis peut ne pas le comporter", m.Texte);
        Assert.Contains(r.Trace, t => t.Code == CodesTrace.TfDegrevement && t.Libelle.Contains("BOI-IF-TFB-10-55-40 § 90", StringComparison.Ordinal));
    }

    [Fact]
    public void Le_maintien_s_efface_si_une_exoneration_du_I_s_applique()
    {
        var r = R(S(aspa: true, maintien: new MaintienTaxeFonciere(OrigineMaintienTaxeFonciere.Art1391, 2023)));
        Assert.Equal(216m, r.Total);
        var s = Assert.Single(r.Dispositifs, d => d.Code == CodesTrace.TfDispositifMaintien);
        Assert.False(s.Applique);
        Assert.Contains("exonération du I", s.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Maintien_1391_exige_un_immeuble_habite_maintien_1390_l_habitation_principale()
    {
        Assert.Equal(525m, R(S(occ: OccupationTaxeFonciere.AutreLogementHabite, maintien: new MaintienTaxeFonciere(OrigineMaintienTaxeFonciere.Art1391, 2023))).Total);
        Assert.Equal(1143m, R(S(occ: OccupationTaxeFonciere.AutreLogementHabite, maintien: new MaintienTaxeFonciere(OrigineMaintienTaxeFonciere.Art1390, 2023))).Total);
    }

    [Fact]
    public void V143_maintien_annee_3_base_arrondie_avant_la_cotisation()
    {
        var avis = new AvisTaxeFonciere(1001m, [new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.Commune, 1001m, 40m)]);
        var r = R(S(maintien: new MaintienTaxeFonciere(OrigineMaintienTaxeFonciere.Art1390, 2023)), avis);
        Assert.Contains(r.Trace, t => t.Code == CodesTrace.TfMaintienBase && t.Montant == 334m);
        Assert.Equal(134m, r.Ligne(CodesTrace.TfCotisationCommune).Recalcul);
        Assert.Equal(4m, r.Ligne(CodesTrace.TfFraisTfpbGemapi).Recalcul);
        Assert.Equal(138m, r.Total);
    }

    [Fact]
    public void Le_maintien_avec_quote_part_reduit_moins_la_base()
    {
        // base 2 000 × (1 − 0,5 × 2/3) = 1 333,33 -> 1 333 ; commune 533,2 -> 533 ; EPCI 66,65 -> 67 ; frais 3 % × 600 = 18 ; TEOM 216
        Assert.Equal(834m, R(S(qp: 50m, maintien: new MaintienTaxeFonciere(OrigineMaintienTaxeFonciere.Art1390, 2023))).Total);
    }

    // ---- 1391 B ter (V144) et seuils ----

    [Theory]
    [InlineData(1, 12793)]
    [InlineData(1.25, 14501)]
    [InlineData(1.5, 16209)]
    [InlineData(1.75, 17917)]
    [InlineData(2, 19625)]
    [InlineData(2.5, 23041)]
    public void Seuil_de_l_art_1417_I(double parts, int attendu) => Assert.Equal(attendu, SeuilsRevenuTaxeFonciere.PremierSeuil((decimal)parts, Dispositifs));

    [Theory]
    [InlineData(1, 30083)]
    [InlineData(1.25, 33598)]
    [InlineData(1.5, 37112)]
    [InlineData(1.75, 39879)] // V144 : demi-part d'abord (30 083 + 7 029 + 2 767) ; lecture alternative 39 131
    [InlineData(2, 42645)]
    [InlineData(2.25, 45412)]
    public void Seuil_de_l_art_1417_II_V144(double parts, int attendu) => Assert.Equal(attendu, SeuilsRevenuTaxeFonciere.DeuxiemeSeuil((decimal)parts, Dispositifs));

    [Fact]
    public void Mention_1391_B_ter_sous_le_seuil_de_l_art_1417_II_V144()
    {
        var r = R(S(rfr: 39500m, parts: 1.75m));
        var m = Assert.Single(r.Mentions);
        Assert.Equal(CodesTrace.TfMention1391BTer, m.Code);
        Assert.Equal("un plafonnement en fonction du revenu peut s'appliquer ; il n'est pas calculé", m.Texte);
        Assert.Empty(R(S(rfr: 39880m, parts: 1.75m)).Mentions);
        Assert.Single(R(S(rfr: 39879m, parts: 1.75m)).Mentions);
        Assert.Empty(R(S(parts: 1.75m)).Mentions);
        Assert.Empty(R(S(rfr: 1000m)).Mentions);
    }

    [Fact]
    public void Pas_de_mention_1391_B_ter_sans_cotisation_restante_hors_TEOM()
        => Assert.Empty(R(S(aspa: true, rfr: 1000m, parts: 1m)).Mentions);

    // ---- avis lus et lignes ----

    [Fact]
    public void Le_total_compare_a_l_avis_est_celui_apres_dispositifs_les_lignes_de_dispositifs_n_ont_pas_de_valeur_d_avis()
    {
        var avis = X() with { TotalAvis = 216m, MontantAPayerAvis = 216m };
        var r = R(S(Ne1949, rfr: 12000m, parts: 1m), avis);
        Assert.Equal(0m, r.Ligne(CodesTrace.TfTotal).Ecart);
        Assert.Equal(0m, r.Ligne(CodesTrace.TfAPayer).Ecart);
        Assert.Equal(0m, r.EcartGlobal);
        Assert.Null(r.Ligne(CodesTrace.TfExoneration).Ecart);
    }

    [Fact]
    public void Les_lignes_de_cotisation_conservent_les_valeurs_de_l_avis_et_les_dispositifs_sont_inscrits_dans_la_trace()
    {
        var r = R(S(Ne1949, rfr: 12000m, parts: 1m));
        Assert.Equal(800m, r.Ligne(CodesTrace.TfCotisationCommune).Recalcul);
        Assert.Contains(r.Trace, t => t.Code == CodesTrace.TfDispositif1391 && t.Reference.Contains("CGI art. 1391", StringComparison.Ordinal));
    }

    // ---- entrées invalides ----

    private static void Refuse(SituationTaxeFonciere s, string fragment)
        => Assert.Contains(fragment, Assert.Throws<ArgumentException>(() => R(s)).Message, StringComparison.Ordinal);

    [Fact]
    public void Entrees_invalides_message_maitrise()
    {
        Refuse(S(rfr: 1000m, parts: 0.75m), "multiple de 0,25");
        Refuse(S(rfr: 1000m, parts: 1.1m), "multiple de 0,25");
        Refuse(S(rfr: 1000m, parts: 0m), "au moins égal à 1");
        Refuse(S(qp: 0m), "quote-part");
        Refuse(S(qp: -5m), "quote-part");
        Refuse(S(qp: 100.5m), "quote-part");
        Refuse(S(rfr: -1m, parts: 1m), "revenu fiscal de référence");
        Refuse(S(maintien: new MaintienTaxeFonciere(OrigineMaintienTaxeFonciere.Art1390, 2026)), "postérieure à 2025");
        Refuse(S(maintien: new MaintienTaxeFonciere(OrigineMaintienTaxeFonciere.Art1390, 1899)), "année de dernière exonération");
        Refuse(S(maintien: new MaintienTaxeFonciere((OrigineMaintienTaxeFonciere)9, 2023)), "dispositif d'origine");
        Refuse(S(new DateOnly(2026, 1, 2)), "date de naissance");
        Refuse(S(occ: (OccupationTaxeFonciere)9), "occupation");
    }

    [Fact]
    public void Quote_part_de_100_pour_cent_et_parts_au_quart_sont_admises()
    {
        Assert.Equal(216m, R(S(aspa: true, qp: 100m, rfr: 10m, parts: 1.25m)).Total);
    }
}
