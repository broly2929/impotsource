using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Avis de taxe foncière <b>fictif</b> « à l'image de l'empreinte anonymisée du 2026-12-09 » (J53, étape 1, D57 : ajout du 2026-12-09), généré en mémoire. Reproduit la <b>mise en page</b> relevée sur le PDF officiel
/// d'un avis réel (positions en points PDF, y vers le haut ; aucun montant, nom ni adresse réels) : page 1 (bloc de lignes écrites avec une police sans table de correspondance dont les glyphes restent non résolus,
/// « à payer » et son montant, ligne « Date … : jj/mm/aaaa », paragraphes du bas dont un taux et un montant pièges) ; page 2 sans <b>aucun intitulé</b> de ligne ni de colonne dans la couche texte (seulement des mots d'en-tête
/// sans rapport), grille de nombres à sept emplacements de colonne dont le quatrième est vide, une adresse, bases, cotisations, comparatif, frais de gestion et « Montant de votre impôt » dans la colonne du total, phrase
/// piège sur la compensation de la taxe d'habitation (montant communal à gauche, dans du texte). Aucun PDF n'est versionné.
/// Les sept emplacements sont, dans l'ordre : commune, syndicat, intercommunalité, taxes spéciales, ordures ménagères, GEMAPI, total (texte vide : emplacement vide).
/// </summary>
internal sealed class AvisTaxeFonciereSansIntituleFictif
{
    internal const string IdDescripteur = "avis-taxe-fonciere-2026";

    /// <summary>Abscisses de début des nombres, par rangée et par emplacement (relevées sur l'empreinte : le pas des colonnes est d'environ 67 points, le total est en dernier).</summary>
    internal static readonly double[] XTaux = [115, 180, 249, 316, 382, 445, 520];

    internal static readonly double[] XBase = [118, 183, 249, 316, 382, 448, 520];

    internal static readonly double[] XCotisation = [118, 188, 254, 316, 384, 453, 520];

    internal static readonly double[] XVariation = [115, 188, 254, 316, 379, 453, 520];

    internal sealed class Bien
    {
        internal string Adresse { get; set; } = "12 rue du Test";

        internal string[] Base { get; set; } = ["1 250", "1 250", "1 250", "", "1 250", "1 250", ""];

        internal string[] Cotisation { get; set; } = ["293", "8", "139", "", "66", "10", "516"];
    }

    internal string Annee { get; set; } = "2026";

    internal string[] Taux2025 { get; set; } = ["22,98", "0,60", "10,95", "", "5,10", "0,75", ""];

    internal string[] Taux2026 { get; set; } = ["23,45", "0,64", "11,10", "", "5,30", "0,80", ""];

    internal List<Bien> Biens { get; } = [new Bien()];

    internal string[] Cotisation2025 { get; set; } = ["287", "7", "137", "", "64", "9", ""];

    internal string[] Cotisation2026 { get; set; } = ["293", "8", "139", "", "66", "10", "516"];

    internal string[] Variation { get; set; } = ["+2,1", "+14,3", "+1,5", "", "+3,1", "+11,1", ""];

    internal string Frais { get; set; } = "36";

    internal string MontantImpot { get; set; } = "552";

    internal string MontantAPayer { get; set; } = "552,00 €";

    /// <summary>Bloc de quatre lignes de la page 1 écrites avec une police sans table de correspondance (glyphes non résolus), à droite de la ligne « (C) : nombre ».</summary>
    internal bool AvecBlocGlyphes { get; set; } = true;

    /// <summary>Un glyphe non résolu sur la ligne de la date de la page 1 (ligne effectivement lue).</summary>
    internal bool GlypheSurLaLigneDeLaDate { get; set; }

    /// <summary>Le montant à payer de la page 1 est écrit avec la police sans table de correspondance (glyphes non résolus sur la ligne du montant, effectivement lue).</summary>
    internal bool MontantAPayerIllisible { get; set; }

    /// <summary>Mot qui précède « à payer » sur la ligne du libellé de la page 1 (sur l'empreinte, un mot lisible masqué par l'anonymisation).</summary>
    internal string MotAvantAPayer { get; set; } = "Somme";

    /// <summary>Un glyphe non résolu sur la ligne du libellé « à payer » de la page 1 (ligne effectivement lue).</summary>
    internal bool GlypheSurLeLibelle { get; set; }

    /// <summary>Un glyphe non résolu sur la page 2 (grille : page entièrement lue).</summary>
    internal bool GlypheSurLaGrille { get; set; }

    /// <summary>Faux : la page 1 n'est pas celle d'un avis (une ligne neutre à la place) ; la page 2 est inchangée.</summary>
    internal bool AvecPageUn { get; set; } = true;

    /// <summary>Abscisses de début des cotisations du bien (remplace <see cref="XCotisation"/>).</summary>
    internal double[]? XCotisationPerso { get; set; }

    /// <summary>Faux : la ligne « Date … : jj/mm/aaaa » de la page 1 est absente (année illisible).</summary>
    internal bool AvecDate { get; set; } = true;

    /// <summary>Abscisses de début des bases (remplace <see cref="XBase"/>), pour placer un nombre près d'une frontière de colonnes.</summary>
    internal double[]? XBasePerso { get; set; }

    /// <summary>Éléments supplémentaires (X, Y, texte, page).</summary>
    internal List<(double X, double Y, string Texte, int Page)> Parasites { get; } = [];

