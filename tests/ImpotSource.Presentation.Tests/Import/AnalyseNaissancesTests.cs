using ImpotSource.Presentation.Import;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>
/// D39 (0.13.6) : années de naissance lues par position (page 1 et cadre C de la page 2) et dernières cases de la page 2. Mots construits à la main d'après la structure relevée (FOYER FICTIF,
/// coordonnées de D39, années fictives). Aucune date de naissance n'est jamais affichée : seule l'année du déclarant est reprise.
/// </summary>
public class AnalyseNaissancesTests
{
    private const int Millesime = 2025;
    private const string Cerfa = "DaxPro-Regular";
    private const string Saisie = "Helvetica";

    // --- Construction des mots -----------------------------------------------------------------------------------------------------------------------

    private static MotPositionne M(int page, string texte, double x, double y, string? police = null) => new(page, texte, x, x + (5.5 * texte.Length), y, police);

    private static List<MotPositionne> Entete() =>
        [M(1, "FOYER", 40, 810), M(1, "FICTIF", 80, 810), M(1, "DÉCLARATION", 40, 780), M(1, "DES", 120, 780), M(1, "REVENUS", 140, 780), M(1, "2025", 190, 780), M(1, "Formulaire", 40, 766), M(1, "2042", 100, 766)];

    /// <summary>Libellé « Date de naissance » de la page 1 (x = 31, y = 564, police du cerfa), plus les intitulés « DÉCLARANT 1 » et « DÉCLARANT 2 » (y = 614).</summary>
    private static List<MotPositionne> EtatCivil(double yLibelle = 564) =>
        [M(1, "Date", 31, yLibelle, Cerfa), M(1, "de", 55, yLibelle, Cerfa), M(1, "naissance", 66, yLibelle, Cerfa),
         M(1, "DÉCLARANT", 90, 614, Cerfa), M(1, "1", 140, 614, Cerfa), M(1, "DÉCLARANT", 323, 614, Cerfa), M(1, "2", 375, 614, Cerfa)];

    /// <summary>Trois mots JJ, MM, AAAA du déclarant 1 (x 96, 117, 138) ou 2 (x 334, 355, 377), police de saisie, à l'ordonnée donnée.</summary>
    private static List<MotPositionne> Date(int declarant, string jj, string mm, string aaaa, double y = 566)
    {
        var x = declarant == 1 ? new[] { 96.0, 117.0, 138.0 } : [334.0, 355.0, 377.0];
        return [M(1, jj, x[0], y, Saisie), M(1, mm, x[1], y, Saisie), M(1, aaaa, x[2], y, Saisie)];
    }

    /// <summary>Une situation cochée à la façon du PDF réel : points de conduite espacés, lettre, « X » Helvetica deux points plus haut.</summary>
    private static List<MotPositionne> Situation(string lettre, double x = 134.0, double y = 777.7) =>
        [M(2, ".", x - 14, y, Cerfa), M(2, ".", x - 10, y, Cerfa), M(2, ".", x - 6, y, Cerfa), M(2, lettre, x, y, Cerfa), M(2, "X", x + 13, y + 2.3, Saisie)];

    private static List<MotPositionne> Conduite(string lettre, double x, double y) =>
        [M(2, ".", x - 14, y, Cerfa), M(2, ".", x - 10, y, Cerfa), M(2, ".", x - 6, y, Cerfa), M(2, lettre, x, y, Cerfa)];

    private static MotPositionne Coche(double x, double y) => M(2, "X", x, y, Saisie);

    private static ImportDeclaration Reussi(IEnumerable<MotPositionne> mots)
    {
        var r = AnalyseDeclaration.Analyser([.. mots, .. Recap()], Millesime);
        Assert.True(r.EstReussi, r.Erreur?.Message);
        return r.Import!;
    }

    private static List<MotPositionne> Recap() => [M(3, "1AJ", 40, 780), M(3, "Salaires", 70, 780), M(3, ":", 120, 780), M(3, "100", 130, 780)];

    private static LigneImport Ligne(ImportDeclaration import, string code) => Assert.Single(import.Lignes, l => l.Code == code);

    private static void AssertRepris(ImportDeclaration import, string code, string valeur)
    {
        var l = Ligne(import, code);
        Assert.Equal(StatutImport.Repris, l.Statut);
        Assert.Equal(valeur, l.Valeur);
        Assert.Null(l.Motif);
    }

