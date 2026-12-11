using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using static ImpotSource.Presentation.Tests.Import.PdfPoliceSansUnicode;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>
/// Repli de lecture de D55 sur la forme d'une ligne de soldes intermédiaires de gestion (J40, étape 1.1) : une ligne « RÉSULTAT NET » à six valeurs (euros de l'exercice, pourcentage, euros de l'exercice précédent,
/// pourcentage, variation en euros, variation en pourcentage), les chiffres dans une police composite sans ToUnicode dont les glyphes ont des noms standard, le séparateur de milliers étant une espace fine
/// insécable U+202F. PDF fictifs générés en mémoire ; montants inventés. Cas éprouvés : séparateur émis par une police à ToUnicode (a), séparateur de la police sans ToUnicode nommé « uni202F » (b), glyphe sans nom,
/// de nom inconnu ou Type3 au milieu d'un montant : échec fermé, valeur jamais lue (c).
/// </summary>
public sealed class LectureChiffresSigTests
{
    private const char Inconnu = '�';

    private static readonly string[] Valeurs = ["12 345", "12,34", "10 987", "9,87", "1 358", "13,76"];

    private static readonly double[] Abscisses = [300, 345, 385, 430, 470, 515];

    private static Element[] LigneSig(bool separateurDansLaPolice)
    {
        var elements = new List<Element> { new(46, 700, "RÉSULTAT NET", false) };
        for (var i = 0; i < Valeurs.Length; i++)
        {
            elements.AddRange(Nombre(Abscisses[i], 700, Valeurs[i], 1, separateurDansLaPolice).Elements);
        }

        return [.. elements];
    }

    private static string[] Textes(IEnumerable<MotPositionne> mots) => mots.Select(m => m.Texte).ToArray();

    /// <summary>Nombres de la ligne : mots à chiffres (ou glyphe non résolu) rapprochés d'au plus 5 points (l'écart de lecture d'un même nombre), joints par une espace.</summary>
    private static string[] Nombres(IEnumerable<MotPositionne> mots)
    {
        var groupes = new List<List<MotPositionne>>();
        foreach (var mot in mots.Where(m => m.Texte.Any(c => char.IsAsciiDigit(c) || c == Inconnu)))
        {
            if (groupes.Count > 0 && mot.X - groupes[^1][^1].XFin <= 5.0)
            {
                groupes[^1].Add(mot);
            }
            else
            {
                groupes.Add([mot]);
            }
        }

        return groupes.Select(g => string.Join(' ', g.Select(m => m.Texte))).ToArray();
    }

    private static decimal[] Lues(string[] nombres) => nombres.Select(n => LectureMontant.TryLire(n, out var v) ? v : throw new InvalidOperationException(n)).ToArray();

