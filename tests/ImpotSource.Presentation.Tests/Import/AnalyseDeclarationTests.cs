using System.Globalization;
using ImpotSource.Presentation.Import;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>
/// Analyse pure des mots positionnés du PDF de la déclaration (D35, docs/import-declaration-pdf.md « Structure réelle ») : récapitulatif (pages 3 et suivantes) comme source des montants,
/// page 2 lue par coordonnées, rien deviné. Sans PDF : les mots sont construits à la main.
/// </summary>
public class AnalyseDeclarationTests
{
    private const int Millesime = 2025;
    private const double PasLigne = 14;

    // --- Construction des mots -----------------------------------------------------------------------------------------------------------------------

    /// <summary>Mots d'une ligne de texte (séparés par des espaces) à partir de l'abscisse <paramref name="x"/>, 6 points par caractère.</summary>
    private static List<MotPositionne> Ligne(int page, double y, string texte, double x = 40)
    {
        var mots = new List<MotPositionne>();
        foreach (var jeton in texte.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            mots.Add(new MotPositionne(page, jeton, x, x + (6 * jeton.Length), y));
            x += (6 * jeton.Length) + 6;
        }

        return mots;
    }

    private static List<MotPositionne> Page1(string titre) => [.. Ligne(1, 810, "FOYER FICTIF - document genere par ImpotSource"), .. Ligne(1, 780, titre), .. Ligne(1, 766, "Formulaire 2042")];

    private static List<MotPositionne> Entete(int millesime) => Page1($"DÉCLARATION DES REVENUS {millesime}");

    /// <summary>Une ligne pointillée de la page 2 : libellé, points de conduite et lettre ; la valeur éventuelle est un mot isolé placé ensuite.</summary>
    private static List<MotPositionne> Lettre(string lettre, double y, double x = 150) => [.. Ligne(2, y, "Libellé ........", 40), .. Ligne(2, y, lettre, x)];

    private static MotPositionne Valeur(string valeur, double y, double x = 147) => new(2, valeur, x, x + (6 * valeur.Length), y);

    /// <summary>Page 2 par défaut : « Célibataire ........ C » coché (X deux points plus haut).</summary>
    private static List<MotPositionne> SituationC() => [.. Lettre("C", 778), Valeur("X", 780)];

    private static List<MotPositionne> Recap(params string[] lignes)
    {
        var mots = new List<MotPositionne>();
        for (var i = 0; i < lignes.Length; i++)
        {
            mots.AddRange(Ligne(3, 780 - (PasLigne * i), lignes[i]));
        }

        return mots;
    }

    private static ResultatAnalyse Doc(int millesimePdf, IEnumerable<MotPositionne> page2, params string[] recap) =>
        AnalyseDeclaration.Analyser([.. Entete(millesimePdf), .. page2, .. Recap(recap)], Millesime);

    private static ResultatAnalyse Analyser(params string[] recap) => Doc(Millesime, SituationC(), recap);

    private static ResultatAnalyse AnalyserPage2(params MotPositionne[] page2) => Doc(Millesime, page2, "1AJ Salaires - Déclarant 1 : 100");

    private static ImportDeclaration Reussi(params string[] recap) => Reussi(Analyser(recap));

    private static ImportDeclaration Reussi(ResultatAnalyse r)
    {
        Assert.True(r.EstReussi, r.Erreur?.Message);
        Assert.Null(r.Erreur);
        return r.Import!;
    }

    private static LigneImport Ligne(ImportDeclaration import, string code) => Assert.Single(import.Lignes, l => l.Code == code);

    private static void AssertLigne(ImportDeclaration import, string code, string valeur, StatutImport statut)
    {
        var l = Ligne(import, code);
        Assert.Equal(valeur, l.Valeur);
        Assert.Equal(statut, l.Statut);
        Assert.Null(l.Motif);
    }

    private static void AssertIgnore(ImportDeclaration import, string code, string motifContient)
    {
        var l = Ligne(import, code);
        Assert.Equal(StatutImport.Ignore, l.Statut);
        Assert.Contains(motifContient, l.Motif, StringComparison.Ordinal);
    }

    private static void AssertErreur(ResultatAnalyse r, MotifImport motif)
    {
        Assert.False(r.EstReussi);
        Assert.Null(r.Import);
        Assert.NotNull(r.Erreur);
        Assert.Equal(motif, r.Erreur!.Motif);
        Assert.False(string.IsNullOrWhiteSpace(r.Erreur.Message));
    }

    /// <summary>Codes des lignes appliquées (reprises ou à vérifier), triés.</summary>
    private static string[] Appliques(ImportDeclaration import) => import.LignesAppliquees.Select(l => l.Code).Order(StringComparer.Ordinal).ToArray();

    // --- Reconnaissance du document ------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_pdf_sans_aucun_caractere_imprimable_donne_PdfSansTexte()
    {
        AssertErreur(AnalyseDeclaration.Analyser(Array.Empty<MotPositionne>(), Millesime), MotifImport.PdfSansTexte);
        AssertErreur(AnalyseDeclaration.Analyser([new MotPositionne(1, "  ", 40, 50, 800), new MotPositionne(2, "\t", 40, 50, 800)], Millesime), MotifImport.PdfSansTexte);
    }

    [Fact]
    public void Un_avis_d_impot_donne_AutreFormulaire_avec_renvoi_a_la_commande_d_import_d_avis()
    {
        var mots = Page1("AVIS D'IMPÔT 2025");
        mots.AddRange(Ligne(1, 750, "DÉCLARATION DES REVENUS 2024 2042"));

        var r = AnalyseDeclaration.Analyser([.. mots, .. Recap("1AJ Salaires - Déclarant 1 : 52580")], Millesime);

        AssertErreur(r, MotifImport.AutreFormulaire);
        Assert.Equal("Ce document est un avis d'impôt, et non la déclaration de revenus : importez-le par « Importer une déclaration ou un avis d'impôt (PDF)… » du module Impôt sur le revenu, ou importez la déclaration de revenus (formulaire 2042).", r.Erreur!.Message);
    }

    [Fact]
    public void Une_declaration_qui_cite_un_avis_d_impot_en_minuscules_reste_une_declaration()
    {
        var mots = Entete(Millesime);
        mots.AddRange(Ligne(1, 750, "Reportez-vous a votre avis d'impot"));

        var import = Reussi(AnalyseDeclaration.Analyser([.. mots, .. SituationC(), .. Recap("1AJ Salaires - Déclarant 1 : 52580")], Millesime));

        AssertLigne(import, "1AJ", "52580", StatutImport.AVerifier);
    }

    [Theory]
    [InlineData("DECLARATION DES REVENUS 2025", "Formulaire 2044 revenus fonciers")]
    [InlineData("ACCUSE DE RECEPTION", "Declaration des revenus 2025 transmise")]
    [InlineData("AVIS DE SITUATION DECLARATIVE", "Revenus 2025")]
    [InlineData("Un autre document", "1AJ Salaires : 52580")]
    public void Un_autre_document_donne_AutreFormulaire(string ligne1, string ligne2)
    {
        var r = AnalyseDeclaration.Analyser([.. Ligne(1, 780, ligne1), .. Ligne(1, 766, ligne2)], Millesime);

        AssertErreur(r, MotifImport.AutreFormulaire);
    }

