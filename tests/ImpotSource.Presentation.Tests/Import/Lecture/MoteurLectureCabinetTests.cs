using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Extensions du moteur de lecture (J40, D59) : repère de page « ligne entière » (un titre seul sur sa ligne : ni le sommaire qui le suit d'un numéro ni la version détaillée qui le suit d'un mot ne le portent), page qui
/// suit immédiatement une autre, réserve générale du document (toute valeur au plus « à vérifier »), hauteur maximale sous le libellé du millésime, pages retenues exposées. Descripteur fictif (aucun vrai format) ;
/// mots synthétiques positionnés (aucun PDF).
/// </summary>
public sealed class MoteurLectureCabinetTests
{
    private const string Json = """
    {
      "id": "cabinet-moteur-test",
      "titre": "Bilan fictif",
      "version": 1,
      "module": "LocationMeublee",
      "reserve": "mise en page fictive d'un seul document, non sourcée",
      "millesime": { "anneeRevenus": 2025, "anneeLue": 2025, "libelle": "Net", "page": "P1", "forme": "DateJjMmAaaa", "emplacement": "SousLeLibelle", "hauteurMax": 16 },
      "reperesIdentite": [],
      "pages": [
        { "id": "P1", "reperesIdentite": [ "Terrains" ], "reperesLigneEntiere": [ "Bilan fictif" ] },
        { "id": "P2", "reperesIdentite": [ "Production" ], "reperesLigneEntiere": [ "Compte fictif" ] },
        { "id": "P3", "reperesIdentite": [ "Exceptionnelles" ], "facultative": true, "suitDe": "P2" }
      ],
      "postes": [
        {
          "id": "terrains", "controleSeul": true, "libellePoste": "Terrains", "page": "P1",
          "synonymes": [ { "libelle": "Terrains", "origine": "Officiel", "date": "2026-12-09", "reference": "cerfa fictif" } ],
          "regle": { "type": "MemeLigne" }
        },
        {
          "id": "production", "controleSeul": true, "libellePoste": "Production", "page": "P2",
          "synonymes": [ { "libelle": "Production", "origine": "Officiel", "date": "2026-12-09", "reference": "cerfa fictif" } ],
          "regle": { "type": "MemeLigne" }
        },
        {
          "id": "exceptionnelles", "controleSeul": true, "libellePoste": "Charges exceptionnelles", "page": "P3",
          "synonymes": [ { "libelle": "Exceptionnelles", "origine": "Officiel", "date": "2026-12-09", "reference": "cerfa fictif" } ],
          "regle": { "type": "MemeLigne" }
        }
      ]
    }
    """;

    private static DescripteurDocument Descripteur(Func<string, string>? modifier = null) => LecteurDescripteur.Lire(modifier is null ? Json : modifier(Json));

    private static string SansReserve(string json) => json.Replace("\"reserve\": \"mise en page fictive d'un seul document, non sourcée\",", string.Empty, StringComparison.Ordinal);

    /// <summary>Mots d'une ligne : chaque mot à sa place, 5 points par caractère et 4 points d'écart.</summary>
    private static List<MotPositionne> Ligne(int page, double y, double x, params string[] mots)
    {
        var liste = new List<MotPositionne>();
        foreach (var mot in mots)
        {
            liste.Add(new MotPositionne(page, mot, x, x + (5 * mot.Length), y));
            x += (5 * mot.Length) + 4;
        }

        return liste;
    }

    private static MotPositionne Mot(int page, double x, double y, string texte) => new(page, texte, x, x + (5 * texte.Length), y);

    /// <summary>Page « bilan » : titre seul, ligne « Terrains 100 », en-tête « Net » avec sa date 13 points dessous.</summary>
    private static List<MotPositionne> PageBilan(int page, string annee = "31/12/2025", double ecartDate = 13)
    {
        var mots = new List<MotPositionne>();
        mots.AddRange(Ligne(page, 763, 42, "Bilan", "fictif"));
        mots.AddRange(Ligne(page, 728, 474, "Net"));
        mots.AddRange(Ligne(page, 728 - ecartDate, 447, annee));
        mots.AddRange(Ligne(page, 650, 52, "Terrains"));
        mots.Add(Mot(page, 300, 650, "100"));
        return mots;
    }

