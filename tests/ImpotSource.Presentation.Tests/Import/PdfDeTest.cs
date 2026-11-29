using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>PDF fictifs construits en mémoire pour les tests d'orchestration (texte seul, sans accents). Non déterministes (usage interne aux tests) ; les fixtures versionnées viennent de l'outil.</summary>
internal static class PdfDeTest
{
    internal static byte[] Creer(params string[][] pages)
    {
        var builder = new PdfDocumentBuilder();
        var police = builder.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var lignes in pages)
        {
            var page = builder.AddPage(595, 842);
            var y = 800.0;
            foreach (var ligne in lignes)
            {
                page.AddText(ligne, 10, new PdfPoint(40, y), police);
                y -= 14;
            }
        }

        return builder.Build();
    }

    /// <summary>Déclaration fictive minimale : titre, état civil, situation et quelques cases.</summary>
    internal static byte[] Declaration(int millesime, params string[] lignes) =>
        Creer(["FOYER FICTIF - document genere par ImpotSource", $"DECLARATION DES REVENUS {millesime}", "Formulaire 2042", .. lignes]);

    /// <summary>Un célibataire né en 1980 avec un salaire, une case inconnue (1CJ) et une case sans valeur.</summary>
    internal static byte[] DeclarationStandard(int millesime = 2025) =>
        Declaration(millesime,
            "1 ETAT CIVIL", "Date de naissance 01 01 1980",
            "A Situation du foyer fiscal", "Celibataire ..... C X",
            "Traitements et salaires ..... 1AJ 40 000 ........ 1BJ",
            "Une case ..... 1CJ 500",
            "Dons ..... 7UD 200 ........ 7UF 100");
}
