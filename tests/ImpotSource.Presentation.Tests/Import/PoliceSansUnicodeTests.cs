using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Tests.Enregistrement;
using static ImpotSource.Presentation.Tests.Import.PdfPoliceSansUnicode;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>
/// Lecture des chiffres écrits avec une police sans table de correspondance vers Unicode (J37, D55). PDF fictifs générés en mémoire : police composite Type0 / Identity-H intégrée, sans ToUnicode, dont
/// le texte extrait par PdfPig est le <b>numéro de glyphe</b> (caractère de contrôle, ou pire, chiffre imprimable faux) ; le repli lit le nom du glyphe dans le programme de police. Rien n'est deviné :
/// un glyphe sans nom standard devient U+FFFD et la page est signalée.
/// </summary>
public sealed class PoliceSansUnicodeTests
{
    private const char Inconnu = '�';

    private static Element[] Page(string montant = "12 345,67", int page = 1) => [new(40, 700, "Total", false, page), new(120, 700, montant, true, page)];

    private static string[] Textes(IEnumerable<MotPositionne> mots) => mots.Select(m => m.Texte).ToArray();

    [Theory]
    [InlineData(1)]
    [InlineData(52)]
    public void Les_chiffres_d_une_police_Type0_sans_ToUnicode_sont_lus_par_le_nom_du_glyphe(int decalage)
    {
        // decalage 1 : codes de contrôle (« ?? » dans l'empreinte) ; 52 : le zéro porte le code du « 4 », le texte brut de PdfPig serait faux mais plausible.
        var mots = ExtracteurPdf.ExtraireMots(Type0(NomsDeGlyphes.Standard, decalage, Page()));

        Assert.Equal(["Total", "12", "345,67"], Textes(mots));
    }

