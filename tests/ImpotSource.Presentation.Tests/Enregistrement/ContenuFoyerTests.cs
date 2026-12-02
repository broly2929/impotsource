using System.Text;
using ImpotSource.Presentation.Enregistrement;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>Contenu en clair d'un fichier (D28) : JSON des champs dont le texte diffère de la valeur initiale.</summary>
public class ContenuFoyerTests
{
    private static FormulaireSaisie Formulaire() => new(2025);

    private static string Json(FormulaireSaisie f) => Encoding.UTF8.GetString(ContenuFoyer.Serialiser(f));

    private static byte[] Octets(string json) => Encoding.UTF8.GetBytes(json);

    [Fact]
    public void Formulaire_initial_ne_contient_aucun_champ()
    {
        Assert.Equal("{\"contenu\":1,\"millesime\":2025,\"champs\":{}}", Json(Formulaire()));
    }

    [Fact]
    public void Seuls_les_champs_modifies_sont_ecrits_dans_l_ordre_ordinal_avec_leur_texte_brut()
    {
        var f = Outils.Remplir(Formulaire(), ("1AJ", " 30 000 "), ("0DA", "1980"), ("Situation", "M"), ("AltFraisReels1", "1500"));
        Assert.Equal("{\"contenu\":1,\"millesime\":2025,\"champs\":{\"0DA\":\"1980\",\"1AJ\":\" 30 000 \",\"AltFraisReels1\":\"1500\",\"Situation\":\"M\"}}", Json(f));
    }

    [Fact]
    public void Un_texte_avec_un_substitut_Unicode_isole_est_refuse_avec_le_motif_contenu_invalide()
    {
        var f = Formulaire();
        f.Champs.First(c => c.Code == "1AJ").Texte = "\uD800";
        var e = Assert.Throws<EnregistrementException>(() => ContenuFoyer.Serialiser(f));
        Assert.Equal(MotifErreur.ContenuInvalide, e.Motif);
    }

    [Fact]
    public void Un_champ_remis_a_sa_valeur_initiale_n_est_pas_ecrit()
    {
        var f = Outils.Remplir(Formulaire(), ("1AJ", "30000"), ("Situation", "M"));
        Outils.Remplir(f, ("1AJ", string.Empty), ("Situation", "C"));
        Assert.Equal("{\"contenu\":1,\"millesime\":2025,\"champs\":{}}", Json(f));
    }

    [Fact]
    public void Lecture_rend_les_champs_ecrits()
    {
        var f = Outils.Remplir(Formulaire(), ("1AJ", "30000"), ("Situation", "M"), ("AltFraisReels2", "700"));
        var lus = ContenuFoyer.Lire(ContenuFoyer.Serialiser(f), Formulaire());
        Assert.Equal(3, lus.Count);
        Assert.Equal("30000", lus["1AJ"]);
        Assert.Equal("M", lus["Situation"]);
        Assert.Equal("700", lus["AltFraisReels2"]);
    }

    [Fact]
    public void Les_caracteres_non_ASCII_et_speciaux_font_l_aller_retour()
    {
        var f = Outils.Remplir(Formulaire(), ("1AJ", "é\"\\\n  1 \U0001F600"));
        Assert.Equal("é\"\\\n  1 \U0001F600", ContenuFoyer.Lire(ContenuFoyer.Serialiser(f), Formulaire())["1AJ"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("pas du json")]
    [InlineData("{\"contenu\":1,\"millesime\":2025,\"champs\":{")]
    [InlineData("[]")]
    [InlineData("{\"millesime\":2025,\"champs\":{}}")]
    [InlineData("{\"contenu\":1,\"champs\":{}}")]
    [InlineData("{\"contenu\":1,\"millesime\":2025}")]
    [InlineData("{\"contenu\":2,\"millesime\":2025,\"champs\":{}}")]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{}}")]
    [InlineData("{\"contenu\":0,\"millesime\":2025,\"champs\":{}}")]
    [InlineData("{\"contenu\":\"1\",\"millesime\":2025,\"champs\":{}}")]
    [InlineData("{\"contenu\":1.5,\"millesime\":2025,\"champs\":{}}")]
    [InlineData("{\"contenu\":1,\"millesime\":2024,\"champs\":{}}")]
    [InlineData("{\"contenu\":1,\"millesime\":2026,\"champs\":{}}")]
    [InlineData("{\"contenu\":1,\"millesime\":\"2025\",\"champs\":{}}")]
    [InlineData("{\"contenu\":1,\"millesime\":2025,\"champs\":{\"9ZZ\":\"1\"}}")]
    [InlineData("{\"contenu\":1,\"millesime\":2025,\"champs\":{\"1aj\":\"1\"}}")]
    [InlineData("{\"contenu\":1,\"millesime\":2025,\"champs\":{\"1AJ\":12}}")]
    [InlineData("{\"contenu\":1,\"millesime\":2025,\"champs\":{\"1AJ\":null}}")]
    [InlineData("{\"contenu\":1,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\",\"1AJ\":\"2\"}}")]
    [InlineData("{\"contenu\":1,\"millesime\":2025,\"champs\":[]}")]
    [InlineData("{\"contenu\":1,\"millesime\":2025,\"champs\":{},\"extra\":1}")]
    [InlineData("{\"contenu\":1,\"millesime\":2025,\"champs\":{}} suite")]
    public void Contenu_invalide_est_refuse_avec_le_motif_contenu_invalide(string json)
    {
        var e = Assert.Throws<EnregistrementException>(() => ContenuFoyer.Lire(Octets(json), Formulaire()));
        Assert.Equal(MotifErreur.ContenuInvalide, e.Motif);
        Assert.StartsWith("Contenu invalide", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Octets_qui_ne_sont_pas_de_l_UTF8_sont_refuses()
    {
        var e = Assert.Throws<EnregistrementException>(() => ContenuFoyer.Lire([0xFF, 0xFE, 0x7B, 0x7D], Formulaire()));
        Assert.Equal(MotifErreur.ContenuInvalide, e.Motif);
    }

    [Fact]
    public void Un_texte_invalide_au_sens_de_la_validation_est_charge_tel_quel()
    {
        // La validation de saisie relève du formulaire : le fichier reproduit la saisie, y compris erronée.
        var lus = ContenuFoyer.Lire(Octets("{\"contenu\":1,\"millesime\":2025,\"champs\":{\"1AJ\":\"abc\"}}"), Formulaire());
        Assert.Equal("abc", lus["1AJ"]);
    }

    [Theory]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{\"9ZZ\":\"1\"},\"extra\":1}", "version de contenu")]
    [InlineData("{\"extra\":1,\"champs\":{\"9ZZ\":\"1\"},\"contenu\":3,\"millesime\":2025}", "version de contenu")]
    [InlineData("{\"contenu\":1,\"millesime\":2024,\"champs\":{\"9ZZ\":\"1\"},\"extra\":1}", "millésime")]
    public void Version_et_millesime_sont_controles_avant_les_proprietes_et_champs_inconnus(string json, string attendu)
    {
        var e = Assert.Throws<EnregistrementException>(() => ContenuFoyer.Lire(Octets(json), Formulaire()));
        Assert.Equal(MotifErreur.ContenuInvalide, e.Motif);
        Assert.Contains(attendu, e.Message, StringComparison.Ordinal);
    }
}