    private static void AssertSignale(ImportDeclaration import, string code, string motifContient)
    {
        var l = Ligne(import, code);
        Assert.Equal(StatutImport.Ignore, l.Statut);
        Assert.Equal(string.Empty, l.Valeur);
        Assert.Contains(motifContient, l.Motif, StringComparison.Ordinal);
    }

    /// <summary>Aucun fragment de date (jour, mois, année) ne figure dans une ligne ignorée.</summary>
    private static void AssertSansTexteDeDate(ImportDeclaration import, params string[] fragments)
    {
        foreach (var l in import.Lignes.Where(l => l.Statut == StatutImport.Ignore))
        {
            var texte = l.Libelle + "|" + l.Valeur + "|" + l.Motif;
            foreach (var f in fragments)
            {
                Assert.DoesNotContain(f, texte, StringComparison.Ordinal);
            }
        }
    }

    private static bool ALigne(ImportDeclaration import, string code) => import.Lignes.Any(l => l.Code == code);

    // --- Page 1 : 0DA et 0DB ---------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Couple_marie_les_annees_sont_reprises_seules_dans_l_ordre_quelconque_du_flux()
    {
        List<MotPositionne> normal = [.. Entete(), .. EtatCivil(), .. Date(1, "17", "09", "1980"), .. Date(2, "23", "11", "1982"), .. Situation("M")];
        var melange = Enumerable.Reverse(normal).ToList();

        foreach (var mots in new[] { normal, melange })
        {
            var import = Reussi(mots);

            AssertRepris(import, "Situation", "M");
            AssertRepris(import, "0DA", "1980");
            AssertRepris(import, "0DB", "1982");
            // Jour et mois : ni conservés ni affichés.
            Assert.DoesNotContain(import.Lignes, l => (l.Valeur + l.Motif + l.Libelle).Contains("17", StringComparison.Ordinal) || (l.Valeur + l.Motif + l.Libelle).Contains("09", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData("17/09/1980")]
    [InlineData("17.09.1980")]
    [InlineData("17-09-1980")]
    [InlineData("7/9/1980")]
    public void Date_en_un_seul_mot_avec_separateurs_est_lue(string mot)
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), M(1, mot, 96, 566, Saisie), .. Situation("C")]);

