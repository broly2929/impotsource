using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Pdf;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Avis d'impôt sur le revenu 2026 (revenus 2025) <b>fictif</b> dont la page 2 reproduit la <b>disposition</b> relevée sur l'empreinte anonymisée d'un avis réel lors de la recette Windows de la version 0.51.0 (J55, étape 1 ;
/// empreinte hors dépôt, jamais copiée) : ordre d'émission du flux (d'abord TOUS les intitulés à x = 15, puis les montants, rangés PAR COLONNE : déclarant 1, déclarant 2, intermédiaire, Total), abscisses et ordonnées relevées,
/// points de conduite COLLÉS au libellé dans le même segment, « 10% » collé, signe et nombre dans le MÊME segment (« -      4 500 »), renvois de note surélevés de 3 points émis juste après leur libellé (points de conduite
/// alors séparés), en-têtes de colonne (« Décl. 1 », « Décl. 2 », « Total ») sur la ligne « Détail des revenus », en-têtes « Montant » / « réduction » du tableau des réductions. Pages 1 et 3 : celles du PDF fictif de J54
/// (<see cref="AvisImpotRevenuFictif"/>), pour la reconnaissance du document.
/// <para><b>Foyer fictif</b> (aucun montant réel ; « FoyerFictif » : vrai) : situation M, deux enfants en résidence exclusive (3,00 parts) ; 1AJ 45 000 (forfait de 10 % : 4 500), 1BJ 30 000 et frais réels 1BK 4 000 ; location
/// meublée du déclarant 1 au résultat déficitaire de 1 800 (imposable du foyer 0), déficits antérieurs reportés 2 400, aucun imputé ; un collégien et un lycéen (61 + 153 = 214) ; retenue à la source 3 000, avance de janvier 128.
/// Revenu brut global = revenu imposable = 66 500 ; impôt au barème 3 487 (66 500 / 3 parts, barème des revenus 2025, sans plafonnement ni décote) ; impôt net 3 487 − 214 = 3 273 ; solde 3 273 − 3 000 + 128 = 401.</para>
/// Tous les mots masqués de l'empreinte (absents du vocabulaire de l'anonymiseur : « Décl », « Déduction », « rentes », « source », « Avance », « perçue », etc.) sont remplacés par <see cref="AvisImpotRevenuFictif.Masque"/> :
/// la lecture ne doit dépendre d'aucun (D53, V190). Les plus probables sont paramétrables pour les contre-épreuves (<see cref="MotEnTeteDeclarant"/>, <see cref="MotDeduction"/>, <see cref="DebutAvance"/>, <see cref="MotSource"/>).
/// <see cref="SansEnTetesDeColonnes"/> : la ligne « Détail des revenus » n'a aucun en-tête de colonne.
/// </summary>
internal sealed class AvisImpotRevenuDispositionReelleFictif
{
    private const string Masque = AvisImpotRevenuFictif.Masque;

    /// <summary>Premier mot de la ligne de la déduction (masqué dans l'empreinte, « sans doute « Déduction » »).</summary>
    internal string MotDeduction { get; set; } = Masque;

    /// <summary>
    /// Mot de l'en-tête des colonnes des déclarants (« X. 1 », « X. 2 » sur la ligne « Détail des revenus ») : masqué dans l'empreinte (absent du vocabulaire de l'anonymiseur, comme « Décl »), donc inconnu ; le PDF fictif de
    /// J54 l'a supposé égal à « Décl ». Par défaut : <see cref="AvisImpotRevenuFictif.Masque"/> (un mot masqué n'est jamais deviné, D53, V190).
    /// </summary>
    internal string MotEnTeteDeclarant { get; set; } = Masque;

    /// <summary>Deux premiers mots de la ligne de l'avance (masqués dans l'empreinte, « probablement « Avance perçue » »), suivis de « sur les réductions et crédits d'impôt : ».</summary>
    internal string DebutAvance { get; set; } = Masque + " " + Masque;

    /// <summary>Mot « source » de « Retenue à la source prélevée en … » (masqué dans l'empreinte : mot courant exclu du vocabulaire).</summary>
    internal string MotSource { get; set; } = Masque;

