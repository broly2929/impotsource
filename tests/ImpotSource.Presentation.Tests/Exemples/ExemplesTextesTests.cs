using System.Text.RegularExpressions;
using ImpotSource.Presentation.Exemples;

namespace ImpotSource.Presentation.Tests.Exemples;

/// <summary>
/// Textes des foyers types (J33, D50) : titres et phrases mot pour mot (rapport du verificateur-fiscal du 2026-12-03), libellés du bouton, du menu, de la fenêtre et du bandeau ; aucun verbe de conseil (même liste que les tests de
/// vocabulaire des parcours), aucun sigle seul hors parenthèses, aucun identifiant de code.
/// </summary>
public class ExemplesTextesTests
{
    // Liste reprise telle quelle de ParcoursIrVocabulaireTests (mots de conseil de LibellesTests de l'optimiseur).
    private static readonly string[] MotsInterdits =
    [
        "choisi", "optez", "opter", "recommand", "meilleur", "conseil", "économis", "economis", "privilégi", "privilegi", "avantag", "gagn", "profit",
        "intéressant", "interessant", "devez", "devriez", "il faut", "mieux", "optimal", "idéal", "ideal", "préférable", "preferable", "bénéfic", "benefic",
        "épargnez", "epargnez", "faites", "pensez", "nous vous",
    ];

    private static readonly (string Identifiant, string Titre, string Phrase, string Module, string Golden)[] Attendus =
    [
        ("couple-salarie-deux-enfants", "Couple salarié, deux enfants",
            "Couple marié, deux salaires, deux enfants, des frais de garde hors du domicile et un enfant au collège ; prélèvement à la source sur les deux salaires.", "ir", "simulateur-j8-T02"),
        ("proprietaire-plus-de-75-ans", "Propriétaire de plus de 75 ans",
            "Propriétaire né(e) le 10 mai 1949, une part, revenu fiscal de référence de 12 792 €, qui habite le logement (habitation principale).", "taxe-fonciere",
            "tfp-S1391-12792-1391-1-part-rfr-12792-seuil-12-793"),
        ("studio-meuble-premiere-annee", "Studio meublé, première année",
            "Studio meublé acheté en février, loué à partir de mars, avec un emprunt, au régime réel : résultat négatif (déficit) de 300 €.", "lmnp", "lmnp-guide-G1"),
        ("salarie-location-meublee-micro", "Salarié, location meublée au micro",
            "Célibataire né(e) en 1980, salarié(e), qui loue un logement meublé (location de longue durée) au régime simplifié (micro-BIC) : 10 000 € de loyers.", "lmnp", "simulateur-j15-L01"),
        ("couple-emploi-domicile-dons", "Couple, emploi à domicile et dons",
            "Couple marié, nés en 1952 et 1954, avec des pensions, des revenus d'actions (dividendes), des dons et un emploi à domicile.", "ir", "simulateur-j8-T04"),
        ("bilan-comptable-seul", "Bilan du comptable seul",
            "Studio loué toute l'année, au régime réel, dont le document du comptable ne montre que le terrain et les constructions : résultat de 3 240 €.", "lmnp", "lmnp-guide-G4"),
    ];

    /// <summary>Tous les textes affichés par la fonction ; chacun est non vide et le catalogue compte six exemples (un balayage sur rien ne prouverait rien).</summary>
    private static List<string> Textes()
    {
        Assert.Equal(6, CatalogueExemples.Exemples.Count);
        var textes = CatalogueExemples.Exemples.SelectMany(e => new[] { e.Titre, e.Phrase })
            .Concat([TextesExemples.LibelleBouton, TextesExemples.LibelleMenu, TextesExemples.TitreFenetre, TextesExemples.Introduction, TextesExemples.LibelleOuvrir, TextesExemples.LibelleAnnuler, TextesExemples.Bandeau, TextesExemples.PrefixeNom]).ToList();
        Assert.All(textes, t => Assert.NotEmpty(t));
        return textes;
    }

    /// <summary>Sigle seul : mot de deux lettres majuscules ou plus, hors des parenthèses.</summary>
    private static bool ContientSigleSeul(string texte) => Regex.IsMatch(Regex.Replace(texte, @"\([^)]*\)", " "), @"\b[A-ZÉ][A-ZÉ0-9]+\b");

