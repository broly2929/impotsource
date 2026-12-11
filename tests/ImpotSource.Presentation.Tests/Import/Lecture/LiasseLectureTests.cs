using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.Lecture.LiasseFictive;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Lecture de la liasse 2033 (2033-B et 2033-C) par le descripteur réel <c>liasse-2033-2026</c> (J37, étape 2a, D56) : PDF fictifs générés en mémoire (<see cref="LiasseFictive"/>, montants inventés du foyer fictif G4),
/// pages logiques, sections, code de ligne confirmé par la colonne, millésime double, contrôles signés avec tolérance d'arrondi.
/// </summary>
public class LiasseLectureTests
{
    // --- Liasse seule -----------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void La_liasse_seule_donne_les_quatre_postes_cibles_lus_avec_leur_champ_et_leur_page()
    {
        var r = Lire(new LiasseFictive());

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal(IdDescripteur, r.Document!.Descripteur.Id);
        Assert.Equal(2025, r.Document.Millesime);
        var cibles = r.Document.Valeurs.Where(v => v.ChampCible is not null).ToList();
        Assert.Equal(["c-420", "c-430", "c-522", "c-570"], cibles.Select(v => v.PosteId).ToArray());
        Assert.Equal(["lmnp.terrain.valeurOrigine", "lmnp.construction.valeurOrigine", "lmnp.construction.dotationAnneePleine", "lmnp.bien.cumulComptable"], cibles.Select(v => v.ChampCible!).ToArray());
        Assert.Equal([18000m, 72000m, 1440m, 3960m], cibles.Select(v => v.Valeur).ToArray());
        Assert.All(cibles, v => Assert.Equal(NiveauConfiance.Lu, v.Confiance));
        Assert.All(cibles, v => Assert.Equal(2, v.Page));
    }

