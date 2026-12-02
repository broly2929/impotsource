using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// J23c (D45), cas particuliers repliés : zone du bien (date de cession, non loué sur tout l'exercice, valeur locative, date de sortie de chaque immobilisation) et zone du module (comptabilité super simplifiée).
/// Repliées par défaut ; dépliées dès qu'une valeur y est saisie ou chargée ; l'utilisateur peut replier ; l'état n'est pas enregistré dans le fichier et ne signale aucune modification. Foyers fictifs.
/// </summary>
public class ModuleLmnpCasParticuliersTests
{
    private static BienSaisie BienVide(ModuleLmnp m) => m.AjouterBien();

    [Fact]
    public void Un_bien_neuf_a_ses_cas_particuliers_replies_et_un_en_tete_sans_compteur()
    {
        var bien = BienVide(OutilsLmnp.Nouveau());
        Assert.False(bien.CasParticuliersOuverts);
        Assert.Equal(0, bien.NombreCasParticuliers);
        Assert.Equal("Cas particuliers", bien.EnTeteCasParticuliers);
    }

    [Fact]
    public void Le_module_neuf_a_ses_cas_particuliers_replies()
    {
        var m = OutilsLmnp.Nouveau();
        Assert.False(m.CasParticuliersOuverts);
        Assert.Equal("Cas particuliers", m.EnTeteCasParticuliers);
    }

    [Fact]
    public void La_date_de_cession_deplie_la_zone_et_compte_un()
    {
        var bien = BienVide(OutilsLmnp.Nouveau());
        bien.DateCession.Texte = "15/03/2025";
        Assert.True(bien.CasParticuliersOuverts);
        Assert.Equal(1, bien.NombreCasParticuliers);
        Assert.Equal("Cas particuliers (1 renseigné)", bien.EnTeteCasParticuliers);
    }

    [Fact]
    public void Non_loue_sur_l_exercice_deplie_la_zone()
    {
        var bien = BienVide(OutilsLmnp.Nouveau());
        bien.NonLoueSurExercice = true;
        Assert.True(bien.CasParticuliersOuverts);
        Assert.Equal(1, bien.NombreCasParticuliers);
    }

    [Fact]
    public void La_valeur_locative_deplie_la_zone()
    {
        var bien = BienVide(OutilsLmnp.Nouveau());
        bien.ValeurLocative.Texte = "1 000";
        Assert.True(bien.CasParticuliersOuverts);
        Assert.Equal(1, bien.NombreCasParticuliers);
    }

    [Fact]
    public void La_date_de_sortie_d_une_immobilisation_deplie_la_zone()
    {
        var bien = BienVide(OutilsLmnp.Nouveau());
        var immo = bien.AjouterImmobilisation();
        Assert.False(bien.CasParticuliersOuverts);
        immo.Sortie.Texte = "30/06/2025";
        Assert.True(bien.CasParticuliersOuverts);
        Assert.Equal(1, bien.NombreCasParticuliers);
    }

    [Fact]
    public void Une_immobilisation_ajoutee_avec_une_date_de_sortie_deplie_la_zone()
    {
        var bien = BienVide(OutilsLmnp.Nouveau());
        var immo = new ImmobilisationSaisie();
        immo.Sortie.Definir("30/06/2025");
        bien.Immobilisations.Add(immo);
        Assert.True(bien.CasParticuliersOuverts);
        Assert.Equal(1, bien.NombreCasParticuliers);
    }

    [Fact]
    public void La_case_comptabilite_super_simplifiee_deplie_la_zone_du_module()
    {
        var m = OutilsLmnp.Nouveau();
        m.ComptabiliteSuperSimplifiee = true;
        Assert.True(m.CasParticuliersOuverts);
        Assert.Equal("Cas particuliers (1 renseigné)", m.EnTeteCasParticuliers);
    }

    [Fact]
    public void L_en_tete_compte_les_valeurs_presentes_au_pluriel()
    {
        var bien = BienVide(OutilsLmnp.Nouveau());
        bien.DateCession.Texte = "15/03/2025";
        bien.ValeurLocative.Texte = "500";
        var immo = bien.AjouterImmobilisation();
        immo.Sortie.Texte = "01/02/2025";
        bien.NonLoueSurExercice = true;
        Assert.Equal(4, bien.NombreCasParticuliers);
        Assert.Equal("Cas particuliers (4 renseignés)", bien.EnTeteCasParticuliers);
        bien.ValeurLocative.Texte = string.Empty;
        Assert.Equal("Cas particuliers (3 renseignés)", bien.EnTeteCasParticuliers);
    }

    [Fact]
    public void L_utilisateur_peut_replier_et_la_zone_reste_repliee_tant_qu_aucune_valeur_n_est_saisie()
    {
        var bien = BienVide(OutilsLmnp.Nouveau());
        bien.ValeurLocative.Texte = "1 000";
        bien.CasParticuliersOuverts = false;
        Assert.False(bien.CasParticuliersOuverts);
        bien.Loyers.Texte = "6 000";
        Assert.False(bien.CasParticuliersOuverts);
        Assert.Equal("Cas particuliers (1 renseigné)", bien.EnTeteCasParticuliers);
        bien.ValeurLocative.Texte = "1 100";
        Assert.True(bien.CasParticuliersOuverts);
    }

