using System.Text;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Pdf;
using UglyToad.PdfPig.Writer;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>Extraction du texte d'un PDF en mémoire (D32) : texte par page et par ligne, erreurs traduites, octets effacés.</summary>
public class ExtracteurPdfTests
{
    private static byte[] Pdf(params string[][] pages) => PdfDeTest.Creer(pages);

    private static byte[] Positionne(params (double X, double Y, string Texte)[][] pages) => PdfDeTest.Positionne(pages);

    [Fact]
    public void Extrait_les_mots_avec_page_texte_abscisses_et_ordonnee()
    {
        var mots = ExtracteurPdf.ExtraireMots(Positionne([(40, 780, "1AJ Salaires : 12345")], [(100, 500, "Page deux")]));

        Assert.Equal(["1AJ", "Salaires", ":", "12345", "Page", "deux"], mots.Select(m => m.Texte).ToArray());
        Assert.Equal([1, 1, 1, 1, 2, 2], mots.Select(m => m.Page).ToArray());
        var premier = mots[0];
        Assert.Equal(40, premier.X, 1);
        Assert.True(premier.XFin > premier.X + 10);
        Assert.Equal(780, premier.Y, 1);
        Assert.True(mots[1].X > premier.XFin);
        Assert.Equal(100, mots[4].X, 1);
        Assert.Equal(500, mots[4].Y, 1);
    }

    [Fact]
    public void Les_mots_sont_tries_par_page_y_decroissant_puis_x_quel_que_soit_l_ordre_du_flux()
    {
        // Flux volontairement mélangé : bas avant haut, droite avant gauche, « X » à gauche de la lettre mais écrit après.
        var mots = ExtracteurPdf.ExtraireMots(Positionne(
            [(40, 700, "bas"), (300, 780, "droite"), (40, 780, "gauche"), (147, 780, "X"), (40, 778, "Marie ........ M")],
            [(40, 100, "dernier"), (40, 700, "premier")]));

        Assert.Equal(["gauche", "X", "droite", "Marie", "........", "M", "bas", "premier", "dernier"], mots.Select(m => m.Texte).ToArray());
        Assert.Equal([1, 1, 1, 1, 1, 1, 1, 2, 2], mots.Select(m => m.Page).ToArray());
    }

    [Fact]
    public void Les_espaces_separent_les_mots_et_les_points_de_conduite_forment_un_mot()
    {
        var mots = ExtracteurPdf.ExtraireMots(Positionne([(40, 780, "Marie(e)s ........ M")]));

        Assert.Equal(["Marie(e)s", "........", "M"], mots.Select(m => m.Texte).ToArray());
    }

    [Fact]
    public void Un_pdf_sans_texte_donne_aucun_mot()
    {
        var builder = new PdfDocumentBuilder();
        builder.AddPage(595, 842);

        Assert.Empty(ExtracteurPdf.ExtraireMots(builder.Build()));
    }

    [Fact]
    public void Efface_les_octets_du_pdf_apres_extraction()
    {
        var octets = Pdf(["Une ligne"]);
        Assert.Contains(octets, b => b != 0);

        ExtracteurPdf.ExtraireMots(octets);

        Assert.All(octets, b => Assert.Equal(0, b));
    }

    [Fact]
    public void Efface_les_octets_meme_si_le_pdf_est_illisible()
    {
        var octets = Encoding.ASCII.GetBytes("ceci n'est pas un pdf");

        Assert.Throws<ImportException>(() => ExtracteurPdf.ExtraireMots(octets));

        Assert.All(octets, b => Assert.Equal(0, b));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ceci n'est pas un pdf")]
    [InlineData("%PDF-1.7\n1 0 obj\n<< /Type /Catalog")]
    public void Un_fichier_qui_n_est_pas_un_pdf_donne_PasUnPdf(string contenu)
    {
        var e = Assert.Throws<ImportException>(() => ExtracteurPdf.ExtraireMots(Encoding.ASCII.GetBytes(contenu)));

        Assert.Equal(MotifImport.PasUnPdf, e.Motif);
        Assert.Equal("Ce fichier n'est pas un PDF lisible.", e.Message);
    }

    [Fact]
    public void Un_pdf_chiffre_donne_PdfChiffre()
    {
        var e = Assert.Throws<ImportException>(() => ExtracteurPdf.ExtraireMots(PdfChiffreMinimal.Octets()));

        Assert.Equal(MotifImport.PdfChiffre, e.Motif);
        Assert.Equal("Ce PDF est protégé par un mot de passe : il ne peut pas être importé. Téléchargez de nouveau la déclaration depuis votre espace particulier.", e.Message);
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
