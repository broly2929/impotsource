using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace ImpotSource.OutilPdfFictif;

/// <summary>Un PDF fictif généré : nom de fichier et octets.</summary>
public sealed record PdfFictif(string NomFichier, byte[] Octets);

/// <summary>
/// Génère des PDF <b>fictifs</b> de déclaration de revenus en ligne (D32, D35) reproduisant la structure réelle de <c>docs/import-declaration-pdf.md</c> (section « Structure réelle (D35) ») :
/// pages 1 et 2 du cerfa 2042 avec saisies placées par coordonnées, puis récapitulatif linéaire. Le contenu vient du bloc <c>Saisie</c> d'un golden J8 (foyer fictif) ou d'une saisie
/// écrite dans l'outil. Sortie déterministe : mêmes entrées, mêmes octets. Aucune donnée réelle.
/// </summary>
public static class GenerateurPdf
{
    /// <summary>Foyers J8 rejoués en mémoire par les tests (aller-retour, sans fichier versionné) : couvrent ensemble tous les codes présents dans les <c>Saisie</c> J8 (couverture vérifiée par un test).</summary>
    public static IReadOnlyList<string> CasDeclaration { get; } =
    [
        "T10", "A09", "A18", "T05", "T06", "T16", "T23", "T07", "T30", "T11", "T17", "T25", "V75c", "T14", "V57c", "V72", "T29", "T27",
    ];

    private static readonly string[] CodesFoyer = ["Situation", "0DA", "0DB", "0CF", "0CG", "0CH", "0CI", "0BT", "0AL", "0AP", "0AF"];

    /// <summary>Lignes à code, dans l'ordre du formulaire : libellé et codes (un ou deux par ligne). Tous les codes de revenus, charges, réductions, crédits et PAS gérés.</summary>
    private static readonly (string Libelle, string[] Codes)[] Lignes =
    [
        ("Traitements et salaires", ["1AJ", "1BJ"]),
        ("Frais reels", ["1AK", "1BK"]),
        ("Pensions et retraites", ["1AS", "1BS"]),
        ("Dividendes et autres revenus distribues", ["2DC", "2FU"]),
        ("Produits de placement a revenu fixe", ["2TS", "2TR"]),
        ("Revenus deja soumis aux prelevements sociaux", ["2CG", "2BH"]),
        ("Autres revenus de capitaux", ["2DF", "2CK"]),
        ("Frais et option pour le bareme", ["2CA", "2OP"]),
        ("Plus-values de cession de valeurs mobilieres", ["3VG", "3SG"]),
        ("Moins-values reportables", ["3VH"]),
        ("Micro-foncier", ["4BE"]),
        ("Revenus fonciers reels", ["4BA", "4BB"]),
        ("Deficits fonciers", ["4BC", "4BD"]),
        ("Location meublee tourisme classe - recettes micro-BIC", ["5NG", "5OG", "5PG"]),
        ("Location meublee tourisme non classe - recettes micro-BIC", ["5NH", "5OH", "5PH"]),
        ("Location meublee autres - recettes micro-BIC", ["5NI", "5OI", "5PI"]),
        ("Location meublee tourisme classe - recettes cotisations sociales", ["5NJ", "5OJ", "5PJ"]),
        ("Location meublee tourisme non classe - recettes cotisations sociales", ["5NK", "5OK", "5PK"]),
        ("Location meublee autres - recettes cotisations sociales", ["5NL", "5OL", "5PL"]),
        ("Location meublee regime reel - benefice", ["5NA", "5OA", "5PA"]),
        ("Location meublee regime reel - benefice cotisations sociales", ["5NM", "5OM", "5PM"]),
        ("Location meublee regime reel - deficit", ["5NY", "5OY", "5PY"]),
        ("Location meublee regime reel - deficit cotisations sociales", ["5WE", "5XE", "5YE"]),
        ("Location meublee credit d'impot egal a l'impot francais", ["5EY", "5FY", "5GY"]),
        ("Deficit de location meublee reportable 2015", ["5GA"]),
        ("Deficit de location meublee reportable 2016", ["5GB"]),
        ("Deficit de location meublee reportable 2017", ["5GC"]),
        ("Deficit de location meublee reportable 2018", ["5GD"]),
        ("Deficit de location meublee reportable 2019", ["5GE"]),
        ("Deficit de location meublee reportable 2020", ["5GF"]),
        ("Deficit de location meublee reportable 2021", ["5GG"]),
        ("Deficit de location meublee reportable 2022", ["5GH"]),
        ("Deficit de location meublee reportable 2023", ["5GI"]),
        ("Deficit de location meublee reportable 2024", ["5GJ"]),
        ("Contribution sociale generalisee deductible", ["6DE"]),
        ("Pensions versees a des enfants majeurs", ["6EL", "6EM"]),
        ("Autres pensions alimentaires", ["6GU"]),
        ("Epargne retraite declarant 1", ["6NS", "6PS"]),
        ("Epargne retraite declarant 2", ["6NT", "6PT"]),
        ("Mutualisation des plafonds du couple", ["6QR"]),
        ("Dons aux organismes d'aide aux personnes en difficulte", ["7UD", "7UQ"]),
        ("Dons aux autres organismes", ["7UF"]),
        ("Reports de dons", ["7XS", "7XT"]),
        ("Reports de dons (suite)", ["7XU", "7XW"]),
        ("Reports de dons (fin)", ["7XY"]),
        ("Salarie a domicile", ["7DB", "7DR"]),
        ("Salarié à domicile - conditions", ["7DQ", "7DG"]),
        ("Salarié à domicile - ascendants", ["7DL"]),
        ("Garde d'enfant a charge exclusive", ["7GA", "7GB"]),
        ("Garde d'enfant a charge exclusive (suite)", ["7GC"]),
        ("Garde d'enfant en residence alternee", ["7GE", "7GF"]),
        ("Garde d'enfant en residence alternee (suite)", ["7GG"]),
        ("Enfant X - Collège - X", ["7EA", "7EB"]),
        ("Enfant X - Lycée - X", ["7EC", "7ED"]),
        ("Enfant X - Enseignement supérieur - X", ["7EF", "7EG"]),
        ("Cotisations syndicales", ["7AC", "7AE"]),
        ("Avance de janvier de reductions et credits d'impot", ["8EA"]),
        ("Retenue a la source", ["8HV", "8IV"]),
        ("Acomptes d'impot", ["8HW", "8IW"]),
        ("Acomptes de prelevements sociaux", ["8HX", "8IX"]),
    ];