    [Fact]
    public void Sans_nom_de_glyphe_chaque_glyphe_est_explicitement_non_resolu_et_jamais_un_faux_chiffre()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(NomsDeGlyphes.Absents, 52, Page()));

        Assert.Equal(["Total", new string(Inconnu, "12 345,67".Length)], Textes(extraction.Mots));
        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
        Assert.DoesNotContain(extraction.Mots, m => m.Texte.Any(char.IsAsciiDigit) && m.Texte != "Total");
    }

    [Fact]
    public void Des_noms_de_glyphe_hors_liste_standard_ne_sont_pas_devines()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(NomsDeGlyphes.Inconnus, 1, Page("1 234")));

        Assert.Equal(["Total", new string(Inconnu, "1 234".Length)], Textes(extraction.Mots));
        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Un_codage_simple_a_noms_inconnus_n_est_pas_lu_non_plus()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(SimpleDifferencesInconnues(Page("1 234")));

        Assert.Equal(["Total", new string(Inconnu, "1 234".Length)], Textes(extraction.Mots));
        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Le_diagnostic_est_donne_page_par_page()
    {
        // Page 1 : libellé seul en police standard ; page 2 : montant en police sans correspondance et sans nom.
        Element[] elements = [new(40, 700, "Page claire", false, 1), .. Page("500", 2)];

        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(NomsDeGlyphes.Absents, 1, elements));

        Assert.Equal([2], extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Controle_positif_une_police_standard_ne_donne_aucun_glyphe_non_resolu()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(NomsDeGlyphes.Standard, 1, new Element(40, 700, "Total", false), new Element(120, 700, "12 345,67", false)));

        Assert.Equal(["Total", "12", "345,67"], Textes(extraction.Mots));
        Assert.Empty(extraction.PagesGlyphesNonResolus);
    }

    [Theory]
    [InlineData("declaration-2025-marque-wingdings.pdf")]
    [InlineData("declaration-2025-marque-zapf.pdf")]
    [InlineData("declaration-2025-pdf-reel.pdf")]
    public void Garde_les_polices_de_pictogrammes_et_les_pdf_fictifs_versionnes_ne_sont_pas_touches_par_le_repli(string nom)
    {
        // Une police TrueType symbolique sans ToUnicode ni codage (Wingdings) rend légitimement le code du glyphe comme caractère (D36) : le repli ne doit pas la prendre pour un glyphe non résolu
        // (régression observée avant la restriction des polices simples aux codes nommés par /Differences).
        var octets = File.ReadAllBytes(Path.Combine(DossierTemporaire.RacineDuDepot(), "tests", "ImpotSource.Presentation.Tests", "Import", "PdfFictifs", nom));

        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(octets);

        Assert.Empty(extraction.PagesGlyphesNonResolus);
        Assert.DoesNotContain(extraction.Mots, m => m.Texte.Contains('\uFFFD', StringComparison.Ordinal));
    }

    // --- Échec fermé (retour de revue) : en cas de doute, le glyphe est non résolu, jamais le code brut ------------------------------------------

    private static string[] Inconnus(string montant) => ["Total", new string(Inconnu, montant.Length)];

    [Fact]
    public void Un_dictionnaire_de_police_direct_non_reference_est_non_resolu_meme_avec_des_noms_standard()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(Direct: true), Page("1 234")));

        Assert.Equal(Inconnus("1 234"), Textes(extraction.Mots));
        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Un_codage_de_police_composite_en_flux_n_est_pas_lu_par_les_noms()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(EncodingEnFlux: true), Page("1 234")));

        Assert.Equal(Inconnus("1 234"), Textes(extraction.Mots));
        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Un_codage_nomme_autre_qu_Identity_n_est_pas_lu_par_les_noms()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(Encoding: "/UniJIS-UCS2-H"), Page("1 234")));

        Assert.Equal(Inconnus("1 234"), Textes(extraction.Mots));
        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Une_CIDToGIDMap_en_flux_n_est_pas_lue_par_les_noms()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(CidToGid: 2), Page("1 234")));

        Assert.Equal(Inconnus("1 234"), Textes(extraction.Mots));
        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Une_ToUnicode_partielle_resout_les_codes_couverts_et_laisse_les_autres_non_resolus()
    {
        // La ToUnicode couvre la virgule et l'espace, pas les chiffres : PdfPig rend le code brut des chiffres (constat), le repli les marque non résolus ; les noms sont absents.
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(Noms: NomsDeGlyphes.Absents, ToUnicodePartiel: true), new Element(40, 700, "1,5", true)));

        Assert.Equal(["\uFFFD,\uFFFD"], Textes(extraction.Mots));
        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Une_police_Type3_n_est_jamais_resolue_meme_avec_des_noms_standard()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type3(Page("12")));

        Assert.Equal(Inconnus("12"), Textes(extraction.Mots));
        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Une_police_simple_symbolique_sans_codage_hors_pictogrammes_est_non_resolue()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(SimpleSymbolique(Page("12")));

        Assert.Equal(Inconnus("12"), Textes(extraction.Mots));
        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Une_police_composite_de_pictogrammes_sans_ToUnicode_garde_son_texte_brut_comme_avant_pour_la_marque_de_case_de_D36()
    {
        // Effet sur la déclaration : la détection par le nom (D36) exempte la police du repli, le caractère de PdfPig est conservé.
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(Noms: NomsDeGlyphes.Absents, Nom: "ABCDEF+ZapfDingbats"), new Element(40, 700, "12", true)));

        Assert.DoesNotContain(extraction.Mots, m => m.Texte.Contains(Inconnu, StringComparison.Ordinal));
        Assert.Empty(extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Une_lettre_resolue_et_une_lettre_non_resolue_dans_un_meme_mot_donnent_un_mot_a_glyphe_non_resolu()
    {
        // « 1 » en police standard collé à « 2 » écrit en police sans correspondance : un seul mot, « 1 » puis U+FFFD.
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(Noms: NomsDeGlyphes.Absents), new Element(40, 700, "1", false), new Element(45.01, 700, "2", true)));

        Assert.Equal(["1" + Inconnu], Textes(extraction.Mots));
        Assert.Equal([1], extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Le_refus_de_bout_en_bout_va_de_l_extraction_au_moteur_et_se_limite_aux_pages_utiles()
    {
        // Page 2 seule porte des chiffres non résolus.
        Element[] elements = [new(40, 700, "Page claire", false, 1), .. Page("500", 2)];
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(Noms: NomsDeGlyphes.Absents), elements));
        var descripteur = ImpotSource.Presentation.Tests.Import.Lecture.DocumentDemo.Descripteur();

        Assert.Equal(MotifImport.GlyphesIllisibles, MoteurLecture.Lire(extraction, [descripteur]).Motif);
        Assert.Equal(MotifImport.GlyphesIllisibles, MoteurLecture.Lire(extraction, [descripteur], new HashSet<int> { 2 }).Motif);
        Assert.Equal(MotifImport.DocumentNonReconnu, MoteurLecture.Lire(extraction, [descripteur], new HashSet<int> { 1 }).Motif);
    }

    // --- Anti-hostile : plafonds, programme illisible --------------------------------------------------------------------------------------------

    [Fact]
    public void Un_programme_de_police_tronque_ne_donne_aucun_nom_et_aucune_exception()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(TtfTronque: true), Page("1 234")));

        Assert.Equal(Inconnus("1 234"), Textes(extraction.Mots));
    }

    [Fact]
    public void Un_programme_de_police_hors_plafond_est_refuse_avec_un_message_fixe()
    {
        var e = Assert.Throws<ImportException>(() => ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(TtfGeant: true), Page("1 234"))));

        Assert.Equal(MotifImport.AnalyseImpossible, e.Motif);
        Assert.DoesNotContain("PoliceFictive", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_nombre_aberrant_de_polices_est_refuse_avec_un_message_fixe_et_le_plafond_est_admis()
    {
        Assert.NotEmpty(ExtracteurPdf.ExtraireMots(PlusieursPolices(PolicesDocument.MaxPolices)));

        var e = Assert.Throws<ImportException>(() => ExtracteurPdf.ExtraireMots(PlusieursPolices(PolicesDocument.MaxPolices + 1)));

        Assert.Equal(MotifImport.AnalyseImpossible, e.Motif);
    }

    [Fact]
    public void Une_correspondance_qui_leve_une_exception_est_une_correspondance_absente()
    {
        var image = PolicesDocument.ImageDesCorrespondances(c => c == 3 ? throw new InvalidOperationException("secret") : (c == 5 ? "x" : (c == 7 ? "xy" : null)), 10);

        // Seules les traductions d'un seul caractère sont mémorisées, une bascule par unité UTF-16 (8 Kio pour 65 536 codes).
        Assert.Equal(65536, image.Length);
        Assert.True(image['x']);
        Assert.False(image[3]);
        Assert.False(image[7]);
    }

    [Fact]
    public void Une_image_ne_memorise_que_les_traductions_d_un_caractere()
    {
        var image = PolicesDocument.ImageDesCorrespondances(c => c == 0 ? "a" : (c == 1 ? "bc" : "d"), 3);

        Assert.True(image['a']);
        Assert.True(image['d']);
        Assert.False(image['b']);
        Assert.False(image['c']);
    }

    [Fact]
    public void Une_traduction_qui_leve_toujours_une_exception_arrete_le_calcul_apres_256_exceptions_et_laisse_tout_non_resolu()
    {
        var appels = 0;

        var image = PolicesDocument.ImageDesCorrespondances(_ =>
        {
            appels++;
            throw new InvalidOperationException("secret");
        }, 0x10000);

        Assert.True(appels <= PolicesDocument.MaxExceptions + 1, "appels : " + appels);
        Assert.DoesNotContain(true, image.Cast<bool>());
    }

    [Fact]
    public void Une_image_acceptant_toute_la_plage_tient_dans_un_tableau_de_bits()
    {
        var image = PolicesDocument.ImageDesCorrespondances(c => ((char)c).ToString(), 0x10000);

        Assert.Equal(0x10000, image.Length);
        Assert.True(image['5']);
    }

    [Fact]
    public void Une_ToUnicode_couvrant_toute_la_plage_est_lue_en_temps_et_memoire_bornes()
    {
        var chrono = System.Diagnostics.Stopwatch.StartNew();

        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(Type0(new OptionsType0(ToUnicodeTotal: true), Page("1 234")));

        Assert.True(chrono.Elapsed < TimeSpan.FromSeconds(20), "durée : " + chrono.Elapsed);
        Assert.Empty(extraction.PagesGlyphesNonResolus);
    }

    [Fact]
    public void Les_noms_sont_plafonnes_et_le_debordement_est_compte_sans_etre_stocke()
    {
        var noms = new HashSet<string>();
        var debordement = 0;

        for (var i = 0; i < PolicesDocument.MaxNoms + 10; i++)
        {
            PolicesDocument.CompterNom(noms, ref debordement, "n" + i);
        }

        Assert.Equal(PolicesDocument.MaxNoms, noms.Count);
        Assert.Equal(10, debordement);
    }

    [Fact]
    public void Les_chiffres_lus_par_repli_sont_dans_la_police_des_mots_positionnes()
    {
        var mots = ExtracteurPdf.ExtraireMots(Type0(NomsDeGlyphes.Standard, 1, Page()));

        Assert.Equal("ABCDEF+PoliceFictive", mots.Single(m => m.Texte == "12").Police);
    }
}

