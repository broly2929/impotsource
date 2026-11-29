using System;
using System.Collections.Generic;
using ImpotSource.Presentation.Import;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using UglyToad.PdfPig.Exceptions;

namespace ImpotSource.Presentation.Import.Pdf;

/// <summary>
/// Octets d'un PDF → texte par page et par ligne (D32). <b>Seul type de Presentation autorisé à utiliser PdfPig</b> (test d'architecture) ; lecture en mémoire d'un tableau
/// d'octets, aucune E/S. Les octets sont effacés (<see cref="Array.Clear(Array)"/>) après l'extraction, document disposé d'abord, y compris en cas d'échec ; le texte extrait n'est pas conservé ici.
/// Les lignes sont celles de l'ordre de contenu de PdfPig (espaces répétées réduites à une) ; les lignes vides sont omises.
/// </summary>
internal static class ExtracteurPdf
{
    private static readonly ParsingOptions Options = new() { UseLenientParsing = true, SkipMissingFonts = true };

    private static readonly ContentOrderTextExtractor.Options OptionsTexte = new() { SeparateParagraphsWithDoubleNewline = false, ReplaceWhitespaceWithSpace = true };

    /// <exception cref="ImportException"><see cref="MotifImport.PdfChiffre"/> (mot de passe requis) ou <see cref="MotifImport.PasUnPdf"/> (format ou lecture en échec).</exception>
    internal static IReadOnlyList<IReadOnlyList<string>> Extraire(byte[] octets)
    {
        ArgumentNullException.ThrowIfNull(octets);
        try
        {
            using var document = PdfDocument.Open(octets, Options);
            var pages = new List<IReadOnlyList<string>>();
            foreach (var page in document.GetPages())
            {
                pages.Add(Lignes(ContentOrderTextExtractor.GetText(page, OptionsTexte)));
            }

            return pages;
        }
        catch (PdfDocumentEncryptedException)
        {
            throw new ImportException(MotifImport.PdfChiffre, "Ce PDF est protégé par un mot de passe : il ne peut pas être importé. Téléchargez de nouveau la déclaration depuis votre espace particulier.");
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // PdfDocumentFormatException et toute autre exception de lecture (PDF tronqué ou corrompu) : le fichier n'est pas un PDF lisible. Le message de PdfPig n'est jamais repris.
            throw new ImportException(MotifImport.PasUnPdf, "Ce fichier n'est pas un PDF lisible.");
        }
        finally
        {
            Array.Clear(octets);
        }
    }

    private static List<string> Lignes(string texte)
    {
        var lignes = new List<string>();
        foreach (var brute in texte.Split('\n'))
        {
            var ligne = brute.Trim('\r', ' ');
            if (ligne.Length > 0)
            {
                lignes.Add(ligne);
            }
        }

        return lignes;
    }
}
