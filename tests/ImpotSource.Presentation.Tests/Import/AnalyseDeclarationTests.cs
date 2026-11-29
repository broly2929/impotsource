using ImpotSource.Presentation.Import;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>Analyse pure du texte du PDF de la déclaration (D32, docs/import-declaration-pdf.md) : sur des lignes de texte, sans PDF.</summary>
public class AnalyseDeclarationTests
{
    private const int Millesime = 2025;
    private const string TitreFoyer = "A Situation du foyer fiscal";

    private static string[] Entete(int n) => ["FOYER FICTIF - document genere par ImpotSource", $"DECLARATION DES REVENUS {n}", "Formulaire 2042"];

    private static ResultatAnalyse Analyser(int millesimePdf, params string[] lignes) =>
        AnalyseDeclaration.Analyser([Entete(millesimePdf).Concat(lignes).ToArray()], Millesime);

    private static ResultatAnalyse Analyser(params string[] lignes) => Analyser(Millesime, lignes);

    private static ImportDeclaration Reussi(params string[] lignes) => Reussi(Analyser(lignes));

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

    // --- Reconnaissance du document ------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_pdf_sans_aucun_caractere_imprimable_donne_PdfSansTexte()
    {
        AssertErreur(AnalyseDeclaration.Analyser([], Millesime), MotifImport.PdfSansTexte);
        AssertErreur(AnalyseDeclaration.Analyser([[], ["", "   ", " \t"]], Millesime), MotifImport.PdfSansTexte);
    }

