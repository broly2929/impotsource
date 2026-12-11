using System.Globalization;
using System.Text;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>Noms de glyphes portés par le programme de police fictif (table « post » d'un TrueType).</summary>
public enum NomsDeGlyphes
{
    /// <summary>Noms standard : zero à nine, comma, period, space, hyphen.</summary>
    Standard,

    /// <summary>Aucun nom (table « post » de format 3).</summary>
    Absents,

    /// <summary>Noms propres à la police, hors liste standard (« g01 », « g02 »…).</summary>
    Inconnus,

    /// <summary>Noms formés d'une lettre majuscule distincte (« D », « U », « P »…), comme les glyphes des lettres d'un nom.</summary>
    Lettres,
}

/// <summary>
/// PDF fictifs générés en mémoire dont les <b>chiffres sont écrits avec une police sans table de correspondance vers Unicode</b> (J37, D55). Le programme de police (un TrueType minimal : en-têtes,
/// quelques glyphes rectangulaires, table « post » et « cmap ») est <b>généré ici</b> : aucun fichier de police n'est versionné, aucun nom de police réel n'est utilisé. Le libellé reste en police standard
/// (lisible). Montants de la forme « 12 345,67 » ; les caractères admis sont « 0123456789,. - ».
/// </summary>
internal static class PdfPoliceSansUnicode
{
    internal const string Alphabet = "0123456789,. -";

    /// <summary>Alphabet étendu (J40) : l'alphabet, puis l'espace fine insécable U+202F et le signe « % » ; les codes des caractères de <see cref="Alphabet"/> ne changent pas.</summary>
    internal const string AlphabetEtendu = Alphabet + "\u202F%";

    private static string AlphabetDe(bool etendu) => etendu ? AlphabetEtendu : Alphabet;

    private static readonly string[] NomsStandard = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "comma", "period", "space", "hyphen"];

    /// <summary>
    /// Police d'un élément. <see cref="Auto"/> : police des chiffres sans correspondance si <see cref="Element.Chiffres"/>, police standard lisible sinon. <see cref="Fine"/> (J40) : police standard dotée d'une table ToUnicode
    /// qui traduit son unique glyphe (code 1, police composite) en U+202F (espace fine insécable), chaque caractère du texte est écrit avec ce glyphe. <see cref="Type3"/> (J40) : police Type3 sans ToUnicode à un seul glyphe
    /// (code 1), chaque caractère du texte est écrit avec ce glyphe.
    /// </summary>
    internal enum PoliceElement
    {
        Auto,
        Fine,
        Type3,

        /// <summary>
        /// J53 (étape 3) : police Type3 à table ToUnicode qui envoie les chiffres, le trait d'union et les parenthèses vers la <b>zone d'usage privé</b> (chiffres : U+F730 à U+F739 ; « - ( ) + » : U+F02D, U+F028, U+F029, U+F02B ;
        /// la virgule reste U+002C), comme la page 4 d'un bilan de cabinet. Alphabet : <see cref="AlphabetPua"/>, un code d'un octet par caractère.
        /// </summary>
        Type3Pua,
    }

    /// <summary>Caractères de la police <see cref="PoliceElement.Type3Pua"/> : le code du glyphe est la position + 1.</summary>
    internal const string AlphabetPua = "0123456789,-()+";

    /// <summary>Éléments de la police des chiffres sans correspondance recopiés dans la police Type3 à ToUnicode en zone d'usage privé.</summary>
    internal static Element[] EnPua(IEnumerable<Element> elements) => [.. elements.Select(e => e.Chiffres ? e with { Chiffres = false, Police = PoliceElement.Type3Pua } : e)];

    /// <summary>Élément de page : position, texte et police (vrai : police des chiffres sans correspondance ; faux : police standard lisible ; <paramref name="Police"/> : police particulière, J40).</summary>
    internal readonly record struct Element(double X, double Y, string Texte, bool Chiffres, int Page = 1, PoliceElement Police = PoliceElement.Auto);

    /// <summary>Largeur (points) d'un glyphe de la police des chiffres (600/1000, corps 9) et de l'espace fine de la police <see cref="PoliceElement.Fine"/> (278/1000).</summary>
    internal const double LargeurGlyphe = 5.4;

    internal const double LargeurEspaceFine = 2.502;

    /// <summary>
    /// Éléments d'un nombre imprimé à partir de <paramref name="x"/> (J40) : chaque suite de chiffres et de signes est un élément de la police des chiffres sans correspondance ; chaque espace du <paramref name="texte"/> est une
    /// espace fine U+202F, écrite avec la police <see cref="PoliceElement.Fine"/> (à ToUnicode) ou, si <paramref name="separateurDansLaPolice"/>, avec le glyphe U+202F de la police des chiffres (alphabet étendu). Rend aussi l'abscisse de fin.
    /// </summary>
    internal static (List<Element> Elements, double XFin) Nombre(double x, double y, string texte, int page = 1, bool separateurDansLaPolice = false)
    {
        var elements = new List<Element>();
        var courant = x;
        var suite = new StringBuilder();
        var debut = x;

        void Vider()
        {
            if (suite.Length > 0)
            {
                elements.Add(new Element(debut, y, suite.ToString(), true, page));
                suite.Clear();
            }
        }

        foreach (var c in texte)
        {
            if (c == ' ' && !separateurDansLaPolice)
            {
                Vider();
                elements.Add(new Element(courant, y, "\u202F", false, page, PoliceElement.Fine));
                courant += LargeurEspaceFine;
                debut = courant;
                continue;
            }

            if (suite.Length == 0)
            {
                debut = courant;
            }

            suite.Append(c == ' ' ? '\u202F' : c);
            courant += LargeurGlyphe;
        }

        Vider();
        return (elements, courant);
    }

    /// <summary>Variantes d'une police composite (Type0, CIDFontType2 intégrée) pour les tests de l'échec fermé (D55).</summary>
    internal sealed record OptionsType0(
        NomsDeGlyphes Noms = NomsDeGlyphes.Standard,
        int Decalage = 1,
        bool Direct = false,
        string Encoding = "/Identity-H",
        bool EncodingEnFlux = false,
        int CidToGid = 1,
        bool ToUnicodePartiel = false,
        bool ToUnicodeTotal = false,
        bool TtfTronque = false,
        bool TtfGeant = false,
        string Nom = "ABCDEF+PoliceFictive",
        bool Etendu = false,
        string NomEspaceFine = "uni202F",
        string Inconnus = "");

    /// <summary>
    /// Police composite (Type0, Identity-H, CIDFontType2) intégrée, sans table ToUnicode : les codes sont des numéros de glyphe. <paramref name="decalage"/> : numéro de glyphe du « 0 »
    /// (1 : les codes tombent dans les caractères de contrôle ; 52 : le zéro porte le code du « 4 » imprimable, donc le texte extrait ressemble à des chiffres, faux).
    /// </summary>
    internal static byte[] Type0(NomsDeGlyphes noms, int decalage, params Element[] elements) => Type0(new OptionsType0(noms, decalage), elements);

    internal static byte[] Type0(OptionsType0 o, params Element[] elements) =>
        Construire(elements, ContenuType0(o), c => (AlphabetDe(o.Etendu).IndexOf(c, StringComparison.Ordinal) + o.Decalage).ToString("X4", CultureInfo.InvariantCulture), o.Direct ? 4 : null);

    /// <summary>Police simple Type1 non intégrée, sans table ToUnicode, dont le codage ne porte que des noms de glyphe hors liste standard (<c>/Differences</c> « g01 »…).</summary>
    internal static byte[] SimpleDifferencesInconnues(params Element[] elements) =>
        Construire(elements, ContenuSimple(), c => (Alphabet.IndexOf(c, StringComparison.Ordinal) + 1).ToString("X2", CultureInfo.InvariantCulture));

    /// <summary>Police simple TrueType intégrée, symbolique (drapeau 4), sans codage ni ToUnicode, d'un nom qui n'est pas celui d'une police de pictogrammes : PdfPig rend le code comme caractère.</summary>
    internal static byte[] SimpleSymbolique(params Element[] elements) =>
        Construire(
            elements,
            [
                ("<< /Type /Font /Subtype /TrueType /BaseFont /ABCDEF+PoliceFictive /FirstChar 32 /LastChar 57 /Widths [" + string.Join(' ', Enumerable.Repeat("600", 26)) + "] /FontDescriptor 5 0 R >>", null),
                ("<< /Type /FontDescriptor /FontName /ABCDEF+PoliceFictive /Flags 4 /FontBBox [0 0 500 700] /ItalicAngle 0 /Ascent 800 /Descent -200 /CapHeight 700 /StemV 80 /FontFile2 6 0 R >>", null),
                ("<< /Length @LEN >>", Ttf(NomsDeGlyphes.Standard, 1)),
            ],
            c => ((int)c).ToString("X2", CultureInfo.InvariantCulture));

    /// <summary>Police Type3 sans ToUnicode dont le codage nomme les glyphes avec les noms standard (« zero »…).</summary>
    internal static byte[] Type3(params Element[] elements)
    {
        var noms = NomsStandard;
        var police = new List<(string Dict, byte[]? Flux)>
        {
            ("<< /Type /Font /Subtype /Type3 /FontBBox [0 0 500 700] /FontMatrix [0.001 0 0 0.001 0 0] /FirstChar 1 /LastChar " + noms.Length.ToString(CultureInfo.InvariantCulture)
                + " /Widths [" + string.Join(' ', Enumerable.Repeat("600", noms.Length)) + "] /Resources << >> /CharProcs << "
                + string.Concat(noms.Select((n, i) => "/" + n + " " + (5 + i).ToString(CultureInfo.InvariantCulture) + " 0 R "))
                + ">> /Encoding << /Type /Encoding /Differences [1 " + string.Join(' ', noms.Select(n => "/" + n)) + "] >> >>", null),
        };
        police.AddRange(noms.Select(_ => ("<< /Length @LEN >>", (byte[]?)Encoding.Latin1.GetBytes("600 0 0 0 500 700 d1 0 0 500 700 re f"))));
        return Construire(elements, police, c => (Alphabet.IndexOf(c, StringComparison.Ordinal) + 1).ToString("X2", CultureInfo.InvariantCulture));
    }

    /// <summary>PDF d'une page qui montre une lettre dans chacune de <paramref name="nombre"/> polices standard distinctes (objets de police distincts).</summary>
    internal static byte[] PlusieursPolices(int nombre)
    {
        var objets = new List<(string Dict, byte[]? Flux)>
        {
            ("<< /Type /Catalog /Pages 2 0 R >>", null),
            ("<< /Type /Pages /Kids [3 0 R] /Count 1 >>", null),
            ("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << " + string.Concat(Enumerable.Range(0, nombre).Select(i => string.Create(CultureInfo.InvariantCulture, $"/F{i} {5 + i} 0 R "))) + ">> >> /Contents 4 0 R >>", null),
            ("<< /Length @LEN >>", Encoding.Latin1.GetBytes(string.Concat(Enumerable.Range(0, nombre).Select(i => string.Create(CultureInfo.InvariantCulture, $"BT /F{i} 9 Tf {10 + (i % 50) * 10} {800 - (i / 50) * 12} Td (A) Tj ET\n"))))),
        };
        objets.AddRange(Enumerable.Range(0, nombre).Select(_ => ("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>", (byte[]?)null)));
        return Ecrire(objets);
    }

    // --- Objets PDF ------------------------------------------------------------------------------------------------------------------------------

    /// <summary>Objets de police : 4 type0, 5 descendante, 6 descripteur, 7 programme, 8 ToUnicode, 9 codage en flux, 10 CIDToGIDMap en flux.</summary>
    private static List<(string Dict, byte[]? Flux)> ContenuType0(OptionsType0 o)
    {
        var ttf = o.TtfGeant ? Zlib(new byte[9 * 1024 * 1024]) : (o.TtfTronque ? Ttf(o.Noms, o.Decalage)[..120] : Ttf(o.Noms, o.Decalage, o.Etendu, o.NomEspaceFine, o.Inconnus));
        var codage = o.EncodingEnFlux ? "9 0 R" : o.Encoding;
        var cidToGid = o.CidToGid switch { 0 => string.Empty, 1 => "/CIDToGIDMap /Identity ", _ => "/CIDToGIDMap 10 0 R " };
        var toUnicode = o.ToUnicodePartiel || o.ToUnicodeTotal ? "/ToUnicode 8 0 R " : string.Empty;
        // ToUnicode partielle : seules la virgule et l'espace sont couvertes (codes de glyphe), jamais les chiffres.
        var bf = string.Concat(new[] { ',', ' ' }.Select(c => "<" + (Alphabet.IndexOf(c, StringComparison.Ordinal) + o.Decalage).ToString("X4", CultureInfo.InvariantCulture) + "> <" + ((int)c).ToString("X4", CultureInfo.InvariantCulture) + ">\n"));
        var cmapToUnicode = "/CIDInit /ProcSet findresource begin 12 dict begin begincmap /CMapName /Adobe-Identity-UCS def /CMapType 2 def 1 begincodespacerange <0000> <FFFF> endcodespacerange " + (o.ToUnicodeTotal ? "1 beginbfrange <0000> <FFFF> <0000> endbfrange " : "2 beginbfchar\n" + bf + "endbfchar ") + "endcmap CMapName currentdict /CMap defineresource pop end end";
        var cmapCodage = "/CIDInit /ProcSet findresource begin 12 dict begin begincmap /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> def /CMapName /Adobe-Identity-H def /CMapType 1 def 1 begincodespacerange <0000> <FFFF> endcodespacerange 1 begincidrange <0000> <FFFF> 0 endcidrange endcmap CMapName currentdict /CMap defineresource pop end end";
        var carte = new byte[2 * 200];
        for (var i = 0; i < 200; i++)
        {
            carte[(2 * i) + 1] = (byte)i;
        }

        return
        [
            ("<< /Type /Font /Subtype /Type0 /BaseFont /" + o.Nom + " /Encoding " + codage + " /DescendantFonts [5 0 R] " + toUnicode + ">>", null),
            ("<< /Type /Font /Subtype /CIDFontType2 /BaseFont /" + o.Nom + " /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /FontDescriptor 6 0 R " + cidToGid + "/DW 600 >>", null),
            ("<< /Type /FontDescriptor /FontName /" + o.Nom + " /Flags 4 /FontBBox [0 0 500 700] /ItalicAngle 0 /Ascent 800 /Descent -200 /CapHeight 700 /StemV 80 /FontFile2 7 0 R >>", null),
            ("<< /Length @LEN" + (o.TtfGeant ? " /Filter /FlateDecode" : string.Empty) + " >>", ttf),
            ("<< /Length @LEN >>", Encoding.Latin1.GetBytes(cmapToUnicode)),
            ("<< /Type /CMap /CMapName /Adobe-Identity-H /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /Length @LEN >>", Encoding.Latin1.GetBytes(cmapCodage)),
            ("<< /Length @LEN >>", carte),
        ];
    }

    private static byte[] Zlib(byte[] donnees)
    {
        using var sortie = new MemoryStream();
        using (var z = new System.IO.Compression.ZLibStream(sortie, System.IO.Compression.CompressionLevel.Optimal, true))
        {
            z.Write(donnees);
        }

        return sortie.ToArray();
    }

    private static List<(string Dict, byte[]? Flux)> ContenuSimple()
    {
        var differences = string.Join(' ', Enumerable.Range(1, Alphabet.Length).Select(i => "/g" + i.ToString("D2", CultureInfo.InvariantCulture)));
        var largeurs = string.Join(' ', Enumerable.Repeat("600", Alphabet.Length));
        return
        [
            ("<< /Type /Font /Subtype /Type1 /BaseFont /PoliceFictive /FirstChar 1 /LastChar " + Alphabet.Length.ToString(CultureInfo.InvariantCulture) + " /Widths [" + largeurs + "] /Encoding << /Type /Encoding /Differences [1 " + differences + "] >> >>", null),
        ];
    }

    /// <summary>Objets : 1 catalogue, 2 pages, 3 Helvetica (F1), 4 et suivants : police des chiffres (F2) ; puis pour chaque page un objet page et un flux de contenu. <paramref name="directe"/> : la police F2 est écrite en ligne dans les ressources (aucune référence).</summary>
    private static byte[] Construire(Element[] elements, List<(string Dict, byte[]? Flux)> police, Func<char, string> code, int? directe = null)
    {
        // J40 : polices supplémentaires, ajoutées seulement si un élément les demande (les PDF existants sont inchangés) ; objets placés après ceux de la police des chiffres.
        var supplementaires = new List<(string Dict, byte[]? Flux)>();
        var avecFine = elements.Any(e => e.Police == PoliceElement.Fine);
        var numeroFine = 4 + police.Count;
        if (avecFine)
        {
            // Police composite (Type0, Identity-H, CIDFontType2 intégrée) à table ToUnicode : le code 1 est traduit en U+202F.
            const string cmapFine = "/CIDInit /ProcSet findresource begin 12 dict begin begincmap /CMapName /Adobe-Identity-UCS def /CMapType 2 def 1 begincodespacerange <0000> <FFFF> endcodespacerange 1 beginbfchar\n<0001> <202F>\nendbfchar endcmap CMapName currentdict /CMap defineresource pop end end";
            var b = numeroFine;
            supplementaires.Add((string.Create(CultureInfo.InvariantCulture, $"<< /Type /Font /Subtype /Type0 /BaseFont /PoliceFine /Encoding /Identity-H /DescendantFonts [{b + 1} 0 R] /ToUnicode {b + 4} 0 R >>"), null));
            supplementaires.Add((string.Create(CultureInfo.InvariantCulture, $"<< /Type /Font /Subtype /CIDFontType2 /BaseFont /PoliceFine /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /FontDescriptor {b + 2} 0 R /CIDToGIDMap /Identity /DW 278 >>"), null));
            supplementaires.Add((string.Create(CultureInfo.InvariantCulture, $"<< /Type /FontDescriptor /FontName /PoliceFine /Flags 4 /FontBBox [0 0 500 700] /ItalicAngle 0 /Ascent 800 /Descent -200 /CapHeight 700 /StemV 80 /FontFile2 {b + 3} 0 R >>"), null));
            supplementaires.Add(("<< /Length @LEN >>", Ttf(NomsDeGlyphes.Standard, 1)));
            supplementaires.Add(("<< /Length @LEN >>", Encoding.Latin1.GetBytes(cmapFine)));
        }

        var numeroType3 = 4 + police.Count + supplementaires.Count;
        var avecType3 = elements.Any(e => e.Police == PoliceElement.Type3);
        if (avecType3)
        {
            supplementaires.Add((string.Create(CultureInfo.InvariantCulture, $"<< /Type /Font /Subtype /Type3 /FontBBox [0 0 500 700] /FontMatrix [0.001 0 0 0.001 0 0] /FirstChar 1 /LastChar 1 /Widths [600] /Resources << >> /CharProcs << /g1 {numeroType3 + 1} 0 R >> /Encoding << /Type /Encoding /Differences [1 /g1] >> >>"), null));
            supplementaires.Add(("<< /Length @LEN >>", Encoding.Latin1.GetBytes("600 0 0 0 500 700 d1 0 0 500 700 re f")));
        }

        var numeroPua = 4 + police.Count + supplementaires.Count;
        var avecPua = elements.Any(e => e.Police == PoliceElement.Type3Pua);
        if (avecPua)
        {
            var bf = string.Concat(AlphabetPua.Select((c, i) => string.Create(CultureInfo.InvariantCulture, $"<{i + 1:X2}> <{(c is >= '0' and <= '9' ? 0xF730 + (c - '0') : c == ',' ? 0x2C : c == '-' ? 0xF02D : c == '(' ? 0xF028 : c == ')' ? 0xF029 : 0xF02B):X4}>\n")));
            var cmapPua = "/CIDInit /ProcSet findresource begin 12 dict begin begincmap /CMapName /Adobe-Identity-UCS def /CMapType 2 def 1 begincodespacerange <00> <FF> endcodespacerange " + AlphabetPua.Length.ToString(CultureInfo.InvariantCulture) + " beginbfchar\n" + bf + "endbfchar endcmap CMapName currentdict /CMap defineresource pop end end";
            var noms = AlphabetPua.Select((_, i) => "/g" + (i + 1).ToString(CultureInfo.InvariantCulture)).ToList();
            supplementaires.Add((string.Create(CultureInfo.InvariantCulture, $"<< /Type /Font /Subtype /Type3 /FontBBox [0 0 500 700] /FontMatrix [0.001 0 0 0.001 0 0] /FirstChar 1 /LastChar {AlphabetPua.Length} /Widths [{string.Join(' ', Enumerable.Repeat("600", AlphabetPua.Length))}] /Resources << >> /CharProcs << {string.Concat(noms.Select(n => n + " " + (numeroPua + 2) + " 0 R "))}>> /Encoding << /Type /Encoding /Differences [1 {string.Join(' ', noms)}] >> /ToUnicode {numeroPua + 1} 0 R >>"), null));
            supplementaires.Add(("<< /Length @LEN >>", Encoding.Latin1.GetBytes(cmapPua)));
            supplementaires.Add(("<< /Length @LEN >>", Encoding.Latin1.GetBytes("600 0 0 0 500 700 d1 0 0 500 700 re f")));
        }

        var premierePage = 4 + police.Count + supplementaires.Count;
        var nbPages = elements.Max(e => e.Page);
        var objets = new List<(string Dict, byte[]? Flux)>
        {
            ("<< /Type /Catalog /Pages 2 0 R >>", null),
            ("<< /Type /Pages /Kids [" + string.Concat(Enumerable.Range(0, nbPages).Select(i => string.Create(CultureInfo.InvariantCulture, $"{premierePage + (2 * i)} 0 R "))) + "] /Count " + nbPages.ToString(CultureInfo.InvariantCulture) + " >>", null),
            ("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>", null),
        };
        objets.AddRange(police);
        objets.AddRange(supplementaires);
        var f2 = directe is { } d ? police[d - 4].Dict : "4 0 R";
        for (var page = 1; page <= nbPages; page++)
        {
            var flux = new StringBuilder();
            foreach (var e in elements.Where(e => e.Page == page))
            {
                var x = e.X.ToString("0.##", CultureInfo.InvariantCulture);
                var y = e.Y.ToString("0.##", CultureInfo.InvariantCulture);
                var nomPolice = e.Police switch { PoliceElement.Fine => "/F3", PoliceElement.Type3 => "/F4", PoliceElement.Type3Pua => "/F5", _ => e.Chiffres ? "/F2" : "/F1" };
                flux.Append(CultureInfo.InvariantCulture, $"BT\n{nomPolice} 9 Tf\n{x} {y} Td\n");
                var chaine = e.Police switch
                {
                    PoliceElement.Fine => "<" + string.Concat(Enumerable.Repeat("0001", e.Texte.Length)) + ">",
                    PoliceElement.Type3 => "<" + string.Concat(Enumerable.Repeat("01", e.Texte.Length)) + ">",
                    PoliceElement.Type3Pua => "<" + string.Concat(e.Texte.Select(c => (AlphabetPua.IndexOf(c, StringComparison.Ordinal) + 1).ToString("X2", CultureInfo.InvariantCulture))) + ">",
                    _ => e.Chiffres ? "<" + string.Concat(e.Texte.Select(code)) + ">" : "(" + Echapper(e.Texte) + ")",
                };
                flux.Append(chaine).Append(" Tj\nET\n");
            }

            objets.Add((string.Create(CultureInfo.InvariantCulture, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R /F2 {f2} {(avecFine ? $"/F3 {numeroFine} 0 R " : string.Empty)}{(avecType3 ? $"/F4 {numeroType3} 0 R " : string.Empty)}{(avecPua ? $"/F5 {numeroPua} 0 R " : string.Empty)}>> >> /Contents {premierePage + (2 * (page - 1)) + 1} 0 R >>"), null));
            objets.Add(("<< /Length @LEN >>", Encoding.Latin1.GetBytes(flux.ToString())));
        }

        return Ecrire(objets);
    }

    private static string Echapper(string texte)
    {
        var sb = new StringBuilder();
        foreach (var c in texte)
        {
            if (c == '\u2013')
            {
                // WinAnsi (police F1) : tiret demi-cadratin, apostrophe typographique, euro (liasse fictive de J37).
                sb.Append("\\226");
            }
            else if (c == '\u2019')
            {
                sb.Append("\\222");
            }
            else if (c == '\u20AC')
            {
                sb.Append("\\200");
            }
            else if (c is < ' ' or > '\u00FF')
            {
                throw new InvalidOperationException("Libellé hors WinAnsi.");
            }
            else if (c > '~')
            {
                sb.Append('\\').Append(Convert.ToString(c, 8).PadLeft(3, '0'));
            }
            else
            {
                sb.Append(c is '(' or ')' or '\\' ? "\\" + c : c.ToString());
            }
        }

        return sb.ToString();
    }

    private static byte[] Ecrire(List<(string Dict, byte[]? Flux)> objets)
    {
        var ms = new MemoryStream();
        void Ecrire(string s) => ms.Write(Encoding.Latin1.GetBytes(s));
        Ecrire("%PDF-1.5\n");
        var decalages = new List<long>();
        for (var i = 0; i < objets.Count; i++)
        {
            decalages.Add(ms.Position);
            var (dict, donnees) = objets[i];
            Ecrire(string.Create(CultureInfo.InvariantCulture, $"{i + 1} 0 obj\n"));
            if (donnees is null)
            {
                Ecrire(dict + "\n");
            }
            else
            {
                Ecrire(dict.Replace("@LEN", donnees.Length.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal) + "\nstream\n");
                ms.Write(donnees);
                Ecrire("\nendstream\n");
            }

            Ecrire("endobj\n");
        }

        var xref = ms.Position;
        Ecrire(string.Create(CultureInfo.InvariantCulture, $"xref\n0 {objets.Count + 1}\n0000000000 65535 f \n"));
        foreach (var d in decalages)
        {
            Ecrire(d.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
        }

        Ecrire(string.Create(CultureInfo.InvariantCulture, $"trailer\n<< /Size {objets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n"));
        return ms.ToArray();
    }

    // --- Programme de police TrueType minimal (généré) ---------------------------------------------------------------------------------------------

    private static void U16(List<byte> b, int v)
    {
        b.Add((byte)(v >> 8));
        b.Add((byte)v);
    }

    private static void U32(List<byte> b, long v)
    {
        U16(b, (int)((v >> 16) & 0xFFFF));
        U16(b, (int)(v & 0xFFFF));
    }

    private static uint Somme(byte[] donnees)
    {
        uint somme = 0;
        for (var i = 0; i < donnees.Length; i += 4)
        {
            uint mot = 0;
            for (var k = 0; k < 4; k++)
            {
                mot = (mot << 8) | (i + k < donnees.Length ? donnees[i + k] : (byte)0);
            }

            somme += mot;
        }

        return somme;
    }

    /// <summary>
    /// TrueType minimal : glyphe 0 (.notdef), glyphes de remplissage jusqu'à <paramref name="decalage"/>, puis un glyphe par caractère de <see cref="Alphabet"/> (rectangles, l'espace est vide) ; « cmap » (3,0) ;
    /// table « post » de format 2 (noms selon <paramref name="noms"/>) ou de format 3 (sans nom).
    /// </summary>
    private static byte[] Ttf(NomsDeGlyphes noms, int decalage, bool etendu = false, string nomEspaceFine = "uni202F", string inconnus = "")
    {
        var alphabet = AlphabetDe(etendu);
        var n = decalage + alphabet.Length;
        string NomDe(int g)
        {
            if (g == 0)
            {
                return ".notdef";
            }

            if (g < decalage)
            {
                return "filler";
            }

            var i = g - decalage;
            var inconnu = "g" + (i + 1).ToString("D2", CultureInfo.InvariantCulture);
            if (inconnus.Contains(alphabet[i], StringComparison.Ordinal))
            {
                // J40 : le glyphe de ce caractère porte un nom hors liste standard, les autres gardent leur nom.
                return inconnu;
            }

            return noms switch
            {
                NomsDeGlyphes.Standard => i < NomsStandard.Length ? NomsStandard[i] : (alphabet[i] == '\u202F' ? nomEspaceFine : "percent"),
                NomsDeGlyphes.Lettres => "DUPOTJEANMRCLBXY"[i].ToString(),
                _ => inconnu,
            };
        }

        bool Vide(int g) => g < decalage || alphabet[g - decalage] is ' ' or '\u202F';

        var t = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
        var head = new List<byte>();
        U32(head, 0x00010000);
        U32(head, 0x00010000);
        U32(head, 0);
        U32(head, 0x5F0F3CF5);
        U16(head, 0);
        U16(head, 1000);
        for (var i = 0; i < 8; i++)
        {
            U16(head, 0);
        }

        foreach (var v in new[] { 0, 0, 500, 700, 0, 8, 2, 0, 0 })
        {
            U16(head, v);
        }

        t["head"] = head.ToArray();

        var hhea = new List<byte>();
        U32(hhea, 0x00010000);
        foreach (var v in new[] { 800, 0xFF38, 0, 600, 0, 0, 600, 1, 0, 0, 0, 0, 0, 0, 0, n })
        {
            U16(hhea, v);
        }

        t["hhea"] = hhea.ToArray();

        var maxp = new List<byte>();
        U32(maxp, 0x00010000);
        U16(maxp, n);
        for (var i = 0; i < 13; i++)
        {
            U16(maxp, i == 0 ? 4 : (i == 1 ? 1 : 0));
        }

        t["maxp"] = maxp.ToArray();

        var hmtx = new List<byte>();
        for (var g = 0; g < n; g++)
        {
            U16(hmtx, 600);
            U16(hmtx, 0);
        }

        t["hmtx"] = hmtx.ToArray();

        var glyf = new List<byte>();
        var loca = new List<byte>();
        for (var g = 0; g < n; g++)
        {
            U16(loca, glyf.Count / 2);
            if (g == 0 || Vide(g))
            {
                continue;
            }

            foreach (var v in new[] { 1, 0, 0, 500, 700, 3, 0 })
            {
                U16(glyf, v);
            }

            glyf.AddRange(new byte[] { 1, 1, 1, 1 });
            foreach (var dx in new[] { 0, 500, 0, -500 })
            {
                U16(glyf, dx & 0xFFFF);
            }

            foreach (var dy in new[] { 0, 0, 700, 0 })
            {
                U16(glyf, dy & 0xFFFF);
            }
        }

        U16(loca, glyf.Count / 2);
        t["glyf"] = glyf.ToArray();
        t["loca"] = loca.ToArray();

        // cmap (3,0), format 4 : un segment par caractère de l'alphabet (code 0xF000 + caractère).
        // Caractères ASCII : 0xF000 + code ; les caractères de l'alphabet étendu (hors ASCII) : 0xF100 + octet bas.
        var segments = alphabet.Select((c, i) => (Code: (c < 128 ? 0xF000 : 0xF100) + (c & 0xFF), Gid: decalage + i)).OrderBy(s => s.Code).ToList();
        var segCount = segments.Count + 1;
        var sub = new List<byte>();
        var sr = 1;
        var es = 0;
        while (sr * 2 <= segCount)
        {
            sr *= 2;
            es++;
        }

        foreach (var v in new[] { 4, 16 + (8 * segCount), 0, segCount * 2, sr * 2, es, (segCount * 2) - (sr * 2) })
        {
            U16(sub, v);
        }

        foreach (var s in segments)
        {
            U16(sub, s.Code);
        }

        U16(sub, 0xFFFF);
        U16(sub, 0);
        foreach (var s in segments)
        {
            U16(sub, s.Code);
        }

        U16(sub, 0xFFFF);
        foreach (var s in segments)
        {
            U16(sub, (s.Gid - s.Code) & 0xFFFF);
        }

        U16(sub, 1);
        for (var i = 0; i < segCount; i++)
        {
            U16(sub, 0);
        }

        var cmap = new List<byte>();
        foreach (var v in new[] { 0, 1, 3, 0 })
        {
            U16(cmap, v);
        }

        U32(cmap, 12);
        cmap.AddRange(sub);
        t["cmap"] = cmap.ToArray();

        var post = new List<byte>();
        U32(post, noms == NomsDeGlyphes.Absents ? 0x00030000 : 0x00020000);
        U32(post, 0);
        U16(post, 0xFF38);
        U16(post, 50);
        for (var i = 0; i < 5; i++)
        {
            U32(post, 0);
        }

        if (noms != NomsDeGlyphes.Absents)
        {
            U16(post, n);
            for (var g = 0; g < n; g++)
            {
                U16(post, 258 + g);
            }

            for (var g = 0; g < n; g++)
            {
                var nom = Encoding.ASCII.GetBytes(NomDe(g));
                post.Add((byte)nom.Length);
                post.AddRange(nom);
            }
        }

        t["post"] = post.ToArray();

        var name = new List<byte>();
        foreach (var v in new[] { 0, 1, 18, 1, 0, 0, 6, 7, 0 })
        {
            U16(name, v);
        }

        name.AddRange(Encoding.ASCII.GetBytes("Fictive"));
        t["name"] = name.ToArray();

        var sortie = new List<byte>();
        U32(sortie, 0x00010000);
        var nt = t.Count;
        var sr2 = 1;
        var es2 = 0;
        while (sr2 * 2 <= nt)
        {
            sr2 *= 2;
            es2++;
        }

        U16(sortie, nt);
        U16(sortie, sr2 * 16);
        U16(sortie, es2);
        U16(sortie, (nt * 16) - (sr2 * 16));
        var decalageTable = 12 + (16 * nt);
        var corps = new List<byte>();
        foreach (var (tag, donnees) in t)
        {
            sortie.AddRange(Encoding.ASCII.GetBytes(tag));
            U32(sortie, Somme(donnees));
            U32(sortie, decalageTable + corps.Count);
            U32(sortie, donnees.Length);
            corps.AddRange(donnees);
            while (corps.Count % 4 != 0)
            {
                corps.Add(0);
            }
        }

        sortie.AddRange(corps);
        return sortie.ToArray();
    }
}