    /// <summary>Mot « rentes » de « Salaires, pensions, rentes nettes » (masqué dans l'empreinte).</summary>
    internal string MotRentes { get; set; } = Masque;

    /// <summary>Vrai : aucun en-tête de colonne (« X. 1 », « X. 2 », « Total ») n'est imprimé sur la ligne « Détail des revenus ».</summary>
    internal bool SansEnTetesDeColonnes { get; set; }

    /// <summary>Vrai (disposition réelle) : les montants sont émis après tous les intitulés, par colonne ; faux : chaque ligne émet ses montants juste après son libellé (contre-épreuve de l'ordre du flux).</summary>
    internal bool MontantsParColonne { get; set; } = true;

    /// <summary>Vrai : foyer d'un seul déclarant, aucune colonne « X. 2 » (ni son en-tête ni ses montants).</summary>
    internal bool SansDeclarant2 { get; set; }

    /// <summary>Vrai : location meublée du déclarant 1 au micro positif (abattement imprimé -2 500, imposable 2 500, soit 5 000 de recettes de la catégorie « autres » à 50 %) au lieu du résultat déficitaire relevé.</summary>
    internal bool LocationMicro { get; set; }

    /// <summary>Lignes retirées du flux (intitulé et montants) : ordonnées Y des lignes de la page 2 à supprimer (contre-épreuve d'un intitulé absent de l'avis).</summary>
    internal HashSet<double> LignesRetirees { get; } = [];

    /// <summary>Montants retirés du flux (abscisse et ordonnée exactes) : contre-épreuve d'un montant absent en face de son intitulé.</summary>
    internal HashSet<(double X, double Y)> MontantsRetires { get; } = [];

    /// <summary>Texte complet de l'en-tête du déclarant 1 (par défaut « mot masqué. 1 ») : contre-épreuves du « 1 » en double ou sans jeton avant lui, d'un jeton d'ancrage numérique.</summary>
    internal string? TexteEntete1 { get; set; }

    /// <summary>Texte complet de l'en-tête du déclarant 2 (par défaut « mot masqué. 2 »).</summary>
    internal string? TexteEntete2 { get; set; }

    /// <summary>Abscisse de l'en-tête du déclarant 2 (relevée : 337) ; contre-épreuve de zones qui se chevauchent.</summary>
    internal double XEntete2 { get; set; } = 337;

    /// <summary>Montants déplacés (abscisse et ordonnée d'origine, nouvelle abscisse) : contre-épreuve des bornes de zone et des chevauchements.</summary>
    internal Dictionary<(double X, double Y), double> MontantsDeplaces { get; } = [];

    /// <summary>Vrai : les montants de la colonne du déclarant 2 sont retirés, son en-tête est conservé (contre-épreuve d'un en-tête du déclarant 2 non repérable sur un avis sans montant dans cette colonne).</summary>
    internal bool SansMontantsDeclarant2 { get; set; }

    /// <summary>Vrai : une seconde ligne « Retenue à la … » sans montant est imprimée (contre-épreuve de l'unicité de la retenue).</summary>
    internal bool RetenueEnDouble { get; set; }

    /// <summary>Faux : la page 2 n'a pas le cadre de la situation (lettre, rangée de valeurs).</summary>
    internal bool AvecSituation { get; set; } = true;

    /// <summary>Points de conduite collés au libellé jusqu'à l'abscisse <paramref name="xFin"/> (Helvetica 9).</summary>
    private static string AvecPoints(string libelle, double xFin = 240)
    {
        var n = (int)Math.Max(2, (xFin - 15 - AvisImpotRevenuFictif.Largeur(libelle)) / AvisImpotRevenuFictif.Largeur("."));
        return libelle + new string('.', n);
    }

    /// <summary>Intitulés de la page 2 (x = 15, renvois surélevés et points séparés juste après leur libellé), dans l'ordre d'émission relevé.</summary>
    internal List<(double X, double Y, string Texte)> Intitules() => [.. TousLesIntitules().Where(i => !LignesRetirees.Contains(i.Y))];

