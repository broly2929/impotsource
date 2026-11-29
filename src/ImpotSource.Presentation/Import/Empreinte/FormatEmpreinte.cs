using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ImpotSource.Presentation.Import.Empreinte;

/// <summary>
/// Format 3 de l'empreinte anonymisée (D34, D36, D37) : en-tête fixe (version, format, légende), puis pour chaque page « === page N === » et une ligne par ligne extraite,
/// « [y=NNN] [x=NNN] segment [x=NNN] segment… » (le texte de chaque segment est anonymisé par <see cref="AnonymiseurEmpreinte"/>). Aucun nom de fichier, aucune métadonnée du PDF,
/// aucune date de génération. Sortie déterministe, lignes séparées par « \n ».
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
        sb.Append("# Empreinte anonymisée ImpotSource ").Append(version).Append(" (format 3)\n");
        sb.Append("# Chiffres : tous remplacés par 9, sauf dans les codes de case.\n");
        sb.Append("# Mots : conservés seulement s'ils appartiennent à la liste blanche (codes de case, libellés, mots de structure) ; tout autre mot est remplacé par X.\n");
        sb.Append("# {U+XXXX} : espace spéciale rendue visible (par exemple {U+00A0} ou {U+202F}) ; ? : caractère non admis.\n");
        sb.Append("# Segment d'un seul symbole : lettre ou {U+XXXX} (point de code) suivi de {police=Nom} (nom de la police du PDF, sans préfixe de sous-ensemble) ; un chiffre isolé reste 9.\n");
        sb.Append("# {x=NNN.N y=NNN.N} : pages 1 et 2 seulement, position exacte (au dixième de point) du glyphe d'un symbole ou d'une lettre isolés, et de la lettre de case qui termine une ligne pointillée.\n");
        sb.Append("# [y=NNN] : position verticale de la ligne ; [x=NNN] : position horizontale du segment, en points PDF arrondis.\n");
        sb.Append("# Restent visibles par construction : la situation de famille et les réponses oui/non (invalidité, parent isolé, résidence alternée) ; les lettres isolées conservées (possibles initiales) ; ")
            .Append("le nombre de chiffres de chaque montant ; la largeur d'un texte masqué (déductible des positions [x]) ; tout nom identique à un mot admis (par exemple le nom « Parent »).\n");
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

        return sb.ToString();
    }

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
        return texte + " {police=" + PoliceAssainie(segment.Police) + "}";
    }

    /// <summary>Les positions de glyphe (D37) ne concernent que les pages 1 (état civil) et 2 (cerfa).</summary>
    private const int DernierePageAvecGlyphes = 2;

    /// <summary>Points de conduite qui précèdent une lettre de case (D37).</summary>
    private const string Conduite = ".…·_";

    /// <summary>
    /// D37 : la position du glyphe est écrite pour un segment d'<b>un seul caractère visible</b> (symbole, lettre ou chiffre) et pour <b>une lettre de case</b> (A-Z) qui termine un segment après des points de
    /// conduite ; jamais pour un mot de libellé ou de saisie de plusieurs caractères.
    /// </summary>
    private static bool PorteUnePosition(SegmentPositionne segment)
    {
        if (segment.XGlyphe is null || segment.YGlyphe is null)
        {
            return false;
        }

        var runes = segment.Texte.EnumerateRunes().ToList();
        if (runes.Count == 1 && EstCaractereVisible(runes[0]))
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

    private const int LongueurMaxPolice = 40;

    /// <summary>Nom de police sans donnée personnelle : préfixe de sous-ensemble (six majuscules et « + ») retiré, caractères admis A-Z a-z 0-9 « - » « , » « _ » (autres → « ? »), 40 au plus, « ? » si inconnue.</summary>
    internal static string PoliceAssainie(string? police)
    {
        if (string.IsNullOrEmpty(police))
        {
            return "?";
        }

        var nom = police.Length >= 7 && police[6] == '+' && police.Take(6).All(char.IsAsciiLetterUpper) ? police[7..] : police;
        if (nom.Length == 0)
        {
            return "?";
        }

        var sb = new StringBuilder();
        foreach (var c in nom.Take(LongueurMaxPolice))
        {
            sb.Append(char.IsAsciiLetterOrDigit(c) || c is '-' or ',' or '_' ? c : '?');
        }

        return sb.ToString();
    }

    private static string Position(int valeur) => valeur.ToString("D3", CultureInfo.InvariantCulture);
}