    /// <summary>Codes à code que le générateur sait imprimer (pour le contrôle de couverture).</summary>
    public static IReadOnlyList<string> CodesImprimables { get; } = Lignes.SelectMany(l => l.Codes).ToList();

    /// <summary>Ligne imprimée de la page 2 du cerfa : lettre, libellé et ordonnée de la ligne de base. La case cochée (« X ») est placée 2 points plus haut, à l'abscisse 147.</summary>
    private sealed record LigneLettre(string Lettre, string Libelle, double Y, string? Code);

    // Libellés courts : la case cochée (« X », abscisse 147) se place dans la marge, à la fin des points de conduite, jamais sur un mot de libellé.
    private static readonly LigneLettre[] CadreA =
    [
        new("M", "Marié(e)s", 778, null), new("C", "Célibataire", 764, null), new("D", "Divorcé(e)s", 750, null), new("V", "Veuf(ve)", 736, null), new("O", "Pacsé(e)s", 722, null),
        new("L", "Parent seul", 700, "0AL"), new("N", "Ancien comb.", 686, null), new("P", "Invalide 1", 672, "0AP"),
        new("F", "Invalide 2", 658, "0AF"), new("W", "Carte inv.", 644, null), new("S", "Carte comb.", 630, null),
        new("G", "Demi-part", 616, null),
    ];

    private static readonly LigneLettre CadreB = new("T", "Parent isolé", 588, "0BT");

    private static readonly LigneLettre[] CadreC =
    [
        new("F", "Enfants", 556, "0CF"), new("G", "Dont invalides", 542, "0CG"),
        new("H", "Alternée", 528, "0CH"), new("I", "Alt. invalides", 514, "0CI"), new("R", "Autres", 500, null),
    ];

    private static readonly string[] SituationsPossibles = ["M", "C", "D", "V", "O"];

    /// <summary>Abscisse de la case cochée (« X ») du cadre A et abscisse du nombre de personnes du cadre C.</summary>
    private const double XCoche = 147;

    private const double XNombre = 557;

    /// <summary>Cadre C (colonne de droite, D38) : abscisse du libellé et de la lettre de case (le nombre de personnes est à <see cref="XNombre"/>).</summary>
    private const double XLibelleCadreC = 330;

    private const double XLettreCadreC = 526;

    /// <summary>
    /// PDF d'une déclaration fictive en ligne du millésime <paramref name="millesime"/> pour une saisie (<paramref name="saisie"/> : objet JSON des cases, golden J8 ou saisie de l'outil) :
    /// pages 1 et 2 du cerfa avec saisies placées par coordonnées, puis récapitulatif linéaire (une ligne par case) qui contient aussi les blocs de détail, l'avance de 60 %, les
    /// réponses « NON » et les <paramref name="codesInconnus"/> (lignes « &lt;code&gt; &lt;libellé&gt; : &lt;valeur&gt; » de codes absents du référentiel). Le flux de contenu est écrit dans un ordre mélangé,
    /// les saisies de la page 2 après les lignes imprimées. <paramref name="situationsCochees"/> : remplace la situation de la saisie (ex. deux situations cochées : cas ambigu).
    /// </summary>
    public static byte[] Declaration(string cas, int millesime, JsonElement saisie, IReadOnlyList<string>? codesInconnus = null, IReadOnlyList<string>? situationsCochees = null,
        MarqueFictive? marque = null, bool cadreCCompact = false, bool fidelePdfReel = false) =>
        EcrivainPdf.TextePositionne($"{cas}-{millesime}", $"Declaration fictive revenus {millesime} - {cas}",
            PagesDeclaration(millesime, saisie, codesInconnus ?? [], situationsCochees, marque ?? MarqueFictive.X, cadreCCompact, fidelePdfReel), policesMarques: marque?.Police is not null,
            policeCerfaTimes: fidelePdfReel);

