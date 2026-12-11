using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Presentation.Captures;

/// <summary>Nature d'un écran à capturer : la fenêtre principale (module, vue, onglet) ou une fenêtre secondaire.</summary>
public enum TypeEcranCapture
{
    FenetrePrincipale,
    FenetreSecondaire,
}

/// <summary>
/// Un écran ou une fenêtre à capturer (J42, étape 3). <paramref name="Module"/> (« ir », « lmnp », « taxe-fonciere ») et <paramref name="Vue"/> (« parcours », « experte ») décrivent la fenêtre principale ;
/// pour une fenêtre secondaire, <paramref name="Vue"/> désigne la fenêtre ; « accueil » (module et vue) désigne la page d'accueil (J47). <paramref name="Onglet"/> : en-têtes d'onglets à sélectionner, séparés par « &gt; » (un onglet puis son sous-onglet) ;
/// <paramref name="IdentifiantExemple"/> : foyer du catalogue d'exemples fictifs, vide pour le foyer « Sans titre » ; <paramref name="FichierPdf"/> : PDF fictif du dépôt lu par l'import, vide sinon ;
/// <paramref name="Source"/> : origine du contenu, reprise dans index.txt ; <paramref name="RaisonNonCapturee"/> : non nul si l'écran n'est pas capturé ;
/// <paramref name="DefilerVersRenvois"/> : le parcours de l'IR est défilé jusqu'à la zone des renvois (J50) ; <paramref name="ViaRenvoi"/> : la vue est ouverte en suivant le renvoi de l'IR vers l'onglet indiqué, depuis le parcours (J50).
/// </summary>
public sealed record EcranCapture(
    int Numero,
    string Nom,
    TypeEcranCapture Type,
    string Module,
    string Vue,
    string Onglet,
    string IdentifiantExemple,
    string FichierPdf,
    string Source,
    bool DeplierZones = false,
    string? RaisonNonCapturee = null,
    bool DefilerVersRenvois = false,
    bool ViaRenvoi = false);

/// <summary>Un fichier image du plan : un écran à une taille simulée.</summary>
public sealed record FichierCapture(EcranCapture Ecran, int Largeur, int Hauteur, string NomFichier);

/// <summary>
/// Plan des captures d'écran (J42, étape 3, cadrage § 3.3 et § 4) : liste figée des écrans et fenêtres, numéros stables (un écran retiré laisse un trou plutôt que de décaler la suite), deux tailles d'écran simulées.
/// Logique pure : aucune I/O ; l'outil de captures (tools/captures) l'exécute sous Windows.
/// </summary>
public static class PlanCaptures
{
    /// <summary>Tailles d'écran simulées (largeur, hauteur), dans l'ordre des fichiers.</summary>
    public static IReadOnlyList<(int Largeur, int Hauteur)> Tailles { get; } = [(1000, 600), (1920, 1080)];