    private List<(double X, double Y, string Texte)> TousLesIntitules() =>
    [
        (15, 598, "Détail des revenus"),
        (15, 587, AvecPoints("Salaires")),
        (15, 576, AvecPoints(MotDeduction + " 10% ou frais réels")),
        (15, 565, AvecPoints("Salaires, pensions, " + MotRentes + " nettes")),
        (15, 554, "Revenus des locations meublées"),
        (15, 543, AvecPoints("non professionnelles " + Masque)),
        (15, 532, "Déficits des locations meublées non"),
        (15, 521, AvecPoints("professionnelles antérieurs " + Masque + " par le foyer", 160)),
        (15, 510, "Revenus des locations meublées"),
        (15, 499, "non professionnelles imposables"),
        (155, 502, "1"),
        (159, 499, new string('.', 30)),
        (15, 488, "Déficits des locations meublées non"),
        (15, 477, AvecPoints("professionnelles antérieurs imputés en 2025", 200)),
        (15, 466, "Revenus des locations meublées non " + Masque + ". imposables du foyer"),
        (15, 444, AvecPoints("Revenu brut global")),
        (15, 422, AvecPoints("Revenu imposable")),
        (15, 400, "Impôt sur les revenus soumis au barème"),
        (189, 403, "2"),
        (15, 378, AvecPoints("Impôt avant réductions d'impôt")),
        (15, 356, "REDUCTIONS D'IMPOT"),
        (122, 359, "3"),
        (15, 334, AvecPoints("Forfait scolarité : Nombre d'enfants")),
        (15, 323, AvecPoints("Montant de la réduction d'impôt")),
        (15, 312, "Total des réductions d'impôt"),
        (147, 315, "4"),
        (154, 312, new string('.', 30)),
        (15, 290, "____"),
        (15, 268, "IMPOT NET"),
        (15, 246, AvecPoints("Total de l'impôt sur le revenu net")),
        (15, 235, "____"),
        (15, 224, "--------"),
        (15, 213, "CALCUL DU SOLDE DE VOTRE IMPOT POUR 2025 :"),
        (15, 191, "IMPOT SUR LE REVENU"),
        (15, 169, "Impôt sur le revenu 2025 dû"),
        (136, 172, "5"),
        (143, 169, ":"),
        (15, 158, "Retenue à la " + MotSource + " prélevée en 2025 par vos " + Masque + " de revenus :"),
        (15, 147, DebutAvance + " sur les réductions et crédits d'impôt :"),
        .. RetenueEnDouble ? new[] { (15d, 136d, "Retenue à la " + Masque + " suite de la ligne précédente") } : Array.Empty<(double, double, string)>(),
        (15, 125, AvecPoints("Solde d'impôt sur les revenus 2025 :")),
        (15, 103, "TOTAL DE VOTRE IMPOSITION NETTE " + Masque + " A PAYER"),
        (15, 81, Masque + " >>>"),
    ];

    /// <summary>Montants et en-têtes de colonne de la page 2, rangés par colonne (ordre d'émission relevé) : déclarant 1, déclarant 2, intermédiaire, Total.</summary>
    internal List<(double X, double Y, string Texte)> Montants() =>
        [.. TousLesMontants().Where(m => !(SansEnTetesDeColonnes && m.Y == 598) && !LignesRetirees.Contains(m.Y) && !MontantsRetires.Contains((m.X, m.Y)))];

    private List<(double X, double Y, string Texte)> TousLesMontants() =>
        [.. MontantsBruts().Where(m => !(SansDeclarant2 && m.X is >= 322 and <= 377) && !(SansMontantsDeclarant2 && m.Y != 598 && m.X is >= 322 and <= 377)).Select(m => LocationMicro ? Micro(m) : m).Select(m => MontantsDeplaces.TryGetValue((m.X, m.Y), out var x) ? (x, m.Y, m.Texte) : m)];

