using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Empreinte;

namespace ImpotSource.Presentation.Tests.Import.Empreinte;

/// <summary>Format 5 de l'empreinte (D34, D36, D37, D54, D55) : en-tête fixe, une section par page, une ligne par ligne extraite, aucun nom de fichier ni date.</summary>
public class FormatEmpreinteTests
{
    private static SegmentPositionne S(int x, string texte) => new(x, texte);

    private static ExtractionPositionnee Extraction(params PagePositionnee[] pages) => new(pages, false);

    [Fact]
    public void L_en_tete_est_fixe_et_rappelle_la_version_le_format_et_la_legende()
    {
        var lignes = FormatEmpreinte.Produire(Extraction(), "9.8.7").Split('\n');

        Assert.Equal("# Empreinte anonymisée ImpotSource 9.8.7 (format 6)", lignes[0]);
        Assert.All(lignes.Take(12), l => Assert.StartsWith("#", l, StringComparison.Ordinal));
        var legende = string.Join("\n", lignes.Take(12));
        Assert.Contains("{N}", legende, StringComparison.Ordinal);
        Assert.Contains("codes numériques de la liasse", legende, StringComparison.Ordinal);
        Assert.Contains("tout PDF", legende, StringComparison.Ordinal);
        Assert.Contains("X", legende, StringComparison.Ordinal);
        Assert.Contains("{U+XXXX}", legende, StringComparison.Ordinal);
        Assert.Contains("[y=NNN]", legende, StringComparison.Ordinal);
        Assert.Contains("[x=NNN]", legende, StringComparison.Ordinal);
        Assert.Contains("points PDF arrondis", legende, StringComparison.Ordinal);
        Assert.Contains("situation de famille", legende, StringComparison.Ordinal);
        Assert.Contains("oui/non", legende, StringComparison.Ordinal);
        Assert.Contains("parent isolé", legende, StringComparison.Ordinal);
        Assert.Contains("résidence alternée", legende, StringComparison.Ordinal);
        Assert.Contains("initiales", legende, StringComparison.Ordinal);
        Assert.DoesNotContain("nombre de chiffres", legende, StringComparison.Ordinal);
        Assert.DoesNotContain("remplacés par 9", legende, StringComparison.Ordinal);
        Assert.Contains("largeur d'un nombre", legende, StringComparison.Ordinal);
        Assert.Contains("largeur", legende, StringComparison.Ordinal);
        Assert.Contains("nom identique à un mot admis", legende, StringComparison.Ordinal);
        Assert.Contains("codes de case alphanumériques", legende, StringComparison.Ordinal);
        Assert.Contains("nom « Parent »", legende, StringComparison.Ordinal);
        Assert.Contains("{police=Alias}", legende, StringComparison.Ordinal);
        Assert.DoesNotContain("{police=Nom}", legende, StringComparison.Ordinal);
        Assert.Contains("bloc « Polices »", legende, StringComparison.Ordinal);
        Assert.Contains("aucune séquence de glyphes", legende, StringComparison.Ordinal);
        Assert.Contains("{x=NNN.N y=NNN.N}", legende, StringComparison.Ordinal);
        Assert.Contains("Relisez et retouchez", legende, StringComparison.Ordinal);
        Assert.Contains("Aucun nom de fichier, aucune métadonnée du PDF, aucune date de génération.", legende, StringComparison.Ordinal);
    }

    [Fact]
    public void Chaque_page_a_son_titre_et_chaque_ligne_ses_positions_et_son_texte_anonymise()
    {
        var texte = FormatEmpreinte.Produire(Extraction(
            new PagePositionnee(1, [new LignePositionnee(800, [S(40, "Dupont Jean")]), new LignePositionnee(786, [S(40, "1AJ Salaires - Déclarant 1"), S(300, "12 345")])]),
            new PagePositionnee(2, [new LignePositionnee(5, [S(7, "1BJ")])])), "1.0.0");

        var corps = texte.Split('\n').Where(l => !l.StartsWith('#')).ToArray();
        Assert.Equal(
            ["=== page 1 ===", "[y=800] [x=040] X X", "[y=786] [x=040] 1AJ Salaires - Déclarant {N} [x=300] {N}", "=== page 2 ===", "[y=005] [x=007] 1BJ", string.Empty],
            corps);
    }

