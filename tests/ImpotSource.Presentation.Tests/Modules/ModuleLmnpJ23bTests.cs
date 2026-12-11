using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// J23b : refus de saisie d'une immobilisation mise en service à partir de la cession du bien (V130), libellé « Valeur d'origine (ou valeur d'inscription à l'actif) » (V131),
/// phrases de la note du bloc Immobilisations (V118, V131). Foyers fictifs.
/// </summary>
public class ModuleLmnpJ23bTests
{
    private const string Message = "La mise en service doit être antérieure à la date de cession du logement (15/03/2025).";

    private static (ModuleLmnp Module, BienSaisie Bien, ImmobilisationSaisie Immo) BienCede(string cession, string miseEnService)
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "10 000", mes: miseEnService);
        b.DateCession.Texte = cession;
        return (m, b, b.Immobilisations[0]);
    }

    [Fact]
    public void V130_une_mise_en_service_le_jour_de_la_cession_est_refusee_sous_le_champ_et_la_saisie_est_incomplete()
    {
        var (m, _, i) = BienCede("15/03/2025", "15/03/2025");
        Assert.Equal(Message, i.MiseEnService.Erreur);
        Assert.True(i.MiseEnService.HasErreur);
        Assert.True(m.EstIncomplet);
        Assert.StartsWith("Saisie incomplète", m.MessageEtat, StringComparison.Ordinal);
        Assert.Empty(m.ResultatsBiens);
        Assert.Contains(m.Erreurs, e => e.Message == Message);
    }

    [Fact]
    public void V130_une_mise_en_service_apres_la_cession_est_refusee()
    {
        var (m, _, i) = BienCede("15/03/2025", "20/03/2025");
        Assert.Equal(Message, i.MiseEnService.Erreur);
        Assert.True(m.EstIncomplet);
    }

    [Fact]
    public void V130_une_mise_en_service_la_veille_de_la_cession_est_acceptee()
    {
        var (m, _, i) = BienCede("15/03/2025", "14/03/2025");
        Assert.Null(i.MiseEnService.Erreur);
        Assert.True(m.EstCalcule);
    }

    [Fact]
    public void V130_la_validation_se_refait_quand_la_date_de_cession_change_s_ajoute_ou_s_efface()
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "10 000", mes: "15/03/2025");
        var i = b.Immobilisations[0];
        Assert.True(m.EstCalcule);
        b.DateCession.Texte = "15/03/2025";
        Assert.Equal(Message, i.MiseEnService.Erreur);
        Assert.True(m.EstIncomplet);
        b.DateCession.Texte = "16/03/2025";
        Assert.Null(i.MiseEnService.Erreur);
        Assert.True(m.EstCalcule);
        b.DateCession.Texte = "10/03/2025";
        Assert.Equal("La mise en service doit être antérieure à la date de cession du logement (10/03/2025).", i.MiseEnService.Erreur);
        b.DateCession.Texte = string.Empty;
        Assert.Null(i.MiseEnService.Erreur);
        Assert.True(m.EstCalcule);
    }

    [Fact]
    public void V130_la_validation_se_refait_quand_la_mise_en_service_change_et_pour_une_immobilisation_ajoutee_apres_la_cession()
    {
        var (m, b, i) = BienCede("15/03/2025", "01/01/2025");
        Assert.True(m.EstCalcule);
        i.MiseEnService.Texte = "15/03/2025";
        Assert.Equal(Message, i.MiseEnService.Erreur);
        i.MiseEnService.Texte = "14/03/2025";
        Assert.Null(i.MiseEnService.Erreur);
        var j = b.AjouterImmobilisation();
        j.MiseEnService.Texte = "01/05/2025";
        Assert.Equal(Message, j.MiseEnService.Erreur);
        Assert.True(m.EstIncomplet);
        b.SupprimerImmobilisation(j);
        Assert.True(b.Immobilisations.All(x => !x.MiseEnService.HasErreur));
    }

    [Fact]
    public void V130_une_date_de_cession_invalide_ou_une_mise_en_service_vide_ne_cree_pas_cette_erreur()
    {
        var (_, b, i) = BienCede("n'importe quoi", "15/03/2025");
        Assert.Null(i.MiseEnService.Erreur);
        b.DateCession.Texte = "15/03/2025";
        i.MiseEnService.Texte = string.Empty;
        Assert.Equal("Champ obligatoire : date de mise en service du logement, point de départ de l'amortissement ; elle peut différer de la date d'achat. Demandez-la à votre comptable.", i.MiseEnService.Erreur);
    }

    [Fact]
    public void V130_le_fichier_est_valide_quel_que_soit_l_ordre_des_proprietes()
    {
        var json = "{\"biens\":[{\"libelle\":\"A\",\"immobilisations\":[{\"libelle\":\"M\",\"nature\":\"mobilier\",\"valeur\":\"100\",\"dureeAnnees\":\"5\",\"miseEnService\":\"15/03/2025\"}]," +
            "\"dateCession\":\"15/03/2025\"}]}";
        var m = OutilsLmnp.Nouveau();
        using var doc = JsonDocument.Parse(json);
        m.ChargerSection(doc.RootElement);
        Assert.Equal(Message, m.Biens[0].Immobilisations[0].MiseEnService.Erreur);
        Assert.True(m.EstIncomplet);
    }

    [Fact]
    public void V131_le_libelle_du_champ_valeur_et_son_contexte_d_erreur_sont_ceux_demandes()
    {
        var m = OutilsLmnp.Nouveau();
        var b = m.AjouterBien();
        var i = b.AjouterImmobilisation();
        Assert.Equal("Valeur d'origine (ou valeur d'inscription à l'actif)", i.Valeur.Libelle);
        Assert.Contains(m.Erreurs, e => e.Contexte.EndsWith("Valeur d'origine (ou valeur d'inscription à l'actif)", StringComparison.Ordinal));
    }

    [Fact]
    public void V118_et_V131_la_note_du_bloc_Immobilisations_porte_les_phrases_verifiees()
    {
        var note = new BienSaisie(2025).NoteImmobilisations;
        Assert.Contains("La valeur d'origine comprend la TVA, sauf la part que vous avez le droit de déduire (BOI-BIC-AMT-10-30-30-10 § 20, 60, 90).", note, StringComparison.Ordinal);
        Assert.Contains("valeur réelle à la date d'inscription à l'actif, ventilée entre terrain et construction à cette date (BOI-BIC-AMT-10-30-30-10 § 480 à 500 ; cas V131)", note, StringComparison.Ordinal);
        Assert.Contains("et non la valeur nette comptable (VNC)", note, StringComparison.Ordinal);
        foreach (var mot in new[] { "devez", "recommand", "conseill", "avantageu", "optimis", "il faut", "nous vous" })
        {
            Assert.DoesNotContain(mot, note, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void V118_le_seuil_de_500_euros_reste_hors_taxes_dans_sa_mention()
    {
        var mention = new ModuleLmnp().MentionFaibleValeur;
        Assert.Contains("500 € hors taxes", mention, StringComparison.Ordinal);
    }
}