    /// <summary>
    /// Marque de case fictive du cadre A (D36) : texte (un caractère) et police (nom de ressource de <see cref="EcrivainPdf"/>, <c>null</c> = Helvetica WinAnsi). Les polices de pictogrammes
    /// (ZapfDingbats, Wingdings) et les glyphes nommés (<c>uni2713</c>, <c>filledbox</c>) servent à vérifier ce que PdfPig extrait.
    /// </summary>
    public sealed record MarqueFictive(string Nom, string Texte, string? Police)
    {
        public static MarqueFictive X { get; } = new("x-majuscule", "X", null);

        public static MarqueFictive XMinuscule { get; } = new("x-minuscule", "x", null);

        public static MarqueFictive Coche { get; } = new("coche", "\u2713", EcrivainPdf.PoliceGlyphesNommes);

        public static MarqueFictive Carre { get; } = new("carre", "\u25A0", EcrivainPdf.PoliceGlyphesNommes);

        /// <summary>Code 0x34 de ZapfDingbats : glyphe a20 (✔).</summary>
        public static MarqueFictive Zapf { get; } = new("zapf", "4", EcrivainPdf.PoliceZapf);

        /// <summary>Code 0xFC de Wingdings (✓ de la police), police non incorporée.</summary>
        public static MarqueFictive Wingdings { get; } = new("wingdings", "\u00FC", EcrivainPdf.PoliceWingdings);

        public static IReadOnlyList<MarqueFictive> Toutes { get; } = [X, XMinuscule, Coche, Carre, Zapf, Wingdings];
    }

    /// <summary>Document chiffré (mot de passe utilisateur inconnu) : trois lignes de texte, le contenu n'est de toute façon pas lisible.</summary>
    public static byte[] DeclarationChiffree(string cas) =>
        EcrivainPdf.Texte(cas, $"Declaration fictive chiffree - {cas}", [new EcrivainPdf.PageTexte([EcrivainPdf.Mention, "DECLARATION DES REVENUS 2025", "Formulaire 2042"])], new ChiffrementRc4(cas));

    /// <summary>Document d'une page sans aucun texte (mention tracée).</summary>
    public static byte[] SansTexte(string cas) => EcrivainPdf.SansTexte(cas, "Document fictif sans texte - " + cas);

    /// <summary>Formulaire 2044 fictif (revenus fonciers) : pas la déclaration 2042.</summary>
    public static byte[] Formulaire2044(string cas) =>
        EcrivainPdf.Texte(cas, "Formulaire 2044 fictif - " + cas, [new EcrivainPdf.PageTexte([
            EcrivainPdf.Mention, "DECLARATION DES REVENUS FONCIERS 2025", "Formulaire 2044", "Revenus fonciers ..... 4BA 14 000 ........ 4BB"])]);

    /// <summary>Avis d'impôt fictif : refusé par l'import (renvoi à D7).</summary>
    public static byte[] AvisImpot(string cas) =>
        EcrivainPdf.Texte(cas, "Avis d'impot fictif - " + cas, [new EcrivainPdf.PageTexte([
            EcrivainPdf.Mention, "AVIS D'IMPOT 2025", "Impot sur les revenus de 2024", "Revenu fiscal de reference ..... 52 580"])]);

    /// <summary>Nom de la fixture de l'empreinte anonymisée (D34).</summary>
    public const string NomEmpreinte = "empreinte-foyer-fictif.pdf";

    /// <summary>U+00A0 : espace insécable (séparateur de milliers d'un montant).</summary>
    public const char EspaceInsecable = (char)0x00A0;

    /// <summary>U+202F : espace fine insécable (séparateur de milliers d'un montant).</summary>
    public const char EspaceFineInsecable = (char)0x202F;

    /// <summary>
    /// Données personnelles <b>fictives</b> (noms, prénoms, adresse, numéro fiscal, référence d'avis, dates de naissance, courriel, téléphone) imprimées dans la fixture de l'empreinte :
    /// aucune ne doit se retrouver dans l'empreinte anonymisée (D34). Aucune donnée réelle : noms inventés, domaine <c>.invalid</c>, numéros arbitraires.
    /// </summary>
    public static IReadOnlyList<string> DonneesPersonnellesFictives { get; } =
    [
        "TARTEMPION", "BIDON-FAUXNOM", "Eulalie", "Gaspard", "Lilas", "Imaginaires", "Mimosas", "Villeneuve", "Rien",
        "31999", "3012345678901", "2512345678901", "14 03 1971", "02 11 1968", "eulalie.tartempion@exemple.invalid", "exemple", "invalid", "06 12 34 56 78",
    ];

    /// <summary>Montants imprimés dans la fixture de l'empreinte, avec leurs séparateurs de milliers (U+00A0, U+202F ou espace ordinaire).</summary>
    public static IReadOnlyList<string> MontantsFictifs { get; } =
    [
        "12" + EspaceInsecable + "345", "4" + EspaceFineInsecable + "567", "18 000", "1" + EspaceInsecable + "234" + EspaceFineInsecable + "000", "250", "3" + EspaceInsecable + "210",
    ];

