using System.Text;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Modules;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>
/// Contenu du fichier avec la section « taxeFonciere » (J26, D48, SPEC § 7) : contenu 3 dès que la section est non vide ; contenus 1 et 2 écrits octet pour octet comme en 0.25.0 ; lecture des contenus 1, 2 et 3
/// avec leurs règles de sections ; tout le reste est refusé. Foyers fictifs.
/// </summary>
public class ContenuFoyerTaxeFonciereTests
{
    // Contenu 1 tel qu'écrit par 0.18.0 puis 0.25.0 : figé en octets, ne pas modifier. Foyer fictif.
    private const string ContenuV025Version1 = "{\"contenu\":1,\"millesime\":2025,\"champs\":{\"0DA\":\"1980\",\"0DB\":\"1982\",\"1AJ\":\"30000\",\"5NA\":\"4000\",\"Situation\":\"M\"}}";

    // Contenu 2 tel qu'écrit par 0.25.0 (capturé avant toute modification de ContenuFoyer en J26) : figé en octets, ne pas modifier. Foyer et bien fictifs.
    private const string ContenuV025Version2 =
        "{\"contenu\":2,\"millesime\":2025,\"champs\":{\"0DA\":\"1980\",\"0DB\":\"1982\",\"1AJ\":\"30000\",\"5NA\":\"4000\",\"Situation\":\"M\"},\"locationMeublee\":{\"optionFrais\":\"incorporation\",\"biens\":[{\"libelle\":\"Studio\",\"titulaire\":\"declarant1\",\"loyers\":\"12 000\",\"immobilisations\":[{\"libelle\":\"Murs\",\"nature\":\"construction\",\"valeur\":\"20 000\",\"dureeAnnees\":\"20\",\"miseEnService\":\"01/01/2025\"}]}],\"deficitsAnterieurs\":{\"5GD\":\"900\"}}}";

