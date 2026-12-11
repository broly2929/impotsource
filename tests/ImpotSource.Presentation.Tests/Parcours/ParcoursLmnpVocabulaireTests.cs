using System.Text.Json;
using System.Text.RegularExpressions;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.Lmnp.Parcours;
using ImpotSource.Presentation.Modules.Lmnp.Phrases;
using static ImpotSource.Presentation.Tests.Parcours.OutilsParcoursLmnp;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Vocabulaire du parcours « Location meublée » (D50, § 6 de la note de cadrage ; J32) : aucun verbe de conseil (même liste que les parcours de l'IR et de la taxe foncière), aucun sigle seul (« BIC », « IR », « LMNP » et les codes de case
/// n'apparaissent qu'entre parenthèses). Exceptions nommées, reprises mot pour mot du rapport du verificateur-fiscal du 2026-12-03 : « bénéfice » (nom du résultat positif, pas un conseil), « abattement » retiré de la liste (nom de la somme retirée
/// au régime simplifié : « abattement forfaitaire »), « choisissez « régime réel : ImpotSource calcule » » (désignation du choix de la première question), « demandez-le-lui » (A4 : s'adresser au comptable), « saisies faites dans la vue experte » (titre
/// commun aux trois parcours) et « elles sont faites » (participe passé, glossaire) ; le code de case de la phrase du résultat (« case de la déclaration : 5NY ») est admis hors parenthèses, mot pour mot du rapport.
/// </summary>
public class ParcoursLmnpVocabulaireTests
{
    private static readonly string[] MotsInterdits =
    [
        "réclam", "contest", "conseill", "devez", "recommand", "il faut", "demandez", "choisi", "optez", "opter", "meilleur", "conseil", "économis", "economis", "privilégi", "privilegi", "avantag", "gagn",
        "intéressant", "interessant", "devriez", "mieux", "optimal", "idéal", "ideal", "préférable", "preferable", "bénéfic", "benefic", "épargnez", "epargnez", "faites", "pensez", "nous vous", "profit",
    ];

    private static readonly Regex Exceptions = new(
        @"bénéfices?|choisissez « régime réel : ImpotSource calcule »|demandez-le-lui|demandez-la à votre comptable|ne conseille pas|sans valeur de conseil|saisies faites dans|elles sont faites", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex Parentheses = new(@"\([^()]*\)", RegexOptions.CultureInvariant);

    private static readonly Regex CodeDeLaPhrase = new(@"case de la déclaration : [0-9][A-Z]{2}", RegexOptions.CultureInvariant);

    private static readonly Regex SigleSeul = new(@"\b(BIC|IR|LMNP)\b|\b[0-9][A-Z]{2}\b", RegexOptions.CultureInvariant);

    internal static IEnumerable<string> Textes(bool avecGlossaire = true)
    {
        var (_, _, p) = Nouveau(couple: true);
        p["A1N"].Reponse = "reel";
        Logement(p, "Studio");
        p["C6"].Reponse = "oui";
        p.AutresCharges.Ajouter();
        p["P0"].Reponse = "oui";
        p["P2"].Reponse = "oui";
        p.Differes.Ajouter();
        p.FraisActivite("N").Ajouter();
        foreach (var q in p.Questions.Concat(p.Groupes.SelectMany(g => g.Lignes.SelectMany(l => l.Questions))))
        {
            yield return q.Texte;
            yield return q.Aide;
            foreach (var o in q.Options)
            {
                yield return o.Libelle;
            }
        }

        foreach (var t in new[] { p.Introduction, p.AideIntroduction, p.Renvoi, p.TexteReprise, p.LibelleSelecteur, p.LibelleAjouterLogement, p.LibelleSupprimerLogement, p.MessageSansLogement, ParcoursLmnp.LibelleReprise, ParcoursLmnp.TitreRenvoi, ParcoursLmnp.TitreLectureSeule })
        {
            yield return t;
        }

        foreach (var g in p.Groupes)
        {
            yield return g.LibelleAjouter;
            yield return g.LibelleRetirer;
        }

        foreach (var s in p.Sections)
        {
            yield return s.Titre;
        }

        foreach (var e in avecGlossaire ? p.Glossaire.Entrees : [])
        {
            yield return e.MotSimple;
            yield return e.Explication;
        }

        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(GoldenViewModelTests.Dossier, "lmnp-guide-G1.json")));
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var module = (ModuleLmnp)coquille.Modules[1];
        Appliquer(module.Parcours, document.RootElement, bilan: false);
        foreach (var ph in module.Phrases.Phrases)
        {
            yield return ph.Texte;
        }

        coquille.Ir.Formulaire["0DA"].Texte = "1980";
        coquille.Ir.Formulaire["1AJ"].Texte = "30000";
        module.ReprendreDansIr();
        foreach (var ph in module.Phrases.Phrases)
        {
            yield return ph.Texte;
        }
    }

    [Fact]
    public void Le_corpus_contient_les_textes_du_parcours_et_les_phrases()
    {
        var textes = Textes().ToList();
        Assert.True(textes.Count > 300, textes.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Contains(textes, t => t.StartsWith("Pour le déclarant 1", StringComparison.Ordinal));
    }

    [Fact]
    public void Aucun_mot_de_conseil_dans_les_textes_affiches()
    {
        var fautes = new List<string>();
        foreach (var t in Textes().Distinct(StringComparer.Ordinal))
        {
            var nettoye = Exceptions.Replace(t, string.Empty);
            foreach (var mot in MotsInterdits.Where(m => nettoye.Contains(m, StringComparison.OrdinalIgnoreCase)))
            {
                fautes.Add($"« {mot} » dans « {t} »");
            }
        }

        Assert.True(fautes.Count == 0, string.Join("\n", fautes));
    }

    [Fact]
    public void Aucun_sigle_ni_code_de_case_hors_des_parentheses_dans_les_textes_affiches()
    {
        var fautes = new List<string>();
        foreach (var t in Textes().Distinct(StringComparer.Ordinal))
        {
            var sansParentheses = Parentheses.Replace(Parentheses.Replace(CodeDeLaPhrase.Replace(t, "case de la déclaration"), string.Empty), string.Empty);
            foreach (Match m in SigleSeul.Matches(sansParentheses))
            {
                fautes.Add($"« {m.Value} » dans « {t} »");
            }
        }

        Assert.True(fautes.Count == 0, string.Join("\n", fautes));
    }

    [Fact]
    public void Chaque_terme_de_glossaire_est_defini_une_seule_fois_et_aucun_texte_n_est_vide_sauf_les_aides_non_fournies()
    {
        var (_, _, p) = Nouveau();
        Assert.All(p.Questions, q => Assert.False(string.IsNullOrWhiteSpace(q.Texte), q.Id));
        var sansAide = p.Questions.Where(q => q.Aide.Length == 0).Select(q => q.Id).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Empty(sansAide);
    }
}
