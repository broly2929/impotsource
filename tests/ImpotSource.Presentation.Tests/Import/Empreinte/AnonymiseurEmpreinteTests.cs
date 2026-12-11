using ImpotSource.Presentation.Import.Empreinte;

namespace ImpotSource.Presentation.Tests.Import.Empreinte;

/// <summary>Anonymisation d'une ligne par liste blanche (D34) : chiffres, mots, ponctuation, espaces spéciales, autres caractères.</summary>
public class AnonymiseurEmpreinteTests
{
    /// <summary>Notation d'entrée des tests : « &lt;U+00A0&gt; » désigne le point de code (aucun caractère spécial n'est écrit en clair dans ce fichier).</summary>
    internal static string D(string texte) =>
        System.Text.RegularExpressions.Regex.Replace(texte, "<U\\+([0-9A-F]{4,6})>", m => char.ConvertFromUtf32(int.Parse(m.Groups[1].Value, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture)));

    private static string A(string ligne) => AnonymiseurEmpreinte.Anonymiser(D(ligne));

    [Theory]
    [InlineData("12 345", "{N}")]
    [InlineData("0123456789", "{N}")]
    [InlineData("7", "{N}")]
    [InlineData("<U+0661><U+0662><U+0663>", "{N}")]            // chiffres arabes (Nd)
    [InlineData("<U+0967><U+0968>", "{N}")]                    // chiffres devanagari (Nd)
    [InlineData("<U+FF11><U+FF12>", "{N}")]                    // chiffres pleine chasse (Nd)
    [InlineData("<U+00B2><U+00B3>", "{N}")]                    // exposants (No)
    [InlineData("<U+00BD>", "{N}")]                           // fraction (No)
    [InlineData("<U+216B>", "{N}")]                           // chiffre romain (Nl)
    [InlineData("12,50", "{N},{N}")]
    [InlineData("1 234,56", "{N},{N}")]
    [InlineData("(1 234,56) €", "({N},{N}) €")]
    [InlineData("-1234", "-{N}")]
    [InlineData("+12", "+{N}")]
    [InlineData("31/07/2026", "{N}/{N}/{N}")]
    [InlineData("31.07.2026", "{N}")]
    [InlineData("1.234.567", "{N}")]
    [InlineData("1<U+00A0>234<U+202F>567", "{N}")]
    [InlineData("1<U+2009>234<U+2003>567<U+3000>8", "{N}")]
    [InlineData("12 3A", "{N} X")]
    [InlineData("12 345 rue", "{N} X")]
    [InlineData("12, 345", "{N}, {N}")]
    [InlineData("12 .", "{N} .")]
    [InlineData("12 - 34", "{N} - {N}")]
    [InlineData("1AJ 12 345", "1AJ {N}")]
    [InlineData("06 12 34 56 78", "{N}")]
    public void Toute_suite_de_chiffres_devient_le_jeton_N_et_la_virgule_decimale_reste_visible(string entree, string attendu) => Assert.Equal(D(attendu), A(entree));

    [Fact]
    public void Une_ligne_de_case_garde_le_code_et_les_mots_du_referentiel_et_masque_le_montant()
    {
        Assert.Equal("1AJ Salaires - Déclarant {N} : {N}", A("1AJ Salaires - Déclarant 1 : 12 345"));
    }

    [Theory]
    [InlineData("declarant", "declarant")]
    [InlineData("DÉCLARANT", "DÉCLARANT")]
    [InlineData("Declarant", "Declarant")]
    [InlineData("1aj", "1aj")]
    [InlineData("De<U+0301>clarant", "Déclarant")]    // é décomposé : émis sous la forme canonique du vocabulaire (Amendement 2)
    public void La_comparaison_ignore_la_casse_et_les_accents_et_la_sortie_est_la_forme_d_origine(string entree, string attendu) => Assert.Equal(D(attendu), A(entree));

