using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ImpotSource.Presentation.Import.Empreinte;

/// <summary>
/// Vocabulaire admis par l'empreinte anonymisée (D34) : seuls les mots de ce vocabulaire sont conservés tels qu'ils sont écrits ; tout autre mot devient « X ». Il réunit
/// (a) les codes de case du référentiel (codes à trois caractères du catalogue de Presentation, qui comprennent ceux que l'analyse de D32 connaît),
/// (b) les mots des libellés du catalogue, (c) la liste fixe des mots de structure et (d) la liste des mots des avis et des bilans (J36, D54). Comparaison sans tenir compte de la casse ni des accents. Calculé une seule fois.
/// </summary>
internal static class VocabulaireEmpreinte
{
    // Liste blanche D34, toute modification = amendement de D34 (version 1 de la liste).
    private static readonly string[] ListeBlancheD34 =
    [
        "Déclarant", "Déclarants", "Déclaration", "Situation", "famille", "Marié", "Mariés", "Pacsé", "Pacsés", "Célibataire", "Divorcé", "Divorcée", "Séparé",
        "Séparés", "Veuf", "Veuve", "Enfant", "Enfants", "Personne", "Personnes", "charge", "charges", "rattaché", "rattachés", "majeur", "majeurs", "mineur", "mineurs", "résidence", "alternée", "invalidité", "titulaire", "carte",
        "né", "née", "nés", "naissance", "date", "état", "civil", "adresse", "numéro", "fiscal", "référence", "avis", "conjoint", "partenaire", "rubrique", "case", "cases", "cadre", "ligne", "montant", "montants", "revenus", "revenu",
        "impôt", "année", "total", "totaux", "oui", "non", "euros", "le", "la", "les", "l", "d", "de", "du", "des", "en", "et", "ou", "à", "au", "aux", "sur", "par", "pour", "avec", "sans", "vous", "votre", "vos",
        // Lettres isolées des cases de la déclaration (D32).
        "M", "O", "D", "C", "V", "F", "G", "H", "I", "J", "N", "R", "T", "L", "P", "W", "S", "B", "Y", "Z",
    ];

    // Mots de libellés admis (Amendement 2 de D34) : liste explicite, relue mot à mot, figée par un test d'instantané. Exclus volontairement : noms de mois (janvier à décembre),
    // mots de voie ou de lieu (rue, avenue, boulevard, chemin, allée, impasse, place, route, quai, cours, square, lotissement, bâtiment, appartement, étage, escalier) et mots de
    // libellés qui sont aussi des noms ou prénoms courants (avance, plan, garde, source, direct, général). Toute modification = amendement de D34.
    private static readonly string[] MotsDeLibelles =
    [
        "abattement", "acomptes", "acquitté", "aide", "aides", "alimentaires", "allocations", "antérieurs", "ascendants", "autres", "avant", "ayant", "barème",
        "capitaux", "collège", "contribuable", "cotisations", "couple", "crédit", "crédits", "CSG", "déductible", "déficit", "déficits", "déjà", "dépenses", "détention",
        "difficulté", "distribués", "dividendes", "domicile", "dons", "dont", "durée", "élevé", "emploi", "enseignement", "épargne", "exclusive", "fixe", "foncier",
        "fonciers", "forfait", "forfaitaire", "frais", "global", "hors", "imposables", "imputable", "intérêt", "intérêts", "isolé", "libératoire", "lycée", "micro",
        "moins", "mutualisation", "nettes", "option", "organismes", "parent", "partir", "pension", "pensions", "percevant", "perçues", "placement", "plafond",
        "plafonds", "plus", "positif", "prélèvement", "prélèvements", "produits", "progressif", "recettes", "reçue", "réductions", "réels", "report", "reportables",
        "résultat", "retenue", "retraite", "retraites", "salaires", "salarié", "scolarité", "seule", "sociaux", "soumis", "supérieur", "syndicales", "titulaires", "un",
        "une", "values", "versée", "versements", "vide",
    ];

