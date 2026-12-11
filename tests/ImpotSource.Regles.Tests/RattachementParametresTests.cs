using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Paramètres 2025 du rattachement d'un enfant majeur (J51) : fiche du verificateur-fiscal du 2026-12-09, fichier rattachement.json (complément au millésime publié).</summary>
public class RattachementParametresTests
{
    private const string Mill = "revenus 2025 / imposition 2026";
    private static readonly Regex FormatDate = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant);

    [Fact]
    public void Valeurs_2025()
    {
        var p = FabriqueParametres.Rattachement(2025);
        Assert.Equal(21m, p.AgeLimiteRattachement.Valeur);
        Assert.Equal(25m, p.AgeLimiteRattachementEtudes.Valeur);
        Assert.Equal(18m, p.AgeMajorite.Valeur);
        Assert.Equal(6_855m, p.AbattementParPersonne.Valeur);
        Assert.Equal(2025, p.AnneeRevenus);
    }

    [Fact]
    public void Chaque_parametre_porte_sa_source_complete()
    {
        var p = FabriqueParametres.Rattachement(2025);
        foreach (var v in new[] { p.AgeLimiteRattachement, p.AgeLimiteRattachementEtudes, p.AgeMajorite, p.AbattementParPersonne })
        {
            Assert.Equal(Mill, v.Source.Millesime);
            Assert.Matches(FormatDate, v.Source.DateVerification);
            Assert.Equal("2026-12-09", v.Source.DateVerification);
            Assert.Contains("CGI art. ", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("brochure pratique IR 2026", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("p. 8", v.Source.Reference, StringComparison.Ordinal);
        }

        Assert.Contains("196 B", p.AbattementParPersonne.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("LEGIARTI000053542632", p.AbattementParPersonne.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("6-3", p.AgeLimiteRattachement.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("LEGIARTI000046197457", p.AgeLimiteRattachement.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Abattement_par_personne_egal_au_plafond_de_pension_d_un_enfant_majeur_156_II_2()
    {
        Assert.Equal(
            FabriqueParametres.RevenuImposable(2025).PlafondPensionEnfantMajeur.Valeur,
            FabriqueParametres.Rattachement(2025).AbattementParPersonne.Valeur);
    }

    [Fact]
    public void Les_parametres_du_foyer_portent_le_rattachement()
        => Assert.Equal(6_855m, FabriqueParametres.Foyer(2025).Rattachement!.AbattementParPersonne.Valeur);

    [Fact]
    public void Millesime_sans_parametres_refuse()
        => Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Rattachement(1999));

    [Fact]
    public void Fichier_incomplet_refuse()
        => Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerRattachement("{}", 2025));

    [Fact]
    public void Cle_inconnue_refusee()
    {
        const string json = """{"inconnu": {"valeur": 1, "millesime": "revenus 2025 / imposition 2026", "reference": "x", "dateVerification": "2026-12-09"}}""";
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerRattachement(json, 2025));
    }

    [Fact]
    public void Ages_incoherents_refuses()
    {
        string P(string cle, int v) => $"\"{cle}\": {{\"valeur\": {v}, \"millesime\": \"revenus 2025 / imposition 2026\", \"reference\": \"x\", \"dateVerification\": \"2026-12-09\"}}";
        // limite avec études (20) inférieure à la limite sans études (21) : incohérent.
        var json = "{" + string.Join(",", P("ageLimiteRattachement", 21), P("ageLimiteRattachementEtudes", 20), P("ageMajorite", 18), P("abattementRattachementParPersonne", 6855)) + "}";
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerRattachement(json, 2025));
    }

    [Fact]
    public void Forfait_d_hebergement_2025_et_son_coefficient_pour_un_enfant_marie()
    {
        var p = FabriqueParametres.Rattachement(2025);
        Assert.Equal(4_075m, p.ForfaitHebergementEnfantMajeur.Valeur);
        Assert.Equal(2m, p.CoefficientForfaitHebergementEnfantMarie.Valeur);
    }

    [Fact]
    public void Le_forfait_d_hebergement_porte_sa_source_complete()
    {
        var p = FabriqueParametres.Rattachement(2025);
        foreach (var v in new[] { p.ForfaitHebergementEnfantMajeur, p.CoefficientForfaitHebergementEnfantMarie })
        {
            Assert.Equal(Mill, v.Source.Millesime);
            Assert.Equal("2026-12-09", v.Source.DateVerification);
            Assert.Contains("brochure pratique IR 2026", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("12-charges_ded_rev_225a236.pdf", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("p. 228", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("BOI-IR-BASE-20-30-20-20-20200529", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("§ 220-250", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("156 II 2°", v.Source.Reference, StringComparison.Ordinal);
        }
    }
}