    [Fact]
    public void Une_ligne_de_SIG_a_six_valeurs_dont_le_separateur_U202F_vient_d_une_police_a_ToUnicode_est_lue_exactement()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(Etendu: true), LigneSig(false)));

        Assert.Empty(extraction.PagesGlyphesNonResolus);
        Assert.Equal(["RÉSULTAT", "NET", "12", "345", "12,34", "10", "987", "9,87", "1", "358", "13,76"], Textes(extraction.Mots));
        Assert.Equal(["12 345", "12,34", "10 987", "9,87", "1 358", "13,76"], Nombres(extraction.Mots));
        Assert.Equal([12345m, 12.34m, 10987m, 9.87m, 1358m, 13.76m], Lues(Nombres(extraction.Mots)));

        // Le séparateur est bien l'espace fine U+202F traduite par la ToUnicode de sa police (les mots n'en gardent pas la trace : une espace les sépare), jamais une espace ordinaire ni un glyphe non résolu.
        var positions = ExtracteurPdf.ExtrairePositions(Type0(new OptionsType0(Etendu: true), LigneSig(false)), 100);
        var ligne = string.Concat(positions.Pages.SelectMany(p => p.Lignes).SelectMany(l => l.Segments).Select(x => x.Texte));
        Assert.Equal(3, ligne.Count(c => c == '\u202F'));
        Assert.DoesNotContain(Inconnu, ligne);
    }

    [Fact]
    public void Un_separateur_U202F_nomme_uni202F_dans_la_police_sans_ToUnicode_est_resolu()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(Etendu: true), LigneSig(true)));

        Assert.Empty(extraction.PagesGlyphesNonResolus);
        Assert.Equal(["RÉSULTAT", "NET", "12", "345", "12,34", "10", "987", "9,87", "1", "358", "13,76"], Textes(extraction.Mots));
        Assert.DoesNotContain(extraction.Mots, m => m.Texte.Contains(Inconnu, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("uni202f")]
    [InlineData("uni2009")]
    [InlineData("uni00A0")]
    [InlineData("thinspace")]
    public void Un_nom_de_glyphe_voisin_de_uni202F_n_est_pas_devine(string nom)
    {
        // Comparaison exacte : seul « uni202F » est un nom retenu pour l'espace fine insécable ; un autre nom d'espace est un glyphe non résolu.
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(Etendu: true, NomEspaceFine: nom), LigneSig(true)));

        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
        Assert.Contains(extraction.Mots, m => m.Texte.Contains(Inconnu, StringComparison.Ordinal));
        Assert.DoesNotContain("12 345", Nombres(extraction.Mots));
    }

    [Fact]
    public void Un_glyphe_au_nom_inconnu_au_milieu_d_un_montant_le_rend_illisible()
    {
        // Le « 3 » de « 12 345 » porte un nom hors liste : U+FFFD à sa place, jamais un faux chiffre ; le montant n'est pas lisible.
        Element[] elements = [new(46, 700, "RÉSULTAT NET", false), .. Nombre(300, 700, "12 345").Elements];

        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(Etendu: true, Inconnus: "3"), elements));

        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
        var nombre = Assert.Single(Nombres(extraction.Mots));
        Assert.Equal("12 " + Inconnu + "45", nombre);
        Assert.False(LectureMontant.TryLire(nombre, out _));
    }

    [Fact]
    public void Un_glyphe_Type3_au_milieu_d_un_montant_le_rend_illisible()
    {
        // « 12 », puis un glyphe d'une police Type3 sans ToUnicode, puis « 45 » : un seul mot, dont le glyphe central est non résolu.
        var (debut, finDebut) = Nombre(300, 700, "12");
        var (fin, _) = Nombre(finDebut + LargeurGlyphe, 700, "45");
        Element[] elements = [new(46, 700, "RÉSULTAT NET", false), .. debut, new(finDebut, 700, "3", false, 1, PoliceElement.Type3), .. fin];

        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(Etendu: true), elements));

        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
        Assert.Equal(["RÉSULTAT", "NET", "12" + Inconnu + "45"], Textes(extraction.Mots));
        Assert.False(LectureMontant.TryLire("12" + Inconnu + "45", out _));
    }

    [Fact]
    public void Un_glyphe_sans_nom_au_milieu_d_un_montant_le_rend_illisible_meme_avec_un_separateur_lisible()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(NomsDeGlyphes.Absents, Etendu: true), LigneSig(false)));

        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
        Assert.Equal(["RÉSULTAT", "NET", new string(Inconnu, 2), new string(Inconnu, 3), new string(Inconnu, 5), new string(Inconnu, 2), new string(Inconnu, 3), new string(Inconnu, 4), new string(Inconnu, 1), new string(Inconnu, 3), new string(Inconnu, 5)], Textes(extraction.Mots));
    }

    [Fact]
    public void Un_signe_pourcentage_de_la_police_sans_ToUnicode_n_est_pas_resolu_car_son_nom_n_est_pas_retenu()
    {
        // « percent » n'est pas un nom retenu (aucun montant ne s'écrit avec « % ») : le glyphe est non résolu, la page signalée ; les chiffres voisins restent lus.
        Element[] elements = [new(46, 700, "RÉSULTAT NET", false), new(300, 700, "12,34%", true)];

        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(Etendu: true), elements));

        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
        Assert.Equal(["RÉSULTAT", "NET", "12,34" + Inconnu], Textes(extraction.Mots));
    }
}
