using System.Text.RegularExpressions;
using ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;
using ImpotSource.Presentation.Modules.TaxeFonciere.Phrases;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Vocabulaire du parcours « Taxe foncière » (D50, § 6 de la note de cadrage ; J31) : tout terme technique présent dans un texte affiché a une entrée de glossaire ; aucun sigle seul ; aucun verbe de conseil ni « réclam »,
/// « contest », « conseill », « devez », « recommand » ; les termes officiels des phrases sont entre parenthèses et définis. Les libellés repris du moteur entre « guillemets » (statuts) sont exclus du contrôle des parenthèses.
/// </summary>
public class ParcoursTfVocabulaireTests
{
    // Termes techniques de la taxe foncière (minuscules, comparés sans tenir compte de la casse).
    private static readonly string[] Termes =
    [
        "base nette d'imposition", "revenu net cadastral", "valeur locative cadastrale", "taux d'imposition", "établissement public de coopération intercommunale", "syndicat de communes",
        "taxe d'enlèvement des ordures ménagères", "part incitative", "frais de gestion", "taxe spéciale d'équipement", "milieux aquatiques", "taxe additionnelle spéciale annuelle", "exonération", "dégrèvement",
        "revenu fiscal de référence", "nombre de parts", "habitation principale", "quote-part", "allocation de solidarité aux personnes âgées", "allocation supplémentaire d'invalidité",
        "allocation aux adultes handicapés", "plafonnement en fonction du revenu", "seuil de mise en recouvrement", "minimum vieillesse",
    ];

    // Sigles comparés en respectant la casse : ceux qui ont une entrée de glossaire doivent la trouver ; TSE et EPCI n'en ont pas et ne sont donc jamais écrits.
    private static readonly string[] Sigles = ["TEOM", "GEMAPI", "ASPA", "ASI", "AAH", "TSE", "EPCI"];

    // Mots de conseil des tests de l'IR (LibellesTests de l'optimiseur) et du module (D48), « profit » compris (J31, passe B), à l'exception de « dégrèv » (nom d'un allègement). Deux exceptions nommées, limitées à une expression :
    // « au profit de » et ses deux formes reprises mot pour mot du rapport (« au profit duquel », « à son profit »), qui désignent le bénéficiaire d'une taxe (un fait) et « abattement » dans le détail du maintien repris tel quel de Core (« année 2 du maintien : abattement de 1/2 de la base »), à corriger dans Core plus tard (backlog).
    private static readonly string[] MotsInterdits =
    [
        "réclam", "contest", "conseill", "devez", "recommand", "il faut", "demandez", "choisi", "optez", "opter", "meilleur", "conseil", "économis", "economis", "privilégi", "privilegi", "avantag", "gagn",
        "intéressant", "interessant", "devriez", "mieux", "optimal", "idéal", "ideal", "préférable", "preferable", "bénéfic", "benefic", "épargnez", "epargnez", "faites", "pensez", "nous vous", "profit", "abattement",
    ];