    /// <summary>Version de la liste <see cref="MotsAvisEtBilans"/> (J36, D54).</summary>
    internal const int VersionMotsAvisEtBilans = 1;

    // Mots des libellés des avis d'impôt (IR, taxe foncière), des liasses 2033 et des bilans de cabinet (version 1, J36, D54) : liste explicite, relue mot à mot, figée par le test d'instantané
    // VocabulaireFige. Retirés après relecture (règles de l'Amendement 2 de D34) : « somme » (département et rivière) et « hauts » (Hauts-de-France, Hauts-de-Seine). N'y entrent ni nom de mois,
    // ni mot de voie ou de lieu, ni civilité, ni nom de ville. « cadastrale » (féminin de « cadastral », libellé « valeur locative cadastrale ») est ajouté à la liste proposée ; « intérêts » et « antérieurs » sont déjà dans MotsDeLibelles. Toute modification = amendement de D54.
    private static readonly string[] ListeAvisEtBilans =
    [
        "taxe", "taxes", "foncière", "foncières", "propriétés", "bâties", "bâtie", "commune", "intercommunalité", "syndicat", "syndicats", "spéciale", "équipement",
        "ordures", "ménagères", "enlèvement", "incitative", "part", "cotisation", "gestion", "fiscalité", "locale", "dégrèvement", "exonération", "exonérations",
        "additionnelle", "région", "département", "GEMAPI", "TSE", "TEOM", "TFPB", "cadastral", "cadastrale", "valeur", "valeurs", "locative", "base", "bases", "taux", "variation",
        "désignation", "biens", "local", "locaux", "propriétaire", "habitation", "logement", "logements", "majoration", "nombre", "parts", "net", "brut", "brute",
        "nette", "imposable", "imposition", "détail", "calcul", "droits", "simples", "décote", "réduction", "contribution", "contributions", "exceptionnelle",
        "restitution", "restituer", "payer", "reste", "solde", "acompte", "contemporain", "mise", "recouvrement", "échéance", "foyer", "personnalisé", "individualisé",
        "quotient", "familial", "plafonnement", "effets", "prélevé", "prélevée", "versé", "versés", "sommes", "bilan", "simplifié", "actif", "passif", "immobilisations",
        "corporelles", "incorporelles", "financières", "terrains", "constructions", "installations", "générales", "agencements", "aménagements", "divers",
        "amortissements", "amortissement", "dotations", "dotation", "exercice", "exercices", "comptable", "compte", "production", "vendue", "services", "externes",
        "impôts", "assimilés", "exceptionnelles", "bénéfice", "bénéfices", "perte", "pertes", "augmentations", "diminutions", "début", "fin", "origine", "cumul",
        "cumulés", "cumulées", "capital", "propres", "dettes", "emprunts", "créances", "disponibilités", "stocks", "réintégrations", "déductions", "SD", "cerfa",
        "formulaire", "tableau", "cessions", "provisions", "réévaluation", "différés", "loyers", "locations", "location", "meublées", "meublée", "meublé",
        "professionnelles", "professionnel", "entreprise", "nature", "période", "mode", "linéaire", "mobilier", "matériel", "travaux", "composant", "composants",
        "assurance", "assurances", "entretien", "réparations", "honoraires", "comptabilité", "CFE", "copropriété", "sous", "tva", "excédentaires", "déductibles",
        "imputés", "fiscale",
    ];

    /// <summary>Mots des avis et des bilans (version <see cref="VersionMotsAvisEtBilans"/>).</summary>
    internal static IReadOnlyList<string> MotsAvisEtBilans => ListeAvisEtBilans;

    /// <summary>Mots de structure de D34 (version 1), dans l'ordre de la décision.</summary>
    internal static IReadOnlyList<string> MotsDeStructure => ListeBlancheD34;

