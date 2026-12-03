using ImpotSource.Core;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.Lmnp.Parcours;
using ImpotSource.Presentation.Parcours;
using ImpotSource.Presentation.Tests.Modules;
using static ImpotSource.Presentation.Tests.Parcours.OutilsParcoursLmnp;
using static ImpotSource.Presentation.Tests.Parcours.TextesRapportLmnp;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Écriture, lecture et conditions du parcours « Location meublée » (J32, passe A) : régimes, cases de l'IR, logement affiché, charges, achats, cas particuliers, lecture seule. Foyers fictifs seulement.</summary>
public class ParcoursLmnpSaisieTests
{
    // --- Régimes (A1) -----------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Sans_saisie_chaque_colonne_repond_aucun_et_aucune_autre_question_n_est_visible()
    {
        var (_, _, p) = Nouveau(couple: true);
        foreach (var x in new[] { "N", "O", "P" })
        {
            Assert.Equal("aucun", p["A1" + x].Reponse);
            Assert.True(p["A1" + x].Visible);
        }

        Assert.Equal(["A1N", "A1O", "A1P"], p.Questions.Where(q => q.Visible).Select(q => q.Id).ToArray());
    }

    [Fact]
    public void La_question_du_conjoint_n_est_posee_qu_en_couple_lu_dans_la_saisie_de_l_IR()
    {
        var (_, vm, p) = Nouveau();
        Assert.False(p["A1O"].Visible);
        vm.Formulaire["Situation"].Texte = "M";
        Assert.True(p["A1O"].Visible);
        vm.Formulaire["Situation"].Texte = "O";
        Assert.True(p["A1O"].Visible);
        vm.Formulaire["Situation"].Texte = "C";
        Assert.False(p["A1O"].Visible);
    }

    [Fact]
    public void Le_micro_ecrit_les_loyers_dans_les_cases_de_l_impot_et_la_reponse_se_deduit_des_cases()
    {
        var (m, vm, p) = Nouveau();
        p["A1N"].Reponse = "micro";
        Assert.Equal("micro", p["A1N"].Reponse);
        Assert.True(p["M1N"].Visible);
        Assert.True(p["M2N"].Visible);
        Assert.True(p["M3N"].Visible);
        Assert.False(p["M4N"].Visible);
        Assert.False(p["R1N"].Visible);
        Assert.False(p["B1"].Visible);
        p["M1N"].Reponse = "10000";
        p["M2N"].Reponse = "2000";
        p["M3N"].Reponse = "3000";
        Assert.Equal("10000", vm.Formulaire["5NI"].Texte);
        Assert.Equal("2000", vm.Formulaire["5NG"].Texte);
        Assert.Equal("3000", vm.Formulaire["5NH"].Texte);
        Assert.Equal("10000", p["M1N"].Reponse);
        Assert.Empty(m.Biens);
        var neuf = new ParcoursLmnp(m, vm.Formulaire);
        Assert.Equal("micro", neuf["A1N"].Reponse);
    }

    [Fact]
    public void La_porte_cotisations_du_micro_ecrit_5NJ_5NK_5NL_et_efface_apres_confirmation_en_listant_chaque_case()
    {
        var (_, vm, p) = Nouveau();
        p["A1N"].Reponse = "micro";
        Assert.False(p["M4N"].Visible);
        p["A2N"].Reponse = "oui";
        Assert.True(p["M4N"].Visible && p["M5N"].Visible && p["M6N"].Visible);
        p["M4N"].Reponse = "6000";
        p["M5N"].Reponse = "10000";
        p["M6N"].Reponse = "2000";
        Assert.Equal("6000", vm.Formulaire["5NL"].Texte);
        Assert.Equal("10000", vm.Formulaire["5NJ"].Texte);
        Assert.Equal("2000", vm.Formulaire["5NK"].Texte);
        IReadOnlyList<ChangementCaseIr>? vues = null;
        p.Confirmation = c => { vues = c; return true; };
        p["A2N"].Reponse = "non";
        Assert.Equal(["5NJ", "5NK", "5NL"], vues!.Select(c => c.Code).OrderBy(c => c, StringComparer.Ordinal).ToArray());
        Assert.All(vues!, c => Assert.Equal(string.Empty, c.Nouvelle));
        Assert.Equal(string.Empty, vm.Formulaire["5NJ"].Texte + vm.Formulaire["5NK"].Texte + vm.Formulaire["5NL"].Texte);
        Assert.Equal("non", p["A2N"].Reponse);
    }

