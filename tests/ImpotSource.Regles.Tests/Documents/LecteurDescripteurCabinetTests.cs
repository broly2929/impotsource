using System.IO;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>
/// Extensions du lecteur JSON strict et de la validation (J40, D59) : repères de page « ligne entière » (le repère est toute la ligne), page qui suit immédiatement une autre, réserve générale du document
/// (toute valeur lue au plus « à vérifier »), hauteur maximale sous le libellé d'un millésime. Descripteur fictif (aucun vrai format) ; chaque refus a son contrôle positif (le descripteur de base est lu en entier).
/// </summary>
public class LecteurDescripteurCabinetTests
{
    private const string Base = """
    {
      "id": "cabinet-test",
      "titre": "Bilan fictif",
      "version": 1,
      "module": "LocationMeublee",
      "reserve": "mise en page d'un seul cabinet fictif, non sourcée",
      "millesime": {
        "anneeRevenus": 2025, "anneeLue": 2025, "libelle": "Net", "page": "P1", "forme": "DateJjMmAaaa", "emplacement": "SousLeLibelle", "hauteurMax": 16,
        "complements": [ { "page": "P1", "libelle": "Édition", "anneeLue": 2026, "forme": "Annee", "emplacement": "SousLeLibelle", "hauteurMax": 20 } ]
      },
      "reperesIdentite": [],
      "pages": [
        { "id": "P1", "reperesIdentite": [ "Terrains" ], "reperesLigneEntiere": [ "Bilan fictif" ] },
        { "id": "P2", "reperesIdentite": [], "reperesLigneEntiere": [ "Compte fictif" ] },
        { "id": "P3", "reperesIdentite": [ "Charges exceptionnelles" ], "facultative": true, "suitDe": "P2" }
      ],
      "postes": [
        {
          "id": "terrains", "controleSeul": true, "libellePoste": "Terrains", "page": "P1",
          "synonymes": [ { "libelle": "Terrains", "origine": "ConstateSurEmpreinte", "date": "2026-12-09" } ],
          "regle": { "type": "MemeLigne" }
        },
        {
          "id": "production", "controleSeul": true, "libellePoste": "Production", "page": "P2",
          "synonymes": [ { "libelle": "Production vendue", "origine": "ConstateSurEmpreinte", "date": "2026-12-09" } ],
          "regle": { "type": "MemeLigne" }
        },
        {
          "id": "exceptionnelles", "controleSeul": true, "libellePoste": "Charges exceptionnelles", "page": "P3",
          "synonymes": [ { "libelle": "Charges exceptionnelles", "origine": "ConstateSurEmpreinte", "date": "2026-12-09" } ],
          "regle": { "type": "MemeLigne" }
        }
      ]
    }
    """;

    /// <summary>Refus de validation (« Descripteur invalide »), jamais un échec de lecture du JSON ; le descripteur de base est d'abord lu en entier (contrôle positif de chaque refus).</summary>
    private static InvalidDataException Refus(string json)
    {
        Assert.NotNull(LecteurDescripteur.Lire(Base));
        var e = Assert.Throws<InvalidDataException>(() => LecteurDescripteur.Lire(json));
        Assert.StartsWith("Descripteur invalide", e.Message, StringComparison.Ordinal);
        return e;
    }