    // Exceptions nommées : l'expression « au profit de » (le bénéficiaire d'une taxe) et le détail du maintien repris de Core.
    private static readonly Regex ExpressionsDuBeneficiaire = new(@"au profit (de|duquel)|à son profit", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex DetailMaintienRepris = new(@"année \d+ du maintien : abattement de \d+/\d+ de la base", RegexOptions.CultureInvariant);

    private static readonly string[] BandeauxCommuns = [ResultatEnPhrasesTaxeFonciere.MentionLegale, ResultatEnPhrasesTaxeFonciere.MentionNeConseillePas];

    // Phrase du rapport qui contient « sans le conseil » : aucune ; les bandeaux niant tout conseil sont exclus par exception nommée.
    internal static IEnumerable<string> TextesDesPhrases()
    {
        var textes = new HashSet<string>(StringComparer.Ordinal)
        {
            ResultatEnPhrasesTaxeFonciere.Titre, ResultatEnPhrasesTaxeFonciere.PhraseNeutre, ResultatEnPhrasesTaxeFonciere.MentionHorsPerimetre,
        };
        foreach (var m in ParcoursTfPhrasesTests.Corpus())
        {
            foreach (var phrase in ParcoursTfPhrasesTests.Phrases(m).Phrases)
            {
                textes.Add(phrase.Texte);
            }
        }

        return textes;
    }

    internal static IEnumerable<string> TextesAffiches(ParcoursTaxeFonciere p)
    {
        foreach (var s in p.Sections)
        {
            yield return s.Titre;
        }

        foreach (var q in p.Questions)
        {
            yield return q.Texte;
            yield return q.Aide;
            foreach (var c in q.Choix)
            {
                yield return c.Libelle;
            }
        }

        foreach (var texte in p.IntroductionSituation)
        {
            yield return texte;
        }

        yield return p.AideIntroductionSituation;
        yield return p.TexteReprise;
        yield return p.Renvoi;
        p["T1"].Reponse = "non";
        yield return p.MessageSansAvis;
        p["T1"].Reponse = string.Empty;
    }

    private static IEnumerable<string> TextesDuGlossaire(ParcoursTaxeFonciere p) => p.Glossaire.Entrees.SelectMany(e => new[] { e.Terme, e.MotSimple, e.Explication });

    private static IReadOnlyList<string> TermesSansTraduction(string texte, Glossaire glossaire)
    {
        var sans = new List<string>();
        foreach (var terme in Termes)
        {
            if (texte.Contains(terme, StringComparison.OrdinalIgnoreCase) && glossaire.Trouver(terme) is null)
            {
                sans.Add(terme);
            }
        }

        foreach (var sigle in Sigles)
        {
            if (Regex.IsMatch(texte, @"\b" + sigle + @"\b", RegexOptions.CultureInvariant) && glossaire.Trouver(sigle) is null)
            {
                sans.Add(sigle);
            }
        }

        return sans;
    }

    // Un chiffre romain (« II » dans « art. 1390, II ») désigne un paragraphe d'article, pas un sigle : exception nommée.
    private static IReadOnlyList<string> Sigles2Majuscules(string texte) =>
        Regex.Matches(Regex.Replace(texte, @"\([^)]*\)", " "), @"[A-ZÀ-ÖØ-Þ]{2,}", RegexOptions.CultureInvariant).Select(m => m.Value).Where(m => !Regex.IsMatch(m, "^[IVX]+$", RegexOptions.CultureInvariant)).ToList();

    private static IReadOnlyList<string> MotsDeConseil(string texte)
    {
        var propre = ExpressionsDuBeneficiaire.Replace(DetailMaintienRepris.Replace(texte, " "), " ");
        foreach (var f in BandeauxCommuns)
        {
            propre = propre.Replace(f, " ", StringComparison.OrdinalIgnoreCase);
        }

        return MotsInterdits.Where(m => propre.Contains(m, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    [Fact]
    public void Les_detecteurs_fonctionnent()
    {
        var vide = new Glossaire([], "x");
        Assert.Equal(["exonération"], TermesSansTraduction("Une exonération s'applique.", vide));
        Assert.Equal(["TEOM"], TermesSansTraduction("La TEOM est incluse.", vide));
        Assert.Equal(["TSE"], Sigles2Majuscules("La TSE (TEOM)"));
        Assert.Empty(Sigles2Majuscules("Taxe pour les milieux aquatiques et les inondations (GEMAPI), ImpotSource"));
        Assert.Contains("réclam", MotsDeConseil("Il est réclamé"));
        Assert.Contains("devez", MotsDeConseil("Vous devez payer"));
        Assert.Empty(MotsDeConseil(ResultatEnPhrasesTaxeFonciere.MentionNeConseillePas));
        // J31, passe B : « profit » est de nouveau un mot de conseil, sauf dans l'expression nommée « au profit de » ; « abattement » aussi, sauf dans le détail du maintien repris de Core.
        Assert.Equal(["profit"], MotsDeConseil("Un profit certain."));
        Assert.Equal(["profit"], MotsDeConseil("Au profit de la commune, et un profit."));
        Assert.Empty(MotsDeConseil("Taxe perçue au profit de la région d'Île-de-France."));
        Assert.Empty(MotsDeConseil("Groupement au profit duquel une imposition s'ajoute ; perçue à son profit."));
        Assert.Equal(["profit"], MotsDeConseil("Un profit pour son propriétaire."));
        Assert.Equal(["abattement"], MotsDeConseil("Un abattement de 10 %."));
        Assert.Empty(MotsDeConseil("« Maintien » : appliqué, année 2 du maintien : abattement de 1/2 de la base."));
    }

    [Fact]
    public void Tout_terme_technique_present_dans_un_texte_affiche_a_une_entree_de_glossaire()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        var textes = TextesAffiches(p).Concat(TextesDesPhrases()).ToList();
        Assert.True(textes.Count > 100);
        foreach (var texte in textes)
        {
            var sans = TermesSansTraduction(texte, p.Glossaire).ToList();
            Assert.True(sans.Count == 0, $"terme technique sans traduction : {string.Join(", ", sans)} — « {texte} »");
        }
    }

    [Fact]
    public void Aucun_sigle_seul_dans_les_textes_du_parcours_du_glossaire_et_des_phrases()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        foreach (var texte in TextesAffiches(p).Concat(TextesDuGlossaire(p)).Concat(TextesDesPhrases()))
        {
            Assert.True(Sigles2Majuscules(texte).Count == 0, $"sigle seul : {string.Join(", ", Sigles2Majuscules(texte))} — « {texte} »");
        }
    }

    [Fact]
    public void Aucun_verbe_de_conseil_ni_reclamer_contester_conseiller_devez_recommander_dans_les_textes()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        foreach (var texte in TextesAffiches(p).Concat(TextesDuGlossaire(p)).Concat(TextesDesPhrases()))
        {
            Assert.True(MotsDeConseil(texte).Count == 0, $"mot de conseil : {string.Join(", ", MotsDeConseil(texte))} — « {texte} »");
        }
    }

    [Fact]
    public void Chaque_terme_officiel_entre_parentheses_dans_les_phrases_a_une_entree_de_glossaire()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        var termes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var texte in TextesDesPhrases())
        {
            // Les libellés de statut repris du moteur entre « » (« Exonération art. 1391, I (plus de 75 ans) ») ne sont pas des termes du glossaire.
            var sansLibelles = Regex.Replace(texte, "«[^»]*»", " ", RegexOptions.CultureInvariant);
            foreach (Match m in Regex.Matches(sansLibelles, @"\((?<terme>[^)]+)\)", RegexOptions.CultureInvariant))
            {
                // Une énumération (« total, frais de gestion compris », « commune, intercommunalité et taxe… ») n'est pas un terme officiel ; « BOI-… § 70 », « V132 » et une remarque chiffrée (« plus de 65 ans requis ») sont des références.
                var terme = m.Groups["terme"].Value;
                if (terme.Contains(',', StringComparison.Ordinal) || terme.Any(char.IsAsciiDigit) || terme.Contains('§', StringComparison.Ordinal) || Regex.IsMatch(terme, @"^[A-Z]\d+$", RegexOptions.CultureInvariant) || terme == "BOFiP")
                {
                    continue;
                }

                // « exonérations et dégrèvements » : deux termes au pluriel, l'un et l'autre définis.
                foreach (var morceau in terme.Split(" et ", StringSplitOptions.None))
                {
                    termes.Add(p.Glossaire.Trouver(morceau) is null && morceau.EndsWith('s') ? morceau[..^1] : morceau);
                }
            }
        }

