using System.Collections.Generic;
using ImpotSource.Presentation.Import.Lecture;

namespace ImpotSource.Presentation.Import.Avis;

/// <summary>
/// Nature d'un avis d'impôt sur le revenu au regard du millésime de l'application (J39, D58) : l'avis des revenus du millésime (revenus 2025) ou celui des revenus précédents (revenus 2024), dont seuls les reports
/// (déficits des locations meublées, plafond d'épargne retraite) sont applicables, toujours « à vérifier ».
/// </summary>
public enum NatureAvisImpotRevenu
{
    /// <summary>Avis des revenus du millésime : le revenu fiscal de référence est lu ; les déficits et le plafond imprimés concernent la déclaration suivante (hors millésime), montrés sans être applicables.</summary>
    Millesime,

    /// <summary>Avis des revenus précédents : seuls les reports sont applicables (« à vérifier ») ; le revenu fiscal de référence et les taux ne sont pas ceux du millésime.</summary>
    MillesimePrecedent,
}

/// <summary>
/// Résultat de la lecture d'un avis d'impôt sur le revenu (J39, étape 1, passe A ; D58) : avis lu (valeurs typées, contrôles, rappels) ou refus typé avec un message en français (jamais de contenu du PDF). Ne touche aucun
/// module. Les valeurs réutilisent <see cref="ValeurAvis"/> : <see cref="ValeurAvis.ControleSeul"/> vrai = jamais applicable (motif en clair), <see cref="ValeurAvis.Cle"/> = code de la case de la déclaration visée (« 5GA »,
/// « 6PS ») ou clé provisoire du module Taxe foncière.
/// </summary>
public sealed class ResultatAvisImpotRevenu
{
    private ResultatAvisImpotRevenu(
        MotifImport? motif,
        string message,
        int? anneeLue,
        int anneeRevenus,
        NatureAvisImpotRevenu? nature,
        IReadOnlyList<ValeurAvis> valeurs,
        IReadOnlyList<ControleAvis> controles,
        IReadOnlyList<string> rappels,
        DocumentLu? document)
    {
        Motif = motif;
        Message = message;
        AnneeLue = anneeLue;
        AnneeRevenus = anneeRevenus;
        Nature = nature;
        Valeurs = valeurs;
        Controles = controles;
        Rappels = rappels;
        Document = document;
    }

    public bool EstReconnu => Motif is null;

    public MotifImport? Motif { get; }

    public string Message { get; }

    /// <summary>Année lue sur l'avis quand son millésime est refusé ; nulle si elle est illisible ou si le refus a une autre cause.</summary>
    public int? AnneeLue { get; }

    /// <summary>Année des revenus de l'avis lu (0 en cas de refus).</summary>
    public int AnneeRevenus { get; }

    /// <summary>Nature de l'avis lu ; nulle en cas de refus.</summary>
    public NatureAvisImpotRevenu? Nature { get; }

    public IReadOnlyList<ValeurAvis> Valeurs { get; }

    public IReadOnlyList<ControleAvis> Controles { get; }

    public IReadOnlyList<string> Rappels { get; }

    /// <summary>Document lu par le moteur (descripteur compris) ; nul en cas de refus.</summary>
    internal DocumentLu? Document { get; }

    internal static ResultatAvisImpotRevenu Refus(MotifImport motif, string message, int? anneeLue) => new(motif, message, anneeLue, 0, null, [], [], [], null);

    internal static ResultatAvisImpotRevenu Reussi(
        int anneeRevenus, NatureAvisImpotRevenu nature, IReadOnlyList<ValeurAvis> valeurs, IReadOnlyList<ControleAvis> controles, IReadOnlyList<string> rappels, DocumentLu document) =>
        new(null, string.Empty, null, anneeRevenus, nature, valeurs, controles, rappels, document);
}