    private static string Modifie(string ancien, string nouveau)
    {
        Assert.Contains(ancien, Base, StringComparison.Ordinal);
        return Base.Replace(ancien, nouveau, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_descripteur_a_reperes_ligne_entiere_page_qui_suit_reserve_et_hauteur_est_lu_en_entier()
    {
        var d = LecteurDescripteur.Lire(Base);

        Assert.Equal("mise en page d'un seul cabinet fictif, non sourcée", d.Reserve);
        Assert.Equal(["Terrains"], d.Pages[0].ReperesIdentite);
        Assert.Equal(["Bilan fictif"], d.Pages[0].ReperesLigneEntiere);
        Assert.Empty(d.Pages[1].ReperesIdentite);
        Assert.Equal(["Compte fictif"], d.Pages[1].ReperesLigneEntiere);
        Assert.Null(d.Pages[0].SuitDe);
        Assert.Equal("P2", d.Pages[2].SuitDe);
        Assert.True(d.Pages[2].Facultative);
        Assert.Empty(d.Pages[2].ReperesLigneEntiere);
        Assert.Equal(16m, d.Millesime.HauteurMax);
        Assert.Equal(20m, Assert.Single(d.Millesime.Complements!).HauteurMax);
        Assert.Equal(16m, d.Millesime.Verifications[0].HauteurMax);
        Assert.Equal(20m, d.Millesime.Verifications[1].HauteurMax);
    }

    [Fact]
    public void Les_options_absentes_gardent_le_comportement_des_descripteurs_publies()
    {
        var json = Base
            .Replace("\"reserve\": \"mise en page d'un seul cabinet fictif, non sourcée\",", string.Empty, StringComparison.Ordinal)
            .Replace(", \"hauteurMax\": 16", string.Empty, StringComparison.Ordinal)
            .Replace(", \"hauteurMax\": 20", string.Empty, StringComparison.Ordinal)
            .Replace(", \"reperesLigneEntiere\": [ \"Bilan fictif\" ]", string.Empty, StringComparison.Ordinal)
            .Replace(", \"suitDe\": \"P2\"", string.Empty, StringComparison.Ordinal)
            .Replace("\"reperesIdentite\": [], \"reperesLigneEntiere\": [ \"Compte fictif\" ]", "\"reperesIdentite\": [ \"Compte fictif\" ]", StringComparison.Ordinal);

        var d = LecteurDescripteur.Lire(json);

        Assert.Null(d.Reserve);
        Assert.Null(d.Millesime.HauteurMax);
        Assert.All(d.Pages, p => Assert.Empty(p.ReperesLigneEntiere));
        Assert.All(d.Pages, p => Assert.Null(p.SuitDe));
    }

    [Fact]
    public void Une_option_inconnue_reste_refusee_par_le_lecteur_strict()
    {
        Assert.NotNull(LecteurDescripteur.Lire(Base));

        var e = Assert.Throws<InvalidDataException>(() => LecteurDescripteur.Lire(Modifie("\"reperesLigneEntiere\": [ \"Bilan fictif\" ]", "\"reperesLigneEntier\": [ \"Bilan fictif\" ]")));

        Assert.StartsWith("Descripteur illisible", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"reperesIdentite\": [], \"reperesLigneEntiere\": [ \"Compte fictif\" ]", "\"reperesIdentite\": [], \"reperesLigneEntiere\": []")]
    [InlineData("\"reperesLigneEntiere\": [ \"Bilan fictif\" ]", "\"reperesLigneEntiere\": [ \"Bilan fictif\", \" \" ]")]
    [InlineData("\"reperesLigneEntiere\": [ \"Bilan fictif\" ]", "\"reperesLigneEntiere\": [ \"Bilan fictif\", \"bilan  FICTIF.\" ]")]
    [InlineData("\"reperesLigneEntiere\": [ \"Bilan fictif\" ]", "\"reperesLigneEntiere\": [ \"Bilan fictif\", \"Terrains\" ]")]
    public void Une_page_a_au_moins_un_repere_non_vide_et_sans_repetition_entre_ses_deux_listes(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Fact]
    public void Une_page_a_au_plus_vingt_reperes_toutes_listes_confondues()
    {
        var vingtEtUn = string.Join(", ", Enumerable.Range(1, 20).Select(i => $"\"Repère {i}\""));
        var vingt = string.Join(", ", Enumerable.Range(1, 19).Select(i => $"\"Repère {i}\""));

        Refus(Modifie("\"reperesIdentite\": [ \"Terrains\" ]", $"\"reperesIdentite\": [ {vingtEtUn} ]"));
        Assert.NotNull(LecteurDescripteur.Lire(Modifie("\"reperesIdentite\": [ \"Terrains\" ]", $"\"reperesIdentite\": [ {vingt} ]")));
    }

    [Fact]
    public void Un_repere_ligne_entiere_n_est_pas_un_synonyme_d_un_poste_d_une_autre_page_mais_peut_l_etre_dans_sa_page()
    {
        // « Bilan fictif » repère de P1 : synonyme d'un poste de P2, refusé ; synonyme d'un poste de P1, admis (comme un repère ordinaire, J38).
        var autrePage = Modifie("\"libelle\": \"Production vendue\"", "\"libelle\": \"Bilan fictif\"");
        Refus(autrePage);

        var memePage = Modifie("\"libelle\": \"Terrains\", \"origine\"", "\"libelle\": \"Bilan fictif\", \"origine\"");
        Assert.NotNull(LecteurDescripteur.Lire(memePage));
    }

    [Theory]
    [InlineData("\"suitDe\": \"P2\"", "\"suitDe\": \"P9\"")]
    [InlineData("\"suitDe\": \"P2\"", "\"suitDe\": \"P3\"")]
    [InlineData("\"suitDe\": \"P2\"", "\"suitDe\": \"\"")]
    public void Une_page_ne_suit_qu_une_autre_page_declaree(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Fact]
    public void Une_page_ne_suit_qu_une_page_declaree_avant_elle()
    {
        // P1 « suit » P3, déclarée après : refusé (l'ordre de déclaration est celui de la reconnaissance, jamais un cycle).
        Refus(Modifie("{ \"id\": \"P1\", \"reperesIdentite\": [ \"Terrains\" ], \"reperesLigneEntiere\": [ \"Bilan fictif\" ] }", "{ \"id\": \"P1\", \"reperesIdentite\": [ \"Terrains\" ], \"reperesLigneEntiere\": [ \"Bilan fictif\" ], \"suitDe\": \"P3\" }"));
    }

    [Theory]
    [InlineData("\"reserve\": \"mise en page d'un seul cabinet fictif, non sourcée\"", "\"reserve\": \"\"")]
    [InlineData("\"reserve\": \"mise en page d'un seul cabinet fictif, non sourcée\"", "\"reserve\": \"   \"")]
    public void La_reserve_est_un_texte_non_vide(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Fact]
    public void La_reserve_est_bornee()
    {
        Refus(Modifie("mise en page d'un seul cabinet fictif, non sourcée", new string('x', 301)));
        Assert.NotNull(LecteurDescripteur.Lire(Modifie("mise en page d'un seul cabinet fictif, non sourcée", new string('x', 300))));
    }

    [Theory]
    [InlineData("\"hauteurMax\": 16", "\"hauteurMax\": 0")]
    [InlineData("\"hauteurMax\": 16", "\"hauteurMax\": -3")]
    [InlineData("\"hauteurMax\": 16", "\"hauteurMax\": 60.5")]
    [InlineData("\"hauteurMax\": 20", "\"hauteurMax\": 0")]
    public void La_hauteur_maximale_est_strictement_positive_et_bornee(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Fact]
    public void La_hauteur_maximale_d_une_verification_sur_la_meme_ligne_est_refusee()
    {
        var json = Modifie("\"forme\": \"DateJjMmAaaa\", \"emplacement\": \"SousLeLibelle\", \"hauteurMax\": 16", "\"forme\": \"DateJjMmAaaa\", \"emplacement\": \"MemeLigne\", \"hauteurMax\": 16");

        Refus(json);
    }

    [Fact]
    public void La_hauteur_maximale_admet_ses_bornes()
    {
        Assert.Equal(60m, LecteurDescripteur.Lire(Modifie("\"hauteurMax\": 16", "\"hauteurMax\": 60")).Millesime.HauteurMax);
        Assert.Equal(0.5m, LecteurDescripteur.Lire(Modifie("\"hauteurMax\": 16", "\"hauteurMax\": 0.5")).Millesime.HauteurMax);
    }
}
