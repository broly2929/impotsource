using System.Text;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Tests.Enregistrement;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace ImpotSource.Presentation.Tests.Import.Empreinte;

/// <summary>Extraction avec positions (D34) : lignes dans l'ordre du contenu, ordonnée de la ligne, segments et abscisses arrondies au point.</summary>
public class ExtractionPositionsTests
{
    private static byte[] Pdf(params (double X, double Y, string Texte)[][] pages)
    {
        var builder = new PdfDocumentBuilder();
        var police = builder.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var textes in pages)
        {
            var page = builder.AddPage(595, 842);
            foreach (var (x, y, texte) in textes)
            {
                page.AddText(texte, 10, new PdfPoint(x, y), police);
            }
        }

        return builder.Build();
    }

    private static ExtractionPositionnee Extraire(byte[] octets, int max = 20_000) => ExtracteurPdf.ExtrairePositions(octets, max);

    [Fact]
    public void Une_ligne_par_changement_de_ligne_de_base_dans_l_ordre_du_contenu()
    {
        var e = Extraire(Pdf([(40, 800, "Premiere ligne"), (40, 786, "Seconde ligne")]));

        var page = Assert.Single(e.Pages);
        Assert.Equal(1, page.Numero);
        Assert.Equal(2, page.Lignes.Count);
        Assert.Equal(800, page.Lignes[0].Y);
        Assert.Equal(786, page.Lignes[1].Y);
        Assert.Equal([(40, "Premiere ligne")], page.Lignes[0].Segments.Select(s => (s.X, s.Texte)));
        Assert.Equal([(40, "Seconde ligne")], page.Lignes[1].Segments.Select(s => (s.X, s.Texte)));
        Assert.All(page.Lignes.SelectMany(l => l.Segments), s => Assert.Equal("Helvetica", s.Police));
        Assert.False(e.Tronquee);
    }

    [Fact]
    public void Un_ecart_horizontal_important_separe_deux_segments_de_la_meme_ligne()
    {
        var e = Extraire(Pdf([(40, 800, "1AJ Salaires"), (300, 800, "12 345"), (450, 800, "1BJ")]));

        var ligne = Assert.Single(Assert.Single(e.Pages).Lignes);
        Assert.Equal(800, ligne.Y);
        Assert.Equal([(40, "1AJ Salaires"), (300, "12 345"), (450, "1BJ")], ligne.Segments.Select(s => (s.X, s.Texte)));
    }

    [Fact]
    public void Les_mots_d_un_meme_segment_restent_separes_par_une_espace()
    {
        var e = Extraire(Pdf([(40, 800, "Traitements et salaires")]));

        Assert.Equal("Traitements et salaires", Assert.Single(Assert.Single(Assert.Single(e.Pages).Lignes).Segments).Texte);
    }

    [Fact]
    public void Les_positions_sont_arrondies_au_point_en_s_eloignant_de_zero()
    {
        var e = Extraire(Pdf([(40.5, 800.4, "Un"), (100.2, 700.5, "Deux")]));

        var lignes = Assert.Single(e.Pages).Lignes;
        Assert.Equal(800, lignes[0].Y);
        Assert.Equal(41, lignes[0].Segments[0].X);
        Assert.Equal(701, lignes[1].Y);
        Assert.Equal(100, lignes[1].Segments[0].X);
    }

    [Fact]
    public void Un_retour_en_arriere_horizontal_sur_la_meme_ligne_de_base_ouvre_une_nouvelle_ligne()
    {
        var e = Extraire(Pdf([(300, 800, "Droite"), (40, 800, "Gauche")]));

        var lignes = Assert.Single(e.Pages).Lignes;
        Assert.Equal(2, lignes.Count);
        Assert.Equal(300, lignes[0].Segments[0].X);
        Assert.Equal(40, lignes[1].Segments[0].X);
    }

    [Fact]
    public void Les_pages_sont_numerotees_et_une_page_sans_texte_reste_listee()
    {
        var e = Extraire(Pdf([(40, 800, "Page un")], [], [(40, 800, "Page trois")]));

        Assert.Equal([1, 2, 3], e.Pages.Select(p => p.Numero));
        Assert.Empty(e.Pages[1].Lignes);
        Assert.Single(e.Pages[2].Lignes);
    }

    [Fact]
    public void Le_plafond_de_lignes_tronque_l_extraction()
    {
        var e = Extraire(Pdf([(40, 800, "A"), (40, 786, "B"), (40, 772, "C")]), max: 2);

        Assert.True(e.Tronquee);
        Assert.Equal(2, e.Pages.Sum(p => p.Lignes.Count));
    }

    [Fact]
    public void Un_pdf_illisible_donne_PasUnPdf_et_les_octets_sont_effaces()
    {
        var octets = Encoding.ASCII.GetBytes("ceci n'est pas un pdf");

        var e = Assert.Throws<ImportException>(() => Extraire(octets));

        Assert.Equal(MotifImport.PasUnPdf, e.Motif);
        Assert.Equal("Ce fichier n'est pas un PDF lisible.", e.Message);
        Assert.All(octets, b => Assert.Equal(0, b));
    }

    [Fact]
    public void Un_pdf_chiffre_donne_PdfChiffre()
    {
        var octets = File.ReadAllBytes(Path.Combine(DossierTemporaire.RacineDuDepot(), "tests", "ImpotSource.Presentation.Tests", "Import", "PdfFictifs", "erreur-chiffre.pdf"));

        var e = Assert.Throws<ImportException>(() => Extraire(octets));

        Assert.Equal(MotifImport.PdfChiffre, e.Motif);
        Assert.All(octets, b => Assert.Equal(0, b));
    }

    [Fact]
    public void Les_octets_sont_effaces_apres_une_extraction_reussie()
    {
        var octets = Pdf([(40, 800, "Une ligne")]);

        Extraire(octets);

        Assert.All(octets, b => Assert.Equal(0, b));
    }

    [Fact]
    public void Le_segment_porte_la_position_exacte_de_son_dernier_glyphe_visible()
    {
        var e = Extraire(Pdf([(40, 777.6, "Marie ........ M"), (147, 780.4, "X")]));

        var lignes = Assert.Single(e.Pages).Lignes;
        var m = Assert.Single(lignes[0].Segments);
        Assert.Equal("Marie ........ M", m.Texte);
        Assert.InRange(m.XGlyphe!.Value, 80, 200);
        Assert.Equal(777.6, m.YGlyphe!.Value, 1);
        var x = Assert.Single(lignes[1].Segments);
        Assert.Equal("X", x.Texte);
        Assert.Equal(147.0, x.XGlyphe!.Value, 1);
        Assert.Equal(780.4, x.YGlyphe!.Value, 1);
    }
}
