using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class QuotientFamilialTests
{
    private static readonly ParametresQuotientFamilial Qf = ParametresQuotientFamilialTests.Parametres();

    private static SituationFoyer F(
        SituationFamiliale sit, int excl = 0, int ra = 0, int invExcl = 0, int invRa = 0,
        bool t = false, bool l = false,
        ConditionPersonnelle decl = ConditionPersonnelle.Aucune, ConditionPersonnelle conj = ConditionPersonnelle.Aucune)
        => new(sit, excl, ra, invExcl, invRa, t, l, decl, conj);

    private static ResultatQuotientFamilial Calc(decimal revenu, SituationFoyer s) => QuotientFamilial.Calculer(revenu, s, Qf);

    [Fact]
    public void Revenu_nul_donne_un_impot_nul()
    {
        var r = Calc(0m, F(SituationFamiliale.Marie, excl: 2));
        Assert.Equal(0m, r.ImpotAvecParts);
        Assert.Equal(0m, r.ImpotReference);
        Assert.Equal(0m, r.Avantage);
        Assert.False(r.Plafonne);
        Assert.Equal(0m, r.ImpotBrut);
        Assert.Equal(3m, r.NombreParts);
    }

    [Fact]
    public void Revenu_negatif_rejete()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Calc(-1m, F(SituationFamiliale.Celibataire)));

    [Fact]
    public void Parametres_ou_situation_nuls_rejetes()
    {
        Assert.Throws<ArgumentNullException>(() => QuotientFamilial.Calculer(1m, null!, Qf));
        Assert.Throws<ArgumentNullException>(() => QuotientFamilial.Calculer(1m, F(SituationFamiliale.Celibataire), null!));
    }

    [Fact]
    public void Sans_majoration_aucun_plafonnement()
    {
        var r = Calc(60_000m, F(SituationFamiliale.Marie));
        Assert.Equal(2m, r.NombreParts);
        Assert.Equal(0m, r.Avantage);
        Assert.Equal(0m, r.Plafond);
        Assert.False(r.Plafonne);
        Assert.Equal(4_207.98m, r.ImpotAvantArrondi);
        Assert.Equal(4_208m, r.ImpotBrut);
    }

    [Fact]
    public void Avantage_inferieur_au_plafond_non_plafonne()
    {
        var r = Calc(60_000m, F(SituationFamiliale.Marie, excl: 1));
        Assert.Equal(3_410m, r.ImpotAvecParts);
        Assert.Equal(4_207.98m, r.ImpotReference);
        Assert.Equal(797.98m, r.Avantage);
        Assert.Equal(1_807m, r.Plafond);
        Assert.False(r.Plafonne);
        Assert.Equal(0m, r.ReductionComplementaire);
        Assert.Equal(3_410m, r.ImpotAvantArrondi);
    }

    [Fact]
    public void Plafonnement_general_par_demi_part()
    {
        var r = Calc(100_000m, F(SituationFamiliale.Marie, excl: 1));
        Assert.Equal(12_759.975m, r.ImpotAvecParts);
        Assert.Equal(16_207.98m, r.ImpotReference);
        Assert.Equal(1_807m, r.Plafond);
        Assert.True(r.Plafonne);
        Assert.Equal(14_400.98m, r.ImpotAvantArrondi);
        Assert.Equal(14_401m, r.ImpotBrut);
    }

    [Fact]
    public void Plafonnement_de_deux_demi_parts()
    {
        var r = Calc(100_000m, F(SituationFamiliale.Marie, excl: 2));
        Assert.Equal(3_614m, r.Plafond);
        Assert.True(r.Plafonne);
        Assert.Equal(9_311.97m, r.ImpotAvecParts);
        Assert.Equal(12_594m, r.ImpotBrut);
    }

    [Fact]
    public void Plafond_parent_isole_pour_la_premiere_part()
    {
        var r = Calc(50_000m, F(SituationFamiliale.Celibataire, excl: 1, t: true));
        Assert.Equal(2m, r.NombreParts);
        Assert.Equal(4_262m, r.Plafond);
        Assert.True(r.Plafonne);
        Assert.Equal(2_948m, r.ImpotAvecParts);
        Assert.Equal(3_841.99m, r.ImpotAvantArrondi);
        Assert.Equal(3_842m, r.ImpotBrut);
    }

    [Fact]
    public void Plafond_parent_isole_au_dela_de_la_premiere_part_a_1807_par_demi_part()
    {
        var r = Calc(100_000m, F(SituationFamiliale.Celibataire, excl: 2, t: true));
        Assert.Equal(6_069m, r.Plafond);
        Assert.Equal(18_731.52m, r.ImpotAvantArrondi);
        Assert.Equal(18_732m, r.ImpotBrut);
    }

    // Calculé (non officiel) : T avec un seul enfant en résidence alternée = 2 quarts, plafond 2 131 (4 262 par part).
    [Fact]
    public void Case_T_residence_alternee_seule_plafond_2131()
    {
        var r = Calc(100_000m, F(SituationFamiliale.Celibataire, ra: 1, t: true));
        Assert.Equal(1.5m, r.NombreParts);
        Assert.Equal(2_131m, r.Plafond);
        Assert.True(r.Plafonne);
        Assert.Equal(22_669.52m, r.ImpotAvantArrondi);
        Assert.Equal(22_670m, r.ImpotBrut);
    }

    [Fact]
    public void Case_L_plafond_1079_sans_reduction()
    {
        var r = Calc(40_000m, F(SituationFamiliale.Celibataire, l: true));
        Assert.Equal(1.5m, r.NombreParts);
        Assert.Equal(1_079m, r.Plafond);
        Assert.True(r.Plafonne);
        Assert.Equal(0m, r.ReductionComplementaire);
        Assert.Equal(4_024.99m, r.ImpotAvantArrondi);
        Assert.Equal(4_025m, r.ImpotBrut);
    }

    [Fact]
    public void Veuf_avec_enfant_plafond_et_reduction_2011()
    {
        var r = Calc(100_000m, F(SituationFamiliale.Veuf, excl: 1));
        Assert.Equal(2.5m, r.NombreParts);
        Assert.Equal(5_421m, r.Plafond);
        Assert.True(r.Plafonne);
        Assert.Equal(2_011m, r.ReductionComplementaire);
        Assert.Equal(17_368.52m, r.ImpotAvantArrondi);
        Assert.Equal(17_369m, r.ImpotBrut);
    }

    [Fact]
    public void Veuf_avec_enfant_reduction_limitee_a_l_augmentation_due_au_plafonnement()
    {
        var r = Calc(58_000m, F(SituationFamiliale.Veuf, excl: 1));
        Assert.True(r.Plafonne);
        Assert.Equal(1_892.99m, r.ReductionComplementaire);
        Assert.Equal(3_190m, r.ImpotAvantArrondi);
        Assert.Equal(3_190m, r.ImpotBrut);
    }

    // NON SOURCÉ : aucun exemple officiel chiffré de la réduction de 1 801 (calcul d'après CGI art. 197 I-2, 4e alinéa) ;
    // à confirmer au simulateur officiel au jalon J8.
    [Fact]
    public void Reduction_1801_par_demi_part_d_invalidite_calculee()
    {
        var r = Calc(100_000m, F(SituationFamiliale.Celibataire, decl: ConditionPersonnelle.Invalidite));
        Assert.Equal(1.5m, r.NombreParts);
        Assert.Equal(1_807m, r.Plafond);
        Assert.True(r.Plafonne);
        Assert.Equal(1_801m, r.ReductionComplementaire);
        Assert.Equal(21_192.52m, r.ImpotAvantArrondi);
        Assert.Equal(21_193m, r.ImpotBrut);
    }

    // NON SOURCÉ : deux demi-parts d'invalidité (couple, un enfant exclusif + conjoint invalide).
    [Fact]
    public void Reduction_1801_une_demi_part_invalidite_conjoint_avec_enfant()
    {
        var r = Calc(100_000m, F(SituationFamiliale.Marie, excl: 1, conj: ConditionPersonnelle.Invalidite));
        Assert.Equal(3m, r.NombreParts);
        Assert.Equal(3_614m, r.Plafond);
        Assert.Equal(1_801m, r.ReductionComplementaire);
        Assert.Equal(10_792.98m, r.ImpotAvantArrondi);
        Assert.Equal(10_793m, r.ImpotBrut);
    }

    // NON SOURCÉ : quarts de part (plafond 903,50 ; réduction 900,50) ; arrondi unique en fin, à confirmer au simulateur (J8).
    [Fact]
    public void Quart_de_part_plafond_moitie_de_celui_de_la_demi_part()
    {
        var r = Calc(100_000m, F(SituationFamiliale.Celibataire, ra: 1));
        Assert.Equal(1.25m, r.NombreParts);
        Assert.Equal(903.5m, r.Plafond);
        Assert.True(r.Plafonne);
        // J52 : plafond du quart de part arrondi avant soustraction, BOI-IR-LIQ-20-20-20 § 20 et exemple § 40 ; sondes AQ0 (2024) et BQ0 (2025).
        Assert.Equal(23_896.52m, r.ImpotAvantArrondi);
        Assert.Equal(23_897m, r.ImpotBrut);
    }

    [Fact]
    public void Quart_de_part_d_invalidite_reduction_900_50()
    {
        var r = Calc(100_000m, F(SituationFamiliale.Marie, ra: 1, invRa: 1));
        Assert.Equal(2.5m, r.NombreParts);
        Assert.Equal(1_807m, r.Plafond);
        Assert.Equal(900.5m, r.ReductionComplementaire);
        Assert.Equal(13_500.48m, r.ImpotAvantArrondi);
        Assert.Equal(13_500m, r.ImpotBrut);
    }

    // NON SOURCÉ (quart de part, plafond 903,50) : un double arrondi donnerait un autre résultat que l'arrondi unique.
    // I = 21 379,9875 -> 21 380 et A = 24 800,52 -> 24 801 ; double arrondi : 24 801 − 903,50 = 23 897,50 -> 23 898.
    // Arrondi unique en fin : 24 800,52 − 903,50 = 23 897,02 -> 23 897.
    [Fact]
    public void Arrondi_unique_en_fin_et_non_double_arrondi_NON_SOURCE()
    {
        var r = Calc(100_000m, F(SituationFamiliale.Celibataire, ra: 1));
        Assert.Equal(21_379.9875m, r.ImpotAvecParts);
        Assert.Equal(24_800.52m, r.ImpotReference);
        // J52 : plafond du quart de part arrondi avant soustraction, BOI-IR-LIQ-20-20-20 § 20 et exemple § 40 ; sondes AQ0 (2024) et BQ0 (2025).
        Assert.Equal(23_896.52m, r.ImpotAvantArrondi);
        Assert.Equal(23_897m, r.ImpotBrut);
        Assert.NotEqual(23_898m, r.ImpotBrut);
    }

    // Précision : I = 0,11 × 40 450 − 3 828 = 621,50 exactement -> 622 (0,50 compté pour 1). Une division par 3 puis une
    // multiplication donnerait 621,4999… -> 621.
    [Fact]
    public void Calcul_exact_sans_division_cote_arrondi_superieur()
    {
        var r = Calc(40_450m, F(SituationFamiliale.Marie, excl: 2));
        Assert.False(r.Plafonne);
        Assert.Equal(621.5m, r.ImpotAvecParts);
        Assert.Equal(621.5m, r.ImpotAvantArrondi);
        Assert.Equal(622m, r.ImpotBrut);
    }

    [Fact]
    public void Calcul_exact_sans_division_autre_cote()
    {
        var r = Calc(40_250m, F(SituationFamiliale.Marie, excl: 2));
        Assert.False(r.Plafonne);
        Assert.Equal(599.5m, r.ImpotAvecParts);
        Assert.Equal(600m, r.ImpotBrut);
    }

    // NON SOURCÉ : réduction complémentaire de 1 801 appliquée à un foyer plafonné via le plafond « parent isolé » (case T) ;
    // la fiche dit « si plafonné au titre du 1er alinéa » : comportement retenu = dès que le foyer est plafonné. À confirmer en J8.
    [Fact]
    public void Reduction_complementaire_foyer_plafonne_par_case_T_enfant_invalide_NON_SOURCE()
    {
        var r = Calc(100_000m, F(SituationFamiliale.Celibataire, excl: 1, invExcl: 1, t: true));
        Assert.Equal(2.5m, r.NombreParts);
        Assert.Equal(6_069m, r.Plafond);          // 4 262 (enfant + case T) + 1 807 (demi-part d'invalidité)
        Assert.True(r.Plafonne);
        Assert.Equal(1_801m, r.ReductionComplementaire);
        Assert.Equal(16_930.52m, r.ImpotAvantArrondi);
        Assert.Equal(16_931m, r.ImpotBrut);
    }

    [Fact]
    public void Trace_complete_avec_references()
    {
        var r = Calc(100_000m, F(SituationFamiliale.Veuf, excl: 1));
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Libelle) || string.IsNullOrWhiteSpace(l.Reference)));
        var libelles = r.Trace.Select(l => l.Libelle).ToList();
        foreach (var attendu in new[] { "Nombre de parts", "Impôt avec", "Impôt de référence", "Avantage", "Plafond", "Réduction complémentaire", "Impôt retenu", "Arrondi" })
        {
            Assert.Contains(libelles, l => l.Contains(attendu, StringComparison.Ordinal));
        }
        Assert.Equal(r.ImpotBrut, r.Trace[^1].Montant);
        Assert.Equal(r.Parts.Trace.Count, r.Trace.Count(l => r.Parts.Trace.Any(p => p == l)));
    }
}
