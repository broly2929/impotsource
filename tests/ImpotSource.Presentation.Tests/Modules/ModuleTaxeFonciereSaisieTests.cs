using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Module Taxe foncière (J26, D48), saisie : module disponible, champs texte validés un à un (fr-FR explicite), lignes « utilisées », champs obligatoires, zones repliables (D45), recalcul à chaque modification.
/// Foyers et communes fictifs.
/// </summary>
public class ModuleTaxeFonciereSaisieTests
{
    [Fact]
    public void Le_module_est_disponible_avec_son_en_tete_et_sa_propre_vue()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.Equal("taxe-fonciere", m.Identifiant);
        Assert.Equal("Taxe foncière", m.Nom);
        Assert.Equal("Taxe foncière 2026", m.EnTete);
        Assert.Equal(EtatModule.Disponible, m.Etat);
        Assert.False(m.EstAVenir);
        Assert.Equal("Disponible", m.EtatAffiche);
        Assert.Equal(string.Empty, m.Mention);
        Assert.Null(m.Icone);
        Assert.Same(m, m.Vue);
    }

    [Fact]
    public void Un_module_vide_est_incomplet_sans_aucune_erreur_de_champ_affichee()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.True(m.EstVide);
        Assert.Equal(ImpotSource.Presentation.EtatCalcul.Incomplet, m.EtatCalcul);
        Assert.StartsWith("Saisie incomplète", m.MessageEtat, StringComparison.Ordinal);
        Assert.Null(m.Resultat);
        Assert.All(m.Champs, c => Assert.Null(c.Erreur));
        Assert.Empty(m.Erreurs);
    }

    [Fact]
    public void Les_champs_obligatoires_vides_sont_signales_des_que_le_module_n_est_plus_vide()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.RevenuNet.Texte = "4000";
        Assert.Null(m.RevenuNet.Erreur);
        Assert.Equal("Champ obligatoire.", m.Commune.Base.Erreur);
        Assert.Equal("Champ obligatoire.", m.Commune.Taux.Erreur);
        Assert.Null(m.Commune.Cotisation.Erreur);
        Assert.Equal(ImpotSource.Presentation.EtatCalcul.Incomplet, m.EtatCalcul);
        Assert.Equal(2, m.Erreurs.Count);
        Assert.Null(m.Resultat);
    }

    [Fact]
    public void Le_revenu_net_est_obligatoire_et_les_champs_facultatifs_portent_la_mention_facultatif()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.True(m.RevenuNet.Obligatoire);
        Assert.DoesNotContain("(facultatif)", m.RevenuNet.LibelleAffiche, StringComparison.Ordinal);
        Assert.True(m.Commune.Base.Obligatoire);
        Assert.True(m.Commune.Taux.Obligatoire);
        Assert.EndsWith(" (facultatif)", m.Commune.Cotisation.LibelleAffiche, StringComparison.Ordinal);
        Assert.EndsWith(" (facultatif)", m.TotalAvis.LibelleAffiche, StringComparison.Ordinal);
        Assert.EndsWith(" (facultatif)", m.Teom.PartIncitative.LibelleAffiche, StringComparison.Ordinal);
        Assert.EndsWith(" (facultatif)", m.Epci.Base.LibelleAffiche, StringComparison.Ordinal);
        Assert.Equal("Aide : " + m.RevenuNet.Libelle, m.RevenuNet.NomAide);
    }

    [Theory]
    [InlineData("-5", "Le signe n'est pas admis")]
    [InlineData("12,5", "décimales ne sont pas admises")]
    [InlineData("12.5", "décimales ne sont pas admises")]
    [InlineData("abc", "Caractères non admis")]
    [InlineData("1 000 000 000", "dépasse le maximum")]
    public void Un_montant_en_euros_entiers_invalide_est_signale_sur_le_champ(string texte, string fragment)
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.RevenuNet.Texte = texte;
        Assert.NotNull(m.RevenuNet.Erreur);
        Assert.Contains(fragment, m.RevenuNet.Erreur, StringComparison.Ordinal);
        Assert.True(m.RevenuNet.HasErreur);
        Assert.Null(m.RevenuNet.Valeur);
    }

    [Theory]
    [InlineData("3500", 3500)]
    [InlineData("3 500", 3500)]
    [InlineData("3 500", 3500)]
    [InlineData("0", 0)]
    public void Un_montant_en_euros_entiers_valide_est_lu(string texte, int attendu)
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.RevenuNet.Texte = texte;
        Assert.Null(m.RevenuNet.Erreur);
        Assert.Equal(attendu, m.RevenuNet.Valeur);
    }

    [Theory]
    [InlineData("28,34", "28.34")]
    [InlineData("5,6", "5.6")]
    [InlineData("0,21", "0.21")]
    [InlineData("100", "100")]
    [InlineData("0", "0")]
    public void Un_taux_en_pourcentage_a_virgule_decimale_est_lu_tel_quel(string texte, string attendu)
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Commune.Taux.Texte = texte;
        Assert.Null(m.Commune.Taux.Erreur);
        Assert.Equal(decimal.Parse(attendu, System.Globalization.CultureInfo.InvariantCulture), m.Commune.Taux.Valeur);
    }

    [Theory]
    [InlineData("28.34", "virgule")]
    [InlineData("-1", "Le signe n'est pas admis")]
    [InlineData("101", "compris entre 0 et 100")]
    [InlineData("1,23456", "au plus quatre décimales")]
    [InlineData("abc", "Caractères non admis")]
    [InlineData("1,2,3", "au plus quatre décimales")]
    public void Un_taux_invalide_est_signale_sur_le_champ(string texte, string fragment)
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.Commune.Taux.Texte = texte;
        Assert.Contains(fragment, m.Commune.Taux.Erreur, StringComparison.Ordinal);
        Assert.Null(m.Commune.Taux.Valeur);
    }

    [Fact]
    public void Une_ligne_autre_que_la_commune_est_utilisee_des_qu_un_champ_est_rempli_et_ses_base_et_taux_deviennent_obligatoires()
    {
        var m = OutilsTaxeFonciere.Simple();
        Assert.False(m.Epci.Utilisee);
        Assert.True(m.Commune.Utilisee);
        m.Epci.Cotisation.Texte = "5";
        Assert.True(m.Epci.Utilisee);
        Assert.True(m.Epci.Base.Obligatoire);
        Assert.True(m.Epci.Taux.Obligatoire);
        Assert.DoesNotContain("(facultatif)", m.Epci.Base.LibelleAffiche, StringComparison.Ordinal);
        Assert.Equal("Champ obligatoire.", m.Epci.Base.Erreur);
        Assert.Equal("Champ obligatoire.", m.Epci.Taux.Erreur);
        Assert.Null(m.Epci.Cotisation.Erreur);
        Assert.Equal(ImpotSource.Presentation.EtatCalcul.Incomplet, m.EtatCalcul);
        m.Epci.Cotisation.Texte = string.Empty;
        Assert.False(m.Epci.Utilisee);
        Assert.False(m.Epci.Base.Obligatoire);
        Assert.Null(m.Epci.Base.Erreur);
        Assert.Equal(ImpotSource.Presentation.EtatCalcul.Calcule, m.EtatCalcul);
    }

    [Fact]
    public void Une_base_vide_n_est_jamais_remplacee_par_le_revenu_net()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.Epci.Taux.Texte = "5";
        Assert.Equal(string.Empty, m.Epci.Base.Texte);
        Assert.Null(m.Epci.Base.Valeur);
        Assert.Null(m.Resultat);
        m.Epci.Base.Texte = "4000";
        Assert.NotNull(m.Resultat);
        Assert.Equal(200m, m.Resultat!.Ligne("tf.cotisation.epci").Recalcul);
    }

    [Fact]
    public void La_TEOM_est_utilisee_par_un_champ_rempli_ou_la_case_cochee_et_son_taux_devient_obligatoire()
    {
        var m = OutilsTaxeFonciere.Simple();
        Assert.False(m.Teom.Utilisee);
        Assert.False(m.Teom.Taux.Obligatoire);
        m.Teom.CinqPremieresAnnees.Coche = true;
        Assert.True(m.Teom.Utilisee);
        Assert.True(m.Teom.Taux.Obligatoire);
        Assert.Equal("Champ obligatoire.", m.Teom.Taux.Erreur);
        Assert.Equal(ImpotSource.Presentation.EtatCalcul.Incomplet, m.EtatCalcul);
        m.Teom.CinqPremieresAnnees.Coche = false;
        m.Teom.PartIncitative.Texte = "10";
        Assert.True(m.Teom.Utilisee);
        Assert.Equal("Champ obligatoire.", m.Teom.Taux.Erreur);
        m.Teom.Taux.Texte = "5";
        Assert.Null(m.Teom.Taux.Erreur);
        Assert.Equal(ImpotSource.Presentation.EtatCalcul.Calcule, m.EtatCalcul);
    }

    [Fact]
    public void La_zone_Cas_particuliers_est_repliee_par_defaut_et_se_deplie_d_elle_meme_sur_une_valeur()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.False(m.CasParticuliersOuverts);
        Assert.Equal("Cas particuliers", m.EnTeteCasParticuliers);
        m.Epci.Taux.Texte = "5";
        Assert.False(m.CasParticuliersOuverts);
        m.Syndicat.Taux.Texte = "1";
        Assert.True(m.CasParticuliersOuverts);
        Assert.Equal("Cas particuliers (1 renseigné)", m.EnTeteCasParticuliers);
        m.Gemapi.Cotisation.Texte = "2";
        Assert.Equal("Cas particuliers (2 renseignés)", m.EnTeteCasParticuliers);
        m.CasParticuliersOuverts = false;
        Assert.False(m.CasParticuliersOuverts);
        Assert.Equal(new[] { "syndicat", "tse", "gemapi", "taxe-idf" }, m.CasParticuliers.Select(l => l.Cle).ToArray());
    }

    [Fact]
    public void La_zone_TEOM_est_repliee_par_defaut_et_se_deplie_d_elle_meme_sur_une_valeur_ou_la_case()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.False(m.TeomOuverte);
        Assert.Equal("TEOM", m.EnTeteTeom);
        m.Teom.CinqPremieresAnnees.Coche = true;
        Assert.True(m.TeomOuverte);
        Assert.Equal("TEOM (1 renseigné)", m.EnTeteTeom);
        m.Teom.Taux.Texte = "5";
        Assert.Equal("TEOM (2 renseignés)", m.EnTeteTeom);
    }

    [Fact]
    public void Chaque_modification_recalcule_et_signale_la_saisie_modifiee()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        var signaux = 0;
        m.SaisieModifiee += (_, _) => signaux++;
        m.RevenuNet.Texte = "4000";
        m.Commune.Base.Texte = "4000";
        m.Commune.Taux.Texte = "25";
        Assert.Equal(3, signaux);
        Assert.Equal(1030m, m.Resultat!.Total);
        m.Commune.Taux.Texte = "30";
        Assert.Equal(4, signaux);
        Assert.Equal(1236m, m.Resultat!.Total);
        m.Teom.CinqPremieresAnnees.Coche = true;
        Assert.Equal(5, signaux);
    }

    [Fact]
    public void Le_texte_saisi_est_garde_tel_quel()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.RevenuNet.Texte = " 3 500 ";
        m.Commune.Taux.Texte = "28,340";
        Assert.Equal(" 3 500 ", m.RevenuNet.Texte);
        Assert.Equal("28,340", m.Commune.Taux.Texte);
        Assert.Equal(28.34m, m.Commune.Taux.Valeur);
    }
}