        Assert.Contains("exonération", termes);
        Assert.Contains("dégrèvement", termes);
        foreach (var terme in termes)
        {
            Assert.True(p.Glossaire.Trouver(terme) is not null, "terme officiel sans entrée de glossaire : " + terme);
        }
    }

    [Fact]
    public void Les_libelles_d_origine_des_phrases_n_ont_aucun_sigle_seul_ni_mot_de_conseil_et_ses_termes_sont_definis()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        var libelles = ParcoursTfPhrasesTests.Corpus().SelectMany(m => ParcoursTfPhrasesTests.Phrases(m).Phrases).Where(ph => ph.Origine is not null).Select(ph => ph.Origine!.Libelle).Distinct(StringComparer.Ordinal).ToList();
        Assert.True(libelles.Count >= 10, string.Join(" | ", libelles));
        foreach (var libelle in libelles)
        {
            Assert.True(Sigles2Majuscules(libelle).Count == 0, $"sigle seul : « {libelle} »");
            Assert.True(MotsDeConseil(libelle).Count == 0, $"mot de conseil : « {libelle} »");
            Assert.True(TermesSansTraduction(libelle, p.Glossaire).Count == 0, $"terme sans traduction : « {libelle} »");
        }
    }

    [Fact]
    public void Les_libelles_de_ligne_utilisent_la_forme_mot_simple_suivie_du_terme_officiel_entre_parentheses_quand_il_existe()
    {
        // « Taxe pour les milieux aquatiques et les inondations » est le mot simple de l'entrée GEMAPI ; « Taxe de la région Île-de-France » celui de l'entrée de la taxe additionnelle.
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.Equal("Taxe pour les milieux aquatiques et les inondations", p.Glossaire.Trouver("GEMAPI")!.MotSimple);
        Assert.Equal("Taxe de la région Île-de-France", p.Glossaire.Trouver("taxe additionnelle spéciale annuelle")!.MotSimple);
        Assert.Equal("Taxe des ordures ménagères", p.Glossaire.Trouver("TEOM")!.MotSimple);
    }

    [Fact]
    public void Les_mentions_legales_sont_exclues_du_balayage_de_conseil_par_une_exception_nommee()
    {
        foreach (var bandeau in BandeauxCommuns)
        {
            Assert.Contains("conseil", bandeau, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(MotsDeConseil(bandeau));
            Assert.Empty(Sigles2Majuscules(bandeau));
        }

        Assert.Equal(["conseil"], MotsDeConseil("Un conseil. " + ResultatEnPhrasesTaxeFonciere.MentionLegale));
    }

    [Fact]
    public void L_exception_du_detail_du_maintien_repris_de_Core_est_exercee_par_le_corpus_et_limitee_a_ce_detail()
    {
        var avecDetail = TextesDesPhrases().Where(t => t.Contains("abattement", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(avecDetail);
        Assert.All(avecDetail, t => Assert.Matches(@"année \d+ du maintien : abattement de \d+/\d+ de la base", t));
    }
}
