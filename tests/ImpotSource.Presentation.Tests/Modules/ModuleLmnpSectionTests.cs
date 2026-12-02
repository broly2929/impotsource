using System.Text.Json;
using System.Text.Json.Nodes;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>Section « locationMeublee » du fichier (J19, passe B, D40, SPEC § 7) : la saisie du module, jamais un résultat ; contrat neutre <see cref="ISectionEnregistrable"/>. Foyers fictifs.</summary>
public class ModuleLmnpSectionTests
{
    private static ModuleLmnp Rempli()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.BienE3(m);
        var b = OutilsLmnp.Bien(m, "6 000,50", TitulaireLmnp.Declarant2, mes: "01/01/2020");
        b.DateAcquisition.Texte = "15/03/2020";
        b.FraisAcquisition.Texte = "1 200";
        b.DebutLocation.Texte = "01/02/2025";
        b.DateCession.Texte = "31/10/2025";
        b.ValeurLocative.Texte = "300";
        var c = b.AjouterCharge();
        c.Libelle.Texte = "Entretien";
        c.Nature = NatureChargeLmnp.AutresChargesExternes;
        c.Montant.Texte = "250";
        var d = b.AjouterDiffere();
        d.AnneeOrigine.Texte = "2024";
        d.Montant.Texte = "800";
        b.Immobilisations[0].Sortie.Texte = "31/10/2025";
        m.OptionFrais = OptionFraisAcquisition.Charge;
        m.ComptabiliteSuperSimplifiee = true;
        m.Titulaires[1].RecettesSoumisesCotisations = true;
        var n = m.Titulaires[0].AjouterCharge();
        n.Libelle.Texte = "Comptabilité";
        n.Montant.Texte = "400";
        m.Deficits[2].Montant.Texte = "1 500";
        return m;
    }

    private static JsonElement Element(JsonNode noeud) => JsonDocument.Parse(noeud.ToJsonString()).RootElement.Clone();

    [Fact]
    public void Le_contrat_est_la_section_locationMeublee()
    {
        ISectionEnregistrable s = OutilsLmnp.Nouveau();
        Assert.Equal("locationMeublee", s.CleSection);
    }

    [Fact]
    public void Un_module_vide_n_ecrit_aucune_section()
    {
        ISectionEnregistrable s = OutilsLmnp.Nouveau();
        Assert.True(s.EstVide);
        Assert.Null(s.EcrireSection());
    }

    [Fact]
    public void Modifier_une_option_ou_un_choix_rend_le_module_non_vide()
    {
        var m = OutilsLmnp.Nouveau();
        m.ComptabiliteSuperSimplifiee = true;
        Assert.False(m.EstVide);
        m.ComptabiliteSuperSimplifiee = false;
        Assert.True(m.EstVide);
        m.Titulaires[2].RecettesSoumisesCotisations = true;
        Assert.False(m.EstVide);
        m.Titulaires[2].RecettesSoumisesCotisations = false;
        m.Deficits[0].Montant.Texte = "10";
        Assert.False(m.EstVide);
    }

    [Fact]
    public void La_section_ne_contient_que_la_saisie_aucun_resultat()
    {
        var json = Rempli().EcrireSection()!.ToJsonString();
        foreach (var interdit in new[] { "resultat", "Resultat", "dotationDeduite", "plafond", "5NA", "trace", "differeExercice", "cumul" })
        {
            Assert.DoesNotContain(interdit, json, StringComparison.Ordinal);
        }

        Assert.Contains("6 000,50", json, StringComparison.Ordinal);
        Assert.Contains("15/03/2020", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Aller_retour_complet_la_section_et_les_resultats_sont_identiques()
    {
        var source = Rempli();
        Assert.True(source.EstCalcule, source.MessageEtat);
        var noeud = source.EcrireSection()!;
        var cible = OutilsLmnp.Nouveau();
        Assert.Null(cible.VerifierSection(Element(noeud)));
        cible.ChargerSection(Element(noeud));
        Assert.Equal(noeud.ToJsonString(), cible.EcrireSection()!.ToJsonString());
        Assert.Equal(source.ResultatsBiens, cible.ResultatsBiens);
        Assert.Equal(source.ResultatsTitulaires, cible.ResultatsTitulaires);
        Assert.Equal(source.Reprise!.Deficits, cible.Reprise!.Deficits);
        Assert.Equal(source.Trace, cible.Trace);
        Assert.Equal(source.Biens.Select(b => b.Libelle.Texte), cible.Biens.Select(b => b.Libelle.Texte));
        Assert.Equal(OptionFraisAcquisition.Charge, cible.OptionFrais);
        Assert.True(cible.ComptabiliteSuperSimplifiee);
        Assert.True(cible.Titulaires[1].RecettesSoumisesCotisations);
        Assert.Equal("1 500", cible.Deficits[2].Montant.Texte);
    }

    [Fact]
    public void Charger_une_section_absente_vide_le_module_sans_notifier_une_modification()
    {
        var m = Rempli();
        var modifications = 0;
        m.SaisieModifiee += (_, _) => modifications++;
        m.ChargerSection(null);
        Assert.True(m.EstVide);
        Assert.Empty(m.Biens);
        Assert.Equal(0, modifications);
        Assert.Empty(m.ResultatsBiens);
    }

    [Fact]
    public void Charger_une_section_ne_notifie_pas_de_modification_mais_une_saisie_le_fait()
    {
        var noeud = Rempli().EcrireSection()!;
        var m = OutilsLmnp.Nouveau();
        var modifications = 0;
        m.SaisieModifiee += (_, _) => modifications++;
        m.ChargerSection(Element(noeud));
        Assert.Equal(0, modifications);
        m.Biens[0].Loyers.Texte = "1";
        Assert.True(modifications > 0);
    }

    [Theory]
    [InlineData("loyers", "abc")]
    [InlineData("loyers", "12,5x")]
    [InlineData("loyers", "-5")]
    [InlineData("dateAcquisition", "2020-03-15")]
    [InlineData("dateAcquisition", "31/02/2020")]
    public void Un_champ_de_bien_invalide_est_accepte_a_la_lecture_rechargé_tel_quel_et_signale_par_le_champ(string cle, string valeur)
    {
        var noeud = Rempli().EcrireSection()!;
        noeud["biens"]![0]![cle] = valeur;
        var cible = OutilsLmnp.Nouveau();
        Assert.Null(cible.VerifierSection(Element(noeud)));
        cible.ChargerSection(Element(noeud));
        var champ = cle == "loyers" ? cible.Biens[0].Loyers : cible.Biens[0].DateAcquisition;
        Assert.Equal(valeur, champ.Texte);
        Assert.True(champ.HasErreur);
        Assert.NotNull(champ.Erreur);
    }

    [Fact]
    public void Une_immobilisation_un_differe_ou_un_deficit_invalide_est_recharge_tel_quel_et_signale()
    {
        var noeud = Rempli().EcrireSection()!;
        noeud["biens"]![0]!["immobilisations"]![0]!["dureeAnnees"] = "zéro";
        noeud["deficitsAnterieurs"]!["5GC"] = "12,5x";
        noeud["biens"]![1]!["differes"]![0]!["anneeOrigine"] = "1700";
        var cible = OutilsLmnp.Nouveau();
        Assert.Null(cible.VerifierSection(Element(noeud)));
        cible.ChargerSection(Element(noeud));
        Assert.Equal("zéro", cible.Biens[0].Immobilisations[0].DureeAnnees.Texte);
        Assert.True(cible.Biens[0].Immobilisations[0].DureeAnnees.HasErreur);
        var deficit = cible.Deficits.First(d => d.Code == "5GC").Montant;
        Assert.Equal("12,5x", deficit.Texte);
        Assert.True(deficit.HasErreur);
        Assert.Equal("1700", cible.Biens[1].Differes[0].AnneeOrigine.Texte);
        Assert.True(cible.Biens[1].Differes[0].AnneeOrigine.HasErreur);
    }

    [Fact]
    public void Un_nombre_deraisonnable_d_elements_est_refuse()
    {
        var biens = string.Join(",", Enumerable.Repeat("{}", 1001));
        using var d = JsonDocument.Parse("{\"biens\":[" + biens + "]}");
        Assert.False(string.IsNullOrWhiteSpace(OutilsLmnp.Nouveau().VerifierSection(d.RootElement)));
    }

    [Theory]
    [InlineData("""{"inconnu":1}""")]
    [InlineData("""[]""")]
    [InlineData("""{"optionFrais":"autre"}""")]
    [InlineData("""{"optionFrais":1}""")]
    [InlineData("""{"comptabiliteSuperSimplifiee":"oui"}""")]
    [InlineData("""{"biens":{}}""")]
    [InlineData("""{"biens":[{"titulaire":"declarant9"}]}""")]
    [InlineData("""{"biens":[{"libelle":"A","loyers":12}]}""")]
    [InlineData("""{"biens":[{"libelle":"A","bonus":"x"}]}""")]
    [InlineData("""{"titulaires":[{"titulaire":"declarant1","recettesSoumisesCotisations":"vrai"}]}""")]
    [InlineData("""{"titulaires":[{"titulaire":"declarant1"},{"titulaire":"declarant1"}]}""")]
    [InlineData("""{"deficitsAnterieurs":{"5GZ":"1"}}""")]
    [InlineData("""{"deficitsAnterieurs":{"5GA":3}}""")]
    public void Une_section_de_forme_inconnue_est_refusee_sans_toucher_au_module(string json)
    {
        var m = Rempli();
        var avant = m.EcrireSection()!.ToJsonString();
        using var d = JsonDocument.Parse(json);
        Assert.False(string.IsNullOrWhiteSpace(m.VerifierSection(d.RootElement)));
        Assert.Equal(avant, m.EcrireSection()!.ToJsonString());
    }

    [Fact]
    public void Charger_une_section_invalide_leve_une_exception_et_laisse_le_module_inchange()
    {
        var m = Rempli();
        var avant = m.EcrireSection()!.ToJsonString();
        using var d = JsonDocument.Parse("""{"biens":[{"libelle":"A","bonus":"x"}]}""");
        Assert.Throws<ArgumentException>(() => m.ChargerSection(d.RootElement));
        Assert.Equal(avant, m.EcrireSection()!.ToJsonString());
    }

    [Fact]
    public void Une_section_valide_minimale_est_acceptee()
    {
        using var d = JsonDocument.Parse("""{"biens":[{"libelle":"A"}]}""");
        Assert.Null(OutilsLmnp.Nouveau().VerifierSection(d.RootElement));
    }
}
