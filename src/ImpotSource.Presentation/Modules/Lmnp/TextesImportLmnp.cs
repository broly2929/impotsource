using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>Textes fixes de l'import de la liasse 2033 et du bilan d'un cabinet dans le module Location meublée (J37, D56 ; J40, D59) : la vue n'écrit aucun texte. Neutres, sans verbe de conseil ; aucune règle fiscale.</summary>
public static class TextesImportLmnp
{
    /// <summary>Libellé du bouton du module.</summary>
    public const string LibelleImporterLiasse = "Importer une liasse ou un bilan (PDF)…";

    /// <summary>Contenu du bouton (J47) : le libellé précédé du « _ » de la touche d'accès (I) ; le nom accessible garde <see cref="LibelleImporterLiasse"/>.</summary>
    public const string BoutonImporterLiasse = "_" + LibelleImporterLiasse;

    public const string TitreChoixLogement = "Logement concerné par la liasse";

    public const string LibelleConfirmation = "Cette liasse ne concerne que ce logement";

    public const string MessageAucunLogement = "Aucun logement dans le module Location meublée.";

    public const string MotifChoixAttendu = "Choix du logement et case « Cette liasse ne concerne que ce logement » attendus : la liasse est établie par entreprise et regroupe tous les logements, rien n'est réparti entre eux.";

    /// <summary>Rappels affichés sur l'écran de relecture d'une liasse : ce qui n'est pas importé et reste à saisir à la main.</summary>
    public static IReadOnlyList<string> Rappels { get; } =
    [
        "La liasse est établie par entreprise : elle regroupe tous les logements loués meublés. Les montants lus ne sont écrits que dans le logement choisi ; rien n'est réparti entre logements.",
        "La date de mise en service d'origine se saisit à la main (piège 1 du guide) ; la durée d'amortissement est proposée sous le champ quand les chiffres lus le permettent, et le bouton « Utiliser cette durée » reste le seul moyen de la remplir.",
        "Le cumul des amortissements du comptable est un contrôle sans effet sur le calcul ; un écart d'arrondi est attendu (liasse sans centimes).",
        "Frais d'acquisition incorporés à la valeur des immobilisations de la liasse : le champ « Frais d'acquisition » reste vide. La ligne 430 est une valeur brute : saisir en plus les frais déjà incorporés les compterait deux fois.",
        "Le stock d'amortissements différés (article 39 C) et les déficits antérieurs ne sont pas importés : à saisir à la main.",
        "Les lignes 400 à 416 et 440 à 486 du cadre I de la 2033-C (valeurs brutes des autres immobilisations) ne sont pas lues par l'import.",
    ];

    /// <summary>Nature d'immobilisation telle qu'écrite dans la liste de l'onglet Logements (« Terrain (non amorti) », « Construction »).</summary>
    internal static string NomNature(NatureImmobilisation nature) => ChoixModuleLmnp.Natures.First(c => c.Valeur == nature).Libelle;

    /// <summary>
    /// Motif d'une ligne dont l'immobilisation n'existe pas dans le logement (J53, étape 2a) : un texte court par ligne, jamais la remarque longue (<see cref="MotifNouveauLogement"/>, affichée une seule fois). 
    /// <paramref name="libelleCase"/> : case de création proposée pour cette nature, nommée pour que l'utilisateur sache quoi cocher ; null si elle n'est pas proposée.
    /// </summary>
    internal static string MotifImmobilisationAbsente(NatureImmobilisation nature, bool nouveauLogement, string? libelleCase)
    {
        var debut = nouveauLogement ? $"Aucune immobilisation de nature « {NomNature(nature)} » dans ce nouveau logement." : MotifAucuneImmobilisation(nature);
        return libelleCase is null ? debut : debut + (nouveauLogement ? $" Cochez « {libelleCase} » pour la créer avec cette valeur." : $" Vous pouvez aussi cocher « {libelleCase} » pour la créer avec cette valeur.");
    }

    internal static string MotifAucuneImmobilisation(NatureImmobilisation nature) =>
        $"Aucune immobilisation de nature « {NomNature(nature)} » dans ce logement : ajoutez-la dans l'onglet Logements, ou saisissez la valeur à la main.";

