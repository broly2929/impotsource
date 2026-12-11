using System.IO;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>
/// Extensions du lecteur JSON strict (J37, étape 2a, D56) : pages logiques, sections, poste de contrôle seul, règle « code de ligne confirmé par la colonne », vérifications de millésime multiples,
/// contrôles signés avec tolérance d'arrondi et contrôles informatifs. Descripteur fictif (aucun vrai format) ; <c>descripteur-demo.json</c> et le JSON de J36 restent lisibles tels quels.
/// </summary>
public class LecteurDescripteurPagesTests
{
    /// <summary>Descripteur fictif à deux pages logiques et deux sections (même libellé « Terrains » dans les deux sections de la seconde page).</summary>
    private const string Pages = """
    {
      "id": "pages-test",
      "titre": "Liasse fictive",
      "version": 1,
      "module": "LocationMeublee",
      "millesime": {
        "anneeRevenus": 2025, "anneeLue": 2025, "libelle": "N clos le", "page": "P1", "forme": "DateJjMmAaaa", "emplacement": "SousLeLibelle",
        "complements": [ { "page": "P1", "libelle": "ED-A", "anneeLue": 2026 }, { "page": "P2", "libelle": "ED-B", "anneeLue": 2026 } ]
      },
      "reperesIdentite": [],
      "codesDeLigne": [ "218", "232", "420", "422", "510" ],
      "codesDont": [ "217" ],
      "pages": [
        { "id": "P1", "reperesIdentite": [ "Compte fictif", "ED-A" ] },
        { "id": "P2", "reperesIdentite": [ "Tableau fictif", "ED-B" ] }
      ],
      "sections": [
        { "id": "S1", "page": "P2", "debut": "I Cadre un", "fin": "II Cadre deux" },
        { "id": "S2", "page": "P2", "debut": "II Cadre deux" }
      ],
      "postes": [
        {
          "id": "p218", "champCible": "lmnp.exemple", "libellePoste": "Services", "page": "P1",
          "synonymes": [ { "libelle": "Production vendue services", "origine": "Officiel", "date": "2026-12-07", "reference": "cerfa fictif, code 218" } ],
          "regle": { "type": "CodeDeLigne", "parametre": "218", "colonne": "N clos le", "videVautZero": true }
        },
        {
          "id": "p232", "controleSeul": true, "libellePoste": "Total", "page": "P1",
          "synonymes": [ { "libelle": "Total des produits", "origine": "Officiel", "date": "2026-12-07", "reference": "cerfa fictif, code 232" } ],
          "regle": { "type": "CodeDeLigne", "parametre": "232", "colonne": "N clos le" }
        },
        {
          "id": "t1", "champCible": "lmnp.terrain", "libellePoste": "Terrains (cadre un)", "page": "P2", "section": "S1",
          "synonymes": [ { "libelle": "Terrains", "origine": "Officiel", "date": "2026-12-07", "reference": "cerfa fictif, code 420" } ],
          "regle": { "type": "CodeDeLigne", "parametre": "420", "colonne": "début", "codeSuivant": "422" }
        },
        {
          "id": "t2", "controleSeul": true, "libellePoste": "Terrains (cadre deux)", "page": "P2", "section": "S2",
          "synonymes": [ { "libelle": "Terrains", "origine": "Officiel", "date": "2026-12-07", "reference": "cerfa fictif, code 510" } ],
          "regle": { "type": "CodeDeLigne", "parametre": "510", "colonne": "début" }
        }
      ],
      "controles": [
        { "id": "c1", "total": "p232", "termes": [ "p218", "t1" ], "termesSoustraits": [ "t2" ], "toleranceArrondi": true },
        { "id": "c2", "total": "t2", "termes": [ "t1" ], "informatif": true, "toleranceArrondi": true }
      ]
    }
    """;

    private static InvalidDataException Refus(string json) => Assert.Throws<InvalidDataException>(() => LecteurDescripteur.Lire(json));

