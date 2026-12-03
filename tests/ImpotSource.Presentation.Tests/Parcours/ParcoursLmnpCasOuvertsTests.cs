using System.Text.Json;
using static ImpotSource.Presentation.Tests.Parcours.OutilsParcoursLmnp;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Cas non sourcés du parcours « Location meublée » (J32) : constat du module sur les deux lectures de V151 (taxe foncière déductible au réel : montant de l'avis ou taxe foncière seule), valeurs du second calcul à la main du verificateur-fiscal du 2026-12-03.
/// Foyer fictif : golden G4 du guide (loyers 7 200, intérêts 900, copropriété 800, assurance 120, dotation 1 440), avis de taxe foncière de 700 dont 100 de taxe d'ordures ménagères. Vert dès l'écriture : aucun code de règle modifié.
/// </summary>
public class ParcoursLmnpCasOuvertsTests
{
    private static string Resultat(string taxeFonciere)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(GoldenViewModelTests.Dossier, "lmnp-guide-G4.json")));
        var (module, _, p) = Nouveau();
        Appliquer(p, document.RootElement, bilan: true);
        p["C2"].Reponse = taxeFonciere;
        Assert.True(module.EstCalcule, module.MessageEtat);
        return module.ResultatsTitulaires.Single().MontantAffecte;
    }

    [Fact]
    public void V151_lecture_retenue_le_montant_de_l_avis_700_donne_un_resultat_de_3240()
    {
        Assert.Equal(Formats.Euros(3240m), Resultat("700"));
    }

    [Fact]
    public void V151_lecture_alternative_la_taxe_fonciere_seule_600_donnerait_un_resultat_de_3340()
    {
        Assert.Equal(Formats.Euros(3340m), Resultat("600"));
    }
}
