using ImpotSource.Presentation.Modules;
using static ImpotSource.Presentation.Tests.Parcours.OutilsParcoursLmnp;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Compléments du parcours « Location meublée » (J32, passe A), <b>écrits après le code</b> (constats verts dès la première exécution, sans rouge préalable ni mutation) : refus de retrait d'une ligne remplie, notifications des choix filtrés
/// et de la lecture seule, zone « Je n'ai pas la durée ». Foyers fictifs seulement.
/// </summary>
public class ParcoursLmnpComplementsTests
{
    [Fact]
    public void Le_retrait_d_une_ligne_remplie_demande_confirmation_et_un_refus_ne_change_rien()
    {
        var (m, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        p["C6"].Reponse = "oui";
        p.AutresCharges.Ajouter();
        p.AutresCharges.Lignes[0].Questions[2].Reponse = "1400";
        IReadOnlyList<ChangementCaseIr>? vues = null;
        p.Confirmation = c => { vues = c; return false; };
        Assert.False(p.AutresCharges.Retirer(p.AutresCharges.Lignes[0]));
        Assert.Single(b.Charges);
        Assert.Equal("1400", vues!.Single().Ancienne);
        p.Confirmation = null;
        Assert.False(p.AutresCharges.Retirer(p.AutresCharges.Lignes[0]));
        p.Confirmation = _ => true;
        Assert.True(p.AutresCharges.Retirer(p.AutresCharges.Lignes[0]));
        Assert.Empty(b.Charges);
        Assert.Empty(p.AutresCharges.Lignes);
        Assert.Empty(m.Biens.Single().Charges);
    }

    [Fact]
    public void Les_choix_filtres_et_la_lecture_seule_notifient_la_vue()
    {
        var (_, vm, p) = Nouveau(couple: true);
        var options = new List<string?>();
        var lecture = new List<string?>();
        p["A1O"].PropertyChanged += (_, e) => options.Add(e.PropertyName);
        p["M1N"].PropertyChanged += (_, e) => lecture.Add(e.PropertyName);
        p["A1N"].Reponse = "reel";
        Assert.Contains("Options", options);
        vm.Formulaire["5NI"].Texte = "100";
        vm.Formulaire["5NA"].Texte = "200";
        Assert.Contains("EstLectureSeule", lecture);
    }

    [Fact]
    public void La_zone_je_n_ai_pas_la_duree_est_celle_de_l_immobilisation_du_logement_affiche()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        Assert.Null(p.DeductionDureePour("I6"));
        p["I5"].Reponse = "72000";
        p["I7"].Reponse = "30000";
        p["I10"].Reponse = "4000";
        p["I13"].Reponse = "oui";
        p["I13a"].Reponse = "5000";
        Assert.Same(b.Immobilisations.Single(i => i.Libelle.Texte == "Gros œuvre").DeductionDuree, p.DeductionDureePour("I6"));
        Assert.Same(b.Immobilisations.Single(i => i.Libelle.Texte == "Gros œuvre").DeductionDuree, p.DeductionDureePour("I24"));
        Assert.Same(b.Immobilisations.Single(i => i.Libelle.Texte == "Agencements et équipements").DeductionDuree, p.DeductionDureePour("I8"));
        Assert.Same(b.Immobilisations.Single(i => i.Libelle.Texte == "Mobilier").DeductionDuree, p.DeductionDureePour("I11"));
        Assert.Same(b.Immobilisations.Single(i => i.Libelle.Texte == "Travaux").DeductionDuree, p.DeductionDureePour("I13b"));
        Assert.Null(p.DeductionDureePour("B2"));
    }

    [Fact]
    public void Un_logement_sans_nom_ajoute_pour_le_conjoint_garde_son_rang_dans_le_selecteur()
    {
        var (_, _, p) = Nouveau(couple: true);
        p["A1O"].Reponse = "reel";
        p.AjouterLogement();
        p.AjouterLogement();
        Assert.Equal(["Logement sans nom 1", "Logement sans nom 2"], p.Logements.Select(l => l.Libelle).ToArray());
        Assert.Equal(1, p.IndexLogementAffiche);
        p.AfficherLogement(99);
        Assert.Equal(1, p.IndexLogementAffiche);
    }
}
