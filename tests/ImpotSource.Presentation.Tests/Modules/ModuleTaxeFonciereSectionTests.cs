using System.Text.Json;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Module Taxe foncière (J26, D48), section « taxeFonciere » du fichier : saisie seulement (textes tels que saisis, état des cases), jamais un résultat ni la valeur locative ; forme validée comme « locationMeublee »
/// (objet, propriétés connues non répétées, types JSON) ; un texte de champ invalide est rechargé tel quel et signalé sur le champ ; un chargement ne signale aucune modification. Foyers fictifs.
/// </summary>
public class ModuleTaxeFonciereSectionTests
{
    private static JsonElement Json(string texte)
    {
        using var d = JsonDocument.Parse(texte);
        return d.RootElement.Clone();
    }

    [Fact]
    public void La_section_porte_la_cle_taxeFonciere_et_le_module_l_implemente()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        ISectionEnregistrable section = m;
        Assert.Equal("taxeFonciere", section.CleSection);
        Assert.Equal(ModuleTaxeFonciere.CleSectionTaxeFonciere, section.CleSection);
    }

    [Fact]
    public void Un_module_vide_n_ecrit_aucune_section()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.True(m.EstVide);
        Assert.Null(m.EcrireSection());
    }

    [Fact]
    public void La_section_ne_contient_que_les_textes_saisis_tels_quels_et_l_etat_des_cases()
    {
        var m = OutilsTaxeFonciere.Simple();
        Assert.Equal("{\"revenuNet\":\"4000\",\"collectivites\":{\"commune\":{\"base\":\"4000\",\"taux\":\"25\"}}}", m.EcrireSection()!.ToJsonString());
        m.Commune.Taux.Texte = "25,50";
        m.Teom.Taux.Texte = " 5,6 ";
        m.Teom.CinqPremieresAnnees.Coche = true;
        m.Gemapi.Base.Texte = "1 000";
        m.Gemapi.Taux.Texte = "0,3";
        m.TotalAvis.Texte = "1500";
        m.FraisTse.Texte = "1";
        Assert.Equal(
            "{\"revenuNet\":\"4000\",\"collectivites\":{\"commune\":{\"base\":\"4000\",\"taux\":\"25,50\"},\"gemapi\":{\"base\":\"1 000\",\"taux\":\"0,3\"}},"
            + "\"teom\":{\"taux\":\" 5,6 \",\"cinqPremieresAnnees\":true},\"frais\":{\"tse\":\"1\"},\"totalAvis\":\"1500\"}",
            m.EcrireSection()!.ToJsonString());
    }

    [Fact]
    public void La_section_n_ecrit_ni_resultat_ni_valeur_locative()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.ValeurLocative.Texte = "8000";
        var json = m.EcrireSection()!.ToJsonString();
        Assert.DoesNotContain("8000", json, StringComparison.Ordinal);
        Assert.DoesNotContain("1030", json, StringComparison.Ordinal);
        Assert.DoesNotContain("1000", json, StringComparison.Ordinal);
        Assert.DoesNotContain("valeur", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("total", json.Replace("totalAvis", string.Empty, StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("tf-A1")]
    [InlineData("tf-A2")]
    public void Aller_retour_de_la_section_meme_saisie_meme_resultat(string cas)
    {
        using var doc = OutilsTaxeFonciere.Golden(cas);
        var source = OutilsTaxeFonciere.Saisir(doc.RootElement.GetProperty("Entrees"));
        var json = source.EcrireSection()!.ToJsonString();

        var cible = OutilsTaxeFonciere.Nouveau();
        var signaux = 0;
        cible.SaisieModifiee += (_, _) => signaux++;
        cible.ChargerSection(Json(json));
        Assert.Equal(0, signaux);
        Assert.Equal(json, cible.EcrireSection()!.ToJsonString());
        Assert.Equal(source.Champs.Select(c => c.Texte), cible.Champs.Select(c => c.Texte));
        Assert.Equal(source.Teom.CinqPremieresAnnees.Coche, cible.Teom.CinqPremieresAnnees.Coche);
        Assert.Equal(source.Resultat!.Total, cible.Resultat!.Total);
        Assert.Equal(source.Resultat.MontantAPayer, cible.Resultat.MontantAPayer);
        Assert.Equal(source.Resultat.EcartGlobal, cible.Resultat.EcartGlobal);
        Assert.Equal(source.Resultat.Conforme, cible.Resultat.Conforme);
        Assert.Equal(source.MessagesEcart, cible.MessagesEcart);
        Assert.Equal(source.LignesControle, cible.LignesControle);
        Assert.True(cible.CasParticuliersOuverts);
        Assert.True(cible.TeomOuverte);
    }

    [Fact]
    public void Charger_une_section_sans_valeur_dans_les_zones_les_replie()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.Syndicat.Taux.Texte = "1";
        m.Teom.Taux.Texte = "5";
        Assert.True(m.CasParticuliersOuverts);
        Assert.True(m.TeomOuverte);
        m.ChargerSection(Json("{\"revenuNet\":\"4000\",\"collectivites\":{\"commune\":{\"base\":\"4000\",\"taux\":\"25\"}}}"));
        Assert.False(m.CasParticuliersOuverts);
        Assert.False(m.TeomOuverte);
        Assert.True(m.Syndicat.Taux.EstVide);
        Assert.Equal(1030m, m.Resultat!.Total);
    }

    [Fact]
    public void Charger_null_vide_le_module_sans_signaler_de_modification()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.Teom.CinqPremieresAnnees.Coche = true;
        var signaux = 0;
        m.SaisieModifiee += (_, _) => signaux++;
        m.ChargerSection(null);
        Assert.Equal(0, signaux);
        Assert.True(m.EstVide);
        Assert.Null(m.EcrireSection());
        Assert.False(m.Teom.CinqPremieresAnnees.Coche);
        Assert.Equal(EtatCalcul.Incomplet, m.EtatCalcul);
        Assert.Null(m.Resultat);
    }

    [Fact]
    public void Un_texte_de_champ_invalide_est_recharge_tel_quel_et_signale_sur_le_champ()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.ChargerSection(Json("{\"revenuNet\":\"4000\",\"collectivites\":{\"commune\":{\"base\":\"4000\",\"taux\":\"abc\"}}}"));
        Assert.Equal("abc", m.Commune.Taux.Texte);
        Assert.True(m.Commune.Taux.HasErreur);
        Assert.Equal(EtatCalcul.Incomplet, m.EtatCalcul);
        Assert.Equal("{\"revenuNet\":\"4000\",\"collectivites\":{\"commune\":{\"base\":\"4000\",\"taux\":\"abc\"}}}", m.EcrireSection()!.ToJsonString());
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("\"x\"")]
    [InlineData("{\"inconnue\":\"1\"}")]
    [InlineData("{\"revenuNet\":\"1\",\"revenuNet\":\"2\"}")]
    [InlineData("{\"revenuNet\":4000}")]
    [InlineData("{\"revenuNet\":null}")]
    [InlineData("{\"collectivites\":[]}")]
    [InlineData("{\"collectivites\":{\"autre\":{}}}")]
    [InlineData("{\"collectivites\":{\"commune\":\"x\"}}")]
    [InlineData("{\"collectivites\":{\"commune\":{\"bonus\":\"1\"}}}")]
    [InlineData("{\"collectivites\":{\"commune\":{\"base\":1}}}")]
    [InlineData("{\"collectivites\":{\"commune\":{},\"commune\":{}}}")]
    [InlineData("{\"collectivites\":{\"commune\":{\"base\":\"1\",\"base\":\"2\"}}}")]
    [InlineData("{\"teom\":{\"cinqPremieresAnnees\":\"oui\"}}")]
    [InlineData("{\"teom\":{\"cinqPremieresAnnees\":true,\"cinqPremieresAnnees\":true}}")]
    [InlineData("{\"teom\":{\"inconnue\":\"1\"}}")]
    [InlineData("{\"teom\":[]}")]
    [InlineData("{\"frais\":{\"autre\":\"1\"}}")]
    [InlineData("{\"frais\":{\"tse\":2}}")]
    [InlineData("{\"totalAvis\":true}")]
    [InlineData("{\"aPayerAvis\":[]}")]
    public void Une_section_de_forme_invalide_est_refusee_et_ne_modifie_rien(string json)
    {
        var m = OutilsTaxeFonciere.Simple();
        var avant = m.EcrireSection()!.ToJsonString();
        var message = m.VerifierSection(Json(json));
        Assert.False(string.IsNullOrWhiteSpace(message));
        Assert.Contains("taxeFonciere", message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => m.ChargerSection(Json(json)));
        Assert.Equal(avant, m.EcrireSection()!.ToJsonString());
        Assert.Equal(1030m, m.Resultat!.Total);
    }

    [Fact]
    public void Une_section_valide_est_acceptee_par_la_verification()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.Null(m.VerifierSection(Json("{}")));
        Assert.Null(m.VerifierSection(Json("{\"revenuNet\":\"1\",\"collectivites\":{\"commune\":{\"base\":\"1\",\"taux\":\"2\",\"cotisation\":\"0\"}},\"teom\":{\"taux\":\"1\",\"baseAvis\":\"1\",\"partIncitative\":\"1\",\"cinqPremieresAnnees\":false,\"cotisation\":\"1\"},\"frais\":{\"tfpbGemapi\":\"1\",\"syndicatsTaxeIdf\":\"1\",\"tse\":\"1\",\"teom\":\"1\"},\"totalAvis\":\"1\",\"aPayerAvis\":\"1\"}")));
        Assert.True(m.EstVide);
    }

    [Fact]
    public void Une_section_vide_chargee_laisse_un_module_vide()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.ChargerSection(Json("{}"));
        Assert.True(m.EstVide);
    }
}
