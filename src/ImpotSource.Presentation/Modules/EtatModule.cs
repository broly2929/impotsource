namespace ImpotSource.Presentation.Modules;

/// <summary>État d'un module (D40) : utilisable, ou annoncé sans saisie ni calcul.</summary>
public enum EtatModule
{
    /// <summary>Module utilisable.</summary>
    Disponible,

    /// <summary>Module annoncé : écran portant une mention, aucune saisie ni aucun calcul.</summary>
    AVenir,
}
