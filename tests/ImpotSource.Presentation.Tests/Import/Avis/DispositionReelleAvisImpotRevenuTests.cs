using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Presentation.Tests.Import.Relecture;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Tests de capture de la recette Windows de la version 0.51.0 (J55, étape 1) : un avis réel des revenus 2025 importé par le bouton du module Impôt sur le revenu ne montrait, en relecture, que la situation de famille (et les
/// lignes de la taxe foncière) : aucune ligne du détail des revenus, aucune phrase. Cause établie : la lecture du détail repère ses colonnes par le mot « Décl » de l'en-tête (« Décl. 1 »), mot <b>masqué</b> dans l'empreinte
/// (donc deviné) ; d'autres lignes dépendent aussi de mots masqués (« Déduction », « source », « Avance perçue ») ou d'un « 10 % » séparé. PDF fictif à la disposition relevée (<see cref="AvisImpotRevenuDispositionReelleFictif"/>),
/// foyer fictif (« FoyerFictif » : vrai), aucun montant réel.
/// </summary>
public class DispositionReelleAvisImpotRevenuTests
{
    private static ResultatAvisImpotRevenu Lire(AvisImpotRevenuDispositionReelleFictif avis)
    {
        var r = LectureAvisImpotRevenu.Lire(avis.Extraction(), [AvisImpotRevenuFictif.Descripteur()], AvisIr.Parametres);
        Assert.True(r.EstReconnu, r.Message);
        return r;
    }

    private static ValeurAvis Proposee(ResultatAvisImpotRevenu r, string code) =>
        Assert.Single(r.Valeurs, v => v.Cle == code && !v.ControleSeul && v.MotifNonProposee is not null);

    // --- Adaptateur de lecture (avec les paramètres du millésime) ------------------------------------------------------------------------------

    [Fact]
    public void Les_salaires_des_deux_declarants_sont_proposes_sans_dependre_du_mot_masque_de_l_en_tete_des_colonnes()
    {
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif());

        Assert.Equal(45000m, Proposee(r, "1AJ").Valeur);
        Assert.Equal(30000m, Proposee(r, "1BJ").Valeur);
    }

    [Fact]
    public void Le_forfait_de_scolarite_est_propose_sans_dependre_du_mot_masque_de_l_en_tete_des_colonnes()
    {
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif());

        Assert.Equal(1m, Proposee(r, "7EA").Valeur);
        Assert.Equal(1m, Proposee(r, "7EC").Valeur);
    }

    [Fact]
    public void La_deduction_est_lue_quand_10_pourcent_est_colle_et_que_son_premier_mot_est_masque()
    {
        // En-tête des colonnes supposé lisible (« Décl ») pour isoler la ligne de la déduction.
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif { MotEnTeteDeclarant = "Décl" });

        Assert.Equal(4000m, Proposee(r, "1BK").Valeur);
        var forfait = Assert.Single(r.Valeurs, v => v.PosteId == "detail-deduction-declarant-1");
        Assert.True(forfait.ControleSeul);
        Assert.Equal(4500m, forfait.Valeur);
    }

    [Fact]
    public void La_deduction_est_lue_meme_si_son_premier_mot_est_Deduction_et_10_pourcent_colle()
    {
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif { MotEnTeteDeclarant = "Décl", MotDeduction = "Déduction" });

        Assert.Equal(4000m, Proposee(r, "1BK").Valeur);
    }

    [Fact]
    public void L_avance_dont_les_deux_premiers_mots_sont_masques_est_proposee_a_8EA()
    {
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif { MotEnTeteDeclarant = "Décl" });

        Assert.Equal(128m, Proposee(r, "8EA").Valeur);
    }

    [Fact]
    public void La_retenue_a_la_source_au_libelle_long_et_au_mot_source_masque_est_montree_en_controle_seul()
    {
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif { MotEnTeteDeclarant = "Décl" });

        var retenue = Assert.Single(r.Valeurs, v => v.PosteId == "detail-retenue-source");
        Assert.True(retenue.ControleSeul);
        Assert.Equal(3000m, retenue.Valeur);
    }

    [Fact]
    public void Un_detail_des_revenus_dont_les_colonnes_ne_sont_pas_reperees_est_signale_par_une_phrase()
    {
        // Ligne « Détail des revenus » présente, sans aucun en-tête de colonne : aujourd'hui rien n'est dit, l'utilisateur ne voit qu'une relecture vide de détail.
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif { SansEnTetesDeColonnes = true });

        Assert.Contains(r.Rappels, x => x.Contains("détail des revenus", StringComparison.OrdinalIgnoreCase));
    }

    // --- Chemin du bouton du module (même code que la coquille) : un logement en Location meublée, aucune année de naissance -------------

    private static async Task<RelectureImport> RelectureParLeBouton(AvisImpotRevenuDispositionReelleFictif avis)
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Lmnp.AjouterBien().Libelle.Texte = "Studio fictif";
        Assert.True(b.Vm.Formulaire["0DA"].EstVide);
        b.Preparer(avis.Pdf(), appliquer: false);

        Assert.False(await b.Importer());
        Assert.Null(b.Document.DerniereErreurImport);
        return b.Relecture;
    }

    [Fact]
    public async Task Par_le_bouton_la_relecture_montre_chaque_case_proposee_du_detail_non_cochee()
    {
        var r = await RelectureParLeBouton(new AvisImpotRevenuDispositionReelleFictif());

        var affichees = r.LignesAffichees.Select(l => l.Code).ToHashSet(StringComparer.Ordinal);
        foreach (var code in new[] { "1AJ", "1BJ", "1BK", "7EA", "7EC", "8EA", "Situation" })
        {
            Assert.True(affichees.Contains(code), "ligne absente de la relecture : " + code + " ; affichées : " + string.Join(", ", affichees));
            Assert.False(r.LignesAffichees.First(l => l.Code == code).Retenir, code);
        }
    }

    [Fact]
    public async Task Par_le_bouton_les_lignes_du_detail_sans_case_sont_dans_la_relecture_avec_leur_motif()
    {
        var r = await RelectureParLeBouton(new AvisImpotRevenuDispositionReelleFictif());

        foreach (var poste in new[] { "detail-deduction-declarant-1", "detail-lm-declarant-1", "detail-retenue-source" })
        {
            var ligne = r.Lignes.FirstOrDefault(l => l.PosteId == poste);
            Assert.True(ligne is not null, "ligne absente de la relecture : " + poste);
            Assert.False(string.IsNullOrWhiteSpace(ligne.Motif), poste);
        }
    }

    // --- Fidélité du PDF fictif à la disposition relevée (empreinte, D34) --------------------------------------------------------------------

    [Fact]
    public void L_empreinte_du_PDF_fictif_emet_tous_les_intitules_puis_les_montants_par_colonne_avec_l_en_tete_masque()
    {
        var empreinte = GenerateurEmpreinte.Produire(new AvisImpotRevenuDispositionReelleFictif { MotEnTeteDeclarant = "Décl", MotDeduction = "Déduction" }.Pdf(), "0.0.0");
        var page2 = empreinte[empreinte.IndexOf("=== page 2 ===", StringComparison.Ordinal)..empreinte.IndexOf("=== page 3 ===", StringComparison.Ordinal)].Split('\n');
        var detail = Array.FindIndex(page2, l => l.EndsWith("Détail des revenus", StringComparison.Ordinal));
        var dernierIntitule = Array.FindLastIndex(page2, l => l.Contains("[x=015]", StringComparison.Ordinal));
        var premierMontant = Array.FindIndex(page2, l => l.StartsWith("[y=598] [x=255]", StringComparison.Ordinal));

        Assert.True(detail >= 0 && detail < dernierIntitule && dernierIntitule < premierMontant);

        // « Décl » et « Déduction » sont masqués par l'anonymiseur : l'empreinte réelle ne les donne pas.
        Assert.Equal("[y=598] [x=255] X. {N}", page2[premierMontant]);
        Assert.Contains("[y=576] [x=015] X {N}% ou frais réels", page2.Select(l => l.TrimEnd('.')));
        Assert.Contains("[y=576] [x=260] -      {N}", page2);
        Assert.Contains("[y=502] [x=155] {N}", page2);
        Assert.Contains("[y=598] [x=509] Total", page2);
    }

    // --- La relecture n'est jamais muette (J55, étape 1) : chaque ligne attendue est proposée, ou dite non lue / non proposée, sans cocher « Afficher les contrôles » ----------

    private static LigneRelecture Visible(RelectureImport r, string code)
    {
        Assert.False(r.AfficherControlesSeuls);
        return Assert.Single(r.LignesAffichees, l => l.Code == code);
    }

    [Fact]
    public async Task Un_montant_absent_en_face_de_l_intitule_donne_une_ligne_non_lue_visible_et_non_cochable()
    {
        var avis = new AvisImpotRevenuDispositionReelleFictif();
        avis.MontantsRetires.Add((340, 587));
        var r = await RelectureParLeBouton(avis);

        var ligne = Visible(r, "1BJ");
        Assert.StartsWith("non lue : montant non trouvé en face de l'intitulé", ligne.Motif, StringComparison.Ordinal);
        Assert.True(ligne.Valeur.Length == 0);
        Assert.False(ligne.PeutRetenir);
        Assert.False(ligne.Retenir);
        Assert.Equal(45000m, decimal.Parse(Visible(r, "1AJ").Valeur, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task Un_intitule_toujours_imprime_absent_de_l_avis_donne_une_ligne_non_lue_par_declarant()
    {
        var avis = new AvisImpotRevenuDispositionReelleFictif();
        avis.LignesRetirees.Add(587);
        var r = await RelectureParLeBouton(avis);

        foreach (var code in new[] { "1AJ", "1BJ" })
        {
            var ligne = Visible(r, code);
            Assert.StartsWith("non lue : intitulé absent de l'avis", ligne.Motif, StringComparison.Ordinal);
            Assert.False(ligne.PeutRetenir);
        }
    }

    [Fact]
    public async Task La_deduction_egale_au_forfait_est_dite_non_proposee_sans_montant_et_visible()
    {
        var r = await RelectureParLeBouton(new AvisImpotRevenuDispositionReelleFictif());

        var ligne = Visible(r, "1AK");
        Assert.Equal("non proposée : déduction égale au forfait de 10 %, aucune case à saisir", ligne.Motif);
        Assert.False(ligne.PeutRetenir);
        Assert.DoesNotContain(ligne.Motif.Replace("10 %", string.Empty, StringComparison.Ordinal), char.IsAsciiDigit);
        Assert.Empty(ligne.Valeur);
        Assert.Equal("4000", Visible(r, "1BK").Valeur);
    }

    [Fact]
    public async Task La_location_meublee_deficitaire_est_dite_non_proposee_et_visible()
    {
        var r = await RelectureParLeBouton(new AvisImpotRevenuDispositionReelleFictif());

        var ligne = Assert.Single(r.LignesAffichees, l => l.PosteId == "detail-etat-5ni");
        Assert.StartsWith("non proposée : ", ligne.Motif, StringComparison.Ordinal);
        Assert.Contains("location meublée", ligne.Motif, StringComparison.OrdinalIgnoreCase);
        Assert.False(ligne.PeutRetenir);
    }

    [Fact]
    public async Task Un_logement_en_location_meublee_rend_la_case_non_proposee_avec_son_motif_visible()
    {
        var r = await RelectureParLeBouton(new AvisImpotRevenuDispositionReelleFictif { LocationMicro = true });

        var ligne = Visible(r, "5NI");
        Assert.False(ligne.PeutRetenir);
        Assert.StartsWith("non proposée : un logement existe déjà dans la Location meublée", ligne.Erreur, StringComparison.Ordinal);
        Assert.Equal("5000", ligne.Valeur);
    }

    [Fact]
    public async Task Sans_declarant_2_une_seule_phrase_remplace_les_lignes_du_declarant_2()
    {
        var r = await RelectureParLeBouton(new AvisImpotRevenuDispositionReelleFictif { SansDeclarant2 = true });

        Assert.DoesNotContain(r.LignesAffichees, l => l.Code is "1BJ" or "1BK");
        Assert.Equal("45000", Visible(r, "1AJ").Valeur);
        var phrase = Assert.Single(r.Rappels, x => x.Contains("1BJ", StringComparison.Ordinal));
        Assert.Contains("1BK", phrase, StringComparison.Ordinal);
        Assert.Contains("déclarant 2", phrase, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Les_lignes_facultatives_absentes_de_l_avis_sont_dites_en_une_seule_phrase_sans_ligne()
    {
        var avis = new AvisImpotRevenuDispositionReelleFictif();
        foreach (var y in new[] { 334d, 323d, 147d })
        {
            avis.LignesRetirees.Add(y);
        }

        var r = await RelectureParLeBouton(avis);

        Assert.DoesNotContain(r.LignesAffichees, l => l.Code is "7EA" or "7EC" or "7EF" or "8EA");
        var phrase = Assert.Single(r.Rappels, x => x.Contains("8EA", StringComparison.Ordinal));
        Assert.Contains("7EA", phrase, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Des_colonnes_non_reperees_sont_dites_en_tete_du_detail_et_sur_les_lignes_toujours_imprimees()
    {
        var r = await RelectureParLeBouton(new AvisImpotRevenuDispositionReelleFictif { SansEnTetesDeColonnes = true });

        Assert.Contains(r.Rappels, x => x.StartsWith("Les colonnes du détail des revenus n'ont pas été repérées", StringComparison.Ordinal));
        foreach (var code in new[] { "1AJ", "1AK" })
        {
            Assert.StartsWith("non lue : colonnes du détail des revenus non repérées", Visible(r, code).Motif, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Sans_annee_de_naissance_et_avec_un_logement_en_location_meublee_aucune_proposition_n_est_retiree_et_le_rappel_est_visible()
    {
        var r = await RelectureParLeBouton(new AvisImpotRevenuDispositionReelleFictif { LocationMicro = true });

        foreach (var code in new[] { "1AJ", "1BJ", "1BK", "5NI", "7EA", "7EC", "8EA", "Situation", "0CF" })
        {
            Visible(r, code);
        }

        Assert.True(r.ADesRappels);
        Assert.Contains(LectureAvisImpotRevenu.RappelNaissance, r.Rappels);
    }

    [Fact]
    public async Task La_phrase_de_bilan_compte_les_lignes_reprises_et_toutes_les_autres_lignes_visibles_y_compris_non_lues()
    {
        var avis = new AvisImpotRevenuDispositionReelleFictif();
        avis.MontantsRetires.Add((340, 587));
        var r = await RelectureParLeBouton(avis);
        var dejaRetenues = r.NombreRetenues;

        Visible(r, "1AJ").Retenir = true;

        // Comptes en dur. Lignes visibles : 12 = revenu fiscal de référence et parts de la taxe foncière (2 cochées d'office), 0CF, Situation, 1AJ, 1BJ (non lue : montant retiré), 1AK (non proposée : forfait),
        // 1BK, 5NI (non proposée : location déficitaire), 7EA, 7EC, 8EA. Après avoir coché 1AJ : 3 reprises, 12 - 3 = 9 autres lignes (non cochées, dont 1BJ, 1AK et 5NI qui sont non lues ou non proposées).
        Assert.Equal(2, dejaRetenues);
        Assert.Equal(12, r.LignesAffichees.Count);
        Assert.Equal(3, r.NombreRetenues);
        Assert.Equal("À « Appliquer », 3 valeurs seront reprises ; 9 ne le seront pas (lignes décochées ou non trouvées : voir la colonne « Remarque »).", r.PhraseBilan);
        Assert.Contains(r.LignesAffichees, l => l.Motif.StartsWith("non lue : ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Une_avance_sans_montant_en_face_de_son_intitule_est_dite_non_lue()
    {
        var avis = new AvisImpotRevenuDispositionReelleFictif();
        avis.MontantsRetires.Add((508, 147));
        var r = await RelectureParLeBouton(avis);

        Assert.StartsWith("non lue : montant non trouvé en face de l'intitulé", Visible(r, "8EA").Motif, StringComparison.Ordinal);
        Assert.False(Visible(r, "8EA").PeutRetenir);
    }

    [Fact]
    public async Task Sans_cadre_de_situation_la_situation_est_non_lue_et_0CF_non_proposee()
    {
        var r = await RelectureParLeBouton(new AvisImpotRevenuDispositionReelleFictif { AvecSituation = false });

        Assert.StartsWith("non lue : ", Visible(r, "Situation").Motif, StringComparison.Ordinal);
        Assert.StartsWith("non proposée : ", Visible(r, "0CF").Motif, StringComparison.Ordinal);
        Assert.False(Visible(r, "0CF").PeutRetenir);
    }

    [Fact]
    public async Task Un_montant_de_scolarite_sans_decomposition_unique_est_dit_non_propose()
    {
        // Colonne du déclarant 2 retirée : un seul enfant est lu, or un enfant donne 61 (collège), 153 (lycée) ou 183 (supérieur) de réduction, jamais 214 (= 61 + 153, deux enfants) : aucune décomposition n'existe.
        var r = await RelectureParLeBouton(new AvisImpotRevenuDispositionReelleFictif { SansDeclarant2 = true });

        Assert.Equal("non proposée : le niveau d'études ne se déduit pas d'une façon unique du montant lu", Visible(r, "7EA").Motif);
    }

    [Fact]
    public async Task Un_montant_de_scolarite_absent_en_face_de_son_intitule_est_dit_non_lu()
    {
        var avis = new AvisImpotRevenuDispositionReelleFictif();
        avis.MontantsRetires.Add((428, 323));
        var r = await RelectureParLeBouton(avis);

        Assert.StartsWith("non lue : montant non trouvé en face de l'intitulé", Visible(r, "7EA").Motif, StringComparison.Ordinal);
    }

    // --- Ancrage et zones des colonnes (J55, retouches après la revue) ---------------------------------------------------------------------

    [Theory]
    [InlineData("zorg. 1 1")]
    [InlineData("1")]
    public void Un_1_en_double_ou_sans_jeton_avant_lui_ne_repere_aucune_colonne(string entete)
    {
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif { TexteEntete1 = entete });

        Assert.Contains(LectureAvisImpotRevenu.RappelColonnesNonReperees, r.Rappels);
        Assert.DoesNotContain(r.Valeurs, v => v.Cle == "1AJ" && v.Valeur is not null);
    }

    [Theory]
    [InlineData("zorg. 2 2")]
    [InlineData("2")]
    public void Un_2_en_double_ou_sans_jeton_avant_lui_ne_donne_que_la_colonne_du_declarant_1(string entete)
    {
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif { TexteEntete2 = entete, SansMontantsDeclarant2 = true });

        Assert.Equal(45000m, Proposee(r, "1AJ").Valeur);
        Assert.DoesNotContain(r.Valeurs, v => v.Cle == "1BJ");
        Assert.Single(r.Rappels, x => x.Contains("1BJ", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("2", 337d)]
    [InlineData("zorg. 2 2", 337d)]
    [InlineData("zorg. 2", 300d)]
    public void Une_colonne_2_non_reperee_avec_ses_montants_imprimes_ne_fait_perdre_aucune_ligne_au_declarant_1_et_ne_lit_rien_du_declarant_2(string entete, double x)
    {
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif { TexteEntete2 = entete, XEntete2 = x });

        Assert.Equal(45000m, Proposee(r, "1AJ").Valeur);
        Assert.Equal(4500m, Assert.Single(r.Valeurs, v => v.PosteId == "detail-deduction-declarant-1").Valeur);
        Assert.Equal("non proposée : déduction égale au forfait de 10 %, aucune case à saisir", Assert.Single(r.Valeurs, v => v.Cle == "1AK").Motif);
        // Aucun montant du déclarant 2 (30 000, 4 000, 26 000) n'est lu nulle part : ni case, ni colonne intermédiaire, ni montant du foyer.
        Assert.DoesNotContain(r.Valeurs, v => v.Valeur is 30000m or 4000m or 26000m);
        Assert.DoesNotContain(r.Valeurs, v => v.Cle is "1BJ" or "1BK");
        Assert.DoesNotContain(r.Valeurs, v => v.Motif is not null && v.Motif.Contains("intitulé absent", StringComparison.Ordinal));
        var phrase = Assert.Single(r.Rappels, x => x.Contains("1BJ", StringComparison.Ordinal));
        Assert.Contains("colonne du déclarant 2 non repérée", phrase, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_jeton_d_ancrage_numerique_entre_revenus_et_le_1_ancre_la_colonne_comme_n_importe_quel_mot()
    {
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif { TexteEntete1 = "12 1" });

        Assert.Equal(45000m, Proposee(r, "1AJ").Valeur);
        Assert.Equal(30000m, Proposee(r, "1BJ").Valeur);
    }

    [Theory]
    [InlineData(240d, true)]
    [InlineData(239.9d, false)]
    [InlineData(295d, true)]
    [InlineData(295.1d, false)]
    public void Un_montant_aux_bornes_de_la_zone_du_declarant_1_est_lu_dans_la_zone_ou_non_lu_jamais_dans_une_autre(double x, bool dedans)
    {
        // En-tête ancré à 255 : la zone va de 255 - 15 = 240 à 255 + 40 = 295, bornes comprises.
        var avis = new AvisImpotRevenuDispositionReelleFictif();
        avis.MontantsDeplaces[(258, 587)] = x;
        var r = Lire(avis);

        if (dedans)
        {
            Assert.Equal(45000m, Proposee(r, "1AJ").Valeur);
            Assert.Equal(30000m, Proposee(r, "1BJ").Valeur);
        }
        else
        {
            // Hors de la zone du déclarant 1 le nombre n'est lu dans aucune colonne ; il ne fait pas partie du libellé, la ligne reste reconnue et dit que le montant n'est pas trouvé ; la colonne voisine n'est pas touchée.
            Assert.DoesNotContain(r.Valeurs, v => v.Valeur == 45000m);
            // À gauche de la zone (239,9), le nombre peut être un mot du libellé (« 2025 ») : la ligne n'est plus reconnue, raison approximative mais sûre.
            Assert.StartsWith(x > 255 ? "non lue : montant non trouvé en face de l'intitulé" : "non lue : ", Assert.Single(r.Valeurs, v => v.Cle == "1AJ").Motif, StringComparison.Ordinal);
            if (x > 255)
            {
                Assert.Equal(30000m, Proposee(r, "1BJ").Valeur);
            }
        }
    }

    [Fact]
    public void Un_en_tete_du_declarant_2_trop_proche_de_celui_du_declarant_1_n_est_pas_une_colonne()
    {
        // 300 - 255 = 45 <= 15 + 40 : les deux zones se chevaucheraient, un montant serait lu dans les deux.
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif { XEntete2 = 300, SansMontantsDeclarant2 = true });

        Assert.Equal(45000m, Proposee(r, "1AJ").Valeur);
        Assert.DoesNotContain(r.Valeurs, v => v.Cle == "1BJ");
        Assert.Single(r.Rappels, x => x.Contains("1BJ", StringComparison.Ordinal));
    }

    [Fact]
    public void Un_montant_a_cheval_sur_la_colonne_du_declarant_2_et_la_colonne_intermediaire_n_est_lu_dans_aucune()
    {
        var avis = new AvisImpotRevenuDispositionReelleFictif();
        avis.MontantsDeplaces[(413, 345)] = 380; // en-tête « réduction » : zone intermédiaire 365 à 420, qui chevauche celle du déclarant 2 (322 à 377)
        avis.MontantsDeplaces[(340, 587)] = 370;
        var r = Lire(avis);

        var ligne = Assert.Single(r.Valeurs, v => v.Cle == "1BJ");
        Assert.Null(ligne.Valeur);
        Assert.Equal("non lue : montant illisible ou double en face de l'intitulé", ligne.Motif);
    }

    [Fact]
    public void Un_montant_a_cheval_sur_deux_zones_n_est_jamais_lu_comme_montant_du_foyer()
    {
        var avis = new AvisImpotRevenuDispositionReelleFictif();
        avis.MontantsDeplaces[(413, 345)] = 380;
        avis.MontantsDeplaces[(508, 147)] = 348; // « + » à 348, « 128 » à ≈ 370 : dans la zone du déclarant 2 et dans la zone intermédiaire
        var r = Lire(avis);

        var ligne = Assert.Single(r.Valeurs, v => v.Cle == "8EA");
        Assert.Null(ligne.Valeur);
        Assert.StartsWith("non lue : ", ligne.Motif, StringComparison.Ordinal);
    }

    // --- Collisions de libellés et retenue en double -----------------------------------------------------------------------------------------

    [Fact]
    public async Task Sans_ligne_d_avance_les_lignes_des_reductions_ne_sont_pas_prises_pour_l_avance()
    {
        var avis = new AvisImpotRevenuDispositionReelleFictif();
        avis.LignesRetirees.Add(147);
        var r = await RelectureParLeBouton(avis);

        Assert.DoesNotContain(r.LignesAffichees, l => l.Code == "8EA");
        Assert.Single(r.Rappels, x => x.Contains("8EA", StringComparison.Ordinal));
        Assert.Equal("1", Visible(r, "7EA").Valeur);
    }

    [Fact]
    public async Task Une_seconde_ligne_Retenue_a_la_sans_montant_est_dite_dans_la_phrase_des_lignes_non_lues()
    {
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif { RetenueEnDouble = true });

        Assert.DoesNotContain(r.Valeurs, v => v.PosteId == "detail-retenue-source");
        var phrase = Assert.Single(r.Rappels, x => x.Contains("retenue à la source", StringComparison.Ordinal));
        Assert.StartsWith("Non lus sur l'avis", phrase, StringComparison.Ordinal);
        await Task.CompletedTask;
    }

    // --- La ligne d'état reste saisissable (D53) ---------------------------------------------------------------------------------------------

    [Fact]
    public async Task Une_valeur_saisie_dans_une_ligne_non_proposee_la_rend_cochable_et_ecrit_la_case()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuDispositionReelleFictif().Pdf(), r =>
        {
            var ligne = Visible(r, "1AK");
            Assert.False(ligne.PeutRetenir);
            ligne.Valeur = "5000";
            Assert.True(ligne.PeutRetenir);
            ligne.Retenir = true;
        });

        Assert.True(await b.Importer());

        Assert.Equal("5000", b.Vm.Formulaire["1AK"].Texte);
    }

    [Fact]
    public async Task Toute_ligne_d_etat_est_sans_valeur_non_cochee_et_son_motif_commence_par_non_lue_ou_non_proposee_sans_montant()
    {
        foreach (var avis in new[] { new AvisImpotRevenuDispositionReelleFictif(), new() { SansDeclarant2 = true }, new() { LocationMicro = true }, new() { SansEnTetesDeColonnes = true }, new() { AvecSituation = false } })
        {
            var r = await RelectureParLeBouton(avis);
            var etats = r.Lignes.Where(l => l.PosteId.StartsWith("detail-etat-", StringComparison.Ordinal)).ToList();
            Assert.NotEmpty(etats);
            Assert.All(etats, l =>
            {
                Assert.Empty(l.Valeur);
                Assert.False(l.Retenir);
                Assert.Matches("^non (lue|proposée) : ", l.Motif);
                Assert.DoesNotContain(l.Motif.Replace("10 %", string.Empty, StringComparison.Ordinal).Replace("0CH", string.Empty, StringComparison.Ordinal), char.IsAsciiDigit);
            });
        }
    }

    // --- Garde : aucune exigence de libellé ne dépend d'un mot masqué (D73, V190) ---------------------------------------------------------------

    [Fact]
    public void Le_PDF_fictif_par_defaut_n_ecrit_en_clair_aucun_mot_masque_de_l_empreinte()
    {
        var textes = new AvisImpotRevenuDispositionReelleFictif().Intitules().Concat(new AvisImpotRevenuDispositionReelleFictif().Montants()).Select(m => m.Texte).ToList();

        foreach (var motMasque in new[] { "Décl", "Déduction", "rentes", "source", "Avance", "perçue" })
        {
            Assert.DoesNotContain(textes, t => t.Contains(motMasque, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Avec_tous_les_mots_masques_toutes_les_lignes_attendues_du_detail_sont_lues()
    {
        var r = Lire(new AvisImpotRevenuDispositionReelleFictif());

        Assert.Equal(45000m, Proposee(r, "1AJ").Valeur);
        Assert.Equal(30000m, Proposee(r, "1BJ").Valeur);
        Assert.Equal(4000m, Proposee(r, "1BK").Valeur);
        Assert.Equal(1m, Proposee(r, "7EA").Valeur);
        Assert.Equal(1m, Proposee(r, "7EC").Valeur);
        Assert.Equal(128m, Proposee(r, "8EA").Valeur);
        Assert.Equal("M", Assert.Single(r.Valeurs, v => v.Cle == "Situation").TexteProposee);
        Assert.Equal(2m, Proposee(r, "0CF").Valeur);
        Assert.Equal(3000m, Assert.Single(r.Valeurs, v => v.PosteId == "detail-retenue-source").Valeur);
        Assert.Equal(40500m, Assert.Single(r.Valeurs, v => v.PosteId == "detail-nets-declarant-1").Valeur);
        Assert.Equal(26000m, Assert.Single(r.Valeurs, v => v.PosteId == "detail-nets-declarant-2").Valeur);
        Assert.Equal(4500m, Assert.Single(r.Valeurs, v => v.PosteId == "detail-deduction-declarant-1").Valeur);
    }

    // --- Empreinte : la structure de l'annexe est gardée (ordre du flux et positions) ---------------------------------------------------------

    [Fact]
    public void L_empreinte_du_PDF_fictif_range_les_montants_colonne_par_colonne_dans_l_ordre_du_flux()
    {
        var empreinte = GenerateurEmpreinte.Produire(new AvisImpotRevenuDispositionReelleFictif().Pdf(), "0.0.0");
        var page2 = empreinte[empreinte.IndexOf("=== page 2 ===", StringComparison.Ordinal)..empreinte.IndexOf("=== page 3 ===", StringComparison.Ordinal)].Split('\n');
        int Rang(string debut) => Array.FindIndex(page2, l => l.StartsWith(debut, StringComparison.Ordinal));

        var rangs = new[] { Rang("[y=587] [x=258]"), Rang("[y=587] [x=340]"), Rang("[y=521] [x=425]"), Rang("[y=565] [x=503]") };

        Assert.All(rangs, x => Assert.True(x >= 0));
        Assert.Equal(rangs.Order(), rangs);
        Assert.True(Rang("[y=543] [x=015]") < rangs[0]);
    }
}