    /// <summary>
    /// PDF fictif servant à tester l'empreinte anonymisée (D34) : état civil fictif, adresse, numéro fiscal, référence, courriel, téléphone, situation, personnes à charge et lignes de la
    /// forme « 1AJ Salaires - Déclarant 1 : 12 345 » avec U+00A0 et U+202F (police à <c>/Differences</c>), sur trois pages. Mention « FOYER FICTIF » sur chaque page.
    /// </summary>
    public static byte[] EmpreinteFoyerFictif(string cas)
    {
        var nbsp = EspaceInsecable;
        var fine = EspaceFineInsecable;
        EcrivainPdf.ElementPositionne E(double x, double y, string texte) => new(x, y, texte);
        var mention = E(40, 810, EcrivainPdf.Mention);
        IReadOnlyList<IReadOnlyList<EcrivainPdf.ElementPositionne>> pages =
        [
            [
                mention,
                E(40, 780, "D\u00C9CLARATION DES REVENUS 2025"),
                E(40, 766, "IMPOT SUR LE REVENU - Formulaire 2042"),
                E(40, 740, "1 ETAT CIVIL"),
                E(40, 726, "D\u00E9clarant 1"), E(200, 726, "TARTEMPION"), E(350, 726, "Eulalie"),
                E(40, 712, "D\u00E9clarant 2"), E(200, 712, "BIDON-FAUXNOM"), E(350, 712, "Gaspard"),
                E(40, 698, "Date de naissance"), E(200, 698, "14 03 1971"), E(350, 698, "02 11 1968"),
                E(40, 684, "Adresse"), E(200, 684, "12 rue des Lilas Imaginaires"),
                E(200, 670, "B\u00E2timent C - R\u00E9sidence Les Mimosas"),
                E(200, 656, "31999 Villeneuve-sur-Rien"),
                E(40, 642, "Num\u00E9ro fiscal"), E(200, 642, "3012345678901"),
                E(40, 628, "R\u00E9f\u00E9rence de l'avis"), E(200, 628, "2512345678901"),
                E(40, 614, "Courriel"), E(200, 614, "eulalie.tartempion@exemple.invalid"),
                E(40, 600, "T\u00E9l\u00E9phone"), E(200, 600, "06 12 34 56 78"),
            ],
            [
                mention,
                E(40, 780, "A Situation du foyer fiscal"),
                E(40, 766, "Mari\u00E9(e) ............ M X"),
                E(40, 752, "Parent seul ayant \u00E9lev\u00E9 un enfant ............ L"),
                E(40, 738, "C Personnes \u00E0 charge"),
                E(40, 724, "Enfants \u00E0 charge (hors r\u00E9sidence altern\u00E9e) ..... F 2 ..... G 1"),
            ],
            [
                mention,
                E(40, 780, "3 REVENUS, CHARGES, REDUCTIONS ET CREDITS D'IMPOT"),
                E(40, 766, "1AJ Salaires - D\u00E9clarant 1 : 12" + nbsp + "345"),
                E(40, 752, "1BJ Salaires - D\u00E9clarant 2 : 4" + fine + "567"),
                E(40, 738, "1AS Pensions et retraites - D\u00E9clarant 1"), E(300, 738, "18 000"),
                E(40, 724, "2DC Dividendes ..... 1" + nbsp + "234" + fine + "000"),
                E(40, 710, "7UF Dons aux autres organismes : 250"),
                E(40, 696, "8HV Retenue \u00E0 la source"), E(300, 696, "3" + nbsp + "210"),
            ],
        ];
        return EcrivainPdf.TextePositionne(cas, "Empreinte fictive - " + cas, pages);
    }

    /// <summary>Saisie du foyer fictif de la fixture principale : situation M, deux enfants, quatre montants du récapitulatif et une case de la série 7.</summary>
    public const string SaisiePrincipale = """{"Situation":"M","0DA":1971,"0DB":1968,"0CF":2,"1AJ":12345,"1BJ":4567,"7EA":1,"8HV":1234,"8IV":567}""";

    /// <summary>Saisie de la variante sans enfant : célibataire, un salaire.</summary>
    public const string SaisieSansEnfant = """{"Situation":"C","0DA":1980,"1AJ":30000}""";

    /// <summary>Saisie du millésime précédent : 7UD (période des dons) change de sens d'un millésime à l'autre.</summary>
    public const string SaisieAnneePrecedente = """{"Situation":"M","0DA":1971,"0CF":2,"1AJ":12345,"7UD":200,"7UF":100}""";

    /// <summary>Saisie de la fixture du cadre C hors ordre (D36) : marié, trois enfants (F = 3), un salaire.</summary>
    public const string SaisieCadreCHorsOrdre = """{"Situation":"M","0DA":1971,"0DB":1968,"0CF":3,"1AJ":12345}""";

    /// <summary>Fixture du cadre C hors ordre (D36) : valeur de F à x = 557, y = 709, écrite dans le flux avant la lettre et le libellé.</summary>
    public const string NomCadreCHorsOrdre = "declaration-2025-cadre-c-hors-ordre.pdf";

    /// <summary>Fixture fidèle au PDF réel (D37) : police du cerfa distincte de celle de la saisie, points de conduite espacés, M et C sur une même ligne, saisie écrite après tout le texte.</summary>
    public const string NomPdfReel = "declaration-2025-pdf-reel.pdf";

