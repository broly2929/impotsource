using System.Text;
using System.Text.Json;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Modules;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>
/// Fichier du foyer, objet facultatif « situation » de la section « taxeFonciere » (J27, D49) : contenu 3 inchangé ; un fichier de 0.26.0 se relit tel quel et se réécrit octet pour octet ; les contenus 1 et 2 et le
/// contenu 3 sans « situation » sont ceux de 0.26.0 ; forme stricte (propriétés inconnues refusées : un fichier avec « situation » n'est donc pas lisible par 0.26.0) ; aller-retour avec situation complète. Foyers fictifs.
/// </summary>
public class ContenuFoyerTaxeFonciereSituationTests
{
    // Contenu 3 tel qu'écrit par 0.26.0 (capturé avant toute modification de J27) : figé en octets, ne pas modifier. Foyer et avis fictifs.
    private const string ContenuV026 =
        "{\"contenu\":3,\"millesime\":2025,\"champs\":{\"0DA\":\"1980\",\"0DB\":\"1982\",\"1AJ\":\"30000\",\"5NA\":\"4000\",\"Situation\":\"M\"},\"taxeFonciere\":{\"revenuNet\":\"4000\",\"collectivites\":{\"commune\":{\"base\":\"4000\",\"taux\":\"25\"},\"epci\":{\"base\":\"4000\",\"taux\":\"5,5\"}},\"teom\":{\"taux\":\"10\",\"cinqPremieresAnnees\":true},\"totalAvis\":\"1500\"}}";

    private const string SituationComplete =
        "\"situation\":{\"dateNaissance\":\"10/05/1949\",\"aspaOuAsi\":true,\"aah\":true,\"occupation\":\"habitationPrincipale\",\"maintien\":{\"origine\":\"art1390\",\"derniereAnnee\":\"2023\"},\"quotePart\":\"50\",\"rfr\":\"12000\",\"parts\":\"2,5\"}";

    private static FormulaireSaisie Foyer()
    {
        var f = new FormulaireSaisie(2025);
        Outils.Remplir(f, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"), ("5NA", "4000"));
        return f;
    }

    private static ModuleTaxeFonciere ModuleV026()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.Epci.Base.Texte = "4000";
        m.Epci.Taux.Texte = "5,5";
        m.Teom.Taux.Texte = "10";
        m.Teom.CinqPremieresAnnees.Coche = true;
        m.TotalAvis.Texte = "1500";
        return m;
    }

    private static string Section(ModuleTaxeFonciere m) => m.EcrireSection()!.ToJsonString();

    private static ContenuFoyer.ContenuLu Lire(string json, params ISectionEnregistrable[] sections) => ContenuFoyer.LireContenu(Encoding.UTF8.GetBytes(json), new FormulaireSaisie(2025), sections);

    private static ModuleTaxeFonciere Charger(string sectionJson)
    {
        var m = OutilsTaxeFonciere.Nouveau();
        using var doc = JsonDocument.Parse(sectionJson);
        m.ChargerSection(doc.RootElement);
        return m;
    }

    // ---- 0.26.0 ----

    [Fact]
    public void Le_module_sans_situation_ecrit_octet_pour_octet_le_contenu_3_de_0_26_0()
        => Assert.Equal(Encoding.UTF8.GetBytes(ContenuV026), ContenuFoyer.Serialiser(Foyer(), [ModuleV026()]));