    [Fact]
    public void Un_avis_d_impot_donne_AutreFormulaire_avec_renvoi_a_D7()
    {
        var r = AnalyseDeclaration.Analyser([["AVIS D'IMPÔT 2025", "Impôt sur les revenus de 2024", "DÉCLARATION DES REVENUS 2024 2042", "1AJ 52 580"]], Millesime);

        AssertErreur(r, MotifImport.AutreFormulaire);
        Assert.Contains("D7", r.Erreur!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_declaration_qui_cite_un_avis_d_impot_en_minuscules_reste_une_declaration()
    {
        var import = Reussi(Analyser("Reportez-vous a votre avis d'impot", "Traitements et salaires ..... 1AJ 52 580"));

        AssertLigne(import, "1AJ", "52580", StatutImport.AVerifier);
    }

    [Theory]
    [InlineData("DECLARATION DES REVENUS 2025", "Formulaire 2044 revenus fonciers")]
    [InlineData("ACCUSE DE RECEPTION", "Declaration des revenus 2025 transmise")]
    [InlineData("AVIS DE SITUATION DECLARATIVE", "Revenus 2025")]
    [InlineData("Un autre document", "1AJ 52 580")]
    public void Un_autre_document_donne_AutreFormulaire(string ligne1, string ligne2)
    {
        var r = AnalyseDeclaration.Analyser([[ligne1, ligne2]], Millesime);

        AssertErreur(r, MotifImport.AutreFormulaire);
    }

    [Theory]
    [InlineData(2023)]
    [InlineData(2026)]
    [InlineData(2000)]
    public void Un_millesime_autre_que_le_courant_ou_le_precedent_donne_MillesimeDifferent(int annee)
    {
        var r = Analyser(annee, "Traitements et salaires ..... 1AJ 52 580");

        AssertErreur(r, MotifImport.MillesimeDifferent);
        Assert.Contains(annee.ToString(System.Globalization.CultureInfo.InvariantCulture), r.Erreur!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_millesime_courant_et_le_precedent_sont_admis()
    {
        var courant = Reussi(Analyser(2025, "1AJ 100"));
        Assert.Equal(2025, courant.Millesime);
        Assert.False(courant.AnneePrecedente);

        var precedent = Reussi(Analyser(2024, "1AJ 100"));
        Assert.Equal(2024, precedent.Millesime);
        Assert.True(precedent.AnneePrecedente);
    }

    [Theory]
    [InlineData("DÉCLARATION DES REVENUS 2025")]
    [InlineData("déclaration des revenus 2025")]
    [InlineData("DECLARATION  DES REVENUS 2025")]
    [InlineData("DECLARATION DES REVENUS 2025")]
    public void Le_titre_est_reconnu_sans_tenir_compte_des_accents_de_la_casse_ni_des_espaces_insecables(string titre)
    {
        var r = AnalyseDeclaration.Analyser([[titre, "2042", "1AJ 100"]], Millesime);

        AssertLigne(Reussi(r), "1AJ", "100", StatutImport.AVerifier);
    }

    private const string MessageNonLisible = "Le millésime du PDF est non lisible. ImpotSource traite les revenus 2025 et 2024.";

    [Theory]
    [InlineData("DECLARATION DES REVENUS", "2042", "1AJ 100")]
    [InlineData("DECLARATION DES REVENUS", "2025 Revenus de l'annee", "2042", "1AJ 100")]
    [InlineData("DECLARATION DES REVENUS  ", "2042", "1AJ 100")]
    [InlineData("DECLARATION DES REVENUS 25", "2042", "1AJ 100")]
    [InlineData("DECLARATION DES REVENUS 202", "2042", "1AJ 100")]
    [InlineData("DECLARATION DES REVENUS 20255", "2042", "1AJ 100")]
    public void Un_titre_sans_millesime_lisible_donne_MillesimeDifferent_avec_le_message_non_lisible(params string[] lignes)
    {
        var r = AnalyseDeclaration.Analyser([lignes], Millesime);

        AssertErreur(r, MotifImport.MillesimeDifferent);
        Assert.Equal(MessageNonLisible, r.Erreur!.Message);
    }

    [Fact]
    public void Un_millesime_a_quatre_chiffres_est_cite_dans_le_message()
    {
        var r = Analyser(2023, "1AJ 100");

        Assert.Equal("Ce PDF concerne les revenus 2023. ImpotSource traite les revenus 2025 et 2024.", r.Erreur!.Message);
    }

    [Theory]
    [InlineData(1899, false)]
    [InlineData(1900, true)]
    [InlineData(2025, true)]
    [InlineData(2026, false)]
    public void Bornes_de_l_annee_de_naissance(int annee, bool acceptee)
    {
        var import = Reussi("ETAT CIVIL", $"Date de naissance 14 03 {annee}", "1AJ 1");

        var l = Ligne(import, "0DA");
        Assert.Equal(acceptee ? StatutImport.Repris : StatutImport.Ignore, l.Statut);
        Assert.Equal(annee.ToString(System.Globalization.CultureInfo.InvariantCulture), l.Valeur);
    }

    [Fact]
    public void La_borne_haute_de_l_annee_de_naissance_est_celle_du_viewmodel_meme_pour_un_pdf_precedent()
    {
        var import = Reussi(Analyser(2024, "ETAT CIVIL", "Date de naissance 14 03 2025", "1AJ 1"));

        AssertLigne(import, "0DA", "2025", StatutImport.Repris);
    }

    // --- Robustesse : texte hostile ------------------------------------------------------------------------------------------------------------------

    private static ResultatAnalyse Chronometre(string[] lignes)
    {
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        var r = AnalyseDeclaration.Analyser([lignes], Millesime);
        Assert.True(chrono.Elapsed < TimeSpan.FromSeconds(10), "analyse trop longue : " + chrono.Elapsed);
        return r;
    }

    [Fact]
    public void Une_ligne_de_5_Mio_ne_provoque_aucune_exception_et_reste_bornee()
    {
        var r = Chronometre([.. Entete(Millesime), new string('a', 5_000_000), "1AJ 100"]);
        AssertLigne(Reussi(r), "1AJ", "100", StatutImport.AVerifier);

        AssertErreur(Chronometre([.. Entete(Millesime), new string('.', 5_000_000)]), MotifImport.AucuneCaseReconnue);
        AssertErreur(Chronometre([.. Entete(Millesime), string.Concat(Enumerable.Repeat(". ", 2_500_000))]), MotifImport.AucuneCaseReconnue);
    }

    [Fact]
    public void Des_millions_de_codes_identiques_sont_dedoublonnes()
    {
        var r = Chronometre([.. Entete(Millesime), string.Concat(Enumerable.Repeat("1AJ 1 ", 1_000_000))]);

        var import = Reussi(r);
        AssertLigne(import, "1AJ", "1", StatutImport.AVerifier);
        Assert.Single(import.Lignes);
    }

    [Fact]
    public void Trop_de_cases_distinctes_donnent_TropDeCases()
    {
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < 200_000; i++)
        {
            sb.Append("1AJ ").Append(i).Append(' ');
        }

        var r = Chronometre([.. Entete(Millesime), sb.ToString()]);

        AssertErreur(r, MotifImport.TropDeCases);
        Assert.Equal("Ce PDF contient un nombre aberrant de cases : il ne peut pas être importé.", r.Erreur!.Message);
    }

    [Fact]
    public void Un_titre_suivi_d_un_million_de_chiffres_ne_cite_aucune_valeur_du_pdf()
    {
        var r = Chronometre(["DECLARATION DES REVENUS " + new string('7', 1_000_000), "2042", "1AJ 100"]);

        AssertErreur(r, MotifImport.MillesimeDifferent);
        Assert.Equal(MessageNonLisible, r.Erreur!.Message);
    }

    [Fact]
    public void Une_valeur_geante_est_tronquee_et_les_messages_restent_courts()
    {
        var r = Chronometre([.. Entete(Millesime), "1AJ " + new string('9', 1_000_000), "1BJ 1"]);

        var import = Reussi(r);
        Assert.True(Ligne(import, "1AJ").Valeur.Length <= 40);
    }

    [Fact]
    public void Une_declaration_sans_case_donne_AucuneCaseReconnue()
    {
        AssertErreur(Analyser("Traitements et salaires ..... 1AJ ........ 1BJ"), MotifImport.AucuneCaseReconnue);
        AssertErreur(Analyser(), MotifImport.AucuneCaseReconnue);
    }

    [Fact]
    public void Une_declaration_qui_n_a_que_des_cases_ignorees_donne_AucuneCaseReconnue()
    {
        AssertErreur(Analyser("Une case ..... 1CJ 500"), MotifImport.AucuneCaseReconnue);
    }

    // --- Cases à code --------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Deux_codes_sur_une_ligne_avec_points_de_conduite()
    {
        var import = Reussi("Traitements et salaires ..... 1AJ 52 580 ........ 1BJ 112 390");

        Assert.Equal(["1AJ", "1BJ"], import.Lignes.Select(l => l.Code).ToArray());
        AssertLigne(import, "1AJ", "52580", StatutImport.AVerifier);
        AssertLigne(import, "1BJ", "112390", StatutImport.AVerifier);
        Assert.Equal("Salaires — déclarant 1", Ligne(import, "1AJ").Libelle);
        Assert.Equal("Salaires — déclarant 2", Ligne(import, "1BJ").Libelle);
    }

    [Fact]
    public void Plusieurs_codes_sans_points_de_conduite_sont_separes_au_code_suivant()
    {
        var import = Reussi("1AJ 100 1BJ 200 1AS 300");

        AssertLigne(import, "1AJ", "100", StatutImport.AVerifier);
        AssertLigne(import, "1BJ", "200", StatutImport.AVerifier);
        AssertLigne(import, "1AS", "300", StatutImport.AVerifier);
    }

    [Theory]
    [InlineData("1AJ 52 580", "52580")]
    [InlineData("1AJ 52 580", "52580")]
    [InlineData("1AJ\t52\t580", "52580")]
    [InlineData("1AJ  52   580", "52580")]
    [InlineData("1AJ 52580", "52580")]
    [InlineData("1AJ 1 052 580", "1052580")]
    [InlineData("1AJ 0", "0")]
    [InlineData("1AJ 007", "7")]
    [InlineData("1AJ 52 580 €", "52580")]
    [InlineData("1AJ 52 580 €", "52580")]
    [InlineData("1AJ 52 580€", "52580")]
    [InlineData("1AJ 52580 € ....... 1BJ", "52580")]
    [InlineData("Salaires .......... 1AJ 52 580 ...", "52580")]
    [InlineData("Salaires . . . . . 1AJ 52 580 . . .", "52580")]
    [InlineData("Salaires …… 1AJ 52 580 ……", "52580")]
    public void Lecture_des_montants(string ligne, string attendu)
    {
        AssertLigne(Reussi(ligne), "1AJ", attendu, StatutImport.AVerifier);
    }

    [Theory]
    [InlineData("1AJ 52 58")]
    [InlineData("1AJ 52 580 12")]
    [InlineData("1AJ 1 0000")]
    [InlineData("1AJ 52 5800")]
    [InlineData("1AJ 52,58")]
    [InlineData("1AJ 52 580,00")]
    [InlineData("1AJ -52")]
    [InlineData("1AJ Salaires")]
    [InlineData("1AJ X")]
    [InlineData("1AJ 52 580 Declarant 2")]
    [InlineData("1AJ 9999999999")]
    public void Un_montant_illisible_est_ignore_et_jamais_devine(string ligne)
    {
        var import = Reussi(ligne, "1BJ 1");

        AssertIgnore(import, "1AJ", "valeur illisible");
        AssertLigne(import, "1BJ", "1", StatutImport.AVerifier);
    }

    [Theory]
    [InlineData("2OP X", "oui")]
    [InlineData("2OP x", "oui")]
    [InlineData("Option ..... 2OP X ....", "oui")]
    public void Case_a_cocher_X(string ligne, string attendu)
    {
        AssertLigne(Reussi(ligne, "1BJ 1"), "2OP", attendu, StatutImport.AVerifier);
    }

    [Theory]
    [InlineData("2OP")]
    [InlineData("2OP cochez")]
    [InlineData("2OP COCHEZ")]
    [InlineData("Option .... 2OP ......")]
    [InlineData("Option .... 2OP (cochez)")]
    public void Case_vide_ou_cochez_est_absente_et_non_listee(string ligne)
    {
        var import = Reussi(ligne, "1BJ 1");

        Assert.DoesNotContain(import.Lignes, l => l.Code == "2OP");
    }

    [Theory]
    [InlineData("2OP 1")]
    [InlineData("2OP oui")]
    public void Une_case_a_cocher_avec_une_autre_valeur_est_ignoree(string ligne)
    {
        AssertIgnore(Reussi(ligne, "1BJ 1"), "2OP", "valeur illisible");
    }

    [Fact]
    public void Un_entier_est_valide_selon_son_type_du_catalogue()
    {
        var import = Reussi("7EA 2", "7EB 150", "7DL 1");

        AssertLigne(import, "7EA", "2", StatutImport.AVerifier);
        AssertIgnore(import, "7EB", "valeur illisible");
        AssertLigne(import, "7DL", "1", StatutImport.AVerifier);
    }

    [Fact]
    public void Un_zero_est_une_valeur_distincte_d_une_case_absente()
    {
        var import = Reussi("1AK 0 ........ 1BK");

        AssertLigne(import, "1AK", "0", StatutImport.AVerifier);
        Assert.DoesNotContain(import.Lignes, l => l.Code == "1BK");
    }

    [Fact]
    public void Une_case_inconnue_avec_une_valeur_est_ignoree_et_listee_avec_son_code_normalise()
    {
        var import = Reussi("Autre ..... 1CJ 500", "Autre ..... ØIF 12", "1AJ 100", "Cochee ... 9ZZ X");

        AssertIgnore(import, "1CJ", "non gérée");
        AssertIgnore(import, "0IF", "non gérée");
        AssertIgnore(import, "9ZZ", "non gérée");
        Assert.Equal("500", Ligne(import, "1CJ").Valeur);
        AssertLigne(import, "1AJ", "100", StatutImport.AVerifier);
    }

    [Fact]
    public void Un_code_inconnu_sans_valeur_ou_suivi_de_texte_n_est_pas_liste()
    {
        var import = Reussi("1AJ 100", "1CJ ........", "Premier 1ER ENFANT", "2ND rang", "7XX Libelle quelconque");

        Assert.Equal(["1AJ"], import.Lignes.Select(l => l.Code).ToArray());
    }

    [Theory]
    [InlineData("A1AJ 100")]
    [InlineData("1AJB 100")]
    [InlineData("11AJ 100")]
    [InlineData("1aj 100")]
    [InlineData("1A 100")]
    public void Un_code_doit_etre_isole_et_en_majuscules(string ligne)
    {
        var import = Reussi(ligne, "1BJ 1");

        Assert.Equal(["1BJ"], import.Lignes.Select(l => l.Code).ToArray());
    }

    [Fact]
    public void Les_codes_de_la_rubrique_foyer_ne_sont_pas_lus_comme_cases_a_code()
    {
        var import = Reussi("0DA 1952", "0CF 2", "0AP 1", "1AJ 100");

        AssertIgnore(import, "0DA", "rubrique");
        AssertIgnore(import, "0CF", "rubrique");
        AssertIgnore(import, "0AP", "rubrique");
        AssertLigne(import, "1AJ", "100", StatutImport.AVerifier);
    }

    [Fact]
    public void Un_doublon_identique_donne_une_seule_ligne()
    {
        var import = Reussi("1AJ 52 580", "Rappel ..... 1AJ 52 580");

        AssertLigne(import, "1AJ", "52580", StatutImport.AVerifier);
    }

    [Fact]
    public void Un_doublon_contradictoire_est_ignore()
    {
        var import = Reussi("1AJ 52 580", "Rappel ..... 1AJ 52 581", "1BJ 1");

        AssertIgnore(import, "1AJ", "plusieurs fois");
        AssertLigne(import, "1BJ", "1", StatutImport.AVerifier);
    }

    [Fact]
    public void Un_doublon_dont_une_occurrence_est_illisible_est_ignore()
    {
        var import = Reussi("1AJ 52 580", "Rappel ..... 1AJ Salaires", "1BJ 1");

        AssertIgnore(import, "1AJ", "plusieurs fois");
    }

    [Fact]
    public void Un_doublon_de_case_avec_une_occurrence_vide_ne_contredit_pas()
    {
        var import = Reussi("2OP cochez", "Rappel ..... 2OP X");

        AssertLigne(import, "2OP", "oui", StatutImport.AVerifier);
    }

    [Fact]
    public void Les_lignes_suivent_l_ordre_d_apparition_sur_toutes_les_pages()
    {
        var r = AnalyseDeclaration.Analyser([[.. Entete(Millesime), "8HV 69"], ["1AJ 100", "Une case ..... 1CJ 500"], ["2DC 300"]], Millesime);

        Assert.Equal(["8HV", "1AJ", "1CJ", "2DC"], Reussi(r).Lignes.Select(l => l.Code).ToArray());
    }

    [Fact]
    public void Les_compteurs_comptent_les_lignes_par_statut()
    {
        var import = Reussi(
            TitreFoyer, "Celibataire ..... C X",
            "1AJ 100", "1BJ 200", "1CJ 500", "ØIF 7", "1AJ 100");

        Assert.Equal(1, import.NombreRepris);
        Assert.Equal(2, import.NombreAVerifier);
        Assert.Equal(2, import.NombreIgnores);
        Assert.Equal(3, import.LignesAppliquees.Count());
    }

    // --- Année précédente ----------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("7UD")]
    [InlineData("7UQ")]
    [InlineData("7XS")]
    [InlineData("7XT")]
    [InlineData("7XU")]
    [InlineData("7XW")]
    [InlineData("7XY")]
    [InlineData("3VH")]
    public void Les_cases_au_sens_changeant_sont_ignorees_pour_l_annee_precedente_seulement(string code)
    {
        var precedent = Reussi(Analyser(2024, $"Une case ..... {code} 500", "7UF 100"));
        AssertIgnore(precedent, code, "sens différent d'un millésime à l'autre");
        AssertLigne(precedent, "7UF", "100", StatutImport.AVerifier);

        var courant = Reussi(Analyser(2025, $"Une case ..... {code} 500", "7UF 100"));
        AssertLigne(courant, code, "500", StatutImport.AVerifier);
    }

    [Fact]
    public void Une_case_au_sens_changeant_sans_valeur_n_est_pas_listee_pour_l_annee_precedente()
    {
        var import = Reussi(Analyser(2024, "7UD ........", "7UF 100"));

        Assert.DoesNotContain(import.Lignes, l => l.Code == "7UD");
    }

    // --- Rubriques à lettres -------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("M")]
    [InlineData("O")]
    [InlineData("D")]
    [InlineData("C")]
    [InlineData("V")]
    public void Situation_de_famille_reprise_dans_la_rubrique_a(string lettre)
    {
        var import = Reussi(TitreFoyer, $"Votre situation ..... {lettre} X");

        AssertLigne(import, "Situation", lettre, StatutImport.Repris);
        Assert.Equal("Situation de famille", Ligne(import, "Situation").Libelle);
    }

    [Fact]
    public void Plusieurs_lettres_de_situation_sur_une_ligne_seule_la_cochee_est_reprise()
    {
        var import = Reussi(TitreFoyer, "Celibataire C Marie(e) M X Pacse(e) O Divorce(e) D Veuf(ve) V");

        AssertLigne(import, "Situation", "M", StatutImport.Repris);
    }

    [Fact]
    public void Deux_situations_cochees_sont_ignorees()
    {
        var import = Reussi(TitreFoyer, "Marie(e) ..... M X", "Pacse(e) ..... O X", "1AJ 1");

        AssertIgnore(import, "Situation", "plusieurs situations");
    }

    [Fact]
    public void Aucune_situation_cochee_n_est_pas_listee()
    {
        var import = Reussi(TitreFoyer, "Marie(e) ..... M cochez", "Celibataire ..... C", "1AJ 100");

        Assert.DoesNotContain(import.Lignes, l => l.Code == "Situation");
    }

    [Fact]
    public void Cases_L_P_et_F_de_la_rubrique_a()
    {
        var import = Reussi(TitreFoyer, "Parent seul ..... L X", "Invalide declarant 1 ..... P X", "Invalide declarant 2 ..... F X");

        AssertLigne(import, "0AL", "oui", StatutImport.Repris);
        AssertLigne(import, "0AP", "oui", StatutImport.Repris);
        AssertLigne(import, "0AF", "oui", StatutImport.Repris);
        Assert.Equal("Case L — personne seule ayant élevé un enfant", Ligne(import, "0AL").Libelle);
    }

    [Fact]
    public void Les_lettres_non_gerees_de_la_rubrique_a_sont_ignorees_et_listees()
    {
        var import = Reussi(TitreFoyer, "B ..... B X", "Y ..... Y X", "Z ..... Z X", "W ..... W X", "S ..... S X", "Demi-part ..... G X", "1AJ 1");

        foreach (var lettre in new[] { "B", "Y", "Z", "W", "S", "G" })
        {
            AssertIgnore(import, "a/" + lettre, "non gérée");
        }
    }

    [Fact]
    public void La_case_T_de_la_rubrique_b()
    {
        var import = Reussi("B Parent isole", "Vous elevez seul(e) ..... T X");

        AssertLigne(import, "0BT", "oui", StatutImport.Repris);
    }

    [Fact]
    public void Les_lettres_F_G_H_I_de_la_rubrique_c_sont_des_nombres_de_personnes_a_charge()
    {
        var import = Reussi("C Personnes a charge", "Enfants a charge ..... F 2 ..... G 1", "Residence alternee ..... H 1 ..... I 0");

        AssertLigne(import, "0CF", "2", StatutImport.Repris);
        AssertLigne(import, "0CG", "1", StatutImport.Repris);
        AssertLigne(import, "0CH", "1", StatutImport.Repris);
        AssertLigne(import, "0CI", "0", StatutImport.Repris);
    }

    [Fact]
    public void Les_lettres_F_et_G_sont_lues_selon_leur_rubrique()
    {
        var import = Reussi(TitreFoyer, "Invalide declarant 2 ..... F X", "Demi-part ..... G X", "C Personnes a charge", "Enfants ..... F 3 G 2");

        AssertLigne(import, "0AF", "oui", StatutImport.Repris);
        AssertLigne(import, "0CF", "3", StatutImport.Repris);
        AssertLigne(import, "0CG", "2", StatutImport.Repris);
        AssertIgnore(import, "a/G", "non gérée");
    }

    [Fact]
    public void Les_lettres_R_de_la_rubrique_c_et_J_N_de_la_rubrique_d_sont_ignorees()
    {
        var import = Reussi("C Personnes a charge", "Enfants ..... F 1 ..... R 1", "D Rattachement", "Majeurs ..... J 1 ..... N 2");

        AssertLigne(import, "0CF", "1", StatutImport.Repris);
        AssertIgnore(import, "c/R", "non gérée");
        AssertIgnore(import, "d/J", "non gérée");
        AssertIgnore(import, "d/N", "non gérée");
    }

    [Fact]
    public void Une_valeur_de_lettre_incompatible_est_ignoree()
    {
        var import = Reussi(TitreFoyer, "Parent seul ..... L 2", "C Personnes a charge", "Enfants ..... F X ..... H 150", "1AJ 1");

        AssertIgnore(import, "0AL", "valeur illisible");
        AssertIgnore(import, "0CF", "valeur illisible");
        AssertIgnore(import, "0CH", "valeur illisible");
    }

    [Fact]
    public void Une_lettre_hors_rubrique_n_est_jamais_lue()
    {
        var import = Reussi("Marie(e) ..... M X", "Enfants ..... F 2", "1AJ 100");

        Assert.Equal(["1AJ"], import.Lignes.Select(l => l.Code).ToArray());
    }

    [Fact]
    public void La_rubrique_se_termine_a_la_premiere_ligne_a_code()
    {
        var import = Reussi("C Personnes a charge", "Enfants ..... F 2", "Traitements ..... 1AJ 100", "Une note ..... F 9");

        AssertLigne(import, "0CF", "2", StatutImport.Repris);
        Assert.Equal(["0CF", "1AJ"], import.Lignes.Select(l => l.Code).ToArray());
    }

    [Fact]
    public void Les_titres_de_rubrique_sont_reconnus_sans_accents_ni_casse()
    {
        var import = Reussi("SITUATION DU FOYER FISCAL", "Vous etes ..... V X", "PARENT ISOLÉ", "..... T X", "PERSONNES À CHARGE", "F 1");

        AssertLigne(import, "Situation", "V", StatutImport.Repris);
        AssertLigne(import, "0BT", "oui", StatutImport.Repris);
        AssertLigne(import, "0CF", "1", StatutImport.Repris);
    }

    // --- Dates de naissance --------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Une_date_de_naissance_donne_0DA_et_deux_dates_donnent_0DA_et_0DB()
    {
        var seul = Reussi("1 ETAT CIVIL", "Date de naissance ..... 14 03 1952");
        AssertLigne(seul, "0DA", "1952", StatutImport.Repris);
        Assert.DoesNotContain(seul.Lignes, l => l.Code == "0DB");
        Assert.Equal("Année de naissance — déclarant 1", Ligne(seul, "0DA").Libelle);

        var couple = Reussi("1 ETAT CIVIL", "Date de naissance 14 03 1952 02 11 1960");
        AssertLigne(couple, "0DA", "1952", StatutImport.Repris);
        AssertLigne(couple, "0DB", "1960", StatutImport.Repris);
    }

    [Theory]
    [InlineData("Date de naissance 14/03/1952 02/11/1960")]
    [InlineData("DATE DE NAISSANCE 14 03 1952 ..... 02/11/1960")]
    [InlineData("Date de naissance 1 3 1952 2 11 1960")]
    public void Formats_de_date(string ligne)
    {
        var import = Reussi("ÉTAT CIVIL", ligne);

        Assert.Equal("1952", Ligne(import, "0DA").Valeur);
        Assert.Equal("1960", Ligne(import, "0DB").Valeur);
    }

    [Fact]
    public void Une_date_hors_de_la_rubrique_etat_civil_n_est_pas_lue()
    {
        var import = Reussi("C Personnes a charge", "Date de naissance de l'enfant 01 01 2015", "1AJ 100");

        Assert.Equal(["1AJ"], import.Lignes.Select(l => l.Code).ToArray());
    }

    [Fact]
    public void Seule_la_premiere_ligne_de_dates_est_lue()
    {
        var import = Reussi("ETAT CIVIL", "Date de naissance 14 03 1952", "Date de naissance 02 11 1960");

        Assert.Equal(["0DA"], import.Lignes.Select(l => l.Code).ToArray());
    }

    [Fact]
    public void Une_troisieme_date_est_ignoree_et_listee()
    {
        var import = Reussi("ETAT CIVIL", "Date de naissance 14 03 1952 02 11 1960 05 05 1990");

        AssertLigne(import, "0DA", "1952", StatutImport.Repris);
        AssertLigne(import, "0DB", "1960", StatutImport.Repris);
        AssertIgnore(import, "Naissance", "date supplémentaire");
    }

    [Theory]
    [InlineData("Date de naissance 14 03 1850")]
    [InlineData("Date de naissance 14 03 2026")]
    public void Une_annee_de_naissance_hors_bornes_est_ignoree(string ligne)
    {
        AssertIgnore(Reussi("ETAT CIVIL", ligne, "1AJ 1"), "0DA", "valeur illisible");
    }

    [Theory]
    [InlineData("Date de naissance 32 03 1952")]
    [InlineData("Date de naissance 14 13 1952")]
    [InlineData("Date de naissance 00 00 1952")]
    public void Une_date_impossible_n_est_pas_lue(string ligne)
    {
        var import = Reussi("ETAT CIVIL", ligne, "1AJ 1");

        Assert.Equal(["1AJ"], import.Lignes.Select(l => l.Code).ToArray());
    }

    [Fact]
    public void Un_pdf_du_millesime_precedent_garde_les_dates_et_les_lettres_reprises()
    {
        var import = Reussi(Analyser(2024, "ETAT CIVIL", "Date de naissance 14 03 1952", TitreFoyer, "Marie M X", "1AJ 100"));

        AssertLigne(import, "0DA", "1952", StatutImport.Repris);
        AssertLigne(import, "Situation", "M", StatutImport.Repris);
        AssertLigne(import, "1AJ", "100", StatutImport.AVerifier);
        Assert.True(import.AnneePrecedente);
    }

    // --- Garde-fous ----------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Une_valeur_ignoree_est_tronquee_a_40_caracteres()
    {
        var import = Reussi("1AJ " + new string('a', 200), "1BJ 1");

        Assert.True(Ligne(import, "1AJ").Valeur.Length <= 40);
    }

    [Fact]
    public void Aucune_ligne_ne_porte_de_texte_du_pdf_hors_valeur_et_motif()
    {
        var import = Reussi("Salaire de MONSIEUR DUPONT ..... 1AJ 100");

        var l = Ligne(import, "1AJ");
        Assert.DoesNotContain("DUPONT", l.Libelle, StringComparison.Ordinal);
        Assert.DoesNotContain("DUPONT", l.Code, StringComparison.Ordinal);
    }
}
