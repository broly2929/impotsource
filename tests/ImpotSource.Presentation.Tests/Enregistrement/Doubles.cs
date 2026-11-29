using System.Security.Cryptography;
using System.Text;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>
/// Double de la protection du compte (DPAPI) : le blob embarque le nom du compte simulé et une empreinte d'intégrité ; un autre compte, ou un blob altéré,
/// est refusé par <see cref="CryptographicException"/>, comme DPAPI.
/// </summary>
internal sealed class CompteSimule(string compte) : IProtectionCompte
{
    private static readonly byte[] Marque = "SIMU"u8.ToArray();

    public int Appels { get; private set; }

    public byte[] Proteger(byte[] donnees)
    {
        Appels++;
        var nom = Encoding.UTF8.GetBytes(compte);
        var corps = Marque.Concat([(byte)nom.Length]).Concat(nom).Concat(donnees).ToArray();
        return corps.Concat(SHA256.HashData(corps).Take(8)).ToArray();
    }

    public byte[] Deproteger(byte[] donnees)
    {
        if (donnees.Length < Marque.Length + 1 + 8 || !donnees.AsSpan(0, Marque.Length).SequenceEqual(Marque))
        {
            throw new CryptographicException("blob non reconnu");
        }

        var corps = donnees[..^8];
        if (!SHA256.HashData(corps).Take(8).SequenceEqual(donnees[^8..]))
        {
            throw new CryptographicException("blob altéré");
        }

        var longueurNom = corps[Marque.Length];
        var nom = Encoding.UTF8.GetString(corps, Marque.Length + 1, longueurNom);
        if (nom != compte)
        {
            throw new CryptographicException("autre compte");
        }

        return corps[(Marque.Length + 1 + longueurNom)..];
    }
}

/// <summary>Stockage en mémoire : même contrat que le stockage disque (dossier par défaut, refus sous « /depot-git/ » qui simule un dépôt git), avec injection d'échecs.</summary>
internal sealed class StockageMemoire : IStockageFoyer
{
    public Dictionary<string, byte[]> Fichiers { get; } = new(StringComparer.Ordinal);

    public int Ecritures { get; private set; }

    /// <summary>Identifiant du thread de chaque écriture.</summary>
    public List<int> ThreadsEcriture { get; } = [];

    public bool EcritureEnEchec { get; set; }

    /// <summary>Si renseigné, <see cref="VerifierEcriture"/> lève ce motif (injection d'un refus autre que l'emplacement).</summary>
    public MotifErreur? EchecVerification { get; set; }

    public string DossierParDefaut => "/memoire/Documents";

    public string DossierDe(string chemin) => chemin[..chemin.LastIndexOf('/')];

    public string NomFichier(string chemin) => chemin[(chemin.LastIndexOf('/') + 1)..];

    public void VerifierEcriture(string chemin)
    {
        if (EchecVerification is { } motif)
        {
            throw new EnregistrementException(motif, "Échec de vérification (simulé).");
        }

        if (chemin.StartsWith("/depot-git/", StringComparison.Ordinal) || !chemin.EndsWith(".impotsource", StringComparison.Ordinal))
        {
            throw new EnregistrementException(MotifErreur.EmplacementRefuse, "Emplacement refusé : sous un dépôt git (simulé).");
        }
    }

    public void Ecrire(string chemin, byte[] donnees)
    {
        VerifierEcriture(chemin);
        if (EcritureEnEchec)
        {
            throw new EnregistrementException(MotifErreur.EcritureImpossible, "Écriture impossible : disque plein (simulé).");
        }

        Ecritures++;
        ThreadsEcriture.Add(Environment.CurrentManagedThreadId);
        Fichiers[chemin] = donnees.ToArray();
    }

    public byte[] Lire(string chemin) =>
        Fichiers.TryGetValue(chemin, out var octets) ? octets.ToArray() : throw new EnregistrementException(MotifErreur.FichierIntrouvableOuIllisible, "Fichier introuvable ou illisible : " + chemin);
}

/// <summary>Dialogues scriptés : chaque réponse est lue dans une file ; un dialogue non prévu fait échouer le test.</summary>
internal sealed class DialoguesScriptes : IDialogues
{
    public Queue<string?> FichiersAOuvrir { get; } = new();

    public Queue<string?> FichiersAEnregistrer { get; } = new();

    public Queue<ChoixProtection?> Protections { get; } = new();

    public Queue<string?> MotsDePasse { get; } = new();

    public Queue<bool> Confirmations { get; } = new();

    public Queue<string?> FichiersPdf { get; } = new();

    /// <summary>Réponse de l'écran de revue : vrai = « Appliquer », faux = « Annuler ».</summary>
    public Queue<bool> Revues { get; } = new();

    /// <summary>Revues reçues (le ViewModel passé à l'écran).</summary>
    public List<RevueImport> RevuesRecues { get; } = [];

    /// <summary>Dossier initial reçu au dernier choix de PDF.</summary>
    public string? DossierInitialPdf { get; private set; }

    /// <summary>Ordre des dialogues affichés.</summary>
    public List<string> Journal { get; } = [];

    public List<string> Erreurs { get; } = [];

    /// <summary>Identifiant du thread de chaque dialogue (même ordre que <see cref="Journal"/>, hors erreurs).</summary>
    public List<int> Threads { get; } = [];

    public List<string?> MessagesProtection { get; } = [];

    /// <summary>Mode présélectionné reçu à chaque affichage du dialogue de protection.</summary>
    public List<ModeProtection> ModesProposes { get; } = [];

    public List<string?> MessagesMotDePasse { get; } = [];

    public string? DossierInitial { get; private set; }

    public string? NomSuggere { get; private set; }

    /// <summary>Dossier initial reçu à la dernière ouverture.</summary>
    public string? DossierInitialOuverture { get; private set; }

    public string? ChoisirFichierAOuvrir(string dossierInitial)
    {
        DossierInitialOuverture = dossierInitial;
        return Prendre("ouvrir", FichiersAOuvrir);
    }

    public string? ChoisirFichierAEnregistrer(string dossierInitial, string nomSuggere)
    {
        DossierInitial = dossierInitial;
        NomSuggere = nomSuggere;
        return Prendre("enregistrer", FichiersAEnregistrer);
    }

    public ChoixProtection? ChoisirProtection(ModeProtection modePropose, string? messageErreur)
    {
        ModesProposes.Add(modePropose);
        MessagesProtection.Add(messageErreur);
        return Prendre("protection", Protections);
    }

    public string? DemanderMotDePasseOuverture(string? messageErreur)
    {
        MessagesMotDePasse.Add(messageErreur);
        return Prendre("motdepasse", MotsDePasse);
    }

    public string? ChoisirPdfAImporter(string dossierInitial)
    {
        DossierInitialPdf = dossierInitial;
        return Prendre("pdf", FichiersPdf);
    }

    public bool AfficherRevueImport(RevueImport revue)
    {
        RevuesRecues.Add(revue);
        return Prendre("revue", Revues);
    }

    public bool ConfirmerAbandonModifications() => Prendre("confirmer", Confirmations);

    public void AfficherErreur(string message)
    {
        Journal.Add("erreur");
        Erreurs.Add(message);
    }

    private T Prendre<T>(string nom, Queue<T> file)
    {
        Journal.Add(nom);
        Threads.Add(Environment.CurrentManagedThreadId);
        return file.Count > 0 ? file.Dequeue() : throw new InvalidOperationException("Dialogue non prévu : " + nom);
    }
}