    [Fact]
    public void Si_la_2033_B_portait_une_virgule_apres_taxes_la_ligne_244_serait_libelle_non_trouve_cause_non_etablie_chez_le_proprietaire_du_bilan_reel()
    {
        // Caractérisation d'un comportement existant (J40, étape 2) : les pages du cabinet impriment « Impôts, taxes, et versements assimilés » (virgule après « taxes ») ; la normalisation garde les virgules internes et le
        // descripteur de la liasse n'a pas ce synonyme. Si la 2033-B portait la même virgule, la ligne 244 ne serait pas trouvée. La cause du « non trouvé » constaté sur le bilan réel n'est PAS établie (page 20 non disponible) :
        // ce test ne la prétend pas, il documente seulement ce que le moteur ferait.
        var liasse = new LiasseFictive();
        liasse.LibellesRemplaces[244] = "Impôts, taxes, et versements assimilés";

        var r = Lire(liasse);

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, Valeur(r, 244).Confiance);
        Assert.Null(Valeur(r, 244).Valeur);
        Assert.Equal("libellé non trouvé dans le document", Valeur(r, 244).Motif);
        // Contrôle positif : sans la virgule, la même ligne est lue.
        Assert.Equal(700m, Valeur(Lire(new LiasseFictive()), 244).Valeur);
    }

    [Fact]
    public void Les_postes_de_controle_seul_sont_lus_sans_champ_cible_et_les_cases_vides_de_la_2033_B_valent_zero()
    {
        var r = Lire(new LiasseFictive());

        Assert.Null(Valeur(r, 218).ChampCible);
        Assert.Equal(7200m, Valeur(r, 218).Valeur);
        Assert.Equal(920m, Valeur(r, 242).Valeur);
        Assert.Equal(700m, Valeur(r, 244).Valeur);
        Assert.Equal(1440m, Valeur(r, 254).Valeur);
        Assert.Equal(3060m, Valeur(r, 264).Valeur);
        Assert.Equal(4140m, Valeur(r, 270).Valeur);
        Assert.Equal(900m, Valeur(r, 294).Valeur);
        Assert.Equal(0m, Valeur(r, 210).Valeur);
        Assert.Equal(NiveauConfiance.Lu, Valeur(r, 210).Confiance);
        Assert.Equal(1, Valeur(r, 218).Page);
        Assert.Equal(0m, Valeur(r, 510).Valeur);
        Assert.Equal(5400m, Valeur(r, 576).Valeur);
    }

    [Fact]
    public void Tous_les_controles_de_la_liasse_sont_evaluables_et_reussis_avec_leur_tolerance_d_arrondi()
    {
        var r = Lire(new LiasseFictive());

        var controles = r.Document!.Controles;
        Assert.Equal(11, controles.Count);
        Assert.All(controles, c => Assert.True(c.Evaluable && c.Reussi, c.Id));
        Assert.Equal(6m, controles.Single(c => c.Id == "b-264-somme").Tolerance);
        Assert.Equal(4m, controles.Single(c => c.Id == "b-232-somme").Tolerance);
        Assert.Equal(1m, controles.Single(c => c.Id == "b-270-difference").Tolerance);
        Assert.Equal(4m, controles.Single(c => c.Id == "b-310-resultat").Tolerance);
        Assert.Equal(2m, controles.Single(c => c.Id == "c-526-mouvement").Tolerance);
        Assert.Equal(1m, controles.Single(c => c.Id == "c-572-egal-b-254").Tolerance);
        Assert.True(controles.Single(c => c.Id == "c-572-egal-b-254").Informatif);
        var resultat = controles.Single(c => c.Id == "b-310-resultat");
        Assert.Equal(3240m, resultat.SommeTermes);
        Assert.Equal([true, true, true, false, false, false, false], resultat.Termes.Select(t => !t.Soustrait).ToArray());
    }

    [Fact]
    public void Le_poste_du_resultat_est_a_verifier_car_son_libelle_a_ete_constate_sur_une_empreinte_et_non_lu_sur_le_formulaire()
    {
        var v = Valeur(Lire(new LiasseFictive()), 310);

        Assert.Equal(3240m, v.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
        Assert.Contains("empreinte", v.Motif, StringComparison.Ordinal);
    }

    // --- Liasse dans un bilan de cabinet ----------------------------------------------------------------------------------------------------------

    [Fact]
    public void La_liasse_dans_un_bilan_de_33_pages_est_lue_comme_seule_sans_refus_des_glyphes_des_pages_du_cabinet()
    {
        var pdf = new LiasseFictive().Bilan();
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(pdf);
        // Contrôle positif : les pages du cabinet sont bien illisibles (sinon le test ne prouverait rien).
        Assert.Equal(Enumerable.Range(1, 18), extraction.PagesGlyphesNonResolus.Order());

        var r = MoteurLecture.Lire(extraction, [Descripteur()]);

        Assert.True(r.EstReconnu, r.Motif + " " + r.Message);
        var seule = Lire(new LiasseFictive());
        Assert.Equal(seule.Document!.Valeurs.Select(v => (v.PosteId, v.Valeur, v.Confiance)).ToArray(), r.Document!.Valeurs.Select(v => (v.PosteId, v.Valeur, v.Confiance)).ToArray());
        Assert.Equal(20, Valeur(r, 218).Page);
        Assert.Equal(22, Valeur(r, 420).Page);
    }

    [Fact]
    public void Les_libelles_pieges_des_autres_pages_ne_sont_jamais_pris()
    {
        var r = MoteurLecture.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(new LiasseFictive().Bilan()), [Descripteur()]);

        // 2033-D : « Terrains » 11 111 et « Constructions » 22 222 ; autres pages : « Dotations aux amortissements » 7 777 et 9 999 ; 2033-A : « Résultat de l'exercice ».
        Assert.Equal(18000m, Valeur(r, 420).Valeur);
        Assert.Equal(72000m, Valeur(r, 430).Valeur);
        Assert.Equal(1440m, Valeur(r, 522).Valeur);
        Assert.Equal(1440m, Valeur(r, 254).Valeur);
        Assert.DoesNotContain(r.Document!.Valeurs, v => v.Valeur is 11111m or 22222m or 7777m or 9999m or 95000m);
    }

    [Fact]
    public void Un_bilan_de_cabinet_sans_liasse_n_est_pas_reconnu_meme_avec_des_pages_illisibles()
    {
        var r = MoteurLecture.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(new LiasseFictive().Bilan(sansLiasse: true)), [Descripteur()]);

        Assert.Equal(MotifImport.DocumentNonReconnu, r.Motif);
    }

    // --- Police sans ToUnicode dans les pages de la liasse ----------------------------------------------------------------------------------------

    [Fact]
    public void Des_nombres_en_police_sans_ToUnicode_mais_aux_noms_de_glyphe_standard_sont_lus_par_le_repli_de_D55()
    {
        var r = Lire(new LiasseFictive().PdfChiffresSansUnicode(NomsDeGlyphes.Standard));

        Assert.True(r.EstReconnu, r.Motif + " " + r.Message);
        Assert.Equal(18000m, Valeur(r, 420).Valeur);
        Assert.Equal(1440m, Valeur(r, 522).Valeur);
        Assert.Equal(3240m, Valeur(r, 310).Valeur);
        Assert.Equal(NiveauConfiance.Lu, Valeur(r, 420).Confiance);
    }

    [Fact]
    public void Des_nombres_en_police_sans_ToUnicode_et_sans_nom_de_glyphe_sont_refuses_sans_rien_deviner()
    {
        var r = Lire(new LiasseFictive().PdfChiffresSansUnicode(NomsDeGlyphes.Absents));

        Assert.Equal(MotifImport.GlyphesIllisibles, r.Motif);
        Assert.Contains("saisissez les montants à la main", r.Message, StringComparison.Ordinal);
    }

    // --- Reconnaissance : pages logiques ---------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_document_sans_liasse_n_est_pas_reconnu()
    {
        var avis = PdfDeTest.PositionneWinAnsi([(40, 800, "AVIS D'IMPÔT 2026"), (40, 780, "Revenu fiscal de référence"), (300, 780, "42 000"), (40, 760, "Terrains"), (300, 760, "18 000")]);

        Assert.Equal(MotifImport.DocumentNonReconnu, Lire(avis).Motif);
    }

    [Fact]
    public void La_2033_B_seule_est_un_repere_d_identite_manquant()
    {
        var l = new LiasseFictive();

        Assert.Equal(MotifImport.RepereIdentiteManquant, Lire(PdfDeTest.PositionneWinAnsi([.. l.PageB()])).Motif);
        Assert.Equal(MotifImport.RepereIdentiteManquant, Lire(PdfDeTest.PositionneWinAnsi([.. l.PageC()])).Motif);
    }

    [Fact]
    public void Une_page_dont_un_seul_repere_manque_n_est_pas_retenue()
    {
        var l = new LiasseFictive();
        var sansEdition = l.PageB().Where(e => !e.Texte.StartsWith("DGFiP", StringComparison.Ordinal)).ToList();

        Assert.Equal(MotifImport.RepereIdentiteManquant, Lire(PdfDeTest.PositionneWinAnsi([.. sansEdition], [.. l.PageC()])).Motif);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Une_page_logique_trouvee_deux_fois_est_refusee_sans_choix_au_hasard(bool deuxiemeB)
    {
        var l = new LiasseFictive();
        var pdf = deuxiemeB
            ? PdfDeTest.PositionneWinAnsi([.. l.PageB()], [.. l.PageC()], [.. l.PageB()])
            : PdfDeTest.PositionneWinAnsi([.. l.PageB()], [.. l.PageC()], [.. l.PageC()]);

        var r = Lire(pdf);

        Assert.Equal(MotifImport.DocumentNonReconnu, r.Motif);
        Assert.Contains("plusieurs fois", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void L_ordre_des_pages_du_pdf_ne_change_pas_la_lecture()
    {
        var l = new LiasseFictive();

        var r = Lire(PdfDeTest.PositionneWinAnsi([.. l.PageC()], [.. l.PageB()]));

        Assert.Equal(18000m, Valeur(r, 420).Valeur);
        Assert.Equal(2, Valeur(r, 218).Page);
        Assert.Equal(1, Valeur(r, 420).Page);
    }

    // --- Millésime : édition du formulaire et année de clôture ------------------------------------------------------------------------------------

    [Theory]
    [InlineData("2025", "2026", "31/12/2025")]
    [InlineData("2026", "2025", "31/12/2025")]
    [InlineData("2026", "2026", "31/12/2024")]
    [InlineData("2026", "2026", "31/12/2026")]
    [InlineData("2025", "2025", "31/12/2024")]
    public void Une_autre_edition_ou_une_autre_annee_de_cloture_est_refusee_sans_lecture_partielle(string editionB, string editionC, string cloture)
    {
        var r = Lire(new LiasseFictive { EditionB = editionB, EditionC = editionC, Cloture = cloture });

        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Null(r.Document);
    }

    [Fact]
    public void L_edition_et_la_cloture_attendues_sont_acceptees_une_cloture_au_30_juin_2025_aussi()
    {
        Assert.True(Lire(new LiasseFictive { Cloture = "30/06/2025" }).EstReconnu);
    }

    [Theory]
    [InlineData("31/12/25")]
    [InlineData("2025")]
    [InlineData("31-12-2025")]
    [InlineData("31/12/20255")]
    [InlineData("")]
    public void Une_date_de_cloture_qui_n_est_pas_jj_mm_aaaa_est_refusee(string cloture)
    {
        Assert.Equal(MotifImport.MillesimeDifferent, Lire(new LiasseFictive { Cloture = cloture }).Motif);
    }

    [Fact]
    public void La_date_de_cloture_est_cherchee_sous_le_libelle_dans_une_tolerance_documentee()
    {
        var l = new LiasseFictive();
        var pageB = l.PageB();
        var date = pageB.Single(e => e.Texte == "31/12/2025");

        List<(double X, double Y, string Texte)> Avec(double x, double y) => [.. pageB.Where(e => e != date), (x, y, date.Texte)];
        ResultatLecture LireB(List<(double X, double Y, string Texte)> b) => Lire(PdfDeTest.PositionneWinAnsi([.. b], [.. l.PageC()]));

        // Contrôle positif : décalages dans la tolérance (11 points sous le libellé, 25 points à côté).
        Assert.True(LireB(Avec(date.X + 25, date.Y)).EstReconnu);
        Assert.True(LireB(Avec(date.X, 753 - 11)).EstReconnu);
        // Hors tolérance : plus de 12 points sous le libellé, ou loin à droite, ou au-dessus du libellé.
        Assert.Equal(MotifImport.MillesimeDifferent, LireB(Avec(date.X, 753 - 20)).Motif);
        Assert.Equal(MotifImport.MillesimeDifferent, LireB(Avec(date.X - 120, date.Y)).Motif);
        Assert.Equal(MotifImport.MillesimeDifferent, LireB(Avec(date.X, 761)).Motif);
    }

    // --- Code de ligne : confirmation, repli par la colonne, codes « dont » -----------------------------------------------------------------------

    [Fact]
    public void Un_code_de_ligne_absent_donne_la_valeur_de_la_colonne_a_verifier_en_2033_B()
    {
        var l = new LiasseFictive();
        l.CodesAbsents.Add(218);

        var v = Valeur(Lire(l), 218);

        Assert.Equal(7200m, v.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
        Assert.Contains("code de ligne", v.Motif, StringComparison.Ordinal);
        Assert.Contains("colonne", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_code_de_ligne_absent_donne_la_valeur_de_la_colonne_a_verifier_en_2033_C_et_le_poste_cible_reste_applicable()
    {
        var l = new LiasseFictive();
        l.CodesAbsents.Add(420);
        l.CodesAbsents.Add(522);

        var r = Lire(l);

        Assert.Equal(18000m, Valeur(r, 420).Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, 420).Confiance);
        Assert.Equal(1440m, Valeur(r, 522).Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, 522).Confiance);
        Assert.Equal(72000m, Valeur(r, 430).Valeur);
        Assert.Equal(NiveauConfiance.Lu, Valeur(r, 430).Confiance);
    }

    [Fact]
    public void Un_code_illisible_en_2033_B_donne_la_valeur_de_la_colonne_a_verifier()
    {
        var l = new LiasseFictive();
        l.CodesRemplaces[218] = "2l8";

        var v = Valeur(Lire(l), 218);

        Assert.Equal(7200m, v.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
    }

    [Fact]
    public void Un_code_illisible_en_2033_C_n_est_pas_devine_la_valeur_est_non_trouvee()
    {
        // Limite documentée (D56) : un code de la 2033-C qui garde des chiffres sans être lisible occupe la même colonne que le montant (égalité de distance) ; rien n'est retenu.
        var l = new LiasseFictive();
        l.CodesRemplaces[420] = "4l0";

        var v = Valeur(Lire(l), 420);

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
    }

    [Fact]
    public void Un_autre_code_a_la_place_du_code_attendu_rend_la_valeur_non_trouvee()
    {
        var l = new LiasseFictive();
        l.CodesRemplaces[218] = "214";

        var v = Valeur(Lire(l), 218);

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Contains("autre code", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_code_dont_n_est_jamais_pris_pour_le_montant_ni_un_montant_dont_pour_celui_de_la_ligne()
    {
        var l = new LiasseFictive { MontantsDont = true };

        var r = Lire(l);

        Assert.Equal(7200m, Valeur(r, 218).Valeur);
        Assert.Equal(NiveauConfiance.Lu, Valeur(r, 218).Confiance);
        Assert.Equal(700m, Valeur(r, 244).Valeur);
        Assert.Equal(1440m, Valeur(r, 254).Valeur);
        Assert.DoesNotContain(r.Document!.Valeurs, v => v.Valeur is 217m or 243m or 255m or 259m or 260m or 209m or 215m or 5555m);
    }

    [Fact]
    public void Un_code_dont_n_est_pas_non_plus_pris_pour_le_montant_quand_le_code_de_ligne_est_absent()
    {
        var l = new LiasseFictive { MontantsDont = true };
        l.CodesAbsents.UnionWith([218, 244]);

        var r = Lire(l);

        Assert.Equal(7200m, Valeur(r, 218).Valeur);
        Assert.Equal(700m, Valeur(r, 244).Valeur);
        Assert.All([218, 244], c => Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, c).Confiance));
    }

    [Fact]
    public void Entre_deux_lignes_du_meme_libelle_celle_qui_porte_le_code_est_retenue()
    {
        // Piège : « Dotations aux amortissements excédentaires » (cadre B de la 2033-B, code 312, 450) porte le libellé de la ligne 254.
        var v = Valeur(Lire(new LiasseFictive()), 254);

        Assert.Equal(1440m, v.Valeur);
        Assert.Equal(NiveauConfiance.Lu, v.Confiance);
    }

    [Fact]
    public void Plusieurs_lignes_du_meme_libelle_dont_aucune_ne_porte_le_code_sont_ambigues()
    {
        var l = new LiasseFictive();
        l.CodesAbsents.Add(254);

        var v = Valeur(Lire(l), 254);

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Contains("ambigu", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_case_vide_de_la_2033_C_n_est_pas_comblee_par_le_code_de_la_colonne_suivante()
    {
        var l = new LiasseFictive();
        l.C[420] = string.Empty;

        var v = Valeur(Lire(l), 420);

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.NotEqual(422m, v.Valeur);
    }

    // --- Retour de revue : code de la case suivante, montants égaux à un code, zéro conditionnel, pages explicites --------------------------------

    [Theory]
    [InlineData(420, 426, "18 422", 18, 18422)]
    [InlineData(430, 436, "72 432", 72, 72432)]
    public void Un_dernier_groupe_egal_au_code_de_la_case_suivante_rend_le_poste_ambigu_sans_valeur_lue(int code, int fin, string montant, int coupeAuPremier, int coupeAuDernier)
    {
        var l = new LiasseFictive();
        l.C[code] = montant;
        l.C[fin] = montant;

        var v = Valeur(Lire(l), code);

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Contains((decimal)coupeAuPremier, v.Candidats);
        Assert.Contains((decimal)coupeAuDernier, v.Candidats);
    }

    [Fact]
    public void Le_meme_motif_en_repli_par_la_colonne_reste_ambigu()
    {
        var l = new LiasseFictive();
        l.C[420] = "18 422";
        l.CodesAbsents.Add(420);

        var v = Valeur(Lire(l), 420);

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
    }

    [Fact]
    public void Une_case_de_debut_a_zero_suivie_du_code_reste_lue()
    {
        var l = new LiasseFictive();
        l.C[420] = "0";
        l.C[426] = "0";

        var v = Valeur(Lire(l), 420);

        Assert.Equal(0m, v.Valeur);
        Assert.Equal(NiveauConfiance.Lu, v.Confiance);
    }

    [Fact]
    public void Un_code_suivant_absent_alors_que_d_autres_montants_suivent_rend_le_poste_ambigu()
    {
        var l = new LiasseFictive();
        l.CodesAbsents.Add(422);

        var v = Valeur(Lire(l), 420);

        Assert.Null(v.Valeur);
        Assert.Contains("ambigu", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_cases_du_cadre_I_donnent_aux_postes_420_et_430_un_controle_de_mouvement()
    {
        var r = Lire(new LiasseFictive());

        var c426 = r.Document!.Controles.Single(c => c.Id == "c-426-mouvement");
        var c436 = r.Document.Controles.Single(c => c.Id == "c-436-mouvement");

        Assert.True(c426.Reussi && c436.Reussi);
        Assert.Contains(c426.Termes, t => t.PosteId == "c-420");
        Assert.Contains(c436.Termes, t => t.PosteId == "c-430");
        Assert.Equal(2m, c426.Tolerance);
    }

    [Fact]
    public void Un_montant_faux_du_cadre_I_met_en_echec_le_controle_et_le_poste_cible_a_verifier()
    {
        var l = new LiasseFictive();
        l.C[426] = "19 000";

        var r = Lire(l);

        Assert.False(r.Document!.Controles.Single(c => c.Id == "c-426-mouvement").Reussi);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, 420).Confiance);
    }

    [Theory]
    [InlineData(294, "300")]
    [InlineData(218, "217")]
    public void Un_montant_d_un_seul_jeton_egal_a_un_code_du_formulaire_n_est_pas_retenu(int ligne, string montant)
    {
        // Limite documentée (D56) : un montant de 300 € à côté de la ligne 294, ou égal à un code « dont », ne se distingue pas d'un code ; aucune valeur plutôt qu'une valeur fausse.
        var l = new LiasseFictive();
        l.B[ligne] = montant;

        var v = Valeur(Lire(l), ligne);

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
    }

    [Fact]
    public void Un_zero_de_case_vide_est_a_verifier_quand_un_montant_non_rattache_est_a_proximite()
    {
        var l = new LiasseFictive();
        l.Parasites.Add((527, 729.5, "1 999"));

        var r = Lire(l);

        Assert.Equal(0m, Valeur(r, 210).Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, 210).Confiance);
        Assert.Contains("non rattaché", Valeur(r, 210).Motif, StringComparison.Ordinal);
        // Une ligne à plus de 12 points du montant égaré reste « lu » (contrôle positif).
        Assert.Equal(NiveauConfiance.Lu, Valeur(r, 224).Confiance);
    }

    [Fact]
    public void Avec_un_descripteur_a_pages_le_refus_des_glyphes_porte_sur_les_pages_retenues_meme_si_des_pages_utiles_sont_passees()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(new LiasseFictive().PdfChiffresSansUnicode(NomsDeGlyphes.Absents));

        var r = MoteurLecture.Lire(extraction, [Descripteur()], new HashSet<int> { 99 });

        Assert.Equal(MotifImport.GlyphesIllisibles, r.Motif);
    }

    [Theory]
    [InlineData("31/02/2025")]
    [InlineData("00/12/2025")]
    [InlineData("31/13/2025")]
    public void Une_date_de_cloture_qui_n_existe_pas_est_refusee(string cloture)
    {
        Assert.Equal(MotifImport.MillesimeDifferent, Lire(new LiasseFictive { Cloture = cloture }).Motif);
    }

    // --- Sections : cadre I et cadre II ----------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_cadres_I_et_II_de_la_2033_C_ne_sont_jamais_confondus_ni_le_cadre_III()
    {
        var r = Lire(new LiasseFictive());

        // « Terrains » : 18 000 au cadre I (420), 0 au cadre II (510), 12 345 au cadre III (640, non lu) ; « Constructions » : 72 000 (430) et 3 960 (520).
        Assert.Equal(18000m, Valeur(r, 420).Valeur);
        Assert.Equal(0m, Valeur(r, 510).Valeur);
        Assert.Equal(72000m, Valeur(r, 430).Valeur);
        Assert.Equal(3960m, Valeur(r, 520).Valeur);
        Assert.DoesNotContain(r.Document!.Valeurs, v => v.Valeur == 12345m);
    }

    [Fact]
    public void Une_section_borne_la_recherche_du_libelle_sans_code_au_cadre_voulu()
    {
        // Sans le code de ligne, « Terrains » apparaît au cadre I, au cadre II et au cadre III (piège). La section du cadre I écarte les deux autres ; celle du cadre II, qui court jusqu'en bas de page, garde le cadre III : ambigu.
        var l = new LiasseFictive();
        l.CodesAbsents.UnionWith([420, 510]);

        var r = Lire(l);

        Assert.Equal(18000m, Valeur(r, 420).Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, 420).Confiance);
        Assert.Null(Valeur(r, 510).Valeur);
        Assert.Contains("ambigu", Valeur(r, 510).Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_section_introuvable_rend_ses_postes_non_trouves_sans_toucher_aux_autres_pages()
    {
        // Sans le « II » du cadre II, ni le début du cadre II ni la fin du cadre I ne sont repérables : rien n'est deviné pour les postes de la 2033-C.
        var l = new LiasseFictive();
        var pageC = l.PageC().Where(e => e.Texte != "II").ToList();

        var r = Lire(PdfDeTest.PositionneWinAnsi([.. l.PageB()], [.. pageC]));

        Assert.Equal(7200m, Valeur(r, 218).Valeur);
        foreach (var code in new[] { 420, 522 })
        {
            var v = Valeur(r, code);
            Assert.Null(v.Valeur);
            Assert.Contains("section", v.Motif, StringComparison.Ordinal);
        }
    }

    // --- Contrôles ------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_montant_faux_met_en_echec_les_controles_concernes_et_leurs_lignes_a_verifier_sans_toucher_aux_autres()
    {
        var l = new LiasseFictive();
        l.B[242] = "9 200";

        var r = Lire(l);

        var echec = r.Document!.Controles.Single(c => c.Id == "b-264-somme");
        Assert.True(echec.Evaluable);
        Assert.False(echec.Reussi);
        Assert.Equal(11340m, echec.SommeTermes);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, 242).Confiance);
        Assert.Contains("contrôle de cohérence en échec", Valeur(r, 242).Motif, StringComparison.Ordinal);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, 264).Confiance);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, 244).Confiance);
        Assert.Equal(NiveauConfiance.Lu, Valeur(r, 218).Confiance);
        Assert.Equal(NiveauConfiance.Lu, Valeur(r, 420).Confiance);
        Assert.Equal(9200m, Valeur(r, 242).Valeur);
    }

    [Fact]
    public void Un_montant_faux_du_cadre_II_met_le_poste_cible_a_verifier()
    {
        var l = new LiasseFictive();
        l.C[522] = "1 500";

        var r = Lire(l);

        Assert.Equal(1500m, Valeur(r, 522).Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, 522).Confiance);
        Assert.False(r.Document!.Controles.Single(c => c.Id == "c-526-mouvement").Reussi);
        Assert.Equal(NiveauConfiance.Lu, Valeur(r, 430).Confiance);
    }

    [Theory]
    [InlineData("3 061", true)]
    [InlineData("3 066", true)]
    [InlineData("3 067", false)]
    [InlineData("3 054", true)]
    [InlineData("3 053", false)]
    public void L_ecart_d_arrondi_est_tolere_jusqu_a_la_moitie_du_nombre_de_termes_plus_un_arrondi_a_l_entier_inferieur(string total, bool reussi)
    {
        // 264 = onze termes : tolérance ⌊(11 + 1) / 2⌋ = 6 € (somme des termes : 3 060).
        var l = new LiasseFictive();
        l.B[264] = total;

        var c = Lire(l).Document!.Controles.Single(x => x.Id == "b-264-somme");

        Assert.Equal(reussi, c.Reussi);
        Assert.Equal(6m, c.Tolerance);
    }

    [Fact]
    public void Le_controle_de_difference_a_deux_termes_tolere_un_euro()
    {
        var l = new LiasseFictive();
        l.B[270] = "4 139";
        var proche = Lire(l).Document!.Controles.Single(x => x.Id == "b-270-difference");
        l.B[270] = "4 138";
        var loin = Lire(l).Document!.Controles.Single(x => x.Id == "b-270-difference");

        Assert.True(proche.Reussi);
        Assert.False(loin.Reussi);
    }

    [Fact]
    public void Le_controle_informatif_en_echec_met_les_deux_postes_a_verifier_sans_autre_effet()
    {
        // 254 = 1 500 et 572 = 1 440 : seul le contrôle informatif échoue (les autres contrôles de la 2033-B sont rendus cohérents).
        var l = new LiasseFictive();
        l.B[254] = "1 500";
        l.B[264] = "3 120";
        l.B[270] = "4 080";
        l.B[310] = "3 180";

        var r = Lire(l);

        var informatif = r.Document!.Controles.Single(c => c.Id == "c-572-egal-b-254");
        Assert.False(informatif.Reussi);
        Assert.All(r.Document.Controles.Where(c => c != informatif), c => Assert.True(c.Reussi, c.Id));
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, 254).Confiance);
        Assert.Contains("informatif", Valeur(r, 254).Motif, StringComparison.Ordinal);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, 572).Confiance);
        // Le poste cible 522 n'est pas dans le contrôle informatif : il reste lu.
        Assert.Equal(NiveauConfiance.Lu, Valeur(r, 522).Confiance);
        Assert.Equal(1500m, Valeur(r, 254).Valeur);
    }

    [Fact]
    public void Le_controle_informatif_non_evaluable_est_ignore()
    {
        var l = new LiasseFictive();
        l.CodesAbsents.Add(572);
        l.CodesAbsents.Add(254);

        var r = Lire(l);

        // Les valeurs sont lues par colonne (à vérifier pour cette raison seulement) : aucun motif de contrôle informatif.
        Assert.DoesNotContain("informatif", Valeur(r, 572).Motif ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_terme_manquant_rend_le_controle_non_evaluable_et_ses_lignes_a_verifier()
    {
        var l = new LiasseFictive();
        l.CodesRemplaces[242] = "214";

        var r = Lire(l);

        Assert.False(r.Document!.Controles.Single(c => c.Id == "b-264-somme").Evaluable);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, 244).Confiance);
        Assert.Contains("non évaluable", Valeur(r, 244).Motif, StringComparison.Ordinal);
    }

    // --- Descripteur ------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Le_descripteur_est_inscrit_au_registre_avec_son_titre_son_module_et_ses_pages()
    {
        var d = Descripteur();

        Assert.Equal("Liasse fiscale 2033 (tableaux 2033-B et 2033-C), exercice clos en 2025", d.Titre);
        Assert.Equal(1, d.Version);
        Assert.Equal(ModuleCible.LocationMeublee, d.Module);
        Assert.Equal(["2033-B", "2033-C"], d.Pages.Select(p => p.Id).ToArray());
        Assert.Equal(2025, d.Millesime.AnneeRevenus);
        Assert.Equal(3, d.Millesime.Verifications.Count);
    }

    [Fact]
    public void Le_descripteur_a_quatre_postes_cibles_et_les_autres_sont_de_controle_seul()
    {
        var d = Descripteur();

        Assert.Equal(
            [("c-420", "lmnp.terrain.valeurOrigine"), ("c-430", "lmnp.construction.valeurOrigine"), ("c-522", "lmnp.construction.dotationAnneePleine"), ("c-570", "lmnp.bien.cumulComptable")],
            d.Postes.Where(p => p.ChampCible is not null).Select(p => (p.Id, p.ChampCible!)).ToArray());
        Assert.InRange(d.Postes.Count, 40, LecteurDescripteur.MaxPostes);
    }

    [Fact]
    public void Aucun_code_dont_n_est_un_code_de_poste_et_chaque_poste_cite_son_code_et_sa_source()
    {
        var d = Descripteur();

        var dont = new[] { "209", "215", "217", "243", "380", "255", "259", "260" };
        Assert.DoesNotContain(d.Postes, p => dont.Contains(p.Regle.Parametre));
        Assert.All(d.Postes, p => Assert.Equal(TypeRegle.CodeDeLigne, p.Regle.Type));
        Assert.All(d.Postes, p => Assert.False(string.IsNullOrWhiteSpace(p.Regle.Colonne)));
        Assert.All(d.Postes.SelectMany(p => p.Synonymes), s => Assert.Equal("2026-12-07", s.Date));
        Assert.All(d.Postes.SelectMany(p => p.Synonymes).Where(s => s.Origine == OrigineSynonyme.Officiel), s => Assert.Contains("15948*08", s.Reference, StringComparison.Ordinal));
        Assert.Equal(d.Postes.Count, d.Postes.Select(p => p.Regle.Parametre).Distinct().Count());
    }

    [Fact]
    public void Les_ecarts_constates_sur_l_empreinte_sont_des_synonymes_constates_et_non_officiels()
    {
        var d = Descripteur();

        var constates = d.Postes.SelectMany(p => p.Synonymes.Where(s => s.Origine == OrigineSynonyme.ConstateSurEmpreinte).Select(s => (p.Id, s.Libelle))).ToList();

        Assert.Contains(("b-310", "Bénéfice ou perte"), constates);
        Assert.Contains(("c-540", "Installations générales, aménagements divers"), constates);
    }
}
