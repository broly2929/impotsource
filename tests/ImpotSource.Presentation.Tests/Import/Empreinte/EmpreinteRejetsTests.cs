using System.Text;
using System.Text.RegularExpressions;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Import.Pdf;
using static ImpotSource.Presentation.Tests.Import.PdfPoliceSansUnicode;

namespace ImpotSource.Presentation.Tests.Import.Empreinte;

/// <summary>
/// Empreinte format 6 (J53, étape 3 ; D54, D55) : au bloc « Polices », par police, le nombre de caractères <b>rejetés</b> (rendus « ? » dans le corps) et leurs <b>classes</b> (catégorie générale Unicode et bloc, avec les
/// bornes publiques du bloc) ; jamais la séquence, jamais l'ordre, jamais un point de code exact, jamais un compte par caractère. PDF fictifs générés en mémoire : police Type3 à ToUnicode en zone d'usage privé.
/// </summary>
public sealed class EmpreinteRejetsTests
{
    private const string BlocPrive = "Co (zone d'usage privé U+E000–U+F8FF)";

    private static byte[] PdfPua(string montant) => Type0(
        new OptionsType0(NomsDeGlyphes.Standard, 1),
        [new Element(40, 700, "Total", false), .. EnPua(Nombre(120, 700, montant).Elements)]);

    private static string Empreinte(byte[] pdf) => GenerateurEmpreinte.Produire(pdf, "0.0.0");

    private static string Bloc(string empreinte) => empreinte[empreinte.IndexOf("=== polices ===", StringComparison.Ordinal)..];

    private static string Corps(string empreinte) => empreinte[..empreinte.IndexOf("=== polices ===", StringComparison.Ordinal)];

    private static string BlocDeFormat(params PoliceUtilisee[] polices)
    {
        var texte = FormatEmpreinte.Produire(new ExtractionPositionnee([new PagePositionnee(1, [new LignePositionnee(780, [new SegmentPositionne(40, "Total")])])], false, polices), "1.0.0");
        return Bloc(texte);
    }

    // --- Format du bloc ----------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Le_bloc_donne_le_nombre_de_caracteres_rejetes_puis_une_ligne_par_classe_triee_par_bloc_et_categorie()
    {
        var bloc = BlocDeFormat(new PoliceUtilisee(
            "police 1", "symbole", "Type3", true, 0, 0, false,
            [new ClasseRejetee("Co", "zone d'usage privé", 0xE000, 0xF8FF, 1200), new ClasseRejetee("Cc", "latin de base", 0x0000, 0x007F, 34)]));

        Assert.Equal(
            "=== polices ===\npolice 1 ; famille symbole ; type Type3 ; ToUnicode oui ; glyphes non résolus 0 ; noms : 0 ; sans nom : non ; rejetés : 1234"
            + " ; Cc (latin de base U+0000–U+007F) : 34 ; " + BlocPrive + " : 1200\n",
            bloc);
    }