    /// <summary>Écrans et fenêtres, dans l'ordre des numéros ; le 41 (onglet Mentions) puis les 42 et 43 (page d'accueil, J47) ont été ajoutés en fin pour ne pas décaler les numéros figés.</summary>
    public static IReadOnlyList<EcranCapture> Ecrans { get; } =
    [
        new(1, "01-ir-parcours-vide", TypeEcranCapture.FenetrePrincipale, "ir", "parcours", "", "", "", "foyer vide (Sans titre)"),
        new(2, "02-ir-parcours", TypeEcranCapture.FenetrePrincipale, "ir", "parcours", "", "couple-salarie-deux-enfants", "", "catalogue d'exemples fictifs : couple-salarie-deux-enfants"),
        new(3, "03-ir-experte-foyer", TypeEcranCapture.FenetrePrincipale, "ir", "experte", "Foyer", "couple-salarie-deux-enfants", "", "catalogue d'exemples fictifs : couple-salarie-deux-enfants"),
        new(4, "04-ir-experte-revenus", TypeEcranCapture.FenetrePrincipale, "ir", "experte", "Revenus", "couple-salarie-deux-enfants", "", "catalogue d'exemples fictifs : couple-salarie-deux-enfants"),
        new(5, "05-ir-experte-location-meublee", TypeEcranCapture.FenetrePrincipale, "ir", "experte", "Location meublée", "couple-salarie-deux-enfants", "", "catalogue d'exemples fictifs : couple-salarie-deux-enfants"),
        new(6, "06-ir-experte-charges", TypeEcranCapture.FenetrePrincipale, "ir", "experte", "Charges", "couple-salarie-deux-enfants", "", "catalogue d'exemples fictifs : couple-salarie-deux-enfants"),
        new(7, "07-ir-experte-reductions-credits", TypeEcranCapture.FenetrePrincipale, "ir", "experte", "Réductions et crédits", "couple-salarie-deux-enfants", "", "catalogue d'exemples fictifs : couple-salarie-deux-enfants"),
        new(8, "08-ir-experte-prelevement", TypeEcranCapture.FenetrePrincipale, "ir", "experte", "Prélèvement à la source", "couple-salarie-deux-enfants", "", "catalogue d'exemples fictifs : couple-salarie-deux-enfants"),
        new(9, "09-ir-experte-recapitulatif", TypeEcranCapture.FenetrePrincipale, "ir", "experte", "Récapitulatif", "couple-salarie-deux-enfants", "", "catalogue d'exemples fictifs : couple-salarie-deux-enfants"),
        new(10, "10-ir-experte-trace-impot", TypeEcranCapture.FenetrePrincipale, "ir", "experte", "Récapitulatif > Trace — impôt", "couple-salarie-deux-enfants", "", "catalogue d'exemples fictifs : couple-salarie-deux-enfants"),
        new(11, "11-ir-experte-trace-prelevement", TypeEcranCapture.FenetrePrincipale, "ir", "experte", "Récapitulatif > Trace — prélèvement à la source", "couple-salarie-deux-enfants", "", "catalogue d'exemples fictifs : couple-salarie-deux-enfants"),
        new(12, "12-ir-experte-variantes", TypeEcranCapture.FenetrePrincipale, "ir", "experte", "Variantes", "couple-salarie-deux-enfants", "", "catalogue d'exemples fictifs : couple-salarie-deux-enfants", DeplierZones: true),
        new(13, "13-lmnp-parcours-vide", TypeEcranCapture.FenetrePrincipale, "lmnp", "parcours", "", "", "", "foyer vide (Sans titre)"),
        new(14, "14-lmnp-parcours", TypeEcranCapture.FenetrePrincipale, "lmnp", "parcours", "", "studio-meuble-premiere-annee", "", "catalogue d'exemples fictifs : studio-meuble-premiere-annee"),
        new(15, "15-lmnp-parcours-micro", TypeEcranCapture.FenetrePrincipale, "lmnp", "parcours", "", "salarie-location-meublee-micro", "", "catalogue d'exemples fictifs : salarie-location-meublee-micro"),
        new(16, "16-lmnp-experte-biens", TypeEcranCapture.FenetrePrincipale, "lmnp", "experte", "Logements", "studio-meuble-premiere-annee", "", "catalogue d'exemples fictifs : studio-meuble-premiere-annee"),
        new(17, "17-lmnp-experte-titulaires", TypeEcranCapture.FenetrePrincipale, "lmnp", "experte", "Titulaires", "studio-meuble-premiere-annee", "", "catalogue d'exemples fictifs : studio-meuble-premiere-annee"),
        new(18, "18-lmnp-experte-reprise-annee-precedente", TypeEcranCapture.FenetrePrincipale, "lmnp", "experte", "Reprise de l'année précédente", "studio-meuble-premiere-annee", "", "catalogue d'exemples fictifs : studio-meuble-premiere-annee"),
        new(19, "19-lmnp-experte-resultat", TypeEcranCapture.FenetrePrincipale, "lmnp", "experte", "Résultat", "studio-meuble-premiere-annee", "", "catalogue d'exemples fictifs : studio-meuble-premiere-annee"),
        new(20, "20-lmnp-experte-cumul-2033c", TypeEcranCapture.FenetrePrincipale, "lmnp", "experte", "Cumul des amortissements et 2033-C", "studio-meuble-premiere-annee", "", "catalogue d'exemples fictifs : studio-meuble-premiere-annee"),
        new(21, "21-lmnp-experte-differes", TypeEcranCapture.FenetrePrincipale, "lmnp", "experte", "Suivi des différés", "studio-meuble-premiere-annee", "", "catalogue d'exemples fictifs : studio-meuble-premiere-annee"),
        new(22, "22-lmnp-experte-reprise-annee-suivante", TypeEcranCapture.FenetrePrincipale, "lmnp", "experte", "Reprise pour l'année suivante", "studio-meuble-premiere-annee", "", "catalogue d'exemples fictifs : studio-meuble-premiere-annee"),
        new(23, "23-lmnp-experte-trace", TypeEcranCapture.FenetrePrincipale, "lmnp", "experte", "Trace", "studio-meuble-premiere-annee", "", "catalogue d'exemples fictifs : studio-meuble-premiere-annee"),
        new(24, "24-lmnp-experte-aide", TypeEcranCapture.FenetrePrincipale, "lmnp", "experte", "Aide", "studio-meuble-premiere-annee", "", "catalogue d'exemples fictifs : studio-meuble-premiere-annee"),
        new(25, "25-lmnp-experte-biens-vide", TypeEcranCapture.FenetrePrincipale, "lmnp", "experte", "Logements", "", "", "foyer vide (Sans titre)"),
        new(26, "26-tf-parcours-vide", TypeEcranCapture.FenetrePrincipale, "taxe-fonciere", "parcours", "", "", "", "foyer vide (Sans titre)"),
        new(27, "27-tf-parcours", TypeEcranCapture.FenetrePrincipale, "taxe-fonciere", "parcours", "", "proprietaire-plus-de-75-ans", "", "catalogue d'exemples fictifs : proprietaire-plus-de-75-ans"),
        new(28, "28-tf-experte", TypeEcranCapture.FenetrePrincipale, "taxe-fonciere", "experte", "", "proprietaire-plus-de-75-ans", "", "catalogue d'exemples fictifs : proprietaire-plus-de-75-ans"),
        new(29, "29-relecture-avis-tf", TypeEcranCapture.FenetreSecondaire, "", "relecture-avis-tf", "", "", "", "relecture d'un document importé", RaisonNonCapturee: "Aucun PDF fictif de ce document dans le dépôt (les fabriques existent seulement dans les tests) : relecture non capturée."),
        new(30, "30-relecture-avis-ir", TypeEcranCapture.FenetreSecondaire, "", "relecture-avis-ir", "", "", "", "relecture d'un document importé", RaisonNonCapturee: "Aucun PDF fictif de ce document dans le dépôt (les fabriques existent seulement dans les tests) : relecture non capturée."),
        new(31, "31-relecture-liasse-nouveau-logement", TypeEcranCapture.FenetreSecondaire, "", "relecture-liasse", "", "", "", "relecture d'un document importé", RaisonNonCapturee: "Aucun PDF fictif de ce document dans le dépôt (les fabriques existent seulement dans les tests) : relecture non capturée."),
        new(32, "32-relecture-bilan", TypeEcranCapture.FenetreSecondaire, "", "relecture-bilan", "", "", "", "relecture d'un document importé", RaisonNonCapturee: "Aucun PDF fictif de ce document dans le dépôt (les fabriques existent seulement dans les tests) : relecture non capturée."),
        new(33, "33-revue-declaration", TypeEcranCapture.FenetreSecondaire, "", "revue-declaration", "", "", "declaration-2025-principale.pdf", "PDF fictif du dépôt : declaration-2025-principale.pdf, lu par l'import de la déclaration"),
        new(34, "34-exemples", TypeEcranCapture.FenetreSecondaire, "", "exemples", "", "", "", "catalogue d'exemples fictifs (liste complète)"),
        new(35, "35-aide-lmnp", TypeEcranCapture.FenetreSecondaire, "", "aide-lmnp", "", "studio-meuble-premiere-annee", "", "catalogue d'exemples fictifs : studio-meuble-premiere-annee"),
        new(36, "36-aide-tf", TypeEcranCapture.FenetreSecondaire, "", "aide-tf", "", "proprietaire-plus-de-75-ans", "", "catalogue d'exemples fictifs : proprietaire-plus-de-75-ans"),
        new(37, "37-a-propos", TypeEcranCapture.FenetreSecondaire, "", "a-propos", "", "", "", "foyer vide (Sans titre) ; contenu de la fenêtre À propos"),
        new(38, "38-empreinte", TypeEcranCapture.FenetreSecondaire, "", "empreinte", "", "", "empreinte-foyer-fictif.pdf", "PDF fictif du dépôt : empreinte-foyer-fictif.pdf, lu par la production d'empreinte"),
        new(39, "39-mot-de-passe", TypeEcranCapture.FenetreSecondaire, "", "mot-de-passe", "", "", "", "fenêtre seule, sans saisie"),
        new(40, "40-protection", TypeEcranCapture.FenetreSecondaire, "", "protection", "", "", "", "fenêtre seule, mode compte Windows proposé"),
        new(41, "41-lmnp-experte-mentions", TypeEcranCapture.FenetrePrincipale, "lmnp", "experte", "Mentions", "studio-meuble-premiere-annee", "", "catalogue d'exemples fictifs : studio-meuble-premiere-annee"),
        new(42, "42-accueil-vide", TypeEcranCapture.FenetrePrincipale, "accueil", "accueil", "", "", "", "foyer vide (Sans titre) ; page d'accueil"),
        new(43, "43-accueil-exemple", TypeEcranCapture.FenetrePrincipale, "accueil", "accueil", "", "couple-salarie-deux-enfants", "", "catalogue d'exemples fictifs : couple-salarie-deux-enfants ; page d'accueil, états des étapes"),
        new(44, "44-glossaire-ir", TypeEcranCapture.FenetreSecondaire, "", "glossaire-ir", "", "", "", "foyer vide (Sans titre) ; fenêtre du glossaire de l'impôt sur le revenu (bouton « Ouvrir le glossaire »)"),
        new(45, "45-renvois-ir", TypeEcranCapture.FenetrePrincipale, "ir", "parcours", "", "", "", "foyer vide (Sans titre) ; parcours de l'impôt sur le revenu défilé jusqu'aux renvois (J50)", DefilerVersRenvois: true),
        new(46, "46-renvoi-ir-onglet-variantes", TypeEcranCapture.FenetrePrincipale, "ir", "experte", "Variantes", "", "", "foyer vide (Sans titre) ; vue experte de l'impôt sur le revenu ouverte sur l'onglet « Variantes » en suivant le renvoi R1 du parcours (J50)", ViaRenvoi: true),
    ];