    private static PdfPoliceSansUnicode.Element T(double x, double y, string texte, int page) => new(x, y, texte, false, page);

    private static void Rangee(List<PdfPoliceSansUnicode.Element> p, double y, double[] xs, string[] valeurs)
    {
        for (var i = 0; i < valeurs.Length; i++)
        {
            if (valeurs[i].Length > 0)
            {
                p.Add(T(xs[i], y, valeurs[i], 2));
            }
        }
    }

    internal List<PdfPoliceSansUnicode.Element> Elements()
    {
        var p = new List<PdfPoliceSansUnicode.Element>();
        if (!AvecPageUn)
        {
            p.Add(T(40, 800, "Releve quelconque fictif", 1));
            AjouterPageDeux(p);
            return p;
        }

        p.AddRange(new List<PdfPoliceSansUnicode.Element>
        {
            // Page 1.
            T(503, 804, "AVIS FICTIF LOCAL", 1),
            T(80, 634, "(C) :", 1), T(128, 634, "123456", 1),
            T(446, 540, MotAvantAPayer + " à payer", 1),
            T(235, 312, "- en ligne au prélèvement à l'échéance avant le 30/09/" + Annee + ",", 1),
            T(43, 264, "-  pour le calcul de votre impôt :", 1),
            T(43, 219, "-  pour le montant de votre impôt :", 1),
            T(17, 125, "Les taxes foncières sont dues aux communes et l'État de ce montant", 1),
            T(17, 81, "- les taux d'imposition votés chaque année par les communes.", 1),
            T(17, 70, "Les taux de ces taxes sont les suivants pour 2026 :", 1),
            T(17, 59, "- le taux applicable au syndicat de communes de 0,45 % à 1,60 %", 1),
        });
        p.Add(MontantAPayerIllisible ? new PdfPoliceSansUnicode.Element(442, 518, "552,00", true, 1) : T(442, 518, MontantAPayer, 1));
        if (AvecDate)
        {
            p.Add(T(235, 490, "Date limite de paiement : 15/10/" + Annee, 1));
        }

        if (AvecBlocGlyphes)
        {
            p.Add(new PdfPoliceSansUnicode.Element(286, 646, "0123 4567", true, 1));
            p.Add(new PdfPoliceSansUnicode.Element(286, 634, "89,01 234", true, 1));
            p.Add(new PdfPoliceSansUnicode.Element(286, 628, "5678 90", true, 1));
            p.Add(new PdfPoliceSansUnicode.Element(286, 622, "12,34", true, 1));
        }

        if (GlypheSurLeLibelle)
        {
            p.Add(new PdfPoliceSansUnicode.Element(400, 540, "56", true, 1));
        }

        if (GlypheSurLaLigneDeLaDate)
        {
            p.Add(new PdfPoliceSansUnicode.Element(420, 490, "56", true, 1));
        }

        AjouterPageDeux(p);
        return p;
    }

    private void AjouterPageDeux(List<PdfPoliceSansUnicode.Element> p)
    {
        // Page 2 : aucun intitulé de ligne ni de colonne.
        p.Add(T(13, 788, "Zz", 2)); p.Add(T(54, 788, "Ab/Cd", 2)); p.Add(T(125, 788, "Xx Yy Zz Ww", 2));
        p.Add(T(13, 754, "Zz", 2)); p.Add(T(54, 754, "Ab/Cd", 2)); p.Add(T(125, 754, "Xx Yy Zz", 2));
        Rangee(p, 672, XTaux, Taux2025);
        Rangee(p, 658, XTaux, Taux2026);
        var y = 640.0;
        foreach (var bien in Biens)
        {
            p.Add(T(116, y, bien.Adresse, 2));
            Rangee(p, y - 14, XBasePerso ?? XBase, bien.Base);
            Rangee(p, y - 30, XCotisationPerso ?? XCotisation, bien.Cotisation);
            y -= 48;
        }

        Rangee(p, 546, XCotisation, Cotisation2025);
        Rangee(p, 530, XCotisation, Cotisation2026);
        Rangee(p, 514, XVariation, Variation);
        // Phrase piège (à gauche, dans du texte) : montant communal en ligne 3.
        p.Add(T(15, 280, "Pour assurer la compensation à l'euro près de la taxe d'habitation sur", 2));
        p.Add(T(15, 272, "les résidences principales, cette année, votre commune bénéficie d'un", 2));
        p.Add(T(15, 264, "transfert de taxe foncière de 2 345 €. Pour plus d'information, voir", 2));
        p.Add(T(15, 256, "la notice.", 2));
        if (Frais.Length > 0)
        {
            p.Add(T(524, 275, Frais, 2));
        }

        if (MontantImpot.Length > 0)
        {
            p.Add(T(521, 170, MontantImpot, 2));
        }

        p.Add(T(120, 163, "123 L B", 2));
        if (GlypheSurLaGrille)
        {
            p.Add(new PdfPoliceSansUnicode.Element(300, 400, "78", true, 2));
        }

        p.AddRange(Parasites.Select(x => T(x.X, x.Y, x.Texte, x.Page)));
    }

    internal byte[] Pdf() => PdfPoliceSansUnicode.Type0(NomsDeGlyphes.Absents, 1, [.. Elements()]);

    internal ExtractionMots Extraction() => ExtracteurPdf.ExtraireMotsDiagnostiques(Pdf());
}
