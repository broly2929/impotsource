using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>J23c (D45), fenêtre d'aide : une seule fenêtre à la fois ; un second appel la ramène au premier plan ; après sa fermeture, un nouvel appel la recrée. Testé avec un faux, sans WPF.</summary>
public class OuvertureAideTests
{
    private sealed class FausseFenetre : IFenetreAide
    {
        public int Affichages { get; private set; }

        public int Activations { get; private set; }

        public event Action? Fermee;

        public void Afficher() => Affichages++;

        public void Activer() => Activations++;

        public void Fermer() => Fermee?.Invoke();
    }

    private static (OuvertureAide Ouverture, List<FausseFenetre> Creees) Nouvelle()
    {
        var creees = new List<FausseFenetre>();
        return (new OuvertureAide(() =>
        {
            var f = new FausseFenetre();
            creees.Add(f);
            return f;
        }), creees);
    }

    [Fact]
    public void Le_premier_appel_cree_et_affiche_la_fenetre()
    {
        var (ouverture, creees) = Nouvelle();
        Assert.False(ouverture.EstOuverte);
        ouverture.Ouvrir();
        Assert.True(ouverture.EstOuverte);
        var f = Assert.Single(creees);
        Assert.Equal(1, f.Affichages);
        Assert.Equal(0, f.Activations);
    }

    [Fact]
    public void Les_appels_suivants_tant_qu_elle_est_ouverte_activent_la_meme_fenetre_sans_en_creer()
    {
        var (ouverture, creees) = Nouvelle();
        ouverture.Ouvrir();
        ouverture.Ouvrir();
        ouverture.Ouvrir();
        var f = Assert.Single(creees);
        Assert.Equal(1, f.Affichages);
        Assert.Equal(2, f.Activations);
    }

    [Fact]
    public void Apres_la_fermeture_un_nouvel_appel_recree_la_fenetre()
    {
        var (ouverture, creees) = Nouvelle();
        ouverture.Ouvrir();
        creees[0].Fermer();
        Assert.False(ouverture.EstOuverte);
        ouverture.Ouvrir();
        Assert.Equal(2, creees.Count);
        Assert.Equal(1, creees[1].Affichages);
        Assert.True(ouverture.EstOuverte);
        ouverture.Ouvrir();
        Assert.Equal(1, creees[1].Activations);
        Assert.Equal(0, creees[0].Activations);
    }

    [Fact]
    public void La_fermeture_tardive_d_une_ancienne_fenetre_ne_ferme_pas_la_nouvelle()
    {
        var (ouverture, creees) = Nouvelle();
        ouverture.Ouvrir();
        creees[0].Fermer();
        ouverture.Ouvrir();
        creees[0].Fermer();
        Assert.True(ouverture.EstOuverte);
        ouverture.Ouvrir();
        Assert.Equal(2, creees.Count);
    }

    [Fact]
    public void Une_fabrique_nulle_est_refusee()
    {
        Assert.Throws<ArgumentNullException>(() => new OuvertureAide(null!));
    }
}
