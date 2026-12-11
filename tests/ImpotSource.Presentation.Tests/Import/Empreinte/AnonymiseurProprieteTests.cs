using System.Text;
using ImpotSource.Presentation.Import.Empreinte;

namespace ImpotSource.Presentation.Tests.Import.Empreinte;

/// <summary>
/// Test de propriété de l'anonymisation (D34) : des milliers de lignes aléatoires (graine fixe) mêlant lettres ASCII et accentuées, autres écritures, chiffres de catégories Unicode
/// diverses, ponctuation, espaces spéciales, émojis, paires de substitution, substituts isolés, caractères de contrôle et codes de case réels. Dans chaque sortie, chaque mot est « X » ou un
/// élément du vocabulaire admis, aucun chiffre ne subsiste hors d'un code de case admis (les nombres sont le jeton « {N} »), et aucun caractère n'est hors de l'ensemble admis (hors « ? » et « {U+XXXX} »).
/// </summary>
public class AnonymiseurProprieteTests
{
    private const int Graine = 20261129;
    private const int Lignes = 6000;

    private static readonly string[] Accentuees = ["é", "è", "ê", "ë", "à", "â", "ä", "ô", "ö", "û", "ü", "ù", "ç", "î", "ï", "ÿ", "œ", "æ", "É", "È", "À", "Ç", "Ô", "Œ", "ß", "ñ", "ø", "Ø", "å", "ı", "İ"];

    private static readonly string[] AutresEcritures =
    [
        "Дмитрий", "Ελένη", "山田太郎", "محمد", "שלום", "한국어", "ไทย", "हिन्दी", "ქართული", "Հայերեն",
    ];

    private static readonly int[] Chiffres =
    [
        '0', '1', '5', '9', 0x0660, 0x0669, 0x06F3, 0x0967, 0x096F, 0x09E7, 0x0E51, 0xFF10, 0xFF19, 0x1D7CE, 0x1D7FF,   // Nd
        0x00B2, 0x00B3, 0x00B9, 0x00BC, 0x00BD, 0x2460, 0x2474, 0x2488, 0x2776, 0x3248,                                 // No
        0x2160, 0x216B, 0x2185, 0x3007, 0x3021, 0x16EE,                                                                  // Nl
    ];

    private static readonly int[] Espaces = [0x20, 0x09, 0xA0, 0x2000, 0x2003, 0x200A, 0x202F, 0x205F, 0x3000, 0x1680, 0x2028, 0x2029, 0x85];

    private static readonly int[] Exotiques =
    [
        0x1F600, 0x1F9D1, 0x1F1EB, 0x1F468, 0x200D, 0x1D400, 0x1D7E2, 0x10400, 0x20000, 0x0300, 0x0301, 0x036F, 0x20E3, 0xFE0F, 0x200B, 0xFEFF, 0xFFFD,
        0x00, 0x01, 0x07, 0x0A, 0x0D, 0x1B, 0x7F, 0x80, 0x9F, 0xAD, 0xA9, 0xAE, 0x2122, 0x221E, 0x2603, 0xE000, 0x10FFFF, 0xD800, 0xDBFF, 0xDC00, 0xDFFF,
    ];

    private static readonly string[] Codes = VocabulaireEmpreinte.Codes.Select(c => c.ToUpperInvariant()).ToArray();

    private static readonly string[] Structure = VocabulaireEmpreinte.MotsDeStructure.ToArray();

    private static string Aleatoire(Random r)
    {
        var sb = new StringBuilder();
        var pieces = 1 + r.Next(12);
        for (var i = 0; i < pieces; i++)
        {
            switch (r.Next(17))
            {
                case 0:
                    sb.Append(MotAscii(r));
                    break;
                case 1:
                    sb.Append(Accentuees[r.Next(Accentuees.Length)]).Append(MotAscii(r)).Append(Accentuees[r.Next(Accentuees.Length)]);
                    break;
                case 2:
                    sb.Append(AutresEcritures[r.Next(AutresEcritures.Length)]);
                    break;
                case 3:
                    for (var k = 1 + r.Next(8); k > 0; k--)
                    {
                        AjouterPoint(sb, Chiffres[r.Next(Chiffres.Length)]);
                    }

                    break;
                case 4:
                    sb.Append((char)(0x20 + r.Next(0x5F)));
                    break;
                case 5:
                    AjouterPoint(sb, Espaces[r.Next(Espaces.Length)]);
                    break;
                case 6:
                    AjouterPoint(sb, Exotiques[r.Next(Exotiques.Length)]);
                    break;
                case 7:
                    sb.Append(Codes[r.Next(Codes.Length)]);
                    break;
                case 8:
                    sb.Append(Structure[r.Next(Structure.Length)]);
                    break;
                case 9:
                    // Mot mixte : lettres et chiffres entrelacés.
                    for (var k = 1 + r.Next(6); k > 0; k--)
                    {
                        sb.Append(r.Next(2) == 0 ? MotAscii(r) : ((char)('0' + r.Next(10))).ToString());
                    }

                    break;
                case 10:
                    // Code de case collé à des chiffres ou des lettres (jeton non admis).
                    sb.Append(Codes[r.Next(Codes.Length)]).Append(r.Next(2) == 0 ? "12" : "zz");
                    break;
                case 11:
                    sb.Append(Codes[r.Next(Codes.Length)].ToLowerInvariant());
                    break;
                case 12:
                    sb.Append(' ');
                    break;
                case 14:
                    // Mot admis chargé de marques combinantes (jusqu'à 600).
                    sb.Append(Structure[r.Next(Structure.Length)][..1]);
                    for (var k = r.Next(600); k > 0; k--)
                    {
                        sb.Append((char)(0x0300 + r.Next(0x70)));
                    }

                    sb.Append(Structure[r.Next(Structure.Length)]);
                    break;
                case 16:
                    // Prénom « Marie » sous toutes ses formes (Amendement 3 de D34).
                    sb.Append(new[] { "Marie", "MARIE", "marie", "Maries", "MARIES", "Marié", "MARIÉS", "Mari" + (char)0x0065 + (char)0x0301 }[r.Next(8)]);
                    break;
                case 15:
                    // Jeton mixte contenant des lettres admises (« 2A004 », « J2 », « le12 »).
                    sb.Append(r.Next(10)).Append(Structure[r.Next(Structure.Length)]).Append(r.Next(1000));
                    break;
                default:
                    sb.Append(MotAscii(r)).Append('@').Append(MotAscii(r)).Append('.').Append(MotAscii(r));
                    break;
            }
        }

        return sb.ToString();
    }

