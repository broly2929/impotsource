using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ImpotSource.OutilPdfFictif;

/// <summary>
/// Écrivain PDF minimal et <b>déterministe</b> : police standard Helvetica, une instruction d'affichage par ligne, flux non compressés (la sortie ne dépend d'aucune
/// implémentation de compression), aucune date, <c>/ID</c> du trailer dérivé du nom du cas. Marqueur <c>ImpotSource-FoyerFictif</c> en clair dans <c>/Producer</c>, <c>/Title</c> et
/// un commentaire de tête ; mention « FOYER FICTIF » visible sur chaque page (texte, ou tracé vectoriel pour la page sans texte).
/// </summary>
internal static class EcrivainPdf
{
    internal const string Marqueur = "ImpotSource-FoyerFictif";

    internal const string Mention = "FOYER FICTIF - document genere par ImpotSource";

    /// <summary>Espace fine insécable U+202F (codée 0xAF par le <c>/Differences</c> de la police étendue).</summary>
    private const char CaractereEspaceFine = (char)0x202F;

    private const double Largeur = 595;
    private const double Hauteur = 842;

    /// <summary>Page de texte : une ligne par entrée, de haut en bas.</summary>
    internal sealed record PageTexte(IReadOnlyList<string> Lignes);

    /// <summary>Document de texte (Helvetica 9 pt, interligne 12 pt), éventuellement chiffré (RC4 40 bits, mot de passe utilisateur inconnu).</summary>
    internal static byte[] Texte(string cas, string titre, IReadOnlyList<PageTexte> pages, ChiffrementRc4? chiffrement = null)
    {
        var contenus = new List<byte[]>();
        foreach (var page in pages)
        {
            var sb = new StringBuilder("BT\n/F1 9 Tf\n12 TL\n40 800 Td\n");
            for (var i = 0; i < page.Lignes.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append("T*\n");
                }

                sb.Append('(').Append(Echapper(page.Lignes[i])).Append(") Tj\n");
            }

            sb.Append("ET\n");
            contenus.Add(Encoding.ASCII.GetBytes(sb.ToString()));
        }

