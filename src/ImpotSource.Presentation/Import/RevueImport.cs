using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Presentation.Import;

/// <summary>Une ligne de l'écran de revue, déjà mise en forme pour l'affichage (lecture seule).</summary>
public sealed record LigneRevue(string Code, string Libelle, string Valeur, string Statut, string Motif, StatutImport StatutBrut);

/// <summary>
/// ViewModel de l'écran de revue de l'import (D32) : en lecture seule, sans commande ; la vue ne fait qu'afficher et renvoyer « Appliquer » ou « Annuler ». Ne porte que les couples
/// (case, valeur) mis en forme ; une ligne ignorée affiche le texte lu, tronqué à 40 caractères, en mémoire seulement.
/// </summary>
public sealed class RevueImport
{
    internal const string LibelleAVerifier = "à vérifier";
    internal const string LibelleAnneePrecedente = "année précédente, à vérifier";

    /// <summary>Marque d'un champ obligatoire que l'import n'a pas su lire (D36) : la situation de famille non lue ; distincte de « à vérifier », le champ est vide.</summary>
    internal const string LibelleASaisir = "À saisir";

    private const string LibelleRepris = "repris";
    private const string LibelleIgnore = "ignoré";

    internal RevueImport(ImportDeclaration import)
    {
        Millesime = import.Millesime;
        AnneePrecedente = import.AnneePrecedente;
        NombreRepris = import.NombreRepris;
        NombreAVerifier = import.NombreAVerifier;
        NombreIgnores = import.NombreIgnores;
        Lignes = import.Lignes.Select(l => new LigneRevue(l.Code, l.Libelle, Afficher(l), Statut(l.Statut, import.AnneePrecedente), l.Motif ?? string.Empty, l.Statut)).ToList();
    }

    /// <summary>Millésime (année des revenus) du PDF.</summary>
    public int Millesime { get; }

    /// <summary>Vrai si le PDF est du millésime précédent.</summary>
    public bool AnneePrecedente { get; }

    /// <summary>« Déclaration des revenus 2025 » ; « Déclaration des revenus 2024 (année précédente) ».</summary>
    public string Titre => string.Create(CultureInfo.InvariantCulture, $"Déclaration des revenus {Millesime}") + (AnneePrecedente ? " (année précédente)" : string.Empty);

    /// <summary>Avertissement pour un PDF du millésime précédent ; null sinon.</summary>
    public string? Avertissement => AnneePrecedente
        ? string.Create(CultureInfo.InvariantCulture, $"Ce PDF est celui des revenus {Millesime}, année précédente : vérifiez chaque valeur avant de vous y fier.")
        : null;

    /// <summary>
    /// Consigne fixe de la fenêtre (J54, D73 ; la vue n'écrit aucun texte) : la déclaration complète le foyer ouvert et ne modifie pas les cases qu'elle ne contient pas. Aucun montant.
    /// </summary>
    public string Consigne => "Vérifiez la liste ci-dessous avant d'appliquer. Rien n'est enregistré : les cases lues complètent votre foyer ouvert, à enregistrer ensuite. Les cases que cette déclaration ne contient pas ne sont pas modifiées : relisez-les après l'import.";

    public IReadOnlyList<LigneRevue> Lignes { get; }

    /// <summary>Message affiché par la vue quand le presse-papiers du système est occupé et que la copie échoue (J39b).</summary>
    public const string MessageCopieImpossible = "La copie a échoué : le presse-papiers est occupé par une autre application. Réessayez dans un instant.";

    /// <summary>
    /// Texte copié pour les lignes sélectionnées (J39b) : une ligne de texte par ligne, cinq colonnes (case, libellé, valeur, statut, motif) séparées par des tabulations, sans en-tête, dans l'ordre reçu ;
    /// lignes séparées par « \r\n » (presse-papiers Windows), sans fin de ligne finale ; vide si aucune ligne. Une tabulation ou un retour à la ligne dans un champ est remplacé par une espace,
    /// de sorte qu'aucun séparateur n'apparaisse dans une valeur. Ensuite, un champ dont le premier caractère est « = », « + », « - » ou « @ » est préfixé d'une apostrophe (« ' »)
    /// pour neutraliser l'injection de formule dans un tableur ; seul le premier caractère compte (un champ qui commence par une espace suivie d'un de ces caractères est inchangé), un champ vide est inchangé.
    /// Choix assumé : un montant négatif (« -500 ») est lui aussi préfixé (« '-500 »). Fonction pure : le presse-papiers lui-même relève de la vue.
    /// </summary>
    public static string TexteCopie(IEnumerable<LigneRevue> lignes) =>
        string.Join("\r\n", lignes.Select(l => string.Join('\t', Neutraliser(l.Code), Neutraliser(l.Libelle), Neutraliser(l.Valeur), Neutraliser(l.Statut), Neutraliser(l.Motif))));

    private static string Neutraliser(string champ)
    {
        var propre = champ.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
        return propre.Length > 0 && propre[0] is '=' or '+' or '-' or '@' ? "'" + propre : propre;
    }

    public int NombreRepris { get; }

    public int NombreAVerifier { get; }

    public int NombreIgnores { get; }

    /// <summary>« Repris : 3 — À vérifier : 12 — Ignorés : 2 ».</summary>
    public string Compteurs => string.Create(CultureInfo.InvariantCulture, $"Repris : {NombreRepris} — À vérifier : {NombreAVerifier} — Ignorés : {NombreIgnores}");

    private static string Statut(StatutImport statut, bool anneePrecedente) => statut switch
    {
        StatutImport.Repris => LibelleRepris,
        StatutImport.AVerifier => anneePrecedente ? LibelleAnneePrecedente : LibelleAVerifier,
        _ => LibelleIgnore,
    };

    /// <summary>Valeur affichée : euros mis en forme pour un montant, « coché » pour une case, libellé de la situation ; sinon le texte tel quel (une ligne ignorée affiche le texte lu).</summary>
    private static string Afficher(LigneImport ligne)
    {
        if (ligne.Statut == StatutImport.Ignore)
        {
            return ligne.Valeur;
        }

        var definition = Catalogue.Champs.FirstOrDefault(c => c.Code == ligne.Code);
        return definition?.Type switch
        {
            TypeChamp.Montant when decimal.TryParse(ligne.Valeur, NumberStyles.None, CultureInfo.InvariantCulture, out var montant) => Formats.Euros(montant),
            TypeChamp.Case => "coché",
            TypeChamp.Situation => Catalogue.ChoixSituation.FirstOrDefault(o => o.Valeur == ligne.Valeur)?.Libelle ?? ligne.Valeur,
            _ => ligne.Valeur,
        };
    }
}
