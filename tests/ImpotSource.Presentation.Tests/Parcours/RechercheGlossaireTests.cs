using System.ComponentModel;
using System.Globalization;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Recherche dans le glossaire (J33, D50) : filtre local sur le terme, le mot simple et l'explication, sans tenir compte de la casse, culture invariante ; texte vide : toutes les entrées ; liste filtrée notifiée.</summary>
public class RechercheGlossaireTests
{
    public static TheoryData<string> Parcours => new() { "IR", "TF", "LMNP" };

    private static ParcoursBase Nouveau(string parcours) => parcours switch
    {
        "IR" => OutilsParcours.Nouveau().Parcours,
        "TF" => OutilsParcoursTf.Nouveau().Parcours,
        _ => OutilsParcoursLmnp.Nouveau().Parcours,
    };

    private static bool Contient(EntreeGlossaire e, string mot) =>
        e.Terme.Contains(mot, StringComparison.OrdinalIgnoreCase) || e.MotSimple.Contains(mot, StringComparison.OrdinalIgnoreCase) || e.Explication.Contains(mot, StringComparison.OrdinalIgnoreCase);

    [Fact]
    public void Le_libelle_de_la_zone_est_rechercher_un_mot()
    {
        Assert.Equal("Rechercher un mot", RechercheGlossaire.LibelleZone);
    }

    [Theory]
    [MemberData(nameof(Parcours))]
    public void Un_seul_objet_de_recherche_par_parcours_texte_vide_au_depart_et_toutes_les_entrees(string parcours)
    {
        var p = Nouveau(parcours);
        Assert.Same(p.RechercheGlossaire, p.RechercheGlossaire);
        Assert.Equal(string.Empty, p.RechercheGlossaire.Texte);
        Assert.Equal(p.Glossaire.Entrees, p.RechercheGlossaire.EntreesFiltrees);
        p.RechercheGlossaire.Texte = "   ";
        Assert.Equal(p.Glossaire.Entrees, p.RechercheGlossaire.EntreesFiltrees);
        p.RechercheGlossaire.Texte = "décote";
        Assert.True(p.RechercheGlossaire.EntreesFiltrees.Count < p.Glossaire.Entrees.Count);
        p.RechercheGlossaire.Texte = string.Empty;
        Assert.Equal(p.Glossaire.Entrees, p.RechercheGlossaire.EntreesFiltrees);
    }

    [Fact]
    public void Le_filtre_retient_exactement_les_entrees_dont_le_terme_le_mot_simple_ou_l_explication_contient_le_mot_dans_l_ordre_du_glossaire()
    {
        var p = OutilsParcours.Nouveau().Parcours;
        foreach (var mot in new[] { "décote", "Pacs", "plafond", "loyers", "remboursé" })
        {
            p.RechercheGlossaire.Texte = mot;
            var attendues = p.Glossaire.Entrees.Where(e => Contient(e, mot)).ToList();
            Assert.NotEmpty(attendues);
            Assert.True(attendues.Count < p.Glossaire.Entrees.Count, mot);
            Assert.Equal(attendues, p.RechercheGlossaire.EntreesFiltrees);
        }
    }

    [Theory]
    [MemberData(nameof(Parcours))]
    public void La_casse_est_ignoree_et_les_espaces_autour_du_mot_aussi(string parcours)
    {
        var p = Nouveau(parcours);
        p.RechercheGlossaire.Texte = "impôt";
        var minuscules = p.RechercheGlossaire.EntreesFiltrees.ToList();
        Assert.NotEmpty(minuscules);
        p.RechercheGlossaire.Texte = "IMPÔT";
        Assert.Equal(minuscules, p.RechercheGlossaire.EntreesFiltrees);
        p.RechercheGlossaire.Texte = "  Impôt ";
        Assert.Equal(minuscules, p.RechercheGlossaire.EntreesFiltrees);
        Assert.True(minuscules.Count < p.Glossaire.Entrees.Count);
    }

    [Fact]
    public void Un_mot_present_seulement_dans_l_explication_retient_l_entree()
    {
        var p = OutilsParcours.Nouveau().Parcours;
        p.RechercheGlossaire.Texte = "déclaration annexe";
        var terme = Assert.Single(p.RechercheGlossaire.EntreesFiltrees, e => e.Terme == "Régime réel des revenus fonciers");
        Assert.DoesNotContain("déclaration annexe", terme.Terme + terme.MotSimple, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(p.RechercheGlossaire.EntreesFiltrees, e => e.Terme == "Décote");
    }

    [Theory]
    [MemberData(nameof(Parcours))]
    public void Un_mot_inconnu_ne_retient_aucune_entree(string parcours)
    {
        var p = Nouveau(parcours);
        p.RechercheGlossaire.Texte = "zzzqqqxxx";
        Assert.Empty(p.RechercheGlossaire.EntreesFiltrees);
    }

    [Fact]
    public void La_recherche_ignore_la_culture_courante()
    {
        var origine = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            var p = OutilsParcours.Nouveau().Parcours;
            p.RechercheGlossaire.Texte = "IMPÔT SUR LE REVENU NET";
            Assert.Contains(p.RechercheGlossaire.EntreesFiltrees, e => e.Terme == "Impôt sur le revenu net");
            Assert.DoesNotContain(p.RechercheGlossaire.EntreesFiltrees, e => e.Terme == "Décote");
            p.RechercheGlossaire.Texte = "PRÉLÈVEMENT";
            Assert.Contains(p.RechercheGlossaire.EntreesFiltrees, e => e.Terme == "Prélèvement à la source");
            Assert.DoesNotContain(p.RechercheGlossaire.EntreesFiltrees, e => e.Terme == "Décote");
        }
        finally
        {
            CultureInfo.CurrentCulture = origine;
        }
    }

    [Theory]
    [MemberData(nameof(Parcours))]
    public void Un_changement_de_texte_notifie_le_texte_et_la_liste_filtree_et_un_texte_identique_ne_notifie_rien(string parcours)
    {
        var p = Nouveau(parcours);
        var recherche = p.RechercheGlossaire;
        var noms = new List<string?>();
        ((INotifyPropertyChanged)recherche).PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        recherche.Texte = "impôt";
        Assert.Contains(nameof(RechercheGlossaire.Texte), noms);
        Assert.Contains(nameof(RechercheGlossaire.EntreesFiltrees), noms);
        Assert.True(recherche.EntreesFiltrees.Count < p.Glossaire.Entrees.Count);
        noms.Clear();
        recherche.Texte = "impôt";
        Assert.Empty(noms);
        recherche.Texte = string.Empty;
        Assert.Equal(p.Glossaire.Entrees.Count, recherche.EntreesFiltrees.Count);
        Assert.Contains(nameof(RechercheGlossaire.EntreesFiltrees), noms);
    }

    [Fact]
    public void Le_texte_nul_est_lu_comme_vide_et_la_recherche_ne_modifie_pas_le_glossaire()
    {
        var p = OutilsParcours.Nouveau().Parcours;
        var avant = p.Glossaire.Entrees.ToList();
        p.RechercheGlossaire.Texte = "décote";
        p.RechercheGlossaire.Texte = null!;
        Assert.Equal(string.Empty, p.RechercheGlossaire.Texte);
        Assert.Equal(avant, p.RechercheGlossaire.EntreesFiltrees);
        Assert.Equal(avant, p.Glossaire.Entrees);
    }
}
