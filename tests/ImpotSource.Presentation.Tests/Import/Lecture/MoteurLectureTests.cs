using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.Lecture.DocumentDemo;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>Moteur de lecture commun (J36) : reconnaissance, millésime, repérage par synonymes normalisés, association du montant, ambiguïté, confiance, contrôles, refus.</summary>
public class MoteurLectureTests
{
    // --- Document reconnu et normalisation ------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Le_document_de_demonstration_est_reconnu_avec_son_millesime_et_toutes_ses_valeurs()
    {
        var r = Lire(Elements());

        Assert.True(r.EstReconnu, r.Message);
        Assert.Null(r.Motif);
        Assert.Equal("releve-demo", r.Document!.Descripteur.Id);
        Assert.Equal(2025, r.Document.Millesime);
        Assert.Equal(["salaires", "pensions", "salaires-conjoint", "total", "frais-reels"], r.Document.Valeurs.Select(v => v.PosteId).ToArray());
        Assert.Equal(["1AJ", "1AS", "1BJ", "2DC", "1AK"], r.Document.Valeurs.Select(v => v.ChampCible!).ToArray());
    }

    [Fact]
    public void Les_libelles_lus_sont_normalises_comme_les_synonymes_casse_accents_renvois_et_ponctuation()
    {
        var elements = Elements(
            titre: "Relevé de démonstration ImpotSource*",
            foyer: "FOYER   FICTIF :",
            annee: "ANNEE DES REVENUS : 2025",
            libelleSalaires: "SALAIRES ET TRAITEMENTS (*) :");

        var r = Lire(elements);

        Assert.Equal(42000.00m, Valeur(r, "salaires").Valeur);
    }

    [Fact]
    public void Les_mots_sont_lus_quel_que_soit_leur_ordre_dans_la_liste()
    {
        var mots = Mots(Elements()).Reverse().ToList();

        var r = MoteurLecture.Lire(mots, [Descripteur()]);

        Assert.Equal(42000.00m, Valeur(r, "salaires").Valeur);
        Assert.Equal(12000m, Valeur(r, "pensions").Valeur);
    }

    // --- Règle « même ligne » -------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Meme_ligne_premier_montant_a_droite_du_libelle_en_ignorant_points_de_conduite_et_signe_euro()
    {
        var v = Valeur(Lire(Elements()), "salaires");

        Assert.Equal(42000.00m, v.Valeur);
        Assert.Equal("Salaires et traitements", v.LibelleSource);
        Assert.Equal(1, v.Page);
        Assert.Empty(v.Candidats);
    }

    [Fact]
    public void Meme_ligne_les_montants_a_gauche_du_libelle_et_sur_une_autre_ligne_sont_ignores()
    {
        var elements = Elements();
        elements.Add((10, 700, "999"));
        elements.Add((300, 712, "555"));

        Assert.Equal(42000.00m, Valeur(Lire(elements), "salaires").Valeur);
    }

    [Fact]
    public void Meme_ligne_un_ecart_vertical_dans_la_tolerance_de_D35_reste_sur_la_meme_ligne()
    {
        var elements = Elements();
        elements.RemoveAll(e => e.Texte == "42 000,00 €");
        elements.Add((300, 698.5, "7 777"));

        Assert.Equal(7777m, Valeur(Lire(elements), "salaires").Valeur);
    }

    [Fact]
    public void Meme_ligne_un_ecart_vertical_au_dela_de_la_tolerance_n_est_pas_la_meme_ligne()
    {
        var elements = Elements();
        elements.RemoveAll(e => e.Texte == "42 000,00 €");
        elements.Add((300, 694, "7 777"));

        var v = Valeur(Lire(elements), "salaires");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
    }

    [Fact]
    public void Meme_ligne_un_nombre_aux_chiffres_separes_par_une_espace_insecable_fine_est_lu()
    {
        var elements = Elements(salaires: "42 000,00 €");

        Assert.Equal(42000.00m, Valeur(Lire(elements), "salaires").Valeur);
    }

    [Fact]
    public void Meme_ligne_un_nombre_entre_parentheses_est_negatif()
    {
        var elements = Elements(salaires: "(1 234,50)");

        Assert.Equal(-1234.50m, Valeur(Lire(elements), "salaires").Valeur);
    }

