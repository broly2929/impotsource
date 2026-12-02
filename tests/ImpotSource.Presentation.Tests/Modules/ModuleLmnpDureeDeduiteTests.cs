using ImpotSource.Core;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// J23d (D46), « Je n'ai pas la durée » : durée proposée = valeur d'origine ÷ dotation d'une année pleine (méthode a) ou ÷ (second cumul − premier cumul) (méthode b).
/// Logique d'affichage seulement (Presentation, aucun calcul fiscal) : rien n'est enregistré, la durée n'est remplie que par « Utiliser cette durée ». Exemples fictifs.
/// </summary>
public class ModuleLmnpDureeDeduiteTests
{
    private static (ModuleLmnp Module, ImmobilisationSaisie Immo) Cas(string valeur = "100 000")
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "9 000", valeur: valeur, duree: "20");
        return (m, b.Immobilisations[0]);
    }

    [Fact]
    public void Methode_a_valeur_100_000_dotation_2_000_donne_50()
    {
        var (_, i) = Cas();
        i.DeductionDuree.Dotation.Texte = "2 000";
        Assert.Equal(50, i.DeductionDuree.DureeProposee);
        Assert.True(i.DeductionDuree.PeutUtiliser);
        Assert.False(i.DeductionDuree.NonEntiere);
        Assert.Contains("50", i.DeductionDuree.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("composants", i.DeductionDuree.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Methode_b_cumuls_3_000_puis_5_000_donnent_une_dotation_de_2_000_et_50()
    {
        var (_, i) = Cas();
        i.DeductionDuree.CumulPremiereAnnee.Texte = "3 000";
        i.DeductionDuree.CumulAnneeSuivante.Texte = "5 000";
        Assert.Equal(50, i.DeductionDuree.DureeProposee);
        Assert.Contains(Formats.Euros(2000m), i.DeductionDuree.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Duree_non_entiere_affiche_la_valeur_exacte_propose_l_entier_le_plus_proche_et_previent_des_composants()
    {
        var (_, i) = Cas();
        i.DeductionDuree.Dotation.Texte = "2 380";
        var d = i.DeductionDuree;
        Assert.True(d.NonEntiere);
        Assert.Equal(42, d.DureeProposee);
        Assert.Contains("42,02", d.Message, StringComparison.Ordinal);
        Assert.Contains("composants", d.Message, StringComparison.Ordinal);
        Assert.Contains("plan d'amortissement", d.Message, StringComparison.Ordinal);
        Assert.Contains("Cumul des amortissements du comptable au 31/12/2024", d.Message, StringComparison.Ordinal);
        Assert.Contains("ne reproduira pas exactement", d.Message, StringComparison.Ordinal);
        Assert.Contains("42", d.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Arrondi_au_plus_proche_les_demis_s_eloignent_de_zero()
    {
        // 100 000 / 4 000 = 25 ; 100 000 / 3 960 = 25,25 -> 25 ; valeur 5, dotation 2 = 2,5 -> 3 ; valeur 7, dotation 2 = 3,5 -> 4.
        Assert.Equal(25, CalculDureeDeduite.Proposer(100_000m, 3_960m, null, null).DureeEntiere);
        Assert.Equal(3, CalculDureeDeduite.Proposer(5m, 2m, null, null).DureeEntiere);
        Assert.Equal(4, CalculDureeDeduite.Proposer(7m, 2m, null, null).DureeEntiere);
        Assert.Equal(42.02m, CalculDureeDeduite.Proposer(100_000m, 2_380m, null, null).DureeExacte);
    }

    [Theory]
    [InlineData("0", "", "", "dotation")]
    [InlineData("", "5 000", "3 000", "décroissant")]
    [InlineData("", "3 000", "3 000", "égaux")]
    [InlineData("", "3 000", "", "deux")]
    [InlineData("", "", "3 000", "deux")]
    [InlineData("5", "", "", "hors")]
    public void Les_cas_refuses_affichent_un_message_et_ne_proposent_rien(string dotation, string premier, string second, string mot)
    {
        var (_, i) = Cas();
        var d = i.DeductionDuree;
        d.Dotation.Texte = dotation;
        d.CumulPremiereAnnee.Texte = premier;
        d.CumulAnneeSuivante.Texte = second;
        if (mot == "décroissant")
        {
            d.CumulPremiereAnnee.Texte = "5 000";
            d.CumulAnneeSuivante.Texte = "3 000";
        }

        Assert.Null(d.DureeProposee);
        Assert.False(d.PeutUtiliser);
        Assert.False(string.IsNullOrWhiteSpace(d.Message));
        Assert.Contains("Refusé", d.Message, StringComparison.Ordinal);
        Assert.Contains(mot == "hors" ? "borne" : mot == "décroissant" ? "croissants" : mot, d.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Dotation_trop_petite_donne_une_duree_hors_des_bornes_du_champ_Duree()
    {
        var (_, i) = Cas();
        i.DeductionDuree.Dotation.Texte = "5"; // 100 000 / 5 = 20 000 > 9 999
        Assert.Null(i.DeductionDuree.DureeProposee);
        Assert.Contains("1 et 9999", i.DeductionDuree.Message, StringComparison.Ordinal);
        i.DeductionDuree.Dotation.Texte = "99 999"; // 1,0000x -> 1 : accepté
        Assert.Equal(1, i.DeductionDuree.DureeProposee);
    }

    [Fact]
    public void Valeur_absente_nulle_ou_montant_invalide_est_refuse()
    {
        var (_, i) = Cas("");
        i.DeductionDuree.Dotation.Texte = "2 000";
        Assert.Null(i.DeductionDuree.DureeProposee);
        Assert.Contains("valeur d'origine", i.DeductionDuree.Message, StringComparison.OrdinalIgnoreCase);
        i.Valeur.Texte = "0";
        Assert.Null(i.DeductionDuree.DureeProposee);
        i.Valeur.Texte = "100 000";
        Assert.Equal(50, i.DeductionDuree.DureeProposee);
        i.DeductionDuree.Dotation.Texte = "abc";
        Assert.Null(i.DeductionDuree.DureeProposee);
        Assert.Contains("invalide", i.DeductionDuree.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Dotation_et_cumuls_ensemble_sont_refuses_une_seule_methode_a_la_fois()
    {
        var (_, i) = Cas();
        i.DeductionDuree.Dotation.Texte = "2 000";
        i.DeductionDuree.CumulPremiereAnnee.Texte = "3 000";
        i.DeductionDuree.CumulAnneeSuivante.Texte = "5 000";
        Assert.Null(i.DeductionDuree.DureeProposee);
        Assert.Contains("une seule méthode", i.DeductionDuree.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void La_duree_n_est_pas_modifiee_tant_qu_on_n_utilise_pas_la_proposition_puis_le_calcul_est_refait()
    {
        var (m, i) = Cas();
        var avant = m.EcrireSection()!.ToJsonString();
        i.DeductionDuree.Dotation.Texte = "2 380";
        Assert.Equal("20", i.DureeAnnees.Texte);
        Assert.Equal(avant, m.EcrireSection()!.ToJsonString());
        var dotationAvant = m.ResultatsTitulaires.Single().Dotation;

        i.DeductionDuree.Utiliser();
        Assert.Equal("42", i.DureeAnnees.Texte);
        Assert.Equal(42, i.DureeAnnees.Entier);
        Assert.NotEqual(avant, m.EcrireSection()!.ToJsonString());
        Assert.NotEqual(dotationAvant, m.ResultatsTitulaires.Single().Dotation);
    }

    [Fact]
    public void Utiliser_sans_proposition_ne_change_rien()
    {
        var (_, i) = Cas();
        i.DeductionDuree.Dotation.Texte = "0";
        i.DeductionDuree.Utiliser();
        Assert.Equal("20", i.DureeAnnees.Texte);
    }

    [Fact]
    public void Terrain_la_zone_n_est_pas_applicable_et_n_utilise_rien()
    {
        var (_, i) = Cas();
        i.Nature = NatureImmobilisation.Terrain;
        i.DureeAnnees.Texte = string.Empty;
        Assert.False(i.DeductionDuree.Applicable);
        i.DeductionDuree.Dotation.Texte = "2 000";
        Assert.False(i.DeductionDuree.PeutUtiliser);
        i.DeductionDuree.Utiliser();
        Assert.Equal(string.Empty, i.DureeAnnees.Texte);
        i.Nature = NatureImmobilisation.Construction;
        Assert.True(i.DeductionDuree.Applicable);
        Assert.True(i.DeductionDuree.PeutUtiliser);
    }

    [Fact]
    public void La_zone_ne_signale_aucune_modification_et_le_fichier_est_identique_octet_pour_octet()
    {
        var (m, i) = Cas();
        var avant = m.EcrireSection()!.ToJsonString();
        var signaux = 0;
        m.SaisieModifiee += (_, _) => signaux++;
        i.DeductionDuree.Ouverte = true;
        i.DeductionDuree.Dotation.Texte = "2 380";
        i.DeductionDuree.CumulPremiereAnnee.Texte = "1";
        i.DeductionDuree.CumulAnneeSuivante.Texte = "9";
        Assert.Equal(0, signaux);
        var apres = m.EcrireSection()!.ToJsonString();
        Assert.Equal(avant, apres);
        Assert.DoesNotContain("uree", apres.Replace("DureeAnnees", string.Empty, StringComparison.Ordinal).Replace("dureeAnnees", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.False(new ModuleLmnp(OutilsLmnp.Parametres).AjouterBien().AjouterImmobilisation().DeductionDuree.Ouverte);
    }

    [Fact]
    public void Les_champs_de_la_zone_sont_facultatifs_avec_aide_non_vide_et_bouton_d_aide_nomme()
    {
        var d = Cas().Immo.DeductionDuree;
        foreach (var champ in new[] { d.Dotation, d.CumulPremiereAnnee, d.CumulAnneeSuivante })
        {
            Assert.False(champ.Obligatoire);
            Assert.EndsWith("(facultatif)", champ.LibelleAffiche, StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(champ.Aide));
            Assert.Equal("Aide : " + champ.Libelle, champ.NomAide);
        }

        Assert.Equal(AideChampsLmnp.DureeDotationAnneePleine, d.Dotation.Aide);
        Assert.Equal(AideChampsLmnp.DureeCumulPremiereAnnee, d.CumulPremiereAnnee.Aide);
        Assert.Equal(AideChampsLmnp.DureeCumulAnneeSuivante, d.CumulAnneeSuivante.Aide);
        Assert.Contains("Je n'ai pas la durée", AideChampsLmnp.DureeAmortissement, StringComparison.Ordinal);
        Assert.Contains("pratiqu", AideChampsLmnp.DureeCumulPremiereAnnee, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_consignes_permanentes_de_la_zone_disent_les_pieges_des_deux_methodes()
    {
        var c = Cas().Immo.DeductionDuree.Consignes;
        Assert.Contains("presque toujours partielle", c, StringComparison.Ordinal);
        Assert.Contains("prorata", c, StringComparison.Ordinal);
        Assert.Contains("année pleine", c, StringComparison.Ordinal);
        Assert.Contains("dernière", c, StringComparison.Ordinal);
        Assert.Contains("pratiqués", c, StringComparison.Ordinal);
        Assert.Contains("39 C", c, StringComparison.Ordinal);
        Assert.Contains("une seule immobilisation", c, StringComparison.Ordinal);
        Assert.Equal("Je n'ai pas la durée", Cas().Immo.DeductionDuree.Titre);
    }
}