    private static string MotAscii(Random r)
    {
        var longueur = 1 + r.Next(10);
        var sb = new StringBuilder(longueur);
        for (var i = 0; i < longueur; i++)
        {
            sb.Append((char)((r.Next(2) == 0 ? 'a' : 'A') + r.Next(26)));
        }

        return sb.ToString();
    }

    /// <summary>Ajoute un point de code ; les substituts isolés (D800-DFFF) sont ajoutés tels quels (chaîne UTF-16 invalide), les autres sous forme de paire si nécessaire.</summary>
    private static void AjouterPoint(StringBuilder sb, int valeur)
    {
        if (valeur is >= 0xD800 and <= 0xDFFF)
        {
            sb.Append((char)valeur);
        }
        else
        {
            sb.Append(char.ConvertFromUtf32(valeur));
        }
    }

    [Fact]
    public void Sur_des_milliers_de_lignes_aleatoires_la_sortie_respecte_toujours_la_liste_blanche()
    {
        var r = new Random(Graine);
        var fautes = new List<string>();
        for (var n = 0; n < Lignes && fautes.Count < 5; n++)
        {
            var entree = Aleatoire(r);
            var sortie = AnonymiseurEmpreinte.Anonymiser(entree);
            var violations = ControleSortie.Violations(sortie);
            if (violations.Count > 0)
            {
                fautes.Add($"ligne {n} : {string.Join(", ", violations)} | sortie : {sortie}");
            }

            // Aucun substitut isolé ni point de code hors BMP ne survit dans la sortie, et la sortie ne dépasse jamais 8 caractères par point de code d'entrée.
            Assert.DoesNotContain(sortie, c => char.IsSurrogate(c));
            Assert.True(sortie.Length <= (entree.Length * 8) + 8, $"ligne {n} : sortie démesurée");
        }

        Assert.True(fautes.Count == 0, string.Join("\n", fautes));
    }

    [Fact]
    public void Le_generateur_couvre_les_categories_annoncees()
    {
        var r = new Random(Graine);
        var toutes = string.Concat(Enumerable.Range(0, Lignes).Select(_ => Aleatoire(r)));
        var runes = toutes.EnumerateRunes().ToList();

        Assert.Contains(runes, x => System.Text.Rune.GetUnicodeCategory(x) == System.Globalization.UnicodeCategory.DecimalDigitNumber && x.Value > 0x7F);
        Assert.Contains(runes, x => System.Text.Rune.GetUnicodeCategory(x) == System.Globalization.UnicodeCategory.OtherNumber);
        Assert.Contains(runes, x => System.Text.Rune.GetUnicodeCategory(x) == System.Globalization.UnicodeCategory.LetterNumber);
        Assert.Contains(runes, x => !x.IsBmp);
        Assert.Contains(runes, x => x.Value is 0xA0 or 0x202F);
        Assert.Contains(toutes, char.IsSurrogate);
        Assert.Contains(runes, x => x.Value == 0xFFFD);
        Assert.Contains(runes, x => x.Value is >= 0x0400 and <= 0x04FF);
        Assert.Contains(runes, x => x.Value is >= 0x4E00 and <= 0x9FFF);
        Assert.Contains(runes, x => x.Value is >= 0xC0 and <= 0xFF);
    }

    [Fact]
    public void Un_controle_de_la_propriete_detecte_une_sortie_fautive()
    {
        Assert.NotEmpty(ControleSortie.Violations("Dupont"));
        Assert.NotEmpty(ControleSortie.Violations("12"));
        Assert.NotEmpty(ControleSortie.Violations("[x]"));
        Assert.NotEmpty(ControleSortie.Violations("©"));
        Assert.NotEmpty(ControleSortie.Violations("9"));
        Assert.NotEmpty(ControleSortie.Violations("X9"));
        Assert.NotEmpty(ControleSortie.Violations("1AJ 99"));
        Assert.Empty(ControleSortie.Violations("1AJ Salaires X {N},{N} ? {U+00A0} ({N}) €"));
    }
}
