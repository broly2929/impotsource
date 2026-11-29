namespace ImpotSource.Presentation.Enregistrement;

/// <summary>
/// Stockage des fichiers de foyer (D28). Seule implémentation de production : <see cref="Disque.StockageLocal"/>, seul type de Presentation autorisé à utiliser
/// <c>System.IO</c> ; les tests d'orchestration injectent un stockage en mémoire.
/// </summary>
public interface IStockageFoyer
{
    /// <summary>Dossier par défaut des dialogues (Documents de l'utilisateur, fourni par App), proposé tant qu'aucun fichier n'a été ouvert ou enregistré pendant la session (D31).</summary>
    string DossierParDefaut { get; }

    /// <summary>Dossier qui contient le fichier <paramref name="chemin"/> ; <see cref="DossierParDefaut"/> si le chemin n'a pas de dossier parent.</summary>
    string DossierDe(string chemin);

    /// <summary>Nom du fichier (dernier élément du chemin), affiché dans le titre de la fenêtre.</summary>
    string NomFichier(string chemin);

    /// <summary>
    /// Refuse un chemin d'enregistrement relatif, de nom invalide, sans extension <c>.impotsource</c> ou sous un dépôt git (D31) ; l'écriture est admise dans tout autre dossier existant.
    /// </summary>
    /// <exception cref="EnregistrementException">Motif <see cref="MotifErreur.EmplacementRefuse"/>, ou <see cref="MotifErreur.EcritureImpossible"/> si le dossier n'existe pas.</exception>
    void VerifierEcriture(string chemin);

    /// <summary>Écrit le fichier de façon atomique (après <see cref="VerifierEcriture"/>) ; ne crée aucun dossier.</summary>
    /// <exception cref="EnregistrementException">Emplacement refusé ou écriture impossible.</exception>
    void Ecrire(string chemin, byte[] donnees);

    /// <summary>
    /// Même règle d'emplacement que <see cref="VerifierEcriture"/> (D31 : chemin absolu, segments validés, jamais sous un dépôt git, liens résolus, dossier existant) pour l'empreinte
    /// anonymisée (D34) ; seule l'extension diffère : <c>.txt</c> obligatoire (et <c>.impotsource</c> refusée).
    /// </summary>
    /// <exception cref="EnregistrementException">Motif <see cref="MotifErreur.EmplacementRefuse"/>, ou <see cref="MotifErreur.EcritureImpossible"/> si le dossier n'existe pas.</exception>
    void VerifierEcritureEmpreinte(string chemin);

    /// <summary>Écrit l'empreinte de façon atomique (après <see cref="VerifierEcritureEmpreinte"/>) ; ne crée aucun dossier.</summary>
    /// <exception cref="EnregistrementException">Emplacement refusé ou écriture impossible.</exception>
    void EcrireEmpreinte(string chemin, byte[] donnees);

    /// <summary>Lit un fichier depuis n'importe quel dossier, dans la limite de 16 Mio.</summary>
    /// <exception cref="EnregistrementException">Fichier introuvable, illisible ou trop volumineux.</exception>
    byte[] Lire(string chemin);
}