    /// <summary>
    /// Saisie de la fixture de location meublée (J15, D42) : célibataire fictif, un salaire et les six cases testées (5NA, 5NM, 5NY, 5WE du déclarant 1 ; 5GH et 5GI, déficits
    /// antérieurs 2022 et 2023). Aucun golden n'est lu : foyer inventé.
    /// </summary>
    public const string SaisieLocationMeublee = """{"Situation":"C","0DA":1975,"1AJ":30000,"5NA":9000,"5NM":2500,"5NY":1200,"5WE":600,"5GH":1500,"5GI":800}""";

    /// <summary>Fixture de la location meublée (J15, D42) : six cases de la série 5 dans le récapitulatif.</summary>
    public const string NomLocationMeublee = "declaration-2025-location-meublee.pdf";

    /// <summary>Codes de la série 5 (non-résidents) absents du référentiel : listés par code seulement.</summary>
    public static IReadOnlyList<string> CodesInconnusPrincipale { get; } = ["5XY"];

    private static JsonElement Json(string texte)
    {
        using var document = JsonDocument.Parse(texte);
        return document.RootElement.Clone();
    }

    /// <summary>Toutes les fixtures versionnées, dans l'ordre : déclarations (D35), cas d'erreur, empreinte (D34).</summary>
    /// <param name="dossierGolden">Dossier des golden J8 (<c>simulateur-j8-*.json</c>) : seulement pour <see cref="Saisie"/> ; les fixtures versionnées n'en dépendent plus.</param>
    public static IReadOnlyList<PdfFictif> Fixtures(string dossierGolden)
    {
        _ = dossierGolden;
        var principale = Json(SaisiePrincipale);
        var fixtures = new List<PdfFictif>
        {
            new("declaration-2025-principale.pdf", Declaration("principale", 2025, principale, CodesInconnusPrincipale)),
            new("declaration-2025-sans-enfant.pdf", Declaration("sans-enfant", 2025, Json(SaisieSansEnfant))),
            new("declaration-2025-situation-ambigue.pdf", Declaration("situation-ambigue", 2025, principale, null, ["M", "D"])),
            new("declaration-2024-principale.pdf", Declaration("principale", 2024, Json(SaisieAnneePrecedente))),
            new("erreur-chiffre.pdf", DeclarationChiffree("erreur-chiffre")),
            new("erreur-sans-texte.pdf", SansTexte("erreur-sans-texte")),
            new("erreur-autre-formulaire-2044.pdf", Formulaire2044("erreur-autre-formulaire-2044")),
            new("erreur-document-impot.pdf", AvisImpot("erreur-document-impot")),
            new("erreur-millesime-2023.pdf", Declaration("erreur-millesime-2023", 2023, principale)),
            new(NomEmpreinte, EmpreinteFoyerFictif("empreinte-foyer-fictif")),
        };

        // Marques de case du cadre A (D36) : une fixture par forme de marque (le « X » majuscule est celui de la fixture principale), zéro marque, deux marques, cadre C hors ordre.
        foreach (var marque in MarqueFictive.Toutes.Where(m => m != MarqueFictive.X))
        {
            fixtures.Add(new($"declaration-2025-marque-{marque.Nom}.pdf", Declaration($"marque-{marque.Nom}", 2025, principale, null, null, marque)));
        }

        fixtures.Add(new("declaration-2025-sans-marque.pdf", Declaration("sans-marque", 2025, principale, null, [])));
        fixtures.Add(new("declaration-2025-deux-marques.pdf", Declaration("deux-marques", 2025, principale, null, ["M", "D"], MarqueFictive.Coche)));
        fixtures.Add(new(NomCadreCHorsOrdre, Declaration("cadre-c-hors-ordre", 2025, Json(SaisieCadreCHorsOrdre), null, null, MarqueFictive.Coche, cadreCCompact: true)));
        fixtures.Add(new(NomPdfReel, Declaration("pdf-reel", 2025, Json(SaisieCadreCHorsOrdre), fidelePdfReel: true)));
        fixtures.Add(new(NomLocationMeublee, Declaration("location-meublee", 2025, Json(SaisieLocationMeublee))));
        return fixtures;
    }

    /// <summary>Bloc <c>Saisie</c> du golden J8 d'un cas (<c>simulateur-j8-&lt;cas&gt;.json</c>) ; le document JSON est conservé en mémoire pour la durée du processus.</summary>
    public static JsonElement Saisie(string dossierGolden, string cas)
    {
        var chemin = Path.Combine(dossierGolden, $"simulateur-j8-{cas}.json");
        using var document = JsonDocument.Parse(File.ReadAllText(chemin, Encoding.UTF8));
        var racine = document.RootElement;
        if (!racine.TryGetProperty("FoyerFictif", out var fictif) || fictif.ValueKind != JsonValueKind.True)
        {
            throw new InvalidOperationException($"{chemin} : golden sans \"FoyerFictif\": true.");
        }

        return racine.GetProperty("Saisie").Clone();
    }