    private static FormulaireSaisie Foyer()
    {
        var f = new FormulaireSaisie(2025);
        Outils.Remplir(f, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"), ("5NA", "4000"));
        return f;
    }

    private static ImpotSource.Presentation.Modules.Lmnp.ModuleLmnp Lmnp()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "12 000");
        m.Deficits[3].Montant.Texte = "900";
        return m;
    }

    private static byte[] Octets(string json) => Encoding.UTF8.GetBytes(json);

    private static string Texte(byte[] octets) => Encoding.UTF8.GetString(octets);

    private static ContenuFoyer.ContenuLu Lire(string json, params ISectionEnregistrable[] sections) => ContenuFoyer.LireContenu(Octets(json), new FormulaireSaisie(2025), sections);

    // ---- écriture : contenus 1 et 2 octet pour octet comme en 0.25.0 ----

    [Fact]
    public void Sans_saisie_de_module_le_contenu_1_est_identique_octet_pour_octet_a_0_25_0()
    {
        var attendu = Octets(ContenuV025Version1);
        var octets = ContenuFoyer.Serialiser(Foyer(), [OutilsLmnp.Nouveau(), OutilsTaxeFonciere.Nouveau()]);
        Assert.Equal(attendu, octets);
        Assert.Equal(attendu, ContenuFoyer.Serialiser(Foyer(), [OutilsLmnp.Nouveau()]));
        Assert.Equal(attendu, ContenuFoyer.Serialiser(Foyer()));
    }

    [Fact]
    public void Avec_la_seule_section_LMNP_le_contenu_2_est_identique_octet_pour_octet_a_0_25_0()
    {
        var attendu = Octets(ContenuV025Version2);
        Assert.Equal(attendu, ContenuFoyer.Serialiser(Foyer(), [Lmnp(), OutilsTaxeFonciere.Nouveau()]));
        Assert.Equal(attendu, ContenuFoyer.Serialiser(Foyer(), [Lmnp()]));
        Assert.Equal(attendu, ContenuFoyer.Serialiser(Foyer(), [OutilsTaxeFonciere.Nouveau(), Lmnp()]));
    }

    [Fact]
    public void Avec_une_section_taxe_fonciere_non_vide_le_contenu_est_le_3_et_les_champs_de_l_IR_sont_inchanges()
    {
        var json = Texte(ContenuFoyer.Serialiser(Foyer(), [OutilsLmnp.Nouveau(), OutilsTaxeFonciere.Simple()]));
        Assert.Equal(
            "{\"contenu\":3,\"millesime\":2025,\"champs\":{\"0DA\":\"1980\",\"0DB\":\"1982\",\"1AJ\":\"30000\",\"5NA\":\"4000\",\"Situation\":\"M\"},"
            + "\"taxeFonciere\":{\"revenuNet\":\"4000\",\"collectivites\":{\"commune\":{\"base\":\"4000\",\"taux\":\"25\"}}}}",
            json);
    }

    [Fact]
    public void Avec_les_deux_sections_non_vides_le_contenu_3_porte_les_deux_sections()
    {
        var json = Texte(ContenuFoyer.Serialiser(Foyer(), [Lmnp(), OutilsTaxeFonciere.Simple()]));
        Assert.StartsWith("{\"contenu\":3,\"millesime\":2025,\"champs\":{", json, StringComparison.Ordinal);
        Assert.Contains(",\"locationMeublee\":{\"optionFrais\":\"incorporation\"", json, StringComparison.Ordinal);
        Assert.EndsWith(",\"taxeFonciere\":{\"revenuNet\":\"4000\",\"collectivites\":{\"commune\":{\"base\":\"4000\",\"taux\":\"25\"}}}}", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_substitut_unicode_isole_dans_la_section_taxe_fonciere_est_refuse_a_l_ecriture()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.Commune.Taux.Texte = "25\ud800";
        var e = Assert.Throws<EnregistrementException>(() => ContenuFoyer.Serialiser(Foyer(), [m]));
        Assert.Equal(MotifErreur.ContenuInvalide, e.Motif);
        Assert.Contains("taxeFonciere", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void La_cle_de_section_du_format_est_celle_du_module()
    {
        Assert.Equal(ModuleTaxeFonciere.CleSectionTaxeFonciere, ContenuFoyer.CleSectionTaxeFonciere);
        Assert.Equal(3, ContenuFoyer.VersionContenuAvecTaxeFonciere);
    }

    // ---- lecture ----

    [Fact]
    public void Les_contenus_1_et_2_de_0_25_0_se_lisent()
    {
        var un = Lire(ContenuV025Version1, OutilsLmnp.Nouveau(), OutilsTaxeFonciere.Nouveau());
        Assert.Equal("4000", un.Champs["5NA"]);
        Assert.Empty(un.Sections);
        var deux = Lire(ContenuV025Version2, OutilsLmnp.Nouveau(), OutilsTaxeFonciere.Nouveau());
        var section = Assert.Single(deux.Sections);
        Assert.Equal("locationMeublee", section.Key);
    }

    [Fact]
    public void Un_contenu_3_se_lit_avec_la_seule_section_taxe_fonciere_ou_avec_les_deux()
    {
        const string tf = "\"taxeFonciere\":{\"revenuNet\":\"4000\"}";
        var seule = Lire("{\"contenu\":3,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\"}," + tf + "}", OutilsLmnp.Nouveau(), OutilsTaxeFonciere.Nouveau());
        Assert.Equal("1", seule.Champs["1AJ"]);
        Assert.Equal(["taxeFonciere"], seule.Sections.Keys.ToArray());
        var deux = Lire("{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"locationMeublee\":{}," + tf + "}", OutilsLmnp.Nouveau(), OutilsTaxeFonciere.Nouveau());
        Assert.Equal(["locationMeublee", "taxeFonciere"], deux.Sections.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        var inverse = Lire("{\"contenu\":3,\"millesime\":2025,\"champs\":{}," + tf + ",\"locationMeublee\":{}}", OutilsLmnp.Nouveau(), OutilsTaxeFonciere.Nouveau());
        Assert.Equal(2, inverse.Sections.Count);
    }

    [Theory]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{}}", "taxeFonciere")]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"locationMeublee\":{}}", "taxeFonciere")]
    [InlineData("{\"contenu\":2,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{}}", "taxeFonciere")]
    [InlineData("{\"contenu\":2,\"millesime\":2025,\"champs\":{},\"locationMeublee\":{},\"taxeFonciere\":{}}", "taxeFonciere")]
    [InlineData("{\"contenu\":1,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{}}", "taxeFonciere")]
    [InlineData("{\"contenu\":4,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{}}", "version de contenu 4")]
    [InlineData("{\"contenu\":0,\"millesime\":2025,\"champs\":{}}", "version de contenu 0")]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{},\"taxeFonciere\":{}}", "taxeFonciere")]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{},\"autreSection\":{}}", "autreSection")]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":[]}", "taxeFonciere")]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{\"revenuNet\":4000}}", "revenuNet")]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{\"bonus\":\"1\"}}", "bonus")]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{\"9ZZ\":\"1\"},\"taxeFonciere\":{}}", "9ZZ")]
    [InlineData("{\"contenu\":3,\"millesime\":2024,\"champs\":{},\"taxeFonciere\":{}}", "millésime")]
    public void Un_contenu_ou_une_section_hors_regles_est_refuse(string json, string fragment)
    {
        var e = Assert.Throws<EnregistrementException>(() => Lire(json, OutilsLmnp.Nouveau(), OutilsTaxeFonciere.Nouveau()));
        Assert.Equal(MotifErreur.ContenuInvalide, e.Motif);
        Assert.Contains(fragment, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_contenu_3_sans_module_taxe_fonciere_est_refuse_comme_section_inconnue()
    {
        var e = Assert.Throws<EnregistrementException>(() => Lire("{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{}}", OutilsLmnp.Nouveau()));
        Assert.Contains("taxeFonciere", e.Message, StringComparison.Ordinal);
    }
}