    [Fact]
    public void Un_fichier_de_0_26_0_se_relit_tel_quel_et_se_reecrit_identique()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        var lu = Lire(ContenuV026, OutilsLmnp.Nouveau(), m);
        Assert.Equal("4000", lu.Champs["5NA"]);
        Assert.Equal(["taxeFonciere"], lu.Sections.Keys.ToArray());
        m.ChargerSection(lu.Sections["taxeFonciere"]);
        Assert.True(m.Situation.EstVide);
        Assert.Equal("5,5", m.Epci.Taux.Texte);
        Assert.True(m.Teom.CinqPremieresAnnees.Coche);
        Assert.Equal(Encoding.UTF8.GetBytes(ContenuV026), ContenuFoyer.Serialiser(Foyer(), [m]));
    }

    // ---- écriture ----

    [Fact]
    public void La_situation_complete_s_ecrit_telle_que_saisie_en_derniere_propriete_de_la_section_sans_changer_le_contenu()
    {
        var m = ModuleV026();
        m.Situation.DateNaissance.Texte = "10/05/1949";
        m.Situation.AspaOuAsi.Coche = true;
        m.Situation.Aah.Coche = true;
        m.Situation.Occupation.Valeur = "habitationPrincipale";
        m.Situation.MaintienOrigine.Valeur = "art1390";
        m.Situation.MaintienAnnee.Texte = "2023";
        m.Situation.QuotePart.Texte = "50";
        m.Situation.Rfr.Texte = "12000";
        m.Situation.Parts.Texte = "2,5";
        var attendu = ContenuV026.Replace("\"totalAvis\":\"1500\"}}", "\"totalAvis\":\"1500\"," + SituationComplete + "}}", StringComparison.Ordinal);
        Assert.Equal(attendu, Encoding.UTF8.GetString(ContenuFoyer.Serialiser(Foyer(), [m])));
        Assert.Equal(3, ContenuFoyer.VersionContenuAvecTaxeFonciere);
    }

    [Fact]
    public void Seuls_les_champs_non_vides_de_la_situation_sont_ecrits_et_la_situation_vide_n_est_pas_ecrite()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Situation.Rfr.Texte = "12000";
        Assert.Equal("{\"situation\":{\"rfr\":\"12000\"}}", Section(m));
        m.Situation.Rfr.Texte = string.Empty;
        Assert.Null(m.EcrireSection());
        m.Situation.AspaOuAsi.Coche = true;
        Assert.Equal("{\"situation\":{\"aspaOuAsi\":true}}", Section(m));
        m.Situation.AspaOuAsi.Coche = false;
        m.Situation.MaintienOrigine.Valeur = "art1391";
        Assert.Equal("{\"situation\":{\"maintien\":{\"origine\":\"art1391\"}}}", Section(m));
        var avis = ModuleV026();
        Assert.DoesNotContain("situation", Section(avis), StringComparison.Ordinal);
    }

    [Fact]
    public void Les_textes_invalides_de_la_situation_sont_ecrits_tels_que_saisis()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Situation.DateNaissance.Texte = "1949-05-10";
        m.Situation.Parts.Texte = "1,1";
        Assert.Equal("{\"situation\":{\"dateNaissance\":\"1949-05-10\",\"parts\":\"1,1\"}}", Section(m));
    }

    // ---- lecture ----

    [Fact]
    public void Aller_retour_avec_la_situation_complete()
    {
        var m = ModuleV026();
        m.Situation.DateNaissance.Texte = "10/05/1949";
        m.Situation.AspaOuAsi.Coche = true;
        m.Situation.Aah.Coche = true;
        m.Situation.Occupation.Valeur = "autreLogementHabite";
        m.Situation.MaintienOrigine.Valeur = "art1391";
        m.Situation.MaintienAnnee.Texte = "2022";
        m.Situation.QuotePart.Texte = "33,3333";
        m.Situation.Rfr.Texte = "12 000";
        m.Situation.Parts.Texte = "2,5";
        var octets = ContenuFoyer.Serialiser(Foyer(), [m]);

        var relu = OutilsTaxeFonciere.Nouveau();
        var lu = Lire(Encoding.UTF8.GetString(octets), OutilsLmnp.Nouveau(), relu);
        relu.ChargerSection(lu.Sections["taxeFonciere"]);
        var s = relu.Situation;
        Assert.Equal("10/05/1949", s.DateNaissance.Texte);
        Assert.True(s.AspaOuAsi.Coche);
        Assert.True(s.Aah.Coche);
        Assert.Equal("autreLogementHabite", s.Occupation.Valeur);
        Assert.Equal("art1391", s.MaintienOrigine.Valeur);
        Assert.Equal("2022", s.MaintienAnnee.Texte);
        Assert.Equal("33,3333", s.QuotePart.Texte);
        Assert.Equal("12 000", s.Rfr.Texte);
        Assert.Equal("2,5", s.Parts.Texte);
        Assert.True(relu.SituationOuverte);
        Assert.Equal(octets, ContenuFoyer.Serialiser(Foyer(), [relu]));
        Assert.Equal(m.TotalAffiche, relu.TotalAffiche);
    }

    [Fact]
    public void Un_texte_invalide_est_recharge_tel_quel_et_signale_sur_le_champ_et_un_chargement_sans_situation_la_vide()
    {
        var m = Charger("{\"situation\":{\"dateNaissance\":\"1949-05-10\",\"parts\":\"1,1\"}}");
        Assert.Equal("1949-05-10", m.Situation.DateNaissance.Texte);
        Assert.NotNull(m.Situation.DateNaissance.Erreur);
        Assert.NotNull(m.Situation.Parts.Erreur);
        m.ChargerSection(null);
        Assert.True(m.Situation.EstVide);
        Assert.Equal(string.Empty, m.Situation.DateNaissance.Texte);
        Assert.False(m.SituationOuverte);
        Assert.Equal(string.Empty, m.Situation.Occupation.Valeur);
        Assert.False(m.Situation.AspaOuAsi.Coche);
    }

    [Fact]
    public void Une_situation_vide_ou_absente_se_charge_comme_vide()
    {
        Assert.True(Charger("{\"situation\":{}}").Situation.EstVide);
        Assert.True(Charger("{\"revenuNet\":\"4000\"}").Situation.EstVide);
    }

    [Fact]
    public void Ouvrir_un_fichier_sans_situation_vide_la_situation_precedente()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Situation.Rfr.Texte = "1";
        m.Situation.AspaOuAsi.Coche = true;
        using var doc = JsonDocument.Parse("{\"revenuNet\":\"4000\"}");
        m.ChargerSection(doc.RootElement);
        Assert.True(m.Situation.EstVide);
        Assert.Equal("4000", m.RevenuNet.Texte);
    }

    [Theory]
    [InlineData("{\"situation\":[]}", "situation")]
    [InlineData("{\"situation\":{\"bonus\":\"1\"}}", "bonus")]
    [InlineData("{\"situation\":{\"rfr\":12000}}", "rfr")]
    [InlineData("{\"situation\":{\"aspaOuAsi\":\"oui\"}}", "aspaOuAsi")]
    [InlineData("{\"situation\":{\"aah\":1}}", "aah")]
    [InlineData("{\"situation\":{\"occupation\":\"palais\"}}", "occupation")]
    [InlineData("{\"situation\":{\"occupation\":3}}", "occupation")]
    [InlineData("{\"situation\":{\"maintien\":{\"origine\":\"art1392\"}}}", "origine")]
    [InlineData("{\"situation\":{\"maintien\":{\"derniereAnnee\":2023}}}", "derniereAnnee")]
    [InlineData("{\"situation\":{\"maintien\":{\"autre\":\"x\"}}}", "autre")]
    [InlineData("{\"situation\":{\"maintien\":\"art1390\"}}", "maintien")]
    [InlineData("{\"situation\":{\"rfr\":\"1\",\"rfr\":\"2\"}}", "rfr")]
    [InlineData("{\"situation\":{},\"situation\":{}}", "situation")]
    public void Une_situation_de_forme_invalide_est_refusee_et_rien_n_est_modifie(string section, string fragment)
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.RevenuNet.Texte = "777";
        m.Situation.Rfr.Texte = "5";
        using var doc = JsonDocument.Parse(section);
        var message = m.VerifierSection(doc.RootElement);
        Assert.NotNull(message);
        Assert.Contains(fragment, message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => m.ChargerSection(doc.RootElement));
        Assert.Equal("777", m.RevenuNet.Texte);
        Assert.Equal("5", m.Situation.Rfr.Texte);
    }

    [Fact]
    public void Un_fichier_avec_situation_est_lu_par_le_contenu_3_et_refuse_pour_une_forme_invalide_comme_un_contenu_invalide()
    {
        var ok = Lire("{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{" + SituationComplete + "}}", OutilsLmnp.Nouveau(), OutilsTaxeFonciere.Nouveau());
        Assert.Equal(["taxeFonciere"], ok.Sections.Keys.ToArray());
        var e = Assert.Throws<EnregistrementException>(() => Lire("{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{\"situation\":{\"bonus\":\"1\"}}}", OutilsLmnp.Nouveau(), OutilsTaxeFonciere.Nouveau()));
        Assert.Equal(MotifErreur.ContenuInvalide, e.Motif);
        Assert.Contains("bonus", e.Message, StringComparison.Ordinal);
    }
}
