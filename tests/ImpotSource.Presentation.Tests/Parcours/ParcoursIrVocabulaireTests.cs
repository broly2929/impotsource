using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Modules.Ir.Phrases;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Vocabulaire du parcours (D50, § 6 de la note de cadrage) : tout terme technique connu présent dans un texte affiché a une entrée de glossaire ; aucun sigle seul ; aucun verbe de conseil.
/// Exceptions nommées (décision de l'orchestrateur, J33, étape 2), à l'occasion des entrées communes « Micro-BIC (régime des micro-entreprises) », « Régime réel (bénéfice réel) » et de l'explication de « Revenus distribués »
/// (« Bénéfices d'une société », terme du CGI art. 109). (1) « bénéfices? » : exception GLOBALE à tous les textes du parcours de l'IR (pas seulement ces entrées), motif identique à celui de ParcoursLmnpVocabulaireTests ;
/// elle ne vise que le nom « bénéfice » ou « bénéfices » : « bénéficier » reste signalé. (2) Le terme exact « Micro-BIC (régime des micro-entreprises) », nom officiel du régime, est seul exempté de la règle du sigle
/// (égalité de chaîne ; aucun autre texte n'est exempté).
/// Les phrases « Renseigné dans la vue experte : … » reprennent les libellés de la vue experte et en sont exclues (elles ne sont pas des textes propres du parcours).
/// </summary>
public class ParcoursIrVocabulaireTests
{
    // Liste figée des termes techniques de la note de cadrage (§ 1) : minuscules, comparés sans tenir compte de la casse.
    private static readonly string[] Termes =
    [
        "prélèvement à la source", "retenue à la source", "acompte", "prélèvements sociaux", "parent isolé", "case t", "case l", "résidence alternée", "enfant à charge", "frais réels",
        "déduction forfaitaire", "pacte civil de solidarité", "séparé", "abattement", "décote", "quotient familial", "revenu fiscal de référence", "revenu brut global", "droits simples",
        "plafonnement", "moins-values", "micro-foncier", "déficit", "mutualisation", "avance de janvier", "salaire net imposable", "situation de famille", "pensions",
        "prélèvement forfaitaire", "revenus fonciers", "services à la personne", "frais de garde", "option pour le barème", "seuil de mise en recouvrement", "dividendes", "régime réel",
        "location meublée", "plan d'épargne retraite", "plafond de déduction", "dons aux œuvres", "enfants scolarisés", "crédit d'impôt", "réduction d'impôt", "contribution exceptionnelle",
        "contribution différentielle", "produits de placement à revenu fixe",
    ];

    // Sigles de la liste, comparés en respectant la casse, comme des mots entiers (« PAS » n'est pas « pas »).
    private static readonly string[] Sigles = ["CSG", "CEHR", "CDHR", "PFU", "PAS"];

    // Mots de conseil de tests/ImpotSource.Optimiseur.Tests/LibellesTests.cs (liste reprise telle quelle).
    private static readonly string[] MotsInterdits =
    [
        "choisi", "optez", "opter", "recommand", "meilleur", "conseil", "économis", "economis", "privilégi", "privilegi", "avantag", "gagn", "profit",
        "intéressant", "interessant", "devez", "devriez", "il faut", "mieux", "optimal", "idéal", "ideal", "préférable", "preferable", "bénéfic", "benefic",
        "épargnez", "epargnez", "faites", "pensez", "nous vous",
    ];

    // Formules neutralisées avant le balayage de conseil : questions posées comme des faits (« Avez-vous choisi… », note de cadrage § 2), noms de rubriques, noms de prestations.
    private static readonly string[] FormulesNeutres =
    [
        "avez-vous choisi", "a-t-il choisi", "avantages en nature", "saisies faites",
    ];

