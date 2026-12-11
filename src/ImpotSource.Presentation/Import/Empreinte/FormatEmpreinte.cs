using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ImpotSource.Presentation.Import.Empreinte;

/// <summary>
/// Format 6 de l'empreinte anonymisée d'un PDF à couche texte quelconque (D34, D36, D37, D54, D55, J53 étape 3) : en-tête fixe (version, format, légende), puis pour chaque page « === page N === » et une ligne par ligne extraite,
/// « [y=NNN] [x=NNN] segment [x=NNN] segment… » (le texte de chaque segment est anonymisé par <see cref="AnonymiseurEmpreinte"/>). Aucun nom de fichier, aucune métadonnée du PDF,
/// aucune date de génération. À la fin, le bloc « Polices » (D55) : une ligne par police, par alias, sans nom de police non standard ni séquence de glyphes, avec (format 6) le nombre de caractères rejetés et leurs classes (catégorie, bloc). Sortie déterministe, lignes séparées par « \n ».
/// </summary>
internal static class FormatEmpreinte
{
    /// <summary>Plafond du nombre de lignes de l'empreinte (au-delà : mention de troncature).</summary>
    internal const int MaxLignes = 20_000;

    internal static string Produire(ExtractionPositionnee extraction, string version)
    {
        ArgumentNullException.ThrowIfNull(extraction);
        ArgumentNullException.ThrowIfNull(version);
        var sb = new StringBuilder();
        sb.Append("# Empreinte anonymisée ImpotSource ").Append(version).Append(" (format 6)\n");
        sb.Append("# Document : tout PDF à couche texte (déclaration, avis d'impôt, avis de taxe foncière, liasse, bilan de cabinet) ; aucun refus selon le type.\n");
        sb.Append("# Nombres : toute suite de chiffres (séparateurs de milliers compris) est remplacée par {N} ; la virgule décimale reste visible ({N},{N}) ; les codes numériques de la liasse sont masqués comme tout nombre ; seuls les codes de case alphanumériques (par exemple 1AJ) sont conservés tels qu'écrits.\n");
        sb.Append("# Mots : conservés seulement s'ils appartiennent à la liste blanche (codes de case, libellés, mots de structure, mots des avis et des bilans) ; tout autre mot, et tout mélange de lettres et de chiffres, est remplacé par X.\n");
        sb.Append("# {U+XXXX} : espace spéciale rendue visible (par exemple {U+00A0} ou {U+202F}) ; ? : caractère non admis.\n");
        sb.Append("# Segment d'un seul symbole : lettre ou {U+XXXX} (point de code) suivi de {police=Alias} (alias de la police : « police N », ou la famille d'une des 14 polices standard ; voir le bloc « Polices ») ; un chiffre isolé devient {N}, sans position.\n");
        sb.Append("# {x=NNN.N y=NNN.N} : pages 1 et 2 seulement, position exacte (au dixième de point) du glyphe d'un symbole ou d'une lettre isolés (jamais d'un chiffre), et de la lettre de case qui termine une ligne pointillée.\n");
        sb.Append("# [y=NNN] : position verticale de la ligne ; [x=NNN] : position horizontale du segment, en points PDF arrondis.\n");
        sb.Append("# Restent visibles par construction : la situation de famille et les réponses oui/non (invalidité, parent isolé, résidence alternée) ; les lettres isolées conservées (possibles initiales) ; ")
            .Append("la largeur d'un nombre ou d'un texte masqué (déductible des positions [x]) ; tout nom identique à un mot admis (par exemple le nom « Parent »).\n");
        sb.Append("# Bloc « Polices » (fin de l'empreinte) : par police, alias, famille générique, type, présence d'une table ToUnicode, nombre de glyphes distincts non résolus, le nombre de leurs noms (jamais écrits) et la présence de glyphes sans nom ; format 6 : le nombre de caractères rejetés (rendus « ? ») puis leurs classes, catégorie générale Unicode et bloc avec les bornes publiques du bloc, jamais un point de code exact, jamais un compte par caractère ; aucune séquence de glyphes, aucun nom de police non standard.\n");
        sb.Append("# Relisez et retouchez cette empreinte avant de la transmettre : aucune donnée personnelle ne doit rester.\n");
        sb.Append("# Aucun nom de fichier, aucune métadonnée du PDF, aucune date de génération.\n");
        foreach (var page in extraction.Pages)
        {
            sb.Append("=== page ").Append(page.Numero.ToString(CultureInfo.InvariantCulture)).Append(" ===\n");
            foreach (var ligne in page.Lignes)
            {
                sb.Append("[y=").Append(Position(ligne.Y)).Append(']');
                foreach (var segment in ligne.Segments)
                {
                    sb.Append(" [x=").Append(Position(segment.X)).Append("] ").Append(TexteDuSegment(segment));
                    if (page.Numero <= DernierePageAvecGlyphes && PorteUnePosition(segment))
                    {
                        sb.Append(" {x=").Append(Dixieme(segment.XGlyphe!.Value)).Append(" y=").Append(Dixieme(segment.YGlyphe!.Value)).Append('}');
                    }
                }

                sb.Append('\n');
            }
        }

        if (extraction.Tronquee)
        {
            sb.Append("=== tronqué : plafond de ").Append(MaxLignes.ToString(CultureInfo.InvariantCulture)).Append(" lignes atteint ===\n");
        }

        if (extraction.Polices is { } polices)
        {
            EcrireBlocPolices(sb, polices);
        }

        return sb.ToString();
    }