    /// <summary>Location meublée au micro positif : abattement -2 500 sur la première ligne, imposable 2 500 sur la ligne des revenus imposables.</summary>
    private static (double X, double Y, string Texte) Micro((double X, double Y, string Texte) m) =>
        m.X == 263 && m.Y is 543 or 499 ? (m.X, m.Y, m.Y == 543 ? "-       2 500" : "2 500") : m;

    private List<(double X, double Y, string Texte)> MontantsBruts() =>
    [
        // Colonne déclarant 1.
        (255, 598, TexteEntete1 ?? MotEnTeteDeclarant + ". 1"), (258, 587, "45 000"), (260, 576, "-      4 500"), (258, 565, "40 500"), (263, 543, "-       1 800"), (263, 499, "-       1 800"),
        (253, 356, "Montant"), (256, 345, Masque), (268, 334, "1"),

        // Colonne déclarant 2.
        (XEntete2, 598, TexteEntete2 ?? MotEnTeteDeclarant + ". 2"), (340, 587, "30 000"), (342, 576, "-      4 000"), (340, 565, "26 000"), (335, 356, "Montant"), (340, 345, Masque), (350, 334, "1"),

        // Colonne intermédiaire.
        (425, 521, "2 400"), (430, 477, "0"), (415, 356, "Montant"), (413, 345, "réduction"), (428, 323, "214"),

        // Colonne Total.
        (509, 598, "Total"), (503, 565, "66 500"), (516, 466, "0"), (503, 444, "66 500"), (503, 422, "66 500"), (505, 400, "*     3 487"), (506, 378, "3 487"), (513, 312, "-        214"),
        (490, 290, "____"), (506, 246, "3 273"), (490, 235, "____"), (506, 169, "3 273"), (505, 158, "-     3 000"), (508, 147, "+       128"), (508, 125, "401"), (508, 103, "401"),
    ];

    /// <summary>Haut de la page 2 : titre, pagination, déclarants (dates fictives), lettre de situation seule, rangée de valeurs (2 enfants à x = 153, 3,00 parts à x = 497).</summary>
    internal List<(double X, double Y, string Texte)> Haut()
    {
        var p = new List<(double X, double Y, string Texte)> { (379, 806, "Impôt sur les revenus de 2025") };
        if (AvecSituation)
        {
            p.AddRange([
                (58, 790, "1"), (520, 790, "2"), (538, 790, "3"),
                (15, 773, "Déclarant 1 - " + Masque + " de naissance : " + Masque + " " + Masque),
                (15, 762, "Déclarant 2 - " + Masque + " de naissance : " + Masque + " " + Masque),
                (152, 725, "M"),
                (AvisImpotRevenuFictif.XEntierResidenceExclusive, 673, "2"), (AvisImpotRevenuFictif.XParts, 673, "3,00"),
            ]);
        }

        return p;
    }

    internal List<(double X, double Y, string Texte)> PageDeux()
    {
        var p = Haut();
        if (MontantsParColonne)
        {
            p.AddRange(Intitules());
            p.AddRange(Montants());
            return p;
        }

        // Contre-épreuve : même contenu, montants émis juste après le libellé de leur ligne (ordre du PDF fictif de J54).
        var montants = Montants();
        foreach (var intitule in Intitules())
        {
            p.Add(intitule);
            p.AddRange(montants.Where(m => m.Y == intitule.Y));
            montants.RemoveAll(m => m.Y == intitule.Y);
        }

        p.AddRange(montants);
        return p;
    }

    /// <summary>Pages 1 et 3 du PDF fictif de J54 (reconnaissance : titre « Impôt sur les revenus de 2025 », revenu fiscal de référence, plafond d'épargne retraite, récapitulatif).</summary>
    private static AvisImpotRevenuFictif Cadre() => new() { Rfr = "66 500", AvecRecapitulatif = true, ImpotDu = "3 273" };

    internal byte[] Pdf()
    {
        var cadre = Cadre();
        return PdfDeTest.PositionneWinAnsi([.. cadre.PageUn()], [.. PageDeux()], [.. cadre.PageTrois()]);
    }

    internal ExtractionMots Extraction() => ExtracteurPdf.ExtraireMotsDiagnostiques(Pdf());
}
