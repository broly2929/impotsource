using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Premier groupe de chiffres d'un nombre qui déborde à gauche de la zone des valeurs d'un tableau (J40, V198) : seul un groupe de 1 à 3 chiffres (premier groupe d'un nombre à milliers) rejoint les valeurs ;
/// une année de quatre chiffres qui termine un libellé (« Taux 2026 ») reste dans le libellé même collée à un montant. Mots synthétiques ; frontière de la première colonne à 173,75.
/// </summary>
public sealed class GroupeDebordantTableauTests
{
    private const string Json = """
    {
      "id": "groupe-test", "titre": "Tableau fictif", "version": 1, "module": "TaxeFonciere",
      "millesime": { "anneeRevenus": 2025, "anneeLue": 2026, "libelle": "Avis fictif", "page": "P1" },
      "reperesIdentite": [],
      "pages": [ { "id": "P1", "reperesIdentite": [ "Avis fictif" ] } ],
      "sections": [ { "id": "S", "page": "P1", "debut": "Zone" } ],
      "tableaux": [ { "id": "T", "page": "P1", "section": "S", "premiereLigne": "Taux", "colonnes": [ { "id": "a", "enTetes": [ "Alpha" ] }, { "id": "b", "enTetes": [ "Beta" ] } ] } ],
      "postes": [
        { "id": "taux", "controleSeul": true, "libellePoste": "Taux 2026", "page": "P1", "section": "S",
          "synonymes": [ { "libelle": "Taux 2026", "origine": "ConstateSurEmpreinte", "date": "2026-12-09" } ],
          "regle": { "type": "CelluleDeTableau", "tableau": "T", "parametre": "a" } },
        { "id": "terrains", "controleSeul": true, "libellePoste": "Terrains", "page": "P1", "section": "S",
          "synonymes": [ { "libelle": "Terrains", "origine": "ConstateSurEmpreinte", "date": "2026-12-09" } ],
          "regle": { "type": "CelluleDeTableau", "tableau": "T", "parametre": "a" } }
      ]
    }
    """;

    private static MotPositionne M(double x, double xFin, double y, string t) => new(1, t, x, xFin, y);

    private static List<MotPositionne> Base() =>
    [
        M(40, 90, 720, "Avis"), M(94, 124, 720, "fictif"), M(128, 148, 720, "2026"),
        M(40, 70, 700, "Zone"),
        M(190, 215, 690, "Alpha"), M(250, 270, 690, "Beta"),
        M(125, 150, 680, "Taux"),
    ];

    private static ValeurLue Lire(string poste, params MotPositionne[] ligne)
    {
        var r = MoteurLecture.Lire([.. Base(), .. ligne], [LecteurDescripteur.Lire(Json)]);
        Assert.True(r.EstReconnu, r.Message);
        return Assert.Single(r.Document!.Valeurs, v => v.PosteId == poste);
    }

    [Fact]
    public void Une_annee_qui_termine_le_libelle_reste_dans_le_libelle_meme_collee_au_montant()
    {
        // « 2026 » (centre 165 < 173,75) est à 3 points du montant : jamais un groupe du montant.
        var v = Lire("taux", M(125, 150, 670, "Taux"), M(155, 175, 670, "2026"), M(178, 203, 670, "23,45"));

        Assert.Equal(23.45m, v.Valeur);
    }

    [Theory]
    [InlineData("172", "000", 172000)]
    [InlineData("1", "072", 1072000)]
    public void Un_premier_groupe_de_un_a_trois_chiffres_rejoint_les_valeurs(string premier, string suite, int attendu)
    {
        var mots = premier == "1"
            ? new[] { M(125, 155, 670, "Terrains"), M(160, 165, 670, "1"), M(168, 183, 670, "072"), M(186, 201, 670, "000") }
            : [M(100, 150, 670, "Terrains"), M(160, 175, 670, premier), M(178, 213, 670, suite)];

        Assert.Equal(attendu, Lire("terrains", mots).Valeur);
    }
}
