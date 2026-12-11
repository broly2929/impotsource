using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Import.Empreinte;

/// <summary>Chaîne extraction puis anonymisation (D34) : seul le texte anonymisé sort ; mêmes erreurs que l'import ; PDF sans texte refusé.</summary>
public class GenerateurEmpreinteTests
{
    private static string Fixture(string nom) => Path.Combine(DossierTemporaire.RacineDuDepot(), "tests", "ImpotSource.Presentation.Tests", "Import", "PdfFictifs", nom);

    [Fact]
    public void Produit_l_empreinte_anonymisee_d_un_pdf_a_texte()
    {
        var octets = PdfDeTest.Creer(["DECLARATION DES REVENUS 2025", "1AJ Salaires - Declarant 1 : 12 345", "Dupont Jean"]);

        var empreinte = GenerateurEmpreinte.Produire(octets, "1.2.3");

        Assert.StartsWith("# Empreinte anonymisée ImpotSource 1.2.3 (format 6)\n", empreinte, StringComparison.Ordinal);
        Assert.Contains("=== page 1 ===", empreinte, StringComparison.Ordinal);
        Assert.Contains("1AJ Salaires - Declarant {N} : {N}", empreinte, StringComparison.Ordinal);
        Assert.DoesNotContain("Dupont", empreinte, StringComparison.Ordinal);
        Assert.DoesNotContain("12 345", empreinte, StringComparison.Ordinal);
        Assert.Matches(@"\[y=\d{3}\] \[x=040\] 1AJ", empreinte);
    }

    [Theory]
    [InlineData("x-minuscule", "[x=147] X {police=Helvetica}")]
    [InlineData("coche", "[x=147] {U+2713} {police=Helvetica}")]
    [InlineData("carre", "[x=147] {U+25A0} {police=Helvetica}")]
    [InlineData("zapf", "[x=147] {U+2714} {police=ZapfDingbats}")]
    [InlineData("wingdings", "[x=147] {U+00FC} {police=police 1}")]
    public void L_empreinte_d_une_marque_de_case_donne_son_point_de_code_et_sa_police(string marque, string attendu)
    {
        var empreinte = GenerateurEmpreinte.Produire(File.ReadAllBytes(Fixture($"declaration-2025-marque-{marque}.pdf")), "1.0.0");

        var page2 = empreinte[empreinte.IndexOf("=== page 2 ===", StringComparison.Ordinal)..empreinte.IndexOf("=== page 3 ===", StringComparison.Ordinal)];
        Assert.True(page2.Contains("[y=780] " + attendu, StringComparison.Ordinal), string.Join('\n', page2.Split('\n').Where(l => l.StartsWith("[y=780]", StringComparison.Ordinal))) + "\n" + empreinte[empreinte.IndexOf("=== polices ===", StringComparison.Ordinal)..]);
    }

    [Fact]
    public void L_empreinte_du_pdf_reel_fictif_donne_la_position_de_la_marque_et_des_lettres_de_case()
    {
        var empreinte = GenerateurEmpreinte.Produire(File.ReadAllBytes(Fixture("declaration-2025-pdf-reel.pdf")), "1.0.0");

        var page2 = empreinte[empreinte.IndexOf("=== page 2 ===", StringComparison.Ordinal)..empreinte.IndexOf("=== page 3 ===", StringComparison.Ordinal)];
        Assert.Contains("[x=147] X {police=Helvetica} {x=147.0 y=780.4}", page2, StringComparison.Ordinal);
        Assert.Contains("[x=557] {N}", page2, StringComparison.Ordinal);
        Assert.DoesNotContain("[x=557] {N} {x=", page2, StringComparison.Ordinal);
        Assert.Contains("M {x=157.0 y=777.6}", page2, StringComparison.Ordinal);
        Assert.Contains("F {x=544.0 y=708.3}", page2, StringComparison.Ordinal);
        Assert.DoesNotContain("{x=", empreinte[empreinte.IndexOf("=== page 3 ===", StringComparison.Ordinal)..], StringComparison.Ordinal);
    }

    [Fact]
    public void Efface_les_octets_du_pdf()
    {
        var octets = PdfDeTest.Creer(["Une ligne"]);

        GenerateurEmpreinte.Produire(octets, "1.0.0");

        Assert.All(octets, b => Assert.Equal(0, b));
    }

    [Fact]
    public void Un_pdf_sans_texte_donne_PdfSansTexte_avec_un_message_propre_a_l_empreinte()
    {
        var e = Assert.Throws<ImportException>(() => GenerateurEmpreinte.Produire(File.ReadAllBytes(Fixture("erreur-sans-texte.pdf")), "1.0.0"));

        Assert.Equal(MotifImport.PdfSansTexte, e.Motif);
        Assert.Equal("Ce PDF ne contient pas de texte (document scanné ou image) : aucune empreinte ne peut en être produite.", e.Message);
    }

    [Fact]
    public void Un_pdf_chiffre_et_un_fichier_qui_n_est_pas_un_pdf_donnent_les_memes_erreurs_que_l_import()
    {
        Assert.Equal(MotifImport.PdfChiffre, Assert.Throws<ImportException>(() => GenerateurEmpreinte.Produire(File.ReadAllBytes(Fixture("erreur-chiffre.pdf")), "1.0.0")).Motif);
        Assert.Equal(MotifImport.PasUnPdf, Assert.Throws<ImportException>(() => GenerateurEmpreinte.Produire("pas un pdf"u8.ToArray(), "1.0.0")).Motif);
    }

    [Fact]
    public void Aucune_metadonnee_du_pdf_n_apparait_dans_l_empreinte()
    {
        // Les fixtures portent un /Title et un /Producer (marqueur « ImpotSource-FoyerFictif ») : ils ne doivent jamais sortir.
        var empreinte = GenerateurEmpreinte.Produire(File.ReadAllBytes(Fixture("declaration-2025-principale.pdf")), "1.0.0");

        Assert.DoesNotContain("FoyerFictif", empreinte, StringComparison.Ordinal);
        Assert.DoesNotContain("Declaration fictive", empreinte, StringComparison.Ordinal);
        Assert.DoesNotContain("declaration-2025", empreinte, StringComparison.Ordinal);
        Assert.DoesNotContain(".pdf", empreinte, StringComparison.Ordinal);
    }
}
