using System.Collections.Generic;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Lecture;

/// <summary>Niveau de confiance d'une valeur lue (cadrage J35 § 3.5) : exactement trois, déterministes (aucun score). Même « lu », une valeur reste soumise à confirmation.</summary>
public enum NiveauConfiance
{
    /// <summary>Synonyme d'origine officielle, règle « même ligne » ou « code de ligne », contrôle de cohérence réussi quand le poste en a un.</summary>
    Lu,

    /// <summary>Synonyme constaté sur empreinte ou de cabinet, ou règle « colonne », ou contrôle de cohérence en échec ou non évaluable.</summary>
    AVerifier,

    /// <summary>Aucune valeur proposée : poste introuvable, valeur illisible ou ambiguë (jamais deviné).</summary>
    NonTrouveOuAmbigu,
}

/// <summary>
/// Valeur lue pour un poste : <paramref name="Valeur"/> nulle si non trouvé ou ambigu ; <paramref name="LibelleSource"/> : le repère tel que lu (40 caractères au plus, jamais la ligne entière) ;
/// <paramref name="Page"/> : page du repère (0 si non trouvé) ; <paramref name="Candidats"/> : montants candidats d'un poste ambigu (aucun n'est retenu).
/// <paramref name="ChampCible"/> nul : poste de contrôle seul (J37), montré en relecture sans être applicable.
/// <paramref name="TexteLu"/> (J38b) : texte du nombre tel qu'imprimé dans le document (« 20,0 », « 1 250 »), nul si aucun nombre n'a été lu ; sert à déduire sa précision (décimales affichées).
/// <paramref name="MotifNonProposee"/> (J53) : non nul, la valeur est montrée mais <b>jamais cochée par défaut</b> dans la relecture (un contrôle de cohérence l'a mise en doute ou n'a pas pu l'évaluer) ; il dit pourquoi et quoi faire.
/// <paramref name="TexteProposee"/> (J54) : valeur proposée qui n'est pas un nombre (la lettre de la situation de famille) ; <paramref name="Valeur"/> est alors nulle et la ligne de relecture montre ce texte.
/// <paramref name="Vide"/> (J38) : le libellé ou la colonne est lu et le document n'imprime <b>aucune valeur</b> (colonne sans objet, ligne sans montant) : ce n'est pas une erreur ; sans valeur, jamais « lu ».
/// </summary>
public sealed record ValeurLue(
    string PosteId,
    string? ChampCible,
    decimal? Valeur,
    string LibelleSource,
    int Page,
    NiveauConfiance Confiance,
    string? Motif,
    IReadOnlyList<decimal> Candidats,
    bool Vide = false,
    string? TexteLu = null,
    string? MotifNonProposee = null,
    string? TexteProposee = null);

/// <summary>Terme d'un contrôle de cohérence : poste et valeur lue (nulle si le poste n'a pas de valeur) ; <paramref name="Soustrait"/> : terme retranché de la somme (J37).</summary>
public sealed record TermeControle(string PosteId, decimal? Valeur, bool Soustrait = false);

/// <summary>
/// Résultat d'un contrôle « total = somme de postes » avec ses termes : <paramref name="Evaluable"/> si tous les postes ont une valeur ; <paramref name="Reussi"/> si évaluable et égal ;
/// <paramref name="SommeTermes"/> : somme des termes (moins les termes soustraits) quand évaluable ; <paramref name="Tolerance"/> : écart d'arrondi toléré en euros (0 : égalité stricte, J37) ;
/// <paramref name="Informatif"/> : l'échec met les postes « à vérifier » sans autre effet. Rien n'est corrigé.
/// </summary>
public sealed record ResultatControle(string Id, TermeControle Total, IReadOnlyList<TermeControle> Termes, bool Evaluable, bool Reussi, decimal? SommeTermes, decimal Tolerance = 0m, bool Informatif = false);