    [Fact]
    public void Un_refus_de_confirmation_ne_change_rien()
    {
        var (_, vm, p) = Nouveau();
        p["A1N"].Reponse = "micro";
        p["A2N"].Reponse = "oui";
        p["M4N"].Reponse = "6000";
        p.Confirmation = _ => false;
        p["A2N"].Reponse = "non";
        Assert.Equal("6000", vm.Formulaire["5NL"].Texte);
        Assert.Equal("oui", p["A2N"].Reponse);
        p.Confirmation = null;
        p["A2N"].Reponse = "non";
        Assert.Equal("6000", vm.Formulaire["5NL"].Texte);
    }

    [Fact]
    public void Le_reel_deja_calcule_ecrit_5NA_5NY_et_la_porte_ecrit_5NM_et_5WE()
    {
        var (_, vm, p) = Nouveau();
        p["A1N"].Reponse = "reelCalcule";
        Assert.True(p["R1N"].Visible && p["R2N"].Visible);
        Assert.False(p["R3N"].Visible);
        Assert.False(p["M1N"].Visible);
        p["R1N"].Reponse = "10000";
        p["R2N"].Reponse = "3000";
        p["A2Nc"].Reponse = "oui";
        Assert.True(p["R3N"].Visible && p["R4N"].Visible);
        p["R3N"].Reponse = "5000";
        p["R4N"].Reponse = "1000";
        Assert.Equal("10000", vm.Formulaire["5NA"].Texte);
        Assert.Equal("3000", vm.Formulaire["5NY"].Texte);
        Assert.Equal("5000", vm.Formulaire["5NM"].Texte);
        Assert.Equal("1000", vm.Formulaire["5WE"].Texte);
        Assert.Equal("reelCalcule", p["A1N"].Reponse);
    }

    [Theory]
    [InlineData("O", "5OI", "5OA", "5XE")]
    [InlineData("P", "5PI", "5PA", "5YE")]
    public void Les_colonnes_du_conjoint_et_des_personnes_a_charge_ecrivent_leurs_cases(string x, string micro, string calcule, string we)
    {
        var (_, vm, p) = Nouveau(couple: true);
        p["A1" + x].Reponse = "micro";
        p["M1" + x].Reponse = "400";
        Assert.Equal("400", vm.Formulaire[micro].Texte);
        p.Confirmation = _ => true;
        p["A1" + x].Reponse = "reelCalcule";
        Assert.Equal(string.Empty, vm.Formulaire[micro].Texte);
        p["R1" + x].Reponse = "7";
        p["A2" + x + "c"].Reponse = "oui";
        p["R4" + x].Reponse = "9";
        Assert.Equal("7", vm.Formulaire[calcule].Texte);
        Assert.Equal("9", vm.Formulaire[we].Texte);
    }

    [Fact]
    public void Le_changement_de_regime_efface_les_cases_de_l_ancien_regime_apres_confirmation_ancienne_vers_nouvelle()
    {
        var (_, vm, p) = Nouveau();
        p["A1N"].Reponse = "micro";
        p["M1N"].Reponse = "10000";
        IReadOnlyList<ChangementCaseIr>? vues = null;
        p.Confirmation = c => { vues = c; return false; };
        p["A1N"].Reponse = "reelCalcule";
        Assert.Equal("micro", p["A1N"].Reponse);
        Assert.Equal("10000", vm.Formulaire["5NI"].Texte);
        Assert.Equal([new ChangementCaseIr("5NI", vues![0].Libelle, "10000", string.Empty)], vues);
        p.Confirmation = c => { vues = c; return true; };
        p["A1N"].Reponse = "reelCalcule";
        Assert.Equal(string.Empty, vm.Formulaire["5NI"].Texte);
        Assert.Equal("reelCalcule", p["A1N"].Reponse);
        p["R1N"].Reponse = "50";
        p["A1N"].Reponse = "aucun";
        Assert.Equal(string.Empty, vm.Formulaire["5NA"].Texte);
        Assert.Equal("aucun", p["A1N"].Reponse);
    }

    [Fact]
    public void Une_colonne_qui_a_a_la_fois_des_cases_du_micro_et_du_reel_est_sans_reponse_et_en_lecture_seule_jamais_effacee()
    {
        var (_, vm, p) = Nouveau();
        vm.Formulaire["5NI"].Texte = "100";
        vm.Formulaire["5NA"].Texte = "200";
        Assert.Equal(string.Empty, p["A1N"].Reponse);
        Assert.True(p["M1N"].EstLectureSeule);
        Assert.True(p["R1N"].EstLectureSeule);
        p["M1N"].Reponse = "999";
        p["R1N"].Reponse = "888";
        p["A1N"].Reponse = "micro";
        Assert.Equal("100", vm.Formulaire["5NI"].Texte);
        Assert.Equal("200", vm.Formulaire["5NA"].Texte);
        Assert.Equal(string.Empty, p["A1N"].Reponse);
        var lecture = p.ElementsLectureSeule.Select(e => e.Texte).ToArray();
        Assert.Contains(lecture, t => t.Contains("(case 5NI) : 100", StringComparison.Ordinal));
        Assert.Contains(lecture, t => t.Contains("(case 5NA) : 200", StringComparison.Ordinal));
    }