/// <summary>Table des noms de glyphe standard du repli (D55) : seulement ce qui sert à lire un nombre.</summary>
public sealed class NomsGlyphesStandardTests
{
    [Theory]
    [InlineData("zero", "0")]
    [InlineData("one", "1")]
    [InlineData("two", "2")]
    [InlineData("three", "3")]
    [InlineData("four", "4")]
    [InlineData("five", "5")]
    [InlineData("six", "6")]
    [InlineData("seven", "7")]
    [InlineData("eight", "8")]
    [InlineData("nine", "9")]
    [InlineData("comma", ",")]
    [InlineData("period", ".")]
    [InlineData("space", " ")]
    [InlineData("hyphen", "-")]
    [InlineData("minus", "−")]
    [InlineData("Euro", "€")]
    public void Les_noms_standard_donnent_leur_caractere(string nom, string attendu)
    {
        Assert.True(NomsGlyphesStandard.TryValeur(nom, out var valeur));
        Assert.Equal(attendu, valeur);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("g01")]
    [InlineData("Zero")]
    [InlineData("uni0031")]
    [InlineData("A")]
    [InlineData("zero ")]
    [InlineData("onesuperior")]
    [InlineData("euro")]
    [InlineData("dollar")]
    public void Un_autre_nom_n_est_pas_devine(string? nom) => Assert.False(NomsGlyphesStandard.TryValeur(nom, out _));
}