    [Fact]
    public void Les_espaces_speciales_au_niveau_ligne_sont_visibles_y_compris_U_202F()
    {
        var u202f = char.ConvertFromUtf32(0x202F);
        var u00a0 = char.ConvertFromUtf32(0x00A0);
        var texte = FormatEmpreinte.Produire(Extraction(new PagePositionnee(1, [new LignePositionnee(100, [S(10, "1AJ 12" + u00a0 + "345 4" + u202f + "567")])])), "1.0.0");

        Assert.Contains("[y=100] [x=010] 1AJ {N}", texte, StringComparison.Ordinal);
        Assert.DoesNotContain(u202f, texte, StringComparison.Ordinal);
        Assert.DoesNotContain(u00a0, texte, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_extraction_tronquee_porte_une_mention_de_troncature_avec_le_plafond()
    {
        var texte = FormatEmpreinte.Produire(new ExtractionPositionnee([new PagePositionnee(1, [new LignePositionnee(1, [S(1, "x")])])], true), "1.0.0");

        Assert.Contains("=== tronqué : plafond de 20000 lignes atteint ===", texte, StringComparison.Ordinal);
        Assert.Equal(20_000, FormatEmpreinte.MaxLignes);
    }

    [Fact]
    public void Aucune_mention_de_troncature_sans_depassement_et_la_sortie_est_deterministe()
    {
        var extraction = Extraction(new PagePositionnee(1, [new LignePositionnee(1, [S(1, "x")])]));

        var a = FormatEmpreinte.Produire(extraction, "1.0.0");

        Assert.DoesNotContain("tronqué", a.Split('\n').Skip(8), StringComparer.Ordinal);
        Assert.Equal(a, FormatEmpreinte.Produire(extraction, "1.0.0"));
    }

    [Fact]
    public void L_en_tete_ne_contient_ni_nom_de_fichier_ni_date_ni_extension_de_fichier()
    {
        var entete = string.Join("\n", FormatEmpreinte.Produire(Extraction(), "1.0.0").Split('\n').Where(l => l.StartsWith('#')));

        Assert.DoesNotContain(".pdf", entete, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotMatch(@"\d{4}-\d{2}-\d{2}|\d{2}/\d{2}/\d{4}", entete);
    }

    // --- Symboles isolés et police (D36, format 2) ---------------------------------------------------------------------------------------------------

    private static string Ligne(string texte, string? alias, string? police = "ABCDEF+PoliceFictive") => Assert.Single(
        FormatEmpreinte.Produire(Extraction(new PagePositionnee(2, [new LignePositionnee(780, [new SegmentPositionne(147, texte, police, null, null, alias)])])), "1.0.0").Split('\n'), l => l.StartsWith("[y=", StringComparison.Ordinal));

    [Theory]
    [InlineData("\u2713", "Helvetica", "[y=780] [x=147] {U+2713} {police=Helvetica}")]
    [InlineData("\u25A0", "ZapfDingbats", "[y=780] [x=147] {U+25A0} {police=ZapfDingbats}")]
    [InlineData("\U0001F5F8", "police 1", "[y=780] [x=147] {U+1F5F8} {police=police 1}")]
    [InlineData("\uF0FC", "police 2", "[y=780] [x=147] {U+F0FC} {police=police 2}")]
    public void Un_symbole_isole_est_ecrit_en_point_de_code_avec_l_alias_de_sa_police(string texte, string alias, string attendu) => Assert.Equal(attendu, Ligne(texte, alias));

    [Fact]
    public void Un_symbole_en_police_de_pictogrammes_reste_ecrit_en_point_de_code_meme_si_c_est_une_lettre()
    {
        // La décision se prend sur le nom de la police du PDF (D36), l'alias seul est écrit (D55).
        Assert.Equal("[y=780] [x=147] {U+00FC} {police=police 3}", Ligne("\u00FC", "police 3", "ABCDEF+ZapfDingbats"));
    }

    [Theory]
    [InlineData("x", "Helvetica", "[y=780] [x=147] X {police=Helvetica}")]
    [InlineData("X", "police 1", "[y=780] [x=147] X {police=police 1}")]
    [InlineData("M", "police 12", "[y=780] [x=147] M {police=police 12}")]
    [InlineData("M", null, "[y=780] [x=147] M {police=police ?}")]
    [InlineData("\u00E9", null, "[y=780] [x=147] X {police=police ?}")]
    [InlineData("\u00C9", "Helvetica", "[y=780] [x=147] X {police=Helvetica}")]
    [InlineData("\u00C7", "Helvetica", "[y=780] [x=147] Ç {police=Helvetica}")]
    public void Une_lettre_isolee_suit_la_regle_de_D34_et_porte_l_alias_de_sa_police(string texte, string? alias, string attendu) => Assert.Equal(attendu, Ligne(texte, alias));

    [Fact]
    public void Un_chiffre_isole_devient_le_jeton_N_sans_police() => Assert.Equal("[y=780] [x=147] {N}", Ligne("4", "ZapfDingbats"));

    [Fact]
    public void Un_segment_de_plusieurs_caracteres_ou_une_espace_speciale_seule_n_ont_pas_de_police()
    {
        Assert.Equal("[y=780] [x=147] 1AJ", Ligne("1AJ", "Helvetica"));
        Assert.Equal("[y=780] [x=147] {U+00A0}", Ligne("\u00A0", "Helvetica"));
        Assert.Equal("[y=780] [x=147] ??", Ligne("\u2713\u2713", "Helvetica"));
    }

    [Theory]
    [InlineData("ABCDEF+Evil{police=x}\nname")]
    [InlineData("NomQuelconque")]
    [InlineData("ABCDEF+PoliceA-Bold")]
    [InlineData(null)]
    public void Le_nom_de_police_du_pdf_n_est_jamais_ecrit_seul_l_alias_l_est(string? nom)
    {
        var ligne = Ligne("\u2713", "police 1", nom);

        Assert.Equal("[y=780] [x=147] {U+2713} {police=police 1}", ligne);
        Assert.DoesNotContain("Evil", ligne, StringComparison.Ordinal);
        Assert.DoesNotContain(nom?.Split('+')[^1] ?? "\0", ligne, StringComparison.Ordinal);
    }

    // --- Bloc « Polices » (D55, format 6) ----------------------------------------------------------------------------------------------------------

    private static string Bloc(params PoliceUtilisee[] polices)
    {
        var texte = FormatEmpreinte.Produire(new ExtractionPositionnee([new PagePositionnee(1, [new LignePositionnee(780, [S(40, "Total")])])], false, polices), "1.0.0");
        var i = texte.IndexOf("=== polices ===", StringComparison.Ordinal);
        Assert.True(i >= 0, "bloc « Polices » absent");
        return texte[i..];
    }

    [Fact]
    public void Le_bloc_Polices_decrit_chaque_police_sans_sequence_de_glyphes()
    {
        var bloc = Bloc(
            new PoliceUtilisee("Helvetica", null, "Type1", false, 0, 0, false),
            new PoliceUtilisee("police 1", "symbole", "Type0/CIDFontType2", false, 9, 0, true),
            new PoliceUtilisee("police 2", "sans empattement", "TrueType", true, 4, 2, false));

        Assert.Equal(
            "=== polices ===\n"
            + "Helvetica ; type Type1 ; ToUnicode non ; glyphes non résolus 0 ; noms : 0 ; sans nom : non ; rejetés : 0\n"
            + "police 1 ; famille symbole ; type Type0/CIDFontType2 ; ToUnicode non ; glyphes non résolus 9 ; noms : 0 ; sans nom : oui ; rejetés : 0\n"
            + "police 2 ; famille sans empattement ; type TrueType ; ToUnicode oui ; glyphes non résolus 4 ; noms : 2 ; sans nom : non ; rejetés : 0\n",
            bloc);
    }

    [Fact]
    public void Le_bloc_Polices_vient_apres_les_pages_et_apres_la_mention_de_troncature()
    {
        var texte = FormatEmpreinte.Produire(new ExtractionPositionnee([new PagePositionnee(1, [new LignePositionnee(780, [S(40, "Total")])])], true, [new PoliceUtilisee("Helvetica", null, "Type1", false, 0, 0, false)]), "1.0.0");

        Assert.True(texte.IndexOf("=== page 1 ===", StringComparison.Ordinal) < texte.IndexOf("=== tronqué", StringComparison.Ordinal));
        Assert.True(texte.IndexOf("=== tronqué", StringComparison.Ordinal) < texte.IndexOf("=== polices ===", StringComparison.Ordinal));
    }

    [Fact]
    public void Sans_liste_de_polices_aucun_bloc_n_est_ecrit()
    {
        Assert.DoesNotContain("=== polices ===", FormatEmpreinte.Produire(Extraction(new PagePositionnee(1, [new LignePositionnee(780, [S(40, "Total")])])), "1.0.0"), StringComparison.Ordinal);
    }

    // --- Position du glyphe (D37, format 3) ----------------------------------------------------------------------------------------------------------

    private static string LigneDe(int page, SegmentPositionne segment) => Assert.Single(
        FormatEmpreinte.Produire(Extraction(new PagePositionnee(page, [new LignePositionnee(778, [segment])])), "1.0.0").Split('\n'), l => l.StartsWith("[y=", StringComparison.Ordinal));

    [Fact]
    public void Une_lettre_de_case_en_fin_de_segment_pointille_porte_la_position_de_son_glyphe_au_dixieme()
    {
        Assert.EndsWith(" {x=157.0 y=777.6}", LigneDe(2, new SegmentPositionne(37, "Enfants . . . . F", "DaxPro", 157.04, 777.64)), StringComparison.Ordinal);
        Assert.EndsWith(" {x=293.5 y=777.7}", LigneDe(1, new SegmentPositionne(177, "Mots ........ C", null, 293.46, 777.66)), StringComparison.Ordinal);
        Assert.EndsWith(" {x=157.0 y=777.0}", LigneDe(2, new SegmentPositionne(37, "Mots \u2026 M", null, 157, 777)), StringComparison.Ordinal);
    }

    [Fact]
    public void Un_segment_d_un_seul_caractere_visible_porte_la_position_de_son_glyphe()
    {
        Assert.Equal("[y=778] [x=147] {U+2713} {police=Helvetica} {x=147.0 y=780.4}", LigneDe(2, new SegmentPositionne(147, "\u2713", "Helvetica", 147.0, 780.4, "Helvetica")));
        Assert.Equal("[y=778] [x=147] X {police=Helvetica} {x=147.0 y=780.4}", LigneDe(2, new SegmentPositionne(147, "X", "Helvetica", 147.0, 780.4, "Helvetica")));
    }

    [Fact]
    public void Un_chiffre_isole_ne_porte_aucune_position_de_glyphe()
    {
        Assert.Equal("[y=778] [x=557] {N}", LigneDe(2, new SegmentPositionne(557, "3", "Helvetica", 557.2, 709.4)));
    }

    [Theory]
    [InlineData("Salaires")]
    [InlineData("12345")]
    [InlineData("Dupont J")]
    [InlineData("Dupont . . . Jean")]
    [InlineData("1AJ")]
    public void Un_mot_de_libelle_ou_de_saisie_de_plusieurs_caracteres_ne_recoit_pas_de_position(string texte)
    {
        var ligne = LigneDe(2, new SegmentPositionne(40, texte, "Helvetica", 99.9, 88.8));

        Assert.DoesNotContain("{x=", ligne, StringComparison.Ordinal);
        Assert.DoesNotContain("99.9", ligne, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_positions_de_glyphe_ne_concernent_que_les_pages_1_et_2()
    {
        Assert.DoesNotContain("{x=", LigneDe(3, new SegmentPositionne(147, "\u2713", "Helvetica", 147.0, 780.4, "Helvetica")), StringComparison.Ordinal);
        Assert.DoesNotContain("{x=", LigneDe(3, new SegmentPositionne(37, "Enfants . . . F", null, 157.0, 777.0)), StringComparison.Ordinal);
        Assert.Contains("{x=", LigneDe(1, new SegmentPositionne(147, "\u2713", "Helvetica", 147.0, 780.4, "Helvetica")), StringComparison.Ordinal);
    }

    [Fact]
    public void Un_segment_sans_position_de_glyphe_n_en_porte_pas()
    {
        Assert.DoesNotContain("{x=", LigneDe(2, new SegmentPositionne(37, "Enfants . . . F")), StringComparison.Ordinal);
    }

    [Fact]
    public void La_position_est_ecrite_en_culture_invariante()
    {
        var courante = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("fr-FR");
            Assert.EndsWith(" {x=157.5 y=777.6}", LigneDe(2, new SegmentPositionne(37, "Enfants . . . F", null, 157.5, 777.6)), StringComparison.Ordinal);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = courante;
        }
    }
}