    private static List<MotPositionne> PageCompte(int page)
    {
        var mots = new List<MotPositionne>();
        mots.AddRange(Ligne(page, 763, 42, "Compte", "fictif"));
        mots.AddRange(Ligne(page, 700, 52, "Production"));
        mots.Add(Mot(page, 300, 700, "250"));
        return mots;
    }

    private static List<MotPositionne> PageSuite(int page)
    {
        var mots = new List<MotPositionne>();
        mots.AddRange(Ligne(page, 700, 52, "Exceptionnelles"));
        mots.Add(Mot(page, 300, 700, "75"));
        return mots;
    }

    private static ResultatLecture Lire(IEnumerable<MotPositionne> mots, DescripteurDocument? d = null) => MoteurLecture.Lire([.. mots], [d ?? Descripteur()]);

    private static ValeurLue Valeur(ResultatLecture r, string poste)
    {
        Assert.True(r.EstReconnu, "Document attendu reconnu, refus : " + r.Motif + " " + r.Message);
        return Assert.Single(r.Document!.Valeurs, v => v.PosteId == poste);
    }

    // --- Repère « ligne entière » ----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_titre_seul_sur_sa_ligne_retient_la_page_et_expose_les_pages_retenues()
    {
        var r = Lire([.. PageBilan(1), .. PageCompte(2), .. PageSuite(3)]);

        Assert.Equal(100m, Valeur(r, "terrains").Valeur);
        Assert.Equal(250m, Valeur(r, "production").Valeur);
        Assert.Equal(75m, Valeur(r, "exceptionnelles").Valeur);
        Assert.Equal(1, r.Document!.PagesRetenues["P1"]);
        Assert.Equal(2, r.Document.PagesRetenues["P2"]);
        Assert.Equal(3, r.Document.PagesRetenues["P3"]);
    }

    [Fact]
    public void La_ponctuation_finale_d_un_titre_seul_n_empeche_pas_la_reconnaissance()
    {
        var bilan = PageBilan(1).Where(m => m.Texte != "fictif").Append(new MotPositionne(1, "fictif :", 71, 106, 763)).ToList();

        var r = Lire([.. bilan, .. PageCompte(2)]);

        Assert.Equal(100m, Valeur(r, "terrains").Valeur);
    }

    [Fact]
    public void Une_version_detaillee_dont_le_titre_est_suivi_d_un_mot_n_est_pas_retenue()
    {
        // Page 1 : « Bilan fictif détaillé » (le repère n'est pas toute la ligne) avec « Terrains 999 » ; page 2 : le titre seul avec « Terrains 100 ».
        var detaillee = PageBilan(1, "31/12/2025").Where(m => m.Y != 763).Concat(Ligne(1, 763, 42, "Bilan", "fictif", "détaillé")).Where(m => m.Texte != "100").Append(Mot(1, 300, 650, "999")).ToList();

        var r = Lire([.. detaillee, .. PageBilan(2), .. PageCompte(3)]);

        Assert.Equal(100m, Valeur(r, "terrains").Valeur);
        Assert.Equal(2, r.Document!.PagesRetenues["P1"]);
    }

    [Fact]
    public void Un_sommaire_dont_le_titre_est_suivi_d_un_numero_de_page_n_est_pas_retenu()
    {
        var sommaire = PageBilan(1).Where(m => m.Y != 763).Concat(Ligne(1, 763, 42, "Bilan", "fictif", "4")).Where(m => m.Texte != "100").Append(Mot(1, 300, 650, "999")).ToList();

        var r = Lire([.. sommaire, .. PageBilan(2), .. PageCompte(3)]);

        Assert.Equal(100m, Valeur(r, "terrains").Valeur);
        Assert.Equal(2, r.Document!.PagesRetenues["P1"]);
    }