    private static string Modifie(string ancien, string nouveau)
    {
        Assert.Contains(ancien, Pages, StringComparison.Ordinal);
        return Pages.Replace(ancien, nouveau, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_descripteur_a_pages_et_sections_est_lu_en_entier()
    {
        var d = LecteurDescripteur.Lire(Pages);

        Assert.Empty(d.ReperesIdentite);
        Assert.Equal(["P1", "P2"], d.Pages.Select(p => p.Id).ToArray());
        Assert.Equal(["Tableau fictif", "ED-B"], d.Pages[1].ReperesIdentite);
        Assert.Equal(new SectionDePage("S1", "P2", "I Cadre un", "II Cadre deux"), d.Sections[0]);
        Assert.Equal(new SectionDePage("S2", "P2", "II Cadre deux", null), d.Sections[1]);
        Assert.Equal("P1", d.Postes[0].Page);
        Assert.Equal("S2", d.Postes[3].Section);
    }

    [Fact]
    public void Un_poste_de_controle_seul_n_a_pas_de_champ_cible()
    {
        var d = LecteurDescripteur.Lire(Pages);

        Assert.Equal("lmnp.exemple", d.Postes[0].ChampCible);
        Assert.Null(d.Postes[1].ChampCible);
        Assert.Null(d.Postes[3].ChampCible);
    }

    [Fact]
    public void La_regle_code_de_ligne_porte_sa_colonne_de_repli_et_l_option_vide_vaut_zero()
    {
        var d = LecteurDescripteur.Lire(Pages);

        Assert.Equal(new RegleAssociation(TypeRegle.CodeDeLigne, "218", "N clos le", true), d.Postes[0].Regle);
        Assert.Equal(new RegleAssociation(TypeRegle.CodeDeLigne, "232", "N clos le", false), d.Postes[1].Regle);
    }

    [Fact]
    public void La_regle_code_de_ligne_porte_le_code_de_la_case_suivante_qui_borne_le_montant()
    {
        var d = LecteurDescripteur.Lire(Pages);

        Assert.Equal(new RegleAssociation(TypeRegle.CodeDeLigne, "420", "début", false, "422"), d.Postes[2].Regle);
        Assert.Null(d.Postes[0].Regle.CodeSuivant);
    }

    [Theory]
    [InlineData("\"colonne\": \"début\", \"codeSuivant\": \"422\"", "\"colonne\": \"début\", \"codeSuivant\": \"420\"")]
    [InlineData("\"colonne\": \"début\", \"codeSuivant\": \"422\"", "\"colonne\": \"début\", \"codeSuivant\": \"4 22\"")]
    [InlineData("\"colonne\": \"début\", \"codeSuivant\": \"422\"", "\"colonne\": \"début\", \"codeSuivant\": \" \"")]
    [InlineData("\"type\": \"CodeDeLigne\", \"parametre\": \"420\", \"colonne\": \"début\", \"codeSuivant\": \"422\"", "\"type\": \"CodeDeLigne\", \"parametre\": \"420\", \"codeSuivant\": \"422\"")]
    [InlineData("\"type\": \"CodeDeLigne\", \"parametre\": \"420\", \"colonne\": \"début\", \"codeSuivant\": \"422\"", "\"type\": \"MemeLigne\", \"codeSuivant\": \"422\"")]
    public void Le_code_de_la_case_suivante_est_un_code_distinct_reserve_au_code_de_ligne_confirme(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Fact]
    public void Le_millesime_porte_sa_page_sa_forme_son_emplacement_et_ses_verifications_complementaires()
    {
        var m = LecteurDescripteur.Lire(Pages).Millesime;

        Assert.Equal(2025, m.AnneeRevenus);
        Assert.Equal("P1", m.Page);
        Assert.Equal(FormeAnnee.DateJjMmAaaa, m.Forme);
        Assert.Equal(EmplacementAnnee.SousLeLibelle, m.Emplacement);
        Assert.Equal(
            [new VerificationMillesime("P1", "N clos le", 2025, FormeAnnee.DateJjMmAaaa, EmplacementAnnee.SousLeLibelle), new VerificationMillesime("P1", "ED-A", 2026), new VerificationMillesime("P2", "ED-B", 2026)],
            m.Verifications);
    }

    [Fact]
    public void Les_controles_portent_termes_soustraits_tolerance_et_caractere_informatif()
    {
        var d = LecteurDescripteur.Lire(Pages);

        Assert.Equal(["t2"], d.Controles[0].TermesSoustraits);
        Assert.True(d.Controles[0].ToleranceArrondi);
        Assert.False(d.Controles[0].Informatif);
        Assert.True(d.Controles[1].Informatif);
        Assert.Empty(d.Controles[1].TermesSoustraits);
    }

    [Fact]
    public void Le_json_de_J36_sans_extension_garde_ses_valeurs_par_defaut()
    {
        var d = LecteurDescripteur.Lire(DescripteurDeTest.Valide);

        Assert.Empty(d.Pages);
        Assert.Empty(d.Sections);
        Assert.Null(d.Postes[0].Page);
        Assert.Null(d.Postes[0].Section);
        Assert.Null(d.Postes[2].Regle.Colonne);
        Assert.False(d.Postes[2].Regle.VideVautZero);
        Assert.Equal([new VerificationMillesime(null, "Revenus de l'annee", 2025)], d.Millesime.Verifications);
        Assert.Empty(d.Controles[0].TermesSoustraits);
        Assert.False(d.Controles[0].ToleranceArrondi);
        Assert.False(d.Controles[0].Informatif);
    }

    [Fact]
    public void Les_codes_de_ligne_et_les_codes_dont_du_formulaire_sont_lus()
    {
        var d = LecteurDescripteur.Lire(Pages);

        Assert.Equal(["218", "232", "420", "422", "510"], d.CodesDeLigne);
        Assert.Equal(["217"], d.CodesDont);
        Assert.Empty(LecteurDescripteur.Lire(DescripteurDeTest.Valide).CodesDeLigne);
        Assert.Empty(LecteurDescripteur.Lire(DescripteurDeTest.Valide).CodesDont);
    }

    [Theory]
    [InlineData("\"codesDont\": [ \"217\" ]", "\"codesDont\": [ \"218\" ]")]
    [InlineData("\"codesDont\": [ \"217\" ]", "\"codesDont\": [ \"232\" ]")]
    [InlineData("\"codesDont\": [ \"217\" ]", "\"codesDont\": [ \"2 17\" ]")]
    [InlineData("\"codesDont\": [ \"217\" ]", "\"codesDont\": [ \" \" ]")]
    [InlineData("\"codesDeLigne\": [ \"218\", \"232\", \"420\", \"422\", \"510\" ]", "\"codesDeLigne\": [ \"218\", \"218\" ]")]
    [InlineData("\"codesDeLigne\": [ \"218\", \"232\", \"420\", \"422\", \"510\" ]", "\"codesDeLigne\": [ \"\" ]")]
    public void Les_listes_de_codes_refusent_les_doublons_les_blancs_et_un_code_dont_qui_est_un_code_de_ligne(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    // --- Refus -----------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("\"controleSeul\": true, \"libellePoste\": \"Total\"", "\"libellePoste\": \"Total\"")]
    [InlineData("\"controleSeul\": true, \"libellePoste\": \"Total\"", "\"controleSeul\": true, \"champCible\": \"x.y\", \"libellePoste\": \"Total\"")]
    [InlineData("\"controleSeul\": true, \"libellePoste\": \"Total\"", "\"controleSeul\": false, \"libellePoste\": \"Total\"")]
    public void Le_champ_cible_n_est_absent_que_pour_un_poste_de_controle_seul_declare_comme_tel(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Theory]
    [InlineData("\"libellePoste\": \"Services\", \"page\": \"P1\"", "\"libellePoste\": \"Services\"")]
    [InlineData("\"libellePoste\": \"Services\", \"page\": \"P1\"", "\"libellePoste\": \"Services\", \"page\": \"P9\"")]
    [InlineData("\"page\": \"P2\", \"section\": \"S1\"", "\"page\": \"P1\", \"section\": \"S1\"")]
    [InlineData("\"page\": \"P2\", \"section\": \"S1\"", "\"page\": \"P2\", \"section\": \"S9\"")]
    [InlineData("\"page\": \"P1\", \"forme\"", "\"page\": \"P9\", \"forme\"")]
    [InlineData("{ \"page\": \"P1\", \"libelle\": \"ED-A\"", "{ \"libelle\": \"ED-A\"")]
    public void Un_poste_une_section_ou_un_millesime_se_rattache_a_une_page_connue_et_une_section_a_sa_page(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Theory]
    [InlineData("\"reperesIdentite\": [],", "\"reperesIdentite\": [ \"terrains\" ],")]
    [InlineData("[ \"Compte fictif\", \"ED-A\" ]", "[ \"Compte fictif\", \"Terrains\" ]")]
    [InlineData("{ \"id\": \"P2\", \"reperesIdentite\": [ \"Tableau fictif\", \"ED-B\" ] }", "{ \"id\": \"P1\", \"reperesIdentite\": [ \"Tableau fictif\", \"ED-B\" ] }")]
    [InlineData("{ \"id\": \"P2\", \"reperesIdentite\": [ \"Tableau fictif\", \"ED-B\" ] }", "{ \"id\": \"P2\", \"reperesIdentite\": [] }")]
    [InlineData("{ \"id\": \"S2\", \"page\": \"P2\", \"debut\": \"II Cadre deux\" }", "{ \"id\": \"S1\", \"page\": \"P2\", \"debut\": \"II Cadre deux\" }")]
    [InlineData("{ \"id\": \"S2\", \"page\": \"P2\", \"debut\": \"II Cadre deux\" }", "{ \"id\": \"S2\", \"page\": \"P2\", \"debut\": \" \" }")]
    [InlineData("\"forme\": \"DateJjMmAaaa\"", "\"forme\": \"Autre\"")]
    [InlineData("\"emplacement\": \"SousLeLibelle\"", "\"emplacement\": \"Ailleurs\"")]
    public void Les_pages_les_sections_et_les_formes_de_millesime_inconnues_ou_incoherentes_sont_refusees(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Fact]
    public void Sans_page_ni_repere_le_descripteur_n_a_aucun_moyen_d_identifier_le_document()
    {
        // Garde négative (verte dès l'écriture, le lecteur de J36 refuse déjà « zéro repère ») ; contrôle positif : le descripteur à pages sans repère de document est lu (test ci-dessus).
        var json = """
        { "id": "d", "titre": "T", "version": 1, "module": "Ir", "millesime": { "anneeRevenus": 2025, "anneeLue": 2025, "libelle": "annee" }, "reperesIdentite": [], "postes": [
          { "id": "p", "champCible": "1AJ", "libellePoste": "P", "synonymes": [ { "libelle": "un", "origine": "VarianteDeCabinet", "date": "2026-12-07" } ], "regle": { "type": "MemeLigne" } } ] }
        """;

        Refus(json);
    }

    [Fact]
    public void Un_synonyme_peut_etre_partage_entre_deux_sections_mais_pas_dans_une_meme_section()
    {
        Assert.NotNull(LecteurDescripteur.Lire(Pages));

        // Même section, même libellé, même code de ligne : refusé ; codes distincts (deux colonnes d'une ligne) : admis.
        Refus(Modifie("\"section\": \"S2\",", "\"section\": \"S1\",").Replace("\"parametre\": \"510\"", "\"parametre\": \"420\"", StringComparison.Ordinal));
        Assert.NotNull(LecteurDescripteur.Lire(Modifie("\"section\": \"S2\",", "\"section\": \"S1\",")));
    }

    private const string RegleCode232 = "\"regle\": { \"type\": \"CodeDeLigne\", \"parametre\": \"232\", \"colonne\": \"N clos le\" }";

    [Fact]
    public void Un_synonyme_n_est_pas_partage_par_deux_postes_d_une_meme_page_sauf_deux_colonnes_d_une_meme_ligne()
    {
        var partage = Modifie("\"libelle\": \"Total des produits\"", "\"libelle\": \"Production vendue services\"");

        // Deux colonnes d'une même ligne (codes de ligne distincts, repli par la colonne) : admis.
        Assert.NotNull(LecteurDescripteur.Lire(partage));
        // Même code : refusé.
        Refus(partage.Replace("\"parametre\": \"232\"", "\"parametre\": \"218\"", StringComparison.Ordinal));
        // Une règle qui n'est pas « code de ligne confirmé par la colonne » : refusé.
        Refus(partage.Replace(RegleCode232, "\"regle\": { \"type\": \"MemeLigne\" }", StringComparison.Ordinal));
    }

    [Fact]
    public void Un_synonyme_peut_etre_partage_entre_deux_pages()
    {
        var json = Modifie("\"libellePoste\": \"Total\", \"page\": \"P1\"", "\"libellePoste\": \"Total\", \"page\": \"P2\"")
            .Replace("\"libelle\": \"Total des produits\"", "\"libelle\": \"Production vendue services\"", StringComparison.Ordinal)
            .Replace(RegleCode232, "\"regle\": { \"type\": \"MemeLigne\" }", StringComparison.Ordinal);

        Assert.NotNull(LecteurDescripteur.Lire(json));
    }

    [Fact]
    public void Un_poste_sans_section_recouvre_les_sections_de_sa_page_pour_le_partage_des_synonymes()
    {
        var json = Modifie("\"libellePoste\": \"Total\", \"page\": \"P1\"", "\"libellePoste\": \"Total\", \"page\": \"P2\"")
            .Replace("\"libelle\": \"Total des produits\"", "\"libelle\": \"Terrains\"", StringComparison.Ordinal)
            .Replace(RegleCode232, "\"regle\": { \"type\": \"MemeLigne\" }", StringComparison.Ordinal);

        Refus(json);
    }

    [Theory]
    [InlineData("\"colonne\": \"début\" }", "\"colonne\": \" \" }")]
    [InlineData("\"type\": \"CodeDeLigne\", \"parametre\": \"420\", \"colonne\": \"début\"", "\"type\": \"MemeLigne\", \"colonne\": \"début\"")]
    [InlineData("\"type\": \"CodeDeLigne\", \"parametre\": \"420\", \"colonne\": \"début\"", "\"type\": \"Colonne\", \"parametre\": \"début\", \"colonne\": \"début\"")]
    [InlineData("\"type\": \"CodeDeLigne\", \"parametre\": \"218\", \"colonne\": \"N clos le\", \"videVautZero\": true", "\"type\": \"MemeLigne\", \"videVautZero\": true")]
    [InlineData("\"type\": \"CodeDeLigne\", \"parametre\": \"218\", \"colonne\": \"N clos le\", \"videVautZero\": true", "\"type\": \"CodeDeLigne\", \"parametre\": \"218\", \"videVautZero\": true")]
    public void La_colonne_de_repli_et_l_option_vide_vaut_zero_ne_vont_qu_avec_le_code_de_ligne_confirme(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Theory]
    [InlineData("\"termesSoustraits\": [ \"t2\" ]", "\"termesSoustraits\": [ \"inconnu\" ]")]
    [InlineData("\"termesSoustraits\": [ \"t2\" ]", "\"termesSoustraits\": [ \"p232\" ]")]
    [InlineData("\"termesSoustraits\": [ \"t2\" ]", "\"termesSoustraits\": [ \"p218\" ]")]
    [InlineData("\"termesSoustraits\": [ \"t2\" ]", "\"termesSoustraits\": [ \"t2\", \"t2\" ]")]
    [InlineData("\"termes\": [ \"t1\" ], \"informatif\": true", "\"termes\": [ \"t1\" ]")]
    public void Un_controle_ne_soustrait_que_des_postes_existants_distincts_et_une_egalite_est_informative(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Fact]
    public void Un_controle_informatif_peut_etre_une_egalite_de_deux_lectures()
    {
        var d = LecteurDescripteur.Lire(Pages);

        Assert.Equal(["t1"], d.Controles[1].Termes);
        Assert.True(d.Controles[1].Informatif);
    }
}