    /// <summary>Identifiant de code : accent grave, nameof, « Type.Membre » en PascalCase, ou code de case de la déclaration (chiffre puis deux lettres majuscules).</summary>
    private static bool ContientIdentifiantDeCode(string texte) =>
        texte.Contains('`', StringComparison.Ordinal) || texte.Contains("nameof", StringComparison.Ordinal) || Regex.IsMatch(texte, @"\b[A-Z][a-z]+[A-Z]\w*\.[A-Z]\w+") || Regex.IsMatch(texte, @"\b[0-9][A-Z]{2}\b")
        || Regex.IsMatch(texte, @"\b[A-Z][a-z]+\.[A-Z][a-z]+\b");

    [Fact]
    public void Les_detecteurs_voient_un_sigle_et_un_identifiant_et_laissent_passer_un_sigle_entre_parentheses()
    {
        Assert.True(ContientSigleSeul("Le RFR du foyer"));
        Assert.True(ContientSigleSeul("Régime (micro-BIC) et PAS"));
        Assert.False(ContientSigleSeul("Régime simplifié (micro-BIC) : 10 000 € de loyers."));
        Assert.False(ContientSigleSeul("Exemple fictif : Couple marié"));
        Assert.True(ContientIdentifiantDeCode("La case 5NY"));
        Assert.True(ContientIdentifiantDeCode("Voir `ModuleIr`"));
        Assert.True(ContientIdentifiantDeCode("Voir Resultat.Total"));
        Assert.False(ContientIdentifiantDeCode("Revenu de 10 000 € en 2025"));
    }

    [Fact]
    public void Les_titres_phrases_modules_et_golden_sont_ceux_du_rapport_mot_pour_mot()
    {
        Assert.Equal(Attendus.Length, CatalogueExemples.Exemples.Count);
        foreach (var (identifiant, titre, phrase, module, golden) in Attendus)
        {
            var exemple = Assert.Single(CatalogueExemples.Exemples, e => e.Identifiant == identifiant);
            Assert.Equal(titre, exemple.Titre);
            Assert.Equal(phrase, exemple.Phrase);
            Assert.Equal(module, exemple.IdentifiantModule);
            Assert.Equal(golden, exemple.GoldenOrigine);
        }

        Assert.Equal(Attendus.Select(a => a.Identifiant), CatalogueExemples.Exemples.Select(e => e.Identifiant));
    }

    [Fact]
    public void Les_libelles_du_bouton_du_menu_de_la_fenetre_et_du_bandeau_sont_ceux_de_la_demande()
    {
        Assert.Equal("Ouvrir un exemple", TextesExemples.LibelleBouton);
        Assert.Equal("Ouvrir un _exemple…", TextesExemples.LibelleMenu);
        Assert.Equal("Exemple fictif : ", TextesExemples.PrefixeNom);
        Assert.StartsWith("Exemple fictif", TextesExemples.Bandeau, StringComparison.Ordinal);
        Assert.All([TextesExemples.TitreFenetre, TextesExemples.Introduction, TextesExemples.LibelleOuvrir, TextesExemples.LibelleAnnuler], t => Assert.NotEmpty(t));
    }

    [Fact]
    public void Aucun_texte_ne_contient_un_mot_de_conseil()
    {
        foreach (var texte in Textes())
        {
            Assert.All(MotsInterdits, mot => Assert.DoesNotContain(mot, texte, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Aucun_texte_ne_contient_un_sigle_seul_hors_parentheses()
    {
        foreach (var texte in Textes())
        {
            Assert.False(ContientSigleSeul(texte), texte);
        }
    }

    [Fact]
    public void Aucun_texte_ne_contient_un_identifiant_de_code()
    {
        foreach (var texte in Textes())
        {
            Assert.False(ContientIdentifiantDeCode(texte), texte);
        }
    }

    [Fact]
    public void Les_identifiants_de_module_sont_ceux_des_modules_de_la_coquille()
    {
        var coquille = new ImpotSource.Presentation.Modules.Coquille(new MainViewModel(Outils.Parametres));
        Assert.Equal(6, CatalogueExemples.Exemples.Count);
        var identifiants = coquille.Modules.Select(m => m.Identifiant).ToHashSet(StringComparer.Ordinal);
        Assert.All(CatalogueExemples.Exemples, e => Assert.Contains(e.IdentifiantModule, identifiants));
    }
}
