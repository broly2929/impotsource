using System.Text.Json;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Tests.Modules;
using ImpotSource.Presentation.Tests.Parcours;

namespace ImpotSource.Presentation.Tests.Exemples;

/// <summary>
/// Générateur des contenus de fichier des exemples (J33, D50), hors du code de production : chaque contenu est produit en rejouant les cases du golden d'origine (mêmes aides de rejeu que les tests de J8, J15, J26 et J32),
/// puis en le sérialisant par <see cref="ContenuFoyer"/> (même sérialisation que « Enregistrer »). Jamais saisi à la main. Les fichiers de <c>src/ImpotSource.Presentation/Exemples/Contenus</c> sont ceux que ce générateur produit
/// (test <c>Les_contenus_embarques_sont_ceux_que_produit_le_golden</c>) ; <see cref="Regenerer_les_contenus_des_exemples_si_demande"/> les réécrit.
/// </summary>
public class GenerateurContenuExemples
{
    /// <summary>Variable d'environnement qui, si elle porte un dossier, déclenche la réécriture des contenus (commande de maintenance, sans effet autrement).</summary>
    internal const string VariableRegeneration = "IMPOTSOURCE_REGENERER_EXEMPLES";

    internal static JsonDocument LireGolden(ExempleFictif exemple) => JsonDocument.Parse(File.ReadAllText(Path.Combine(GoldenViewModelTests.Dossier, exemple.GoldenOrigine + ".json")));

    /// <summary>Contenu du fichier du foyer que produit le golden d'origine de l'exemple.</summary>
    internal static byte[] Produire(ExempleFictif exemple)
    {
        using var document = LireGolden(exemple);
        var racine = document.RootElement;
        if (exemple.GoldenOrigine.StartsWith("simulateur-", StringComparison.Ordinal))
        {
            return ContenuFoyer.Serialiser(GoldenViewModelTests.Rejouer(racine.GetProperty("Saisie")).Formulaire);
        }

        if (exemple.GoldenOrigine.StartsWith("tfp-", StringComparison.Ordinal))
        {
            return ContenuFoyer.Serialiser(new FormulaireSaisie(2025), [OutilsParcoursTf.SaisirExpert(racine.GetProperty("Entrees"))]);
        }

        if (exemple.GoldenOrigine.StartsWith("lmnp-guide-", StringComparison.Ordinal))
        {
            return ContenuFoyer.Serialiser(new FormulaireSaisie(2025), [OutilsParcoursLmnp.RejouerExpert(racine)]);
        }

        throw new InvalidOperationException("Golden d'origine inconnu : " + exemple.GoldenOrigine);
    }

    [Fact]
    public void Regenerer_les_contenus_des_exemples_si_demande()
    {
        var dossier = System.Environment.GetEnvironmentVariable(VariableRegeneration);
        if (string.IsNullOrEmpty(dossier))
        {
            return;
        }

        foreach (var exemple in CatalogueExemples.Exemples)
        {
            File.WriteAllBytes(Path.Combine(dossier, exemple.Identifiant + ".json"), Produire(exemple));
        }
    }
}