    /// <summary>
    /// Bloc « Polices » (D55) : « === polices === » puis une ligne par police, « alias [; famille …] ; type … ; ToUnicode oui|non ; glyphes non résolus N ; noms : N ; sans nom : oui|non ; rejetés : N [; Cc (bloc U+X–U+Y) : N]… [; autres classes : N] »
    /// (format 6 : classes triées par bloc puis catégorie, bornes du bloc seulement). Aucune séquence de glyphes : ni ordre, ni compte
    /// par glyphe, ni position ; seulement le nombre de glyphes <b>distincts</b> non résolus, le nombre de leurs noms (jamais écrits) et la présence de glyphes sans nom.
    /// </summary>
    private static void EcrireBlocPolices(StringBuilder sb, IReadOnlyList<PoliceUtilisee> polices)
    {
        sb.Append("=== polices ===\n");
        foreach (var p in polices)
        {
            sb.Append(p.Alias);
            if (p.Famille is not null)
            {
                sb.Append(" ; famille ").Append(p.Famille);
            }

            sb.Append(" ; type ").Append(p.Type)
                .Append(" ; ToUnicode ").Append(p.ToUnicode ? "oui" : "non")
                .Append(" ; glyphes non résolus ").Append(p.GlyphesNonResolus.ToString(CultureInfo.InvariantCulture))
                .Append(" ; noms : ").Append(p.Noms.ToString(CultureInfo.InvariantCulture))
                .Append(" ; sans nom : ").Append(p.SansNom ? "oui" : "non")
                .Append(" ; rejetés : ").Append(p.TotalRejetes.ToString(CultureInfo.InvariantCulture));
            foreach (var c in (p.Rejets ?? []).OrderBy(c => c.Debut).ThenBy(c => c.Fin).ThenBy(c => c.Categorie, StringComparer.Ordinal))
            {
                sb.Append(" ; ").Append(c.Categorie).Append(" (").Append(c.Bloc).Append(' ').Append(Borne(c.Debut)).Append('–').Append(Borne(c.Fin)).Append(") : ").Append(c.Nombre.ToString(CultureInfo.InvariantCulture));
            }

            if (p.RejetsHorsClasses > 0)
            {
                sb.Append(" ; autres classes : ").Append(p.RejetsHorsClasses.ToString(CultureInfo.InvariantCulture));
            }

            sb.Append('\n');
        }
    }

