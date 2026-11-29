using System.Text;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Pdf;
using UglyToad.PdfPig.Writer;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>Extraction du texte d'un PDF en mémoire (D32) : texte par page et par ligne, erreurs traduites, octets effacés.</summary>
public class ExtracteurPdfTests
{
    private static byte[] Pdf(params string[][] pages) => PdfDeTest.Creer(pages);

    [Fact]
    public void Extrait_le_texte_par_page_et_par_ligne()
    {
        var octets = Pdf(["DECLARATION DES REVENUS 2025", "Traitements et salaires ..... 1AJ 52 580 ........ 1BJ 112 390"], ["Page deux", "Date de naissance 01 01 1952"]);

        var pages = ExtracteurPdf.Extraire(octets);

        Assert.Equal(2, pages.Count);
        Assert.Equal(["DECLARATION DES REVENUS 2025", "Traitements et salaires ..... 1AJ 52 580 ........ 1BJ 112 390"], pages[0]);
        Assert.Equal(["Page deux", "Date de naissance 01 01 1952"], pages[1]);
    }

    [Fact]
    public void Efface_les_octets_du_pdf_apres_extraction()
    {
        var octets = Pdf(["Une ligne"]);
        Assert.Contains(octets, b => b != 0);

        ExtracteurPdf.Extraire(octets);

        Assert.All(octets, b => Assert.Equal(0, b));
    }

    [Fact]
    public void Efface_les_octets_meme_si_le_pdf_est_illisible()
    {
        var octets = Encoding.ASCII.GetBytes("ceci n'est pas un pdf");

        Assert.Throws<ImportException>(() => ExtracteurPdf.Extraire(octets));

        Assert.All(octets, b => Assert.Equal(0, b));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ceci n'est pas un pdf")]
    [InlineData("%PDF-1.7\n1 0 obj\n<< /Type /Catalog")]
    public void Un_fichier_qui_n_est_pas_un_pdf_donne_PasUnPdf(string contenu)
    {
        var e = Assert.Throws<ImportException>(() => ExtracteurPdf.Extraire(Encoding.ASCII.GetBytes(contenu)));

        Assert.Equal(MotifImport.PasUnPdf, e.Motif);
        Assert.Equal("Ce fichier n'est pas un PDF lisible.", e.Message);
    }

    [Fact]
    public void Un_pdf_chiffre_donne_PdfChiffre()
    {
        var e = Assert.Throws<ImportException>(() => ExtracteurPdf.Extraire(PdfChiffreMinimal.Octets()));

        Assert.Equal(MotifImport.PdfChiffre, e.Motif);
        Assert.Equal("Ce PDF est protégé par un mot de passe : il ne peut pas être importé. Téléchargez de nouveau la déclaration depuis votre espace particulier.", e.Message);
    }

    [Fact]
    public void Un_pdf_sans_texte_donne_des_pages_vides()
    {
        var builder = new PdfDocumentBuilder();
        builder.AddPage(595, 842);

        var pages = ExtracteurPdf.Extraire(builder.Build());

        Assert.Single(pages);
        Assert.Empty(pages[0]);
    }

    /// <summary>PDF d'une page avec un dictionnaire /Encrypt (mot de passe utilisateur inconnu) : assemblé à la main, décalages calculés.</summary>
    private static class PdfChiffreMinimal
    {
        internal static byte[] Octets()
        {
            var objets = new[]
            {
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] >>",
                "<< /Filter /Standard /V 1 /R 2 /O <" + new string('A', 64) + "> /U <" + new string('B', 64) + "> /P -4 >>",
            };
            var sb = new StringBuilder("%PDF-1.4\n");
            var decalages = new List<int>();
            for (var i = 0; i < objets.Length; i++)
            {
                decalages.Add(sb.Length);
                sb.Append(i + 1).Append(" 0 obj\n").Append(objets[i]).Append("\nendobj\n");
            }

            var xref = sb.Length;
            sb.Append("xref\n0 ").Append(objets.Length + 1).Append("\n0000000000 65535 f \n");
            foreach (var d in decalages)
            {
                sb.Append(d.ToString("D10", System.Globalization.CultureInfo.InvariantCulture)).Append(" 00000 n \n");
            }

            sb.Append("trailer\n<< /Size ").Append(objets.Length + 1).Append(" /Root 1 0 R /Encrypt 4 0 R /ID [<00112233445566778899AABBCCDDEEFF><00112233445566778899AABBCCDDEEFF>] >>\nstartxref\n").Append(xref).Append("\n%%EOF\n");
            return Encoding.ASCII.GetBytes(sb.ToString());
        }
    }
}