    private static IReadOnlyList<IReadOnlyList<EcrivainPdf.ElementPositionne>> PagesDeclaration(int millesime, JsonElement saisie, IReadOnlyList<string> codesInconnus, IReadOnlyList<string>? situationsCochees,
        MarqueFictive marque, bool cadreCCompact, bool fidelePdfReel)
    {
        foreach (var p in saisie.EnumerateObject())
        {
            if (!CodesFoyer.Contains(p.Name, StringComparer.Ordinal) && !CodesImprimables.Contains(p.Name, StringComparer.Ordinal))
            {
                throw new InvalidOperationException("Case de la saisie non imprimable par le générateur : " + p.Name);
            }
        }

        var annee = millesime.ToString(CultureInfo.InvariantCulture);
        var pages = new List<IReadOnlyList<EcrivainPdf.ElementPositionne>> { fidelePdfReel ? Page1PdfReel(annee, saisie) : Page1(annee, saisie), fidelePdfReel ? Page2PdfReel(saisie) : cadreCCompact ? Page2Compacte(saisie, marque) : Page2(saisie, situationsCochees, marque) };

        // Récapitulatif : une ligne par case, marge gauche commune ; les lignes sans valeur ne sont pas imprimées ; les blocs de détail et les réponses hors case s'y mêlent.
        var recapitulatif = new List<string> { "Récapitulatif de votre déclaration", "Revenus et charges" };
        foreach (var (libelle, codes) in Lignes)
        {
            for (var i = 0; i < codes.Length; i++)
            {
                if (!saisie.TryGetProperty(codes[i], out _))
                {
                    continue;
                }

                var separateur = codes[i] == "7EA" ? "  : " : " : ";
                recapitulatif.Add($"{codes[i]} {libelle}{(codes.Length > 1 ? " - " + Colonne(codes.Length, i) : string.Empty)}{separateur}{ValeurRecapitulatif(saisie, codes[i])}");
                if (codes[i] == "1AJ")
                {
                    // Bloc de détail : jamais une case (double compte).
                    recapitulatif.Add("1AJ) Salaires - Déclarant 1");
                    recapitulatif.Add("12345678901234 - ENTREPRISE FICTIVE : 12345 euros");
                    recapitulatif.Add("Retenue à la source déjà prélevée : 1234 euros");
                    recapitulatif.Add("Total : 12345 euros");
                }
            }
        }

        foreach (var code in codesInconnus)
        {
            recapitulatif.Add($"{code} Revenu de la série 5 - Déclarant 1 : 7777");
        }

        recapitulatif.Add("Réductions et crédits d'impôt");
        recapitulatif.Add("Avance de 60 %");
        recapitulatif.Add("Déclarant 1 : 123");
        recapitulatif.Add("Déclarant 2 : 123");
        recapitulatif.Add("Cadre des revenus de source étrangère : NON");
        recapitulatif.Add("Prélèvement à la source");

        const int LignesParPage = 50;
        for (var debut = 0; debut < recapitulatif.Count; debut += LignesParPage)
        {
            var elements = new List<EcrivainPdf.ElementPositionne> { new(40, 810, EcrivainPdf.Mention) };
            var lignes = recapitulatif.Skip(debut).Take(LignesParPage).ToList();
            for (var i = 0; i < lignes.Count; i++)
            {
                elements.Add(new EcrivainPdf.ElementPositionne(40, 790 - (14 * i), lignes[i]));
            }

            pages.Add(MelangerFlux(elements));
        }

        return pages;
    }

    private static List<EcrivainPdf.ElementPositionne> Page1(string annee, JsonElement saisie)
    {
        EcrivainPdf.ElementPositionne E(double x, double y, string texte) => new(x, y, texte);
        var naissances = new[] { "0DA", "0DB" }.Select(c => saisie.TryGetProperty(c, out var v) ? Date(v.GetInt32()) : string.Empty).ToArray();
        return
        [
            E(40, 810, EcrivainPdf.Mention),
            E(40, 780, $"Déclaration en ligne des revenus {annee}"),
            E(40, 766, "IMPÔT SUR LE REVENU - Formulaire 2042"),
            E(40, 740, "1 ÉTAT CIVIL"),
            E(40, 726, "Déclarant 1"), E(200, 726, "TARTEMPION"), E(350, 726, "Eulalie"),
            E(40, 712, "Déclarant 2"), E(200, 712, "BIDON-FAUXNOM"), E(350, 712, "Gaspard"),
            E(40, 698, "Date de naissance"), E(200, 698, naissances[0]), E(350, 698, naissances[1]),
            E(40, 684, "Adresse"), E(200, 684, "12 rue des Lilas Imaginaires"),
            E(200, 670, "31999 Villeneuve-sur-Rien"),
            E(40, 656, "Numéro fiscal"), E(200, 656, "3012345678901"),
        ];
    }

