using ImpotSource.Core;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>J23c (D45), obligatoire / facultatif : « (facultatif) » à la fin du libellé affiché de chaque champ texte facultatif, y compris quand l'obligation change (durée d'un terrain). Libellé et contextes d'erreur inchangés.</summary>
public class ModuleLmnpFacultatifTests
{
    [Fact]
    public void Chaque_champ_facultatif_affiche_facultatif_et_aucun_champ_obligatoire_ne_l_affiche()
    {
        var champs = ModuleLmnpAideChampsTests.TousLesChamps(ModuleLmnpAideChampsTests.Peuple()).ToList();
        Assert.Contains(champs, c => c.Champ.Obligatoire);
        Assert.Contains(champs, c => !c.Champ.Obligatoire);
        foreach (var (contexte, champ) in champs)
        {
            if (champ.Obligatoire)
            {
                Assert.Equal(champ.Libelle, champ.LibelleAffiche);
                Assert.DoesNotContain("facultatif", champ.LibelleAffiche, StringComparison.Ordinal);
            }
            else
            {
                Assert.Equal(champ.Libelle + " (facultatif)", champ.LibelleAffiche);
            }

            Assert.False(string.IsNullOrEmpty(contexte));
        }
    }

    [Fact]
    public void Champs_connus_du_bien_et_de_l_immobilisation()
    {
        var module = OutilsLmnp.Nouveau();
        var bien = module.AjouterBien();
        var immo = bien.AjouterImmobilisation();
        Assert.Equal("Libellé du bien", bien.Libelle.LibelleAffiche);
        Assert.Equal("Loyers (facultatif)", bien.Loyers.LibelleAffiche);
        Assert.Equal("Date d'acquisition (facultatif)", bien.DateAcquisition.LibelleAffiche);
        Assert.Equal("Date de sortie (facultatif)", immo.Sortie.LibelleAffiche);
        Assert.Equal("Date de mise en service", immo.MiseEnService.LibelleAffiche);
        Assert.Equal("Libellé du bien", bien.Libelle.Libelle);
    }

    [Fact]
    public void La_duree_devient_facultative_pour_un_terrain_et_obligatoire_pour_une_construction_avec_notification()
    {
        var immo = OutilsLmnp.Nouveau().AjouterBien().AjouterImmobilisation();
        var notifiees = new List<string?>();
        immo.DureeAnnees.PropertyChanged += (_, e) => notifiees.Add(e.PropertyName);
        Assert.Equal(immo.DureeAnnees.Libelle, immo.DureeAnnees.LibelleAffiche);

        immo.Nature = NatureImmobilisation.Terrain;
        Assert.Equal(immo.DureeAnnees.Libelle + " (facultatif)", immo.DureeAnnees.LibelleAffiche);
        Assert.Contains("LibelleAffiche", notifiees);
        Assert.Contains("Obligatoire", notifiees);

        notifiees.Clear();
        immo.Nature = NatureImmobilisation.Construction;
        Assert.Equal(immo.DureeAnnees.Libelle, immo.DureeAnnees.LibelleAffiche);
        Assert.Contains("LibelleAffiche", notifiees);
    }

    [Fact]
    public void Les_lignes_de_deficits_5GA_a_5GJ_sont_facultatives_et_leur_libelle_est_inchange()
    {
        var module = OutilsLmnp.Nouveau();
        Assert.Equal(10, module.Deficits.Count);
        foreach (var d in module.Deficits)
        {
            Assert.Equal(d.Libelle + " (facultatif)", d.LibelleAffiche);
            Assert.DoesNotContain("facultatif", d.Libelle, StringComparison.Ordinal);
            Assert.Equal(d.Libelle, d.Champs.Single().Contexte);
        }
    }

    [Fact]
    public void Les_contextes_d_erreur_restent_ceux_de_J23b()
    {
        var module = OutilsLmnp.Nouveau();
        var bien = module.AjouterBien();
        bien.AjouterImmobilisation();
        var contextes = bien.Champs.Select(c => c.Contexte).ToList();
        Assert.Contains("Libellé", contextes);
        Assert.Contains("Cumul du comptable", contextes);
        Assert.Contains("Immobilisation 1 — " + ImmobilisationSaisie.LibelleValeur, contextes);
        Assert.DoesNotContain(contextes, c => c.Contains("facultatif", StringComparison.Ordinal));
    }
}