    // Exception nommée : le nom « bénéfice » ou « bénéfices » (même motif que ParcoursLmnpVocabulaireTests).
    private static readonly Regex NomBenefice = new(@"bénéfices?", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    // Exception nommée : le terme exact de l'entrée commune, nom officiel du régime.
    private const string TermeMicroBic = "Micro-BIC (régime des micro-entreprises)";

    // Bandeaux communs, exclus du balayage des mots de conseil par une exception nommée : mention légale de SPEC § 1 et mention du bloc des phrases (elles contiennent « conseil » pour nier tout conseil).
    private static readonly string[] BandeauxCommuns = [ResultatEnPhrases.MentionLegale, ResultatEnPhrases.MentionNeConseillePas];

    /// <summary>Textes du résultat en phrases (J30) : toutes les phrases affichées sur le corpus de golden et de saisies fictives (montants conservés), le titre, la liaison, la phrase neutre et les mentions.</summary>
    internal static IEnumerable<string> TextesDesPhrases()
    {
        var textes = new HashSet<string>(StringComparer.Ordinal)
        {
            ResultatEnPhrases.Titre, ResultatEnPhrases.TitreOrigine, ResultatEnPhrases.PhraseNeutre, ResultatEnPhrases.LiaisonEtapes,
        };

        // D51 (J31) : messages de refus M1, M2 et M3 (plafonds d'épargne retraite), affichés dans les phrases à la place de la phrase neutre.
        foreach (var motif in Enum.GetValues<MotifRefusEpargneRetraite>())
        {
            textes.Add(RefusEpargneRetraiteException.Texte(motif));
        }

        foreach (var vm in ParcoursIrPhrasesTests.Corpus().Concat(ParcoursIrPhrasesTests.SaisiesSupplementaires()))
        {
            foreach (var phrase in ParcoursIrPhrasesTests.Phrases(vm).Phrases)
            {
                textes.Add(phrase.Texte);
            }
        }

        return textes;
    }

    internal static IEnumerable<string> TextesAffiches(ParcoursIr p)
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

        foreach (var texte in new[] { ParcoursIr.TitreRenvois, ParcoursIr.TitreLectureSeule, ParcoursIr.TitreGlossaire, ParcoursIr.TitreZoneAcomptes })
        {
            yield return texte;
        }

        foreach (var r in p.Renvois)
        {
            yield return r.Texte;
        }

        // Renvoi affiché quand M1 est à « oui » (état de session, aucune case écrite).
        p.Q("M1").Reponse = "oui";
        yield return p.RenvoiLocationMeublee;
        p.Q("M1").Reponse = string.Empty;
    }

    internal static IEnumerable<string> TextesDeCouple(ParcoursIr p)
    {
        // Variantes « couple » des questions (R1, R3) : lues en passant le foyer en couple.
        var origine = p.Formulaire["Situation"].Texte;
        p.Formulaire["Situation"].Texte = "M";
        foreach (var q in p.Questions)
        {
            yield return q.Texte;
        }

        p.Formulaire["Situation"].Texte = origine;
    }

    private static IEnumerable<string> TextesDuGlossaire(ParcoursIr p) =>
        p.Glossaire.Entrees.SelectMany(e => new[] { e.Terme, e.MotSimple, e.Explication });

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

    private static IReadOnlyList<string> Sigles2Majuscules(string texte) =>
        texte == TermeMicroBic ? [] : Regex.Matches(Regex.Replace(texte, @"\([^)]*\)", " "), @"[A-ZÀ-ÖØ-Þ]{2,}", RegexOptions.CultureInvariant).Select(m => m.Value).ToList();

