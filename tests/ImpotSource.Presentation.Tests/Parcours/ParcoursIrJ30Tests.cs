using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Parcours IR partie 2 (D50, J30) : placements, location d'un logement vide, location d'un logement meublé (question sans case), épargne retraite, dons et dépenses. Conditions déclaratives,
/// transformations admises, état de M1 déduit des cases sans jamais rien effacer, textes repris du catalogue pour les dons (aucun chiffre écrit dans le parcours).
/// </summary>
public class ParcoursIrJ30Tests
{
    private static string[] Visibles(ParcoursIr p, params string[] ids) => ids.Where(id => p.Q(id).Visible).ToArray();

    // --- Placements (R4) ----------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_questions_de_placements_s_affichent_quand_R4_est_a_oui()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Empty(Visibles(p, "R4a", "R4b", "R4c", "R4d", "R4e"));
        p.Q("R4").Reponse = "oui";
        Assert.Equal(["R4a", "R4b", "R4c", "R4d", "R4e"], Visibles(p, "R4a", "R4b", "R4c", "R4d", "R4e"));
    }

    [Fact]
    public void R4c_pose_l_option_pour_le_bareme_comme_un_fait_oui_coche_2OP_non_la_vide()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Q("R4").Reponse = "oui";
        p.Q("R4c").Reponse = "oui";
        Assert.Equal("oui", vm.Formulaire["2OP"].Texte);
        Assert.Equal("oui", p.Q("R4").Reponse);
        p.Q("R4c").Reponse = "non";
        Assert.Equal(string.Empty, vm.Formulaire["2OP"].Texte);
        Assert.Equal("non", p.Q("R4c").Reponse);
    }

    [Fact]
    public void R4a_et_R4b_recopient_les_dividendes_2DC_et_les_interets_2TR_sans_toucher_2TS()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Q("R4").Reponse = "oui";
        p.Q("R4a").Reponse = "3000";
        p.Q("R4b").Reponse = "1000";
        Assert.Equal("3000", vm.Formulaire["2DC"].Texte);
        Assert.Equal("1000", vm.Formulaire["2TR"].Texte);
        Assert.True(vm.Formulaire["2TS"].EstVide);
        Assert.True(vm.Formulaire["2BH"].EstVide);
        Assert.True(vm.Formulaire["2CK"].EstVide);
    }

    [Fact]
    public void R4d_et_R4e_recopient_2BH_et_2CK_sans_toucher_2CG_ni_2DF_ni_2CA()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Q("R4").Reponse = "oui";
        p.Q("R4d").Reponse = "1000";
        p.Q("R4e").Reponse = "128";
        Assert.Equal("1000", vm.Formulaire["2BH"].Texte);
        Assert.Equal("128", vm.Formulaire["2CK"].Texte);
        Assert.True(vm.Formulaire["2CG"].EstVide);
        Assert.True(vm.Formulaire["2DF"].EstVide);
        Assert.True(vm.Formulaire["2CA"].EstVide);
        Assert.Equal("1000", p.Q("R4d").Reponse);
        Assert.Equal("128", p.Q("R4e").Reponse);
    }

    [Fact]
    public void La_porte_R4_a_non_masque_R4d_et_R4e_et_une_valeur_deja_saisie_en_2BH_ou_2CK_force_la_porte_a_oui()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Outils.Remplir(vm, ("2BH", "500"));
        Assert.Equal("oui", p.Q("R4").Reponse);
        Assert.Equal("500", p.Q("R4d").Reponse);
        var (vm2, p2) = OutilsParcours.Nouveau();
        Outils.Remplir(vm2, ("2CK", "64"));
        Assert.Equal("oui", p2.Q("R4").Reponse);
        Assert.Equal("64", p2.Q("R4e").Reponse);
    }

    // --- Location d'un logement vide (L1) -----------------------------------------------------------------------------------------------------

    [Fact]
    public void L1a_est_la_porte_de_regime_oui_donne_les_resultats_de_la_declaration_annexe_non_donne_les_recettes()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Empty(Visibles(p, "L1a", "L1b", "L1c", "L1d", "L1e", "L1f"));
        p.Q("L1").Reponse = "oui";
        Assert.Equal(["L1a", "L1f"], Visibles(p, "L1a", "L1b", "L1c", "L1d", "L1e", "L1f"));
        p.Q("L1a").Reponse = "oui";
        Assert.Equal(["L1a", "L1c", "L1d", "L1e", "L1f"], Visibles(p, "L1a", "L1b", "L1c", "L1d", "L1e", "L1f"));
        p.Q("L1a").Reponse = "non";
        Assert.Equal(["L1a", "L1b", "L1f"], Visibles(p, "L1a", "L1b", "L1c", "L1d", "L1e", "L1f"));
    }

    [Fact]
    public void L1a_non_confirme_vide_les_trois_cases_de_la_declaration_annexe_et_laisse_les_recettes_et_les_deficits_anterieurs()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Outils.Remplir(vm, ("4BA", "1000"), ("4BB", "200"), ("4BD", "300"));
        var demandes = new List<IReadOnlyList<ChangementCaseIr>>();
        p.Confirmation = c =>
        {
            demandes.Add(c);
            return true;
        };
        Assert.Equal("oui", p.Q("L1a").Reponse);
        p.Q("L1a").Reponse = "non";
        Assert.Equal(["4BA", "4BB"], Assert.Single(demandes).Select(c => c.Code).ToArray());
        Assert.True(vm.Formulaire["4BA"].EstVide && vm.Formulaire["4BB"].EstVide);
        Assert.Equal("300", vm.Formulaire["4BD"].Texte);
        Assert.True(p.Q("L1b").Visible);
    }

    [Fact]
    public void Les_cases_foncieres_sont_recopiees_dans_les_bonnes_cases()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Q("L1").Reponse = "oui";
        p.Q("L1a").Reponse = "oui";
        p.Q("L1c").Reponse = "5000";
        p.Q("L1d").Reponse = "400";
        p.Q("L1e").Reponse = "300";
        p.Q("L1f").Reponse = "200";
        Assert.Equal(["5000", "400", "300", "200"], new[] { "4BA", "4BB", "4BC", "4BD" }.Select(c => vm.Formulaire[c].Texte).ToArray());
        Assert.True(vm.Formulaire["4BE"].EstVide);
    }

    // --- Location d'un logement meublé (M1, sans case) -----------------------------------------------------------------------------------------

    [Fact]
    public void M1_ne_porte_aucune_case_et_n_affiche_pas_de_code()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Empty(p.Q("M1").Codes);
        Assert.Equal(string.Empty, p.Q("M1").CodesAffiches);
        Assert.True(p.Q("M1").EstOuiNon);
        Assert.False(p.Q("M1").EstPorte);
        Assert.True(p.Q("M1").Visible);
    }

    [Fact]
    public void M1_oui_sans_case_est_un_etat_de_session_qui_n_ecrit_rien_et_affiche_le_renvoi_vers_le_module_et_la_vue_experte()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var avant = OutilsParcours.Textes(vm.Formulaire);
        Assert.Equal(string.Empty, p.RenvoiLocationMeublee);
        p.Q("M1").Reponse = "oui";
        Assert.Equal("oui", p.Q("M1").Reponse);
        Assert.Equal(avant, OutilsParcours.Textes(vm.Formulaire));
        Assert.Equal("Ces loyers ne se saisissent pas dans ce parcours : ouvrez le module Location meublée, ou la vue experte, onglet « Location meublée (LMNP) ».", p.RenvoiLocationMeublee);
        p.Q("M1").Reponse = "non";
        Assert.Equal("non", p.Q("M1").Reponse);
        Assert.Equal(string.Empty, p.RenvoiLocationMeublee);
    }

    [Fact]
    public void M1_se_deduit_de_toute_case_de_location_meublee_du_catalogue_et_ne_vide_jamais_rien()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var appelee = false;
        p.Confirmation = _ =>
        {
            appelee = true;
            return true;
        };
        var codes = vm.Formulaire.Champs.Where(c => c.Section == SectionSaisie.LocationMeublee).Select(c => c.Code).ToList();
        Assert.True(codes.Count > 40);
        foreach (var code in codes)
        {
            Outils.Remplir(vm, (code, "1"));
            Assert.Equal("oui", p.Q("M1").Reponse);
            p.Q("M1").Reponse = "non";
            Assert.Equal("oui", p.Q("M1").Reponse);
            Assert.False(vm.Formulaire[code].EstVide, code);
            vm.Formulaire[code].Texte = string.Empty;
            Assert.Equal("non", p.Q("M1").Reponse);
            p.Q("M1").Reponse = string.Empty;
        }

        Assert.False(appelee);
    }

    [Fact]
    public void M1_non_avec_une_case_remplie_notifie_Reponse_qui_reste_a_oui_sans_modifier_aucune_case()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Outils.Remplir(vm, ("5NG", "1000"));
        var m1 = p.Q("M1");
        Assert.Equal("oui", m1.Reponse);
        var avant = OutilsParcours.Textes(vm.Formulaire);
        var notifiees = new List<string?>();
        m1.PropertyChanged += (_, e) => notifiees.Add(e.PropertyName);
        m1.Reponse = "non";
        Assert.Contains(nameof(Question.Reponse), notifiees);
        Assert.Equal("oui", m1.Reponse);
        Assert.Equal(avant, OutilsParcours.Textes(vm.Formulaire));
    }

    [Fact]
    public void Les_codes_de_M1_sont_exactement_les_cases_de_location_meublee_renvoyees_a_la_vue_experte()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var catalogue = vm.Formulaire.Champs.Where(c => c.Section == SectionSaisie.LocationMeublee).Select(c => c.Code).OrderBy(c => c, StringComparer.Ordinal).ToArray();
        var renvoyees = p.Renvois.Where(r => r.Onglet == "Location meublée (LMNP)").SelectMany(r => r.Codes).OrderBy(c => c, StringComparer.Ordinal).ToArray();
        Assert.Equal(catalogue, renvoyees);
    }

    [Fact]
    public void Les_cases_de_location_meublee_remplies_restent_affichees_en_lecture_seule()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Outils.Remplir(vm, ("5NG", "500"), ("5GA", "100"));
        Assert.Equal(["5NG", "5GA"], p.ElementsLectureSeule.Select(e => e.Code).ToArray());
        p.Q("M1").Reponse = "non";
        Assert.Equal("oui", p.Q("M1").Reponse);
        Assert.Equal(2, p.ElementsLectureSeule.Count);
        Assert.Equal("500", vm.Formulaire["5NG"].Texte);
    }

    [Theory]
    [InlineData("peut-être")]
    [InlineData("O")]
    public void M1_refuse_une_reponse_inconnue(string reponse)
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Throws<ArgumentException>(() => p.Q("M1").Reponse = reponse);
    }

    [Fact]
    public void L_etat_de_M1_est_notifie_quand_une_case_de_location_meublee_est_remplie_dans_la_vue_experte()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var noms = new List<string?>();
        ((System.ComponentModel.INotifyPropertyChanged)p.Q("M1")).PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        var renvois = new List<string?>();
        ((System.ComponentModel.INotifyPropertyChanged)p).PropertyChanged += (_, e) => renvois.Add(e.PropertyName);
        vm.Formulaire["5NG"].Texte = "500";
        Assert.Contains("Reponse", noms);
        Assert.Contains("RenvoiLocationMeublee", renvois);
        Assert.NotEqual(string.Empty, p.RenvoiLocationMeublee);
    }

    // --- Épargne retraite (C1) ----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void C1_se_pose_au_foyer_pour_un_couple_et_C1b_C1d_exigent_un_couple()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Assert.Equal("Avez-vous versé en 2025 des sommes sur un plan d'épargne retraite (PER) ?", p.Q("C1").Texte);
        p.Q("C1").Reponse = "oui";
        Assert.Equal(["C1a", "C1c"], Visibles(p, "C1a", "C1b", "C1c", "C1d"));
        vm.Formulaire["Situation"].Texte = "M";
        Assert.Equal("Vous ou votre conjoint ou partenaire avez-vous versé en 2025 des sommes sur un plan d'épargne retraite (PER) ?", p.Q("C1").Texte);
        Assert.Equal(["C1a", "C1b", "C1c", "C1d"], Visibles(p, "C1a", "C1b", "C1c", "C1d"));
    }

    [Fact]
    public void Les_versements_et_les_plafonds_sont_recopies_dans_6NS_6NT_6PS_6PT()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        vm.Formulaire["Situation"].Texte = "O";
        p.Q("C1").Reponse = "oui";
        p.Q("C1a").Reponse = "2000";
        p.Q("C1b").Reponse = "1000";
        p.Q("C1c").Reponse = "4710";
        p.Q("C1d").Reponse = "4000";
        Assert.Equal(["2000", "1000", "4710", "4000"], new[] { "6NS", "6NT", "6PS", "6PT" }.Select(c => vm.Formulaire[c].Texte).ToArray());
        Assert.True(vm.Formulaire["6QR"].EstVide);
    }

    // --- Dons (D1) ----------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void D1a_et_D1b_reprennent_le_libelle_du_catalogue_avec_la_premiere_lettre_en_minuscule_sans_chiffre_ecrit_dans_le_parcours()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Assert.Equal("Montant de vos dons aux organismes d'aide aux personnes en difficulté — avant le 14 octobre", p.Q("D1a").Texte);
        Assert.Equal("Montant de vos dons aux organismes d'aide aux personnes en difficulté — à partir du 14 octobre", p.Q("D1b").Texte);
        Assert.Equal("Montant de vos d" + vm.Formulaire["7UD"].Libelle[1..], p.Q("D1a").Texte);
        Assert.Equal("Montant de vos d" + vm.Formulaire["7UQ"].Libelle[1..], p.Q("D1b").Texte);
        Assert.Equal("(case 7UD)", p.Q("D1a").CodesAffiches);
    }

    [Fact]
    public void Les_dons_sont_recopies_dans_7UD_7UQ_7UF()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Q("D1").Reponse = "oui";
        Assert.Equal(["D1a", "D1b", "D1c"], Visibles(p, "D1a", "D1b", "D1c"));
        p.Q("D1a").Reponse = "1500";
        p.Q("D1b").Reponse = "800";
        p.Q("D1c").Reponse = "300";
        Assert.Equal(["1500", "800", "300"], new[] { "7UD", "7UQ", "7UF" }.Select(c => vm.Formulaire[c].Texte).ToArray());
        Assert.True(vm.Formulaire["7XS"].EstVide);
    }

    // --- Emploi à domicile (D2) ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_services_a_la_personne_sont_recopies_dans_7DB_et_7DR_et_les_cases_restantes_sont_renvoyees()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Assert.Empty(Visibles(p, "D2a", "D2b"));
        p.Q("D2").Reponse = "oui";
        p.Q("D2a").Reponse = "3000";
        p.Q("D2b").Reponse = "500";
        Assert.Equal("3000", vm.Formulaire["7DB"].Texte);
        Assert.Equal("500", vm.Formulaire["7DR"].Texte);
        Assert.Equal(["7DQ", "7DG", "7DL"], p.Renvois.Single(r => r.Codes.Contains("7DQ")).Codes.ToArray());
    }

    // --- Garde (D3) et scolarité (D4) : affichées seulement si F4 = oui ----------------------------------------------------------------------

    [Fact]
    public void D3_et_D4_ne_s_affichent_que_si_F4_est_a_oui()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Empty(Visibles(p, "D3", "D4"));
        p.Q("F4").Reponse = "oui";
        Assert.Equal(["D3", "D4"], Visibles(p, "D3", "D4"));
        p.Q("F4").Reponse = "non";
        Assert.Empty(Visibles(p, "D3", "D4"));
    }

    [Fact]
    public void Les_frais_de_garde_se_detaillent_selon_les_enfants_a_charge_exclusive_ou_en_residence_alternee()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Q("F4").Reponse = "oui";
        p.Q("D3").Reponse = "oui";
        Assert.Empty(Visibles(p, "D3a", "D3b", "D3c", "D3d", "D3e", "D3f"));
        p.Q("F4a").Reponse = "2";
        Assert.Equal(["D3a", "D3b", "D3c"], Visibles(p, "D3a", "D3b", "D3c", "D3d", "D3e", "D3f"));
        p.Q("F4b").Reponse = "1";
        Assert.Equal(["D3a", "D3b", "D3c", "D3d", "D3e", "D3f"], Visibles(p, "D3a", "D3b", "D3c", "D3d", "D3e", "D3f"));
        p.Q("D3a").Reponse = "2000";
        p.Q("D3f").Reponse = "900";
        Assert.Equal("2000", vm.Formulaire["7GA"].Texte);
        Assert.Equal("900", vm.Formulaire["7GG"].Texte);
        p.Q("F4a").Reponse = "0";
        Assert.Equal(["D3a", "D3d", "D3e", "D3f"], Visibles(p, "D3a", "D3b", "D3c", "D3d", "D3e", "D3f"));
    }

    [Fact]
    public void Les_enfants_scolarises_se_comptent_par_niveau_selon_la_charge()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Q("F4").Reponse = "oui";
        p.Q("F4a").Reponse = "2";
        p.Q("D4").Reponse = "oui";
        Assert.Equal(["D4a", "D4b", "D4c"], Visibles(p, "D4a", "D4b", "D4c", "D4d", "D4e", "D4f"));
        p.Q("F4b").Reponse = "1";
        Assert.Equal(["D4a", "D4b", "D4c", "D4d", "D4e", "D4f"], Visibles(p, "D4a", "D4b", "D4c", "D4d", "D4e", "D4f"));
        foreach (var (id, valeur) in new[] { ("D4a", "1"), ("D4b", "1"), ("D4c", "0"), ("D4d", "1"), ("D4e", "0"), ("D4f", "1") })
        {
            p.Q(id).Reponse = valeur;
        }

        Assert.Equal(["1", "1", "0", "1", "0", "1"], new[] { "7EA", "7EC", "7EF", "7EB", "7ED", "7EG" }.Select(c => vm.Formulaire[c].Texte).ToArray());
        Assert.All(new[] { "D4a", "D4b", "D4c", "D4d", "D4e", "D4f" }, id => Assert.Equal(TypeQuestion.Entier, p.Q(id).Type));
    }

    // --- Aucun chiffre écrit dans le parcours ---------------------------------------------------------------------------------------------------

    /// <summary>Exception nommée et étroite : D1a et D1b reprennent le libellé du catalogue, qui est le seul endroit où la date du 14 octobre est écrite ; aucun littéral du parcours n'en porte.</summary>
    private static readonly string[] TextesReprisDuCatalogue = ["D1a", "D1b"];

    [Fact]
    public void Aucun_chiffre_dans_les_textes_du_parcours_hors_codes_de_case_1er_31_decembre_et_textes_repris_du_catalogue()
    {
        var (_, p) = OutilsParcours.Nouveau();
        var annee = OutilsParcours.Annee.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var taux = Formats.Pourcentage(OutilsParcours.TauxPourcent);
        var admis = new System.Text.RegularExpressions.Regex(@"[0-9][A-Z]{2}|\b1er\b|31 décembre", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        foreach (var q in p.Questions.Where(q => !TextesReprisDuCatalogue.Contains(q.Id)))
        {
            foreach (var texte in new[] { q.Texte, q.Aide })
            {
                var reste = admis.Replace(texte.Replace(annee, string.Empty, StringComparison.Ordinal).Replace(taux, string.Empty, StringComparison.Ordinal), string.Empty);
                Assert.True(!reste.Any(char.IsAsciiDigit), $"{q.Id} : chiffre dans « {texte} »");
            }
        }

        Assert.Contains(p.Q("D1a").Texte, c => char.IsAsciiDigit(c));
        Assert.DoesNotContain(p.Q("D1a").Aide, c => char.IsAsciiDigit(c));
    }

    // --- Le fichier du foyer ne change pas : les réponses ne s'enregistrent pas, seules les cases (D50) -------------------------------------

    [Fact]
    public void Les_reponses_J30_ne_laissent_aucune_trace_hors_des_cases_du_foyer()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Q("M1").Reponse = "oui";
        p.Q("L1a").Reponse = "non";
        Assert.All(OutilsParcours.Textes(vm.Formulaire).Where(c => c.Key != "Situation"), c => Assert.Equal(string.Empty, c.Value));
    }
}