    internal static string MotifPlusieursImmobilisations(NatureImmobilisation nature) =>
        $"Plusieurs immobilisations de nature « {NomNature(nature)} » dans ce logement : saisissez la valeur à la main.";

    // --- Bilan d'un cabinet sans liasse (J40, D59) ---------------------------------------------------------------------------------------------

    public const string TitreChoixLogementBilan = "Logement concerné par le bilan";

    public const string LibelleConfirmationBilan = "Ce bilan ne concerne que ce logement";

    public const string MotifChoixAttenduBilan = "Choix du logement et case « Ce bilan ne concerne que ce logement » attendus : le bilan est établi par entreprise et regroupe tous les logements, rien n'est réparti entre eux.";

    /// <summary>Rappels affichés sur l'écran de relecture d'un bilan de cabinet sans liasse : ce qui n'est pas importé et reste à saisir à la main ; l'année est celle de l'exercice du module.</summary>
    public static IReadOnlyList<string> RappelsBilan(int exercice) =>
    [
        "Le bilan est établi par entreprise : il regroupe tous les logements loués meublés. Les montants lus ne sont écrits que dans le logement choisi ; rien n'est réparti entre logements.",
        "Le bilan donne le cumul au 31/12/" + exercice.ToString(CultureInfo.InvariantCulture) + " ; le champ attend celui du 31/12/" + (exercice - 1).ToString(CultureInfo.InvariantCulture)
            + " : saisissez-le d'après le bilan de l'exercice précédent ou la liasse.",
        "La date de mise en service d'origine se saisit à la main (piège 1 du guide) ; la durée d'amortissement est proposée sous le champ quand les chiffres lus le permettent, et le bouton « Utiliser cette durée » reste le seul moyen de la remplir.",
        "Frais d'acquisition incorporés à la valeur des immobilisations du bilan : le champ « Frais d'acquisition » reste vide.",
        "Le stock d'amortissements différés (article 39 C) et les déficits antérieurs ne sont pas importés : à saisir à la main.",
    ];

    /// <summary>Motif d'une ligne Constructions non cochable : le logement a des agencements, que la ligne du bilan peut regrouper avec la construction.</summary>
    public const string MotifConstructionsRegroupees =
        "La ligne Constructions d'un bilan peut regrouper la construction et ses agencements : le bilan ne les sépare pas ; saisissez les valeurs d'après le tableau des immobilisations.";

    /// <summary>Réserve d'une ligne Constructions cochable : le regroupement avec des agencements n'est pas tranché pour ce cabinet (structure de la 2054-SD).</summary>
    public const string MotifConstructionsAVerifier =
        "Constructions à vérifier : la ligne Constructions d'un bilan peut regrouper la construction et ses agencements (structure de la 2054-SD, non tranché pour ce cabinet) ; comparez avec le tableau des immobilisations.";

    /// <summary>Réserve de la dotation du cabinet : la ligne porte sur toutes les immobilisations amorties de l'entreprise.</summary>
    public const string MotifDotationBilan =
        "Dotation à vérifier : la ligne porte sur toutes les immobilisations amorties de l'entreprise (2052-SD, ligne GA) ; elle n'est la dotation de la construction que si c'est la seule immobilisation amortie ; l'exercice ne doit être ni le dernier du plan ni marqué par une cession.";

    public static string MotifDotationPeriode(int exercice) =>
        "Dotation non proposée : la période de l'exercice n'est pas lue ou n'est pas l'exercice civil du 01/01/" + exercice.ToString(CultureInfo.InvariantCulture) + " au 31/12/" + exercice.ToString(CultureInfo.InvariantCulture)
        + " ; saisissez la durée à la main.";

    public const string MotifDotationPlusieursAmortissables =
        "Dotation non proposée : le logement a plusieurs immobilisations amortissables (construction, agencements, mobilier) alors que la ligne du bilan les regroupe toutes ; saisissez la durée à la main.";

    // --- Nouveau logement (J40, D59) --------------------------------------------------------------------------------------------------------------