    /// <summary>
    /// Page 1 fidèle au PDF réel (D39), foyer fictif : intitulés « DÉCLARANT 1 » (x = 90) et « DÉCLARANT 2 » (x = 323) à y = 614, libellé « Date de naissance » (x = 31, y = 564) en police du cerfa
    /// (Times-Roman), puis, <b>après tout le reste</b> et dans le désordre, les trois mots JJ, MM, AAAA de chaque déclarant en Helvetica (police de saisie) à y = 566 : x = 96, 117, 138 et 334, 355, 377.
    /// </summary>
    private static List<EcrivainPdf.ElementPositionne> Page1PdfReel(string annee, JsonElement saisie)
    {
        EcrivainPdf.ElementPositionne T(double x, double y, string texte) => new(x, y, texte, EcrivainPdf.PoliceCerfaTimes);
        var elements = new List<EcrivainPdf.ElementPositionne>
        {
            T(40, 810, EcrivainPdf.Mention), T(40, 780, $"Déclaration en ligne des revenus {annee}"), T(40, 766, "IMPÔT SUR LE REVENU - Formulaire 2042"),
            T(40, 740, "1 ÉTAT CIVIL"), T(90, 614, "DÉCLARANT 1"), T(323, 614, "DÉCLARANT 2"), T(31, 564, "Date de naissance"),
        };
        var saisies = new List<EcrivainPdf.ElementPositionne>();
        double[][] abscisses = [[96, 117, 138], [334, 355, 377]];
        for (var d = 0; d < 2; d++)
        {
            if (saisie.TryGetProperty(d == 0 ? "0DA" : "0DB", out var v))
            {
                var mots = Date(v.GetInt32()).Split(' ');
                for (var i = 0; i < 3; i++)
                {
                    saisies.Add(new EcrivainPdf.ElementPositionne(abscisses[d][i], 566, mots[i]));
                }
            }
        }

        // Saisie écrite après le texte du cerfa, hors d'ordre (déclarant 2 d'abord, mois avant jour).
        return [.. elements, .. saisies.OrderByDescending(e => e.X).ThenBy(e => e.Texte, StringComparer.Ordinal)];
    }

    private static List<EcrivainPdf.ElementPositionne> Page2(JsonElement saisie, IReadOnlyList<string>? situationsCochees, MarqueFictive marque)
    {
        var situation = saisie.GetProperty("Situation").GetString();
        var cochees = situationsCochees ?? [situation!];
        var imprimees = new List<EcrivainPdf.ElementPositionne> { new(40, 810, EcrivainPdf.Mention), new(40, 795, "A Situation du foyer fiscal"), new(40, 602, "B Parent isolé"), new(40, 572, "C Personnes à charge") };
        var saisies = new List<EcrivainPdf.ElementPositionne>();
        foreach (var ligne in CadreA.Append(CadreB))
        {
            imprimees.Add(new EcrivainPdf.ElementPositionne(40, ligne.Y, $"{ligne.Libelle} ........ {ligne.Lettre}"));
            var cochee = SituationsPossibles.Contains(ligne.Lettre) ? cochees.Contains(ligne.Lettre) : ligne.Code is not null && saisie.TryGetProperty(ligne.Code, out var v) && v.ValueKind == JsonValueKind.True;
            if (cochee)
            {
                saisies.Add(new EcrivainPdf.ElementPositionne(XCoche, ligne.Y + 2, marque.Texte, marque.Police));
            }
        }

        var enfantsF = 0;
        foreach (var ligne in CadreC)
        {
            // D38 : le cadre C est dans la colonne de droite ; sa lettre est à l'abscisse XLettreCadreC, à moins de 60 points du nombre (x = 557).
            imprimees.Add(new EcrivainPdf.ElementPositionne(XLibelleCadreC, ligne.Y, $"{ligne.Libelle} ........"));
            imprimees.Add(new EcrivainPdf.ElementPositionne(XLettreCadreC, ligne.Y, ligne.Lettre));
            if (ligne.Code is not null && saisie.TryGetProperty(ligne.Code, out var v))
            {
                saisies.Add(new EcrivainPdf.ElementPositionne(XNombre, ligne.Y + 1, v.GetRawText()));
                if (ligne.Code == "0CF")
                {
                    enfantsF = v.GetInt32();
                }
            }
        }

        // D39 : libellé « Année de naissance » (colonne de droite) sous la ligne de F, puis une année fictive par enfant de F, sous le libellé et au-dessus de la lettre G.
        if (enfantsF > 0)
        {
            imprimees.Add(new EcrivainPdf.ElementPositionne(XLibelleCadreC, 549, "Année de naissance"));
            for (var i = 0; i < enfantsF; i++)
            {
                saisies.Add(new EcrivainPdf.ElementPositionne(XLibelleCadreC + 88 + (30 * i), 545.5, (2012 + (3 * i)).ToString(CultureInfo.InvariantCulture)));
            }
        }

        return [.. MelangerFlux(imprimees), .. saisies];
    }

