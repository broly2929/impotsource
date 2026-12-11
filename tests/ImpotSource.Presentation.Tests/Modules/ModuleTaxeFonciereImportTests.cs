using System.Text.Json;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>Briques du module Taxe foncière pour l'import d'un avis (J38, étape 2) : marque « importé, à vérifier » du champ, regroupement des modifications, copie de travail. Aucune valeur réelle.</summary>
public class ModuleTaxeFonciereImportTests
{
    [Fact]
    public void La_marque_se_pose_se_leve_a_la_premiere_modification_et_au_chargement_sans_signaler_de_modification()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        var modifications = 0;
        m.SaisieModifiee += (_, _) => modifications++;
        var champ = m.Commune.Base;
        var notifies = new List<string>();
        champ.PropertyChanged += (_, e) => notifies.Add(e.PropertyName ?? string.Empty);
        Assert.False(champ.AVerifier);
        Assert.Equal(string.Empty, champ.LibelleAVerifier);

        champ.DefinirAVerifier("importé, à vérifier");

        Assert.True(champ.AVerifier);
        Assert.Equal("importé, à vérifier", champ.LibelleAVerifier);
        Assert.Contains(nameof(ChampTaxeFonciere.AVerifier), notifies);
        Assert.Contains(nameof(ChampTaxeFonciere.LibelleAVerifier), notifies);
        Assert.Equal(0, modifications);
        Assert.Equal(string.Empty, champ.Texte);

        champ.Texte = "100";

        Assert.False(champ.AVerifier);
        Assert.Equal(1, modifications);

        champ.DefinirAVerifier("importé, à vérifier");
        champ.Definir("200");

        Assert.False(champ.AVerifier);
        Assert.Equal(1, modifications);
    }

    [Fact]
    public void Verifier_donne_l_erreur_de_la_saisie_sans_rien_ecrire_dans_le_champ()
    {
        var m = OutilsTaxeFonciere.Nouveau();

        Assert.Null(m.Commune.Taux.Verifier("23,45"));
        Assert.Equal("Taux en pourcentage avec au plus quatre décimales (exemple : 28,34).", m.Commune.Taux.Verifier("23,45678"));
        Assert.Equal("Les décimales ne sont pas admises : saisir des euros entiers.", m.Commune.Base.Verifier("12,5"));
        Assert.Null(m.Commune.Base.Verifier("1250"));
        Assert.True(m.Commune.Base.EstVide);
        Assert.True(m.Commune.Taux.EstVide);
        Assert.False(m.Commune.Base.AVerifier);
    }

    [Fact]
    public void Regrouper_les_modifications_ne_recalcule_et_ne_signale_qu_une_fois_a_la_fin_meme_imbriquees()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        var signaux = 0;
        m.SaisieModifiee += (_, _) => signaux++;
        var etats = 0;
        m.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ModuleTaxeFonciere.EtatCalcul))
            {
                etats++;
            }
        };

        using (m.GrouperModifications())
        {
            m.RevenuNet.Texte = "4000";
            using (m.GrouperModifications())
            {
                m.Commune.Base.Texte = "4000";
            }

            m.Commune.Taux.Texte = "25";
            Assert.Equal(0, signaux);
            Assert.Equal(0, etats);
        }

        Assert.Equal(1, signaux);
        Assert.Equal(1, etats);
        Assert.True(m.EstCalcule, m.MessageEtat);
        Assert.Equal(OutilsTaxeFonciere.Simple().Resultat!.Total, m.Resultat!.Total);
    }

    [Fact]
    public void La_copie_de_travail_reproduit_la_saisie_sans_les_marques_et_n_a_aucun_lien_avec_le_module()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.Commune.Base.DefinirAVerifier("importé, à vérifier");
        m.Teom.CinqPremieresAnnees.Coche = true;
        m.Teom.Taux.Texte = "5,6";
        var avant = m.EcrireSection()!.ToJsonString();

        var copie = m.CopieDeTravail();
        copie.Commune.Base.Texte = "3000";
        copie.Gemapi.Taux.Texte = "0,3";

        Assert.NotSame(m, copie);
        Assert.Equal("4000", m.Commune.Base.Texte);
        Assert.True(m.Gemapi.Taux.EstVide);
        Assert.Equal(avant, m.EcrireSection()!.ToJsonString());
        Assert.True(m.Commune.Base.AVerifier);
        Assert.True(copie.Teom.CinqPremieresAnnees.Coche);
        Assert.Equal("5,6", copie.Teom.Taux.Texte);
        Assert.Equal("4000", copie.RevenuNet.Texte);
        Assert.False(copie.Commune.Base.AVerifier);
        Assert.NotNull(m.Resultat);
        var sansChangement = m.CopieDeTravail();
        Assert.Equal(m.Resultat!.Total, sansChangement.Resultat!.Total);
        using var doc = JsonDocument.Parse(sansChangement.EcrireSection()!.ToJsonString());
        Assert.Equal(avant, m.EcrireSection()!.ToJsonString());
        Assert.Equal("4000", doc.RootElement.GetProperty("revenuNet").GetString());
    }
}
