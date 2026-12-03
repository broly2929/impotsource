using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Capture de l'écart bloquant D47 du 2026-12-03 (debugger) : <see cref="ResultatTaxeFonciere.TotalAlternatif"/> (lecture alternative (a) de V132, frais de chaque composante arrondis séparément)
/// retire l'exonération et le dégrèvement calculés avec les frais de la lecture RETENUE. Valeurs attendues : second calcul indépendant, entièrement selon la lecture alternative (cotisations restantes
/// et leurs frais arrondis composante par composante ; dégrèvement de l'art. 1391 B limité à la cotisation restante frais alternatifs compris, V139). Avis et foyers fictifs ; taux de frais du millésime
/// 2025 (TFPB 2 % + 1 % ; syndicats, taxe d'Île-de-France et TEOM 3,6 % + 4,4 % ; TSE 3,6 % + 5,4 %).
/// </summary>
public class TaxeFonciereAlternatifDispositifsTests
{
    private static readonly ParametresTaxeFonciere Parametres = FabriqueParametres.TaxeFonciere(2025);
    private static readonly ParametresDispositifsTaxeFonciere Dispositifs = FabriqueParametres.DispositifsTaxeFonciere(2025);

    // Avis de tf-A2 (revenu net 3 500), sans total lu ni montant à payer lu (foyer fictif A2-75 du rapport du verificateur-fiscal du 2026-12-03).
    private static AvisTaxeFonciere A2SansTotaux() => new(
        3500m,
        [
            new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.Commune, 3500m, 28.34m, 993m),
            new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.EpciFiscalitePropre, 3500m, 7.65m, 268m),
            new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.Syndicat, 3500m, 1.47m, 51m),
            new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.Tse, 3500m, 0.21m, 7m),
            new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.Gemapi, 3500m, 0.31m, 11m),
            new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.TaxeAdditionnelleIleDeFrance, 3500m, 0.59m, 21m),
        ],
        new TeomTaxeFonciere(5.6m, BaseAvis: 3500m, CotisationAvis: 196m),
        new FraisAvisTaxeFonciere(38m, 6m, 1m, 16m));

    private static SituationTaxeFonciere Plus75(decimal? quotePart = null) => new(
        new DateOnly(1949, 5, 10), Occupation: OccupationTaxeFonciere.HabitationPrincipale, QuotePartPourcent: quotePart, Rfr: 11000m, Parts: 1m);

    [Fact]
    public void Capture_A2_75_exoneration_1391_totale_le_total_alternatif_est_212()
    {
        // Retenue : exonération 1 350 + frais 38 + 6 + 1 = 1 395 ; total 1 607 − 1 395 = 212.
        // Alternative (a) : frais 1 271 -> 25 + 13 = 38 ; 72 -> 3 + 3 = 6 ; 7 -> 0 + 0 = 0 ; TEOM 196 -> 7 + 9 = 16 (total 60).
        // Exonération alternative 1 350 + 38 + 6 + 0 = 1 394 ; total alternatif 1 546 + 60 − 1 394 = 212 (= TEOM 196 + frais 16).
        // Code actuel : 1 546 + 60 − 1 395 (exonération retenue) = 211.
        var r = CalculTaxeFonciere.Calculer(A2SansTotaux(), Parametres, Plus75(), Dispositifs);
        Assert.Equal(212m, r.Total);
        Assert.Equal(1395m, r.Exoneration);
        Assert.Equal(60m, r.TotalFraisAlternatif);
        Assert.Equal(212m, r.TotalAlternatif);
    }

    [Fact]
    public void Capture_A2_75_quote_part_50_le_total_alternatif_est_911()
    {
        // Cotisations restantes (quote-part 50 %, arrondies par ligne) : 496 + 134 + 6 = 636 ; 26 + 11 = 37 ; TSE 4.
        // Retenue : frais restants 19, 3, 0 ; total 636 + 19 + 37 + 3 + 4 + 0 + 196 + 16 = 911 (exonération 696).
        // Alternative (a) : 636 -> 12,72 -> 13 + 6,36 -> 6 = 19 ; 37 -> 1,332 -> 1 + 1,628 -> 2 = 3 ; 4 -> 0 + 0 = 0 ; TEOM 16 :
        // total alternatif 636 + 19 + 37 + 3 + 4 + 0 + 196 + 16 = 911. Code actuel : 1 546 + 60 − 696 = 910.
        var r = CalculTaxeFonciere.Calculer(A2SansTotaux(), Parametres, Plus75(50m), Dispositifs);
        Assert.Equal(911m, r.Total);
        Assert.Equal(696m, r.Exoneration);
        Assert.Equal(911m, r.TotalAlternatif);
    }

    [Fact]
    public void Capture_1391_B_limite_a_la_cotisation_restante_le_total_alternatif_est_22()
    {
        // Revenu net 200 ; commune 200 × 41,5 % = 83 ; TEOM 200 × 10 % = 20. Né le 01/06/1959 (66 ans), habitation principale, RFR 11 000, 1 part : 1391 B.
        // Retenue : frais commune 83 × 3 % = 2,49 -> 2 ; TEOM 20 × 8 % = 1,6 -> 2 ; dégrèvement min(100 ; 83 + 2) = 85 ; total 83 + 20 + 4 − 85 = 22.
        // Alternative (a) : commune 1,66 -> 2 + 0,83 -> 1 = 3 ; TEOM 0,72 -> 1 + 0,88 -> 1 = 2 ; dégrèvement min(100 ; 83 + 3) = 86 ; total alternatif 83 + 20 + 5 − 86 = 22.
        // Code actuel : 103 + 5 − 85 (dégrèvement retenu) = 23.
        var avis = new AvisTaxeFonciere(200m, [new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.Commune, 200m, 41.5m)], new TeomTaxeFonciere(10m));
        var s = new SituationTaxeFonciere(new DateOnly(1959, 6, 1), Occupation: OccupationTaxeFonciere.HabitationPrincipale, Rfr: 11000m, Parts: 1m);
        var r = CalculTaxeFonciere.Calculer(avis, Parametres, s, Dispositifs);
        Assert.Equal(85m, r.Degrevement);
        Assert.Equal(22m, r.Total);
        Assert.Equal(5m, r.TotalFraisAlternatif);
        Assert.Equal(22m, r.TotalAlternatif);
    }

    [Fact]
    public void Capture_1391_B_avec_quote_part_50_le_degrevement_est_entier_sans_quote_part_et_le_total_alternatif_est_22()
    {
        // Retouche non bloquante du reviewer de D52 : quote-part 50 % combinée au dégrèvement de l'art. 1391 B (V142 : le dégrèvement est entier, un par logement ; la quote-part ne s'applique ni à lui ni aux frais).
        // Second calcul à la main (même avis que le test précédent) : revenu net 200 ; commune 200 × 41,5 % = 83 ; TEOM 200 × 10 % = 20 ; aucune exonération (né le 01/06/1959, 66 ans).
        // Retenue : frais 83 × 3 % = 2,49 -> 2 ; TEOM 20 × 8 % = 1,6 -> 2 ; dégrèvement min(100 ; 83 + 2) = 85 (quote-part non appliquée) ; total 83 + 20 + 4 − 85 = 22.
        // Alternative (a) : commune 1,66 -> 2 + 0,83 -> 1 = 3 ; TEOM 0,72 -> 1 + 0,88 -> 1 = 2 ; dégrèvement min(100 ; 83 + 3) = 86 ; total alternatif 83 + 20 + 5 − 86 = 22 (identique à celui sans quote-part).
        var avis = new AvisTaxeFonciere(200m, [new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.Commune, 200m, 41.5m)], new TeomTaxeFonciere(10m));
        var s = new SituationTaxeFonciere(new DateOnly(1959, 6, 1), Occupation: OccupationTaxeFonciere.HabitationPrincipale, QuotePartPourcent: 50m, Rfr: 11000m, Parts: 1m);
        var r = CalculTaxeFonciere.Calculer(avis, Parametres, s, Dispositifs);
        Assert.Equal(0m, r.Exoneration);
        Assert.Equal(85m, r.Degrevement);
        Assert.Equal(22m, r.Total);
        Assert.Equal(5m, r.TotalFraisAlternatif);
        Assert.Equal(22m, r.TotalAlternatif);
        Assert.Equal(CalculTaxeFonciere.Calculer(avis, Parametres, s with { QuotePartPourcent = null }, Dispositifs).TotalAlternatif, r.TotalAlternatif);
    }

    [Fact]
    public void La_ligne_de_trace_du_total_alternatif_est_presente_avec_un_dispositif_applique_et_porte_son_montant()
    {
        var r = CalculTaxeFonciere.Calculer(A2SansTotaux(), Parametres, Plus75(), Dispositifs);
        var ligne = Assert.Single(r.Trace, l => l.Code == CodesTrace.TfTotalAlternatif);
        Assert.Equal(r.TotalAlternatif, ligne.Montant);
        Assert.Equal(212m, ligne.Montant);
        Assert.Contains("D52", ligne.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void La_ligne_de_trace_du_total_alternatif_est_absente_sans_dispositif_et_avec_un_dispositif_non_applique()
    {
        var sans = CalculTaxeFonciere.Calculer(A2SansTotaux(), Parametres);
        Assert.DoesNotContain(sans.Trace, l => l.Code == CodesTrace.TfTotalAlternatif);
        // Né en 1980 : aucun dispositif d'âge, aucun montant d'exonération ni de dégrèvement : pas de ligne.
        var nonApplique = CalculTaxeFonciere.Calculer(A2SansTotaux(), Parametres, new SituationTaxeFonciere(new DateOnly(1980, 1, 1), Occupation: OccupationTaxeFonciere.HabitationPrincipale, Rfr: 11000m, Parts: 1m), Dispositifs);
        Assert.DoesNotContain(nonApplique.Trace, l => l.Code == CodesTrace.TfTotalAlternatif);
        Assert.Equal(0m, nonApplique.Exoneration + nonApplique.Degrevement);
    }

    [Fact]
    public void Capture_maintien_annee_3_puis_1391_B_limite_le_total_alternatif_est_54()
    {
        // Revenu net 498 ; commune base 498, taux 50 % ; TEOM 10 %. Maintien art. 1391, II, dernière exonération 2023 (année 3 : base retenue arrondi(498 × 1/3) = 166).
        // Né le 01/06/1959, habitation principale, RFR 11 000, 1 part : 1391 B après le maintien.
        // Commune 166 × 50 % = 83 ; TEOM 498 × 10 % = 49,8 -> 50. Retenue : frais 2 + 4 ; dégrèvement min(100 ; 85) = 85 ; total 83 + 50 + 6 − 85 = 54.
        // Alternative (a) : commune 2 + 1 = 3 ; TEOM 1,8 -> 2 + 2,2 -> 2 = 4 ; dégrèvement min(100 ; 86) = 86 ; total alternatif 83 + 50 + 7 − 86 = 54. Code actuel : 133 + 7 − 85 = 55.
        var avis = new AvisTaxeFonciere(498m, [new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.Commune, 498m, 50m)], new TeomTaxeFonciere(10m));
        var s = new SituationTaxeFonciere(
            new DateOnly(1959, 6, 1), Occupation: OccupationTaxeFonciere.HabitationPrincipale, Maintien: new MaintienTaxeFonciere(OrigineMaintienTaxeFonciere.Art1391, 2023), Rfr: 11000m, Parts: 1m);
        var r = CalculTaxeFonciere.Calculer(avis, Parametres, s, Dispositifs);
        Assert.Equal(85m, r.Degrevement);
        Assert.Equal(54m, r.Total);
        Assert.Equal(54m, r.TotalAlternatif);
    }

    [Fact]
    public void Garde_maintien_annee_3_sans_degrevement_le_total_alternatif_part_des_cotisations_abattues()
    {
        // Garde (vert attendu, déjà correct) : sans exonération ni dégrèvement, l'alternative porte sur les cotisations de la base abattue.
        // Commune 166 × 50 % = 83 ; TEOM 50. Retenue : 83 + 50 + 2 + 4 = 139. Alternative : 83 + 50 + 3 + 4 = 140.
        var avis = new AvisTaxeFonciere(498m, [new LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere.Commune, 498m, 50m)], new TeomTaxeFonciere(10m));
        var s = new SituationTaxeFonciere(
            new DateOnly(1980, 1, 1), Occupation: OccupationTaxeFonciere.HabitationPrincipale, Maintien: new MaintienTaxeFonciere(OrigineMaintienTaxeFonciere.Art1391, 2023), Rfr: 11000m, Parts: 1m);
        var r = CalculTaxeFonciere.Calculer(avis, Parametres, s, Dispositifs);
        Assert.Equal(0m, r.Degrevement);
        Assert.Equal(139m, r.Total);
        Assert.Equal(140m, r.TotalAlternatif);
    }
}
