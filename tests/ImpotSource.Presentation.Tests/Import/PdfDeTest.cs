using System.Globalization;
using System.Text;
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

    /// <summary>
    /// PDF fictif de texte positionné en <b>WinAnsi</b> (accents, « € », U+00A0) et U+202F (code 175 du <c>/Differences</c> de la police), écrit à la main en mémoire (la police standard du
    /// constructeur de PdfPig n'encode que l'ASCII). Aucun fichier n'est écrit : usage des tests de l'empreinte (J36).
    /// </summary>
    internal static byte[] PositionneWinAnsi(params (double X, double Y, string Texte)[][] pages)
    {
        var objets = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            string.Create(CultureInfo.InvariantCulture, $"<< /Type /Pages /Kids [ {string.Concat(Enumerable.Range(0, pages.Length).Select(i => $"{4 + (2 * i)} 0 R "))}] /Count {pages.Length} >>"),
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding << /Type /Encoding /BaseEncoding /WinAnsiEncoding /Differences [ 160 /nbspace 175 /uni202F ] >> >>",
        };
        for (var i = 0; i < pages.Length; i++)
        {
            var flux = new StringBuilder();
            foreach (var (x, y, texte) in pages[i])
            {
                flux.Append(CultureInfo.InvariantCulture, $"BT\n/F1 9 Tf\n{x:0.##} {y:0.##} Td\n(").Append(EchapperWinAnsi(texte)).Append(") Tj\nET\n");
            }

            objets.Add(string.Create(CultureInfo.InvariantCulture, $"<< /Type /Page /Parent 2 0 R /MediaBox [ 0 0 595 842 ] /Resources << /Font << /F1 3 0 R >> >> /Contents {5 + (2 * i)} 0 R >>"));
            objets.Add(string.Create(CultureInfo.InvariantCulture, $"<< /Length {flux.Length} >>\nstream\n{flux}\nendstream"));
        }

        var pdf = new StringBuilder("%PDF-1.4\n");
        var decalages = new List<int>();
        for (var i = 0; i < objets.Count; i++)
        {
            decalages.Add(pdf.Length);
            pdf.Append(CultureInfo.InvariantCulture, $"{i + 1} 0 obj\n{objets[i]}\nendobj\n");
        }

        var xref = pdf.Length;
        pdf.Append(CultureInfo.InvariantCulture, $"xref\n0 {objets.Count + 1}\n0000000000 65535 f \n");
        foreach (var d in decalages)
        {
            pdf.Append(d.ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
        }

        pdf.Append(CultureInfo.InvariantCulture, $"trailer\n<< /Size {objets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.Latin1.GetBytes(pdf.ToString());
    }

    private static string EchapperWinAnsi(string texte)
    {
        var sb = new StringBuilder();
        foreach (var c in texte)
        {
            if (c == '\u202F')
            {
                sb.Append("\\257");
            }
            else if (c == '\u20AC')
            {
                sb.Append("\\200");
            }
            else if (c == '\u2013')
            {
                // Tiret demi-cadratin (code 150 de WinAnsi) : titres des tableaux de la liasse (J37).
                sb.Append("\\226");
            }
            else if (c == '\u2019')
            {
                sb.Append("\\222");
            }
            else if (c > 0xFF)
            {
                throw new InvalidOperationException("Caractère hors WinAnsi : U+" + ((int)c).ToString("X4", CultureInfo.InvariantCulture));
            }
            else if (c is '(' or ')' or '\\')
            {
                sb.Append('\\').Append(c);
            }
            else if (c is < ' ' or > '~')
            {
                sb.Append('\\').Append(Convert.ToString(c, 8).PadLeft(3, '0'));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }
}