    [Fact]
    public void Les_caracteres_rejetes_hors_des_classes_bornees_sont_comptes_dans_le_total_et_en_autres_classes()
    {
        var bloc = BlocDeFormat(new PoliceUtilisee("police 1", null, "Type3", true, 0, 0, false, [new ClasseRejetee("So", "symboles divers", 0x2600, 0x26FF, 3)], 5));

        Assert.Contains("sans nom : non ; rejetés : 8 ; So (symboles divers U+2600–U+26FF) : 3 ; autres classes : 5\n", bloc, StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_rejet_la_ligne_se_termine_par_zero()
    {
        var bloc = BlocDeFormat(new PoliceUtilisee("Helvetica", null, "Type1", false, 0, 0, false));

        Assert.Equal("=== polices ===\nHelvetica ; type Type1 ; ToUnicode non ; glyphes non résolus 0 ; noms : 0 ; sans nom : non ; rejetés : 0\n", bloc);
    }

    [Fact]
    public void L_en_tete_et_ses_commentaires_decrivent_le_format_6_et_ce_que_le_bloc_revele()
    {
        var texte = FormatEmpreinte.Produire(new ExtractionPositionnee([new PagePositionnee(1, [new LignePositionnee(780, [new SegmentPositionne(40, "Total")])])], false, []), "1.0.0");

        Assert.StartsWith("# Empreinte anonymisée ImpotSource 1.0.0 (format 6)\n", texte, StringComparison.Ordinal);
        Assert.Contains("caractères rejetés", texte, StringComparison.Ordinal);
        Assert.Contains("jamais un point de code exact", texte, StringComparison.Ordinal);
    }

    // --- Reproduction : chiffres envoyés en zone d'usage privé -------------------------------------------------------------------------------------

    [Fact]
    public void Des_chiffres_envoyes_en_zone_d_usage_privee_sortent_en_point_d_interrogation_et_le_bloc_dit_combien_et_ou()
    {
        var empreinte = Empreinte(PdfPua("12 345,67"));

        // Le corps : un « ? » par chiffre (sept), la virgule et l'espace fine sont lues.
        Assert.Contains("??{U+202F}???,??", Corps(empreinte), StringComparison.Ordinal);
        Assert.Contains(
            "police 1 ; famille inconnue ; type Type3 ; ToUnicode oui ; glyphes non résolus 0 ; noms : 0 ; sans nom : non ; rejetés : 7 ; " + BlocPrive + " : 7\n",
            Bloc(empreinte),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Le_trait_d_union_et_les_parentheses_envoyes_en_zone_privee_sont_comptes_avec_les_chiffres_sans_les_distinguer()
    {
        var bloc = Bloc(Empreinte(PdfPua("(1-2)+3")));

        Assert.Contains("rejetés : 7 ; " + BlocPrive + " : 7\n", bloc, StringComparison.Ordinal);
    }

    // --- Ce que le bloc ne révèle pas ----------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("12 345,67", "98 765,43")]
    [InlineData("1(2)+3", "+3)(21")]
    [InlineData("5", "0")]
    public void Deux_documents_aux_memes_formes_mais_aux_chiffres_et_a_l_ordre_differents_donnent_le_meme_bloc(string premier, string second)
    {
        Assert.Equal(Bloc(Empreinte(PdfPua(premier))), Bloc(Empreinte(PdfPua(second))));
    }

    [Fact]
    public void Le_nombre_de_caracteres_rejetes_est_la_fuite_assumee_il_varie_avec_la_longueur_du_nombre()
    {
        Assert.Contains("rejetés : 2 ;", Bloc(Empreinte(PdfPua("12"))), StringComparison.Ordinal);
        Assert.Contains("rejetés : 3 ;", Bloc(Empreinte(PdfPua("123"))), StringComparison.Ordinal);
    }

    [Fact]
    public void Aucun_point_de_code_exact_n_apparait_au_bloc_seules_les_bornes_publiques_du_bloc_Unicode()
    {
        var bloc = Bloc(Empreinte(PdfPua("0123456789 (-+)")));

        var points = Regex.Matches(bloc, @"U\+[0-9A-F]{4,6}", RegexOptions.CultureInvariant).Select(m => m.Value).Distinct().Order().ToArray();
        Assert.Equal(["U+E000", "U+F8FF"], points);
        foreach (var interdit in new[] { "F73", "F02", "FFFD" })
        {
            Assert.DoesNotContain(interdit, bloc, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Un_glyphe_non_resolu_n_est_pas_un_caractere_rejete_il_a_deja_son_compte_distinct()
    {
        var bloc = Bloc(Empreinte(Type0(NomsDeGlyphes.Absents, 52, new Element(40, 700, "Total", false), new Element(120, 700, "12 345,67", true))));

        Assert.Contains("glyphes non résolus 9 ; noms : 0 ; sans nom : oui ; rejetés : 0\n", bloc, StringComparison.Ordinal);
    }

    [Fact]
    public void La_normalisation_NFKC_ne_donne_aucune_correspondance_pour_la_zone_d_usage_privee_et_n_est_pas_appliquee()
    {
        // Constat (J53, étape 3) : la zone d'usage privé n'a aucune décomposition de compatibilité ; une correspondance « zone privée vers chiffres » serait une devinette, jamais appliquée en lecture.
        foreach (var point in new[] { 0xF730, 0xF735, 0xF739, 0xF028, 0xF029, 0xF02B, 0xF02D })
        {
            var texte = char.ConvertFromUtf32(point);
            Assert.Equal(texte, texte.Normalize(NormalizationForm.FormKC));
        }
    }

    // --- Cumul par police : classes, plafonds ----------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_caractere_rejete_est_classe_par_categorie_et_par_bloc_jamais_par_point_de_code()
    {
        var r = new RejetsDePolice();

        Assert.True(r.Ajouter(new Rune(0xF735)));
        Assert.True(r.Ajouter(new Rune(0xF738)));
        Assert.True(r.Ajouter(new Rune(0x0001)));
        Assert.True(r.Ajouter(new Rune(0xF0001)));
        Assert.True(r.Ajouter(new Rune(0x2FF0)));

        Assert.Equal(5, r.Total);
        Assert.Equal(
            [
                new ClasseRejetee("Cc", "latin de base", 0x0000, 0x007F, 1),
                new ClasseRejetee("So", "autre bloc du plan 0", 0x0000, 0xFFFF, 1),
                new ClasseRejetee("Co", "zone d'usage privé", 0xE000, 0xF8FF, 2),
                new ClasseRejetee("Co", "zone d'usage privé supplémentaire A", 0xF0000, 0xFFFFF, 1),
            ],
            r.Classes());
    }

    [Fact]
    public void Lettres_chiffres_ponctuation_admise_espaces_et_glyphe_non_resolu_ne_sont_pas_des_caracteres_rejetes()
    {
        var r = new RejetsDePolice();

        // a, E accent aigu, 5, (, +, -, espace, U+202F, euro, U+FFFD.
        foreach (var c in new[] { 0x61, 0xC9, 0x35, 0x28, 0x2B, 0x2D, 0x20, 0x202F, 0x20AC, 0xFFFD })
        {
            Assert.False(r.Ajouter(new Rune(c)), "point de code " + c.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        Assert.Equal(0, r.Total);
        Assert.Empty(r.Classes());
    }

    [Fact]
    public void Le_nombre_de_classes_est_plafonne_et_le_debordement_est_compte_sans_etre_stocke()
    {
        var r = new RejetsDePolice();
        var rejetes = 0;
        for (var v = 0; v <= 0x10FFFF; v++)
        {
            if (Rune.IsValid(v) && r.Ajouter(new Rune(v)))
            {
                rejetes++;
            }
        }

        Assert.True(r.Classes().Count <= RejetsDePolice.MaxClasses, "classes : " + r.Classes().Count);
        Assert.True(r.HorsClasses > 0);
        Assert.Equal(rejetes, r.Total);
        Assert.Equal(rejetes, r.Classes().Sum(c => c.Nombre) + r.HorsClasses);
    }

    [Fact]
    public void Chaque_compte_est_plafonne()
    {
        var r = new RejetsDePolice();

        r.Ajouter(new Rune(0xF735), RejetsDePolice.PlafondCompte);
        r.Ajouter(new Rune(0xF735), 5);

        Assert.Equal(RejetsDePolice.PlafondCompte, r.Total);
        Assert.Equal(RejetsDePolice.PlafondCompte, Assert.Single(r.Classes()).Nombre);
    }
}
