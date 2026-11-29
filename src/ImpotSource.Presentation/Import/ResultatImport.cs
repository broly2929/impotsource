using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Presentation.Import;

/// <summary>Statut d'une ligne de l'écran de revue (D32).</summary>
public enum StatutImport
{
    /// <summary>Repris : situation de famille, années de naissance, personnes à charge, cases T, L, P, F.</summary>
    Repris,

    /// <summary>Renseigné mais à vérifier par l'utilisateur : montants et cases à cocher des revenus, charges, réductions, crédits et PAS.</summary>
    AVerifier,

    /// <summary>Non appliqué : toujours listé avec son motif.</summary>
    Ignore,
}

/// <summary>
/// Une ligne de l'écran de revue. <paramref name="Valeur"/> est le texte qui sera saisi dans le champ (« 52580 », « oui », « M », « 1952 ») pour une ligne reprise ou à vérifier ;
/// pour une ligne ignorée, le texte lu dans le PDF, tronqué à 40 caractères au plus (il n'est affiché que dans l'écran de revue et reste en mémoire jusqu'à « Appliquer » ou « Annuler »), ou vide. <paramref name="Motif"/> : motif de l'ignorance (null si la ligne est appliquée).
/// </summary>
public sealed record LigneImport(string Code, string Libelle, string Valeur, StatutImport Statut, string? Motif);

/// <summary>Résultat d'une analyse réussie : millésime du PDF et lignes dans l'ordre d'apparition (D32). Seuls les couples (case, valeur) sont conservés ; le texte lu d'une ligne ignorée (40 caractères au plus) est le seul extrait du PDF gardé en mémoire.</summary>
public sealed class ImportDeclaration
{
    internal ImportDeclaration(int millesime, bool anneePrecedente, IReadOnlyList<LigneImport> lignes)
    {
        Millesime = millesime;
        AnneePrecedente = anneePrecedente;
        Lignes = lignes;
    }

    /// <summary>Millésime (année des revenus) du PDF : celui du ViewModel ou le précédent.</summary>
    public int Millesime { get; }

    /// <summary>Vrai si le PDF est du millésime précédent : les lignes « à vérifier » portent le libellé « année précédente, à vérifier ».</summary>
    public bool AnneePrecedente { get; }

    public IReadOnlyList<LigneImport> Lignes { get; }

    public int NombreRepris => Lignes.Count(l => l.Statut == StatutImport.Repris);

    public int NombreAVerifier => Lignes.Count(l => l.Statut == StatutImport.AVerifier);

    public int NombreIgnores => Lignes.Count(l => l.Statut == StatutImport.Ignore);

    /// <summary>Lignes qui seront appliquées (reprises et à vérifier).</summary>
    public IEnumerable<LigneImport> LignesAppliquees => Lignes.Where(l => l.Statut != StatutImport.Ignore);
}

/// <summary>Échec typé de l'analyse (motif et message en français, sans contenu du PDF).</summary>
public sealed record ErreurImport(MotifImport Motif, string Message);

/// <summary>Résultat de l'analyse : soit un <see cref="ImportDeclaration"/>, soit une <see cref="ErreurImport"/>.</summary>
public sealed class ResultatAnalyse
{
    private ResultatAnalyse(ImportDeclaration? import, ErreurImport? erreur)
    {
        Import = import;
        Erreur = erreur;
    }

    public ImportDeclaration? Import { get; }

    public ErreurImport? Erreur { get; }

    public bool EstReussi => Import is not null;

    internal static ResultatAnalyse Reussi(ImportDeclaration import) => new(import ?? throw new ArgumentNullException(nameof(import)), null);

    internal static ResultatAnalyse Echec(MotifImport motif, string message) => new(null, new ErreurImport(motif, message));
}