    /// <summary>Clés (sans accents, minuscules) des codes de case admis, dérivés du catalogue : trois caractères, un chiffre puis deux lettres.</summary>
    internal static IReadOnlySet<string> Codes { get; } = Catalogue.Champs.Select(c => c.Code).Where(EstCodeDeCase).Select(Cle).ToHashSet(StringComparer.Ordinal);

    private static readonly Dictionary<string, string> FormesCanoniques = ConstruireFormes();

    /// <summary>Clés de tous les mots admis : codes de case, mots de libellés retenus et mots de structure.</summary>
    internal static IReadOnlySet<string> Complet { get; } = FormesCanoniques.Keys.ToHashSet(StringComparer.Ordinal);

    // Amendement 3 de D34 : sans accent final, « Marié » et « Mariés » sont le prénom « Marie » : ces mots ne sont admis qu'avec l'accent (casse indifférente).
    private static readonly HashSet<string> AccentExige = new(StringComparer.Ordinal) { "marie", "maries" };

    /// <summary>Vrai si <paramref name="jeton"/> (de clé <paramref name="cle"/>) est un mot admis ; « Marié » et « Mariés » exigent l'accent final (forme décomposée « e » + U+0301 acceptée).</summary>
    internal static bool Admis(string jeton, string cle)
    {
        if (!FormesCanoniques.TryGetValue(cle, out var canonique))
        {
            return false;
        }

        return !AccentExige.Contains(cle) || Recomposer(jeton).ToLowerInvariant() == canonique.ToLowerInvariant();
    }

    /// <summary>Recompose « e » + accent aigu combinant (U+0301) en « é » ; les autres marques sont retirées.</summary>
    private static string Recomposer(string jeton)
    {
        var sb = new StringBuilder(jeton.Length);
        foreach (var rune in jeton.EnumerateRunes())
        {
            if (rune.Value == 0x0301 && sb.Length > 0 && sb[^1] is 'e' or 'E')
            {
                sb[^1] = sb[^1] == 'e' ? (char)0x00E9 : (char)0x00C9;
            }
            else if (!AnonymiseurEmpreinte.EstMarque(rune))
            {
                sb.Append(rune.ToString());
            }
        }

        return sb.ToString();
    }

    /// <summary>Forme canonique (celle du vocabulaire, sans marque combinante) du mot admis de clé <paramref name="cle"/>.</summary>
    internal static string Canonique(string cle) => FormesCanoniques[cle];

    /// <summary>Clé de comparaison : marques combinantes retirées, accents retirés, minuscules (invariant), « Ø » et « ø » comptés pour « 0 » (amendement de D34).</summary>
    internal static string Cle(string mot)
    {
        var sb = new StringBuilder(mot.Length);
        foreach (var rune in mot.EnumerateRunes())
        {
            if (!AnonymiseurEmpreinte.EstMarque(rune))
            {
                sb.Append(rune.ToString());
            }
        }

        // Amendement de D34 : pour la seule comparaison, « Ø » et « ø » valent « 0 » (comme la normalisation de D32).
        return TexteDeclaration.SansAccents(sb.ToString()).ToLowerInvariant().Replace((char)0x00F8, '0').Replace((char)0x00D8, '0');
    }

    private static bool EstCodeDeCase(string code) =>
        code.Length == 3 && char.IsAsciiDigit(code[0]) && char.IsAsciiLetterUpper(code[1]) && char.IsAsciiLetterUpper(code[2]);

    private static Dictionary<string, string> ConstruireFormes()
    {
        var formes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var code in Catalogue.Champs.Select(c => c.Code).Where(EstCodeDeCase))
        {
            formes.TryAdd(Cle(code), code);
        }

        foreach (var mot in ListeBlancheD34.Concat(MotsDeLibelles).Concat(ListeAvisEtBilans))
        {
            formes.TryAdd(Cle(mot), mot);
        }

        return formes;
    }
}