    [Theory]
    [InlineData("Dupont Jean", "X X")]
    [InlineData("Jean-Pierre", "X-X")]
    [InlineData("1 rue des Lilas", "{N} X des X")]
    [InlineData("abcdefghijklmnopqrstuvwxyz", "X")]
    [InlineData("ÉLODIE", "X")]
    [InlineData("<U+0414><U+043C><U+0438><U+0442><U+0440><U+0438><U+0439>", "X")]   // cyrillique
    [InlineData("<U+5C71><U+7530>", "X")]                                  // CJK
    [InlineData("jean.dupont@exemple.invalid", "X.X@X.X")]
    [InlineData("12/03/1980", "{N}/{N}/{N}")]
    public void Tout_mot_hors_liste_blanche_devient_un_seul_X(string entree, string attendu) => Assert.Equal(D(attendu), A(entree));

    [Theory]
    [InlineData("AB12CD", "X")]
    [InlineData("le12", "X")]
    [InlineData("12le", "X")]
    [InlineData("1AJ12", "X")]
    [InlineData("K1Q2", "X")]
    [InlineData("2A004", "X")]
    [InlineData("A1B2C3", "X")]
    [InlineData("FR76", "X")]
    [InlineData("FR76 3000 6000", "X {N}")]
    [InlineData("J.", "J.")]
    [InlineData("J.2", "J.{N}")]
    public void Un_jeton_mixte_non_admis_devient_un_seul_X(string entree, string attendu) => Assert.Equal(D(attendu), A(entree));

    [Fact]
    public void La_ponctuation_et_les_symboles_admis_sont_recopies()
    {
        const string admis = ". , ; : / - ( ) ' \" % € + * = _ & # ° @ < >";
        Assert.Equal(admis, A(admis));
        Assert.Equal("’ « » – —", A("’ « » – —"));
    }

    [Theory]
    [InlineData("k<U+00A0>q", "X{U+00A0}X")]
    [InlineData("k<U+202F>q", "X{U+202F}X")]
    [InlineData("k\tq", "X{U+0009}X")]
    [InlineData("k<U+2003>q", "X{U+2003}X")]
    [InlineData("k<U+3000>q", "X{U+3000}X")]
    [InlineData("k<U+2028>q", "X{U+2028}X")]
    public void Les_espaces_speciales_sont_rendues_visibles(string entree, string attendu) => Assert.Equal(D(attendu), A(entree));

    [Theory]
    [InlineData("\U0001F600", "?")]               // émoji : une paire de substitution, un seul « ? »
    [InlineData("k\U0001F600q", "X?X")]
    [InlineData("\U0001F600\U0001F600", "??")]
    [InlineData("[x=12]", "?X={N}?")]
    [InlineData("{U+00A0}", "?X+X?")]
    [InlineData("{N}", "?N?")]
    [InlineData("k<U+200B>q", "X?X")]               // espace de largeur nulle (Cf)
    [InlineData("k\u0000q", "X?X")]
    [InlineData("k\nq", "X?X")]
    [InlineData("<U+00A9>", "?")]
    public void Tout_autre_caractere_devient_un_seul_point_d_interrogation(string entree, string attendu) => Assert.Equal(D(attendu), A(entree));

    [Fact]
    public void Un_substitut_isole_donne_un_seul_point_d_interrogation()
    {
        // Hors InlineData : la sérialisation des données de théorie de xUnit altère les substituts isolés.
        Assert.Equal("?", A("\uD800"));
        Assert.Equal("X?X", A("k\uDC00q"));
        Assert.Equal("X?X", A("k\uD83Dq"));
    }

    [Theory]
    [InlineData("<U+00D8>DA 1980", "<U+00D8>DA {N}")]
    [InlineData("<U+00F8>da", "<U+00F8>da")]
    [InlineData("<U+00D8>AL", "<U+00D8>AL")]
    [InlineData("<U+00D8>XYZW", "X")]
    [InlineData("<U+00D8>", "X")]
    [InlineData("<U+00D8>IF 12", "X {N}")]
    public void O_barre_vaut_zero_pour_la_seule_comparaison_avec_les_codes_admis_D34(string entree, string attendu) => Assert.Equal(D(attendu), A(entree));

    [Fact]
    public void Le_point_d_interrogation_n_est_pas_une_ponctuation_admise_et_signifie_toujours_caractere_non_admis()
    {
        Assert.DoesNotContain('?', AnonymiseurEmpreinte.PonctuationAdmise);
        Assert.Equal("?", A("?"));
        Assert.Equal("X ? X", A("k ? q"));
        Assert.Contains("? : caractère non admis", FormatEmpreinte.Produire(new ExtractionPositionnee([], false), "1.0.0"), StringComparison.Ordinal);
    }

