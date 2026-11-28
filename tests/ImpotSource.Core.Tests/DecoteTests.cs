using System.Globalization;
using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class DecoteTests
{
    private static readonly ParametresDecote Params = ParametresJ3Tests.Decote();

    private static SituationFoyer Seul() => new(SituationFamiliale.Celibataire);

    private static SituationFoyer Couple() => new(SituationFamiliale.Marie);

    private static decimal D(string s) => decimal.Parse(s, CultureInfo.InvariantCulture);

    // Valeurs CALCULÉES depuis la formule sourcée (CGI art. 197 I-4 a), décote arrondie à l'euro avant soustraction (V08),
    // recoupées par les exemples officiels (golden decote-*). Ex. : 478,89 → 479 ; 603,3275 → 603 ; 514,65 → 515 ; 1 020,545 → 1 021.
    [Theory]
    [InlineData("seul", "924", "897", "479", "445")]
    [InlineData("seul", "649", "897", "603", "46")]
    [InlineData("couple", "2140", "1483", "515", "1625")]
    [InlineData("couple", "1022", "1483", "1021", "1")]
    public void Decote_et_impot_apres_decote(string profil, string impot, string forfait, string decote, string apres)
    {
        var r = Decote.Calculer(D(impot), profil == "seul" ? Seul() : Couple(), Params);
        Assert.Equal(D(impot), r.ImpotAvantDecote);
        Assert.Equal(D(forfait), r.Forfait);
        Assert.Equal(D(decote), r.Decote);
        Assert.Equal(D(apres), r.ImpotApresDecote);
    }

    [Theory]
    [InlineData("seul", "594")]
    [InlineData("seul", "617")]
    [InlineData("couple", "968")]
    public void Decote_limitee_a_l_impot_donne_un_impot_nul(string profil, string impot)
    {
        var r = Decote.Calculer(D(impot), profil == "seul" ? Seul() : Couple(), Params);
        Assert.Equal(D(impot), r.Decote);
        Assert.Equal(0m, r.ImpotApresDecote);
    }

    [Theory]
    [InlineData("seul", "1982", true)]
    [InlineData("seul", "1983", false)]
    [InlineData("couple", "3277", true)]
    [InlineData("couple", "3278", false)]
    public void Seuils_de_la_brochure_1982_et_3277_coherents_avec_la_formule(string profil, string impot, bool decoteAttendue)
    {
        var r = Decote.Calculer(D(impot), profil == "seul" ? Seul() : Couple(), Params);
        // Seuil de la formule : décote brute (avant arrondi, V08) strictement positive ; à 1 982 / 3 277 elle vaut 0,145 / 0,3025 → 0 après arrondi.
        var brute = Assert.Single(r.Trace, l => l.Libelle.StartsWith("Décote =", StringComparison.Ordinal)).Montant;
        Assert.Equal(decoteAttendue, brute > 0m);
        if (!decoteAttendue)
        {
            Assert.Equal(D(impot), r.ImpotApresDecote);
        }
    }

    [Fact]
    public void Absence_de_decote_au_dessus_du_seuil()
    {
        var r = Decote.Calculer(2_104m, Seul(), Params);
        Assert.Equal(0m, r.Decote);
        Assert.Equal(2_104m, r.ImpotApresDecote);
        r = Decote.Calculer(3_278m, Couple(), Params);
        Assert.Equal(0m, r.Decote);
        Assert.Equal(3_278m, r.ImpotApresDecote);
    }

    [Fact]
    public void Impot_nul_donne_decote_nulle()
    {
        var r = Decote.Calculer(0m, Seul(), Params);
        Assert.Equal(0m, r.Decote);
        Assert.Equal(0m, r.ImpotApresDecote);
    }

    // SOURCÉ V08 (simulateur officiel, consulté le 2026-11-28 ; CGI art. 1657, 1 pour l'arrondi) : la décote est arrondie à l'euro
    // (0,50 compté pour 1) AVANT soustraction : impôt après décote = I − arrondi(d). I = 1 000 (seul) : d = 444,50 → 445 ; 1 000 − 445 = 555.
    [Fact]
    public void Decote_arrondie_avant_soustraction_cas_1000_seul_V08()
    {
        var r = Decote.Calculer(1_000m, Seul(), Params);
        Assert.Equal(445m, r.Decote);
        Assert.Equal(555m, r.ImpotApresDecote);
    }

    // NON SOURCÉ (lecture « décote arrondie » étendue par cohérence avec V08) : cas discriminants entre les deux lectures.
    // Seul, I = 1 400 : d = 897 − 0,4525 × 1 400 = 263,50 → 264 ; impôt 1 136 (un seul arrondi donnerait 1 137).
    // Seul, I = 1 800 : d = 897 − 814,5 = 82,50 → 83 ; impôt 1 717 (un seul arrondi donnerait 1 718).
    [Theory]
    [InlineData("1400", "264", "1136")]
    [InlineData("1800", "83", "1717")]
    public void Decote_arrondie_avant_soustraction_seul_NON_SOURCE(string impot, string decote, string apres)
    {
        var r = Decote.Calculer(D(impot), Seul(), Params);
        Assert.Equal(D(decote), r.Decote);
        Assert.Equal(D(apres), r.ImpotApresDecote);
    }

    // NON SOURCÉ : couple, I = 1 400 : d = 1 483 − 633,50 = 849,50 → 850 ; impôt 550.
    // Couple, I = 1 800 : d = 1 483 − 814,50 = 668,50 → 669 ; impôt 1 131.
    [Theory]
    [InlineData("1400", "850", "550")]
    [InlineData("1800", "669", "1131")]
    public void Decote_arrondie_avant_soustraction_couple_NON_SOURCE(string impot, string decote, string apres)
    {
        var r = Decote.Calculer(D(impot), Couple(), Params);
        Assert.Equal(D(decote), r.Decote);
        Assert.Equal(D(apres), r.ImpotApresDecote);
    }

    [Theory]
    [InlineData(SituationFamiliale.Celibataire, "897")]
    [InlineData(SituationFamiliale.Divorce, "897")]
    [InlineData(SituationFamiliale.Veuf, "897")]
    [InlineData(SituationFamiliale.Marie, "1483")]
    public void Forfait_selon_la_situation(SituationFamiliale situation, string forfait)
        => Assert.Equal(D(forfait), Decote.Calculer(1_000m, new SituationFoyer(situation), Params).Forfait);

    [Fact]
    public void Le_nombre_de_parts_est_sans_effet_sur_la_decote()
    {
        var sans = Decote.Calculer(2_112m, new SituationFoyer(SituationFamiliale.Marie), Params);
        var avec = Decote.Calculer(2_112m, new SituationFoyer(SituationFamiliale.Marie, enfantsExclusifs: 2), Params);
        Assert.Equal(sans.Decote, avec.Decote);
        Assert.Equal(527m, avec.Decote);
        Assert.Equal(1_585m, avec.ImpotApresDecote);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("100.5")]
    [InlineData("1000.01")]
    public void Impot_negatif_ou_non_entier_rejete(string impot)
        => Assert.Throws<ArgumentOutOfRangeException>(() => Decote.Calculer(D(impot), Seul(), Params));

    [Fact]
    public void Arguments_nuls_rejetes()
    {
        Assert.Throws<ArgumentNullException>(() => Decote.Calculer(1m, null!, Params));
        Assert.Throws<ArgumentNullException>(() => Decote.Calculer(1m, Seul(), null!));
    }

    [Fact]
    public void Trace_detaille_forfait_decote_et_arrondi_avec_references()
    {
        var r = Decote.Calculer(924m, Seul(), Params);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Forfait", StringComparison.Ordinal) && l.Montant == 897m && l.Reference.Contains("forfait seul", StringComparison.Ordinal));
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Décote", StringComparison.Ordinal) && l.Montant == 478.89m);
        var arrondiDecote = Assert.Single(r.Trace, l => l.Libelle.Contains("Arrondi de la décote", StringComparison.Ordinal));
        Assert.Equal(479m, arrondiDecote.Montant);
        Assert.Contains("art. 1657", arrondiDecote.Reference, StringComparison.Ordinal);
        Assert.Contains("V08", arrondiDecote.Reference, StringComparison.Ordinal);
        var derniere = r.Trace[^1];
        Assert.Contains("Impôt après décote", derniere.Libelle, StringComparison.Ordinal);
        Assert.Equal(445m, derniere.Montant);
    }

    [Fact]
    public void Trace_du_forfait_commun_cite_sa_source()
    {
        var r = Decote.Calculer(2_140m, Couple(), Params);
        Assert.Contains(r.Trace, l => l.Montant == 1_483m && l.Reference.Contains("forfait commun", StringComparison.Ordinal));
    }
}
