using System;
using System.Linq;
using ImpotSource.Presentation.Import.Pdf;

namespace ImpotSource.Presentation.Import.Empreinte;

/// <summary>
/// Chaîne de l'empreinte (D34) : octets du PDF → extraction avec positions → anonymisation → texte. <b>Seul le texte anonymisé sort</b> de cette méthode ; le texte brut reste dans
/// des variables locales, n'est ni conservé ni journalisé. Les octets sont effacés par l'extracteur. À appeler hors du thread de l'interface.
/// </summary>
internal static class GenerateurEmpreinte
{
    /// <exception cref="ImportException">PDF chiffré, fichier illisible, ou PDF sans texte.</exception>
    internal static string Produire(byte[] octets, string version)
    {
        var extraction = ExtracteurPdf.ExtrairePositions(octets, FormatEmpreinte.MaxLignes);
        if (!extraction.Pages.Any(p => p.Lignes.Count > 0))
        {
            throw new ImportException(MotifImport.PdfSansTexte, "Ce PDF ne contient pas de texte (document scanné ou image) : aucune empreinte ne peut en être produite.");
        }

        return FormatEmpreinte.Produire(extraction, version);
    }
}