    [Fact]
    public void Un_mot_admis_avec_des_marques_combinantes_est_emis_sous_sa_forme_canonique_sans_marque()
    {
        var marque = char.ConvertFromUtf32(0x0300);
        var enorme = "l" + string.Concat(Enumerable.Repeat(marque, 500));

        var sortie = AnonymiseurEmpreinte.Anonymiser(enorme);

        Assert.Equal("l", sortie);
        Assert.Equal("Déclarant", A("D" + marque + "e" + char.ConvertFromUtf32(0x0301) + "clarant"));
        Assert.Equal("1AJ", A("1A" + char.ConvertFromUtf32(0x0301) + "J"));
        Assert.DoesNotContain(sortie, c => char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark);
        Assert.Equal("X", A("k" + marque + marque));
    }

    [Fact]
    public void Le_vocabulaire_exclut_les_mois_les_mots_de_voie_et_les_mots_de_libelle_qui_sont_aussi_des_noms()
    {
        string[] exclus =
        [
            "janvier", "fevrier", "mars", "avril", "mai", "juin", "juillet", "aout", "septembre", "octobre", "novembre", "decembre",
            "rue", "avenue", "boulevard", "chemin", "allee", "impasse", "place", "route", "quai", "cours", "square", "lotissement", "batiment", "appartement", "etage", "escalier",
            "avance", "plan", "garde", "source", "direct", "general", "page", "pages",
            // J36 : mots retirés de la liste MotsAvisEtBilans (nom de lieu) et mots de lieu ou de voie qui ne doivent jamais entrer.
            "somme", "hauts", "france", "paris", "monsieur", "madame", "mademoiselle", "cite", "residences", "zone", "hameau", "villa", "passage", "ruelle", "chaussee", "cedex",
        ];
        foreach (var mot in exclus)
        {
            Assert.DoesNotContain(mot, VocabulaireEmpreinte.Complet);
        }

        Assert.Contains("residence", VocabulaireEmpreinte.Complet);
    }

    [Fact]
    public void Les_mots_d_avis_et_de_bilans_forment_une_liste_separee_versionnee_et_sans_doublon_ni_mot_exclu()
    {
        Assert.Equal(1, VocabulaireEmpreinte.VersionMotsAvisEtBilans);
        Assert.Equal(VocabulaireEmpreinte.MotsAvisEtBilans.Count, VocabulaireEmpreinte.MotsAvisEtBilans.Select(VocabulaireEmpreinte.Cle).Distinct().Count());
        foreach (var mot in new[] { "Taxe", "foncière", "Terrains", "Constructions", "bilan", "amortissements", "GEMAPI", "TEOM" })
        {
            Assert.Contains(VocabulaireEmpreinte.Cle(mot), VocabulaireEmpreinte.Complet);
        }

        Assert.All(VocabulaireEmpreinte.MotsAvisEtBilans, m => Assert.DoesNotContain(VocabulaireEmpreinte.Cle(m), VocabulaireEmpreinte.MotsDeStructure.Select(VocabulaireEmpreinte.Cle)));
    }

    [Fact]
    public void Le_vocabulaire_effectif_est_fige_hors_codes_toute_modification_impose_une_relecture()
    {
        var mots = VocabulaireEmpreinte.Complet.Except(VocabulaireEmpreinte.Codes).Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(VocabulaireFige.Mots, mots);
    }