    /// <summary>Borne publique d'un bloc Unicode (jamais le point de code d'un caractère lu) : « U+E000 ».</summary>
    private static string Borne(int point) => "U+" + point.ToString("X4", CultureInfo.InvariantCulture);

    /// <summary>
    /// Texte d'un segment (D36, format 2) : un segment d'<b>un seul caractère visible qui n'est pas un chiffre</b> est une lettre (hors police de pictogrammes : règle de D34, jamais le point de code) ou « {U+XXXX} » (ni lettre ni nombre, ou police de pictogrammes), dans les deux cas suivi de
    /// « {police=Nom} » ; tout autre segment suit la règle de D34, sans police.
    /// </summary>
    private static string TexteDuSegment(SegmentPositionne segment)
    {
        var runes = segment.Texte.EnumerateRunes().ToList();
        if (runes.Count != 1 || !EstSymboleVisible(runes[0]))
        {
            return AnonymiseurEmpreinte.Anonymiser(segment.Texte);
        }

        var c = runes[0];
        var texte = Rune.IsLetter(c) && !AnalyseDeclaration.EstPolicePictogrammes(segment.Police)
            ? AnonymiseurEmpreinte.Anonymiser(segment.Texte)
            : "{U+" + c.Value.ToString("X4", CultureInfo.InvariantCulture) + "}";
        return texte + " {police=" + (segment.Alias ?? AliasInconnu) + "}";
    }

    /// <summary>Les positions de glyphe (D37) ne concernent que les pages 1 (état civil) et 2 (cerfa).</summary>
    private const int DernierePageAvecGlyphes = 2;

    /// <summary>Points de conduite qui précèdent une lettre de case (D37).</summary>
    private const string Conduite = ".…·_";

    /// <summary>
    /// D37 : la position du glyphe est écrite pour un segment d'<b>un seul caractère visible qui n'est pas un chiffre</b> (symbole ou lettre) et pour <b>une lettre de case</b> (A-Z) qui termine un segment après des points de
    /// conduite ; jamais pour un mot de libellé ou de saisie de plusieurs caractères.
    /// </summary>
    private static bool PorteUnePosition(SegmentPositionne segment)
    {
        if (segment.XGlyphe is null || segment.YGlyphe is null)
        {
            return false;
        }

        var runes = segment.Texte.EnumerateRunes().ToList();
        if (runes.Count == 1 && EstCaractereVisible(runes[0]) && !Rune.IsNumber(runes[0]))
        {
            return true;
        }

        var texte = segment.Texte.TrimEnd(' ');
        if (texte.Length < 2 || !char.IsAsciiLetterUpper(texte[^1]))
        {
            return false;
        }

        var avant = texte[..^1].TrimEnd(' ');
        return avant.Length > 0 && Conduite.Contains(avant[^1], StringComparison.Ordinal);
    }

    private static bool EstCaractereVisible(Rune c) => !Rune.IsWhiteSpace(c) && !Rune.IsControl(c) && Rune.GetUnicodeCategory(c) is not (UnicodeCategory.Format or UnicodeCategory.Surrogate);

    /// <summary>Au dixième de point, culture invariante, arrondi explicite (demi à l'écart de zéro).</summary>
    private static string Dixieme(double valeur) => Math.Round(valeur, 1, MidpointRounding.AwayFromZero).ToString("0.0", CultureInfo.InvariantCulture);

    private static bool EstSymboleVisible(Rune c) =>
        !Rune.IsNumber(c) && !Rune.IsWhiteSpace(c) && !Rune.IsControl(c) && Rune.GetUnicodeCategory(c) is not (UnicodeCategory.Format or UnicodeCategory.Surrogate);

    /// <summary>Alias d'un segment dont l'extraction n'a pas fourni la police (le nom de la police du PDF n'est jamais écrit).</summary>
    private const string AliasInconnu = "police ?";

    private static string Position(int valeur) => valeur.ToString("D3", CultureInfo.InvariantCulture);
}
