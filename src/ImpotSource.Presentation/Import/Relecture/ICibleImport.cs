using System;
using System.Collections.Generic;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Relecture;

/// <summary>Champ d'un module qui peut recevoir une valeur importée (J36, D53) : texte, validation propre au champ, marque « importé, à vérifier ».</summary>
internal interface IChampImport
{
    string Code { get; }

    /// <summary>Libellé du champ dans la vue experte du module.</summary>
    string Libelle { get; }

    /// <summary>Texte saisi ; l'écrire équivaut à saisir dans la vue experte (revalidation, signal de modification).</summary>
    string Texte { get; set; }

    bool EstVide { get; }

    /// <summary>Message d'erreur si le champ refuserait ce texte (même validation que la saisie), null sinon ; n'écrit rien.</summary>
    string? Verifier(string texte);

    /// <summary>Pose (libellé non nul) ou lève (null) la marque « importé, à vérifier » ; levée d'elle-même à la première modification du texte.</summary>
    void DefinirAVerifier(string? libelle);

    /// <summary>Motif pour lequel le champ ne peut pas recevoir de valeur (aucune cible, plusieurs cibles, condition non remplie) : la ligne n'est alors pas cochable (J37, D56) ; null si le champ est applicable.</summary>
    string? Indisponible => null;

    /// <summary>
    /// Vrai si le texte à écrire vaut déjà la valeur actuelle du champ (J38) : la ligne n'est alors ni confirmée, ni écrite, ni marquée. Par défaut, égalité des textes sans espaces ; un champ numérique peut comparer les valeurs
    /// (« 0,8 » et « 0,80 »).
    /// </summary>
    bool EstDejaLaValeur(string nouvelle) => string.Equals(ValidationSaisie.Normaliser(Texte), nouvelle, StringComparison.Ordinal);

    /// <summary>Motif pour lequel une valeur lue est rétrogradée « à vérifier » par le module (J37, D56) ; null sans réserve. Jamais une valeur « lu » plus sûre que celle du moteur de lecture.</summary>
    string? MotifAVerifier => null;

    /// <summary>Vrai si le champ porte encore sa valeur initiale (la situation « C » d'un foyer neuf) : son remplacement n'est pas une valeur saisie et n'est pas confirmé (J54, comme l'import de la déclaration) ; faux par défaut.</summary>
    bool EstValeurInitiale => false;

    /// <summary>Vrai si la ligne, cochable, n'est pas cochée à l'ouverture (J53, étape 2a) : une valeur proposée seulement sous réserve, que l'utilisateur coche lui-même.</summary>
    bool NonCocheeParDefaut => false;
}

/// <summary>Module qui reçoit les valeurs d'un document importé (J36, D53) : résolution d'un code de champ, regroupement des écritures. Implémentée par le module IR et, depuis J37, par le module Location meublée.</summary>
internal interface ICibleImport
{
    ModuleCible Module { get; }

    /// <summary>Champ de code donné ; null si le module n'en a pas.</summary>
    IChampImport? Resoudre(string code);

    /// <summary>Appelée une fois par relecture, avant la résolution des champs : le module retient les valeurs lues (conditions entre postes) et prépare son éventuel choix de cible (J37, D56). Sans effet par défaut (module IR).</summary>
    void Preparer(DocumentLu document)
    {
    }

    /// <summary>Choix facultatif d'une sous-cible (le logement d'un module Location meublée) et confirmation préalable (J37, D56) ; null si le module n'en demande pas (module IR : comportement inchangé).</summary>
    ChoixCibleImport? Choix => null;

    /// <summary>Rappels affichés sur l'écran de relecture (ce qui reste à saisir à la main) ; vide par défaut.</summary>
    IReadOnlyList<string> Rappels => [];

    /// <summary>
    /// Lignes que le module ajoute en tête de la relecture, déduites des valeurs lues et absentes du descripteur du document (J54, étape 3, D73 partie 3 : le revenu net cadastral d'après les bases de l'avis) : valeur lue (champ
    /// cible, niveau, motif) et libellé du poste. Lues après <see cref="Preparer"/> ; vide par défaut.
    /// </summary>
    IReadOnlyList<(ValeurLue Valeur, string LibellePoste)> LignesDerivees => [];

    /// <summary>Phrase de destination affichée en tête de la relecture (J46) : où iront les valeurs cochées quand ce n'est pas le module qui reçoit le document (avis d'impôt des revenus du millésime, écrit dans la taxe foncière) ; null par défaut.</summary>
    string? PhraseDestination => null;

    /// <summary>Contrôles propres au module, ajoutés à ceux du descripteur sur l'écran de relecture (J38 : base × taux, comparaison au recalcul du module) ; jamais enregistrés ; vide par défaut. Lus après <see cref="Preparer"/>.</summary>
    IReadOnlyList<LigneControle> ControlesComplementaires => [];

    /// <summary>Cases « Créer le terrain » / « Créer la construction » (J53, étape 2a ; D60 point 5) ; vide par défaut. Lues après <see cref="Preparer"/>.</summary>
    IReadOnlyList<CreationImport> Creations => [];

    /// <summary>Appelée par la relecture une fois ses lignes construites : le module peut demander si la ligne d'un champ cible est retenue (J53, étape 2a : une immobilisation n'est créée que si sa ligne de valeur l'est). Sans effet par défaut.</summary>
    void LierLignesRetenues(Func<string, bool> champRetenu)
    {
    }

    /// <summary>Remarques de l'écran qui dépendent de l'état de la relecture (J53, étape 2a) : chacune n'est donnée que si elle est vraie, une seule fois ; vide par défaut.</summary>
    IReadOnlyList<string> Remarques => [];

    /// <summary>
    /// Appelée par le document du foyer après les confirmations de remplacement et juste avant l'écriture, seulement si au moins une valeur va être écrite (J40, D59) : le module crée alors la sous-cible nouvelle choisie (un logement)
    /// et, depuis J53, les immobilisations dont une valeur va être écrite (<paramref name="champsEcrits"/>). Sans effet par défaut.
    /// </summary>
    void AvantEcriture(IReadOnlyCollection<IChampImport> champsEcrits)
    {
    }

    /// <summary>Regroupe plusieurs écritures : une seule revalidation et un seul signal de modification à la fin.</summary>
    IDisposable GrouperModifications();
}
