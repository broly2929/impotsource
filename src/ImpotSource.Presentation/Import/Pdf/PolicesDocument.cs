using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ImpotSource.Presentation.Import.Empreinte;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.TrueType;
using UglyToad.PdfPig.Fonts.TrueType.Parser;
using UglyToad.PdfPig.Parser.Parts;
using UglyToad.PdfPig.PdfFonts;
using UglyToad.PdfPig.Tokenization.Scanner;
using UglyToad.PdfPig.Tokens;

namespace ImpotSource.Presentation.Import.Pdf;

/// <summary>
/// Polices d'un document et repli de lecture des glyphes sans correspondance Unicode (J37, D55). PdfPig rend, pour un glyphe dont il ne sait pas traduire le code (police sans ToUnicode, ToUnicode partielle,
/// codage non lu, nom de glyphe inconnu), le <b>code du glyphe</b> comme s'il était un caractère : caractère de contrôle, ou chiffre imprimable faux. <b>Échec fermé</b> : le texte d'une lettre n'est conservé que
/// s'il est l'une des traductions que la police sait produire (image des codes par <c>TryGetUnicode</c>) ; sinon le glyphe est non résolu. Son <b>nom</b> est alors lu (table « post » du TrueType intégré d'une police
/// composite Identity-H dont la CIDToGIDMap est absente ou Identity ; <c>/Differences</c> d'une police simple) et seuls les noms de <see cref="NomsGlyphesStandard"/> sont retenus. <b>Rien n'est deviné</b> :
/// tout autre glyphe (dictionnaire de police introuvable, Type3, police symbolique sans codage hors pictogrammes, codage non lu, nom inconnu) devient U+FFFD, est compté (distinct) et la page est signalée.
/// Les polices de pictogrammes (D36, détection par le nom) gardent le texte de PdfPig. Les polices reçoivent un alias (« police N » ; seules les 14 polices standard gardent leur famille) ; aucune séquence de glyphes
/// n'est conservée, seulement des ensembles de codes distincts et de noms. À créer pour un document ouvert ; pas de partage entre threads.
/// </summary>
internal sealed class PolicesDocument
{
    /// <summary>Plafond du nombre de polices décrites (un PDF réel en compte quelques dizaines) ; au-delà, refus à message fixe.</summary>
    internal const int MaxPolices = 500;

    /// <summary>Taille maximale (octets, décodée) d'un programme de police lu pour ses noms de glyphe.</summary>
    private const int MaxProgramme = 8 * 1024 * 1024;

    private const char NonResolu = '\uFFFD';

    private static readonly HashSet<string> Standard14 = new(StringComparer.Ordinal)
    {
        "Courier", "Courier-Bold", "Courier-Oblique", "Courier-BoldOblique", "Helvetica", "Helvetica-Bold", "Helvetica-Oblique", "Helvetica-BoldOblique",
        "Times-Roman", "Times-Bold", "Times-Italic", "Times-BoldItalic", "Symbol", "ZapfDingbats",
    };

    private static readonly HashSet<string> TypesConnus = new(StringComparer.Ordinal) { "Type0", "TrueType", "Type1", "MMType1", "Type3", "CIDFontType0", "CIDFontType2" };

    private readonly PdfDocument _document;
    private readonly Dictionary<string, InfoPolice> _parCle = new(StringComparer.Ordinal);
    private readonly List<InfoPolice> _ordre = [];
    private readonly SortedSet<int> _pages = [];
    private readonly SortedSet<int> _pagesRejetees = [];
    private int _compteur;

    internal PolicesDocument(PdfDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        _document = document;
    }

    /// <summary>Numéros des pages où au moins un glyphe est resté sans correspondance, croissants.</summary>
    internal IReadOnlyList<int> PagesNonResolues => _pages.ToList();

    /// <summary>
    /// Numéros des pages où au moins un caractère est rejeté (rendu « ? » dans l'empreinte, hors glyphe non résolu U+FFFD), croissants (J53, étape 3) : par exemple des chiffres que la ToUnicode d'une police envoie hors des
    /// catégories admises. Aucun point de code n'est conservé.
    /// </summary>
    internal IReadOnlyList<int> PagesCaracteresRejetes => _pagesRejetees.ToList();