        AssertRepris(import, "0DA", "1980");
    }

    [Fact]
    public void Separateurs_isoles_entre_les_mots_sont_admis()
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), M(1, "17", 96, 566, Saisie), M(1, "/", 110, 566, Saisie), M(1, "09", 117, 566, Saisie), M(1, "/", 130, 566, Saisie), M(1, "1980", 138, 566, Saisie), .. Situation("C")]);

        AssertRepris(import, "0DA", "1980");
    }

    [Theory]
    [InlineData("31", "13", "1980")]   // mois hors 1 à 12
    [InlineData("32", "01", "1980")]   // jour hors 1 à 31
    [InlineData("00", "01", "1980")]
    [InlineData("17", "09", "80")]     // année sur 2 chiffres
    [InlineData("17", "09", "1899")]   // année avant 1900
    [InlineData("17", "09", "2026")]   // après l'année des revenus
    [InlineData("123", "09", "1980")]  // jour sur 3 chiffres
    public void Date_illisible_est_signalee_sans_texte_de_date(string jj, string mm, string aaaa)
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), .. Date(1, jj, mm, aaaa), .. Situation("C")]);

        AssertSignale(import, "0DA", "à saisir");
        AssertSansTexteDeDate(import, jj, mm, aaaa);
        Assert.Equal(["1AJ", "Situation"], import.LignesAppliquees.Select(l => l.Code).Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void Mot_non_numerique_a_la_place_d_un_mot_de_la_date_la_rend_illisible()
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), M(1, "17", 96, 566, Saisie), M(1, "AA", 117, 566, Saisie), M(1, "1980", 138, 566, Saisie), .. Situation("C")]);

        AssertSignale(import, "0DA", "à saisir");
        AssertSansTexteDeDate(import, "17", "1980");
    }

    [Fact]
    public void Quatre_mots_ou_deux_dates_dans_une_colonne_sont_illisibles()
    {
        var quatre = Reussi([.. Entete(), .. EtatCivil(), .. Date(1, "17", "09", "1980"), M(1, "12", 160, 566, Saisie), .. Situation("C")]);
        var deux = Reussi([.. Entete(), .. EtatCivil(), .. Date(1, "17", "09", "1980"), .. Date(1, "18", "10", "1981", 565), .. Situation("C")]);

        AssertSignale(quatre, "0DA", "à saisir");
        AssertSignale(deux, "0DA", "à saisir");
        AssertSansTexteDeDate(deux, "1980", "1981", "18", "10");
    }

    [Fact]
    public void Colonne_de_gauche_sous_300_est_le_declarant_1_et_celle_de_droite_le_declarant_2()
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), M(1, "10", 270, 566, Saisie), M(1, "02", 285, 566, Saisie), M(1, "1975", 295, 566, Saisie),
            M(1, "11", 300, 566, Saisie), M(1, "03", 320, 566, Saisie), M(1, "1976", 340, 566, Saisie), .. Situation("O")]);

        // Les trois mots de x < 300 sont la colonne 1, ceux de x >= 300 la colonne 2.
        AssertRepris(import, "0DA", "1975");
        AssertRepris(import, "0DB", "1976");
    }

    [Theory]
    [InlineData(568.0, true)]
    [InlineData(560.0, true)]
    [InlineData(568.5, false)]
    [InlineData(559.4, false)]
    public void Les_saisies_sont_cherchees_a_plus_ou_moins_4_points_du_libelle(double y, bool lue)
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), .. Date(1, "17", "09", "1980", y), .. Situation("C")]);

        if (lue)
        {
            AssertRepris(import, "0DA", "1980");
        }
        else
        {
            AssertSignale(import, "0DA", "à saisir");
        }
    }

    [Fact]
    public void Sans_libelle_date_de_naissance_les_deux_annees_sont_signalees_a_saisir()
    {
        var import = Reussi([.. Entete(), .. Date(1, "17", "09", "1980"), .. Date(2, "23", "11", "1982"), .. Situation("M")]);

        AssertSignale(import, "0DA", "à saisir");
        AssertSignale(import, "0DB", "à saisir");
        AssertSansTexteDeDate(import, "1980", "1982");
    }

    [Fact]
    public void Plusieurs_libelles_signalent_sans_rien_importer()
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), .. EtatCivil(500), .. Date(1, "17", "09", "1980"), .. Date(2, "23", "11", "1982"), .. Situation("M")]);

        AssertSignale(import, "0DA", "à saisir");
        AssertSignale(import, "0DB", "à saisir");
    }

    [Fact]
    public void Un_libelle_en_majuscules_accentuees_est_reconnu()
    {
        var import = Reussi([.. Entete(), M(1, "DATE", 31, 564, Cerfa), M(1, "DE", 60, 564, Cerfa), M(1, "NAISSANCE", 80, 564, Cerfa), .. Date(1, "17", "09", "1980"), .. Situation("C")]);

        AssertRepris(import, "0DA", "1980");
    }

    [Theory]
    [InlineData("M")]
    [InlineData("O")]
    public void Couple_marie_ou_pacse_sans_date_en_colonne_2_signale_0DB(string situation)
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), .. Date(1, "17", "09", "1980"), .. Situation(situation)]);

        AssertRepris(import, "0DA", "1980");
        AssertSignale(import, "0DB", "à saisir");
    }

    [Fact]
    public void Pacse_avec_deux_dates_reprend_les_deux_annees()
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), .. Date(1, "17", "09", "1980"), .. Date(2, "23", "11", "1982"), .. Situation("O")]);

        AssertRepris(import, "0DB", "1982");
    }

    [Fact]
    public void Couple_avec_date_du_declarant_2_illisible_signale_0DB_seul()
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), .. Date(1, "17", "09", "1980"), .. Date(2, "31", "13", "1982"), .. Situation("M")]);

        AssertRepris(import, "0DA", "1980");
        AssertSignale(import, "0DB", "à saisir");
        AssertSansTexteDeDate(import, "1982", "31", "13");
    }

    [Theory]
    [InlineData("C")]
    [InlineData("D")]
    [InlineData("V")]
    public void Situation_hors_couple_avec_une_date_en_colonne_2_signale_0DB_et_n_importe_pas(string situation)
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), .. Date(1, "17", "09", "1980"), .. Date(2, "23", "11", "1982"), .. Situation(situation)]);

        AssertRepris(import, "0DA", "1980");
        AssertSignale(import, "0DB", "hors situation M ou O");
        AssertSansTexteDeDate(import, "1982", "23", "11");
        Assert.DoesNotContain(import.LignesAppliquees, l => l.Code == "0DB");
    }

    [Fact]
    public void Situation_hors_couple_avec_une_date_illisible_en_colonne_2_signale_aussi_0DB()
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), .. Date(1, "17", "09", "1980"), .. Date(2, "31", "13", "1982"), .. Situation("C")]);

        AssertRepris(import, "0DA", "1980");
        AssertSignale(import, "0DB", "hors situation M ou O");
        AssertSansTexteDeDate(import, "1982", "31", "13");
    }

    [Theory]
    [InlineData("C")]
    [InlineData("D")]
    [InlineData("V")]
    public void Situation_hors_couple_sans_date_en_colonne_2_n_a_aucune_ligne_0DB(string situation)
    {
        var import = Reussi([.. Entete(), .. EtatCivil(), .. Date(1, "17", "09", "1980"), .. Situation(situation)]);

        AssertRepris(import, "0DA", "1980");
        Assert.False(ALigne(import, "0DB"));
    }

    [Fact]
    public void Situation_non_reprise_signale_0DB_et_n_importe_rien_pour_lui()
    {
        // Aucune marque : situation signalée ; une date en colonne 2 existe mais 0DB n'est pas importé.
        var import = Reussi([.. Entete(), .. EtatCivil(), .. Date(1, "17", "09", "1980"), .. Date(2, "23", "11", "1982"), .. Situation("M").Where(m => m.Texte != "X")]);

        AssertSignale(import, "Situation", "aucune situation cochée");
        AssertRepris(import, "0DA", "1980");
        AssertSignale(import, "0DB", "à saisir");
        AssertSansTexteDeDate(import, "1982", "23", "11");
    }

    [Fact]
    public void Mots_de_chiffres_loin_du_libelle_ne_sont_pas_des_dates()
    {
        // « DÉCLARANT 1 » (y = 614) et un numéro à 4 chiffres plus bas (y = 500) ne sont jamais des saisies de date.
        var import = Reussi([.. Entete(), .. EtatCivil(), M(1, "3012345678901", 96, 500, Saisie), .. Situation("C")]);

        AssertSignale(import, "0DA", "à saisir");
    }

    // --- Page 2 : années de naissance des enfants ---------------------------------------------------------------------------------------------------------

    /// <summary>Cadre C : F (x 526,2 ; y 708,4) et sa valeur (x 557 ; y 709), libellé « Année de naissance » (x 307 ; y 698), années (x 418/446/472 ; y 687). Situation M.</summary>
    private static List<MotPositionne> CadreC(int f, params string[] annees)
    {
        List<MotPositionne> mots = [.. Situation("M"), M(2, "Enfants", 330, 708.4, Cerfa), .. Conduite("F", 526.2, 708.4), M(2, f.ToString(System.Globalization.CultureInfo.InvariantCulture), 557.0, 709.0)];
        mots.AddRange(Libelle(307, 698));
        var x = new[] { 418.0, 446.0, 472.0, 500.0 };
        for (var i = 0; i < annees.Length; i++)
        {
            mots.Add(M(2, annees[i], x[i], 687, Saisie));
        }

        return mots;
    }

    private static List<MotPositionne> Libelle(double x, double y) => [M(2, "Année", x, y, Cerfa), M(2, "de", x + 36, y, Cerfa), M(2, "naissance", x + 50, y, Cerfa)];

    private static LigneImport Enfants(ImportDeclaration import, string lettre) => Ligne(import, "NaissanceEnfants/" + lettre);

    [Fact]
    public void Trois_annees_pour_F_egal_3_sont_conformes_et_signalees_a_saisir()
    {
        var import = Reussi([.. Entete(), .. CadreC(3, "2010", "2012", "2015")]);

        AssertRepris(import, "0CF", "3");
        var l = Enfants(import, "F");
        Assert.Equal(StatutImport.Ignore, l.Statut);
        Assert.Equal("3", l.Valeur);
        Assert.Contains("3 années lues, conformes à la case", l.Motif, StringComparison.Ordinal);
        Assert.Contains("à saisir (pas de champ dans ImpotSource)", l.Motif, StringComparison.Ordinal);
        Assert.DoesNotContain(import.Lignes, l => l.Code == "NaissanceEnfants");
        AssertSansTexteDeDate(import, "2010", "2012", "2015");
    }

    [Fact]
    public void Deux_annees_pour_F_egal_3_sont_discordantes_et_ne_donnent_pas_les_annees()
    {
        var import = Reussi([.. Entete(), .. CadreC(3, "2010", "2012")]);

        var l = Enfants(import, "F");
        Assert.Equal(StatutImport.Ignore, l.Statut);
        Assert.Equal("2", l.Valeur);
        Assert.Contains("signalé : nombre d'années différent de la case, non importées", l.Motif, StringComparison.Ordinal);
        AssertSansTexteDeDate(import, "2010", "2012");
    }

    [Fact]
    public void Annees_sans_case_reprise_sont_discordantes()
    {
        var import = Reussi([.. Entete(), .. Situation("M"), .. Conduite("F", 526.2, 708.4), .. Libelle(307, 698), M(2, "2010", 418, 687, Saisie)]);

        Assert.Contains("nombre d'années différent de la case", Enfants(import, "F").Motif, StringComparison.Ordinal);
        Assert.False(ALigne(import, "0CF"));
    }

    [Fact]
    public void Libelle_sans_aucune_annee_pour_F_egal_2_est_discordant()
    {
        var import = Reussi([.. Entete(), .. CadreC(2)]);

        var l = Enfants(import, "F");
        Assert.Equal("0", l.Valeur);
        Assert.Contains("nombre d'années différent de la case", l.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Chaque_libelle_est_rattache_a_la_lettre_au_dessus_et_borne_par_la_lettre_suivante()
    {
        // F = 2 (années y 687), G = 1 (libellé y 664, année y 653) : les années de F ne comptent pas celle de G.
        List<MotPositionne> mots = [.. CadreC(2, "2010", "2012"), M(2, "Invalides", 330, 675, Cerfa), .. Conduite("G", 524.9, 675.0), M(2, "1", 557.0, 675.6), .. Libelle(307, 664), M(2, "2012", 418, 653, Saisie)];

        var import = Reussi([.. Entete(), .. mots]);

        Assert.Contains("2 années lues, conformes", Enfants(import, "F").Motif, StringComparison.Ordinal);
        Assert.Contains("1 années lues, conformes", Enfants(import, "G").Motif, StringComparison.Ordinal);
        AssertRepris(import, "0CG", "1");
    }

    [Fact]
    public void Lettre_R_non_geree_donne_toujours_le_signalement_de_discordance()
    {
        // R (x 526,0 ; y 365,4) avec valeur 1 ; libellé y 354 ; une année : le nombre est égal mais R n'a pas de champ.
        List<MotPositionne> mots = [.. Situation("M"), .. Conduite("R", 526.0, 365.4), M(2, "1", 557.0, 366.0), .. Libelle(307, 354), M(2, "2012", 418, 343, Saisie)];

        var import = Reussi([.. Entete(), .. mots]);

        Assert.Contains("non importées", Enfants(import, "R").Motif, StringComparison.Ordinal);
        Assert.DoesNotContain("conformes", Enfants(import, "R").Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_mot_de_plus_ou_moins_de_4_chiffres_n_est_pas_une_annee()
    {
        var import = Reussi([.. Entete(), .. CadreC(3, "2010", "2012", "2015", "20155"), M(2, "12", 520, 687, Saisie), M(2, "20x5", 540, 687, Saisie)]);

        Assert.Contains("3 années lues, conformes", Enfants(import, "F").Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Annees_de_la_colonne_de_gauche_ou_au_dessus_du_libelle_ne_comptent_pas()
    {
        var import = Reussi([.. Entete(), .. CadreC(3, "2010", "2012", "2015"), M(2, "1999", 200, 687, Saisie), M(2, "1998", 418, 700, Saisie)]);

        Assert.Contains("3 années lues, conformes", Enfants(import, "F").Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Enfants_reprises_sans_libelle_gardent_le_signalement_generique()
    {
        var import = Reussi([.. Entete(), .. Situation("M"), .. Conduite("F", 526.2, 708.4), M(2, "3", 557.0, 709.0), M(2, "2010", 418, 687, Saisie)]);

        AssertRepris(import, "0CF", "3");
        Assert.Contains("à saisir", Ligne(import, "NaissanceEnfants").Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Libelle_de_la_colonne_de_gauche_n_est_pas_celui_du_cadre_C()
    {
        var import = Reussi([.. Entete(), .. Situation("M"), .. Conduite("F", 526.2, 708.4), M(2, "3", 557.0, 709.0), .. Libelle(100, 698), M(2, "2010", 118, 687, Saisie)]);

        Assert.Contains("à saisir", Ligne(import, "NaissanceEnfants").Motif, StringComparison.Ordinal);
        Assert.DoesNotContain(import.Lignes, l => l.Code.StartsWith("NaissanceEnfants/", StringComparison.Ordinal));
    }

    [Fact]
    public void Deux_libelles_pour_la_meme_lettre_sont_signales_discordants()
    {
        var import = Reussi([.. Entete(), .. CadreC(2, "2010", "2012"), .. Libelle(307, 692)]);

        Assert.Contains("non importées", Enfants(import, "F").Motif, StringComparison.Ordinal);
        Assert.DoesNotContain("conformes", Enfants(import, "F").Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_enfants_et_sans_libelle_aucune_ligne_d_annees()
    {
        var import = Reussi([.. Entete(), .. Situation("C")]);

        Assert.DoesNotContain(import.Lignes, l => l.Code.StartsWith("NaissanceEnfants", StringComparison.Ordinal));
    }

    // --- Dernières cases de la page 2 (positions réelles de D39) ------------------------------------------------------------------------------------------

    /// <summary>Intitulé « Personnes à charge » du cadre C (colonne de droite, y = 725) : limite du cadre C ; les cases du cadre A (colonne de gauche) sont plus bas que lui et restent lues.</summary>
    private static List<MotPositionne> IntituleCadreC() => [M(2, "Personnes", 330, 725, Cerfa), M(2, "à", 380, 725, Cerfa), M(2, "charge", 390, 725, Cerfa)];

    private static List<MotPositionne> Cadres(double xCoche, double yCoche, string lettre, double x, double y) => [.. Entete(), .. Situation("C"), .. IntituleCadreC(), .. Conduite(lettre, x, y), Coche(xCoche, yCoche)];

    [Theory]
    [InlineData("L", 278.8, 536.7, "0AL")]
    [InlineData("P", 277.9, 483.2, "0AP")]
    [InlineData("F", 278.7, 461.8, "0AF")]
    public void Cases_du_cadre_A_cochees_aux_positions_reelles_sont_reprises(string lettre, double x, double y, string code)
    {
        var import = Reussi(Cadres(x + 11, y + 2.5, lettre, x, y));

        AssertRepris(import, code, "oui");
    }

    [Fact]
    public void T_du_cadre_B_coche_aux_positions_reelles_est_repris_en_0BT()
    {
        var import = Reussi(Cadres(563.0, 780.0, "T", 550.5, 780.2));

        AssertRepris(import, "0BT", "oui");
    }

    [Theory]
    [InlineData("N", 277.0, 520.7, "a/N")]
    [InlineData("W", 275.8, 349.3, "a/W")]
    [InlineData("S", 278.3, 326.9, "a/S")]
    [InlineData("G", 277.4, 315.2, "a/G")]
    public void Cases_du_cadre_A_sans_champ_sont_listees_non_gerees(string lettre, double x, double y, string nom)
    {
        var import = Reussi(Cadres(x + 11, y + 2.5, lettre, x, y));

        AssertSignale(import, nom, "lettre non gérée");
    }

    [Theory]
    [InlineData("J", 545.9, 285.0, "d/J")]
    [InlineData("N", 543.0, 274.3, "d/N")]
    public void Cases_du_cadre_D_colonne_de_droite_avec_un_entier_sont_listees_non_gerees(string lettre, double x, double y, string nom)
    {
        var import = Reussi([.. Entete(), .. Situation("C"), M(2, "Personnes", 330, 725, Cerfa), M(2, "à", 380, 725, Cerfa), M(2, "charge", 390, 725, Cerfa), .. Conduite(lettre, x, y), M(2, "2", x + 11, y + 0.6)]);

        AssertSignale(import, nom, "lettre non gérée");
    }

    [Fact]
    public void Les_lettres_du_cadre_D_ne_se_melangent_pas_avec_celles_du_cadre_A_de_meme_nom()
    {
        // N du cadre A coché (a/N) et N du cadre D avec un entier (d/N) : deux lignes distinctes.
        var import = Reussi([.. Entete(), .. Situation("C"), M(2, "Personnes", 330, 725, Cerfa), M(2, "à", 380, 725, Cerfa), M(2, "charge", 390, 725, Cerfa),
            .. Conduite("N", 277.0, 520.7), Coche(288, 523.2), .. Conduite("N", 543.0, 274.3), M(2, "1", 554, 274.9)]);

        AssertSignale(import, "a/N", "lettre non gérée");
        AssertSignale(import, "d/N", "lettre non gérée");
    }
}
