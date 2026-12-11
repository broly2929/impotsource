namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>
/// Textes des états vides des listes du module Location meublée (J46, C6) : une liste sans élément dit quoi faire, au-dessus de son bouton d'ajout. Ils nomment les boutons par leur libellé (« bouton ci-dessous » pour
/// le premier, dont le libellé est fixé par la vue). Aucun sigle, aucune règle fiscale ; la vue n'écrit aucun texte.
/// </summary>
public static class TextesEtatsVidesLmnp
{
    /// <summary>Liste des logements vide : l'ajout, ou l'import du document du comptable (bouton de la barre du module).</summary>
    public const string AucunLogement =
        "Aucun logement : bouton ci-dessous pour le saisir, ou « " + TextesImportLmnp.LibelleImporterLiasse + " » en haut de la page pour le créer depuis le document de votre comptable.";

    /// <summary>Liste des immobilisations d'un logement vide : l'ajout, ou l'import de la liasse avec les cases de création.</summary>
    public const string AucuneImmobilisation =
        "Aucune immobilisation : « Ajouter une immobilisation » (choisissez sa nature), ou importez la liasse (bouton en haut de la page) en cochant « " + TextesImportLmnp.LibelleCreerTerrain + " » et « " + TextesImportLmnp.LibelleCreerConstruction + " » dans la relecture.";

    /// <summary>Liste des charges d'un logement vide.</summary>
    public const string AucuneCharge = "Aucune charge saisie pour ce logement : « Ajouter une charge » pour chacune.";

    /// <summary>Liste des stocks d'amortissements différés vide : jamais importés.</summary>
    public const string AucunDiffere =
        "Aucun stock d'amortissements différés : « Ajouter un stock différé » seulement s'il en existe un d'une année précédente ; il n'est jamais importé.";

    /// <summary>Liste des charges non afférentes d'un titulaire vide.</summary>
    public const string AucuneChargeNonAfferente = "Aucune charge sans lien avec un logement : « Ajouter une charge non afférente » pour en saisir une.";}