    [Fact]
    public void Deplier_ou_replier_ne_signale_aucune_modification_et_ne_recalcule_pas()
    {
        var m = OutilsLmnp.Nouveau();
        var bien = BienVide(m);
        var signaux = 0;
        m.SaisieModifiee += (_, _) => signaux++;
        bien.CasParticuliersOuverts = true;
        bien.CasParticuliersOuverts = false;
        m.CasParticuliersOuverts = true;
        m.CasParticuliersOuverts = false;
        Assert.Equal(0, signaux);
    }

    [Fact]
    public void La_notification_du_changement_d_etat_est_levee()
    {
        var bien = BienVide(OutilsLmnp.Nouveau());
        var noms = new List<string?>();
        bien.PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        bien.ValeurLocative.Texte = "10";
        Assert.Contains("CasParticuliersOuverts", noms);
        Assert.Contains("EnTeteCasParticuliers", noms);
    }

    private const string FichierAvecCasParticuliers =
        "{\"optionFrais\":\"incorporation\",\"comptabiliteSuperSimplifiee\":true,\"biens\":[{\"libelle\":\"A\",\"titulaire\":\"declarant1\",\"dateCession\":\"15/03/2025\"," +
        "\"immobilisations\":[{\"libelle\":\"Murs\",\"nature\":\"construction\",\"valeur\":\"20 000\",\"dureeAnnees\":\"20\",\"miseEnService\":\"01/01/2020\",\"sortie\":\"01/02/2025\"}]}," +
        "{\"libelle\":\"B\",\"titulaire\":\"declarant1\",\"nonLoue\":true},{\"libelle\":\"C\",\"titulaire\":\"declarant1\",\"valeurLocative\":\"500\"},{\"libelle\":\"D\",\"titulaire\":\"declarant1\",\"loyers\":\"1 000\"}]}";

    [Fact]
    public void A_l_ouverture_d_un_fichier_les_zones_se_deplient_pour_les_valeurs_presentes_seulement()
    {
        var m = OutilsLmnp.Nouveau();
        using var doc = JsonDocument.Parse(FichierAvecCasParticuliers);
        m.ChargerSection(doc.RootElement);
        Assert.True(m.CasParticuliersOuverts);
        Assert.True(m.Biens[0].CasParticuliersOuverts);
        Assert.Equal(2, m.Biens[0].NombreCasParticuliers);
        Assert.True(m.Biens[1].CasParticuliersOuverts);
        Assert.True(m.Biens[2].CasParticuliersOuverts);
        Assert.False(m.Biens[3].CasParticuliersOuverts);
    }

    [Fact]
    public void A_l_ouverture_d_un_fichier_sans_cas_particulier_tout_est_replie_meme_apres_un_fichier_qui_en_avait()
    {
        var m = OutilsLmnp.Nouveau();
        using (var avec = JsonDocument.Parse(FichierAvecCasParticuliers))
        {
            m.ChargerSection(avec.RootElement);
        }

        Assert.True(m.CasParticuliersOuverts);
        using var sans = JsonDocument.Parse("{\"optionFrais\":\"incorporation\",\"biens\":[{\"libelle\":\"D\",\"titulaire\":\"declarant1\",\"loyers\":\"1 000\"}]}");
        m.ChargerSection(sans.RootElement);
        Assert.False(m.CasParticuliersOuverts);
        Assert.False(m.Biens[0].CasParticuliersOuverts);
        m.ChargerSection(null);
        Assert.False(m.CasParticuliersOuverts);
    }

    [Fact]
    public void L_etat_replie_ou_deplie_n_est_pas_enregistre_et_le_fichier_est_identique_octet_pour_octet()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "6 000");
        var avant = m.EcrireSection()!.ToJsonString();
        m.Biens[0].CasParticuliersOuverts = true;
        m.CasParticuliersOuverts = true;
        Assert.Equal(avant, m.EcrireSection()!.ToJsonString());
        Assert.DoesNotContain("asParticuliers", avant, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ouvert", avant, StringComparison.OrdinalIgnoreCase);

        using var doc = JsonDocument.Parse(FichierAvecCasParticuliers);
        var n = OutilsLmnp.Nouveau();
        n.ChargerSection(doc.RootElement);
        var ecrit = n.EcrireSection()!.ToJsonString();
        Assert.DoesNotContain("asParticuliers", ecrit, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void La_mention_de_cession_hors_perimetre_est_celle_du_bien_dont_la_date_est_saisie()
    {
        var m = OutilsLmnp.Nouveau();
        var a = m.AjouterBien();
        var b = m.AjouterBien();
        Assert.False(a.ACessionSaisie);
        Assert.Equal(string.Empty, a.MentionCessionHorsPerimetre);
        a.DateCession.Texte = "15/03/2025";
        Assert.True(a.ACessionSaisie);
        Assert.Equal(m.MentionCessionHorsPerimetre, a.MentionCessionHorsPerimetre);
        Assert.False(b.ACessionSaisie);
        Assert.Equal(string.Empty, b.MentionCessionHorsPerimetre);
    }
}
