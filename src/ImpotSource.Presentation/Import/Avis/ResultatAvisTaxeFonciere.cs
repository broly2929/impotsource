using System.Collections.Generic;
using ImpotSource.Presentation.Import.Lecture;

namespace ImpotSource.Presentation.Import.Avis;

/// <summary>Niveau d'une valeur lue sur l'avis de taxe foncière (J38, D57) : lu, à vérifier (douteux ou non établi), ambigu (candidats montrés, aucun retenu) ou non trouvé (absent, ou colonne vide).</summary>
public enum NiveauValeurAvis
{
    Lu,
    AVerifier,
    Ambigu,
    NonTrouve,
}

/// <summary>
/// Valeur lue sur l'avis : <paramref name="Cle"/> (champ cible provisoire du module Taxe foncière, branché à l'étape 2 ; « controle.<i>poste</i> » pour une valeur de contrôle seul), <paramref name="Valeur"/> nulle sans valeur,
/// <paramref name="Motif"/> (pourquoi le niveau n'est pas « lu »), <paramref name="Page"/> (page du libellé lu, 0 si non trouvé), <paramref name="Candidats"/> d'une valeur ambiguë, <paramref name="Vide"/> : le document
/// n'imprime rien à cette place (colonne sans objet : la collectivité n'existe pas sur cet avis, sans erreur), <paramref name="ControleSeul"/> : jamais applicable au module.
/// </summary>
public sealed record ValeurAvis(
    string PosteId,
    string Cle,
    string Libelle,
    decimal? Valeur,
    NiveauValeurAvis Niveau,
    string? Motif,
    int Page,
    IReadOnlyList<decimal> Candidats,
    bool Vide,
    bool ControleSeul,
    string? TexteLu = null,
    string? MotifNonProposee = null,
    string? TexteProposee = null);

/// <summary>Contrôle de cohérence interne de l'avis, affiché (jamais enregistré) : <paramref name="Detail"/> donne les termes lus.</summary>
public sealed record ControleAvis(string Id, string Libelle, bool Evaluable, bool Reussi, string Detail);

/// <summary>
/// Résultat de la lecture d'un avis de taxe foncière (J38, étape 1) : avis lu (valeurs, contrôles, rappels à afficher) ou refus typé avec un message en français (jamais de contenu du PDF). Ne touche aucun module.
/// </summary>
public sealed class ResultatAvisTaxeFonciere
{
    private ResultatAvisTaxeFonciere(
        MotifImport? motif, string message, int millesime, IReadOnlyList<ValeurAvis> valeurs, IReadOnlyList<ControleAvis> controles, IReadOnlyList<string> rappels, DocumentLu? document = null)
    {
        Document = document;
        Motif = motif;
        Message = message;
        Millesime = millesime;
        Valeurs = valeurs;
        Controles = controles;
        Rappels = rappels;
    }

    public bool EstReconnu => Motif is null;

    /// <summary>Document lu avec les rétrogradations de l'adaptateur (taxes spéciales, dégrèvement, contrôles) appliquées aux niveaux et aux motifs ; nul en cas de refus. Sert à la relecture du module.</summary>
    internal DocumentLu? Document { get; }

    public MotifImport? Motif { get; }

    public string Message { get; }

    /// <summary>Année des revenus du millésime lu (0 en cas de refus).</summary>
    public int Millesime { get; }

    public IReadOnlyList<ValeurAvis> Valeurs { get; }

    public IReadOnlyList<ControleAvis> Controles { get; }

    /// <summary>Rappels à afficher avec les valeurs (ce que l'import ne fait pas, dégrèvement éventuel).</summary>
    public IReadOnlyList<string> Rappels { get; }

    internal static ResultatAvisTaxeFonciere Refus(MotifImport motif, string message) => new(motif, message, 0, [], [], []);

    internal static ResultatAvisTaxeFonciere Reussi(int millesime, IReadOnlyList<ValeurAvis> valeurs, IReadOnlyList<ControleAvis> controles, IReadOnlyList<string> rappels, DocumentLu document) =>
        new(null, string.Empty, millesime, valeurs, controles, rappels, document);
}
