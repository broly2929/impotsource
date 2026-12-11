using System.IO;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>
/// Grille de nombres sans intitulé (J53, étape 1 ; D57 : ajout du 2026-12-09) : lecteur JSON strict et validation des extensions facultatives du modèle (grille, page identifiée par sa structure, page qui tolère les glyphes non
/// résolus hors des lignes lues, règle « cellule de grille »). Descripteur fictif ; chaque refus a son contrôle positif ; aucun descripteur publié n'est modifié (les extensions sont facultatives).
/// </summary>
public class LecteurDescripteurGrilleTests
{
    private const string Base = """
    {
      "id": "grille-test",
      "titre": "Avis fictif à grille",
      "version": 1,
      "module": "TaxeFonciere",
      "millesime": { "anneeRevenus": 2025, "anneeLue": 2026, "libelle": "Date", "page": "P1", "forme": "DateJjMmAaaa" },
      "reperesIdentite": [],
      "pages": [
        { "id": "P1", "reperesIdentite": [ "Avis fictif", "A payer" ], "tolereGlyphesHorsLignesLues": true },
        { "id": "P2", "reperesIdentite": [], "grille": "G" }
      ],
      "grilles": [
        {
          "id": "G", "page": "P2", "colonneTotal": "tot", "margeAmbiguite": 3.5,
          "colonnes": [
            { "id": "c1", "de": 84, "a": 150 },
            { "id": "c2", "de": 150, "a": 217.5 },
            { "id": "tot", "de": 485, "a": 552 }
          ]
        }
      ],
      "postes": [
        {
          "id": "c1-base", "champCible": "tf.fictif.base", "libellePoste": "Colonne un : base", "page": "P2",
          "synonymes": [],
          "regle": { "type": "CelluleDeGrille", "grille": "G", "parametre": "c1", "rangee": "Base" }
        },
        {
          "id": "frais", "champCible": "tf.fictif.frais", "libellePoste": "Frais", "page": "P2",
          "synonymes": [],
          "regle": { "type": "CelluleDeGrille", "grille": "G", "parametre": "tot", "rangee": "Frais" }
        },
        {
          "id": "du", "champCible": "tf.fictif.du", "libellePoste": "Montant à payer", "page": "P1",
          "synonymes": [ { "libelle": "A payer", "origine": "ConstateSurEmpreinte", "date": "2026-12-09" } ],
          "regle": { "type": "SousLeLibelle" }
        }
      ]
    }
    """;

    private static InvalidDataException Refus(string ancien, string nouveau)
    {
        Assert.NotNull(LecteurDescripteur.Lire(Base));
        Assert.Contains(ancien, Base, StringComparison.Ordinal);
        var e = Assert.Throws<InvalidDataException>(() => LecteurDescripteur.Lire(Base.Replace(ancien, nouveau, StringComparison.Ordinal)));
        Assert.StartsWith("Descripteur invalide", e.Message, StringComparison.Ordinal);
        return e;
    }

    [Fact]
    public void Une_grille_est_lue_avec_ses_colonnes_en_decimal_sa_marge_et_la_page_qui_la_porte()
    {
        var d = LecteurDescripteur.Lire(Base);

        var g = Assert.Single(d.Grilles);
        Assert.Equal(("G", "P2", "tot", 3.5m), (g.Id, g.Page, g.ColonneTotal, g.MargeAmbiguite));
        Assert.Equal([("c1", 84m, 150m), ("c2", 150m, 217.5m), ("tot", 485m, 552m)], g.Colonnes.Select(c => (c.Id, c.De, c.A)).ToArray());
        Assert.Equal("G", d.Pages.Single(p => p.Id == "P2").Grille);
        Assert.Empty(d.Pages.Single(p => p.Id == "P2").ReperesIdentite);
        Assert.True(d.Pages.Single(p => p.Id == "P1").TolereGlyphesHorsLignesLues);
        Assert.False(d.Pages.Single(p => p.Id == "P2").TolereGlyphesHorsLignesLues);
        var regle = d.Postes.Single(p => p.Id == "c1-base").Regle;
        Assert.Equal((TypeRegle.CelluleDeGrille, "G", "c1", RangeeDeGrille.Base), (regle.Type, regle.Grille, regle.Parametre, regle.Rangee));
        Assert.Empty(d.Postes.Single(p => p.Id == "c1-base").Synonymes);
    }

