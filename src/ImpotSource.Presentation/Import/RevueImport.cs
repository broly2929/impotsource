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

    public IReadOnlyList<LigneRevue> Lignes { get; }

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