    [Fact]
    public void Meme_ligne_un_texte_a_chiffres_qui_n_est_pas_un_nombre_rend_la_valeur_illisible_sans_la_deviner()
    {
        var elements = Elements(salaires: "12a3");

        var v = Valeur(Lire(elements), "salaires");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Contains("illisible", v.Motif, StringComparison.Ordinal);
    }

    // --- Glyphes non résolus (J37, D55) ---------------------------------------------------------------------------------------------------------

    private const string Inconnus = "\uFFFD\uFFFD";

    private static List<MotPositionne> LigneSalaires(params MotPositionne[] suite)
    {
        var mots = MotsDeBase();
        mots.AddRange([Mot(10, 600, "Salaires"), Mot(60, 600, "et"), Mot(75, 600, "traitements"), Mot(10, 500, "Frais"), Mot(40, 500, "réels"), Mot(150, 500, "100")]);
        mots.AddRange(suite);
        return mots;
    }

    [Fact]
    public void Un_mot_non_resolu_n_est_jamais_saute_comme_un_jeton_sans_chiffre()
    {
        // Libellé, mot non résolu, puis un montant lisible plus loin sur la ligne : le montant lisible n'est pas retenu.
        var v = Valeur(MoteurLecture.Lire(LigneSalaires(Mot(150, 600, Inconnus), Mot(300, 600, "5000")), [Descripteur()]), "salaires");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Contains("illisible", v.Motif, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("12\uFFFD5")]
    [InlineData("\uFFFD")]
    [InlineData("\uFFFD,00")]
    public void Un_nombre_contenant_un_glyphe_non_resolu_est_illisible(string texte)
    {
        var v = Valeur(MoteurLecture.Lire(LigneSalaires(Mot(150, 600, texte)), [Descripteur()]), "salaires");

        Assert.Null(v.Valeur);
        Assert.Contains("illisible", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_mot_non_resolu_colle_au_nombre_lu_rend_le_montant_illisible_car_il_peut_en_etre_la_suite()
    {
        // « 12 » suivi, sans espace, d'un mot non résolu : « 12 » est peut-être le début de « 12 345 ».
        var v = Valeur(MoteurLecture.Lire(LigneSalaires(Mot(150, 600, "12"), Mot(162, 600, Inconnus)), [Descripteur()]), "salaires");

        Assert.Null(v.Valeur);
        Assert.Contains("illisible", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_mot_non_resolu_eloigne_du_nombre_lu_ne_change_rien()
    {
        var v = Valeur(MoteurLecture.Lire(LigneSalaires(Mot(150, 600, "12"), Mot(400, 600, Inconnus)), [Descripteur()]), "salaires");

        Assert.Equal(12m, v.Valeur);
    }

    [Fact]
    public void Le_refus_des_glyphes_non_resolus_concerne_les_pages_utiles_seulement_quand_elles_sont_connues()
    {
        var extraction = new ExtractionMots(LigneSalaires(Mot(150, 600, "5000")), [2]);

        var tout = MoteurLecture.Lire(extraction, [Descripteur()]);
        var pageUtile = MoteurLecture.Lire(extraction, [Descripteur()], new HashSet<int> { 1 });
        var pageNonResolue = MoteurLecture.Lire(extraction, [Descripteur()], new HashSet<int> { 1, 2 });

        Assert.Equal(MotifImport.GlyphesIllisibles, tout.Motif);
        Assert.Contains("saisissez les montants à la main", tout.Message, StringComparison.Ordinal);
        Assert.Equal(MotifImport.GlyphesIllisibles, pageNonResolue.Motif);
        Assert.Equal(5000m, Valeur(pageUtile, "salaires").Valeur);
    }

    [Fact]
    public void Sans_glyphe_non_resolu_la_lecture_d_une_extraction_est_celle_des_mots()
    {
        var r = MoteurLecture.Lire(new ExtractionMots(LigneSalaires(Mot(150, 600, "5000")), []), [Descripteur()]);

        Assert.Equal(5000m, Valeur(r, "salaires").Valeur);
    }

    [Fact]
    public void Controle_positif_sans_glyphe_non_resolu_le_montant_est_lu()
    {
        var v = Valeur(MoteurLecture.Lire(LigneSalaires(Mot(150, 600, "5000")), [Descripteur()]), "salaires");

        Assert.Equal(5000m, v.Valeur);
    }

    [Fact]
    public void Meme_ligne_sans_montant_le_poste_n_est_pas_trouve_avec_son_motif()
    {
        var elements = Elements();
        elements.RemoveAll(e => e.Texte == "42 000,00 €");

        var v = Valeur(Lire(elements), "salaires");

        Assert.Null(v.Valeur);
        Assert.Contains("aucun montant", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_poste_dont_le_libelle_est_absent_n_est_pas_trouve_et_rien_n_est_deduit()
    {
        var v = Valeur(Lire(Elements()), "frais-reels");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Equal(0, v.Page);
        Assert.Equal(string.Empty, v.LibelleSource);
        Assert.Contains("libellé non trouvé", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void La_page_du_repere_est_celle_de_la_valeur()
    {
        var mots = Mots(Elements()).Select(m => m with { Page = 2 }).ToList();

        var v = Valeur(MoteurLecture.Lire(mots, [Descripteur()]), "salaires");

        Assert.Equal(2, v.Page);
    }

    [Fact]
    public void Le_libelle_source_est_le_repere_tel_que_lu_et_tronque_a_40_caracteres()
    {
        var long_ = "Salaires et traitements perçus au titre de l'exercice par le déclarant";
        var descripteur = DescripteurAvecSynonymeSalaires(long_);
        var elements = Elements(libelleSalaires: long_);
        elements.RemoveAll(e => e.Texte == "42 000,00 €");
        elements.Add((470, 700, "42 000,00 €"));

        var v = Valeur(Lire(elements, descripteur), "salaires");

        Assert.Equal(42000.00m, v.Valeur);
        Assert.Equal(40, v.LibelleSource.Length);
        Assert.StartsWith("Salaires et traitements perçus", v.LibelleSource, StringComparison.Ordinal);
    }

    // --- Règle « colonne » ----------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Colonne_le_montant_est_celui_aligne_sous_l_en_tete_designe_et_non_celui_de_l_exercice_precedent()
    {
        var v = Valeur(Lire(Elements()), "pensions");

        Assert.Equal(12000m, v.Valeur);
        Assert.Equal("Pensions et retraites", v.LibelleSource);
    }

    [Fact]
    public void Colonne_si_les_colonnes_sont_inversees_le_montant_suit_l_en_tete()
    {
        var elements = Elements();
        elements.RemoveAll(e => e.Texte is "Exercice N" or "Exercice N-1");
        elements.Add((400, 740, "Exercice N"));
        elements.Add((300, 740, "Exercice N-1"));

        Assert.Equal(11000m, Valeur(Lire(elements), "pensions").Valeur);
    }

    [Fact]
    public void Colonne_sans_l_en_tete_designe_le_poste_n_est_pas_trouve()
    {
        var elements = Elements();
        elements.RemoveAll(e => e.Texte == "Exercice N");

        var v = Valeur(Lire(elements), "pensions");

        Assert.Null(v.Valeur);
        Assert.Contains("en-tête", v.Motif, StringComparison.Ordinal);
    }

    private static List<MotPositionne> TableauColonne(double xSecondMontant)
    {
        var mots = new List<MotPositionne>
        {
            Mot(10, 500, "Pensions"), Mot(54, 500, "et"), Mot(68, 500, "retraites"),
            Mot(150, 500, "100"), Mot(xSecondMontant, 500, "200"),
            Mot(200, 540, "Exercice"), Mot(245, 540, "N"),
        };
        mots.AddRange(MotsDeBase());
        return mots;
    }

    private static List<MotPositionne> MotsDeBase() =>
    [
        Mot(10, 800, "RELEVÉ"), Mot(60, 800, "DE"), Mot(80, 800, "DÉMONSTRATION"), Mot(150, 800, "IMPOTSOURCE"),
        Mot(10, 786, "Foyer"), Mot(50, 786, "fictif"),
        Mot(10, 772, "Année"), Mot(50, 772, "des"), Mot(70, 772, "revenus"), Mot(110, 772, ":"), Mot(120, 772, "2025"),
    ];

    [Fact]
    public void Colonne_deux_montants_a_egale_distance_de_l_en_tete_sont_ambigus_et_aucun_n_est_retenu()
    {
        var v = Valeur(MoteurLecture.Lire(TableauColonne(285), [Descripteur()]), "pensions");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Equal([100m, 200m], v.Candidats.OrderBy(c => c).ToArray());
        Assert.Contains("ambigu", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Colonne_le_montant_le_plus_proche_de_l_en_tete_est_retenu_quand_les_distances_different()
    {
        var v = Valeur(MoteurLecture.Lire(TableauColonne(290), [Descripteur()]), "pensions");

        Assert.Equal(100m, v.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
    }

    [Fact]
    public void Colonne_un_montant_hors_de_la_fenetre_de_D38_n_est_pas_associe()
    {
        var v = Valeur(MoteurLecture.Lire(TableauColonne(400), [Descripteur()]), "pensions");

        Assert.Equal(100m, v.Valeur);
        var seul = TableauColonne(400);
        seul.RemoveAll(m => m.Texte == "100");
        seul.AddRange([Mot(10, 600, "Salaires"), Mot(60, 600, "et"), Mot(75, 600, "traitements"), Mot(150, 600, "5000")]);
        Assert.Null(Valeur(MoteurLecture.Lire(seul, [Descripteur()]), "pensions").Valeur);
    }

    // --- Règle « code de ligne » ----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Code_de_ligne_le_montant_est_celui_qui_suit_le_code_et_non_un_nombre_du_libelle()
    {
        var v = Valeur(Lire(Elements()), "salaires-conjoint");

        Assert.Equal(18500m, v.Valeur);
    }

    [Fact]
    public void Code_de_ligne_absent_de_la_ligne_le_poste_n_est_pas_trouve()
    {
        var elements = Elements();
        elements.RemoveAll(e => e.Texte.StartsWith("Salaires du conjoint", StringComparison.Ordinal));
        elements.Add((40, 660, "Salaires du conjoint"));

        var v = Valeur(Lire(elements), "salaires-conjoint");

        Assert.Null(v.Valeur);
        Assert.Contains("code de ligne", v.Motif, StringComparison.Ordinal);
    }

    // --- Ambiguïté ------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Deux_occurrences_du_repere_aux_montants_differents_sont_ambigues_avec_leurs_deux_candidats()
    {
        var elements = Elements();
        elements.Add((40, 600, "Salaires et traitements"));
        elements.Add((300, 600, "43 000"));

        var v = Valeur(Lire(elements), "salaires");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Equal([42000.00m, 43000m], v.Candidats.OrderBy(c => c).ToArray());
    }

    [Fact]
    public void Deux_occurrences_du_repere_au_meme_montant_ne_sont_pas_ambigues()
    {
        var elements = Elements();
        elements.Add((40, 600, "Salaires et traitements"));
        elements.Add((300, 600, "42 000,00"));

        var v = Valeur(Lire(elements), "salaires");

        Assert.Equal(42000.00m, v.Valeur);
    }

    [Fact]
    public void Une_occurrence_lisible_et_une_occurrence_illisible_sont_ambigues()
    {
        var elements = Elements();
        elements.Add((40, 600, "Salaires et traitements"));
        elements.Add((300, 600, "12a3"));

        var v = Valeur(Lire(elements), "salaires");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
    }

    [Fact]
    public void Une_occurrence_sans_montant_est_ignoree_quand_une_autre_porte_la_valeur()
    {
        var elements = Elements();
        elements.Add((40, 600, "Salaires et traitements"));

        Assert.Equal(42000.00m, Valeur(Lire(elements), "salaires").Valeur);
    }

    [Fact]
    public void Un_libelle_inclus_dans_un_libelle_plus_long_d_un_autre_poste_n_est_pas_compte_deux_fois()
    {
        var descripteur = DescripteurAvecSynonymeSalaires("Total");
        var elements = Elements(libelleSalaires: "Total");

        var r = Lire(elements, descripteur);

        // « Total général » appartient au poste « total » : le synonyme « Total » du poste salaires ne doit pas le capter.
        Assert.Equal(72500m, Valeur(r, "total").Valeur);
        Assert.Equal(42000.00m, Valeur(r, "salaires").Valeur);
    }

    // --- Confiance ------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Synonyme_officiel_meme_ligne_et_controle_reussi_donne_lu()
    {
        var v = Valeur(Lire(Elements()), "salaires");

        Assert.Equal(NiveauConfiance.Lu, v.Confiance);
        Assert.Null(v.Motif);
    }

    [Fact]
    public void Synonyme_officiel_code_de_ligne_et_controle_reussi_donne_lu()
    {
        Assert.Equal(NiveauConfiance.Lu, Valeur(Lire(Elements()), "salaires-conjoint").Confiance);
    }

    [Fact]
    public void Une_association_par_colonne_donne_a_verifier_meme_avec_un_synonyme_officiel()
    {
        var v = Valeur(Lire(Elements()), "pensions");

        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
        Assert.Contains("colonne", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_synonyme_de_cabinet_donne_a_verifier()
    {
        var v = Valeur(Lire(Elements(libelleSalaires: "Total des salaires")), "salaires");

        Assert.Equal(42000.00m, v.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
        Assert.Contains("synonyme", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_synonyme_constate_sur_empreinte_donne_a_verifier()
    {
        var v = Valeur(Lire(Elements()), "total");

        Assert.Equal(72500m, v.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
    }

    // --- Contrôles de cohérence -----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_controle_reussi_est_rapporte_avec_ses_termes()
    {
        var c = Assert.Single(Lire(Elements()).Document!.Controles);

        Assert.Equal("total-egal-somme", c.Id);
        Assert.True(c.Evaluable);
        Assert.True(c.Reussi);
        Assert.Equal(72500m, c.SommeTermes);
        Assert.Equal(new TermeControle("total", 72500m), c.Total);
        Assert.Equal(["salaires", "pensions", "salaires-conjoint"], c.Termes.Select(t => t.PosteId).ToArray());
        Assert.Equal([42000.00m, 12000m, 18500m], c.Termes.Select(t => t.Valeur).ToArray());
    }

    [Fact]
    public void Un_controle_en_echec_abaisse_la_confiance_sans_rien_corriger()
    {
        var r = Lire(Elements(total: "72 600"));

        var c = Assert.Single(r.Document!.Controles);
        Assert.True(c.Evaluable);
        Assert.False(c.Reussi);
        Assert.Equal(72500m, c.SommeTermes);
        Assert.Equal(72600m, c.Total.Valeur);
        var salaires = Valeur(r, "salaires");
        Assert.Equal(42000.00m, salaires.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, salaires.Confiance);
        Assert.Contains("contrôle de cohérence en échec : Total du relevé (poste de contrôle de démonstration)", salaires.Motif, StringComparison.Ordinal);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, "salaires-conjoint").Confiance);
        Assert.Equal(72600m, Valeur(r, "total").Valeur);
    }

    [Fact]
    public void Un_controle_dont_un_terme_manque_est_non_evaluable_et_les_valeurs_passent_a_verifier()
    {
        var elements = Elements();
        elements.RemoveAll(e => e.Texte == "72 500");

        var r = Lire(elements);

        var c = Assert.Single(r.Document!.Controles);
        Assert.False(c.Evaluable);
        Assert.False(c.Reussi);
        Assert.Null(c.SommeTermes);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, "salaires").Confiance);
        Assert.Contains("non évaluable", Valeur(r, "salaires").Motif, StringComparison.Ordinal);
    }

    // --- Refus ----------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_repere_d_identite_manquant_refuse_tout_le_document()
    {
        var elements = Elements(foyer: "Autre mention");

        var r = Lire(elements);

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.RepereIdentiteManquant, r.Motif);
        Assert.Contains("repère", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_document_sans_aucun_repere_connu_est_non_reconnu()
    {
        var r = Lire([(40, 800, "FACTURE D'ELECTRICITE"), (40, 780, "Total 12 345")]);

        Assert.Equal(MotifImport.DocumentNonReconnu, r.Motif);
    }

    [Fact]
    public void Sans_descripteur_le_document_est_non_reconnu()
    {
        var r = MoteurLecture.Lire(Mots(Elements()), []);

        Assert.Equal(MotifImport.DocumentNonReconnu, r.Motif);
    }

    [Fact]
    public void Deux_descripteurs_reconnus_donnent_un_refus_jamais_un_choix_au_hasard()
    {
        var autre = Descripteur() with { Id = "releve-demo-bis" };

        var r = MoteurLecture.Lire(Mots(Elements()), [Descripteur(), autre]);

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.DocumentNonReconnu, r.Motif);
        Assert.Contains("plusieurs", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_seul_descripteur_reconnu_parmi_plusieurs_est_retenu()
    {
        var etranger = Descripteur() with { Id = "autre-document", ReperesIdentite = ["Titre d'un autre document"] };

        var r = MoteurLecture.Lire(Mots(Elements()), [etranger, Descripteur()]);

        Assert.Equal("releve-demo", r.Document!.Descripteur.Id);
    }

    [Fact]
    public void Un_millesime_different_est_refuse()
    {
        var r = Lire(Elements(annee: "Année des revenus : 2024"));

        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Contains("2025", r.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Année des revenus")]
    [InlineData("Année des revenus : 2025/2026")]
    [InlineData("Année des revenus : 20255")]
    [InlineData("Exercice sans année")]
    public void Un_millesime_illisible_ou_absent_est_refuse(string annee)
    {
        Assert.Equal(MotifImport.MillesimeDifferent, Lire(Elements(annee: annee)).Motif);
    }

    [Fact]
    public void Un_document_reconnu_sans_aucune_valeur_est_refuse()
    {
        var r = Lire([(40, 800, "RELEVÉ DE DÉMONSTRATION IMPOTSOURCE"), (40, 786, "Foyer fictif"), (40, 772, "Année des revenus : 2025")]);

        Assert.Equal(MotifImport.AucuneValeurReconnue, r.Motif);
    }

    [Fact]
    public void Un_poste_ambigu_suffit_a_ne_pas_refuser_le_document_pour_que_ses_candidats_soient_montres()
    {
        var elements = new List<(double X, double Y, string Texte)>
        {
            (40, 800, "RELEVÉ DE DÉMONSTRATION IMPOTSOURCE"), (40, 786, "Foyer fictif"), (40, 772, "Année des revenus : 2025"),
            (40, 700, "Salaires et traitements"), (300, 700, "1 000"),
            (40, 650, "Salaires et traitements"), (300, 650, "2 000"),
        };

        var r = Lire(elements);

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal(2, Valeur(r, "salaires").Candidats.Count);
    }

    [Fact]
    public void Un_pdf_sans_texte_est_refuse_par_la_chaine_extraction_puis_lecture()
    {
        var builder = new UglyToad.PdfPig.Writer.PdfDocumentBuilder();
        builder.AddPage(595, 842);

        var r = MoteurLecture.Lire(ImpotSource.Presentation.Import.Pdf.ExtracteurPdf.ExtraireMots(builder.Build()), [Descripteur()]);

        Assert.Equal(MotifImport.PdfSansTexte, r.Motif);
        Assert.Contains("scanné", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Des_mots_blancs_seulement_sont_un_pdf_sans_texte()
    {
        var r = MoteurLecture.Lire([Mot(10, 10, " "), Mot(20, 10, " ")], [Descripteur()]);

        Assert.Equal(MotifImport.PdfSansTexte, r.Motif);
    }

    [Fact]
    public void Les_messages_de_refus_ne_reprennent_jamais_le_texte_du_pdf()
    {
        var r = Lire([(40, 800, "SECRET-IDENTITE-4242"), (40, 780, "Foyer fictif")]);

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.RepereIdentiteManquant, r.Motif);
        Assert.DoesNotContain("SECRET", r.Message, StringComparison.Ordinal);
    }

    // --- Plafonds -------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_nombre_aberrant_de_mots_est_refuse_en_trop_de_cases()
    {
        var mots = Enumerable.Range(0, MoteurLecture.PlafondMots + 1).Select(i => Mot(10, 800 - (i % 700), "x")).ToList();

        var r = MoteurLecture.Lire(mots, [Descripteur()]);

        Assert.Equal(MotifImport.TropDeCases, r.Motif);
    }

    [Fact]
    public void Un_nombre_aberrant_d_occurrences_de_libelles_est_refuse_en_trop_de_cases()
    {
        var mots = new List<MotPositionne>(MotsDeBase());
        for (var i = 0; i <= MoteurLecture.PlafondObservations; i++)
        {
            mots.Add(Mot(10 + ((i % 20) * 40), 700 - ((i / 20) * 10), "Frais"));
            mots.Add(Mot(37 + ((i % 20) * 40), 700 - ((i / 20) * 10), "réels"));
        }

        var r = MoteurLecture.Lire(mots, [Descripteur()]);

        Assert.Equal(MotifImport.TropDeCases, r.Motif);
    }

    [Fact]
    public void Une_exception_imprevue_donne_un_message_fixe_sans_le_message_de_l_exception()
    {
        // Un descripteur dont une liste est nulle (jamais produit par le lecteur) provoque une exception interne.
        var casse = Descripteur() with { Postes = null! };

        var r = MoteurLecture.Lire(Mots(Elements()), [casse]);

        Assert.Equal(MotifImport.AnalyseImpossible, r.Motif);
        Assert.DoesNotContain("Object reference", r.Message, StringComparison.Ordinal);
        Assert.Contains("analysé", r.Message, StringComparison.Ordinal);
    }

    // --- Renvois, nombres parasites et origines mêlées (revue 2a) -------------------------------------------------------------------------------

    [Theory]
    [InlineData("Salaires et traitements (1)")]
    [InlineData("Salaires et traitements (12)")]
    [InlineData("Salaires et traitements ........ (3)")]
    public void Meme_ligne_un_renvoi_entre_parentheses_n_est_jamais_un_montant(string libelle)
    {
        var v = Valeur(Lire(Elements(libelleSalaires: libelle, salaires: "12 000,00", total: "42 500")), "salaires");

        Assert.Equal(12000.00m, v.Valeur);
        Assert.Equal(NiveauConfiance.Lu, v.Confiance);
    }

    [Fact]
    public void Un_renvoi_seul_ne_donne_aucune_valeur()
    {
        var elements = Elements(libelleSalaires: "Salaires et traitements (1)");
        elements.RemoveAll(e => e.Texte == "42 000,00 €");

        var v = Valeur(Lire(elements), "salaires");

        Assert.Null(v.Valeur);
        Assert.Contains("aucun montant", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Meme_ligne_une_annee_suivie_du_montant_est_ambigue_et_jamais_lue_comme_montant()
    {
        var v = Valeur(Lire(Elements(libelleSalaires: "Salaires et traitements 2025", salaires: "12 000,00")), "salaires");

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Equal([2025m, 12000.00m], v.Candidats.OrderBy(c => c).ToArray());
        Assert.Contains("plusieurs montants", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Meme_ligne_deux_montants_a_droite_du_libelle_sont_ambigus_avec_leurs_candidats()
    {
        var elements = Elements();
        elements.Add((450, 700, "40 000"));

        var v = Valeur(Lire(elements), "salaires");

        Assert.Null(v.Valeur);
        Assert.Equal([40000m, 42000.00m], v.Candidats.OrderBy(c => c).ToArray());
    }

    [Fact]
    public void Des_occurrences_concordantes_de_confiances_differentes_gardent_la_plus_basse_quel_que_soit_l_ordre()
    {
        // Ligne officielle en haut (lue seule : « lu »), ligne de cabinet en dessous au même montant : la confiance retenue est « à vérifier ».
        var elements = Elements();
        elements.Add((40, 600, "Total des salaires"));
        elements.Add((300, 600, "42 000,00"));

        var v = Valeur(Lire(elements), "salaires");

        Assert.Equal(42000.00m, v.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
        Assert.Contains("synonyme", v.Motif, StringComparison.Ordinal);
    }

    // --- Outils ---------------------------------------------------------------------------------------------------------------------------------

    /// <summary>Descripteur de démonstration dont le poste « salaires » a pour seul synonyme (officiel) le libellé donné.</summary>
    private static DescripteurDocument DescripteurAvecSynonymeSalaires(string libelle)
    {
        var d = Descripteur();
        var postes = d.Postes.Select(p => p.Id == "salaires"
            ? p with { Synonymes = [new Synonyme(libelle, OrigineSynonyme.Officiel, "2026-12-03", "descripteur de démonstration")] }
            : p).ToList();
        return d with { Postes = postes };
    }
}