    [Fact]
    public void La_marge_d_ambiguite_vaut_3_points_par_defaut()
    {
        var d = LecteurDescripteur.Lire(Base.Replace(", \"margeAmbiguite\": 3.5", string.Empty, StringComparison.Ordinal));

        Assert.Equal(3m, Assert.Single(d.Grilles).MargeAmbiguite);
    }

    [Fact]
    public void Un_descripteur_sans_grille_reste_lu_comme_avant()
    {
        var d = LecteurDescripteur.Lire(DescripteurDeTest.Valide);

        Assert.Empty(d.Grilles);
        Assert.All(d.Pages, p => Assert.Null(p.Grille));
    }

    [Fact]
    public void Une_page_sans_repere_et_sans_grille_est_refusee()
    {
        Refus("\"reperesIdentite\": [], \"grille\": \"G\"", "\"reperesIdentite\": []");
    }

    [Theory]
    [InlineData("\"id\": \"G\", \"page\": \"P2\", \"colonneTotal\"", "\"id\": \"G é\", \"page\": \"P2\", \"colonneTotal\"")]
    [InlineData("\"id\": \"G\", \"page\": \"P2\", \"colonneTotal\"", "\"id\": \"G\", \"page\": \"inconnue\", \"colonneTotal\"")]
    [InlineData("\"colonneTotal\": \"tot\"", "\"colonneTotal\": \"absente\"")]
    [InlineData("\"margeAmbiguite\": 3.5", "\"margeAmbiguite\": 0")]
    [InlineData("\"margeAmbiguite\": 3.5", "\"margeAmbiguite\": 33.5")]
    [InlineData("{ \"id\": \"c2\", \"de\": 150, \"a\": 217.5 }", "{ \"id\": \"c2\", \"de\": 150, \"a\": 150 }")]
    [InlineData("{ \"id\": \"c2\", \"de\": 150, \"a\": 217.5 }", "{ \"id\": \"c2\", \"de\": 140, \"a\": 217.5 }")]
    [InlineData("{ \"id\": \"c2\", \"de\": 150, \"a\": 217.5 }", "{ \"id\": \"c1\", \"de\": 150, \"a\": 217.5 }")]
    [InlineData("{ \"id\": \"c1\", \"de\": 84, \"a\": 150 }", "{ \"id\": \"c1\", \"de\": -1, \"a\": 150 }")]
    [InlineData("{ \"id\": \"tot\", \"de\": 485, \"a\": 552 }", "{ \"id\": \"tot\", \"de\": 485, \"a\": 3000 }")]
    public void Une_grille_incoherente_est_refusee(string ancien, string nouveau)
    {
        Refus(ancien, nouveau);
    }