    [Fact]
    public void Les_choix_reel_et_reel_deja_calcule_s_excluent_d_une_colonne_a_l_autre()
    {
        var (_, _, p) = Nouveau(couple: true);
        p["A1N"].Reponse = "reel";
        Assert.DoesNotContain(p["A1O"].Options, o => o.Valeur == "reelCalcule");
        Assert.Contains(p["A1O"].Options, o => o.Valeur == "reel");
        Assert.DoesNotContain(p["A1P"].Options, o => o.Valeur == "reelCalcule");
        Assert.Contains(p["A1N"].Options, o => o.Valeur == "reelCalcule");
        p["A1N"].Reponse = "aucun";
        p["A1O"].Reponse = "reelCalcule";
        Assert.DoesNotContain(p["A1N"].Options, o => o.Valeur == "reel");
        Assert.DoesNotContain(p["A1P"].Options, o => o.Valeur == "reel");
        Assert.Contains(p["A1N"].Options, o => o.Valeur == "micro");
    }

    [Fact]
    public void Le_regime_reel_sans_logement_affiche_le_message_et_aucune_question_de_logement()
    {
        var (m, _, p) = Nouveau();
        Assert.Equal(string.Empty, p.MessageSansLogement);
        p["A1N"].Reponse = "reel";
        Assert.Equal(Divers["sel.sans"], p.MessageSansLogement);
        Assert.False(p["B1"].Visible);
        Assert.True(p["A3N"].Visible);
        Assert.True(p["A5N"].Visible);
        var bien = p.AjouterLogement();
        Assert.Same(bien, p.LogementAffiche);
        Assert.Equal(TitulaireLmnp.Declarant1, bien!.Titulaire);
        Assert.Equal(string.Empty, p.MessageSansLogement);
        Assert.True(p["B1"].Visible && p["B2"].Visible && p["C1"].Visible && p["A4"].Visible && p["I1"].Visible);
        Assert.Single(m.Biens);
    }

    [Fact]
    public void Un_logement_ajoute_est_au_nom_de_la_premiere_colonne_au_reel()
    {
        var (_, _, p) = Nouveau(couple: true);
        p["A1O"].Reponse = "reel";
        var bien = p.AjouterLogement();
        Assert.Equal(TitulaireLmnp.Declarant2, bien!.Titulaire);
        Assert.Equal("reel", p["A1O"].Reponse);
    }

    [Fact]
    public void Un_logement_existant_au_nom_d_une_colonne_fait_repondre_reel_et_le_regime_ne_peut_pas_etre_change_sans_supprimer_le_logement()
    {
        var (m, _, p) = Nouveau();
        OutilsLmnp.Bien(m, "1000");
        var neuf = new ParcoursLmnp(m, new MainViewModel(Outils.Parametres).Formulaire);
        Assert.Equal("reel", neuf["A1N"].Reponse);
        neuf.Confirmation = _ => true;
        neuf["A1N"].Reponse = "micro";
        Assert.Equal("reel", neuf["A1N"].Reponse);
        Assert.Single(m.Biens);
        Assert.NotNull(p);
    }

