using ImpotSource.Presentation;

namespace ImpotSource.Presentation.Tests;

/// <summary>Validation d'un texte saisi (D27) : euros entiers positifs, séparateurs de milliers admis, refus motivés en français.</summary>
public class ValidationSaisieTests
{
    private const int AnneeRevenus = 2025;

    private static ResultatValidation V(TypeChamp type, string? texte) => ValidationSaisie.Valider(type, texte, AnneeRevenus);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\u00A0")]
    [InlineData("\u202F ")]
    public void Un_texte_vide_est_une_case_absente_et_non_une_erreur(string? texte)
    {
        foreach (var type in new[] { TypeChamp.Montant, TypeChamp.Entier, TypeChamp.Annee, TypeChamp.Case })
        {
            var r = V(type, texte);
            Assert.Null(r.Valeur);
            Assert.Null(r.Erreur);
        }
    }

    [Fact]
    public void Zero_est_une_valeur_presente_distincte_du_vide()
    {
        var r = V(TypeChamp.Montant, "0");
        Assert.Equal(0m, r.Valeur);
        Assert.Null(r.Erreur);
        Assert.Equal(0m, V(TypeChamp.Montant, "000").Valeur);
    }

    [Theory]
    [InlineData("1234", 1234)]
    [InlineData(" 1234 ", 1234)]
    [InlineData("1 234", 1234)]
    [InlineData("1\u00A0234", 1234)]
    [InlineData("1\u202F234", 1234)]
    [InlineData("12 345 678", 12345678)]
    [InlineData("999 999 999", 999999999)]
    public void Les_espaces_normales_et_insecables_sont_des_separateurs_de_milliers(string texte, int attendu)
    {
        var r = V(TypeChamp.Montant, texte);
        Assert.Null(r.Erreur);
        Assert.Equal((decimal)attendu, r.Valeur);
    }

    [Theory]
    [InlineData("12,5")]
    [InlineData("12.5")]
    [InlineData("1 234,00")]
    [InlineData("0,5")]
    public void Les_decimales_sont_refusees_avec_un_motif(string texte)
    {
        var r = V(TypeChamp.Montant, texte);
        Assert.Null(r.Valeur);
        Assert.Contains("décimales", r.Erreur, StringComparison.Ordinal);
        Assert.Contains("euros entiers", r.Erreur, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("-5")]
    [InlineData("+5")]
    [InlineData("\u22125")]
    [InlineData("–5")]
    public void Le_signe_est_refuse_avec_un_motif(string texte)
    {
        var r = V(TypeChamp.Montant, texte);
        Assert.Null(r.Valeur);
        Assert.Contains("signe", r.Erreur, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("12a")]
    [InlineData("1e3")]
    [InlineData("12 €")]
    [InlineData("١٢")]
    public void Les_lettres_et_autres_caracteres_sont_refuses_avec_un_motif(string texte)
    {
        var r = V(TypeChamp.Montant, texte);
        Assert.Null(r.Valeur);
        Assert.Contains("chiffres", r.Erreur, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_montant_trop_grand_est_refuse()
    {
        var r = V(TypeChamp.Montant, "1 000 000 000");
        Assert.Null(r.Valeur);
        Assert.Contains("dépasse", r.Erreur, StringComparison.Ordinal);
        Assert.Contains("999", r.Erreur, StringComparison.Ordinal);
        Assert.Contains("dépasse", V(TypeChamp.Montant, "99999999999999999999999999999").Erreur, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("3", 3)]
    [InlineData("99", 99)]
    public void Un_entier_est_accepte(string texte, int attendu) => Assert.Equal((decimal)attendu, V(TypeChamp.Entier, texte).Valeur);

    [Fact]
    public void Un_entier_refuse_les_decimales_le_signe_les_lettres_et_les_depassements()
    {
        Assert.Contains("décimales", V(TypeChamp.Entier, "2,5").Erreur, StringComparison.Ordinal);
        Assert.Contains("signe", V(TypeChamp.Entier, "-1").Erreur, StringComparison.Ordinal);
        Assert.Contains("chiffres", V(TypeChamp.Entier, "deux").Erreur, StringComparison.Ordinal);
        Assert.Contains("dépasse", V(TypeChamp.Entier, "100").Erreur, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1900", 1900)]
    [InlineData("1952", 1952)]
    [InlineData("2025", 2025)]
    public void Une_annee_dans_les_bornes_est_acceptee(string texte, int attendu) => Assert.Equal((decimal)attendu, V(TypeChamp.Annee, texte).Valeur);

    [Theory]
    [InlineData("1899")]
    [InlineData("2026")]
    [InlineData("0")]
    [InlineData("52")]
    public void Une_annee_hors_bornes_est_refusee_avec_les_bornes(string texte)
    {
        var r = V(TypeChamp.Annee, texte);
        Assert.Null(r.Valeur);
        Assert.Contains("entre 1900 et 2025", r.Erreur, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_bornes_de_l_annee_suivent_le_millesime()
    {
        Assert.Null(ValidationSaisie.Valider(TypeChamp.Annee, "2026", 2026).Erreur);
        Assert.Contains("entre 1900 et 2026", ValidationSaisie.Valider(TypeChamp.Annee, "2027", 2026).Erreur, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_annee_non_numerique_est_refusee()
    {
        Assert.Contains("chiffres", V(TypeChamp.Annee, "19xx").Erreur, StringComparison.Ordinal);
        Assert.Contains("décimales", V(TypeChamp.Annee, "1952,5").Erreur, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("oui", 1)]
    [InlineData("Oui", 1)]
    [InlineData("non", 0)]
    public void Une_case_a_cocher_vaut_oui_ou_non(string texte, int attendu)
    {
        var r = V(TypeChamp.Case, texte);
        Assert.Null(r.Erreur);
        Assert.Equal((decimal)attendu, r.Valeur);
    }

    [Fact]
    public void Une_case_a_cocher_refuse_tout_autre_texte() =>
        Assert.Contains("oui", V(TypeChamp.Case, "peut-être").Erreur, StringComparison.Ordinal);
}