    private static IReadOnlyList<string> MotsDeConseil(string texte)
    {
        var propre = NomBenefice.Replace(texte, " ");
        foreach (var f in BandeauxCommuns.Concat(FormulesNeutres))
        {
            propre = propre.Replace(f, " ", StringComparison.OrdinalIgnoreCase);
        }

        return MotsInterdits.Where(m => propre.Contains(m, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    [Fact]
    public void Les_trois_detecteurs_fonctionnent()
    {
        var vide = new Glossaire([], "x");
        Assert.Equal(["décote"], TermesSansTraduction("Une décote s'applique.", vide));
        Assert.Equal(["PAS"], TermesSansTraduction("Le PAS est retenu.", vide));
        Assert.Empty(TermesSansTraduction("Ce n'est pas la fin.", vide));
        Assert.Equal(["CSG"], Sigles2Majuscules("La CSG déductible (CSG)"));
        Assert.Empty(Sigles2Majuscules("Case T (PAS) du 1er janvier, ImpotSource"));
        Assert.Contains("optez", MotsDeConseil("Optez pour les frais réels"));
        Assert.Contains("il faut", MotsDeConseil("Il faut déclarer"));
        Assert.Empty(MotsDeConseil("Avez-vous choisi de déduire vos frais réels ?"));
        // Exceptions nommées de J33 : le nom « bénéfice(s) » est admis, « bénéficier » reste signalé ; seul le terme exact du Micro-BIC est exempté du sigle.
        Assert.Empty(MotsDeConseil("Bénéfices d'une société"));
        Assert.Equal(["bénéfic"], MotsDeConseil("Vous pouvez bénéficier de ce régime"));
        Assert.Empty(Sigles2Majuscules("Micro-BIC (régime des micro-entreprises)"));
        Assert.Equal(["BIC"], Sigles2Majuscules("Le régime Micro-BIC"));
    }

    [Fact]
    public void Tout_terme_technique_present_dans_un_texte_affiche_a_une_entree_de_glossaire()
    {
        var (_, p) = OutilsParcours.Nouveau();
        var textes = TextesAffiches(p).Concat(TextesDeCouple(p)).Concat(TextesDesPhrases()).ToList();
        Assert.True(textes.Count > 150);
        foreach (var texte in textes)
        {
            var sans = TermesSansTraduction(texte, p.Glossaire).ToList();
            Assert.True(sans.Count == 0, $"terme technique sans traduction : {string.Join(", ", sans)} — « {texte} »");
        }
    }

    [Fact]
    public void Aucun_sigle_seul_dans_les_textes_du_parcours_les_codes_de_case_sont_entre_parentheses()
    {
        var (_, p) = OutilsParcours.Nouveau();
        foreach (var texte in TextesAffiches(p).Concat(TextesDeCouple(p)).Concat(TextesDuGlossaire(p)).Concat(TextesDesPhrases()))
        {
            Assert.True(Sigles2Majuscules(texte).Count == 0, $"sigle seul : {string.Join(", ", Sigles2Majuscules(texte))} — « {texte} »");
        }

        Assert.All(p.Questions, q => Assert.True(q.CodesAffiches.Length == 0 || (q.CodesAffiches.StartsWith('(') && q.CodesAffiches.EndsWith(')'))));
    }

    [Fact]
    public void Aucun_verbe_de_conseil_dans_les_textes_du_parcours()
    {
        var (_, p) = OutilsParcours.Nouveau();
        foreach (var texte in TextesAffiches(p).Concat(TextesDeCouple(p)).Concat(TextesDuGlossaire(p)).Concat(TextesDesPhrases()))
        {
            Assert.True(MotsDeConseil(texte).Count == 0, $"mot de conseil : {string.Join(", ", MotsDeConseil(texte))} — « {texte} »");
        }
    }

    [Fact]
    public void Les_mentions_legales_du_bloc_des_phrases_sont_exclues_du_balayage_de_conseil_par_une_exception_nommee()
    {
        foreach (var bandeau in BandeauxCommuns)
        {
            Assert.Contains("conseil", bandeau, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(MotsDeConseil(bandeau));
        }

        Assert.Equal(["conseil"], MotsDeConseil("Un conseil. " + ResultatEnPhrases.MentionLegale));
        Assert.Empty(Sigles2Majuscules(ResultatEnPhrases.MentionLegale));
        Assert.Empty(Sigles2Majuscules(ResultatEnPhrases.MentionNeConseillePas));
    }

    [Fact]
    public void Chaque_terme_officiel_entre_parentheses_dans_les_phrases_a_une_entree_de_glossaire()
    {
        var (_, p) = OutilsParcours.Nouveau();
        var termes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var texte in TextesDesPhrases())
        {
            foreach (Match m in Regex.Matches(texte, @"\((?<terme>[^)]+)\)", RegexOptions.CultureInvariant))
            {
                // Une parenthèse qui énumère des exemples (phrase 8 : « intérêts, dividendes, plus-values… ») n'est pas un terme officiel.
                // Une parenthèse « case 6PS » ou « cases 6PS et 6PT » (messages de refus M1 à M3, D51) renvoie à une case de la déclaration, pas à un terme du glossaire.
                var terme = m.Groups["terme"].Value;
                if (!terme.Contains(',', StringComparison.Ordinal) && !Regex.IsMatch(terme, @"^cases? [0-9][A-Z]{2}( et [0-9][A-Z]{2})?$", RegexOptions.CultureInvariant))
                {
                    termes.Add(terme);
                }
            }
        }

        // Les termes officiels des phrases du rapport (§ D) ; « acomptes » est le pluriel de l'entrée « Acompte », « plafonds de déduction » (M3) celui de « Plafond de déduction ».
        Assert.True(termes.Count >= 11, string.Join(" | ", termes));
        foreach (var terme in termes)
        {
            var entree = p.Glossaire.Trouver(terme) ?? p.Glossaire.Trouver(terme == "acomptes" ? "acompte" : terme == "plafonds de déduction" ? "plafond de déduction" : terme) ?? p.Glossaire.Trouver(terme.Replace(" négatif", string.Empty, StringComparison.Ordinal)); // « impôt sur le revenu net négatif » (phrase 1b) : couvert par l'entrée « Impôt sur le revenu net ».
            Assert.True(entree is not null, "terme officiel sans entrée de glossaire : " + terme);
        }
    }

    [Fact]
    public void La_liste_figee_des_termes_techniques_est_complete()
    {
        Assert.Equal(46, Termes.Length);
        Assert.Equal(Termes.Length, Termes.Distinct(StringComparer.Ordinal).Count());
    }
}