    [Fact]
    public void Les_codes_restent_derives_du_catalogue()
    {
        Assert.Equal(
            ImpotSource.Presentation.Catalogue.Champs.Select(c => c.Code).Where(c => c.Length == 3 && char.IsAsciiDigit(c[0]) && char.IsAsciiLetterUpper(c[1]) && char.IsAsciiLetterUpper(c[2])).Select(c => c.ToLowerInvariant()).Order(StringComparer.Ordinal),
            VocabulaireEmpreinte.Codes.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("Marie", "X")]
    [InlineData("MARIE", "X")]
    [InlineData("marie", "X")]
    [InlineData("Maries", "X")]
    [InlineData("MARIES", "X")]
    [InlineData("Marie-Claire", "X-X")]
    [InlineData("Marié", "Marié")]
    [InlineData("MARIÉ", "MARIÉ")]
    [InlineData("Mariés", "Mariés")]
    [InlineData("MARIÉS", "MARIÉS")]
    [InlineData("Marie<U+0301>", "Marié")]
    [InlineData("MARIE<U+0301>S", "Mariés")]
    [InlineData("Marie<U+0300>", "X")]
    public void Marie_et_maries_sans_accent_final_sont_des_prenoms_Amendement_3_de_D34(string entree, string attendu) => Assert.Equal(D(attendu), A(entree));

    [Fact]
    public void Une_ligne_ordinaire_de_page_ne_conserve_plus_page_ni_pages()
    {
        Assert.Equal("X X {N}", A("Page Pages 1"));
    }

    [Fact]
    public void Une_ligne_vide_reste_vide() => Assert.Equal(string.Empty, A(string.Empty));

    [Fact]
    public void Le_vocabulaire_contient_les_codes_du_catalogue_et_ceux_de_l_analyse()
    {
        foreach (var code in new[] { "0DA", "1AJ", "1BJ", "2OP", "7UD", "7UQ", "7XS", "7XT", "7XU", "7XW", "7XY", "3VH", "8HV" })
        {
            Assert.Contains(VocabulaireEmpreinte.Cle(code), VocabulaireEmpreinte.Codes);
            Assert.Contains(VocabulaireEmpreinte.Cle(code), VocabulaireEmpreinte.Complet);
        }

        Assert.All(VocabulaireEmpreinte.Codes, c => Assert.Matches("^[0-9][a-z]{2}$", c));
        Assert.True(VocabulaireEmpreinte.Codes.Count > 50);
    }

    [Fact]
    public void Le_vocabulaire_contient_les_mots_des_libelles_du_catalogue_et_les_mots_de_structure()
    {
        foreach (var mot in new[] { "salaires", "declarant", "pensions", "dividendes", "naissance", "annee", "rattaches", "m", "o", "z", "oui", "euros", "a", "l", "d" })
        {
            Assert.Contains(mot, VocabulaireEmpreinte.Complet);
        }
    }

    [Fact]
    public void Le_vocabulaire_ne_contient_aucun_nombre_ni_nom_propre_courant()
    {
        Assert.DoesNotContain(VocabulaireEmpreinte.Complet, m => m.All(char.IsAsciiDigit));
        foreach (var nom in new[] { "dupont", "martin", "jean", "rue", "paris", "gmail", "example" })
        {
            Assert.DoesNotContain(nom, VocabulaireEmpreinte.Complet);
        }
    }

    [Fact]
    public void Le_vocabulaire_est_calcule_une_seule_fois()
    {
        Assert.Same(VocabulaireEmpreinte.Complet, VocabulaireEmpreinte.Complet);
        Assert.Same(VocabulaireEmpreinte.Codes, VocabulaireEmpreinte.Codes);
    }

    [Fact]
    public void La_liste_blanche_D34_est_recopiee_telle_quelle_moins_page_et_pages_Amendement_3()
    {
        var d34 = "Déclarant, Déclarants, Déclaration, Situation, famille, Marié, Mariés, Pacsé, Pacsés, Célibataire, Divorcé, Divorcée, Séparé, Séparés, Veuf, Veuve, Enfant, Enfants, Personne, Personnes, charge, charges, rattaché, rattachés, majeur, majeurs, mineur, mineurs, résidence, alternée, invalidité, titulaire, carte, né, née, nés, naissance, date, état, civil, adresse, numéro, fiscal, référence, avis, conjoint, partenaire, rubrique, case, cases, cadre, ligne, montant, montants, revenus, revenu, impôt, année, total, totaux, oui, non, euros, le, la, les, l, d, de, du, des, en, et, ou, à, au, aux, sur, par, pour, avec, sans, vous, votre, vos, M, O, D, C, V, F, G, H, I, J, N, R, T, L, P, W, S, B, Y, Z";
        Assert.Equal(d34.Split(", "), VocabulaireEmpreinte.MotsDeStructure);
    }
}