    public const string LibelleNouveauLogement = "Nouveau logement";

    public const string LibelleNomNouveauLogement = "Nom du nouveau logement";

    public const string PhraseNomNouveauLogement = "Saisissez le nom du nouveau logement.";

    /// <summary>
    /// Remarque affichée une seule fois, tant qu'elle est vraie, quand le logement est nouveau et qu'une ligne dépend d'une immobilisation absente (J53, étape 2a ; constat de la recette 0.40.0 : elle était affichée trois fois, une par ligne).
    /// La nature d'une immobilisation n'est jamais devinée : l'utilisateur coche la case ou crée l'immobilisation lui-même.
    /// </summary>
    public static string MotifNouveauLogement =>
        $"Ce nouveau logement n'a encore aucune immobilisation. Cochez « {LibelleCreerTerrain} » et « {LibelleCreerConstruction} » (quand elles sont proposées) pour reprendre leurs valeurs en un seul import, ou "
        + $"ajoutez dans l'onglet Logements vos immobilisations en choisissant leur nature (« {NomNature(NatureImmobilisation.Terrain)} », « {NomNature(NatureImmobilisation.Construction)} », « {NomNature(NatureImmobilisation.AgencementsTravaux)} »…), puis relancez l'import pour reprendre leurs valeurs.";

    /// <summary>Même remarque pour un bilan de cabinet seul, qui n'a pas de cases de création.</summary>
    public static string MotifNouveauLogementBilan =>
        $"Après l'import, ajoutez dans l'onglet Logements vos immobilisations en choisissant leur nature (« {NomNature(NatureImmobilisation.Terrain)} », « {NomNature(NatureImmobilisation.Construction)} », « {NomNature(NatureImmobilisation.AgencementsTravaux)} »…), puis relancez l'import pour reprendre leurs valeurs.";

    // --- Création des immobilisations depuis la liasse (J53, étape 2a ; D60 point 5) -----------------------------------------------------------------

    public const string LibelleCreerTerrain = "Créer le terrain";

    public const string LibelleCreerConstruction = "Créer la construction";

    /// <summary>Ce que la liasse ne donne pas pour un terrain créé.</summary>
    public const string PhraseTerrainACompleter = "Date de mise en service à saisir.";

    /// <summary>Ce que la liasse ne donne pas pour une construction créée : rien n'est inventé.</summary>
    public const string PhraseConstructionACompleter =
        "La liasse ne donne ni la date de mise en service, ni la durée d'amortissement, ni le découpage en composants. Saisissez-les dans l'onglet Logements, sur cette construction : "
        + "champs « Date de mise en service » et « Durée d'amortissement (années) » (si vous n'avez pas la durée : « Je n'ai pas la durée »). "
        + "Le découpage en composants figure dans le tableau des immobilisations et des amortissements de votre comptable.";

    /// <summary>Effet d'une immobilisation créée sans date ni durée : la saisie du module est incomplète.</summary>
    public const string EffetImmobilisationsCreees =
        "Tant que ces champs sont vides, le module n'affiche aucun résultat, ni le contrôle du cumul, ni la reprise vers l'impôt sur le revenu.";

    public const string SuffixeACreer = " — à créer";

    /// <summary>Libellés donnés aux immobilisations créées par l'import (ceux du guide G4).</summary>
    public const string LibelleImmobilisationTerrain = "Terrain";

    public const string LibelleImmobilisationConstructions = "Constructions";

    /// <summary>Dotation 522 d'une construction à créer dont la ligne 430 n'est pas retenue : la construction ne serait pas créée.</summary>
    internal const string MotifDotationSansValeurBrute =
        "Dotation non proposée : la construction n'est créée que si la ligne 430 (valeur brute des constructions) est cochée ; cochez-la, ou saisissez la dotation à la main.";

    internal static string MotifTerrainValeur =>
        "Terrain non créé : la ligne 420 (valeur brute du terrain) n'est pas lue ou n'est pas supérieure à 0 ; créez le terrain dans l'onglet Logements ou saisissez la valeur à la main.";