    [Theory]
    [InlineData(2023)]
    [InlineData(2026)]
    [InlineData(2000)]
    public void Un_millesime_autre_que_le_courant_ou_le_precedent_donne_MillesimeDifferent(int annee)
    {
        var r = Doc(annee, SituationC(), "1AJ Salaires - Déclarant 1 : 52580");

        AssertErreur(r, MotifImport.MillesimeDifferent);
        Assert.Contains(annee.ToString(CultureInfo.InvariantCulture), r.Erreur!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_millesime_courant_et_le_precedent_sont_admis()
    {
        var courant = Reussi(Doc(2025, SituationC(), "1AJ Salaires : 100"));
        Assert.Equal(2025, courant.Millesime);
        Assert.False(courant.AnneePrecedente);

        var precedent = Reussi(Doc(2024, SituationC(), "1AJ Salaires : 100"));
        Assert.Equal(2024, precedent.Millesime);
        Assert.True(precedent.AnneePrecedente);
    }

    [Theory]
    [InlineData("DÉCLARATION DES REVENUS 2025")]
    [InlineData("déclaration des revenus 2025")]
    [InlineData("Déclaration en ligne des revenus 2025")]
    [InlineData("DÉCLARATION EN LIGNE DES REVENUS 2025")]
    [InlineData("DECLARATION DES REVENUS 2025")]
    public void Le_titre_est_reconnu_sans_tenir_compte_des_accents_ni_de_la_casse_et_admet_la_declaration_en_ligne(string titre)
    {
        var r = AnalyseDeclaration.Analyser([.. Ligne(1, 780, titre), .. Ligne(1, 766, "2042"), .. SituationC(), .. Recap("1AJ Salaires : 100")], Millesime);

        AssertLigne(Reussi(r), "1AJ", "100", StatutImport.AVerifier);
    }

    private const string MessageNonLisible = "Le millésime du PDF est non lisible. ImpotSource traite les revenus 2025 et 2024.";

    [Theory]
    [InlineData("DÉCLARATION DES REVENUS")]
    [InlineData("DÉCLARATION DES REVENUS 25")]
    [InlineData("DÉCLARATION DES REVENUS 202")]
    [InlineData("DÉCLARATION DES REVENUS 20255")]
    [InlineData("Déclaration en ligne des revenus")]
    public void Un_titre_sans_millesime_lisible_donne_MillesimeDifferent_avec_le_message_non_lisible(string titre)
    {
        var r = AnalyseDeclaration.Analyser([.. Page1(titre), .. Recap("1AJ Salaires : 100")], Millesime);

        AssertErreur(r, MotifImport.MillesimeDifferent);
        Assert.Equal(MessageNonLisible, r.Erreur!.Message);
    }

    [Fact]
    public void Un_titre_seul_en_fin_de_ligne_n_emprunte_pas_le_nombre_de_la_ligne_suivante()
    {
        var r = AnalyseDeclaration.Analyser([.. Ligne(1, 780, "DÉCLARATION DES REVENUS"), .. Ligne(1, 760, "2025 Revenus de l'année"), .. Ligne(1, 740, "2042"), .. Recap("1AJ Salaires : 100")], Millesime);

        AssertErreur(r, MotifImport.MillesimeDifferent);
        Assert.Equal(MessageNonLisible, r.Erreur!.Message);
    }

    [Fact]
    public void Un_millesime_a_quatre_chiffres_est_cite_dans_le_message()
    {
        var r = Doc(2023, SituationC(), "1AJ Salaires : 100");

        Assert.Equal("Ce PDF concerne les revenus 2023. ImpotSource traite les revenus 2025 et 2024.", r.Erreur!.Message);
    }

    [Fact]
    public void Un_titre_suivi_d_un_million_de_chiffres_ne_cite_aucune_valeur_du_pdf()
    {
        var r = Chronometre([.. Page1("DÉCLARATION DES REVENUS " + new string('7', 1_000_000)), .. Recap("1AJ Salaires : 100")]);

        AssertErreur(r, MotifImport.MillesimeDifferent);
        Assert.Equal(MessageNonLisible, r.Erreur!.Message);
    }

    [Fact]
    public void Une_declaration_sans_case_ou_avec_seulement_des_cases_ignorees_donne_AucuneCaseReconnue()
    {
        AssertErreur(Doc(Millesime, [], "Traitements et salaires ..... 1AJ ........ 1BJ"), MotifImport.AucuneCaseReconnue);
        AssertErreur(Doc(Millesime, []), MotifImport.AucuneCaseReconnue);
        AssertErreur(Doc(Millesime, [], "5XY Revenu de la série 5 : 7777"), MotifImport.AucuneCaseReconnue);
    }

    // --- Robustesse : texte hostile ------------------------------------------------------------------------------------------------------------------

    private static ResultatAnalyse Chronometre(IEnumerable<MotPositionne> mots)
    {
        var liste = mots.ToList();
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        var r = AnalyseDeclaration.Analyser(liste, Millesime);
        Assert.True(chrono.Elapsed < TimeSpan.FromSeconds(10), "analyse trop longue : " + chrono.Elapsed);
        return r;
    }

    [Fact]
    public void Un_mot_de_5_Mio_de_caracteres_ne_provoque_aucune_exception_et_reste_borne()
    {
        List<MotPositionne> mots = [.. Entete(Millesime), .. SituationC(), .. Recap("1AJ Salaires : 100")];
        mots.Add(new MotPositionne(3, new string('a', 5_000_000), 40, 400, 100));
        mots.Add(new MotPositionne(3, new string('.', 5_000_000), 40, 400, 80));

        AssertLigne(Reussi(Chronometre(mots)), "1AJ", "100", StatutImport.AVerifier);
    }

    [Fact]
    public void Trop_de_cases_distinctes_donnent_TropDeCases()
    {
        List<MotPositionne> mots = [.. Entete(Millesime), .. SituationC()];
        for (var i = 0; i < 3000; i++)
        {
            mots.AddRange(Ligne(3 + (i / 50), 780 - (PasLigne * (i % 50)), $"1AJ Salaires : {i}"));
        }

        var r = Chronometre(mots);

        AssertErreur(r, MotifImport.TropDeCases);
        Assert.Equal("Ce PDF contient un nombre aberrant de cases : il ne peut pas être importé.", r.Erreur!.Message);
    }

    [Fact]
    public void Une_valeur_geante_est_tronquee_et_les_messages_restent_courts()
    {
        var r = Chronometre([.. Entete(Millesime), .. SituationC(), .. Ligne(3, 780, "1AJ Salaires : " + new string('9', 1_000_000)), .. Ligne(3, 766, "1BJ Salaires : 1")]);

        var import = Reussi(r);
        Assert.True(Ligne(import, "1AJ").Valeur.Length <= 40);
        AssertIgnore(import, "1AJ", "valeur illisible");
    }

    // --- Récapitulatif : cases à code ----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Une_ligne_du_recapitulatif_donne_le_code_et_le_montant_final()
    {
        var import = Reussi("1AJ Salaires - Déclarant 1 : 12345", "1BJ Salaires - Déclarant 2 : 4567");

        AssertLigne(import, "1AJ", "12345", StatutImport.AVerifier);
        AssertLigne(import, "1BJ", "4567", StatutImport.AVerifier);
        Assert.Equal("Salaires — déclarant 1", Ligne(import, "1AJ").Libelle);
    }

    [Theory]
    [InlineData("1AJ Salaires : 12345", "12345")]
    [InlineData("1AJ Salaires : 12 345", "12345")]
    [InlineData("1AJ Salaires : 1 052 580", "1052580")]
    [InlineData("1AJ Salaires - Déclarant 1 : 0", "0")]
    [InlineData("1AJ Salaires : 007", "7")]
    [InlineData("1AJ Salaires: 12345", "12345")]
    [InlineData("1AJ Salaires :12345", "12345")]
    [InlineData("1AJ Salaires : 12345 ", "12345")]
    public void Lecture_des_montants(string ligne, string attendu)
    {
        AssertLigne(Reussi(ligne), "1AJ", attendu, StatutImport.AVerifier);
    }

    [Fact]
    public void Deux_espaces_avant_les_deux_points_et_un_libelle_qui_contient_des_deux_points()
    {
        // Les mots portent un grand écart avant « : » ; le libellé contient lui-même un « : » (le dernier compte).
        List<MotPositionne> mots = [.. Entete(Millesime), .. SituationC()];
        mots.AddRange(Ligne(3, 780, "7EA Enfant X - Collège - X"));
        mots.Add(new MotPositionne(3, ":", 300, 306, 780));
        mots.Add(new MotPositionne(3, "1", 320, 326, 780));
        mots.AddRange(Ligne(3, 766, "1AJ Note : salaires : 12345"));

        var import = Reussi(AnalyseDeclaration.Analyser(mots, Millesime));

        AssertLigne(import, "7EA", "1", StatutImport.AVerifier);
        AssertLigne(import, "1AJ", "12345", StatutImport.AVerifier);
    }

    [Theory]
    [InlineData("1AJ Salaires : 52 58")]
    [InlineData("1AJ Salaires : 52 580 12")]
    [InlineData("1AJ Salaires : 1 0000")]
    [InlineData("1AJ Salaires : 52 5800")]
    [InlineData("1AJ Salaires : 52,58")]
    [InlineData("1AJ Salaires : -52")]
    [InlineData("1AJ Salaires : OUI")]
    [InlineData("1AJ Salaires : X")]
    [InlineData("1AJ Salaires : 12345 euros")]
    [InlineData("1AJ Salaires : 9999999999")]
    [InlineData("1AJ Salaires :")]
    public void Une_valeur_finale_qui_n_est_pas_un_entier_est_ignoree_et_jamais_devinee(string ligne)
    {
        var import = Reussi(ligne, "1BJ Salaires : 1");

        AssertIgnore(import, "1AJ", "valeur illisible");
        AssertLigne(import, "1BJ", "1", StatutImport.AVerifier);
    }

    [Theory]
    [InlineData("Salaires 1AJ : 100")]
    [InlineData("A1AJ Salaires : 100")]
    [InlineData("1AJB Salaires : 100")]
    [InlineData("11AJ Salaires : 100")]
    [InlineData("1aj Salaires : 100")]
    [InlineData("1A Salaires : 100")]
    [InlineData("1AJ) Salaires - Déclarant 1 : 100")]
    [InlineData("1AJ")]
    public void Une_ligne_n_est_une_case_que_si_elle_commence_par_un_code_isole_et_contient_deux_points(string ligne)
    {
        var import = Reussi(ligne, "1BJ Salaires : 1");

        Assert.Equal(["1BJ", "Situation"], Appliques(import));
        Assert.DoesNotContain(import.Lignes, l => l.Code == "1AJ");
    }

    [Fact]
    public void Un_entier_est_valide_selon_son_type_du_catalogue()
    {
        var import = Reussi("7EA Enfant X - Collège - X  : 2", "7EB Enfant X - Collège - X : 150", "7DL Ascendants : 1");

        AssertLigne(import, "7EA", "2", StatutImport.AVerifier);
        AssertIgnore(import, "7EB", "valeur illisible");
        AssertLigne(import, "7DL", "1", StatutImport.AVerifier);
    }

    [Theory]
    [InlineData("2OP Option pour le barème : OUI")]
    [InlineData("2OP Option pour le barème : X")]
    [InlineData("2OP Option pour le barème : 1")]
    public void Une_case_a_cocher_du_recapitulatif_n_est_pas_importee_son_format_etant_inconnu(string ligne)
    {
        AssertIgnore(Reussi(ligne, "1BJ Salaires : 1"), "2OP", "valeur illisible");
    }

    [Fact]
    public void Une_case_a_zero_est_une_valeur()
    {
        AssertLigne(Reussi("1AK Frais réels - Déclarant 1 : 0"), "1AK", "0", StatutImport.AVerifier);
    }

    [Fact]
    public void Un_code_inconnu_est_liste_par_son_code_seulement_sans_valeur()
    {
        Assert.DoesNotContain(ImpotSource.Presentation.Catalogue.Champs, c => c.Code is "5XY" or "1CJ" or "0IF");

        var import = Reussi("5XY Revenu de la série 5 - Déclarant 1 : 7777", "ØIF Autre : 8888", "1CJ Autre : OUI", "1AJ Salaires : 100");

        foreach (var code in new[] { "5XY", "0IF", "1CJ" })
        {
            var l = Ligne(import, code);
            Assert.Equal(StatutImport.Ignore, l.Statut);
            Assert.Equal(string.Empty, l.Valeur);
            Assert.Contains("code non reconnu", l.Motif, StringComparison.Ordinal);
            Assert.DoesNotContain("7777", l.Libelle + l.Valeur + l.Motif, StringComparison.Ordinal);
            Assert.DoesNotContain("8888", l.Libelle + l.Valeur + l.Motif, StringComparison.Ordinal);
            Assert.DoesNotContain("série", l.Libelle + l.Valeur + l.Motif, StringComparison.Ordinal);
        }

        Assert.Equal(["1AJ", "Situation"], Appliques(import));
    }

    [Fact]
    public void Aucune_ligne_ne_porte_de_texte_du_pdf_hors_valeur_et_motif()
    {
        var import = Reussi("1AJ Salaire de MONSIEUR DUPONT : 100");

        var l = Ligne(import, "1AJ");
        Assert.DoesNotContain("DUPONT", l.Libelle, StringComparison.Ordinal);
        Assert.DoesNotContain("DUPONT", l.Code, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_codes_de_la_rubrique_foyer_ne_sont_pas_lus_comme_cases_du_recapitulatif()
    {
        var import = Reussi("0CF Enfants : 2", "0AP Invalide : 1", "1AJ Salaires : 100");

        AssertIgnore(import, "0CF", "rubrique");
        AssertIgnore(import, "0AP", "rubrique");
        Assert.Equal(["1AJ", "Situation"], Appliques(import));
    }

    [Fact]
    public void Un_doublon_identique_donne_une_seule_ligne_un_doublon_contradictoire_est_ignore()
    {
        var identique = Reussi("1AJ Salaires : 52580", "1AJ Rappel : 52580");
        AssertLigne(identique, "1AJ", "52580", StatutImport.AVerifier);

        var contradictoire = Reussi("1AJ Salaires : 52580", "1AJ Rappel : 52581", "1BJ Salaires : 1");
        AssertIgnore(contradictoire, "1AJ", "plusieurs fois");
        AssertLigne(contradictoire, "1BJ", "1", StatutImport.AVerifier);

        var illisible = Reussi("1AJ Salaires : 52580", "1AJ Rappel : OUI", "1BJ Salaires : 1");
        AssertIgnore(illisible, "1AJ", "plusieurs fois");
    }

    [Fact]
    public void Les_lignes_suivent_l_ordre_du_recapitulatif()
    {
        List<MotPositionne> mots = [.. Entete(Millesime), .. SituationC(), .. Ligne(3, 780, "8HV Retenue : 69"), .. Ligne(3, 766, "1AJ Salaires : 100"), .. Ligne(4, 780, "2DC Dividendes : 300")];

        var import = Reussi(AnalyseDeclaration.Analyser(mots, Millesime));

        Assert.Equal(["8HV", "1AJ", "2DC"], import.LignesAppliquees.Where(l => l.Code != "Situation").Select(l => l.Code).ToArray());
    }

    [Theory]
    [InlineData("7UD")]
    [InlineData("7UQ")]
    [InlineData("7XS")]
    [InlineData("7XT")]
    [InlineData("7XU")]
    [InlineData("7XW")]
    [InlineData("7XY")]
    [InlineData("3VH")]
    [InlineData("5GA")]
    [InlineData("5GB")]
    [InlineData("5GC")]
    [InlineData("5GD")]
    [InlineData("5GE")]
    [InlineData("5GF")]
    [InlineData("5GG")]
    [InlineData("5GH")]
    [InlineData("5GI")]
    [InlineData("5GJ")]
    public void Les_cases_au_sens_changeant_sont_ignorees_pour_l_annee_precedente_seulement(string code)
    {
        var precedent = Reussi(Doc(2024, SituationC(), $"{code} Une case : 500", "7UF Dons : 100"));
        AssertIgnore(precedent, code, "sens différent d'un millésime à l'autre");
        AssertLigne(precedent, "7UF", "100", StatutImport.AVerifier);

        var courant = Reussi(Doc(2025, SituationC(), $"{code} Une case : 500", "7UF Dons : 100"));
        AssertLigne(courant, code, "500", StatutImport.AVerifier);
    }

    // --- Pièges du récapitulatif : jamais de case -----------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_blocs_de_detail_les_totaux_l_avance_et_les_reponses_hors_case_ne_donnent_aucune_case()
    {
        var import = Reussi(
            "1AJ Salaires - Déclarant 1 : 12345",
            "1AJ) Salaires - Déclarant 1",
            "12345678901234 - ENTREPRISE FICTIVE : 12345 euros",
            "Retenue à la source déjà prélevée : 1234 euros",
            "Total : 12345 euros",
            "Réductions et crédits d'impôt",
            "Avance de 60 %",
            "Déclarant 1 : 123",
            "Déclarant 2 : 123",
            "Cadre des revenus de source étrangère : NON",
            "Prélèvement à la source",
            "8HV Retenue à la source - Déclarant 1 : 1234");

        Assert.Equal(["1AJ", "8HV", "Situation"], Appliques(import));
        AssertLigne(import, "1AJ", "12345", StatutImport.AVerifier);
        AssertLigne(import, "8HV", "1234", StatutImport.AVerifier);
        Assert.DoesNotContain(import.Lignes, l => l.Valeur is "123" or "12345678901234" || l.Valeur.Contains("ENTREPRISE", StringComparison.Ordinal));
        Assert.Equal(import.Lignes.Count, import.Lignes.Select(l => l.Code).Distinct().Count());
    }

    [Fact]
    public void Le_recapitulatif_n_est_lu_qu_a_partir_de_la_page_3()
    {
        List<MotPositionne> mots = [.. Entete(Millesime), .. SituationC(), .. Ligne(1, 700, "1AJ Salaires : 100"), .. Ligne(2, 300, "1BJ Salaires : 200"), .. Ligne(3, 780, "1AS Pensions : 300")];

        var import = Reussi(AnalyseDeclaration.Analyser(mots, Millesime));

        Assert.Equal(["1AS", "Situation"], Appliques(import));
    }

    [Fact]
    public void L_ordre_du_flux_est_sans_effet()
    {
        List<MotPositionne> mots =
        [
            .. Entete(Millesime), .. SituationC(),
            .. Recap("1AJ Salaires - Déclarant 1 : 12345", "1AJ) Salaires - Déclarant 1", "Total : 12345 euros", "5XY Série 5 : 7777", "7EA Enfant X - Collège - X  : 1", "8HV Retenue : 1234"),
        ];
        var attendu = Reussi(AnalyseDeclaration.Analyser(mots, Millesime)).Lignes;

        var melange = mots.Select((m, i) => (m, i)).OrderBy(t => (t.i * 37) % 101).ThenBy(t => t.i).Select(t => t.m).ToList();
        Assert.NotEqual(mots, melange);
        var inverse = Enumerable.Reverse(mots).ToList();

        Assert.Equal(attendu, Reussi(AnalyseDeclaration.Analyser(melange, Millesime)).Lignes);
        Assert.Equal(attendu, Reussi(AnalyseDeclaration.Analyser(inverse, Millesime)).Lignes);
    }

    // --- Année de naissance (D39 : lue par position, voir AnalyseNaissancesTests) ---------------------------------------------------------------------

    [Fact]
    public void Les_annees_de_naissance_sont_lues_par_position_la_colonne_2_hors_couple_est_signalee()
    {
        // D39 : la ligne « Date de naissance » du cerfa porte les deux dates (x = 200 et x = 350). Situation C : 0DA repris, 0DB signalé (déclarant 2 hors situation M ou O).
        List<MotPositionne> mots = [.. Entete(Millesime), .. SituationC(), .. Ligne(1, 698, "Date de naissance"), .. Ligne(1, 698, "14 03 1971", 200), .. Ligne(1, 698, "02 11 1968", 350), .. Recap("1AJ Salaires : 100")];

        var import = Reussi(AnalyseDeclaration.Analyser(mots, Millesime));

        AssertLigne(import, "0DA", "1971", StatutImport.Repris);
        AssertIgnore(import, "0DB", "hors situation M ou O");
        Assert.Equal(["0DA", "1AJ", "Situation"], Appliques(import));
        Assert.DoesNotContain(import.Lignes.Where(l => l.Statut == StatutImport.Ignore), l => (l.Valeur + l.Motif).Contains("1968", StringComparison.Ordinal));
    }

    // --- Page 2 : lecture par coordonnées ------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("M")]
    [InlineData("O")]
    [InlineData("D")]
    [InlineData("C")]
    [InlineData("V")]
    public void Situation_de_famille_reprise_par_la_lettre_dont_le_X_est_sur_le_meme_y(string lettre)
    {
        var import = Reussi(AnalyserPage2([.. Lettre(lettre, 778), Valeur("X", 780)]));

        AssertLigne(import, "Situation", lettre, StatutImport.Repris);
        Assert.Equal("Situation de famille", Ligne(import, "Situation").Libelle);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-2)]
    public void Le_X_est_apparie_a_la_lettre_a_plus_ou_moins_deux_points(double ecart)
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), .. Lettre("C", 764), Valeur("X", 778 + ecart)]));

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
    }

    [Fact]
    public void Un_X_a_plus_de_quatre_points_n_est_apparie_a_aucune_lettre_et_la_situation_est_signalee()
    {
        // D37 : tolérance de 4 points sans interligne mesurable ; 4,5 points d'écart : non apparié.
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Valeur("X", 782.5)]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
        Assert.Contains("signalé", Ligne(import, "Situation").Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void L_ordre_du_flux_de_la_page_2_est_sans_effet_le_X_peut_preceder_la_lettre()
    {
        var avant = Reussi(AnalyserPage2([Valeur("X", 780), .. Lettre("M", 778)]));
        var apres = Reussi(AnalyserPage2([.. Lettre("M", 778), Valeur("X", 780)]));

        Assert.Equal(apres.Lignes, avant.Lignes);
        AssertLigne(avant, "Situation", "M", StatutImport.Repris);
    }

    [Fact]
    public void Deux_situations_cochees_donnent_rien_et_un_signalement()
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), .. Lettre("D", 750), Valeur("X", 780), Valeur("X", 752)]));

        AssertIgnore(import, "Situation", "plusieurs situations cochées");
        Assert.Contains("signalé", Ligne(import, "Situation").Motif, StringComparison.Ordinal);
        Assert.DoesNotContain("Situation", Appliques(import));
    }

    [Fact]
    public void Aucune_situation_cochee_est_signalee()
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), .. Lettre("C", 764)]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
        AssertErreur(AnalyseDeclaration.Analyser([.. Entete(Millesime)], Millesime), MotifImport.AucuneCaseReconnue);
    }

    [Fact]
    public void Un_X_a_mi_chemin_entre_deux_lettres_proches_n_est_pas_apparie_la_situation_n_est_pas_importee()
    {
        // Deux lettres à 4 points d'écart : le X, à 2 points de chacune, n'est pas à moins de la moitié de l'interligne (D38) : non apparié, situation signalée.
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), .. Lettre("C", 774), Valeur("X", 776)]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
        Assert.Contains("signalé", Ligne(import, "Situation").Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Deux_X_sur_la_ligne_d_une_lettre_sont_ambigus()
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), .. Lettre("C", 764), Valeur("X", 780), Valeur("X", 777, 200)]));

        AssertIgnore(import, "Situation", "ambigu");
    }

    [Fact]
    public void Une_lettre_ambigue_bloque_la_situation_meme_si_une_autre_est_nettement_cochee()
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), .. Lettre("C", 764), .. Lettre("D", 750), Valeur("X", 780), Valeur("X", 750), Valeur("X", 751, 200)]));

        AssertIgnore(import, "Situation", "ambigu");
    }

    [Fact]
    public void Un_mot_isole_sans_points_de_conduite_n_est_pas_une_lettre()
    {
        // Titres « A Situation du foyer fiscal », « C Personnes à charge » : la majuscule initiale n'est pas une lettre de case.
        List<MotPositionne> mots = [.. Ligne(2, 778, "C Personnes à charge"), Valeur("X", 780)];

        var import = Reussi(AnalyserPage2([.. mots]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
    }

    [Fact]
    public void Un_chiffre_d_un_libelle_n_est_pas_une_valeur_isolee()
    {
        // « Invalidité du déclarant 1 ........ P » : le « 1 » du libellé est sur la ligne de la lettre mais collé à son mot voisin, il n'est pas une valeur.
        var libelle = Ligne(2, 672, "Invalidité du déclarant 1 ........", 40);
        var import = Reussi(AnalyserPage2([.. SituationC(), .. libelle, .. Ligne(2, 672, "P", 300)]));

        Assert.DoesNotContain(import.Lignes, l => l.Code is "0AP" or "P");
    }

    [Fact]
    public void Un_X_trop_pres_d_un_mot_de_libelle_rend_la_lettre_ambigue_et_signalee_au_lieu_d_etre_ecarte()
    {
        // « Parent seul ayant élevé un enfant ........ L » : le « X » (x = 147) touche un mot de libellé (fin à x = 150) : ni case vide, ni case cochée, mais signalé.
        var libelle = Ligne(2, 700, "Parent seul ayant elevé un", 20);
        var import = Reussi(AnalyserPage2([.. SituationC(), .. libelle, .. Ligne(2, 700, "......", 160), .. Ligne(2, 700, "L", 205), Valeur("X", 702, 147)]));

        Assert.DoesNotContain(import.Lignes, l => l.Code == "0AL");
        var signal = Assert.Single(import.Lignes, l => l.Code == "L");
        Assert.Equal(StatutImport.Ignore, signal.Statut);
        Assert.Contains("signalé", signal.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_X_trop_pres_d_un_mot_de_libelle_rend_la_situation_ambigue()
    {
        var libelle = Ligne(2, 778, "Marié(e)s et pacsé(e)s", 30);
        var import = Reussi(AnalyserPage2([.. libelle, .. Ligne(2, 778, "......", 168), .. Ligne(2, 778, "M", 212), Valeur("X", 780, 150)]));

        AssertIgnore(import, "Situation", "ambigu");
        Assert.DoesNotContain("Situation", Appliques(import));
    }

    [Fact]
    public void Une_ligne_a_code_sans_deux_points_dans_le_recapitulatif_est_listee_code_non_lu_sans_valeur()
    {
        var import = Reussi("1AJ Salaires sans valeur 12345", "5XY Série 5 sans valeur 777", "1BJ Salaires : 1");

        foreach (var code in new[] { "1AJ", "5XY" })
        {
            var l = Ligne(import, code);
            Assert.Equal(StatutImport.Ignore, l.Statut);
            Assert.Equal(string.Empty, l.Valeur);
            Assert.Contains("code non lu", l.Motif, StringComparison.Ordinal);
            Assert.DoesNotContain("12345", l.Libelle + l.Motif, StringComparison.Ordinal);
        }

        Assert.Equal(["1BJ", "Situation"], Appliques(import));
    }

    [Fact]
    public void Un_X_isole_n_est_jamais_une_lettre()
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), .. Lettre("X", 764), Valeur("X", 780)]));

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
    }

    [Fact]
    public void Cases_L_P_F_du_cadre_A_et_T_du_cadre_B()
    {
        var import = Reussi(AnalyserPage2([
            .. SituationC(),
            .. Lettre("L", 700), Valeur("X", 702), .. Lettre("N", 686), .. Lettre("P", 672), Valeur("X", 674), .. Lettre("F", 658), Valeur("X", 660),
            .. Lettre("T", 588), Valeur("X", 590)]));

        AssertLigne(import, "0AL", "oui", StatutImport.Repris);
        AssertLigne(import, "0AP", "oui", StatutImport.Repris);
        AssertLigne(import, "0AF", "oui", StatutImport.Repris);
        AssertLigne(import, "0BT", "oui", StatutImport.Repris);
        Assert.Equal("Case L — personne seule ayant élevé un enfant", Ligne(import, "0AL").Libelle);
    }

    [Fact]
    public void Une_lettre_sans_valeur_est_une_case_vide_non_listee()
    {
        var import = Reussi(AnalyserPage2([.. SituationC(), .. Lettre("L", 700), .. Lettre("T", 588), .. Lettre("F", 556, 500)]));

        Assert.Equal(["1AJ", "Situation"], Appliques(import));
        Assert.DoesNotContain(import.Lignes, l => l.Code is "0AL" or "0BT" or "0CF");
    }

    [Fact]
    public void Les_lettres_non_gerees_du_cadre_A_sont_listees_sans_valeur()
    {
        var import = Reussi(AnalyserPage2([.. SituationC(), .. Lettre("W", 644), Valeur("X", 646), .. Lettre("S", 630), Valeur("X", 632), .. Lettre("G", 616), Valeur("X", 618)]));

        foreach (var lettre in new[] { "W", "S", "G" })
        {
            AssertIgnore(import, "a/" + lettre, "non gérée");
            Assert.Equal(string.Empty, Ligne(import, "a/" + lettre).Valeur);
        }
    }

    [Fact]
    public void Cadre_C_les_nombres_isoles_sur_le_meme_y_donnent_les_personnes_a_charge()
    {
        var import = Reussi(AnalyserPage2([
            .. SituationC(),
            .. Lettre("F", 556, 500), Valeur("2", 557, 557), .. Lettre("G", 542, 500), Valeur("1", 543, 557), .. Lettre("H", 528, 500), Valeur("1", 527, 557), .. Lettre("I", 514, 500), Valeur("0", 514, 557),
            .. Lettre("R", 500, 500), Valeur("3", 501, 557)]));

        AssertLigne(import, "0CF", "2", StatutImport.Repris);
        AssertLigne(import, "0CG", "1", StatutImport.Repris);
        AssertLigne(import, "0CH", "1", StatutImport.Repris);
        AssertLigne(import, "0CI", "0", StatutImport.Repris);
        AssertIgnore(import, "c/R", "non gérée");
        Assert.Equal(string.Empty, Ligne(import, "c/R").Valeur);
    }

    [Fact]
    public void Les_annees_de_naissance_des_enfants_ne_sont_jamais_appariees_a_une_lettre()
    {
        var import = Reussi(AnalyserPage2([
            .. SituationC(), .. Lettre("F", 556, 500), Valeur("2", 557, 557),
            Valeur("2012", 553, 418), Valeur("2015", 553, 446), Valeur("2019", 553.5, 472)]));
        // Les années sont 3 points sous la ligne de F : D38 range la lettre F à x = 500 (colonne de droite) ; une année à moins de 0,5 point de la ligne de base serait le mot qui précède F (conduite perdue).

        AssertLigne(import, "0CF", "2", StatutImport.Repris);
        Assert.DoesNotContain(import.Lignes, l => l.Valeur.Contains("201", StringComparison.Ordinal));
        AssertIgnore(import, "NaissanceEnfants", "à saisir");
    }

    [Fact]
    public void Cadre_C_deux_nombres_sur_la_ligne_d_une_lettre_sont_ambigus_et_une_meme_lettre_deux_fois_aussi()
    {
        var deuxNombres = Reussi(AnalyserPage2([.. SituationC(), .. Lettre("F", 556, 500), Valeur("2", 557, 557), Valeur("3", 556, 500)]));
        Assert.DoesNotContain(deuxNombres.Lignes, l => l.Code == "0CF");
        Assert.Contains(deuxNombres.Lignes, l => l.Code == "F" && l.Statut == StatutImport.Ignore && l.Motif!.Contains("ambigu", StringComparison.Ordinal));

        var deuxFois = Reussi(AnalyserPage2([.. SituationC(), .. Lettre("F", 556, 500), Valeur("2", 557, 557), .. Lettre("F", 300, 500), Valeur("1", 300, 557)]));
        Assert.DoesNotContain(deuxFois.Lignes, l => l.Code == "0CF");
        Assert.Contains(deuxFois.Lignes, l => l.Code == "F" && l.Motif!.Contains("signalé", StringComparison.Ordinal));
    }

    [Fact]
    public void La_lettre_F_du_cadre_A_et_celle_du_cadre_C_sont_distinguees_par_le_type_de_la_valeur()
    {
        var import = Reussi(AnalyserPage2([.. SituationC(), .. Lettre("F", 658), Valeur("X", 660), .. Lettre("F", 556, 500), Valeur("2", 557, 557)]));

        AssertLigne(import, "0AF", "oui", StatutImport.Repris);
        AssertLigne(import, "0CF", "2", StatutImport.Repris);
    }

    [Fact]
    public void Les_annees_de_naissance_des_enfants_ne_sont_signalees_que_s_il_y_a_des_enfants()
    {
        var sans = Reussi(AnalyserPage2([.. SituationC(), .. Lettre("F", 556, 500)]));
        Assert.DoesNotContain(sans.Lignes, l => l.Code == "NaissanceEnfants");
    }

    [Fact]
    public void Un_pdf_du_millesime_precedent_garde_les_lettres_reprises_et_marque_les_montants_a_verifier()
    {
        var import = Reussi(Doc(2024, [.. Lettre("M", 778), Valeur("X", 780)], "1AJ Salaires : 100"));

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
        AssertLigne(import, "1AJ", "100", StatutImport.AVerifier);
        Assert.True(import.AnneePrecedente);
    }

    [Fact]
    public void Les_compteurs_comptent_les_lignes_par_statut()
    {
        var import = Reussi("1AJ Salaires : 100", "1BJ Salaires : 200", "5XY Série 5 : 5", "ØIF Autre : 7", "1AJ Rappel : 100");

        Assert.Equal(1, import.NombreRepris);
        Assert.Equal(2, import.NombreAVerifier);
        Assert.Equal(3, import.NombreIgnores);   // 5XY, ØIF (code non reconnu) et 0DA (D39 : libellé « date de naissance » absent, signalé) ; situation C : aucune ligne 0DB
        Assert.Equal(3, import.LignesAppliquees.Count());
    }

    // --- Marque de case (D36) ------------------------------------------------------------------------------------------------------------------------

    private static MotPositionne Marque(string texte, double y, string? police = null, double x = 147) => new(2, texte, x, x + 6, y, police);

    [Theory]
    [InlineData("X")]
    [InlineData("x")]
    [InlineData("\u2713")]
    [InlineData("\u2714")]
    [InlineData("\u25A0")]
    [InlineData("\u00FC")]
    [InlineData("\U0001F5F8")]
    public void Un_caractere_isole_quelconque_est_une_marque_de_case(string marque)
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Marque(marque, 780)]));

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
    }

    [Theory]
    [InlineData("ABCDEF+ZapfDingbats")]
    [InlineData("ZapfDingbats")]
    [InlineData("XYZABC+ITCZapfDingbatsStd")]
    [InlineData("Wingdings")]
    [InlineData("ABCDEF+Wingdings-Regular")]
    [InlineData("webdings")]
    [InlineData("Dingbats")]
    public void Un_chiffre_en_police_de_pictogrammes_est_une_marque(string police)
    {
        // Le ✔ de ZapfDingbats peut être extrait « 4 » : en police de pictogrammes, tout caractère isolé est une marque.
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Marque("4", 780, police)]));

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Helvetica")]
    [InlineData("ABCDEF+ArialMT")]
    public void Un_chiffre_en_police_ordinaire_reste_un_entier_et_non_une_marque(string? police)
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Marque("4", 780, police)]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
    }

    [Theory]
    [InlineData("M")]
    [InlineData("C")]
    [InlineData("D")]
    [InlineData("V")]
    [InlineData("O")]
    [InlineData("L")]
    [InlineData("N")]
    [InlineData("P")]
    [InlineData("F")]
    [InlineData("W")]
    [InlineData("S")]
    [InlineData("G")]
    [InlineData("T")]
    public void Une_lettre_de_case_n_est_pas_une_marque(string lettre)
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Marque(lettre, 780)]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
    }

    [Theory]
    [InlineData(".")]
    [InlineData("\u2026")]
    [InlineData("\u00B7")]
    [InlineData("_")]
    [InlineData(" ")]
    [InlineData("\u200B")]
    [InlineData("XX")]
    [InlineData("\u2713\u2713")]
    public void Un_point_de_conduite_un_blanc_ou_plusieurs_caracteres_ne_sont_pas_une_marque(string texte)
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Marque(texte, 780)]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
    }

    [Fact]
    public void Une_marque_non_isolee_autre_que_X_est_du_texte_de_libelle()
    {
        // « à » collé au mot « Libellé » (à moins de 12 points) : texte de libellé, pas une marque.
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Marque("\u00E0", 779, null, 84)]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
    }

    [Fact]
    public void Un_X_non_isole_reste_ambigu_et_signale()
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Marque("X", 779, null, 84)]));

        AssertIgnore(import, "Situation", "ambigu");
    }

    [Fact]
    public void Une_marque_a_plus_de_quatre_points_de_la_ligne_de_la_lettre_n_est_pas_appariee()
    {
        // D37 : sans interligne mesurable (une seule ligne de lettres dans la zone), la tolérance est de 4 points ; 4,5 points d'écart : non apparié.
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Marque("\u2713", 782.5)]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
    }

    [Fact]
    public void Deux_marques_de_formes_differentes_sur_le_y_d_une_lettre_sont_ambigues()
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Marque("\u2713", 780), Marque("x", 777, null, 200)]));

        AssertIgnore(import, "Situation", "ambigu");
    }

    [Fact]
    public void Deux_situations_marquees_ne_sont_pas_reprises()
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), .. Lettre("D", 750), Marque("\u2713", 780), Marque("\u2713", 752)]));

        AssertIgnore(import, "Situation", "plusieurs");
    }

    [Fact]
    public void Une_marque_sous_l_intitule_Personnes_a_charge_est_hors_de_la_zone_de_saisie_des_cadres_A_et_B()
    {
        // Intitulé « Personnes à charge » à y = 730 : une marque à y = 710 (même y que la lettre F) n'est pas une marque des cadres A et B.
        var import = Reussi(AnalyserPage2([.. SituationC(), .. Ligne(2, 730, "C Personnes \u00E0 charge"), .. Lettre("F", 708, 500), Marque("\u2713", 709)]));

        AssertLigne(import, "Situation", "C", StatutImport.Repris);
        Assert.DoesNotContain(import.Lignes, l => l.Code == "0AF" && l.Statut == StatutImport.Repris);
    }

    [Fact]
    public void Une_marque_au_dessus_de_l_intitule_Personnes_a_charge_est_dans_la_zone()
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Marque("\u2713", 780), .. Ligne(2, 730, "C PERSONNES A CHARGE"), .. Lettre("F", 708, 500), Valeur("3", 709, 557)]));

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
        AssertLigne(import, "0CF", "3", StatutImport.Repris);
    }

    [Fact]
    public void Sans_intitule_la_limite_est_la_lettre_la_plus_haute_appariee_a_un_entier()
    {
        // Pas d'intitulé : la lettre F (y = 556) appariée à l'entier 3 fixe la limite ; la marque à y = 558 (même y qu'une lettre G) est sous le cadre A/B.
        var import = Reussi(AnalyserPage2([.. SituationC(), .. Lettre("F", 556, 500), Valeur("3", 557, 557), .. Lettre("G", 540, 500), Marque("\u2713", 541)]));

        AssertLigne(import, "0CF", "3", StatutImport.Repris);
        Assert.DoesNotContain(import.Lignes, l => l.Statut == StatutImport.Repris && l.Code == "0AL");
        Assert.DoesNotContain(import.Lignes, l => l.Code == "a/G");
    }

    [Fact]
    public void Sans_intitule_ni_entier_la_zone_est_la_page_entiere()
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 556), Marque("\u2713", 557)]));

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
    }

    [Fact]
    public void Sans_intitule_la_limite_est_la_plus_haute_des_lettres_appariees_et_non_la_plus_basse()
    {
        // Lettres F (y = 556) et G (y = 300) appariées à des entiers : la limite est 556 ; la marque à y = 400 (entre les deux) est sous la limite, donc hors zone. La limite ne vaut que pour la
        // colonne de droite (D39 : la colonne de gauche porte tout le cadre A, sous l'intitulé du cadre C) : la lettre M et sa marque sont donc placées dans la colonne de droite (x = 400).
        var import = Reussi(AnalyserPage2([.. SituationC(), .. Lettre("F", 556, 500), Valeur("3", 557, 557), .. Lettre("G", 300, 500), Valeur("1", 301, 557), .. Lettre("M", 399, 400), Marque("\u2713", 400, null, 407)]));

        AssertLigne(import, "Situation", "C", StatutImport.Repris);
        Assert.DoesNotContain(import.Lignes, l => l.Code == "Situation" && l.Valeur == "M");
    }

    [Theory]
    [InlineData("\u00B2", null)]
    [InlineData("\u00BD", "Helvetica")]
    [InlineData("\u0663", "ArialMT")]
    public void Un_nombre_non_ascii_hors_police_de_pictogrammes_n_est_pas_une_marque(string texte, string? police)
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Marque(texte, 780, police)]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
    }

    [Fact]
    public void Un_nombre_non_ascii_en_police_de_pictogrammes_est_une_marque()
    {
        var import = Reussi(AnalyserPage2([.. Lettre("M", 778), Marque("\u00B2", 780, "Wingdings")]));

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
    }

    [Fact]
    public void Une_marque_entouree_d_espaces_est_comparee_sans_espaces()
    {
        // D36 : le texte est comparé sans espaces autour, puis un seul point de code.
        AssertLigne(Reussi(AnalyserPage2([.. Lettre("M", 778), Marque(" \u2713 ", 780)])), "Situation", "M", StatutImport.Repris);
        AssertIgnore(Reussi(AnalyserPage2([.. Lettre("M", 778), Marque(" \u2713 x", 780)])), "Situation", "aucune situation cochée");
    }

    [Fact]
    public void Le_cadre_C_est_lu_quel_que_soit_l_ordre_des_mots_dans_le_flux()
    {
        List<MotPositionne> avant = [Valeur("3", 709, 557), .. Lettre("F", 708, 500), .. Ligne(2, 730, "C Personnes \u00E0 charge"), .. Lettre("M", 778), Marque("\u2713", 780)];
        List<MotPositionne> apres = [.. Lettre("M", 778), Marque("\u2713", 780), .. Ligne(2, 730, "C Personnes \u00E0 charge"), .. Lettre("F", 708, 500), Valeur("3", 709, 557)];

        var a = Reussi(AnalyserPage2([.. avant]));
        var b = Reussi(AnalyserPage2([.. apres]));

        AssertLigne(a, "0CF", "3", StatutImport.Repris);
        AssertLigne(b, "0CF", "3", StatutImport.Repris);
        AssertLigne(a, "Situation", "M", StatutImport.Repris);
        Assert.Equal(b.Lignes.Select(l => (l.Code, l.Valeur, l.Statut)), a.Lignes.Select(l => (l.Code, l.Valeur, l.Statut)));
    }

    // --- Capture (debugger, 0.13.3) : page 2 du PDF réel reproduite au niveau des mots (empreinte format 2, foyer fictif) ------------------------------
    // Faits de l'empreinte : « [y=778] [x=037] Marié(e)s . . . . M [x=177] Célibataire . . . . C » (un seul segment jusqu'à M : écart < taille de police) ;
    // marque « [y=780] [x=147] X {police=Helvetica} » extraite en dernier ; cadre C « [y=709] [x=557] 9 » contre « … F » (y=708). Le cerfa est en DaxPro (~8 pt) :
    // ExtracteurPdf.MotsDePage coupe un mot à chaque espace (glyphe ou écart > 0,15 × taille) ; les points espacés « . . . » donnent donc des mots « . » distincts,
    // et la lettre est un mot séparé.

    private const string PoliceCerfa = "ABCDEF+DaxPro";

    /// <summary>Points de conduite de <paramref name="debut"/> à <paramref name="fin"/> : espacés (un mot « . » de 2 pt tous les 4 pt, comme le PDF réel) ou contigus (un seul mot, comme les fixtures).</summary>
    private static List<MotPositionne> Conduite(double debut, double fin, double y, bool espaces)
    {
        if (!espaces)
        {
            return [new MotPositionne(2, "........", debut, fin, y, PoliceCerfa)];
        }

        var mots = new List<MotPositionne>();
        for (var x = debut; x + 2 <= fin; x += 4)
        {
            mots.Add(new MotPositionne(2, ".", x, x + 2, y, PoliceCerfa));
        }

        return mots;
    }

    /// <summary>
    /// Page 2 du PDF réel (cadres A et C) : ligne « Marié(e)s . . . M » (y = <paramref name="yLigne"/>), puis, si <paramref name="avecCelibataire"/>, « Célibataire . . . C » sur la même ligne (x = 177) ;
    /// intitulé « Personnes à charge » ; « Enfants . . . F » (y = 708,3) ; l'entier « 3 » (x = 557, y = 709,4) ; la marque « X » Helvetica (x = 147, y = <paramref name="yMarque"/>) en dernier.
    /// </summary>
    private static List<MotPositionne> Page2Reelle(bool pointsEspaces, double yLigne, double yMarque, bool avecCelibataire)
    {
        List<MotPositionne> mots = [new MotPositionne(2, "Marié(e)s", 37, 71, yLigne, PoliceCerfa), .. Conduite(75, 154, yLigne, pointsEspaces), new MotPositionne(2, "M", 157, 163.5, yLigne, PoliceCerfa)];
        if (avecCelibataire)
        {
            mots.AddRange([new MotPositionne(2, "Célibataire", 177, 214, yLigne, PoliceCerfa), .. Conduite(218, 290, yLigne, pointsEspaces), new MotPositionne(2, "C", 293, 298.5, yLigne, PoliceCerfa)]);
        }

        mots.AddRange([new MotPositionne(2, "C", 37, 42, 730, PoliceCerfa), new MotPositionne(2, "Personnes", 46, 86, 730, PoliceCerfa), new MotPositionne(2, "à", 89, 93, 730, PoliceCerfa),
            new MotPositionne(2, "charge", 96, 122, 730, PoliceCerfa)]);
        mots.AddRange([new MotPositionne(2, "Enfants", 40, 70, 708.3, PoliceCerfa), .. Conduite(74, 540, 708.3, pointsEspaces), new MotPositionne(2, "F", 544, 548.5, 708.3, PoliceCerfa)]);
        mots.Add(new MotPositionne(2, "3", 557, 561.5, 709.4, "Helvetica"));
        // Surcouche de saisie : extraite après tout le texte du cerfa.
        mots.Add(new MotPositionne(2, "X", 147, 152.6, yMarque, "Helvetica"));
        return mots;
    }

    [Fact]
    public void Capture_pdf_reel_page2_situation_M_et_0CF_3_points_espaces_ecart_2_8_et_celibataire_sur_la_meme_ligne()
    {
        // Reproduction fidèle : attendu situation M, 0CF = 3 ; en 0.13.3 « aucune situation cochée ».
        var import = Reussi(AnalyserPage2([.. Page2Reelle(pointsEspaces: true, yLigne: 777.6, yMarque: 780.4, avecCelibataire: true)]));

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
        AssertLigne(import, "0CF", "3", StatutImport.Repris);
    }

    /// <summary>Isolement des règles : chaque variante ne garde qu'un des trois écarts au cas des fixtures (points contigus, |Δy| ≤ 2, une seule lettre sur la ligne).</summary>
    [Theory]
    [InlineData(false, 778.0, 779.6, false)] // contrôle : forme des fixtures (attendu vert)
    [InlineData(true, 778.0, 779.6, false)]  // seul écart : points de conduite espacés (« . » par mot)
    [InlineData(false, 777.6, 780.4, false)] // seul écart : |Δy| = 2,8 > ToleranceValeur
    [InlineData(false, 778.0, 779.6, true)]  // seul écart : « Célibataire . . . C » sur la même ligne que M
    public void Capture_pdf_reel_page2_variante(bool pointsEspaces, double yLigne, double yMarque, bool avecCelibataire)
    {
        var import = Reussi(AnalyserPage2([.. Page2Reelle(pointsEspaces, yLigne, yMarque, avecCelibataire)]));

        // Comparaison globale : le message d'échec montre la situation (valeur, motif) et 0CF (valeur, motif) obtenus.
        var situation = Ligne(import, "Situation");
        var cf = import.Lignes.FirstOrDefault(l => l.Code == "0CF");
        Assert.Equal(("M", (string?)null, "3", (string?)null), (situation.Valeur, situation.Motif, cf?.Valeur ?? "absente", cf?.Motif));
    }

    // --- Appariement par la position de la lettre (D37) ----------------------------------------------------------------------------------------------

    private const string Helvetica = "Helvetica";

    /// <summary>Conduite contiguë puis lettre : la lettre est un glyphe de 6 points à l'abscisse <paramref name="x"/>.</summary>
    private static List<MotPositionne> LettreSeule(string lettre, double y, double x) => [new(2, "........", x - 50, x - 4, y), new(2, lettre, x, x + 6, y)];

    private static List<MotPositionne> EnCerfa(IEnumerable<MotPositionne> mots) => [.. mots.Select(m => m with { Police = PoliceCerfa })];

    [Theory]
    [InlineData(160)]
    [InlineData(147)]
    public void La_marque_a_droite_ou_a_gauche_de_la_lettre_est_appariee(double x)
    {
        var import = Reussi(AnalyserPage2([.. LettreSeule("M", 778, 150), Marque("\u2713", 779, null, x)]));

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
    }

    [Theory]
    [InlineData(781.5)]
    [InlineData(774.5)]
    public void Une_marque_a_3_5_points_de_la_ligne_de_la_lettre_est_appariee(double y)
    {
        var import = Reussi(AnalyserPage2([.. LettreSeule("M", 778, 150), Marque("\u2713", y)]));

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
    }

    [Fact]
    public void Deux_lignes_voisines_M_a_778_et_D_a_767_la_marque_a_780_4_est_celle_de_M()
    {
        var import = Reussi(AnalyserPage2([.. LettreSeule("M", 778, 150), .. LettreSeule("D", 767, 150), Marque("X", 780.4, Helvetica)]));

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
    }

    [Fact]
    public void Zero_marque_est_signale()
    {
        var import = Reussi(AnalyserPage2([.. LettreSeule("M", 778, 150), .. LettreSeule("D", 767, 150)]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
    }

    [Fact]
    public void Deux_marques_rattachees_a_la_meme_lettre_sont_ambigues()
    {
        var import = Reussi(AnalyserPage2([.. LettreSeule("M", 778, 150), Marque("\u2713", 779, null, 140), Marque("\u2713", 779, null, 165)]));

        AssertIgnore(import, "Situation", "ambigu");
    }

    [Fact]
    public void Une_marque_a_egale_distance_de_deux_lettres_en_x_est_ambigue()
    {
        // M à 150..156, C à 250..256 : une marque à 200..206 est à 44 points des deux glyphes.
        var import = Reussi(AnalyserPage2([.. LettreSeule("M", 778, 150), .. LettreSeule("C", 778, 250), Marque("\u2713", 779, null, 200)]));

        AssertIgnore(import, "Situation", "ambigu");
    }

    [Fact]
    public void Une_marque_a_egale_distance_de_deux_lignes_n_est_pas_appariee()
    {
        // D38 : lignes à 778 et 768 (interligne 10), une marque à 773 est à 5 points de chacune : hors fenêtre (Δy ≤ 4) et non strictement inférieure à la moitié de l'interligne.
        var import = Reussi(AnalyserPage2([.. LettreSeule("M", 778, 150), .. LettreSeule("D", 768, 150), Marque("\u2713", 773)]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
    }

    [Fact]
    public void Une_marque_est_rattachee_a_la_ligne_la_plus_proche_si_elle_est_a_moins_de_la_moitie_de_l_interligne()
    {
        // Interligne 10 : tolérance 5 (stricte), plafonnée à 4 (D38) ; une marque à 6 points de M et à 4 de D est rattachée à D.
        var import = Reussi(AnalyserPage2([.. LettreSeule("M", 778, 150), .. LettreSeule("D", 768, 150), Marque("\u2713", 772)]));

        AssertLigne(import, "Situation", "D", StatutImport.Repris);
    }

    [Fact]
    public void Une_saisie_Helvetica_X_collee_a_un_mot_du_cerfa_est_une_marque()
    {
        // Mot DaxPro « Célibataire » à 3 points du X : le X n'est pas isolé ; la police différente de celle du cerfa en fait une saisie.
        List<MotPositionne> page = [.. EnCerfa(Lettre("M", 778)), .. EnCerfa(Ligne(2, 778, "Célibataire", 158)), Marque("X", 779.6, Helvetica)];

        AssertLigne(Reussi(AnalyserPage2([.. page])), "Situation", "M", StatutImport.Repris);
    }

    [Fact]
    public void Un_autre_caractere_saisi_non_isole_est_une_marque_si_sa_police_differe_de_celle_du_cerfa()
    {
        List<MotPositionne> page = [.. EnCerfa(Lettre("M", 778)), .. EnCerfa(Ligne(2, 778, "Célibataire", 158)), Marque("\u2713", 779.6, Helvetica)];

        AssertLigne(Reussi(AnalyserPage2([.. page])), "Situation", "M", StatutImport.Repris);
    }

    [Fact]
    public void Sans_police_connue_le_X_colle_a_un_mot_reste_ambigu_et_un_autre_caractere_du_libelle()
    {
        List<MotPositionne> sansPolice = [.. Lettre("M", 778), .. Ligne(2, 778, "Célibataire", 158)];

        AssertIgnore(Reussi(AnalyserPage2([.. sansPolice, Marque("X", 779.6)])), "Situation", "ambigu");
        AssertIgnore(Reussi(AnalyserPage2([.. sansPolice, Marque("\u2713", 779.6)])), "Situation", "aucune situation cochée");
    }

    [Fact]
    public void Un_caractere_de_la_police_dominante_n_est_pas_une_saisie()
    {
        // Tout le texte, marque comprise, est en Helvetica : pas d'indice de police, D36 s'applique (caractère non isolé = libellé).
        List<MotPositionne> page = [.. Lettre("M", 778).Select(m => m with { Police = Helvetica }), .. Ligne(2, 778, "Célibataire", 158).Select(m => m with { Police = Helvetica }), Marque("\u2713", 779.6, Helvetica)];

        AssertIgnore(Reussi(AnalyserPage2([.. page])), "Situation", "aucune situation cochée");
    }

    [Fact]
    public void La_police_du_cerfa_est_la_plus_frequente_sans_prefixe_et_sans_indice_a_egalite()
    {
        Assert.Equal("DaxPro", AnalyseDeclaration.PoliceDuCerfa([new(2, "a", 0, 1, 0, "ABCDEF+DaxPro"), new(2, "b", 0, 1, 0, "XYZABC+DaxPro"), new(2, "c", 0, 1, 0, Helvetica), new(2, "d", 0, 1, 0, null)]));
        Assert.Null(AnalyseDeclaration.PoliceDuCerfa([new(2, "a", 0, 1, 0, "DaxPro"), new(2, "b", 0, 1, 0, Helvetica)]));
        Assert.Null(AnalyseDeclaration.PoliceDuCerfa([new(2, "a", 0, 1, 0, null)]));
    }

    [Fact]
    public void Un_entier_saisi_non_isole_dans_une_police_differente_du_cerfa_est_lu()
    {
        // « 3 » Helvetica collé à un mot DaxPro : sans l'indice de police il n'est pas isolé (0CF absente) ; avec, 0CF = 3.
        List<MotPositionne> cerfa = [.. EnCerfa(SituationC()), .. EnCerfa(LettreSeule("F", 708, 540)), .. EnCerfa(Ligne(2, 709, "xy", 548))];
        var saisi = new MotPositionne(2, "3", 556, 562, 709.4, Helvetica);

        AssertLigne(Reussi(AnalyserPage2([.. cerfa, saisi])), "0CF", "3", StatutImport.Repris);
        Assert.DoesNotContain(Reussi(AnalyserPage2([.. cerfa.Select(m => m with { Police = null }), saisi with { Police = null }])).Lignes, l => l.Code == "0CF" && l.Statut == StatutImport.Repris);
    }

    [Fact]
    public void Dans_le_cadre_C_l_entier_est_rattache_a_la_lettre_la_plus_proche_en_x_F_et_G_sur_une_meme_ligne()
    {
        var import = Reussi(AnalyserPage2([.. SituationC(), .. LettreSeule("F", 708.3, 300), .. LettreSeule("G", 708.3, 540), new MotPositionne(2, "3", 310, 316, 709.4), new MotPositionne(2, "2", 550, 556, 709.4)]));

        AssertLigne(import, "0CF", "3", StatutImport.Repris);
        AssertLigne(import, "0CG", "2", StatutImport.Repris);
    }

    [Fact]
    public void Dans_le_cadre_C_un_entier_a_egale_distance_de_F_et_de_G_est_ambigu()
    {
        // F : 400..406 ; G : 520..526 ; entier à 460..466 : 54 points de chacune (dans la fenêtre de 60 points de D38).
        var import = Reussi(AnalyserPage2([.. SituationC(), .. LettreSeule("F", 708.3, 400), .. LettreSeule("G", 708.3, 520), new MotPositionne(2, "3", 460, 466, 709.4)]));

        AssertIgnore(import, "F", "ambigu");
        AssertIgnore(import, "G", "ambigu");
        Assert.DoesNotContain(import.Lignes, l => l.Code is "0CF" or "0CG");
    }

    [Fact]
    public void Un_seul_point_de_conduite_ou_des_points_trop_espaces_ne_font_pas_une_lettre()
    {
        List<MotPositionne> unSeul = [new(2, ".", 140, 142, 778), new(2, "M", 150, 156, 778), new(2, "\u2713", 147, 153, 779)];
        List<MotPositionne> espaces = [new(2, ".", 120, 122, 778), new(2, ".", 140, 142, 778), new(2, "M", 150, 156, 778), new(2, "\u2713", 147, 153, 779)];

        AssertIgnore(Reussi(AnalyserPage2([.. unSeul])), "Situation", "aucune situation cochée");
        AssertIgnore(Reussi(AnalyserPage2([.. espaces])), "Situation", "aucune situation cochée");
    }

    // --- Capture (debugger, 0.13.4) : page 2 du PDF réel d'après l'empreinte format 3 (coordonnées exactes des glyphes, FOYER FICTIF) -------------------------
    // Faits : lettres du cadre A (M 134,0 ; 777,7 … G 277,4 ; 315,2), cadre B T (550,5 ; 780,2) en DaxPro-Medium, cadre C (F 526,2 ; 708,4 …), cadre D (J, N) ;
    // saisies extraites en dernier : « X » Helvetica (147,0 ; 780,0), « 3 » police inconnue (557,0 ; 709,0), années de naissance fictives (x 418/446/472 ; y 687).
    // Points de conduite espacés (un mot « . » par point) ; libellés en police du cerfa. La police des lettres autres que T est inconnue : elle est paramétrée.

    private const string DaxRegular = "ABCDEF+DaxPro-Regular";
    private const string DaxMedium = "ABCDEF+DaxPro-Medium";
    private const string DaxBold = "ABCDEF+DaxPro-Bold";

    /// <summary>« libellé . . . . L » : libellé à <paramref name="xLibelle"/>, points espacés (2 pt tous les 4 pt) jusqu'à 2 pt avant le glyphe de la lettre (largeur 5,5 pt).</summary>
    private static List<MotPositionne> LigneCerfa0134(string libelle, double xLibelle, string lettre, double x, double y, string? policeLettre, string policePoints)
    {
        List<MotPositionne> mots = [new(2, libelle, xLibelle, xLibelle + (6 * libelle.Length), y, DaxRegular)];
        for (var p = xLibelle + (6 * libelle.Length) + 4; p + 2 <= x - 2; p += 4)
        {
            mots.Add(new(2, ".", p, p + 2, y, policePoints));
        }

        mots.Add(new(2, lettre, x, x + 5.5, y, policeLettre));
        return mots;
    }

    private static List<MotPositionne> Page2Reelle0134(string? policeA, string? policeT, string? policeCD, string policePoints, bool avecIntitule)
    {
        var mots = new List<MotPositionne>();
        void A(string libelle, double xl, string lettre, double x, double y) => mots.AddRange(LigneCerfa0134(libelle, xl, lettre, x, y, policeA, policePoints));
        void CD(string libelle, string lettre, double x, double y) => mots.AddRange(LigneCerfa0134(libelle, 330, lettre, x, y, policeCD, policePoints));

        // Cadre A.
        A("Maries", 37, "M", 134.0, 777.7);
        A("Celibataire", 177, "C", 273.2, 777.7);
        A("Divorces", 37, "D", 134.0, 767.0);
        A("Veuf", 177, "V", 273.2, 767.0);
        A("Pacses", 37, "O", 134.0, 756.3);
        A("Invalidite", 37, "B", 274.5, 693.5);
        A("Ancien", 37, "Y", 201.6, 676.0);
        A("Mariage", 37, "Z", 201.6, 659.9);
        A("Deces", 37, "Z", 201.6, 643.9);
        A("Seul", 37, "L", 278.8, 536.7);
        A("Enfant", 37, "N", 277.0, 520.7);
        A("Parent", 37, "P", 277.9, 483.2);
        A("Pension", 37, "F", 278.7, 461.8);
        A("Combattant", 37, "W", 275.8, 349.3);
        A("Pension", 37, "S", 278.3, 326.9);
        A("Veuve", 37, "G", 277.4, 315.2);

        // Cadre B.
        mots.AddRange(LigneCerfa0134("Rattachement", 330, "T", 550.5, 780.2, policeT, policePoints));

        // Cadres C et D.
        if (avecIntitule)
        {
            mots.AddRange([new(2, "C", 330, 335, 725, DaxRegular), new(2, "Personnes", 339, 379, 725, DaxRegular), new(2, "à", 382, 386, 725, DaxRegular), new(2, "charge", 389, 415, 725, DaxRegular)]);
        }

        CD("Enfants", "F", 526.2, 708.4);
        CD("Invalides", "G", 524.9, 675.0);
        CD("Alternee", "H", 524.9, 542.4);
        CD("AlterneeInv", "I", 527.5, 509.0);
        CD("Titulaires", "R", 526.0, 365.4);
        CD("Majeurs", "J", 545.9, 285.0);
        CD("Maries", "N", 543.0, 274.3);

        // Surcouche de saisie, extraite après tout le texte du cerfa (années de naissance fictives).
        mots.AddRange([new(2, "2010", 418, 435.6, 687, null), new(2, "2012", 446, 463.6, 687, null), new(2, "2015", 472, 489.6, 687, null)]);
        mots.Add(new(2, "3", 557.0, 561.4, 709.0, null));
        mots.Add(new(2, "X", 147.0, 152.3, 780.0, Helvetica));
        return mots;
    }

    private static (string? Situation, string? Motif, string Cf, string? MotifCf, string? Cerfa) Lire0134(List<MotPositionne> page2)
    {
        var import = Reussi(AnalyserPage2([.. page2]));
        var situation = Ligne(import, "Situation");
        var cf = import.Lignes.FirstOrDefault(l => l.Code == "0CF");
        return (situation.Valeur, situation.Motif, cf?.Valeur ?? "absente", cf?.Motif, AnalyseDeclaration.PoliceDuCerfa(page2));
    }

    [Fact]
    public void Capture_pdf_reel_0134_situation_M_et_0CF_3_lettres_du_cerfa_en_DaxPro_Medium()
    {
        // Lettres de case en DaxPro-Medium (comme T, seule police de lettre connue), libellés et points en DaxPro-Regular : attendu situation M, 0CF = 3.
        var page2 = Page2Reelle0134(DaxMedium, DaxMedium, DaxMedium, DaxRegular, avecIntitule: true);

        Assert.Equal(("M", (string?)null, "3", (string?)null, (string?)"DaxPro-Regular"), Lire0134(page2));
    }

    /// <summary>Isolement des hypothèses : police des lettres du cadre A, de T, des lettres des cadres C et D, des points de conduite ; intitulé « Personnes à charge » présent ou non.</summary>
    [Theory]
    [InlineData(DaxRegular, DaxMedium, DaxRegular, DaxRegular, true)]  // T seul en Medium (règle (b) sur T seulement)
    [InlineData(DaxRegular, DaxMedium, DaxRegular, DaxRegular, false)]
    [InlineData(DaxRegular, DaxMedium, DaxMedium, DaxRegular, true)]   // T et cadres C-D en Medium
    [InlineData(DaxRegular, DaxMedium, DaxBold, DaxRegular, true)]     // cadres C-D en Bold
    [InlineData(DaxMedium, DaxMedium, DaxMedium, DaxRegular, true)]    // toutes les lettres en Medium
    [InlineData(DaxMedium, DaxMedium, DaxMedium, DaxRegular, false)]
    [InlineData(DaxRegular, DaxRegular, DaxRegular, DaxRegular, true)] // T en police du cerfa (hypothèse (a))
    [InlineData(DaxMedium, DaxMedium, DaxMedium, DaxMedium, true)]     // lettres et points en Medium : police du cerfa = Medium, T lettre (hypothèse (a))
    [InlineData(null, DaxMedium, null, DaxRegular, true)]              // police des lettres inconnue
    public void Capture_pdf_reel_0134_variante(string? policeA, string? policeT, string? policeCD, string policePoints, bool avecIntitule)
    {
        var page2 = Page2Reelle0134(policeA, policeT, policeCD, policePoints, avecIntitule);
        var (situation, motif, cf, motifCf, _) = Lire0134(page2);
        // 0BT (case T du cadre B) : non cochée dans ce foyer ; la marque du cadre A ne doit pas lui être rattachée.
        var bt = Reussi(AnalyserPage2([.. page2])).Lignes.FirstOrDefault(l => l.Code == "0BT")?.Valeur ?? "absente";

        Assert.Equal(("M", (string?)null, "3", (string?)null, "absente"), (situation, motif, cf, motifCf, bt));
    }

    // --- D38 (0.13.5) : variantes d'analyse sur les coordonnées de la capture (FOYER FICTIF) ------------------------------------------------------------

    /// <summary>Page 2 de la capture, sans la marque « X » d'origine, avec les marques données (FOYER FICTIF).</summary>
    private static List<MotPositionne> Page0134Avec(params MotPositionne[] marques)
    {
        var page = Page2Reelle0134(DaxMedium, DaxMedium, DaxMedium, DaxRegular, avecIntitule: true).Where(m => m.Texte != "X").ToList();
        page.AddRange(marques);
        return page;
    }

    private static string Valeur0134(ImportDeclaration import, string code) => import.Lignes.FirstOrDefault(l => l.Code == code)?.Valeur ?? "absente";

    [Fact]
    public void D38_coche_D_a_y_769_3_donne_la_situation_D()
    {
        var import = Reussi(AnalyserPage2([.. Page0134Avec(new MotPositionne(2, "X", 147.0, 152.3, 769.3, Helvetica))]));

        Assert.Equal("D", Ligne(import, "Situation").Valeur);
    }

    [Fact]
    public void D38_coche_C_a_x_286_donne_la_situation_C()
    {
        var import = Reussi(AnalyserPage2([.. Page0134Avec(new MotPositionne(2, "X", 286.0, 291.3, 780.0, Helvetica))]));

        Assert.Equal("C", Ligne(import, "Situation").Valeur);
    }

    [Fact]
    public void D38_T_coche_seul_donne_0BT_et_signale_la_situation()
    {
        var import = Reussi(AnalyserPage2([.. Page0134Avec(new MotPositionne(2, "X", 563.0, 568.3, 780.0, Helvetica))]));

        Assert.Equal("oui", Valeur0134(import, "0BT"));
        AssertIgnore(import, "Situation", "aucune situation cochée");
    }

    [Fact]
    public void D38_symbole_DaxPro_Bold_isole_pres_de_la_ligne_M_sans_marque_signale_la_situation()
    {
        var import = Reussi(AnalyserPage2([.. Page0134Avec(new MotPositionne(2, "\u25A0", 147.0, 152.3, 780.0, DaxBold))]));

        AssertIgnore(import, "Situation", "aucune situation cochée");
    }

    [Fact]
    public void D38_egalite_de_distance_ponderee_est_ambigue()
    {
        // M (x 100) et C (x 220) sur la même ligne ; marque à égale distance en x (54,75 des deux côtés) et à même Δy.
        List<MotPositionne> page = [.. LigneCerfa0134("Maries", 37, "M", 100.0, 777.7, DaxMedium, DaxRegular), .. LigneCerfa0134("Cl", 110, "C", 220.0, 777.7, DaxMedium, DaxRegular),
            new MotPositionne(2, "X", 160.25, 165.25, 780.0, Helvetica)];

        AssertIgnore(Reussi(AnalyserPage2([.. page])), "Situation", "ambigu");
    }

    [Fact]
    public void D38_valeur_hors_fenetre_en_x_n_est_pas_appariee()
    {
        // Δx = 210 - 139,5 = 70,5 > 60 : non appariée, donc aucune situation cochée.
        List<MotPositionne> page = [.. LigneCerfa0134("Maries", 37, "M", 134.0, 777.7, DaxMedium, DaxRegular), new MotPositionne(2, "X", 210.0, 215.3, 777.7, Helvetica)];

        AssertIgnore(Reussi(AnalyserPage2([.. page])), "Situation", "aucune situation cochée");
    }

    [Fact]
    public void D38_marque_de_la_colonne_gauche_jamais_appariee_a_une_lettre_de_droite()
    {
        // Marque à x 292 (colonne gauche), lettre T à x 305 (colonne droite), Δx = 7,7 : sans colonnes elle serait appariée à T.
        List<MotPositionne> page = [.. LigneCerfa0134("Rattach", 230, "T", 305.0, 780.0, DaxMedium, DaxRegular), new MotPositionne(2, "X", 292.0, 297.3, 780.0, Helvetica)];

        Assert.Equal("absente", Valeur0134(Reussi(AnalyserPage2([.. page])), "0BT"));
    }
}
