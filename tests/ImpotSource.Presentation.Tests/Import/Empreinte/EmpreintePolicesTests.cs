using System.Text.RegularExpressions;
using ImpotSource.Presentation.Import.Empreinte;
using static ImpotSource.Presentation.Tests.Import.PdfPoliceSansUnicode;

namespace ImpotSource.Presentation.Tests.Import.Empreinte;

/// <summary>
/// Empreinte format 6 (D55) sur des PDF fictifs dont les chiffres sont écrits avec une police sans correspondance Unicode : le bloc « Polices » décrit chaque police par un alias, sans nom de police non
/// standard et <b>sans aucune séquence de glyphes</b> (ni ordre, ni compte par glyphe, ni position) ; les marqueurs {police=…} du corps utilisent le même alias.
/// </summary>
public sealed class EmpreintePolicesTests
{
    private const string Helvetica = "Helvetica ; type Type1 ; ToUnicode non ; glyphes non résolus 0 ; noms : 0 ; sans nom : non ; rejetés : 0";

    private static Element[] Page(string montant = "12 345,67") => [new(40, 700, "Total", false), new(120, 700, montant, true)];

    private static string Empreinte(byte[] pdf) => GenerateurEmpreinte.Produire(pdf, "0.0.0");

    private static string Bloc(string empreinte)
    {
        var i = empreinte.IndexOf("=== polices ===", StringComparison.Ordinal);
        Assert.True(i >= 0, "bloc « Polices » absent");
        return empreinte[i..];
    }

    private static string Corps(string empreinte) => empreinte[..empreinte.IndexOf("=== polices ===", StringComparison.Ordinal)];

    [Fact]
    public void L_en_tete_annonce_le_format_5()
    {
        var empreinte = Empreinte(Type0(NomsDeGlyphes.Absents, 1, Page()));

        Assert.StartsWith("# Empreinte anonymisée ImpotSource 0.0.0 (format 6)\n", empreinte, StringComparison.Ordinal);
    }

    [Fact]
    public void Police_composite_sans_ToUnicode_ni_nom_de_glyphe_le_bloc_la_decrit_par_un_alias()
    {
        var bloc = Bloc(Empreinte(Type0(NomsDeGlyphes.Absents, 52, Page())));

        Assert.Equal(
            "=== polices ===\n" + Helvetica + "\npolice 1 ; famille symbole ; type Type0/CIDFontType2 ; ToUnicode non ; glyphes non résolus 9 ; noms : 0 ; sans nom : oui ; rejetés : 0\n",
            bloc);
    }

    [Fact]
    public void Police_composite_dont_les_glyphes_sont_lus_par_leur_nom_n_a_aucun_glyphe_non_resolu()
    {
        var bloc = Bloc(Empreinte(Type0(NomsDeGlyphes.Standard, 1, Page())));

        Assert.Equal("=== polices ===\n" + Helvetica + "\npolice 1 ; famille symbole ; type Type0/CIDFontType2 ; ToUnicode non ; glyphes non résolus 0 ; noms : 0 ; sans nom : non ; rejetés : 0\n", bloc);
    }

    [Fact]
    public void Des_noms_de_glyphe_propres_a_la_police_sont_comptes_sans_etre_listes()
    {
        var bloc = Bloc(Empreinte(Type0(NomsDeGlyphes.Inconnus, 1, Page("1 234"))));

        Assert.Equal("=== polices ===\n" + Helvetica + "\npolice 1 ; famille symbole ; type Type0/CIDFontType2 ; ToUnicode non ; glyphes non résolus 5 ; noms : 5 ; sans nom : non ; rejetés : 0\n", bloc);
    }

    [Fact]
    public void Une_police_simple_a_noms_inconnus_est_decrite_avec_sa_famille_inconnue_faute_de_descripteur()
    {
        var bloc = Bloc(Empreinte(SimpleDifferencesInconnues(Page("1 234"))));

        Assert.Equal("=== polices ===\n" + Helvetica + "\npolice 1 ; famille inconnue ; type Type1 ; ToUnicode non ; glyphes non résolus 5 ; noms : 5 ; sans nom : non ; rejetés : 0\n", bloc);
    }