        return Assembler(cas, titre, contenus, chiffrement);
    }

    /// <summary>Élément de texte positionné : abscisse, ordonnée de la ligne de base (points PDF) et texte.</summary>
    internal sealed record ElementPositionne(double X, double Y, string Texte, string? Police = null);

    /// <summary>Polices supplémentaires des marques de case (D36) : nom de ressource, police de base et code des glyphes (voir <see cref="TextePositionne"/>).</summary>
    internal const string PoliceZapf = "F2";

    internal const string PoliceWingdings = "F3";

    internal const string PoliceGlyphesNommes = "F4";

    /// <summary>Police du cerfa de la fixture fidèle au PDF réel (D37) : Times-Roman (WinAnsi), distincte de la police de la saisie (Helvetica).</summary>
    internal const string PoliceCerfaTimes = "F5";

    /// <summary>
    /// Document de texte positionné (Helvetica 9 pt, un élément par instruction <c>Td</c>/<c>Tj</c>, dans l'ordre fourni) dont la police déclare un <c>/Encoding</c> avec
    /// <c>/Differences</c> : le code 160 porte le glyphe <c>nbspace</c> (U+00A0) et le code 175 le glyphe <c>uni202F</c> (U+202F). Dans le texte, U+00A0 et U+202F sont donc admis.
    /// </summary>
    internal static byte[] TextePositionne(string cas, string titre, IReadOnlyList<IReadOnlyList<ElementPositionne>> pages, bool policesMarques = false, bool policeCerfaTimes = false)
    {
        var contenus = new List<byte[]>();
        foreach (var page in pages)
        {
            var sb = new StringBuilder();
            foreach (var element in page)
            {
                var texte = element.Police == PoliceGlyphesNommes ? CodesGlyphesNommes(element.Texte) : Echapper(element.Texte, etendu: true);
                sb.Append("BT\n/").Append(element.Police ?? "F1").Append(" 9 Tf\n").Append(Nombre(element.X)).Append(' ').Append(Nombre(element.Y)).Append(" Td\n(").Append(texte).Append(") Tj\nET\n");
            }

            contenus.Add(Encoding.ASCII.GetBytes(sb.ToString()));
        }

        return Assembler(cas, titre, contenus, null, etendu: true, policesMarques: policesMarques, policeCerfaTimes: policeCerfaTimes);
    }

    /// <summary>
    /// Texte de la police <see cref="PoliceGlyphesNommes"/> (Helvetica dont le <c>/Differences</c> nomme <c>uni2713</c> au code 1 et <c>filledbox</c> au code 2) : ✓ (U+2713) → code 1,
    /// ■ (U+25A0) → code 2, le reste en ASCII.
    /// </summary>
    private static string CodesGlyphesNommes(string texte) => string.Concat(texte.Select(c => c switch { '\u2713' => "\\001", '\u25A0' => "\\002", _ => Echapper(c.ToString()) }));

    /// <summary>Document d'une page sans aucun texte : la mention est tracée en rectangles (matrice de points 5 x 7), comme une page scannée.</summary>
    internal static byte[] SansTexte(string cas, string titre)
    {
        var sb = new StringBuilder("1 0 0 rg\n");
        const double Pas = 3;
        var x0 = 40.0;
        foreach (var c in "FOYER FICTIF")
        {
            if (c != ' ')
            {
                var glyphe = Glyphes[c];
                for (var ligne = 0; ligne < glyphe.Length; ligne++)
                {
                    for (var col = 0; col < glyphe[ligne].Length; col++)
                    {
                        if (glyphe[ligne][col] == '1')
                        {
                            sb.Append(Nombre(x0 + (col * Pas))).Append(' ').Append(Nombre(800 - (ligne * Pas))).Append(' ').Append(Nombre(Pas)).Append(' ').Append(Nombre(Pas)).Append(" re f\n");
                        }
                    }
                }
            }

            x0 += 18;
        }

        return Assembler(cas, titre, [Encoding.ASCII.GetBytes(sb.ToString())], null);
    }

    private static readonly Dictionary<char, string[]> Glyphes = new()
    {
        ['F'] = ["11111", "10000", "10000", "11110", "10000", "10000", "10000"],
        ['O'] = ["01110", "10001", "10001", "10001", "10001", "10001", "01110"],
        ['Y'] = ["10001", "10001", "01010", "00100", "00100", "00100", "00100"],
        ['E'] = ["11111", "10000", "10000", "11110", "10000", "10000", "11111"],
        ['R'] = ["11110", "10001", "10001", "11110", "10100", "10010", "10001"],
        ['I'] = ["01110", "00100", "00100", "00100", "00100", "00100", "01110"],
        ['C'] = ["01110", "10001", "10000", "10000", "10000", "10001", "01110"],
        ['T'] = ["11111", "00100", "00100", "00100", "00100", "00100", "00100"],
    };

    private static string Nombre(double valeur) => valeur.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Chaîne littérale PDF : ASCII imprimable tel quel, parenthèses et antislash échappés, tout autre caractère (≤ U+00FF, WinAnsi) en octal.</summary>
    internal static string Echapper(string texte, bool etendu = false)
    {
        var sb = new StringBuilder();
        foreach (var c in texte)
        {
            if (etendu && c == CaractereEspaceFine)
            {
                sb.Append("\\257");
            }
            else if (c > 0xFF)
            {
                throw new InvalidOperationException("Caractère hors WinAnsi : U+" + ((int)c).ToString("X4", CultureInfo.InvariantCulture));
            }
            else if (c is '(' or ')' or '\\')
            {
                sb.Append('\\').Append(c);
            }
            else if (c is < ' ' or > '~')
            {
                sb.Append('\\').Append(Convert.ToString(c, 8).PadLeft(3, '0'));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    /// <summary>Identifiant du trailer, dérivé du seul nom du cas (16 octets).</summary>
    internal static byte[] Identifiant(string cas) => SHA256.HashData(Encoding.UTF8.GetBytes(Marqueur + ":" + cas))[..16];

    private static string Hex(byte[] octets) => Convert.ToHexString(octets);

    private static byte[] Assembler(string cas, string titre, IReadOnlyList<byte[]> contenus, ChiffrementRc4? chiffrement, bool etendu = false, bool policesMarques = false, bool policeCerfaTimes = false)
    {
        // Numérotation : 1 catalogue, 2 pages, 3 police, 4 informations, puis (page, contenu) par page, et enfin le dictionnaire de chiffrement.
        var nombrePages = contenus.Count;
        var numeroChiffrement = 5 + (2 * nombrePages);
        var objets = new List<(int Numero, byte[] Corps)>();
        var kids = new StringBuilder();
        for (var i = 0; i < nombrePages; i++)
        {
            kids.Append(string.Create(CultureInfo.InvariantCulture, $"{5 + (2 * i)} 0 R "));
        }

        objets.Add((1, Ascii("<< /Type /Catalog /Pages 2 0 R >>")));
        objets.Add((2, Ascii(string.Create(CultureInfo.InvariantCulture, $"<< /Type /Pages /Kids [ {kids}] /Count {nombrePages} >>"))));
        objets.Add((3, Ascii(etendu
            ? "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding << /Type /Encoding /BaseEncoding /WinAnsiEncoding /Differences [ 160 /nbspace 175 /uni202F ] >> >>"
            : "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>")));
        // Informations laissées en clair même dans un document chiffré : le marqueur doit rester lisible par la garde des données.
        objets.Add((4, Ascii($"<< /Title ({Echapper(titre + " - " + Marqueur)}) /Producer ({Marqueur}) >>")));
        for (var i = 0; i < nombrePages; i++)
        {
            var page = 5 + (2 * i);
            var flux = chiffrement is null ? contenus[i] : chiffrement.Chiffrer(contenus[i], page + 1);
            objets.Add((page, Ascii(string.Create(CultureInfo.InvariantCulture,
                $"<< /Type /Page /Parent 2 0 R /MediaBox [ 0 0 {Nombre(Largeur)} {Nombre(Hauteur)} ] /Resources << /Font << /F1 3 0 R{(policesMarques ? string.Create(CultureInfo.InvariantCulture, $" /F2 {numeroChiffrement} 0 R /F3 {numeroChiffrement + 1} 0 R /F4 {numeroChiffrement + 2} 0 R") : string.Empty)}{(policeCerfaTimes ? string.Create(CultureInfo.InvariantCulture, $" /F5 {numeroChiffrement} 0 R") : string.Empty)} >> >> /Contents {page + 1} 0 R >>"))));
            var corps = new List<byte>(Ascii(string.Create(CultureInfo.InvariantCulture, $"<< /Length {flux.Length} >>\nstream\n")));
            corps.AddRange(flux);
            corps.AddRange(Ascii("\nendstream"));
            objets.Add((page + 1, corps.ToArray()));
        }

        if (chiffrement is not null)
        {
            objets.Add((numeroChiffrement, Ascii(chiffrement.Dictionnaire)));
        }

        if (policesMarques)
        {
            // Polices des marques de case (D36), numérotées après les pages (aucun chiffrement dans ce cas) : ZapfDingbats (police standard), Wingdings (non incorporée) et
            // Helvetica dont le /Differences nomme deux glyphes de l'Adobe Glyph List.
            objets.Add((numeroChiffrement, Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /ZapfDingbats >>")));
            objets.Add((numeroChiffrement + 1, Ascii(string.Create(CultureInfo.InvariantCulture, $"<< /Type /Font /Subtype /TrueType /BaseFont /Wingdings /FirstChar 252 /LastChar 252 /Widths [ 800 ] /FontDescriptor {numeroChiffrement + 3} 0 R >>"))));
            objets.Add((numeroChiffrement + 3, Ascii("<< /Type /FontDescriptor /FontName /Wingdings /Flags 4 /FontBBox [ 0 -200 1000 900 ] /ItalicAngle 0 /Ascent 900 /Descent -200 /CapHeight 700 /StemV 80 >>")));
            objets.Add((numeroChiffrement + 2, Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding << /Type /Encoding /BaseEncoding /WinAnsiEncoding /Differences [ 1 /uni2713 2 /filledbox ] >> >>")));
        }

        if (policeCerfaTimes)
        {
            // Police du cerfa de la fixture fidèle au PDF réel (D37) : Times-Roman, utilisée seule (jamais avec les polices de marques, qui occupent les mêmes numéros).
            objets.Add((numeroChiffrement, Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Times-Roman /Encoding /WinAnsiEncoding >>")));
        }

        using var sortie = new MemoryStream();
        Ecrire(sortie, "%PDF-1.4\n%" + Marqueur + "\n");
        var decalages = new Dictionary<int, long>();
        foreach (var (numero, corps) in objets)
        {
            decalages[numero] = sortie.Position;
            Ecrire(sortie, string.Create(CultureInfo.InvariantCulture, $"{numero} 0 obj\n"));
            sortie.Write(corps);
            Ecrire(sortie, "\nendobj\n");
        }

        var xref = sortie.Position;
        var taille = objets.Count + 1;
        Ecrire(sortie, string.Create(CultureInfo.InvariantCulture, $"xref\n0 {taille}\n0000000000 65535 f \n"));
        for (var numero = 1; numero < taille; numero++)
        {
            Ecrire(sortie, string.Create(CultureInfo.InvariantCulture, $"{decalages[numero]:D10} 00000 n \n"));
        }

        var id = Hex(Identifiant(cas));
        var enc = chiffrement is null ? string.Empty : string.Create(CultureInfo.InvariantCulture, $" /Encrypt {numeroChiffrement} 0 R");
        Ecrire(sortie, string.Create(CultureInfo.InvariantCulture, $"trailer\n<< /Size {taille} /Root 1 0 R /Info 4 0 R /ID [ <{id}> <{id}> ]{enc} >>\nstartxref\n{xref}\n%%EOF\n"));
        return sortie.ToArray();
    }

    private static byte[] Ascii(string texte) => Encoding.ASCII.GetBytes(texte);

    private static void Ecrire(Stream s, string texte) => s.Write(Encoding.ASCII.GetBytes(texte));
}

/// <summary>
/// Chiffrement standard PDF (algorithmes 1 à 4 de ISO 32000-1, révision 2, RC4 40 bits) avec des mots de passe fixes et inconnus de l'import : le document ne s'ouvre pas avec le
/// mot de passe vide. Déterministe (aucun aléa).
/// </summary>
internal sealed class ChiffrementRc4
{
    private static readonly byte[] Remplissage =
    [
        0x28, 0xBF, 0x4E, 0x5E, 0x4E, 0x75, 0x8A, 0x41, 0x64, 0x00, 0x4E, 0x56, 0xFF, 0xFA, 0x01, 0x08,
        0x2E, 0x2E, 0x00, 0xB6, 0xD0, 0x68, 0x3E, 0x80, 0x2F, 0x0C, 0xA9, 0xFE, 0x64, 0x53, 0x69, 0x7A,
    ];

    private readonly byte[] _cle;

    internal ChiffrementRc4(string cas)
    {
        var utilisateur = Completer(Encoding.ASCII.GetBytes("ImpotSource-fictif-utilisateur-inconnu"));
        var proprietaire = Completer(Encoding.ASCII.GetBytes("ImpotSource-fictif-proprietaire-inconnu"));
        // Algorithme 3 (R2) : O = RC4(MD5(proprietaire)[0..5], utilisateur).
        var cleProprietaire = MD5.HashData(proprietaire)[..5];
        var o = Rc4(cleProprietaire, utilisateur);
        // Algorithme 2 (R2) : clé = MD5(utilisateur + O + P + ID[0])[0..5].
        byte[] p = [0xFC, 0xFF, 0xFF, 0xFF];
        _cle = MD5.HashData([.. utilisateur, .. o, .. p, .. EcrivainPdf.Identifiant(cas)])[..5];
        // Algorithme 4 : U = RC4(clé, remplissage).
        var u = Rc4(_cle, Remplissage);
        Dictionnaire = $"<< /Filter /Standard /V 1 /R 2 /O <{Convert.ToHexString(o)}> /U <{Convert.ToHexString(u)}> /P -4 >>";
    }

    internal string Dictionnaire { get; }

    /// <summary>Algorithme 1 : clé d'objet = MD5(clé + numéro d'objet sur 3 octets + génération sur 2 octets)[0..10].</summary>
    internal byte[] Chiffrer(byte[] donnees, int numeroObjet)
    {
        byte[] extension = [(byte)(numeroObjet & 0xFF), (byte)((numeroObjet >> 8) & 0xFF), (byte)((numeroObjet >> 16) & 0xFF), 0, 0];
        var cleObjet = MD5.HashData([.. _cle, .. extension])[..Math.Min(_cle.Length + 5, 16)];
        return Rc4(cleObjet, donnees);
    }

    private static byte[] Completer(byte[] motDePasse)
    {
        var resultat = new byte[32];
        var n = Math.Min(32, motDePasse.Length);
        Array.Copy(motDePasse, resultat, n);
        Array.Copy(Remplissage, 0, resultat, n, 32 - n);
        return resultat;
    }

    private static byte[] Rc4(byte[] cle, byte[] donnees)
    {
        var s = new byte[256];
        for (var i = 0; i < 256; i++)
        {
            s[i] = (byte)i;
        }

        var j = 0;
        for (var i = 0; i < 256; i++)
        {
            j = (j + s[i] + cle[i % cle.Length]) & 0xFF;
            (s[i], s[j]) = (s[j], s[i]);
        }

        var sortie = new byte[donnees.Length];
        int a = 0, b = 0;
        for (var k = 0; k < donnees.Length; k++)
        {
            a = (a + 1) & 0xFF;
            b = (b + s[a]) & 0xFF;
            (s[a], s[b]) = (s[b], s[a]);
            sortie[k] = (byte)(donnees[k] ^ s[(s[a] + s[b]) & 0xFF]);
        }

        return sortie;
    }
}
