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
/// Génère des PDF <b>fictifs</b> de déclaration de revenus (D32, J13) reproduisant la structure de <c>docs/import-declaration-pdf.md</c> à partir du bloc <c>Saisie</c> d'un golden
/// J8 (foyer fictif), sans accents (Helvetica standard). Sortie déterministe : mêmes entrées, mêmes octets. Aucune donnée réelle.
/// </summary>
public static class GenerateurPdf
{
    /// <summary>Foyers J8 versionnés en fixtures : couvrent ensemble tous les codes présents dans les <c>Saisie</c> J8 (couverture vérifiée par un test).</summary>
    public static IReadOnlyList<string> CasDeclaration { get; } =
    [
        "T10", "A09", "A18", "T05", "T06", "T16", "T23", "T07", "T30", "T11", "T17", "T25", "V75c", "T14", "V57c", "V72", "T29", "T27",
    ];

    /// <summary>Cas versionné du millésime précédent (revenus 2024) : même saisie que le foyer 2025 du même nom.</summary>
    public const string CasAnneePrecedente = "T27";

    /// <summary>Cases à cocher : « X » si cochées, « cochez » (formulaire vierge) sinon.</summary>
    private static readonly HashSet<string> Cases = new(StringComparer.Ordinal) { "2OP", "6QR", "7DQ", "7DG" };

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
        ("Salarie a domicile : conditions", ["7DQ", "7DG"]),
        ("Salarie a domicile : ascendants", ["7DL"]),
        ("Garde d'enfant a charge exclusive", ["7GA", "7GB"]),
        ("Garde d'enfant a charge exclusive (suite)", ["7GC"]),
        ("Garde d'enfant en residence alternee", ["7GE", "7GF"]),
        ("Garde d'enfant en residence alternee (suite)", ["7GG"]),
        ("Scolarite des enfants : college", ["7EA", "7EB"]),
        ("Scolarite des enfants : lycee", ["7EC", "7ED"]),
        ("Scolarite des enfants : enseignement superieur", ["7EF", "7EG"]),
        ("Cotisations syndicales", ["7AC", "7AE"]),
        ("Avance de janvier de reductions et credits d'impot", ["8EA"]),
        ("Retenue a la source", ["8HV", "8IV"]),
        ("Acomptes d'impot", ["8HW", "8IW"]),
        ("Acomptes de prelevements sociaux", ["8HX", "8IX"]),
    ];

    /// <summary>Codes à code que le générateur sait imprimer (pour le contrôle de couverture).</summary>
    public static IReadOnlyList<string> CodesImprimables { get; } = Lignes.SelectMany(l => l.Codes).ToList();

    /// <summary>
    /// PDF d'une déclaration fictive du millésime <paramref name="millesime"/> pour la saisie d'un golden J8 (<paramref name="saisie"/> : objet JSON des cases).
    /// <paramref name="lignesSupplementaires"/> : lignes ajoutées en fin de page des revenus (cases inconnues des fixtures d'erreur).
    /// </summary>
    public static byte[] Declaration(string cas, int millesime, JsonElement saisie, IEnumerable<string>? lignesSupplementaires = null) =>
        EcrivainPdf.Texte($"{cas}-{millesime}", $"Declaration fictive revenus {millesime} - {cas}", Pages(millesime, saisie, lignesSupplementaires?.ToList() ?? []));

    /// <summary>Même document chiffré (mot de passe utilisateur inconnu).</summary>
    public static byte[] DeclarationChiffree(string cas, int millesime, JsonElement saisie) =>
        EcrivainPdf.Texte(cas, $"Declaration fictive chiffree - {cas}", Pages(millesime, saisie, []), new ChiffrementRc4(cas));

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

    /// <summary>Toutes les fixtures versionnées, dans l'ordre : déclarations 2025, déclaration 2024, cas d'erreur.</summary>
    /// <param name="dossierGolden">Dossier des golden J8 (<c>simulateur-j8-*.json</c>).</param>
    public static IReadOnlyList<PdfFictif> Fixtures(string dossierGolden)
    {
        var fixtures = new List<PdfFictif>();
        foreach (var cas in CasDeclaration)
        {
            fixtures.Add(new PdfFictif($"declaration-2025-{cas}.pdf", Declaration(cas, 2025, Saisie(dossierGolden, cas))));
        }

        fixtures.Add(new PdfFictif($"declaration-2024-{CasAnneePrecedente}.pdf", Declaration(CasAnneePrecedente, 2024, Saisie(dossierGolden, CasAnneePrecedente))));

        var base1 = Saisie(dossierGolden, "A09");
        fixtures.Add(new PdfFictif("erreur-chiffre.pdf", DeclarationChiffree("erreur-chiffre", 2025, base1)));
        fixtures.Add(new PdfFictif("erreur-sans-texte.pdf", SansTexte("erreur-sans-texte")));
        fixtures.Add(new PdfFictif("erreur-autre-formulaire-2044.pdf", Formulaire2044("erreur-autre-formulaire-2044")));
        fixtures.Add(new PdfFictif("erreur-document-impot.pdf", AvisImpot("erreur-document-impot")));
        fixtures.Add(new PdfFictif("erreur-millesime-2023.pdf", Declaration("erreur-millesime-2023", 2023, base1)));
        fixtures.Add(new PdfFictif("erreur-case-inconnue.pdf", Declaration("erreur-case-inconnue", 2025, base1, ["Autres revenus ..... 1CJ 500 ........ ØIF 12"])));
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

    private static IReadOnlyList<EcrivainPdf.PageTexte> Pages(int millesime, JsonElement saisie, IReadOnlyList<string> supplementaires)
    {
        foreach (var p in saisie.EnumerateObject())
        {
            if (!CodesFoyer.Contains(p.Name, StringComparer.Ordinal) && !CodesImprimables.Contains(p.Name, StringComparer.Ordinal))
            {
                throw new InvalidOperationException("Case de la saisie non imprimable par le générateur : " + p.Name);
            }
        }

        var pages = new List<EcrivainPdf.PageTexte>();
        var annee = millesime.ToString(CultureInfo.InvariantCulture);

        // Page 1 : titre et état civil (années de naissance sous forme de dates complètes ; le jour et le mois n'ont aucune portée).
        var page1 = new List<string> { EcrivainPdf.Mention, $"DECLARATION DES REVENUS {annee}", "IMPOT SUR LE REVENU - Formulaire 2042", "1 ETAT CIVIL" };
        var naissances = new[] { "0DA", "0DB" }.Where(c => saisie.TryGetProperty(c, out _)).Select(c => Date(saisie.GetProperty(c).GetInt32())).ToList();
        if (naissances.Count > 0)
        {
            page1.Add("Date de naissance " + string.Join(" ", naissances));
        }

        pages.Add(new EcrivainPdf.PageTexte(page1));

        // Page 2 : rubriques à lettres (a, b, c, d).
        var situation = saisie.GetProperty("Situation").GetString();
        var page2 = new List<string>
        {
            EcrivainPdf.Mention,
            "A Situation du foyer fiscal",
            Lettre("Celibataire", "C", situation == "C" ? "X" : null),
            Lettre("Marie(e)", "M", situation == "M" ? "X" : null),
            Lettre("Pacse(e)", "O", situation == "O" ? "X" : null),
            Lettre("Divorce(e)", "D", situation == "D" ? "X" : null),
            Lettre("Veuf(ve)", "V", situation == "V" ? "X" : null),
            Lettre("Parent seul ayant eleve un enfant", "L", Coche(saisie, "0AL")),
            Lettre("Invalide - declarant 1", "P", Coche(saisie, "0AP")),
            Lettre("Invalide - declarant 2", "F", Coche(saisie, "0AF")),
            "B Parent isole",
            Lettre("Vous elevez seul(e) vos enfants", "T", Coche(saisie, "0BT")),
            "C Personnes a charge",
            "Enfants a charge (hors residence alternee) ..... F" + Nombre(saisie, "0CF") + " ..... G" + Nombre(saisie, "0CG"),
            "Enfants en residence alternee ..... H" + Nombre(saisie, "0CH") + " ..... I" + Nombre(saisie, "0CI"),
            "D Rattachement",
            "Enfants majeurs rattaches ..... J ..... N",
        };
        pages.Add(new EcrivainPdf.PageTexte(page2));

        // Pages suivantes : revenus, charges, réductions, crédits et prélèvement à la source (les lignes sans valeur ne sont pas imprimées).
        var revenus = new List<string>();
        foreach (var (libelle, codes) in Lignes)
        {
            if (!codes.Any(c => saisie.TryGetProperty(c, out _)))
            {
                continue;
            }

            revenus.Add(libelle + " ..... " + string.Join(" ........ ", codes.Select(c => c + Valeur(saisie, c))));
        }

        revenus.AddRange(supplementaires);
        const int LignesParPage = 50;
        for (var debut = 0; debut < Math.Max(revenus.Count, 1); debut += LignesParPage)
        {
            var page = new List<string> { EcrivainPdf.Mention, "3 REVENUS, CHARGES, REDUCTIONS ET CREDITS D'IMPOT" };
            page.AddRange(revenus.Skip(debut).Take(LignesParPage));
            pages.Add(new EcrivainPdf.PageTexte(page));
        }

        return pages;
    }

    private static string Date(int annee)
    {
        // Jour et mois dérivés de l'année : plausibles et déterministes.
        var jour = 1 + (annee % 28);
        var mois = 1 + (annee % 12);
        return string.Create(CultureInfo.InvariantCulture, $"{jour:D2} {mois:D2} {annee:D4}");
    }

    private static string Lettre(string libelle, string lettre, string? valeur) => libelle + " ............ " + lettre + (valeur is null ? string.Empty : " " + valeur);

    private static string? Coche(JsonElement saisie, string code) => saisie.TryGetProperty(code, out var v) && v.ValueKind == JsonValueKind.True ? "X" : null;

    private static string Nombre(JsonElement saisie, string code) => saisie.TryGetProperty(code, out var v) ? " " + v.GetRawText() : string.Empty;

    /// <summary>Valeur imprimée après un code : montant groupé par trois, « X » (case cochée), « cochez » (case vierge) ou rien.</summary>
    private static string Valeur(JsonElement saisie, string code)
    {
        if (!saisie.TryGetProperty(code, out var v))
        {
            return Cases.Contains(code) ? " cochez" : string.Empty;
        }

        return v.ValueKind switch
        {
            JsonValueKind.True => " X",
            JsonValueKind.Number => " " + Grouper(v.GetRawText()),
            _ => throw new InvalidOperationException("Valeur de saisie non imprimable : " + code),
        };
    }

    /// <summary>Groupes de trois chiffres séparés par une espace ; entiers positifs seulement.</summary>
    internal static string Grouper(string chiffres)
    {
        if (chiffres.Length == 0 || !chiffres.All(char.IsAsciiDigit))
        {
            throw new InvalidOperationException("Montant non entier : " + chiffres);
        }

        var sb = new StringBuilder();
        for (var i = 0; i < chiffres.Length; i++)
        {
            if (i > 0 && (chiffres.Length - i) % 3 == 0)
            {
                sb.Append(' ');
            }

            sb.Append(chiffres[i]);
        }

        return sb.ToString();
    }
}
