namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>
/// Textes des boutons du module Location meublée qui peuvent être grisés (J44, charte C5 et C7) : l'action quand le bouton est actif (infobulle), la raison et ce qu'il faut faire quand il est gris.
/// Les modèles à « {0} » sont composés avec la culture invariante par le module. Vocabulaire de référence : « logement », « impôt sur le revenu ».
/// </summary>
public static class TextesBlocageLmnp
{
    public const string ImporterLiasseAction = "Choisissez le PDF de la liasse fiscale 2033 ou du bilan : les valeurs lues s'affichent dans la relecture de l'import, et rien n'est écrit avant « Appliquer ».";

    public const string ImporterLiasseAucunFoyer = "Aucun foyer ouvert : ouvrez ou créez un foyer avant d'importer une liasse ou un bilan.";

    public const string RepriseAction =
        "Recopie le résultat calculé ici dans les cases de la déclaration de l'impôt sur le revenu ; si une case contient déjà une autre valeur, les deux valeurs sont affichées avant confirmation.";

    public const string RepriseSansRecepteur = "La reprise est indisponible : le module Impôt sur le revenu n'est pas relié. Rouvrez l'application.";

    /// <summary>Modèle : {0} = nombre de champs signalés.</summary>
    public const string RepriseSaisieIncomplete = "Corrigez d'abord les champs signalés en rouge ({0}) : le bouton s'active dès que le calcul est à jour.";

    public const string RepriseSansLogement = "Ajoutez un logement pour obtenir un résultat à reprendre dans l'impôt sur le revenu.";

    /// <summary>Modèle : {0} = motif du refus du calcul.</summary>
    public const string RepriseCalculRefuse = "Le calcul est refusé ({0}) : corrigez la saisie concernée, puis le bouton s'activera.";

    public const string DureeAction = "Reporte cette durée dans le champ Durée.";
}
