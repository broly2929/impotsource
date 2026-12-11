using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Document de démonstration des tests du socle de lecture (J36) : un « relevé » fictif (aucun vrai format) décrit par <c>descripteur-demo.json</c>, rendu en PDF fictif en mémoire
/// (<see cref="PdfDeTest.PositionneWinAnsi"/>) ; aucun PDF versionné.
/// </summary>
internal static class DocumentDemo
{
    internal static string Chemin(string nom) => Path.Combine(AppContext.BaseDirectory, "Import", "Lecture", nom);

    internal static DescripteurDocument Descripteur() => LecteurDescripteur.Lire(File.ReadAllText(Chemin("descripteur-demo.json")));

    /// <summary>Éléments (x, y, texte) de la page du relevé de démonstration ; les paramètres permettent de faire varier un montant ou un repère.</summary>
    internal static List<(double X, double Y, string Texte)> Elements(
        string titre = "RELEVÉ DE DÉMONSTRATION IMPOTSOURCE",
        string foyer = "Foyer fictif - document généré pour les tests",
        string annee = "Année des revenus : 2025",
        string salaires = "42 000,00 €",
        string pensions = "12 000",
        string conjoint = "18 500",
        string total = "72 500",
        string libelleSalaires = "Salaires et traitements ........") =>
    [
        (40, 800, titre),
        (40, 786, foyer),
        (40, 772, annee),
        (300, 740, "Exercice N"),
        (400, 740, "Exercice N-1"),
        (40, 700, libelleSalaires),
        (300, 700, salaires),
        (40, 680, "Pensions et retraites"),
        (300, 680, pensions),
        (400, 680, "11 000"),
        (40, 660, "Salaires du conjoint (voir note 3) SC"),
        (300, 660, conjoint),
        (40, 640, "Total général"),
        (300, 640, total),
    ];

    internal static byte[] Pdf(IEnumerable<(double X, double Y, string Texte)> elements) => PdfDeTest.PositionneWinAnsi([[.. elements]]);

    internal static IReadOnlyList<MotPositionne> Mots(IEnumerable<(double X, double Y, string Texte)> elements) => ExtracteurPdf.ExtraireMots(Pdf(elements));

    internal static ResultatLecture Lire(IEnumerable<(double X, double Y, string Texte)> elements, params DescripteurDocument[] descripteurs) =>
        MoteurLecture.Lire(Mots(elements), descripteurs.Length == 0 ? [Descripteur()] : descripteurs);

    internal static ValeurLue Valeur(ResultatLecture resultat, string poste)
    {
        Assert.True(resultat.EstReconnu, "Document attendu reconnu, refus : " + resultat.Motif + " " + resultat.Message);
        return Assert.Single(resultat.Document!.Valeurs, v => v.PosteId == poste);
    }

    /// <summary>Mot synthétique (largeur de 5 points par caractère), pour les cas de géométrie exacte.</summary>
    internal static MotPositionne Mot(double x, double y, string texte, int page = 1) => new(page, texte, x, x + (5 * texte.Length), y);
}