    /// <summary>La lettre avec son texte après repli, et l'alias de sa police. À appeler une fois par lettre.</summary>
    internal LettreLue Lire(Letter lettre, int page)
    {
        ArgumentNullException.ThrowIfNull(lettre);
        var info = Info(lettre);
        var valeur = lettre.Value ?? string.Empty;
        if (valeur.Length == 1 && !info.Pictogrammes && !info.Image[valeur[0]])
        {
            // Le texte de PdfPig n'est aucune des traductions de la police : c'est le code du glyphe.
            var code = valeur[0];
            var nom = info.NomDuGlyphe?.Invoke(code);
            if (!info.SansRepli && NomsGlyphesStandard.TryValeur(nom, out var resolu))
            {
                valeur = resolu;
            }
            else
            {
                valeur = NonResolu.ToString();
                info.NonResolus.Add(code);
                if (nom is null)
                {
                    info.SansNom = true;
                }
                else
                {
                    var debordement = info.NomsDebordement;
                    CompterNom(info.Noms, ref debordement, nom);
                    info.NomsDebordement = debordement;
                }

                _pages.Add(page);
            }
        }

        foreach (var rune in valeur.EnumerateRunes())
        {
            if (info.Rejets.Ajouter(rune))
            {
                _pagesRejetees.Add(page);
            }
        }

        var police = string.IsNullOrWhiteSpace(lettre.FontName) ? null : lettre.FontName;
        return new LettreLue(valeur, lettre.StartBaseLine.X, lettre.EndBaseLine.X, lettre.StartBaseLine.Y, lettre.PointSize, police, info.Alias);
    }

    /// <summary>
    /// Polices utilisées, dans l'ordre de première utilisation ; les polices standard de même famille sont réunies sous un seul alias. Noms : jamais écrits, seulement comptés (distincts), pour ne jamais laisser
    /// une lettre d'un nom dans le bloc.
    /// </summary>
    internal IReadOnlyList<PoliceUtilisee> Polices() =>
        _ordre.GroupBy(i => i.Alias, StringComparer.Ordinal).Select(g =>
        {
            var premiere = g.First();
            var noms = g.SelectMany(i => i.Noms).Distinct(StringComparer.Ordinal).Count() + g.Sum(i => i.NomsDebordement);
            var rejets = new RejetsDePolice();
            foreach (var info in g)
            {
                rejets.Absorber(info.Rejets);
            }

            return new PoliceUtilisee(premiere.Alias, premiere.Famille, premiere.Type, g.Any(i => i.ToUnicode), g.Sum(i => i.NonResolus.Count), noms, g.Any(i => i.SansNom), rejets.Classes(), rejets.HorsClasses);
        }).ToList();

    /// <summary>
    /// Traductions que sait produire une police : une bascule par unité UTF-16 (8 Kio), vraie si un code de 0 à <paramref name="nombreDeCodes"/> − 1 est traduit par ce seul caractère (<see cref="Lire"/> ne teste
    /// que les textes d'un caractère). Un code sans traduction, ou dont la traduction lève une exception, n'est pas mémorisé (échec fermé) ; après <see cref="MaxExceptions"/> exceptions le calcul s'arrête et l'image est vide.
    /// </summary>
    internal const int MaxExceptions = 256;

    internal const int MaxNoms = 4096;

    /// <summary>Mémorise un nom de glyphe distinct ; au-delà de <see cref="MaxNoms"/> entrées, le nom est seulement compté (<paramref name="debordement"/>), sans être stocké.</summary>
    internal static void CompterNom(HashSet<string> noms, ref int debordement, string nom)
    {
        if (noms.Count < MaxNoms)
        {
            noms.Add(nom);
        }
        else if (!noms.Contains(nom))
        {
            debordement++;
        }
    }

    internal static System.Collections.BitArray ImageDesCorrespondances(Func<int, string?> traduire, int nombreDeCodes)
    {
        var image = new System.Collections.BitArray(0x10000);
        var exceptions = 0;
        for (var code = 0; code < nombreDeCodes; code++)
        {
            try
            {
                if (traduire(code) is { Length: 1 } texte)
                {
                    image[texte[0]] = true;
                }
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                // Pas de correspondance pour ce code ; au-delà de MaxExceptions, la police est jugée sans traduction exploitable (image vide : tout est non résolu).
                if (++exceptions > MaxExceptions)
                {
                    return new System.Collections.BitArray(0x10000);
                }
            }
        }

        return image;
    }

    // --- Polices ---------------------------------------------------------------------------------------------------------------------------------

    private sealed class InfoPolice
    {
        internal string Alias { get; set; } = "police ?";

        internal string? Famille { get; set; }

        internal string Type { get; set; } = "inconnu";

        internal bool ToUnicode { get; set; }

        /// <summary>Police de pictogrammes (D36, par le nom) : le texte de PdfPig est conservé.</summary>
        internal bool Pictogrammes { get; set; }

        /// <summary>Les noms de glyphe ne résolvent jamais (Type3 : noms de dessins) : ils servent seulement au bloc.</summary>
        internal bool SansRepli { get; set; }

        /// <summary>Traductions de la police, calculées à la première lettre qui en a besoin.</summary>
        internal System.Collections.BitArray Image => _image ??= CalculImage?.Invoke() ?? new System.Collections.BitArray(0x10000);

