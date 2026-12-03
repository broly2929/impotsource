using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;
using ImpotSource.Presentation.Tests.Modules;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Saisie du parcours « Taxe foncière » (D50, J31) : une seule saisie partagée avec la vue experte (les questions lisent et écrivent les champs du module), le champ du module reste seul juge de la validité et son
/// message est affiché, les portes « non » demandent confirmation, T1 n'efface jamais rien, ce qui est saisi hors parcours est affiché en lecture seule et jamais effacé par une question.
/// </summary>
public class ParcoursTfSaisieTests
{
    [Fact]
    public void Les_reponses_ecrivent_les_champs_du_module_et_le_module_recalcule()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        p["T2"].Reponse = "4000";
        p["T3a"].Reponse = "4000";
        p["T3b"].Reponse = "25";
        Assert.Equal("4000", m.RevenuNet.Texte);
        Assert.Equal("4000", m.Commune.Base.Texte);
        Assert.Equal("25", m.Commune.Taux.Texte);
        Assert.Equal(EtatCalcul.Calcule, m.EtatCalcul);
        Assert.Equal(1030m, m.Resultat!.Total);
    }

    [Fact]
    public void Une_saisie_faite_dans_la_vue_experte_se_lit_dans_les_reponses_sans_rien_ecrire()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        OutilsTaxeFonciere.Remplir(m);
        m.Epci.Taux.Texte = "5,5";
        Assert.Equal("4000", p["T2"].Reponse);
        Assert.Equal("25", p["T3b"].Reponse);
        Assert.Equal("oui", p["T1"].Reponse);
        Assert.Equal("oui", p["T4"].Reponse);
        Assert.Equal("5,5", p["T4b"].Reponse);
        Assert.Equal(string.Empty, p["T5"].Reponse);
        Assert.Equal("oui", p["T4"].Reponse);
    }

    [Fact]
    public void T1_se_deduit_des_champs_de_l_avis_et_ne_depend_pas_des_cases_de_la_situation()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        Assert.Equal(string.Empty, p["T1"].Reponse);
        m.Situation.Rfr.Texte = "11000";
        Assert.Equal(string.Empty, p["T1"].Reponse);
        m.RevenuNet.Texte = "3500";
        Assert.Equal("oui", p["T1"].Reponse);
    }

    [Fact]
    public void T1_non_n_efface_jamais_rien_et_la_reponse_reste_oui_tant_qu_un_champ_de_l_avis_est_rempli()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        OutilsTaxeFonciere.Remplir(m);
        var avant = OutilsParcoursTf.Textes(m);
        var confirmations = 0;
        p.Confirmation = _ =>
        {
            confirmations++;
            return true;
        };
        p["T1"].Reponse = "non";
        Assert.Equal("oui", p["T1"].Reponse);
        Assert.Equal(0, confirmations);
        Assert.Equal(avant, OutilsParcoursTf.Textes(m));
    }

    [Fact]
    public void T1_non_sans_champ_rempli_est_un_etat_de_session_qui_masque_les_questions_de_l_avis()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        p["T1"].Reponse = "oui";
        Assert.True(p["T2"].Visible);
        p["T1"].Reponse = "non";
        Assert.Equal("non", p["T1"].Reponse);
        Assert.False(p["T2"].Visible);
        Assert.False(p["T3a"].Visible);
        Assert.True(p["S1"].Visible);
        Assert.True(m.EstVide);
    }

    [Fact]
    public void Une_question_masquee_dont_la_case_est_remplie_reste_visible()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        p["T1"].Reponse = "non";
        Assert.False(p["T2"].Visible);
        m.RevenuNet.Texte = "3500";
        Assert.True(p["T2"].Visible);
    }

    [Fact]
    public void Les_questions_de_chaque_porte_apparaissent_quand_la_porte_est_a_oui()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        p["T1"].Reponse = "oui";
        Assert.False(p["T4a"].Visible);
        p["T4"].Reponse = "oui";
        Assert.True(p["T4a"].Visible);
        Assert.False(p["T7"].Visible);
        p["T6"].Reponse = "oui";
        Assert.True(p["T7"].Visible);
        Assert.False(p["T7a"].Visible);
        p["T7"].Reponse = "oui";
        Assert.True(p["T7a"].Visible);
        Assert.False(p["T11a"].Visible);
        p["T11"].Reponse = "oui";
        Assert.True(p["T11a"].Visible);
        Assert.True(p["T11b"].Visible);
        Assert.False(p["T11c"].Visible);
        Assert.False(p["T11d"].Visible);
        p["T8"].Reponse = "oui";
        p["T5"].Reponse = "oui";
        Assert.True(p["T11c"].Visible);
        Assert.True(p["T11d"].Visible);
        Assert.False(p["S5a"].Visible);
        p["S5"].Reponse = "oui";
        Assert.True(p["S5a"].Visible);
    }

    [Fact]
    public void T11b_se_pose_si_un_syndicat_ou_la_taxe_de_la_region_est_a_oui()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        p["T1"].Reponse = "oui";
        p["T11"].Reponse = "oui";
        p["T6"].Reponse = "oui";
        Assert.False(p["T11b"].Visible);
        p["T10"].Reponse = "oui";
        Assert.True(p["T11b"].Visible);
        p["T10"].Reponse = "non";
        Assert.False(p["T11b"].Visible);
    }

    [Fact]
    public void Une_porte_non_demande_confirmation_avec_l_ancienne_et_la_nouvelle_valeur_puis_efface()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        OutilsTaxeFonciere.Remplir(m);
        m.Epci.Base.Texte = "4000";
        m.Epci.Taux.Texte = "5,5";
        IReadOnlyList<ChangementCaseIr>? presentes = null;
        p.Confirmation = changements =>
        {
            presentes = changements;
            return true;
        };
        p["T4"].Reponse = "non";
        Assert.Equal([("epci.base", "4000", string.Empty), ("epci.taux", "5,5", string.Empty)], presentes!.Select(c => (c.Code, c.Ancienne, c.Nouvelle)).ToArray());
        Assert.True(m.Epci.Base.EstVide);
        Assert.True(m.Epci.Taux.EstVide);
        Assert.Equal("non", p["T4"].Reponse);
        Assert.Equal("4000", m.Commune.Base.Texte);
    }

    [Fact]
    public void Une_porte_non_refusee_ou_sans_dialogue_ne_change_rien()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        OutilsTaxeFonciere.Remplir(m);
        m.Epci.Taux.Texte = "5,5";
        m.Epci.Base.Texte = "4000";
        p["T4"].Reponse = "non";
        Assert.Equal("5,5", m.Epci.Taux.Texte);
        Assert.Equal("oui", p["T4"].Reponse);
        p.Confirmation = _ => false;
        p["T4"].Reponse = "non";
        Assert.Equal("5,5", m.Epci.Taux.Texte);
        Assert.Equal("4000", m.Epci.Base.Texte);
        Assert.Equal("oui", p["T4"].Reponse);
    }

    [Fact]
    public void T5_non_efface_aussi_les_cases_de_la_taxe_des_ordures_non_demandees_apres_confirmation_et_les_presente()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        OutilsTaxeFonciere.Remplir(m);
        m.Teom.Taux.Texte = "5,6";
        m.Teom.BaseAvis.Texte = "4000";
        m.Teom.PartIncitative.Texte = "10";
        m.Teom.CinqPremieresAnnees.Coche = true;
        IReadOnlyList<ChangementCaseIr>? presentes = null;
        p.Confirmation = c =>
        {
            presentes = c;
            return true;
        };
        p["T5"].Reponse = "non";
        Assert.Equal(["teom.taux", "teom.base", "teom.part-incitative", "teom.cinq-annees"], presentes!.Select(c => c.Code).ToArray());
        Assert.True(m.Teom.Taux.EstVide);
        Assert.True(m.Teom.BaseAvis.EstVide);
        Assert.True(m.Teom.PartIncitative.EstVide);
        Assert.False(m.Teom.CinqPremieresAnnees.Coche);
        Assert.Equal("non", p["T5"].Reponse);
    }

    [Fact]
    public void Le_maintien_n_est_efface_par_aucune_question_et_s_affiche_en_lecture_seule_avec_la_phrase_du_rapport()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        OutilsTaxeFonciere.Remplir(m);
        Assert.Empty(p.ElementsLectureSeule);
        m.Situation.MaintienOrigine.Valeur = "art1391";
        m.Situation.MaintienAnnee.Texte = "2024";
        var element = Assert.Single(p.ElementsLectureSeule);
        Assert.Equal("Renseigné dans la vue experte : maintien d'une exonération (dispositif d'origine, dernière année).", element.Texte);
        p.Confirmation = _ => true;
        p["T1"].Reponse = "non";
        p["S5"].Reponse = "non";
        foreach (var q in p.Questions.Where(q => q.EstPorte))
        {
            q.Reponse = "non";
        }

        Assert.Equal("art1391", m.Situation.MaintienOrigine.Valeur);
        Assert.Equal("2024", m.Situation.MaintienAnnee.Texte);
        Assert.Single(p.ElementsLectureSeule);
    }

    [Fact]
    public void La_base_lue_de_la_taxe_des_ordures_la_part_incitative_et_les_cinq_premieres_annees_s_affichent_en_lecture_seule()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        OutilsTaxeFonciere.Remplir(m);
        m.Teom.Taux.Texte = "5,6";
        m.Teom.BaseAvis.Texte = "4000";
        m.Teom.PartIncitative.Texte = "10";
        m.Teom.CinqPremieresAnnees.Coche = true;
        Assert.Equal(
            [
                ("teom.base", "4000", "Renseigné dans la vue experte : base de la taxe des ordures ménagères lue sur l'avis : 4000"),
                ("teom.part-incitative", "10", "Renseigné dans la vue experte : part liée à la quantité de déchets (part incitative) : 10"),
                ("teom.cinq-annees", "cochée", "Renseigné dans la vue experte : premières années de mise en œuvre de la part incitative : cochée"),
            ],
            p.ElementsLectureSeule.Select(e => (e.Code, e.Valeur, e.Texte)).ToArray());
        Assert.Equal("5,6", p["T5a"].Reponse);
        m.Teom.BaseAvis.Texte = string.Empty;
        Assert.Equal(2, p.ElementsLectureSeule.Count);
    }

    [Fact]
    public void Le_message_d_erreur_du_champ_du_module_est_affiche_et_le_champ_reste_seul_juge()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        OutilsTaxeFonciere.Remplir(m);
        p["T3b"].Reponse = "28.34";
        Assert.Equal("28.34", m.Commune.Taux.Texte);
        Assert.Equal(m.Commune.Taux.Erreur, p["T3b"].Erreur);
        Assert.Equal("Séparateur décimal : la virgule (exemple : 28,34).", p["T3b"].Erreur);
        Assert.True(p["T3b"].HasErrors);
        p["T3b"].Reponse = "28,34";
        Assert.Null(p["T3b"].Erreur);
        p["S1"].Reponse = "1949";
        Assert.Equal(m.Situation.DateNaissance.Erreur, p["S1"].Erreur);
        Assert.Equal("Date au format jj/mm/aaaa (exemple : 10/05/1949).", p["S1"].Erreur);
        p["S1"].Reponse = "10/05/1949";
        Assert.Null(p["S1"].Erreur);
        Assert.Equal(new DateOnly(1949, 5, 10), m.Situation.DateNaissance.Date);
        p["S5a"].Reponse = "0";
        Assert.Equal(m.Situation.QuotePart.Erreur, p["S5a"].Erreur);
        Assert.NotNull(p["S5a"].Erreur);
        p["S7b"].Reponse = "0,5";
        Assert.Equal(m.Situation.Parts.Erreur, p["S7b"].Erreur);
        Assert.NotNull(p["S7b"].Erreur);
    }

    [Fact]
    public void Les_questions_de_la_situation_ecrivent_les_cases_et_la_liste_du_module()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        p["S2"].Reponse = "oui";
        p["S3"].Reponse = "oui";
        p["S4"].Reponse = "autreLogementHabite";
        p["S5"].Reponse = "oui";
        p["S5a"].Reponse = "50";
        p["S7a"].Reponse = "12000";
        p["S7b"].Reponse = "2,5";
        Assert.True(m.Situation.AspaOuAsi.Coche);
        Assert.True(m.Situation.Aah.Coche);
        Assert.Equal("autreLogementHabite", m.Situation.Occupation.Valeur);
        Assert.Equal("50", m.Situation.QuotePart.Texte);
        Assert.Equal("12000", m.Situation.Rfr.Texte);
        Assert.Equal("2,5", m.Situation.Parts.Texte);
        Assert.Equal("oui", p["S2"].Reponse);
        Assert.Equal("autreLogementHabite", p["S4"].Reponse);
        p["S2"].Reponse = "non";
        Assert.False(m.Situation.AspaOuAsi.Coche);
        Assert.Equal("non", p["S2"].Reponse);
        p["S4"].Reponse = string.Empty;
        Assert.True(m.Situation.Occupation.EstVide);
    }

    [Fact]
    public void S5_non_efface_la_quote_part_apres_confirmation()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        p["S5"].Reponse = "oui";
        p["S5a"].Reponse = "50";
        IReadOnlyList<ChangementCaseIr>? presentes = null;
        p.Confirmation = c =>
        {
            presentes = c;
            return true;
        };
        p["S5"].Reponse = "non";
        Assert.Equal([("situation.quote-part", "50", string.Empty)], presentes!.Select(c => (c.Code, c.Ancienne, c.Nouvelle)).ToArray());
        Assert.True(m.Situation.QuotePart.EstVide);
    }

    [Fact]
    public void Un_chargement_du_module_met_les_reponses_a_jour()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        var autre = OutilsTaxeFonciere.Simple();
        var json = System.Text.Json.JsonSerializer.SerializeToElement(autre.EcrireSection()!);
        var notifications = new List<string>();
        p["T2"].PropertyChanged += (_, e) => notifications.Add(e.PropertyName ?? string.Empty);
        m.ChargerSection(json);
        Assert.Equal("4000", p["T2"].Reponse);
        Assert.Equal("oui", p["T1"].Reponse);
        Assert.Contains("Reponse", notifications);
        m.ChargerSection(null);
        Assert.Equal(string.Empty, p["T2"].Reponse);
    }

    [Fact]
    public void Les_aides_du_module_qui_citent_ages_seuils_ou_taux_ne_sont_pas_reprises()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        var aidesDuModule = m.EntreesAide.Select(e => e.Aide).ToHashSet(StringComparer.Ordinal);
        Assert.All(p.Questions, q => Assert.DoesNotContain(q.Aide, aidesDuModule));
        Assert.All(p.Questions, q => Assert.False(q.Aide.Any(char.IsAsciiDigit) && q.Id is not ("S2" or "S3" or "S4" or "S5a" or "S7b"), q.Id));
    }

    [Fact]
    public void Le_parcours_ne_cree_aucun_champ_de_plus_dans_le_module()
    {
        var (m, _) = OutilsParcoursTf.Nouveau();
        var temoin = OutilsTaxeFonciere.Nouveau();
        Assert.Equal(OutilsParcoursTf.Textes(temoin).Keys, OutilsParcoursTf.Textes(m).Keys);
        Assert.Equal(m.EntreesAide.Count, temoin.EntreesAide.Count);
    }
}