    [Fact]
    public void Les_marqueurs_du_corps_utilisent_l_alias_et_aucun_nom_de_police_non_standard_n_apparait()
    {
        // Un tiret seul, en police sans correspondance et sans nom, est un symbole isolé : « {U+FFFD} {police=police 1} » ; une lettre isolée en Helvetica garde sa famille.
        var empreinte = Empreinte(Type0(NomsDeGlyphes.Absents, 1, new Element(40, 700, "X", false), new Element(120, 700, "-", true), new Element(200, 700, "12", true)));

        Assert.Contains("[x=040] X {police=Helvetica}", Corps(empreinte), StringComparison.Ordinal);
        Assert.Contains("[x=120] {U+FFFD} {police=police 1}", Corps(empreinte), StringComparison.Ordinal);
        Assert.DoesNotContain("PoliceFictive", empreinte, StringComparison.Ordinal);
        Assert.DoesNotContain("ABCDEF", empreinte, StringComparison.Ordinal);
        Assert.DoesNotContain("Fictive", empreinte, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_polices_sont_numerotees_dans_l_ordre_de_premiere_utilisation_et_les_standard_gardent_leur_famille()
    {
        // La police des chiffres est utilisée avant l'Helvetica de la page 2 : son alias est « police 1 » ; Helvetica reste « Helvetica ».
        var empreinte = Empreinte(Type0(NomsDeGlyphes.Absents, 1, new Element(40, 700, "5", true), new Element(40, 600, "Libelle", false, 2)));

        var lignes = Bloc(empreinte).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, lignes.Length);
        Assert.StartsWith("police 1 ; ", lignes[1], StringComparison.Ordinal);
        Assert.StartsWith("Helvetica ; ", lignes[2], StringComparison.Ordinal);
    }

    [Fact]
    public void Les_lettres_d_un_nom_non_resolues_ne_laissent_aucune_lettre_dans_le_bloc()
    {
        // Les glyphes portent des noms d'une lettre (D, U, P…) : seuls leur nombre est écrit, jamais leur nom.
        var bloc = Bloc(Empreinte(Type0(NomsDeGlyphes.Lettres, 1, Page("12 345,67"))));

        Assert.Contains("glyphes non résolus 9 ; noms : 9 ; sans nom : non", bloc, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"(?<![A-Za-z])[DUPOTJEANMRCLB](?![A-Za-z])", bloc);
    }

    [Fact]
    public void Une_police_Type3_est_toujours_non_resolue_et_ses_noms_sont_comptes_sans_etre_ecrits()
    {
        var bloc = Bloc(Empreinte(Type3(Page("12"))));

        Assert.Equal("=== polices ===\n" + Helvetica + "\npolice 1 ; famille inconnue ; type Type3 ; ToUnicode non ; glyphes non résolus 2 ; noms : 0 ; sans nom : oui ; rejetés : 0\n", bloc);
    }

    // --- Valeurs pièges : rien d'un montant ne peut être reconstitué depuis le bloc ----------------------------------------------------------------

    private static readonly Regex LigneDeBloc = new(
        @"^(police [0-9]+|Helvetica|Times|Courier|Symbol|ZapfDingbats)( ; famille (avec empattement|sans empattement|chasse fixe|symbole|inconnue))? ; type [A-Za-z0-9/]+ ; ToUnicode (oui|non) ; glyphes non résolus [0-9]+ ; noms : [0-9]+ ; sans nom : (oui|non) ; rejetés : [0-9]+( ; [A-Z][a-z] \([^)]*U\+[0-9A-F]{4,6}–U\+[0-9A-F]{4,6}\) : [0-9]+)*( ; autres classes : [0-9]+)?$",
        RegexOptions.CultureInvariant);

    [Theory]
    [InlineData("12 345,67", "76 543,21")]
    [InlineData("1 234", "4 321")]
    [InlineData("0,5", "5,0")]
    public void Deux_montants_faits_des_memes_chiffres_donnent_un_bloc_identique(string premier, string second)
    {
        var a = Bloc(Empreinte(Type0(NomsDeGlyphes.Absents, 52, Page(premier))));
        var b = Bloc(Empreinte(Type0(NomsDeGlyphes.Absents, 52, Page(second))));

        Assert.Equal(a, b);
    }

    [Fact]
    public void Le_nombre_de_glyphes_distincts_est_la_seule_information_variable_du_bloc_une_fuite_assumee()
    {
        // 9 glyphes distincts pour « 12 345,67 », 3 pour « 99 999,99 » (9, espace, virgule) : le décompte est celui des glyphes distincts, jamais celui des occurrences.
        Assert.Contains("glyphes non résolus 9 ", Bloc(Empreinte(Type0(NomsDeGlyphes.Absents, 1, Page("12 345,67")))), StringComparison.Ordinal);
        Assert.Contains("glyphes non résolus 3 ", Bloc(Empreinte(Type0(NomsDeGlyphes.Absents, 1, Page("99 999,99")))), StringComparison.Ordinal);
        Assert.Contains("glyphes non résolus 3 ", Bloc(Empreinte(Type0(NomsDeGlyphes.Absents, 1, Page("9 9,9 99 999 9")))), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(NomsDeGlyphes.Absents)]
    [InlineData(NomsDeGlyphes.Standard)]
    [InlineData(NomsDeGlyphes.Inconnus)]
    public void Le_bloc_ne_porte_ni_position_ni_ordre_ni_chiffre_hors_alias_type_et_decompte(NomsDeGlyphes noms)
    {
        var empreinte = Empreinte(Type0(noms, 52, Page("12 345,67")));

        var lignes = Bloc(empreinte).Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1).ToArray();
        Assert.NotEmpty(lignes);
        Assert.All(lignes, l => Assert.Matches(LigneDeBloc, l));
        Assert.All(lignes, l => Assert.DoesNotMatch(@"[\[\]{}=]", l));
        // Le corps ne porte aucun chiffre du montant : seuls des jetons {N} et des positions.
        var corps = Regex.Replace(Corps(empreinte).Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(l => !l.StartsWith('#') && !l.StartsWith("===", StringComparison.Ordinal)).Aggregate(string.Empty, (a, l) => a + l + "\n"), @"\[[xy]=-?\d+\]|\{x=-?\d+\.\d y=-?\d+\.\d\}", string.Empty);
        Assert.DoesNotMatch(@"[0-9]", corps.Replace("{N}", string.Empty, StringComparison.Ordinal));
    }

    [Fact]
    public void Controle_positif_les_pdf_a_police_standard_n_ont_qu_une_ligne_de_bloc_sans_glyphe_non_resolu()
    {
        var empreinte = Empreinte(PdfDeTest.PositionneWinAnsi([(40, 700, "Revenu fiscal de référence"), (300, 700, "42 000 €")]));

        Assert.Equal("=== polices ===\n" + Helvetica + "\n", Bloc(empreinte));
    }
}