        internal Func<System.Collections.BitArray>? CalculImage { get; set; }

        private System.Collections.BitArray? _image;

        internal Func<int, string?>? NomDuGlyphe { get; set; }

        internal HashSet<int> NonResolus { get; } = [];

        internal HashSet<string> Noms { get; } = new(StringComparer.Ordinal);

        internal int NomsDebordement { get; set; }

        internal bool SansNom { get; set; }

        /// <summary>Caractères rejetés de la police, par classe (format 6).</summary>
        internal RejetsDePolice Rejets { get; } = new();
    }

    private InfoPolice Info(Letter lettre)
    {
        var reference = lettre.FontDetails?.FontDictionaryReference;
        var cle = reference is { } r
            ? string.Create(CultureInfo.InvariantCulture, $"r{r.ObjectNumber}.{r.Generation}")
            : "n:" + lettre.FontName;
        if (_parCle.TryGetValue(cle, out var existante))
        {
            return existante;
        }

        if (_ordre.Count >= MaxPolices)
        {
            throw new ImportException(MotifImport.AnalyseImpossible, "Ce PDF utilise un nombre aberrant de polices : il ne peut pas être importé.");
        }

        var info = Decrire(lettre, reference);
        _parCle[cle] = info;
        _ordre.Add(info);
        return info;
    }

    private InfoPolice Decrire(Letter lettre, IndirectReference? reference)
    {
        var info = new InfoPolice { Pictogrammes = AnalyseDeclaration.EstPolicePictogrammes(lettre.FontName) };
        DictionaryToken? dict = null;
        try
        {
            dict = reference is { } r ? Resoudre<DictionaryToken>(_document.Structure.GetObject(r)?.Data) : null;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            dict = null;
        }

        var nomBase = dict is null ? lettre.FontName : Nom(dict, "BaseFont") ?? lettre.FontName;
        if (nomBase is not null && Standard14.Contains(nomBase))
        {
            info.Alias = FamilleStandard(nomBase);
            info.Type = dict is null ? "Type1" : TypeDe(dict);
        }
        else
        {
            info.Alias = "police " + (++_compteur).ToString(CultureInfo.InvariantCulture);
        }

        var composite = dict is null || string.Equals(Nom(dict, "Subtype"), "Type0", StringComparison.Ordinal);
        info.ToUnicode = dict is not null && dict.ContainsKey(NameToken.Create("ToUnicode"));
        var type3 = dict is not null && string.Equals(Nom(dict, "Subtype"), "Type3", StringComparison.Ordinal);
        info.SansRepli = type3;
        var font = lettre.GetFont();
        void Traduire(bool aucune)
        {
            // Échec fermé : police introuvable ou sans traduction exploitable (Type3 sans ToUnicode, police symbolique sans codage ni ToUnicode) : aucune traduction connue.
            if (font is not null && !aucune)
            {
                info.CalculImage = () => ImageDesCorrespondances(c => font.TryGetUnicode(c, out var texte) ? texte : null, composite ? 0x10000 : 0x100);
            }
        }

        if (dict is null)
        {
            Traduire(false);
            return info;
        }

        info.Type = TypeDe(dict);
        DictionaryToken? descripteur;
        if (composite)
        {
            var descendante = DescendanteDe(dict);
            descripteur = descendante is null ? null : Resoudre<DictionaryToken>(Jeton(descendante, "FontDescriptor"));
            if (descendante is not null && Nom(dict, "Encoding") is "Identity-H" or "Identity-V")
            {
                info.NomDuGlyphe = NomsTrueTypeIntegre(descendante, descripteur);
            }

            Traduire(false);
        }
        else
        {
            descripteur = Resoudre<DictionaryToken>(Jeton(dict, "FontDescriptor"));
            info.NomDuGlyphe = NomsDesDifferences(dict);
            var symbolique = descripteur is not null && descripteur.TryGet(NameToken.Create("Flags"), out IToken? drapeaux) && drapeaux is NumericToken n && (n.Int & 4) != 0 && (n.Int & 32) == 0;
            Traduire(!info.ToUnicode && (type3 || (symbolique && !dict.ContainsKey(NameToken.Create("Encoding")))));
        }

        if (info.Alias.StartsWith("police ", StringComparison.Ordinal))
        {
            info.Famille = Famille(descripteur);
        }

        return info;
    }

    private static string FamilleStandard(string nom) =>
        nom.StartsWith("Helvetica", StringComparison.Ordinal) ? "Helvetica"
        : nom.StartsWith("Times", StringComparison.Ordinal) ? "Times"
        : nom.StartsWith("Courier", StringComparison.Ordinal) ? "Courier" : nom;