    [Fact]
    public void La_case_cotisations_du_reel_est_le_choix_du_titulaire_dans_le_module()
    {
        var (m, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        Assert.NotEqual("oui", p["A3N"].Reponse);
        p["A3N"].Reponse = "oui";
        Assert.True(m.Titulaires[0].RecettesSoumisesCotisations);
        Assert.Equal("oui", p["A3N"].Reponse);
        p["A3N"].Reponse = "non";
        Assert.False(m.Titulaires[0].RecettesSoumisesCotisations);
        Assert.Equal("non", p["A3N"].Reponse);
    }

    // --- Logement affiché ------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Le_selecteur_liste_les_logements_avec_un_libelle_de_repli_et_change_le_logement_affiche()
    {
        var (m, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var a = p.AjouterLogement()!;
        Assert.Equal("Logement sans nom 1", p.Logements[0].Libelle);
        p["B1"].Reponse = "Studio";
        p["B2"].Reponse = "6000";
        var b = p.AjouterLogement()!;
        Assert.Same(b, p.LogementAffiche);
        Assert.Equal(1, p.IndexLogementAffiche);
        Assert.Equal(string.Empty, p["B1"].Reponse);
        p["B1"].Reponse = "Garage";
        p["B2"].Reponse = "1200";
        Assert.Equal(["Studio", "Garage"], p.Logements.Select(l => l.Libelle).ToArray());
        p.AfficherLogement(0);
        Assert.Same(a, p.LogementAffiche);
        Assert.Equal("Studio", p["B1"].Reponse);
        Assert.Equal("6000", p["B2"].Reponse);
        Assert.Equal("6000", a.Loyers.Texte);
        Assert.Equal("1200", b.Loyers.Texte);
        Assert.Equal(2, m.Biens.Count);
    }

    [Fact]
    public void La_suppression_du_logement_affiche_demande_confirmation_avec_le_texte_du_rapport()
    {
        var (m, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        Logement(p, "Studio");
        string? message = null;
        p.ConfirmationSuppression = t => { message = t; return false; };
        Assert.False(p.SupprimerLogementAffiche());
        Assert.Equal(Divers["sel.confirmation"].Replace("{libellé}", "Studio", StringComparison.Ordinal), message);
        Assert.Single(m.Biens);
        p.ConfirmationSuppression = null;
        Assert.False(p.SupprimerLogementAffiche());
        p.ConfirmationSuppression = _ => true;
        Assert.True(p.SupprimerLogementAffiche());
        Assert.Empty(m.Biens);
        Assert.Null(p.LogementAffiche);
        Assert.Equal(Divers["sel.sans"], p.MessageSansLogement);
    }

    [Fact]
    public void Les_questions_de_logement_ecrivent_les_champs_du_bien_affiche()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        p["B2"].Reponse = "6000";
        p["B3"].Reponse = "Declarant2";
        p["B4"].Reponse = "01/03/2025";
        p["B5"].Reponse = "30/11/2025";
        Assert.Equal("Studio", b.Libelle.Texte);
        Assert.Equal("6000", b.Loyers.Texte);
        Assert.Equal(TitulaireLmnp.Declarant2, b.Titulaire);
        Assert.Equal("01/03/2025", b.DebutLocation.Texte);
        Assert.Equal("30/11/2025", b.FinLocation.Texte);
        p["B4"].Reponse = "31/02/2025";
        Assert.NotNull(p["B4"].Erreur);
        Assert.Equal("31/02/2025", p["B4"].Reponse);
    }

    // --- Charges ------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_cinq_charges_nommees_creent_la_charge_avec_son_libelle_et_sa_nature()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        p["C1"].Reponse = "1100";
        p["C2"].Reponse = "900";
        p["C3"].Reponse = "800";
        p["C4"].Reponse = "120";
        p["C5"].Reponse = "50";
        Assert.Equal(
            [("Intérêts d'emprunt", NatureChargeLmnp.ChargesFinancieres, "1100"), ("Taxe foncière", NatureChargeLmnp.ImpotsTaxes, "900"), ("Charges de copropriété", NatureChargeLmnp.AutresChargesExternes, "800"),
             ("Assurance propriétaire non occupant", NatureChargeLmnp.AutresChargesExternes, "120"), ("Entretien et réparations", NatureChargeLmnp.AutresChargesExternes, "50")],
            b.Charges.Select(c => (c.Libelle.Texte, c.Nature, c.Montant.Texte)).ToArray());
        p["C1"].Reponse = "1200";
        Assert.Equal(5, b.Charges.Count);
        Assert.Equal("1200", p["C1"].Reponse);
    }

    [Fact]
    public void Une_reponse_vide_a_une_charge_nommee_la_supprime_apres_confirmation()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        p["C2"].Reponse = "900";
        IReadOnlyList<ChangementCaseIr>? vues = null;
        p.Confirmation = c => { vues = c; return false; };
        p["C2"].Reponse = string.Empty;
        Assert.Single(b.Charges);
        Assert.Equal("900", p["C2"].Reponse);
        Assert.Equal("900", vues![0].Ancienne);
        Assert.Equal(string.Empty, vues[0].Nouvelle);
        p.Confirmation = _ => true;
        p["C2"].Reponse = string.Empty;
        Assert.Empty(b.Charges);
    }

    [Fact]
    public void Une_charge_chargee_d_un_fichier_au_libelle_et_a_la_nature_exacts_est_montree_par_la_question_nommee_les_autres_en_autres_charges()
    {
        var (m, vm, _) = Nouveau();
        var b = m.AjouterBien();
        b.Libelle.Texte = "Studio";
        var c1 = b.AjouterCharge();
        c1.Libelle.Texte = "Taxe foncière";
        c1.Nature = NatureChargeLmnp.ImpotsTaxes;
        c1.Montant.Texte = "700";
        var c2 = b.AjouterCharge();
        c2.Libelle.Texte = "Taxe foncière";
        c2.Nature = NatureChargeLmnp.AutresChargesExternes;
        c2.Montant.Texte = "5";
        var c3 = b.AjouterCharge();
        c3.Libelle.Texte = "Taxe foncière";
        c3.Nature = NatureChargeLmnp.ImpotsTaxes;
        c3.Montant.Texte = "6";
        var p = new ParcoursLmnp(m, vm.Formulaire);
        Assert.Same(b, p.LogementAffiche);
        Assert.Equal("700", p["C2"].Reponse);
        Assert.Equal("oui", p["C6"].Reponse);
        Assert.Equal(["5", "6"], p.AutresCharges.Lignes.Select(l => l.Questions[2].Reponse).ToArray());
    }

