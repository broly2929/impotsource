using System.IO;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>
/// Extensions du lecteur JSON strict et de la validation (J38, D57) : tableaux lus par colonnes, règles « cellule de tableau » et « sous le libellé », page facultative, fin de section facultative, ligne vide admise,
/// termes vides d'un contrôle, origine « relevé sur un document réel ». Descripteur fictif (aucun vrai format) ; chaque refus a son contrôle positif (le descripteur de base est lu en entier).
/// </summary>
public class LecteurDescripteurTableauxTests
{
    private const string Base = """
    {
      "id": "tableau-test",
      "titre": "Avis fictif",
      "version": 1,
      "module": "TaxeFonciere",
      "millesime": { "anneeRevenus": 2025, "anneeLue": 2026, "libelle": "Avis fictif", "page": "P1" },
      "reperesIdentite": [],
      "pages": [
        { "id": "P1", "reperesIdentite": [ "Avis fictif", "Tableau T" ] },
        { "id": "P2", "reperesIdentite": [ "Récapitulatif fictif" ], "facultative": true }
      ],
      "sections": [
        { "id": "S", "page": "P1", "debut": "Zone bâtie", "fin": "Zone non bâtie", "finFacultative": true }
      ],
      "tableaux": [
        {
          "id": "T", "page": "P1", "section": "S", "premiereLigne": "Taux A",
          "colonnes": [
            { "id": "c1", "enTetes": [ "Alpha" ] },
            { "id": "c2", "enTetes": [ "Beta long", "Beta" ] }
          ],
          "marqueurDeBloc": "Adresse", "lignesDeBloc": [ "Base", "Total" ]
        }
      ],
      "postes": [
        {
          "id": "t-c1", "champCible": "tf.fictif.a", "libellePoste": "Taux, colonne un", "page": "P1", "section": "S",
          "synonymes": [ { "libelle": "Taux B", "origine": "ReleveSurAvisReel", "date": "2026-12-08", "reference": "relevé fictif, hors dépôt" } ],
          "regle": { "type": "CelluleDeTableau", "tableau": "T", "parametre": "c1" }
        },
        {
          "id": "t-c2", "champCible": "tf.fictif.b", "libellePoste": "Taux, colonne deux", "page": "P1", "section": "S",
          "synonymes": [ { "libelle": "Taux B", "origine": "ReleveSurAvisReel", "date": "2026-12-08", "reference": "relevé fictif, hors dépôt" } ],
          "regle": { "type": "CelluleDeTableau", "tableau": "T", "parametre": "c2" }
        },
        {
          "id": "frais", "controleSeul": true, "libellePoste": "Frais", "page": "P1",
          "synonymes": [ { "libelle": "Frais fictifs", "origine": "ReleveSurAvisReel", "date": "2026-12-08", "reference": "relevé fictif, hors dépôt" } ],
          "regle": { "type": "MemeLigne", "videAdmis": true }
        },
        {
          "id": "du", "champCible": "tf.fictif.du", "libellePoste": "Montant dû", "page": "P2",
          "synonymes": [ { "libelle": "Récapitulatif fictif", "origine": "ReleveSurAvisReel", "date": "2026-12-08", "reference": "relevé fictif, hors dépôt" } ],
          "regle": { "type": "SousLeLibelle" }
        },
        {
          "id": "titre", "controleSeul": true, "libellePoste": "Titre", "page": "P1",
          "synonymes": [ { "libelle": "Tableau T", "origine": "ReleveSurAvisReel", "date": "2026-12-08", "reference": "relevé fictif, hors dépôt" } ],
          "regle": { "type": "MemeLigne" }
        }
      ],
      "controles": [ { "id": "somme", "total": "t-c1", "termes": [ "t-c2", "frais" ], "videsVautZero": true } ]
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
    public void Un_descripteur_a_tableau_est_lu_en_entier()
    {
        var d = LecteurDescripteur.Lire(Base);

        var t = Assert.Single(d.Tableaux);
        Assert.Equal(("T", "P1", "S", "Taux A"), (t.Id, t.Page, t.Section, t.PremiereLigne));
        Assert.Equal(["c1", "c2"], t.Colonnes.Select(c => c.Id).ToArray());
        Assert.Equal(["Beta long", "Beta"], t.Colonnes[1].EnTetes);
        Assert.Equal("Adresse", t.MarqueurDeBloc);
        Assert.Equal(["Base", "Total"], t.LignesDeBloc);
        Assert.Equal(new RegleAssociation(TypeRegle.CelluleDeTableau, "c1", null, false, null, "T", false), d.Postes[0].Regle);
        Assert.Equal(new RegleAssociation(TypeRegle.MemeLigne, null, null, false, null, null, true), d.Postes[2].Regle);
        Assert.Equal(TypeRegle.SousLeLibelle, d.Postes[3].Regle.Type);
        Assert.Equal(OrigineSynonyme.ReleveSurAvisReel, d.Postes[0].Synonymes[0].Origine);
        Assert.False(d.Pages[0].Facultative);
        Assert.True(d.Pages[1].Facultative);
        Assert.True(d.Sections[0].FinFacultative);
        Assert.True(d.Controles[0].VidesVautZero);
    }

    [Theory]
    [InlineData("\"id\": \"T\", \"page\": \"P1\", \"section\": \"S\", \"premiereLigne\"", "\"id\": \"T\", \"page\": \"P9\", \"section\": \"S\", \"premiereLigne\"")]
    [InlineData("\"id\": \"T\", \"page\": \"P1\", \"section\": \"S\", \"premiereLigne\"", "\"id\": \"T\", \"page\": \"P1\", \"section\": \"S9\", \"premiereLigne\"")]
    [InlineData("\"premiereLigne\": \"Taux A\"", "\"premiereLigne\": \" * \"")]
    [InlineData("{ \"id\": \"c2\", \"enTetes\": [ \"Beta long\", \"Beta\" ] }", "{ \"id\": \"c1\", \"enTetes\": [ \"Beta long\", \"Beta\" ] }")]
    [InlineData("{ \"id\": \"c2\", \"enTetes\": [ \"Beta long\", \"Beta\" ] }", "{ \"id\": \"c2\", \"enTetes\": [ \"Alpha\" ] }")]
    [InlineData("{ \"id\": \"c2\", \"enTetes\": [ \"Beta long\", \"Beta\" ] }", "{ \"id\": \"c2\", \"enTetes\": [] }")]
    [InlineData("\"marqueurDeBloc\": \"Adresse\", \"lignesDeBloc\": [ \"Base\", \"Total\" ]", "\"marqueurDeBloc\": \"Adresse\"")]
    [InlineData("\"marqueurDeBloc\": \"Adresse\", \"lignesDeBloc\": [ \"Base\", \"Total\" ]", "\"lignesDeBloc\": [ \"Base\", \"Total\" ]")]
    public void Un_tableau_incoherent_est_refuse(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Fact]
    public void Un_tableau_est_borne_a_vingt_colonnes()
    {
        var vingtEtUne = string.Concat(Enumerable.Range(0, 19).Select(i => $"{{ \"id\": \"k{i}\", \"enTetes\": [ \"Mot{i}\" ] }}, "));

        // Contrôle positif : la base compte deux colonnes et se lit ; 21 colonnes sont refusées.
        Assert.Equal(2, Assert.Single(LecteurDescripteur.Lire(Base).Tableaux).Colonnes.Count);
        Refus(Modifie("{ \"id\": \"c1\", \"enTetes\": [ \"Alpha\" ] },", vingtEtUne + "{ \"id\": \"c1\", \"enTetes\": [ \"Alpha\" ] },"));
    }

    [Theory]
    [InlineData("\"type\": \"CelluleDeTableau\", \"tableau\": \"T\", \"parametre\": \"c1\"", "\"type\": \"CelluleDeTableau\", \"parametre\": \"c1\"")]
    [InlineData("\"type\": \"CelluleDeTableau\", \"tableau\": \"T\", \"parametre\": \"c1\"", "\"type\": \"CelluleDeTableau\", \"tableau\": \"T9\", \"parametre\": \"c1\"")]
    [InlineData("\"type\": \"CelluleDeTableau\", \"tableau\": \"T\", \"parametre\": \"c1\"", "\"type\": \"CelluleDeTableau\", \"tableau\": \"T\", \"parametre\": \"c9\"")]
    [InlineData("\"type\": \"CelluleDeTableau\", \"tableau\": \"T\", \"parametre\": \"c1\"", "\"type\": \"CelluleDeTableau\", \"tableau\": \"T\"")]
    [InlineData("\"libellePoste\": \"Taux, colonne un\", \"page\": \"P1\", \"section\": \"S\"", "\"libellePoste\": \"Taux, colonne un\", \"page\": \"P1\"")]
    [InlineData("\"libellePoste\": \"Taux, colonne un\", \"page\": \"P1\", \"section\": \"S\"", "\"libellePoste\": \"Taux, colonne un\", \"page\": \"P2\"")]
    public void Un_poste_cellule_se_rattache_a_son_tableau_sa_colonne_sa_page_et_sa_section(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Fact]
    public void Le_champ_tableau_est_reserve_a_la_regle_cellule_de_tableau()
    {
        Refus(Modifie("\"regle\": { \"type\": \"MemeLigne\", \"videAdmis\": true }", "\"regle\": { \"type\": \"MemeLigne\", \"tableau\": \"T\" }"));
    }

    [Fact]
    public void Deux_colonnes_peuvent_partager_le_libelle_d_une_ligne_mais_pas_une_meme_colonne()
    {
        // Contrôle positif : la base partage « Taux B » entre c1 et c2 et se lit. Même colonne : refus.
        Assert.Equal(2, LecteurDescripteur.Lire(Base).Postes.Count(p => p.Synonymes[0].Libelle == "Taux B"));

        Refus(Modifie("\"tableau\": \"T\", \"parametre\": \"c2\"", "\"tableau\": \"T\", \"parametre\": \"c1\""));
    }

    [Fact]
    public void Un_libelle_partage_entre_une_cellule_et_un_poste_d_une_autre_regle_de_la_meme_page_est_refuse()
    {
        Refus(Modifie("\"libelle\": \"Tableau T\", \"origine\"", "\"libelle\": \"Taux B\", \"origine\""));
    }

    [Theory]
    [InlineData("\"regle\": { \"type\": \"MemeLigne\", \"videAdmis\": true }", "\"regle\": { \"type\": \"SousLeLibelle\", \"videAdmis\": true }")]
    [InlineData("\"regle\": { \"type\": \"MemeLigne\", \"videAdmis\": true }", "\"regle\": { \"type\": \"CelluleDeTableau\", \"tableau\": \"T\", \"parametre\": \"c1\", \"videAdmis\": true }")]
    [InlineData("\"regle\": { \"type\": \"SousLeLibelle\" }", "\"regle\": { \"type\": \"SousLeLibelle\", \"parametre\": \"x\" }")]
    public void Vide_admis_est_reserve_a_la_regle_meme_ligne_et_sous_le_libelle_n_a_pas_de_parametre(string ancien, string nouveau)
    {
        Refus(Modifie(ancien, nouveau));
    }

    [Fact]
    public void Une_origine_relevee_sur_un_document_reel_exige_sa_reference()
    {
        Refus(Base.Replace(", \"reference\": \"relevé fictif, hors dépôt\"", string.Empty, StringComparison.Ordinal));
    }

    [Fact]
    public void Un_repere_de_page_peut_etre_le_synonyme_d_un_poste_de_cette_page_mais_d_aucune_autre()
    {
        // Contrôle positif : « Tableau T » (repère de P1) est le synonyme du poste « titre » de P1, « Récapitulatif fictif » (repère de P2) celui du poste « du » de P2 : la base se lit.
        Assert.Equal(5, LecteurDescripteur.Lire(Base).Postes.Count);

        Refus(Modifie("\"libelle\": \"Tableau T\", \"origine\"", "\"libelle\": \"Récapitulatif fictif\", \"origine\""));
    }

    [Fact]
    public void Un_repere_du_descripteur_reste_refuse_comme_synonyme_meme_avec_des_pages()
    {
        var e = Refus(Modifie("\"reperesIdentite\": [],", "\"reperesIdentite\": [ \"Frais fictifs\" ],"));

        Assert.Contains("frais fictifs", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_descripteur_dont_toutes_les_pages_sont_facultatives_n_a_aucun_moyen_d_identifier_le_document()
    {
        Assert.Single(LecteurDescripteur.Lire(Base).Pages, p => !p.Facultative);

        Refus(Modifie("{ \"id\": \"P1\", \"reperesIdentite\": [ \"Avis fictif\", \"Tableau T\" ] }", "{ \"id\": \"P1\", \"reperesIdentite\": [ \"Avis fictif\", \"Tableau T\" ], \"facultative\": true }"));
    }

    [Fact]
    public void Une_verification_du_millesime_ne_peut_pas_se_rattacher_a_une_page_facultative()
    {
        Refus(Modifie("\"libelle\": \"Avis fictif\", \"page\": \"P1\" }", "\"libelle\": \"Avis fictif\", \"page\": \"P2\" }"));
    }

    [Fact]
    public void Une_fin_facultative_exige_un_repere_de_fin()
    {
        Refus(Modifie("\"fin\": \"Zone non bâtie\", \"finFacultative\": true", "\"finFacultative\": true"));
    }

    [Fact]
    public void Une_fin_premiere_est_lue_et_vaut_faux_par_defaut()
    {
        Assert.False(LecteurDescripteur.Lire(Base).Sections[0].FinPremiere);

        var d = LecteurDescripteur.Lire(Modifie("\"finFacultative\": true", "\"finFacultative\": true, \"finPremiere\": true"));

        Assert.True(d.Sections[0].FinPremiere);
    }

    [Fact]
    public void Une_fin_premiere_exige_un_repere_de_fin()
    {
        Refus(Modifie("\"fin\": \"Zone non bâtie\", \"finFacultative\": true", "\"finPremiere\": true"));
    }
}
