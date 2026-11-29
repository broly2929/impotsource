namespace ImpotSource.Presentation.Enregistrement;

/// <summary>
/// Stockage des fichiers de foyer (D28). Seule implémentation de production : <see cref="Disque.StockageLocal"/>, seul type de Presentation autorisé à utiliser
/// <c>System.IO</c> ; les tests d'orchestration injectent un stockage en mémoire.
/// </summary>
public interface IStockageFoyer
{
    /// <summary>Dossier d'enregistrement (<c>&lt;LocalApplicationData&gt;/ImpotSource</c>), proposé comme dossier initial des dialogues.</summary>
    string DossierRacine { get; }

    /// <summary>Nom du fichier (dernier élément du chemin), affiché dans le titre de la fenêtre.</summary>
    string NomFichier(string chemin);

    /// <summary>Refuse un chemin d'enregistrement hors de <see cref="DossierRacine"/>, sans extension <c>.impotsource</c> ou sous un dépôt git.</summary>
    /// <exception cref="EnregistrementException">Motif <see cref="MotifErreur.EmplacementRefuse"/>.</exception>
    void VerifierEcriture(string chemin);

    /// <summary>Écrit le fichier de façon atomique (après <see cref="VerifierEcriture"/>).</summary>
    /// <exception cref="EnregistrementException">Emplacement refusé ou écriture impossible.</exception>
    void Ecrire(string chemin, byte[] donnees);

    /// <summary>Lit un fichier depuis n'importe quel dossier, dans la limite de 16 Mio.</summary>
    /// <exception cref="EnregistrementException">Fichier introuvable, illisible ou trop volumineux.</exception>
    byte[] Lire(string chemin);
}