    /// <summary>Barre des tâches de l'écran simulé 1920 x 1080 (px), retranchée de la hauteur de la fenêtre ; le nom du fichier garde 1080.</summary>
    private const int BarreDesTaches = 40;

    /// <summary>Hauteur de la fenêtre principale pour un écran simulé : 1000 x 600 est la taille minimale de la fenêtre (inchangée) ; en 1080, la zone de travail (1040).</summary>
    public static int HauteurDeFenetre(int largeur, int hauteur) => largeur >= 1920 ? hauteur - BarreDesTaches : hauteur;

    /// <summary>Nom du fichier : « NN-ecran-vue-LARGEURxHAUTEUR.png ».</summary>
    public static string NomFichier(EcranCapture ecran, int largeur, int hauteur)
    {
        ArgumentNullException.ThrowIfNull(ecran);
        return string.Create(CultureInfo.InvariantCulture, $"{ecran.Nom}-{largeur}x{hauteur}.png");
    }

    /// <summary>Les fichiers à produire : chaque écran capturable aux deux tailles.</summary>
    public static IReadOnlyList<FichierCapture> Fichiers() =>
        Ecrans.Where(e => e.RaisonNonCapturee is null)
            .SelectMany(e => Tailles.Select(t => new FichierCapture(e, t.Largeur, t.Hauteur, NomFichier(e, t.Largeur, t.Hauteur))))
            .ToList();
}
