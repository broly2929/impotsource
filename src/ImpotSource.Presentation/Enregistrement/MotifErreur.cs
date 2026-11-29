namespace ImpotSource.Presentation.Enregistrement;

/// <summary>Motif d'un échec d'ouverture ou d'enregistrement (D28).</summary>
public enum MotifErreur
{
    /// <summary>Fichier introuvable ou illisible (droits, dossier, entrée-sortie).</summary>
    FichierIntrouvableOuIllisible,

    /// <summary>Format non reconnu : magie absente, fichier trop court ou trop volumineux.</summary>
    FormatNonReconnu,

    /// <summary>Version du format supérieure à celle que cette version sait lire.</summary>
    VersionFormatInconnue,

    /// <summary>Mode de protection autre que 1 (compte) ou 2 (mot de passe).</summary>
    ModeProtectionInconnu,

    /// <summary>Vérificateur différent : mot de passe faux (ou sel / vérificateur falsifiés, limite admise).</summary>
    MotDePasseIncorrect,

    /// <summary>La protection du compte refuse : autre compte Windows, autre machine, ou blob altéré.</summary>
    ProtectionCompteIndisponible,

    /// <summary>Longueurs incohérentes ou étiquette d'authentification invalide : fichier corrompu ou falsifié.</summary>
    FichierCorrompu,

    /// <summary>JSON invalide, version de contenu, millésime ou champ inconnus.</summary>
    ContenuInvalide,

    /// <summary>Mot de passe de moins de 8 caractères (enregistrement).</summary>
    MotDePasseTropCourt,

    /// <summary>Mot de passe contenant un caractère non valide (substitut Unicode isolé) : refusé à l'enregistrement ; à l'ouverture, traité comme « mot de passe incorrect ».</summary>
    MotDePasseCaractereInvalide,

    /// <summary>Chemin d'enregistrement refusé (D31) : chemin relatif ou à préfixe de périphérique, nom de fichier ou de dossier invalide, mauvaise extension, ou sous un dépôt git (y compris par un lien).</summary>
    EmplacementRefuse,

    /// <summary>Chiffrement AES-GCM absent de la plateforme (lecture ou écriture).</summary>
    ChiffrementIndisponible,

    /// <summary>Écriture impossible (entrée-sortie).</summary>
    EcritureImpossible,
}
