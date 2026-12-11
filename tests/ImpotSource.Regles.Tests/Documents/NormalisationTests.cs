using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>Normalisation des libellés (J36) : pure, partagée par la validation des descripteurs et par la lecture.</summary>
public class NormalisationTests
{
    [Theory]
    [InlineData("Résultat de l'Exercice", "resultat de l'exercice")]
    [InlineData("ÉCHÉANCE À PAYER", "echeance a payer")]
    [InlineData("Cœur  Æther", "coeur aether")]
    [InlineData("Total des  loyers", "total des loyers")]
    [InlineData("  Total   des \t loyers  ", "total des loyers")]
    [InlineData("Montant de l’exercice", "montant de l'exercice")]
    [InlineData("exercice n–1", "exercice n-1")]
    [InlineData("exercice n‑1", "exercice n-1")]
    [InlineData("exercice n−1", "exercice n-1")]
    [InlineData("Total des loyers :", "total des loyers")]
    [InlineData("Total des loyers . . .", "total des loyers")]
    [InlineData("Total des loyers...", "total des loyers")]
    [InlineData("Loyers*", "loyers")]
    [InlineData("Loyers (*)", "loyers")]
    [InlineData("Loyers ** :", "loyers")]
    [InlineData("Loyers, charges", "loyers, charges")]
    [InlineData("  \u00A0 ", "")]
    public void Libelle_est_normalise(string brut, string attendu)
    {
        Assert.Equal(attendu, Normalisation.Libelle(brut));
    }

    [Theory]
    [InlineData("Résultat de l'Exercice :")]
    [InlineData("Loyers (*)")]
    [InlineData("  A  B  ")]
    public void Libelle_est_idempotent(string brut)
    {
        var une = Normalisation.Libelle(brut);

        Assert.NotEqual(brut, une);
        Assert.Equal(une, Normalisation.Libelle(une));
    }

    [Theory]
    [InlineData("Loyers", "loyers")]
    [InlineData("Loyers,", "loyers,")]
    [InlineData("L’exercice", "l'exercice")]
    [InlineData("*", "")]
    [InlineData("n–1", "n-1")]
    [InlineData("É", "e")]
    public void Mot_est_normalise_sans_retirer_la_ponctuation_finale(string brut, string attendu)
    {
        Assert.Equal(attendu, Normalisation.Mot(brut));
    }

    [Theory]
    [InlineData("Re\u0301sultat", "resultat")]
    [InlineData("E\u0301CHE\u0301ANCE A\u0300 PAYER", "echeance a payer")]
    [InlineData("c\u0327a", "ca")]
    public void Les_accents_decomposes_sont_retires_comme_les_accents_precomposes(string brut, string attendu)
    {
        Assert.Equal(attendu, Normalisation.Libelle(brut));
        Assert.Equal(attendu.Replace(" ", string.Empty, StringComparison.Ordinal), Normalisation.Mot(brut.Replace(" ", string.Empty, StringComparison.Ordinal)));
    }

    [Fact]
    public void Un_texte_nul_est_refuse()
    {
        Assert.Throws<ArgumentNullException>(() => Normalisation.Libelle(null!));
    }
}