/// <summary>Document reconnu : descripteur, millésime (année des revenus), valeurs lues par poste (dans l'ordre du descripteur) et contrôles de cohérence.</summary>
public sealed record DocumentLu(DescripteurDocument Descripteur, int Millesime, IReadOnlyList<ValeurLue> Valeurs, IReadOnlyList<ResultatControle> Controles)
{
    /// <summary>Pages physiques retenues (numéro à partir de 1) par identifiant de page logique (J40) ; une page absente, ou présente en plusieurs exemplaires, n'y figure pas.</summary>
    public IReadOnlyDictionary<string, int> PagesRetenues { get; init; } = new Dictionary<string, int>();

    /// <summary>Contrôles croisés entre la liasse et les pages du cabinet (J40, D59), vides hors du cas « les deux lus » ; montrés en relecture, jamais enregistrés, ils ne rétrogradent aucune valeur.</summary>
    public IReadOnlyList<ControleCroise> ControlesCroises { get; init; } = [];

    /// <summary>Rappels propres à ce document, ajoutés à ceux du module visé (J40) : par exemple les pages du cabinet présentes mais illisibles.</summary>
    public IReadOnlyList<string> Rappels { get; init; } = [];

    /// <summary>Période de l'exercice imprimée sur la page de garde du cabinet (J40) ; <see cref="PeriodeExercice.NonLue"/> si le document n'est pas un bilan de cabinet ou si la garde est absente ou illisible.</summary>
    public PeriodeExercice PeriodeCabinet { get; init; }
}

/// <summary>Période de l'exercice lue sur la page de garde d'un bilan de cabinet (J40) : exercice civil de douze mois (du 1er janvier au 31 décembre), autre période, ou non lue.</summary>
public enum PeriodeExercice
{
    NonLue,
    CivileDouzeMois,
    Autre,
}

/// <summary>Issue d'un contrôle croisé : réussi (écart d'au plus la tolérance), en écart, ou non vérifiable (une des deux valeurs n'a pas été lue).</summary>
public enum EtatControleCroise
{
    Reussi,
    NonVerifiable,
    Ecart,
}

/// <summary>
/// Contrôle croisé entre une valeur du cabinet et une ligne de la liasse (J40, D59), avec ses textes de relecture : <paramref name="Libelle"/> (formule), <paramref name="Resultat"/>, <paramref name="Termes"/> (valeur de chaque côté),
/// <paramref name="Intitule"/> et <paramref name="Phrase"/> (une ligne : réussi, en écart de n €, non vérifiable) ; <paramref name="Ecart"/> : écart absolu en euros, nul si non vérifiable.
/// </summary>
public sealed record ControleCroise(string Id, string Libelle, string Resultat, IReadOnlyList<string> Termes, string Intitule, string Phrase, EtatControleCroise Etat, decimal? Ecart);

/// <summary>Résultat de la lecture d'un document : document reconnu, ou refus typé avec un message en français (jamais de contenu du PDF).</summary>
public sealed class ResultatLecture
{
    private ResultatLecture(DocumentLu? document, MotifImport? motif, string message, int? anneeLue = null, bool formatPresent = false)
    {
        FormatPresent = formatPresent;
        Document = document;
        Motif = motif;
        Message = message;
        AnneeLue = anneeLue;
    }

    /// <summary>Année lue sur le document quand son millésime est refusé (J38) ; nulle si elle est illisible ou si le refus a une autre cause.</summary>
    public int? AnneeLue { get; }

    /// <summary>Refus d'un document dont le format est <b>présent</b> sans être reconnu en entier (J40) : repère d'identité partiel (page manquante) ou page en plusieurs exemplaires. Faux si aucun repère du format n'est présent.</summary>
    public bool FormatPresent { get; }

    public DocumentLu? Document { get; }

    public MotifImport? Motif { get; }

    public string Message { get; }

    public bool EstReconnu => Document is not null;

    internal static ResultatLecture Reussi(DocumentLu document) => new(document, null, string.Empty);

    internal static ResultatLecture Refus(MotifImport motif, string message) => new(null, motif, message);

    internal static ResultatLecture Refus(MotifImport motif, string message, int? anneeLue) => new(null, motif, message, anneeLue);

    internal static ResultatLecture RefusFormatPresent(MotifImport motif, string message) => new(null, motif, message, null, true);

    internal static ResultatLecture Refus(MotifImport motif, string message, bool formatPresent) => new(null, motif, message, null, formatPresent);
}
