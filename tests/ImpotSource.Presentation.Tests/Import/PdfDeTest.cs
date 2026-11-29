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

    /// <summary>PDF fictif de texte positionné (x, y, texte) : une liste d'éléments par page, dans l'ordre fourni.</summary>
    internal static byte[] Positionne(params (double X, double Y, string Texte)[][] pages)
    {
        var builder = new PdfDocumentBuilder();
        var police = builder.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var elements in pages)
        {
            var page = builder.AddPage(595, 842);
            foreach (var (x, y, texte) in elements)
            {
                page.AddText(texte, 9, new PdfPoint(x, y), police);
            }
        }

        return builder.Build();
    }

    /// <summary>
    /// Déclaration en ligne fictive (structure D35) : titre et « 2042 » en page 1 ; « Celibataire ........ C » coché (X deux points plus haut, flux inversé) en page 2 ; récapitulatif en page 3
    /// avec un salaire (1AJ), un code inconnu (1CJ), 7UD (sens changeant), 7UF et une case sans valeur (1BJ).
    /// </summary>
    internal static byte[] DeclarationStandard(int millesime = 2025) =>
        Positionne(
            [(40, 810, "FOYER FICTIF - document genere par ImpotSource"), (40, 780, $"Declaration en ligne des revenus {millesime}"), (40, 766, "Formulaire 2042")],
            [(147, 780, "X"), (40, 778, "Celibataire ........ C")],
            [
                (40, 780, "1AJ Salaires - Declarant 1 : 40000"),
                (40, 766, "1BJ Salaires - Declarant 2"),
                (40, 752, "1CJ Une case inconnue : 500"),
                (40, 738, "7UD Dons - periode : 200"),
                (40, 724, "7UF Dons aux autres organismes : 100"),
            ]);
}