    [Fact]
    public void La_porte_autres_charges_ajoute_et_retire_des_lignes_et_efface_apres_confirmation()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        Assert.NotEqual("oui", p["C6"].Reponse);
        p["C6"].Reponse = "oui";
        Assert.True(p.AutresCharges.Ajouter());
        var l = p.AutresCharges.Lignes[0];
        l.Questions[0].Reponse = "Frais de dossier";
        l.Questions[1].Reponse = "ChargesFinancieres";
        l.Questions[2].Reponse = "1400";
        Assert.Equal(("Frais de dossier", NatureChargeLmnp.ChargesFinancieres, "1400"), (b.Charges[0].Libelle.Texte, b.Charges[0].Nature, b.Charges[0].Montant.Texte));
        p.AutresCharges.Ajouter();
        Assert.Equal(2, p.AutresCharges.Lignes.Count);
        Assert.Equal(AutresChargesParDefaut, p.AutresCharges.Lignes[1].Questions[1].Reponse);
        Assert.True(p.AutresCharges.Retirer(p.AutresCharges.Lignes[1]));
        Assert.Single(p.AutresCharges.Lignes);
        IReadOnlyList<ChangementCaseIr>? vues = null;
        p.Confirmation = c => { vues = c; return false; };
        p["C6"].Reponse = "non";
        Assert.Single(b.Charges);
        Assert.Equal("oui", p["C6"].Reponse);
        Assert.Contains(vues!, c => c.Ancienne == "1400");
        p.Confirmation = _ => true;
        p["C6"].Reponse = "non";
        Assert.Empty(b.Charges);
        Assert.Empty(p.AutresCharges.Lignes);
    }

    private const string AutresChargesParDefaut = "AutresChargesExternes";

    // --- Option des frais, bilan, achats ----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void L_option_des_frais_ecrit_l_option_du_module_pour_tous_les_logements()
    {
        var (m, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        Logement(p, "Studio");
        Assert.Equal("Incorporation", p["A4"].Reponse);
        p["A4"].Reponse = "Charge";
        Assert.Equal(OptionFraisAcquisition.Charge, m.OptionFrais);
        Assert.Equal("Charge", p["A4"].Reponse);
    }

    [Fact]
    public void Le_bilan_est_non_par_defaut_et_choisit_la_branche_sans_rien_effacer()
    {
        var (m, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        Assert.Equal("non", p["I1"].Reponse);
        Assert.All(new[] { "I2", "I3", "I4", "I5", "I6", "I7", "I8", "I9", "I10", "I11", "I12", "I13" }, id => Assert.True(p[id].Visible, id));
        Assert.All(new[] { "I20", "I21", "I22", "I23", "I24", "I25" }, id => Assert.False(p[id].Visible, id));
        p["I4"].Reponse = "18000";
        p["I1"].Reponse = "oui";
        Assert.All(new[] { "I20", "I21", "I22", "I23", "I24", "I25" }, id => Assert.True(p[id].Visible, id));
        Assert.All(new[] { "I2", "I3", "I5", "I6", "I9", "I13" }, id => Assert.False(p[id].Visible, id));
        Assert.True(p["I4"].Visible);
        Assert.Equal("18000", p["I20"].Reponse);
        Assert.False(p["I7"].Visible || p["I10"].Visible);
        p["I25"].Reponse = "oui";
        Assert.All(new[] { "I7", "I8", "I10", "I11", "I12" }, id => Assert.True(p[id].Visible, id));
        p["I22"].Reponse = "3000";
        Assert.Equal("3000", b.CumulComptable.Texte);
        p["I1"].Reponse = "non";
        Assert.Equal("oui", p["I1"].Reponse);
        Assert.Equal("3000", b.CumulComptable.Texte);
        Assert.Single(m.Biens);
    }

    [Fact]
    public void Les_achats_creent_les_immobilisations_avec_les_libelles_et_les_natures_du_rapport()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        p["I2"].Reponse = "03/02/2025";
        p["I3"].Reponse = "9000";
        p["I4"].Reponse = "18000";
        p["I5"].Reponse = "72000";
        p["I6"].Reponse = "50";
        p["I7"].Reponse = "30000";
        p["I8"].Reponse = "20";
        p["I9"].Reponse = "01/03/2025";
        p["I10"].Reponse = "4000";
        p["I11"].Reponse = "10";
        p["I12"].Reponse = "01/03/2025";
        Assert.Equal("03/02/2025", b.DateAcquisition.Texte);
        Assert.Equal("9000", b.FraisAcquisition.Texte);
        Assert.Equal(
            [("Terrain", NatureImmobilisation.Terrain, "18000", string.Empty, "01/03/2025"), ("Gros œuvre", NatureImmobilisation.Construction, "72000", "50", "01/03/2025"),
             ("Agencements et équipements", NatureImmobilisation.AgencementsTravaux, "30000", "20", "01/03/2025"), ("Mobilier", NatureImmobilisation.Mobilier, "4000", "10", "01/03/2025")],
            b.Immobilisations.Select(i => (i.Libelle.Texte, i.Nature, i.Valeur.Texte, i.DureeAnnees.Texte, i.MiseEnService.Texte)).ToArray());
        Assert.Equal("01/03/2025", p["I9"].Reponse);
        Assert.False(p["I9"].EstLectureSeule);
    }

    [Fact]
    public void La_date_de_mise_en_service_saisie_avant_les_achats_est_recopiee_dans_les_immobilisations_creees_ensuite()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        p["I9"].Reponse = "01/03/2025";
        Assert.Empty(b.Immobilisations);
        p["I4"].Reponse = "18000";
        p["I5"].Reponse = "72000";
        Assert.All(b.Immobilisations, i => Assert.Equal("01/03/2025", i.MiseEnService.Texte));
    }

    [Fact]
    public void Des_dates_de_mise_en_service_differentes_mettent_la_question_en_lecture_seule_sans_rien_effacer()
    {
        var (m, vm, _) = Nouveau();
        var b = m.AjouterBien();
        b.Libelle.Texte = "Studio";
        var t = b.AjouterImmobilisation();
        t.Nature = NatureImmobilisation.Terrain;
        t.Libelle.Texte = "Terrain";
        t.Valeur.Texte = "100";
        t.MiseEnService.Texte = "01/01/2020";
        var c = b.AjouterImmobilisation();
        c.Nature = NatureImmobilisation.Construction;
        c.Libelle.Texte = "Murs";
        c.Valeur.Texte = "200";
        c.DureeAnnees.Texte = "50";
        c.MiseEnService.Texte = "01/06/2021";
        var p = new ParcoursLmnp(m, vm.Formulaire);
        Assert.True(p["I9"].EstLectureSeule);
        Assert.True(p["I23"].EstLectureSeule);
        p["I9"].Reponse = "01/01/2030";
        Assert.Equal("01/01/2020", t.MiseEnService.Texte);
        Assert.Equal("01/06/2021", c.MiseEnService.Texte);
        var lecture = p.ElementsLectureSeule.Select(e => e.Texte).ToArray();
        Assert.Contains("Renseigné dans la vue experte : logement « Studio », date de mise en service du terrain : 01/01/2020.", lecture);
        Assert.Contains("Renseigné dans la vue experte : logement « Studio », date de mise en service de la construction : 01/06/2021.", lecture);
    }

    [Fact]
    public void La_porte_travaux_cree_la_seconde_immobilisation_d_agencements_et_l_efface_apres_confirmation()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        p["I7"].Reponse = "30000";
        p["I13"].Reponse = "oui";
        Assert.True(p["I13a"].Visible && p["I13b"].Visible && p["I13c"].Visible);
        p["I13a"].Reponse = "5000";
        p["I13b"].Reponse = "10";
        p["I13c"].Reponse = "01/07/2025";
        Assert.Equal(2, b.Immobilisations.Count);
        Assert.Equal(("Travaux", NatureImmobilisation.AgencementsTravaux, "5000", "10", "01/07/2025"), (b.Immobilisations[1].Libelle.Texte, b.Immobilisations[1].Nature, b.Immobilisations[1].Valeur.Texte, b.Immobilisations[1].DureeAnnees.Texte, b.Immobilisations[1].MiseEnService.Texte));
        Assert.Equal("30000", p["I7"].Reponse);
        IReadOnlyList<ChangementCaseIr>? vues = null;
        p.Confirmation = c => { vues = c; return true; };
        p["I13"].Reponse = "non";
        Assert.Single(b.Immobilisations);
        Assert.Contains(vues!, c => c.Ancienne == "5000");
    }

    [Fact]
    public void Les_immobilisations_au_dela_de_la_premiere_de_chaque_nature_sont_en_lecture_seule_et_jamais_effacees()
    {
        var (m, vm, _) = Nouveau();
        var b = m.AjouterBien();
        b.Libelle.Texte = "Studio";
        foreach (var libelle in new[] { "Murs", "Annexe" })
        {
            var c = b.AjouterImmobilisation();
            c.Nature = NatureImmobilisation.Construction;
            c.Libelle.Texte = libelle;
            c.Valeur.Texte = "200";
            c.DureeAnnees.Texte = "50";
            c.MiseEnService.Texte = "01/01/2020";
            c.Sortie.Texte = libelle == "Annexe" ? "01/02/2025" : string.Empty;
        }

        var p = new ParcoursLmnp(m, vm.Formulaire);
        var lecture = p.ElementsLectureSeule.Select(e => e.Texte).ToArray();
        Assert.Contains("Renseigné dans la vue experte : logement « Studio », immobilisation supplémentaire « Annexe » : 200, durée 50 ans, mise en service le 01/01/2020.", lecture);
        Assert.Contains(lecture, t => t.Contains("date de sortie", StringComparison.Ordinal) && t.EndsWith(": 01/02/2025.", StringComparison.Ordinal));
        p["I5"].Reponse = string.Empty;
        Assert.Equal(2, b.Immobilisations.Count);
    }

    // --- Frais de l'activité, cas particuliers -----------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_frais_de_l_activite_ecrivent_les_charges_non_afferentes_du_titulaire()
    {
        var (m, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        Assert.True(p["A5N"].Visible);
        Assert.False(p["A5Na"].Visible);
        p["A5N"].Reponse = "oui";
        Assert.True(p["A5Na"].Visible);
        p["A5Na"].Reponse = "300";
        Assert.Equal(("Comptabilité", NatureChargeLmnp.AutresChargesExternes, "300"), (m.Titulaires[0].ChargesNonAfferentes[0].Libelle.Texte, m.Titulaires[0].ChargesNonAfferentes[0].Nature, m.Titulaires[0].ChargesNonAfferentes[0].Montant.Texte));
        var g = p.FraisActivite("N");
        g.Ajouter();
        g.Lignes[0].Questions[0].Reponse = "Domiciliation";
        g.Lignes[0].Questions[2].Reponse = "80";
        Assert.Equal(2, m.Titulaires[0].ChargesNonAfferentes.Count);
        Assert.Equal("300", p["A5Na"].Reponse);
        p.Confirmation = _ => true;
        p["A5N"].Reponse = "non";
        Assert.Empty(m.Titulaires[0].ChargesNonAfferentes);
    }

    [Fact]
    public void Les_cas_particuliers_sont_proposes_seulement_avec_un_regime_et_P0_se_deduit_sans_rien_effacer()
    {
        var (m, vm, p) = Nouveau();
        Assert.False(p["P0"].Visible);
        p["A1N"].Reponse = "micro";
        Assert.True(p["P0"].Visible);
        Assert.NotEqual("oui", p["P0"].Reponse);
        Assert.False(p["P3"].Visible);
        p["P0"].Reponse = "oui";
        Assert.True(p["P3"].Visible);
        Assert.False(p["P3a"].Visible);
        p["P3"].Reponse = "oui";
        Assert.True(p["P3a"].Visible && p["P3j"].Visible);
        p["P3a"].Reponse = "2000";
        Assert.Equal("2000", vm.Formulaire["5GA"].Texte);
        Assert.Empty(m.Biens);
        p["P0"].Reponse = "non";
        Assert.Equal("oui", p["P0"].Reponse);
        Assert.Equal("2000", vm.Formulaire["5GA"].Texte);
    }

    [Fact]
    public void Les_deficits_vont_dans_le_module_des_qu_il_a_un_logement_sinon_dans_les_cases_de_l_impot_et_l_etat_est_lu_au_meme_endroit()
    {
        var (m, vm, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        p["P0"].Reponse = "oui";
        p["P3"].Reponse = "oui";
        p["P3e"].Reponse = "1000";
        Assert.Equal("1000", vm.Formulaire["5GE"].Texte);
        Assert.Equal(string.Empty, m.Deficits[4].Montant.Texte);
        var b = Logement(p, "Studio");
        p["P3f"].Reponse = "2000";
        Assert.Equal("2000", m.Deficits[5].Montant.Texte);
        Assert.Equal(string.Empty, vm.Formulaire["5GF"].Texte);
        Assert.Equal("2000", p["P3f"].Reponse);
        Assert.NotNull(b);
    }

    [Fact]
    public void La_vente_et_les_amortissements_mis_de_cote_ecrivent_la_date_de_cession_et_les_differes_du_logement_affiche()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        Assert.False(p["P1"].Visible);
        p["P0"].Reponse = "oui";
        Assert.True(p["P1"].Visible && p["P2"].Visible);
        Assert.False(p["P1a"].Visible);
        p["P1"].Reponse = "oui";
        p["P1a"].Reponse = "30/09/2025";
        Assert.Equal("30/09/2025", b.DateCession.Texte);
        p["P2"].Reponse = "oui";
        Assert.True(p.Differes.Ajouter());
        p.Differes.Lignes[0].Questions[0].Reponse = "2023";
        p.Differes.Lignes[0].Questions[1].Reponse = "1000";
        Assert.Equal(("2023", "1000"), (b.Differes[0].AnneeOrigine.Texte, b.Differes[0].Montant.Texte));
        var a = p.AjouterLogement()!;
        Assert.Empty(p.Differes.Lignes);
        Assert.NotEqual("oui", p["P1"].Reponse);
        p.AfficherLogement(0);
        Assert.Single(p.Differes.Lignes);
        Assert.NotSame(a, b);
        IReadOnlyList<ChangementCaseIr>? vues = null;
        p.Confirmation = c => { vues = c; return true; };
        p["P1"].Reponse = "non";
        Assert.Equal(string.Empty, b.DateCession.Texte);
        Assert.Contains(vues!, c => c.Ancienne == "30/09/2025");
        p["P2"].Reponse = "non";
        Assert.Empty(b.Differes);
    }

    // --- Lecture seule du module et de l'IR ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_saisies_de_la_vue_experte_non_demandees_sont_en_lecture_seule_et_jamais_effacees()
    {
        var (m, vm, p) = Nouveau();
        var b = m.AjouterBien();
        b.Libelle.Texte = "Studio";
        b.NonLoueSurExercice = true;
        b.ValeurLocative.Texte = "1000";
        m.ComptabiliteSuperSimplifiee = true;
        vm.Formulaire["5EY"].Texte = "50";
        var lecture = p.ElementsLectureSeule.Select(e => e.Texte).ToArray();
        Assert.Contains("Renseigné dans la vue experte : logement « Studio », loué aucun jour de l'année : cochée.", lecture);
        Assert.Contains("Renseigné dans la vue experte : logement « Studio », valeur des périodes où vous occupez vous-même le logement (occupation privée) : 1000.", lecture);
        Assert.Contains("Renseigné dans la vue experte : comptabilité super simplifiée : cochée.", lecture);
        Assert.Contains(lecture, t => t.Contains("(case 5EY) : 50", StringComparison.Ordinal));
        p["A1N"].Reponse = "reel";
        p["B2"].Reponse = "100";
        Assert.True(b.NonLoueSurExercice);
        Assert.Equal("1000", b.ValeurLocative.Texte);
        Assert.True(m.ComptabiliteSuperSimplifiee);
        Assert.Equal("50", vm.Formulaire["5EY"].Texte);
    }

    [Fact]
    public void Une_modification_faite_dans_la_vue_experte_est_relue_par_les_questions()
    {
        var (m, vm, p) = Nouveau();
        var b = m.AjouterBien();
        b.Loyers.Texte = "123";
        Assert.Same(b, p.LogementAffiche);
        Assert.Equal("123", p["B2"].Reponse);
        Assert.Equal("reel", p["A1N"].Reponse);
        var (_, vm2, p2) = Nouveau();
        vm2.Formulaire["5NI"].Texte = "77";
        Assert.Equal("micro", p2["A1N"].Reponse);
        Assert.Equal("77", p2["M1N"].Reponse);
        Assert.NotNull(vm);
    }

    // --- Conditions : aucune ne porte sur un seuil, un montant ou un âge ------------------------------------------------------------------------------------

    [Fact]
    public void Les_conditions_ne_referencent_que_des_questions_precedentes()
    {
        var (_, _, p) = Nouveau();
        var rang = p.Questions.Select((q, i) => (q.Id, i)).ToDictionary(x => x.Id, x => x.i, StringComparer.Ordinal);
        foreach (var q in p.Questions)
        {
            foreach (var ref_ in q.Condition.QuestionsReferencees)
            {
                Assert.True(rang[ref_] < rang[q.Id], $"{q.Id} référence {ref_}");
            }
        }
    }

    [Fact]
    public void Aucune_question_n_est_affichee_ou_masquee_selon_un_montant_saisi()
    {
        var (_, vm, p) = Nouveau(couple: true);
        p["A1N"].Reponse = "reel";
        p["A1O"].Reponse = "micro";
        p["A1P"].Reponse = "micro";
        Logement(p, "Studio");
        string[] Visibles() => [.. p.Questions.Where(q => q.Visible).Select(q => q.Id)];
        var avant = Visibles();
        foreach (var (id, bas, haut) in new[] { ("M1P", "1", "999999999"), ("M1O", "1", "999999999"), ("B2", "1", "999999999"), ("C1", "1", "999999999"), ("I4", "1", "999999999") })
        {
            p[id].Reponse = bas;
            var a = Visibles();
            p[id].Reponse = haut;
            var b = Visibles();
            Assert.Equal(a, b);
            p[id].Reponse = string.Empty;
        }

        Assert.NotNull(avant);
        Assert.Equal(avant, Visibles());
        vm.Formulaire["0DA"].Texte = "1950";
        Assert.Equal(avant, Visibles());
    }
}