    [Fact]
    public void Sans_titre_seul_sur_sa_ligne_le_document_n_est_pas_reconnu()
    {
        var detaillee = PageBilan(1).Where(m => m.Y != 763).Concat(Ligne(1, 763, 42, "Bilan", "fictif", "détaillé")).ToList();

        var r = Lire([.. detaillee, .. PageCompte(2)]);

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.RepereIdentiteManquant, r.Motif);
    }

    [Fact]
    public void Un_titre_seul_sur_sa_ligne_sans_le_reste_des_reperes_est_un_repere_d_identite_manquant()
    {
        // Seul le repère « ligne entière » de la page « bilan » est présent (aucun « Terrains ») : le document est partiellement reconnu, pas inconnu.
        var titre = Ligne(1, 763, 42, "Bilan", "fictif");

        var r = Lire(titre);

        Assert.Equal(MotifImport.RepereIdentiteManquant, r.Motif);
    }

    [Fact]
    public void Deux_pages_au_titre_seul_et_aux_memes_reperes_font_refuser_le_document()
    {
        var r = Lire([.. PageBilan(1), .. PageBilan(2), .. PageCompte(3)]);

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.DocumentNonReconnu, r.Motif);
        Assert.Contains("plusieurs fois", r.Message, StringComparison.Ordinal);
    }

    // --- Page qui suit immédiatement une autre -----------------------------------------------------------------------------------------------

    [Fact]
    public void La_page_qui_suit_immediatement_la_page_retenue_est_retenue_meme_si_une_autre_page_porte_ses_reperes()
    {
        // Pages 3 et 4 portent « Exceptionnelles » : seule la page 3, qui suit la page 2, est retenue ; aucun refus pour ambiguïté.
        var r = Lire([.. PageBilan(1), .. PageCompte(2), .. PageSuite(3), .. PageSuite(4).Select(m => m.Texte == "75" ? m with { Texte = "999" } : m)]);

        Assert.Equal(75m, Valeur(r, "exceptionnelles").Valeur);
        Assert.Equal(3, r.Document!.PagesRetenues["P3"]);
    }

    [Fact]
    public void Une_page_aux_bons_reperes_qui_ne_suit_pas_immediatement_est_ecartee_sans_refus()
    {
        // Page 4 porte « Exceptionnelles » mais la page 3 s'intercale : la page logique facultative est absente, ses postes sont « non trouvés », le reste est lu.
        var intercalaire = Ligne(3, 700, 52, "Intercalaire");

        var r = Lire([.. PageBilan(1), .. PageCompte(2), .. intercalaire, .. PageSuite(4)]);

        Assert.Equal(250m, Valeur(r, "production").Valeur);
        var absente = Valeur(r, "exceptionnelles");
        Assert.Null(absente.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, absente.Confiance);
        Assert.Contains("page absente", absente.Motif, StringComparison.Ordinal);
        Assert.False(r.Document!.PagesRetenues.ContainsKey("P3"));
    }

    [Fact]
    public void Une_page_aux_bons_reperes_placee_avant_la_page_suivie_n_est_pas_retenue()
    {
        var r = Lire([.. PageBilan(1), .. PageSuite(2), .. PageCompte(3)]);

        Assert.Null(Valeur(r, "exceptionnelles").Valeur);
        Assert.False(r.Document!.PagesRetenues.ContainsKey("P3"));
    }

    private static DescripteurDocument AvecPageSuivieFacultative() =>
        Descripteur(j => j.Replace("{ \"id\": \"P2\", \"reperesIdentite\": [ \"Production\" ], \"reperesLigneEntiere\": [ \"Compte fictif\" ] }", "{ \"id\": \"P2\", \"reperesIdentite\": [ \"Production\" ], \"reperesLigneEntiere\": [ \"Compte fictif\" ], \"facultative\": true }", StringComparison.Ordinal));

    [Fact]
    public void Sans_la_page_suivie_la_page_qui_la_suit_n_est_pas_retenue_meme_si_elle_porte_ses_reperes()
    {
        // La page « compte » est facultative et absente : la page 2, qui porte les repères de la suite, n'est la suite de rien.
        var r = Lire([.. PageBilan(1), .. PageSuite(2)], AvecPageSuivieFacultative());

        Assert.Equal(100m, Valeur(r, "terrains").Valeur);
        Assert.Null(Valeur(r, "exceptionnelles").Valeur);
        Assert.Contains("page absente", Valeur(r, "exceptionnelles").Motif, StringComparison.Ordinal);
        Assert.Equal(["P1"], r.Document!.PagesRetenues.Keys.Order().ToArray());
    }

    [Fact]
    public void Quand_la_page_suivie_est_presente_en_plusieurs_exemplaires_la_page_qui_la_suit_n_est_pas_retenue_sans_refus()
    {
        var r = Lire([.. PageBilan(1), .. PageCompte(2), .. PageSuite(3), .. PageCompte(4)], AvecPageSuivieFacultative());

        Assert.True(r.EstReconnu);
        Assert.Null(Valeur(r, "exceptionnelles").Valeur);
        Assert.Null(Valeur(r, "production").Valeur);
        Assert.Equal(["P1"], r.Document!.PagesRetenues.Keys.Order().ToArray());
    }

    // --- Réserve générale ------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Avec_une_reserve_une_valeur_d_origine_officielle_n_est_jamais_lue_et_le_motif_porte_la_reserve()
    {
        var r = Lire([.. PageBilan(1), .. PageCompte(2)]);

        var v = Valeur(r, "terrains");
        Assert.Equal(100m, v.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
        Assert.Contains("mise en page fictive d'un seul document, non sourcée", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_reserve_la_meme_valeur_est_lue()
    {
        var r = Lire([.. PageBilan(1), .. PageCompte(2)], Descripteur(SansReserve));

        var v = Valeur(r, "terrains");
        Assert.Equal(NiveauConfiance.Lu, v.Confiance);
        Assert.Null(v.Motif);
    }

    [Fact]
    public void La_reserve_ne_donne_aucune_valeur_a_un_poste_non_trouve()
    {
        var sansProduction = PageCompte(2).Where(m => m.Texte != "250");

        var r = Lire([.. PageBilan(1), .. sansProduction]);

        var v = Valeur(r, "production");
        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.DoesNotContain("non sourcée", v.Motif, StringComparison.Ordinal);
    }

    // --- Hauteur maximale sous le libellé du millésime ------------------------------------------------------------------------------------------

    [Fact]
    public void La_date_de_cloture_a_treize_points_sous_le_libelle_est_lue_avec_la_hauteur_maximale_du_descripteur()
    {
        var r = Lire([.. PageBilan(1, "31/12/2025", 13), .. PageCompte(2)]);

        Assert.True(r.EstReconnu);
        Assert.Equal(2025, r.Document!.Millesime);
    }

    [Fact]
    public void Sans_hauteur_maximale_la_valeur_par_defaut_du_moteur_refuse_la_date_a_treize_points()
    {
        var d = Descripteur(j => j.Replace(", \"hauteurMax\": 16", string.Empty, StringComparison.Ordinal));

        var r = Lire([.. PageBilan(1, "31/12/2025", 13), .. PageCompte(2)], d);

        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
    }

    [Theory]
    [InlineData(16, 16, true)]
    [InlineData(16, 16.5, false)]
    [InlineData(13, 13, true)]
    [InlineData(12, 12, true)]
    [InlineData(12, 12.5, false)]
    public void La_hauteur_maximale_est_inclusive_et_s_applique_a_l_ecart_entre_le_libelle_et_la_date(double hauteur, double ecart, bool lue)
    {
        var d = Descripteur(j => j.Replace("\"hauteurMax\": 16", "\"hauteurMax\": " + hauteur.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal));

        var r = Lire([.. PageBilan(1, "31/12/2025", ecart), .. PageCompte(2)], d);

        Assert.Equal(lue, r.EstReconnu);
        if (!lue)
        {
            Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        }
    }
}