    internal static string MotifTerrainLignes(IEnumerable<string> codes) =>
        $"Terrain non créé : la ligne {string.Join(", ", codes)} n'est pas lue à 0 (augmentations ou diminutions du terrain, amortissement d'un terrain : un terrain n'est jamais amorti) ; la valeur de la ligne 420 n'est pas celle d'une acquisition simple. "
        + "Créez le terrain dans l'onglet Logements ou saisissez la valeur à la main.";

    internal static string MotifConstructionValeur =>
        "Construction non créée : la ligne 430 (valeur brute des constructions) n'est pas lue ou n'est pas supérieure à 0 ; créez la construction dans l'onglet Logements ou saisissez la valeur à la main.";

    internal static string MotifConstructionLignes(IEnumerable<string> codes) =>
        $"Construction non créée : la ligne {string.Join(", ", codes)} n'est pas lue à 0 (augmentations ou diminutions des constructions) ; la valeur de la ligne 430 n'est pas celle d'une acquisition simple. "
        + "Créez la construction dans l'onglet Logements ou saisissez la valeur à la main.";

    /// <summary>Une autre ligne d'immobilisation est renseignée (consigne de Broly, plus stricte que la fiche : V240) : la construction seule n'est pas créée.</summary>
    internal static string MotifConstructionAutresLignes(IEnumerable<string> lignes) =>
        $"Construction non créée : la liasse renseigne d'autres immobilisations ({string.Join(" ; ", lignes)}). La création de la construction seule est empêchée : "
        + "créez ces immobilisations dans l'onglet Logements avec leur nature, puis relancez l'import, ou saisissez à la main. "
        + "Limite : les lignes 400 à 416 et 440 à 486 du cadre I (valeurs brutes des autres immobilisations) ne sont pas lues par l'import.";

    /// <summary>Dotation 522 d'une construction créée proposée, cochée d'office (D74 partie 2 amende V237) : 520 &gt; 0 établit l'année pleine sans la date.</summary>
    internal const string MotifDotationCreee =
        "Dotation à vérifier : la date de mise en service de la construction créée n'est pas connue ; la ligne n'est proposée que parce que des amortissements existent au début de l'exercice (ligne 520), donc une mise en service antérieure. "
        + "Elle ne vaut une année pleine que pour un exercice de 12 mois qui n'est pas la dernière année du plan d'amortissement (BOI-BIC-AMT-20-10-20120912 § 220 à 250). "
        + "Elle alimente seulement la durée proposée : rien n'est enregistré tant que vous n'avez pas cliqué sur « Utiliser cette durée » (D46).";

    /// <summary>Dotation 522 d'une construction existante sans date de mise en service : cochée d'office (D74 partie 2).</summary>
    internal const string MotifDotationSansDate =
        "Dotation à vérifier : la date de mise en service n'est pas saisie ; la ligne n'est proposée que parce que des amortissements existent au début de l'exercice (ligne 520), donc une mise en service antérieure. "
        + "Elle ne vaut une année pleine que pour un exercice de 12 mois qui n'est pas la dernière année du plan d'amortissement (BOI-BIC-AMT-20-10-20120912 § 220 à 250). "
        + "Elle alimente seulement la durée proposée : rien n'est enregistré tant que vous n'avez pas cliqué sur « Utiliser cette durée » (D46).";

    /// <summary>Dotation 522 d'une construction existante dont la date saisie est postérieure au début de l'exercice alors que 520 &gt; 0 : contradiction, non cochée d'office.</summary>
    internal const string MotifDotationContradiction =
        "Dotation à vérifier : la date de mise en service saisie est postérieure au début de l'exercice alors que des amortissements existent au début de l'exercice (ligne 520) ; rien n'est tranché et la ligne n'est pas cochée d'office. "
        + "Elle ne vaut une année pleine que pour un exercice de 12 mois qui n'est pas la dernière année du plan d'amortissement (BOI-BIC-AMT-20-10-20120912 § 220 à 250). "
        + "Cochez-la pour que l'écran propose la durée sous le champ Durée ; rien n'est enregistré tant que vous n'avez pas cliqué sur « Utiliser cette durée » (D46).";