    /// <summary>
    /// Page 2 compacte (D36), au plus près de la page réelle d'un foyer marié avec trois enfants : cadre A serré, cadre C vers y = 708, saisies (marque et nombre d'enfants, x = 557, y = 709)
    /// écrites dans le flux <b>avant</b> les lettres et les libellés.
    /// </summary>
    private static List<EcrivainPdf.ElementPositionne> Page2Compacte(JsonElement saisie, MarqueFictive marque)
    {
        var situation = saisie.GetProperty("Situation").GetString()!;
        var saisies = new List<EcrivainPdf.ElementPositionne>();
        var imprimees = new List<EcrivainPdf.ElementPositionne> { new(40, 810, EcrivainPdf.Mention), new(40, 795, "A Situation du foyer fiscal") };
        var y = 778.0;
        foreach (var (lettre, libelle) in new[] { ("M", "Marié(e)s"), ("C", "Célibataire"), ("D", "Divorcé(e)s"), ("V", "Veuf(ve)"), ("O", "Pacsé(e)s") })
        {
            imprimees.Add(new EcrivainPdf.ElementPositionne(40, y, $"{libelle} ........ {lettre}"));
            if (lettre == situation)
            {
                saisies.Add(new EcrivainPdf.ElementPositionne(XCoche, y + 2, marque.Texte, marque.Police));
            }

            y -= 8;
        }

        imprimees.Add(new EcrivainPdf.ElementPositionne(40, 730, "C Personnes à charge"));
        imprimees.Add(new EcrivainPdf.ElementPositionne(XLibelleCadreC, 708, "Enfants ........"));
        imprimees.Add(new EcrivainPdf.ElementPositionne(XLettreCadreC, 708, "F"));
        saisies.Add(new EcrivainPdf.ElementPositionne(XNombre, 709, saisie.GetProperty("0CF").GetRawText()));
        return [.. saisies, .. imprimees];
    }

    /// <summary>
    /// Page 2 fidèle au PDF réel (D37), foyer fictif marié avec trois enfants : cerfa en Times-Roman (police dominante) ; « Marié(e)s . . . M » et « Célibataire . . . C » sur la même ligne (y = 777,6), points
    /// de conduite espacés (un mot par point) ; « Personnes à charge » (y = 730) puis « Enfants . . . F » (y = 708,3) ; saisies en Helvetica écrites <b>après</b> tout le texte : « X » (x = 147, y = 780,4)
    /// et le nombre d'enfants (x = 557, y = 709,4).
    /// </summary>
    private static List<EcrivainPdf.ElementPositionne> Page2PdfReel(JsonElement saisie)
    {
        if (saisie.GetProperty("Situation").GetString() != "M")
        {
            throw new InvalidOperationException("La fixture fidèle au PDF réel est un foyer marié.");
        }

        const double YLigne = 777.6;
        const double YEnfants = 708.3;
        EcrivainPdf.ElementPositionne T(double x, double y, string texte) => new(x, y, texte, EcrivainPdf.PoliceCerfaTimes);
        string Points(int n) => string.Join(' ', Enumerable.Repeat(".", n));
        return
        [
            T(40, 810, EcrivainPdf.Mention), T(40, 795, "A Situation du foyer fiscal"),
            T(37, YLigne, "Marié(e)s"), T(75, YLigne, Points(18)), T(157, YLigne, "M"),
            T(177, YLigne, "Célibataire"), T(218, YLigne, Points(16)), T(293, YLigne, "C"),
            T(40, 730, "C Personnes à charge"),
            T(40, YEnfants, "Enfants"), T(74, YEnfants, Points(104)), T(544, YEnfants, "F"),
            // D39 : libellé « Année de naissance » (x = 307, y = 698) et une année fictive par enfant de F (x = 418, 446, 472 ; y = 687), saisies Helvetica écrites avant « X » et le nombre.
            T(307, 698, "Année de naissance"),
            .. AnneesFictives(saisie.GetProperty("0CF").GetInt32()),
            new(XCoche, 780.4, "X"),
            new(XNombre, 709.4, saisie.GetProperty("0CF").GetRawText()),
        ];
    }

    private static IEnumerable<EcrivainPdf.ElementPositionne> AnneesFictives(int enfants)
    {
        double[] abscisses = [418, 446, 472];
        for (var i = 0; i < Math.Min(enfants, abscisses.Length); i++)
        {
            yield return new EcrivainPdf.ElementPositionne(abscisses[i], 687, (2010 + (2 * i)).ToString(CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Ordre de flux non monotone en y, déterministe : éléments d'indice impair puis éléments d'indice pair pris à rebours.</summary>
    private static List<EcrivainPdf.ElementPositionne> MelangerFlux(List<EcrivainPdf.ElementPositionne> elements) =>
        [.. elements.Where((_, i) => i % 2 == 1), .. elements.Where((_, i) => i % 2 == 0).Reverse()];

    /// <summary>Colonne d'une ligne à plusieurs codes : « Déclarant 1 » et « Déclarant 2 » ; une ligne à trois codes (location meublée, J15) ajoute les personnes à charge.</summary>
    private static string Colonne(int nombreDeCodes, int indice) => nombreDeCodes == 3 && indice == 2 ? "Personnes à charge" : $"Déclarant {indice + 1}";

    private static string ValeurRecapitulatif(JsonElement saisie, string code)
    {
        var v = saisie.GetProperty(code);
        return v.ValueKind switch
        {
            JsonValueKind.True => "OUI",
            JsonValueKind.Number => v.GetRawText(),
            _ => throw new InvalidOperationException("Valeur de saisie non imprimable : " + code),
        };
    }

    private static string Date(int annee)
    {
        // Jour et mois dérivés de l'année : plausibles et déterministes.
        var jour = 1 + (annee % 28);
        var mois = 1 + (annee % 12);
        return string.Create(CultureInfo.InvariantCulture, $"{jour:D2} {mois:D2} {annee:D4}");
    }
}
