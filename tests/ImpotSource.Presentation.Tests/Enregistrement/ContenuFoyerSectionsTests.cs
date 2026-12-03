using System.Text;
using System.Text.Json;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Modules;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>Contenu du fichier avec sections (J19, passe B, D40, SPEC § 7) : contenu 1 si la section est vide (lisible par 0.15 à 0.18), contenu 2 sinon ; versions et sections inconnues refusées.</summary>
public class ContenuFoyerSectionsTests
{
    // Contenu 1 tel qu'écrit par 0.18.0 : figé en octets, ne pas modifier. Foyer fictif.
    private const string ContenuV018 = "{\"contenu\":1,\"millesime\":2025,\"champs\":{\"0DA\":\"1980\",\"0DB\":\"1982\",\"1AJ\":\"30000\",\"5NA\":\"4000\",\"Situation\":\"M\"}}";

    private static FormulaireSaisie Formulaire() => new(2025);

    private static byte[] Octets(string json) => Encoding.UTF8.GetBytes(json);

    private static ModuleLmnp Rempli()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "12 000");
        return m;
    }

    [Fact]
    public void Une_section_vide_donne_exactement_le_contenu_1_de_0_18()
    {
        var f = Formulaire();
        Outils.Remplir(f, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"), ("5NA", "4000"));
        Assert.Equal(ContenuV018, Encoding.UTF8.GetString(ContenuFoyer.Serialiser(f, [OutilsLmnp.Nouveau()])));
        Assert.Equal(ContenuFoyer.Serialiser(f), ContenuFoyer.Serialiser(f, [OutilsLmnp.Nouveau()]));
    }

    [Fact]
    public void Une_section_non_vide_donne_le_contenu_2_avec_la_cle_locationMeublee()
    {
        var f = Formulaire();
        var json = Encoding.UTF8.GetString(ContenuFoyer.Serialiser(f, [Rempli()]));
        using var d = JsonDocument.Parse(json);
        Assert.Equal(2, d.RootElement.GetProperty("contenu").GetInt32());
        Assert.Equal(2025, d.RootElement.GetProperty("millesime").GetInt32());
        Assert.True(d.RootElement.TryGetProperty("champs", out _));
        Assert.Equal(JsonValueKind.Object, d.RootElement.GetProperty("locationMeublee").ValueKind);
        Assert.StartsWith("{\"contenu\":2,\"millesime\":2025,\"champs\":{},\"locationMeublee\":{", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_substitut_unicode_isole_dans_un_texte_de_section_est_refuse_a_l_ecriture_sans_remplacement_silencieux()
    {
        var m = Rempli();
        m.Biens[0].Libelle.Texte = "Studio\ud800";
        var e = Assert.Throws<EnregistrementException>(() => ContenuFoyer.Serialiser(Formulaire(), [m]));
        Assert.Equal(MotifErreur.ContenuInvalide, e.Motif);
        Assert.Contains("locationMeublee", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_contenu_2_se_relit_avec_ses_champs_et_sa_section()
    {
        var f = Formulaire();
        Outils.Remplir(f, ("Situation", "M"), ("1AJ", "30000"));
        var source = Rempli();
        var octets = ContenuFoyer.Serialiser(f, [source]);
        var lu = ContenuFoyer.LireContenu(octets, Formulaire(), [OutilsLmnp.Nouveau()]);
        Assert.Equal("30000", lu.Champs["1AJ"]);
        var section = Assert.Single(lu.Sections);
        Assert.Equal("locationMeublee", section.Key);
        var cible = OutilsLmnp.Nouveau();
        cible.ChargerSection(section.Value);
        Assert.Equal(source.EcrireSection()!.ToJsonString(), cible.EcrireSection()!.ToJsonString());
    }

    [Fact]
    public void Un_fichier_0_18_contenu_1_se_lit_sans_section_et_laisse_le_module_vide()
    {
        var lu = ContenuFoyer.LireContenu(Octets(ContenuV018), Formulaire(), [OutilsLmnp.Nouveau()]);
        Assert.Equal("4000", lu.Champs["5NA"]);
        Assert.Empty(lu.Sections);
        Assert.Equal("4000", ContenuFoyer.Lire(Octets(ContenuV018), Formulaire())["5NA"]);
    }

    [Theory]
    [InlineData("{\"contenu\":4,\"millesime\":2025,\"champs\":{},\"locationMeublee\":{}}", "version de contenu")]
    [InlineData("{\"contenu\":0,\"millesime\":2025,\"champs\":{}}", "version de contenu")]
    [InlineData("{\"contenu\":2,\"millesime\":2025,\"champs\":{}}", "section")]
    [InlineData("{\"contenu\":2,\"millesime\":2025,\"champs\":{},\"locationMeublee\":{},\"autreSection\":{}}", "autreSection")]
    [InlineData("{\"contenu\":2,\"millesime\":2025,\"champs\":{},\"autreSection\":{}}", "autreSection")]
    [InlineData("{\"contenu\":2,\"millesime\":2025,\"champs\":{},\"locationMeublee\":{},\"locationMeublee\":{}}", "locationMeublee")]
    [InlineData("{\"contenu\":1,\"millesime\":2025,\"champs\":{},\"locationMeublee\":{}}", "locationMeublee")]
    [InlineData("{\"contenu\":2,\"millesime\":2025,\"champs\":{},\"locationMeublee\":[]}", "locationMeublee")]
    [InlineData("{\"contenu\":2,\"millesime\":2025,\"champs\":{},\"locationMeublee\":{\"biens\":[{\"libelle\":\"A\",\"loyers\":12}]}}", "loyers")]
    [InlineData("{\"contenu\":2,\"millesime\":2025,\"champs\":{\"9ZZ\":\"1\"},\"locationMeublee\":{}}", "9ZZ")]
    public void Une_version_une_section_ou_une_forme_de_section_invalide_est_refusee(string json, string fragment)
    {
        var e = Assert.Throws<EnregistrementException>(() => ContenuFoyer.LireContenu(Octets(json), Formulaire(), [OutilsLmnp.Nouveau()]));
        Assert.Equal(MotifErreur.ContenuInvalide, e.Motif);
        Assert.Contains(fragment, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_module_de_section_le_contenu_2_et_toute_section_sont_refuses()
    {
        var octets = ContenuFoyer.Serialiser(Formulaire(), [Rempli()]);
        var e = Assert.Throws<EnregistrementException>(() => ContenuFoyer.Lire(octets, Formulaire()));
        Assert.Equal(MotifErreur.ContenuInvalide, e.Motif);
    }

    [Fact]
    public void Un_texte_non_enregistrable_dans_la_section_est_refuse_a_la_saisie()
    {
        var m = OutilsLmnp.Nouveau();
        var b = m.AjouterBien();
        b.Libelle.Texte = "A\uD800B";
        Assert.False(string.IsNullOrEmpty(b.Libelle.Erreur));
    }

    [Fact]
    public void Un_texte_de_champ_invalide_dans_la_section_est_lu_sans_refus()
    {
        const string json = "{\"contenu\":2,\"millesime\":2025,\"champs\":{},\"locationMeublee\":{\"biens\":[{\"libelle\":\"A\",\"loyers\":\"abc\"}]}}";
        var lu = ContenuFoyer.LireContenu(Octets(json), Formulaire(), [OutilsLmnp.Nouveau()]);
        Assert.Single(lu.Sections);
    }
}