    /// <summary>Bilan d'un cabinet sans date de mise en service : la phrase affichée sous le champ Durée à la place de la proposition.</summary>
    internal const string PhraseBilanSansDate = "Saisissez d'abord la date de mise en service, puis importez de nouveau le bilan : la durée sera alors proposée.";

    // --- Durée proposée après l'import (J55, étape 2 ; D74 partie 2) : phrases de la fiche du verificateur-fiscal du 2026-12-10, sans montant ------------------

    internal const string RefusDureeSansAmortissementInitial =
        "Aucune durée proposée : aucun amortissement n'existait au début de l'exercice ; la dotation de la première année est réduite selon la date de mise en service.";

    internal const string RefusDureeDotationNulle = "Aucune durée proposée : la dotation de l'exercice est nulle ou illisible.";

    internal const string RefusDureeMouvement =
        "Aucune durée proposée : une entrée, une sortie ou une reprise a modifié la ligne Constructions pendant l'exercice ; la dotation n'est pas celle d'une année pleine.";

    internal const string RefusDureeEntierementAmortie = "Aucune durée proposée : la construction est entièrement amortie ; la dernière dotation n'est que le solde.";

    /// <summary>Ligne de la liasse non lue (jamais confondue avec une ligne lue à une valeur qui refuse) : phrase fixe, sans montant.</summary>
    internal static string RefusDureeLigneNonLue(string ligne) => "Aucune durée proposée : la ligne " + ligne + " de la liasse n'a pas été lue.";

    internal const string RefusDureeTerrain =
        "Aucune durée proposée : le terrain n'apparaît pas séparément ou est amorti ; la valeur des constructions ne peut pas servir de base.";

    /// <summary>Origine des montants dans la phrase de proposition d'une liasse.</summary>
    internal const string RubriquesDureeLiasse = "valeur brute des constructions divisée par la dotation de l'exercice (lignes 430 et 522 de la liasse)";

    /// <summary>Origine des montants dans la phrase de proposition d'un bilan de cabinet.</summary>
    internal const string RubriquesDureeBilan = "valeur brute des constructions divisée par la dotation de l'exercice (rubriques « Constructions » et « Dotations aux amortissements » du bilan)";

    /// <summary>Réserves d'une durée proposée depuis une liasse (un quotient entier ne prouve pas l'absence de composants ; la 2033-A n'est pas lue ; la réévaluation n'est pas lue).</summary>
    internal const string ReserveDureeLiasse =
        "Réserves : le comptable peut avoir réparti la construction en plusieurs composants (un quotient entier ne le prouve pas) ; l'exercice doit compter douze mois (la 2033-A n'est pas lue) ; "
        + "vérifiez qu'aucune réévaluation n'a modifié la valeur brute (non lue).";

    /// <summary>Réserve ajoutée quand une des lignes 420, 510 ou 512 n'est pas lue : la condition du terrain devient une réserve et non un blocage.</summary>
    internal const string ReserveDureeTerrain =
        "Vérifiez que le terrain figure séparément (ligne 420) et n'est pas amorti (lignes 510 et 512) : ces lignes ne sont pas toutes lues.";

    /// <summary>Réserves d'une durée proposée depuis un bilan de cabinet.</summary>
    internal const string ReserveDureeBilan =
        "Réserves : le comptable peut avoir réparti la construction en plusieurs composants (un quotient entier ne le prouve pas) ; la ligne Constructions du bilan peut regrouper d'autres immobilisations ; "
        + "l'exercice doit compter douze mois.";

    public const string PhraseNouveauLogementSansLigne =
        "Rien de ce document ne peut être repris dans un nouveau logement : aucun logement n'est créé. Créez le logement dans l'onglet Logements avec ses immobilisations, puis relancez l'import, ou saisissez les montants à la main.";

    internal const string MotifDotationAnneePleine =
        "Dotation à vérifier : elle ne vaut une année pleine que pour un exercice de 12 mois qui n'est pas la dernière année du plan d'amortissement (BOI-BIC-AMT-20-10-20120912 § 220 à 250).";
}