    [Fact]
    public void Une_grille_sans_colonne_est_refusee()
    {
        var e = Assert.Throws<InvalidDataException>(() => LecteurDescripteur.Lire(Base.Replace("{ \"id\": \"c1\", \"de\": 84, \"a\": 150 },", string.Empty, StringComparison.Ordinal)
            .Replace("{ \"id\": \"c2\", \"de\": 150, \"a\": 217.5 },", string.Empty, StringComparison.Ordinal).Replace("{ \"id\": \"tot\", \"de\": 485, \"a\": 552 }", string.Empty, StringComparison.Ordinal)));
        Assert.StartsWith("Descripteur invalide", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void La_page_et_la_grille_se_designent_l_une_l_autre()
    {
        Refus("\"grille\": \"G\" }", "\"grille\": \"inconnue\" }");
        Refus("{ \"id\": \"P2\", \"reperesIdentite\": [], \"grille\": \"G\" }", "{ \"id\": \"P2\", \"reperesIdentite\": [] , \"grille\": \"G\" }, { \"id\": \"P3\", \"reperesIdentite\": [ \"Autre\" ], \"grille\": \"G\" }");
    }

    [Theory]
    [InlineData("\"grille\": \"G\", \"parametre\": \"c1\", \"rangee\": \"Base\"", "\"grille\": \"X\", \"parametre\": \"c1\", \"rangee\": \"Base\"")]
    [InlineData("\"grille\": \"G\", \"parametre\": \"c1\", \"rangee\": \"Base\"", "\"grille\": \"G\", \"parametre\": \"zz\", \"rangee\": \"Base\"")]
    [InlineData("\"grille\": \"G\", \"parametre\": \"c1\", \"rangee\": \"Base\"", "\"grille\": \"G\", \"parametre\": \"c1\"")]
    [InlineData("\"grille\": \"G\", \"parametre\": \"c1\", \"rangee\": \"Base\"", "\"parametre\": \"c1\", \"rangee\": \"Base\"")]
    [InlineData("\"grille\": \"G\", \"parametre\": \"tot\", \"rangee\": \"Frais\"", "\"grille\": \"G\", \"parametre\": \"c1\", \"rangee\": \"Frais\"")]
    [InlineData("\"champCible\": \"tf.fictif.base\", \"libellePoste\": \"Colonne un : base\", \"page\": \"P2\"", "\"champCible\": \"tf.fictif.base\", \"libellePoste\": \"Colonne un : base\", \"page\": \"P1\"")]
    [InlineData("\"champCible\": \"tf.fictif.base\", \"libellePoste\": \"Colonne un : base\", \"page\": \"P2\"", "\"champCible\": \"tf.fictif.base\", \"libellePoste\": \"Colonne un : base\", \"page\": \"P2\", \"section\": \"S\"")]
    public void Une_regle_cellule_de_grille_incoherente_est_refusee(string ancien, string nouveau)
    {
        Refus(ancien, nouveau);
    }

    [Fact]
    public void La_grille_et_la_rangee_sont_reservees_a_la_regle_cellule_de_grille()
    {
        Refus("\"type\": \"SousLeLibelle\"", "\"type\": \"SousLeLibelle\", \"grille\": \"G\"");
        Refus("\"type\": \"SousLeLibelle\"", "\"type\": \"SousLeLibelle\", \"rangee\": \"Base\"");
    }

    [Fact]
    public void Un_poste_a_une_autre_regle_exige_toujours_un_synonyme()
    {
        Refus("\"synonymes\": [ { \"libelle\": \"A payer\", \"origine\": \"ConstateSurEmpreinte\", \"date\": \"2026-12-09\" } ]", "\"synonymes\": []");
    }

    [Fact]
    public void Une_cellule_de_grille_n_a_pas_de_synonyme()
    {
        Assert.NotNull(LecteurDescripteur.Lire(Base));
        var json = System.Text.RegularExpressions.Regex.Replace(
            Base,
            "(\"id\": \"frais\".*?\"synonymes\": )\\[\\]",
            "$1[ { \"libelle\": \"Frais\", \"origine\": \"ConstateSurEmpreinte\", \"date\": \"2026-12-09\" } ]",
            System.Text.RegularExpressions.RegexOptions.Singleline);
        Assert.NotEqual(Base, json);

        var e = Assert.Throws<InvalidDataException>(() => LecteurDescripteur.Lire(json));

        Assert.StartsWith("Descripteur invalide", e.Message, StringComparison.Ordinal);
        Assert.Contains("aucun synonyme", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_propriete_inconnue_dans_une_grille_reste_refusee()
    {
        Assert.Throws<InvalidDataException>(() => LecteurDescripteur.Lire(Base.Replace("\"colonneTotal\": \"tot\",", "\"colonneTotal\": \"tot\", \"inconnue\": 1,", StringComparison.Ordinal)));
    }

    [Fact]
    public void Le_millesime_peut_s_ancrer_sous_un_libelle_et_un_ancrage_vide_est_refuse()
    {
        var json = Base.Replace("\"forme\": \"DateJjMmAaaa\" }", "\"forme\": \"DateJjMmAaaa\", \"apres\": \"A payer\" }", StringComparison.Ordinal);
        Assert.NotEqual(Base, json);

        Assert.Equal("A payer", LecteurDescripteur.Lire(json).Millesime.Apres);
        Assert.Null(LecteurDescripteur.Lire(Base).Millesime.Apres);
        Refus("\"forme\": \"DateJjMmAaaa\" }", "\"forme\": \"DateJjMmAaaa\", \"apres\": \" \" }");
    }
}
