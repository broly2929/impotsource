using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>J23c (D45), onglets groupés : ordre et groupes décrits dans Presentation (le XAML est comparé à cette description par un test d'architecture) ; légende obligatoire / facultatif.</summary>
public class OngletsLmnpTests
{
    [Fact]
    public void Les_groupes_sont_Saisie_Resultats_Aide_dans_cet_ordre()
    {
        Assert.Equal(["Saisie", "Résultats", "Aide"], OngletsLmnp.Groupes.Select(g => g.Nom));
        Assert.Equal(["Logements", "Titulaires", "Reprise de l'année précédente"], OngletsLmnp.Groupes[0].Onglets);
        Assert.Equal(["Résultat", "Cumul des amortissements et 2033-C", "Suivi des différés", "Reprise pour l'année suivante", "Trace", "Mentions"], OngletsLmnp.Groupes[1].Onglets);
        Assert.Equal(["Aide"], OngletsLmnp.Groupes[2].Onglets);
        Assert.True(OngletsLmnp.Groupes[0].AvecRepere);
        Assert.True(OngletsLmnp.Groupes[1].AvecRepere);
        Assert.False(OngletsLmnp.Groupes[2].AvecRepere);
    }

    [Fact]
    public void Aucun_nom_d_onglet_n_est_repete_et_Aide_est_le_dernier()
    {
        var noms = OngletsLmnp.Groupes.SelectMany(g => g.Onglets).ToList();
        Assert.Equal(10, noms.Count);
        Assert.Equal(noms.Count, noms.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal("Aide", noms[^1]);
    }

    [Fact]
    public void L_ordre_complet_avec_reperes_de_groupe_est_celui_de_l_ecran()
    {
        Assert.Equal(
            ["Saisie", "Logements", "Titulaires", "Reprise de l'année précédente", "Résultats", "Résultat", "Cumul des amortissements et 2033-C", "Suivi des différés", "Reprise pour l'année suivante", "Trace", "Mentions", "Aide"],
            OngletsLmnp.EnTetesDansLOrdre());
    }

    [Fact]
    public void La_legende_dit_ce_qu_est_obligatoire_et_facultatif()
    {
        Assert.StartsWith("* obligatoire", OngletsLmnp.LegendeObligatoire, StringComparison.Ordinal);
        Assert.Contains("(facultatif)", OngletsLmnp.LegendeObligatoire, StringComparison.Ordinal);
    }
}