    private string TypeDe(DictionaryToken dict)
    {
        var sous = Nom(dict, "Subtype");
        if (sous is null || !TypesConnus.Contains(sous))
        {
            return "inconnu";
        }

        if (sous == "Type0" && DescendanteDe(dict) is { } descendante && Nom(descendante, "Subtype") is { } sd && TypesConnus.Contains(sd))
        {
            return "Type0/" + sd;
        }

        return sous;
    }

    private DictionaryToken? DescendanteDe(DictionaryToken type0) =>
        Resoudre<ArrayToken>(Jeton(type0, "DescendantFonts")) is { Length: > 0 } tableau ? Resoudre<DictionaryToken>(tableau[0]) : null;

    /// <summary>Famille générique tirée des drapeaux du descripteur (bits 1 chasse fixe, 2 empattement, 3 symbolique, 6 non symbolique) ; « inconnue » sans descripteur.</summary>
    private static string Famille(DictionaryToken? descripteur)
    {
        if (descripteur is null || !descripteur.TryGet(NameToken.Create("Flags"), out IToken? drapeaux) || drapeaux is not NumericToken nombre)
        {
            return "inconnue";
        }

        var f = nombre.Int;
        if ((f & 1) != 0)
        {
            return "chasse fixe";
        }

        if ((f & 4) != 0 && (f & 32) == 0)
        {
            return "symbole";
        }

        if ((f & 2) != 0)
        {
            return "avec empattement";
        }

        return (f & 32) != 0 ? "sans empattement" : "inconnue";
    }

    /// <summary>Nom du glyphe d'un code de police simple : entrée de <c>/Encoding /Differences</c> ; null si le codage n'en porte pas.</summary>
    private Func<int, string?>? NomsDesDifferences(DictionaryToken dict)
    {
        if (Resoudre<DictionaryToken>(Jeton(dict, "Encoding")) is not { } encodage || Resoudre<ArrayToken>(Jeton(encodage, "Differences")) is not { } differences)
        {
            return null;
        }

        var noms = new Dictionary<int, string>();
        var code = 0;
        foreach (var element in differences.Data)
        {
            switch (Resoudre<IToken>(element))
            {
                case NumericToken n:
                    code = n.Int;
                    break;
                case NameToken nom:
                    noms[code++] = nom.Data;
                    break;
            }
        }

        return c => noms.TryGetValue(c, out var nom) ? nom : null;
    }

    /// <summary>
    /// Nom du glyphe d'une police composite Identity-H : programme TrueType intégré (<c>/FontFile2</c>), table « post » de noms, code = numéro de glyphe (CIDToGIDMap absente ou Identity). Programme absent,
    /// illisible, CIDToGIDMap en flux ou table sans noms : aucun nom.
    /// </summary>
    private Func<int, string?>? NomsTrueTypeIntegre(DictionaryToken descendante, DictionaryToken? descripteur)
    {
        if (descripteur is null || !string.Equals(Nom(descendante, "Subtype"), "CIDFontType2", StringComparison.Ordinal))
        {
            return null;
        }

        var carte = Jeton(descendante, "CIDToGIDMap");
        if (carte is not null && !string.Equals((Resoudre<NameToken>(carte))?.Data, "Identity", StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            if (Resoudre<StreamToken>(Jeton(descripteur, "FontFile2")) is not { } flux)
            {
                return null;
            }

            var decode = flux.Decode(_document.Structure.FilterProvider, _document.Structure.TokenScanner);
            if (decode.Length > MaxProgramme)
            {
                throw new ImportException(MotifImport.AnalyseImpossible, "Ce PDF contient un programme de police aberrant : il ne peut pas être importé.");
            }

            var octets = decode.Span.ToArray();
            var noms = TrueTypeFontParser.Parse(new TrueTypeDataBytes(octets)).TableRegister.PostScriptTable?.GlyphNames;
            return noms is null ? null : c => c >= 0 && c < noms.Count && !string.IsNullOrEmpty(noms[c]) ? noms[c] : null;
        }
        catch (ImportException)
        {
            throw;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return null;
        }
    }

    // --- Jetons ----------------------------------------------------------------------------------------------------------------------------------

    private IPdfTokenScanner Lecteur => _document.Structure.TokenScanner;

    private static IToken? Jeton(DictionaryToken dict, string cle) => dict.TryGet(NameToken.Create(cle), out IToken? jeton) ? jeton : null;

    private static string? Nom(DictionaryToken dict, string cle) => dict.TryGet(NameToken.Create(cle), out IToken? jeton) && jeton is NameToken nom ? nom.Data : null;

    private T? Resoudre<T>(IToken? jeton)
        where T : class, IToken
    {
        if (jeton is null)
        {
            return null;
        }

        try
        {
            return DirectObjectFinder.TryGet<T>(jeton, Lecteur, out var resolu) ? resolu : null;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return null;
        }
    }
}
