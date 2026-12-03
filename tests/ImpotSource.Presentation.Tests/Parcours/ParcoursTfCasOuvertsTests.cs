using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Cas de lecture non sourcés du parcours « Taxe foncière » (J31), inscrits dans <c>docs/fiscal/a-verifier-simulateur.md</c> au moment où ils sont codés : constat du moteur, sans modification de règle. Foyer fictif A2-75
/// (rapport du verificateur-fiscal du 2026-12-03, second calcul à la main). Aucun simulateur officiel de la taxe foncière n'existe (D47).
/// </summary>
public class ParcoursTfCasOuvertsTests
{
    [Fact]
    public void V149_lecture_retenue_bien_commun_sans_indivision_la_quote_part_reste_vide_exoneration_1395_total_212()
    {
        var (m, p) = OutilsParcoursTf.FoyerA275();
        Assert.Equal(string.Empty, p["S5"].Reponse);
        Assert.Equal(string.Empty, p["S5a"].Reponse);
        Assert.Equal(1395m, m.Resultat!.Exoneration);
        Assert.Equal(212m, m.Resultat.Total);
    }

    [Fact]
    public void V149_lecture_alternative_l_epoux_saisit_50_pour_cent_comme_quote_part_exoneration_696_total_911()
    {
        // Second calcul à la main du verificateur-fiscal : cotisations restantes commune 496, intercommunalité 134, taxe pour les milieux aquatiques 6, frais 19 ; syndicat 26, taxe de la région Île-de-France 11,
        // frais 3 ; taxe spéciale d'équipement 4, frais 0 ; soit 699 ; exonération 696 ; total 911.
        var (m, p) = OutilsParcoursTf.FoyerA275();
        p["S5"].Reponse = "oui";
        p["S5a"].Reponse = "50";
        Assert.Equal("50", m.Situation.QuotePart.Texte);
        Assert.Equal(696m, m.Resultat!.Exoneration);
        Assert.Equal(911m, m.Resultat.Total);
        Assert.Equal(911m, m.Resultat.TotalAlternatif);
    }

    /// <summary>Foyer fictif de V150 : avis du golden tf-A2 sans total lu ni montant à payer lu, titulaire de l'allocation de solidarité aux personnes âgées, habitation principale, indivision successorale (quote-part saisie ou vide).</summary>
    private static (ModuleTaxeFonciere Module, ParcoursTaxeFonciere Parcours) FoyerV150(string quotePart)
    {
        var (m, p) = OutilsParcoursTf.FoyerA275();
        p["S1"].Reponse = string.Empty;
        p["S2"].Reponse = "oui";
        p["S7a"].Reponse = string.Empty;
        p["S7b"].Reponse = string.Empty;
        p["S5"].Reponse = "oui";
        p["S5a"].Reponse = quotePart;
        return (m, p);
    }

    [Fact]
    public void V150_lecture_retenue_quote_part_saisie_l_exoneration_est_limitee_a_la_quote_part()
    {
        var (m, _) = FoyerV150("50");
        Assert.Equal("50", m.Situation.QuotePart.Texte);
        Assert.Equal(696m, m.Resultat!.Exoneration);
        Assert.Equal(911m, m.Resultat.Total);
    }

    [Fact]
    public void V150_lecture_alternative_quote_part_vide_exoneration_totale_de_l_article_1390_I()
    {
        var (m, p) = FoyerV150(string.Empty);
        Assert.Equal("oui", p["S5"].Reponse);
        Assert.Equal(1395m, m.Resultat!.Exoneration);
        Assert.Equal(212m, m.Resultat.Total);
    }
}
