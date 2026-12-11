using ImpotSource.Presentation.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Lecture libre d'une section (J39, étape 1, passe A ; D58) : le moteur rend les lignes d'une section déclarée par le descripteur (jetons, nombres, cellules par colonne d'un tableau), pour les libellés à mot masqué et
/// les lignes en nombre variable que les postes du descripteur ne savent pas désigner. Aucune règle d'avis : le moteur ne classe aucune ligne. PDF fictifs générés en mémoire.
/// </summary>
public class LectureLibreSectionTests
{
    private static SectionLue Lire(AvisImpotRevenuFictif avis, string section, string? tableau = null) =>
        MoteurLecture.LireSection(avis.Extraction().Mots, AvisImpotRevenuFictif.Descripteur(), section, tableau);

    private static LigneLibre Ligne(SectionLue s, params string[] debut) =>
        Assert.Single(s.Lignes, l => l.Libelle.Count >= debut.Length && l.Libelle.Take(debut.Length).SequenceEqual(debut));

    [Fact]
    public void La_section_des_deficits_rend_ses_lignes_de_la_page_3_et_aucune_autre()
    {
        var s = Lire(new AvisImpotRevenuFictif(), "deficits");

        Assert.Null(s.Erreur);
        Assert.NotEmpty(s.Lignes);
        Assert.All(s.Lignes, l => Assert.Equal(3, l.Page));
        Assert.DoesNotContain(s.Lignes, l => l.Jetons.Contains("plafond"));
        Assert.DoesNotContain(s.Lignes, l => l.Jetons.Contains("revenu") && l.Jetons.Contains("fiscal"));
        Assert.Equal(4, s.Lignes.Count(l => l.Jetons.Contains("l'annee")));
    }

    [Fact]
    public void Une_ligne_de_deficit_rend_son_annee_collee_aux_points_de_conduite_et_son_montant_en_dernier_nombre()
    {
        var s = Lire(new AvisImpotRevenuFictif(), "deficits");

        var ligne = s.Lignes.First(l => l.Jetons.Contains("l'annee"));
        var montant = ligne.Nombres[^1];
        Assert.True(montant.Lisible);
        Assert.Equal(1200m, montant.Valeur);
        Assert.Equal("1 200", montant.Texte);
        Assert.True(montant.Debut > ligne.Jetons.ToList().IndexOf("l'annee") + 1);
        Assert.StartsWith("2021", ligne.Jetons[ligne.Jetons.ToList().IndexOf("l'annee") + 1], StringComparison.Ordinal);
    }

    [Fact]
    public void Chaque_jeton_d_une_ligne_libre_expose_son_abscisse_dans_l_ordre_des_jetons()
    {
        var avis = new AvisImpotRevenuFictif { PointsCollesALAnnee = false };
        var s = Lire(avis, "deficits");

        var ligne = s.Lignes.First(l => l.Jetons.Contains("l'annee"));
        Assert.NotNull(ligne.Abscisses);
        Assert.Equal(ligne.Jetons.Count, ligne.Abscisses.Count);
        // Le premier mot du libellé est imprimé à x = 15, le montant (dernier jeton) à x = 511 : les abscisses sont celles du PDF, croissantes.
        Assert.Equal(15d, ligne.Abscisses[0], 0.5);
        Assert.Equal(511d, ligne.Abscisses[ligne.Nombres[^1].Debut], 0.5);
        Assert.Equal(ligne.Abscisses.Order().ToArray(), ligne.Abscisses.ToArray());
    }

    [Fact]
    public void Sans_bloc_des_deficits_la_section_est_introuvable_sans_exception()
    {
        var s = Lire(new AvisImpotRevenuFictif { AvecBlocDeficits = false }, "deficits");

        Assert.Contains("section introuvable", s.Erreur, StringComparison.Ordinal);
        Assert.Empty(s.Lignes);
    }

    [Fact]
    public void La_section_des_taux_rend_les_deux_lignes_de_taux_et_leurs_explications_sans_les_confondre()
    {
        var s = Lire(new AvisImpotRevenuFictif(), "autres");

        Assert.Null(s.Erreur);
        var taux = s.Lignes.Where(l => l.Libelle.Count > 0 && l.Libelle[0] == "taux").ToList();
        Assert.Equal(2, taux.Count);
        Assert.Contains("12,5%", taux[0].Jetons);
        Assert.Contains("30%", taux[1].Jetons);
        Assert.True(s.Lignes.Count > 4, "les lignes d'explication font partie de la section");
    }

    [Fact]
    public void Le_tableau_du_plafond_rend_une_cellule_par_colonne_lue_par_position()
    {
        var s = Lire(new AvisImpotRevenuFictif(), "plafond", "plafond");

        Assert.Null(s.Erreur);
        var cotisations = Ligne(s, "plafond", "pour", "les", "cotisations");
        Assert.Equal(10000m, cotisations.Cellules["declarant1"].Valeur);
        Assert.Equal("10 000", cotisations.Cellules["declarant1"].Texte);
        Assert.Equal(7000m, cotisations.Cellules["declarant2"].Valeur);
        var total = Ligne(s, "plafond", "total", "de");
        Assert.Equal(12000m, total.Cellules["declarant1"].Valeur);
        Assert.Equal(11000m, total.Cellules["declarant2"].Valeur);
        var nonUtilises = s.Lignes.Where(l => l.Libelle.Count >= 2 && l.Libelle[0] == "plafond" && l.Libelle[1] == "non").ToList();
        Assert.Equal([1000m, 2000m, 3000m], nonUtilises.Select(l => l.Cellules["declarant1"].Valeur!.Value).ToArray());
        Assert.Equal([2000m, 1500m, 500m], nonUtilises.Select(l => l.Cellules["declarant2"].Valeur!.Value).ToArray());
    }

    [Fact]
    public void Les_signes_isoles_plus_et_egal_ne_sont_ni_des_nombres_ni_des_libelles()
    {
        var s = Lire(new AvisImpotRevenuFictif(), "plafond", "plafond");

        var ligneSur = Assert.Single(s.Lignes, l => l.Jetons.Contains("sur") && l.Jetons.Contains("revenus"));
        Assert.Equal(4000m, ligneSur.Cellules["declarant1"].Valeur);
        Assert.DoesNotContain("+", ligneSur.Libelle);
    }

    [Fact]
    public void Une_colonne_sans_valeur_est_vide_et_pas_une_erreur()
    {
        var s = Lire(new AvisImpotRevenuFictif { PlafondVide = true }, "plafond", "plafond");

        Assert.Null(s.Erreur);
        var cotisations = Ligne(s, "plafond", "pour", "les", "cotisations");
        Assert.True(cotisations.Cellules["declarant1"].Vide);
        Assert.True(cotisations.Cellules["declarant2"].Vide);
        Assert.Null(cotisations.Cellules["declarant1"].Valeur);
    }

    [Fact]
    public void Un_seul_declarant_sans_en_tete_de_seconde_colonne_rend_une_erreur_de_tableau_sans_deviner()
    {
        var s = Lire(new AvisImpotRevenuFictif { DeuxDeclarants = false }, "plafond", "plafond");

        Assert.Equal("tableau illisible : en-tête de colonne introuvable", s.Erreur);
        Assert.Empty(s.Lignes);
    }

    [Fact]
    public void Le_tableau_a_une_seule_colonne_lit_un_foyer_d_un_declarant()
    {
        var s = Lire(new AvisImpotRevenuFictif { DeuxDeclarants = false }, "plafond", "plafond-seul");

        Assert.Null(s.Erreur);
        var cotisations = Ligne(s, "plafond", "pour", "les", "cotisations");
        Assert.Equal(10000m, cotisations.Cellules["declarant1"].Valeur);
        Assert.Single(cotisations.Cellules);
    }

    [Fact]
    public void Une_section_ou_un_tableau_inconnu_du_descripteur_est_refuse_par_une_exception_de_programmation()
    {
        var avis = new AvisImpotRevenuFictif();

        Assert.Throws<ArgumentException>(() => Lire(avis, "inconnue"));
        Assert.Throws<ArgumentException>(() => Lire(avis, "plafond", "inconnu"));
    }

    [Fact]
    public void Un_document_qui_n_est_pas_celui_du_descripteur_ne_rend_aucune_ligne()
    {
        var autre = new AvisTaxeFonciereFictif();
        var mots = Presentation.Import.Pdf.ExtracteurPdf.ExtraireMotsDiagnostiques(autre.Pdf()).Mots;

        var s = MoteurLecture.LireSection(mots, AvisImpotRevenuFictif.Descripteur(), "plafond", "plafond");

        Assert.NotNull(s.Erreur);
        Assert.Empty(s.Lignes);
    }

    [Fact]
    public void Des_montants_a_droite_de_la_derniere_colonne_sont_comptes_par_ligne_et_jamais_attribues()
    {
        var avis = new AvisImpotRevenuFictif();

        var deux = Lire(avis, "plafond", "plafond");
        var seul = Lire(avis, "plafond", "plafond-seul");

        Assert.All(deux.Lignes, l => Assert.Equal(0, l.HorsColonnes));
        Assert.Contains(seul.Lignes, l => l.HorsColonnes > 0);
        Assert.Equal(10000m, Ligne(seul, "plafond", "pour", "les", "cotisations").Cellules["declarant1"].Valeur);
    }

    // --- J39b : fin de section « première occurrence » (un repère de fin repris dans une phrase d'explication plus bas) -------------------------------------

    private static SectionLue LireAvecFin(AvisImpotRevenu2024Fictif avis, string fin, bool premiere)
    {
        var d = AvisImpotRevenuFictif.Descripteur();
        var sections = d.Sections.Select(x => x.Id == "plafond" ? x with { Fin = fin, FinFacultative = false, FinPremiere = premiere } : x).ToList();
        return MoteurLecture.LireSection(avis.Extraction().Mots, d with { Sections = sections }, "plafond");
    }

    [Fact]
    public void Un_repere_de_fin_repris_dans_une_phrase_plus_bas_rend_la_section_ambigue_sans_fin_premiere()
    {
        var s = LireAvecFin(new AvisImpotRevenu2024Fictif(), "PRELEVEMENT A LA", premiere: false);

        Assert.Equal("section ambiguë : repère de fin présent sur plusieurs lignes", s.Erreur);
        Assert.Empty(s.Lignes);
    }

    [Fact]
    public void Avec_fin_premiere_la_section_s_arrete_a_la_premiere_ligne_qui_porte_le_repere_sous_le_debut()
    {
        var s = LireAvecFin(new AvisImpotRevenu2024Fictif(), "PRELEVEMENT A LA", premiere: true);

        Assert.Null(s.Erreur);
        Assert.Contains(s.Lignes, l => l.Libelle.Take(3).SequenceEqual(["plafond", "total", "de"]));
        Assert.Contains(s.Lignes, l => l.Libelle.Take(4).SequenceEqual(["plafond", "pour", "les", "cotisations"]));
        // Ni la ligne « PRELEVEMENT A LA » (fin exclue) ni les taux ni leurs explications ne sont dans la section.
        Assert.DoesNotContain(s.Lignes, l => l.Jetons.Contains("taux") || l.Jetons.Contains("prelevement"));
    }

    [Fact]
    public void Avec_fin_premiere_une_ligne_qui_porte_le_repere_au_dessus_du_debut_est_ignoree()
    {
        // « Revenu fiscal de référence » est imprimé au-dessus du bloc plafond : aucune ligne sous le début ne le porte, la fin est absente.
        var s = LireAvecFin(new AvisImpotRevenu2024Fictif(), "Revenu fiscal de référence", premiere: true);

        Assert.Equal("section introuvable : repère de fin absent de la page", s.Erreur);
    }
}
