namespace ImpotSource.Presentation.Enregistrement;

/// <summary>Mode de protection du fichier (D28) ; la valeur est l'octet écrit dans l'en-tête.</summary>
public enum ModeProtection
{
    /// <summary>Compte Windows (DPAPI), défaut de D6 : fichier lisible par le seul compte qui l'a écrit.</summary>
    CompteWindows = 1,

    /// <summary>Mot de passe (option de D6) : fichier portable.</summary>
    MotDePasse = 2,
}
