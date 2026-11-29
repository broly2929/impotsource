// D28 : ce fichier est le seul de Presentation autorisé à utiliser System.IO. L'analyseur d'API bannies (RS0030, BannedSymbols.txt : « N:System.IO ») est donc
// désactivé ici et nulle part ailleurs ; le test d'architecture et le test de sources (SourcesPresentationTests) le contrôlent.
#pragma warning disable RS0030

using System;
using System.IO;
using System.Linq;
using System.Security;

namespace ImpotSource.Presentation.Enregistrement.Disque;

/// <summary>
/// Stockage local des fichiers de foyer (D28 amendée par D31, SPEC § 7) : écriture admise dans <b>n'importe quel dossier existant</b>, sauf sous un dépôt git (le dossier cible
/// ou l'un de ses parents, jusqu'à la racine du volume, est un dossier <c>.git</c> ou contient une entrée <c>.git</c>) ; chemin absolu et extension <c>.impotsource</c> obligatoires ;
/// aucun dossier n'est créé ; écriture atomique par <c>&lt;nom&gt;.impotsource.tmp</c> puis remplacement ; lecture depuis n'importe où, limitée à 16 Mio.
/// L'empreinte anonymisée d'un PDF (D34) suit la même règle d'emplacement avec l'extension <c>.txt</c> (et <c>&lt;nom&gt;.txt.tmp</c>) ; l'extension du foyer reste <c>.impotsource</c>.
/// Les erreurs d'entrée-sortie sont traduites en <see cref="EnregistrementException"/>.
/// </summary>
public sealed class StockageLocal : IStockageFoyer
{
    private const string Extension = ".impotsource";

    /// <summary>Extension de l'empreinte anonymisée (D34) : même règle d'emplacement que le foyer (D31), seule l'extension diffère.</summary>
    private const string ExtensionEmpreinte = ".txt";

    /// <param name="dossierParDefaut">Dossier initial des dialogues tant qu'aucun fichier n'a été ouvert ou enregistré (Documents, fourni par App ; un dossier temporaire dans les tests).</param>
    public StockageLocal(string dossierParDefaut)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dossierParDefaut);
        DossierParDefaut = dossierParDefaut;
    }

    /// <inheritdoc />
    public string DossierParDefaut { get; }

    /// <inheritdoc />
    public string DossierDe(string chemin) => Path.GetDirectoryName(chemin) is { Length: > 0 } dossier ? dossier : DossierParDefaut;

    /// <inheritdoc />
    public string NomFichier(string chemin) => Path.GetFileName(chemin);

    /// <inheritdoc />
    public void VerifierEcriture(string chemin) => _ = CheminAutorise(chemin, Extension);

    /// <inheritdoc />
    public void Ecrire(string chemin, byte[] donnees) => EcrireAtomique(chemin, donnees, Extension);

    /// <inheritdoc />
    public void VerifierEcritureEmpreinte(string chemin) => _ = CheminAutorise(chemin, ExtensionEmpreinte);

    /// <inheritdoc />
    public void EcrireEmpreinte(string chemin, byte[] donnees) => EcrireAtomique(chemin, donnees, ExtensionEmpreinte);

    private static void EcrireAtomique(string chemin, byte[] donnees, string extension)
    {
        ArgumentNullException.ThrowIfNull(donnees);
        var complet = CheminAutorise(chemin, extension);
        var temporaire = complet + ".tmp";
        try
        {
            // Un temporaire préexistant (éventuellement un lien) est supprimé lui-même, jamais sa cible, puis recréé sans suivre de lien (D31).
            File.Delete(temporaire);
            using (var flux = new FileStream(temporaire, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                flux.Write(donnees);
                flux.Flush(flushToDisk: true);
            }

            File.Move(temporaire, complet, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or SecurityException)
        {
            Supprimer(temporaire);
            throw EnregistrementException.EcritureImpossible(e.Message);
        }
    }

    /// <inheritdoc />
    public byte[] Lire(string chemin)
    {
        try
        {
            using var flux = new FileStream(chemin, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (flux.Length > FormatFichier.TailleMaxLecture)
            {
                throw EnregistrementException.FormatNonReconnu("fichier trop volumineux (limite 16 Mio).");
            }

            var octets = new byte[flux.Length];
            flux.ReadExactly(octets);
            return octets;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or SecurityException or ArgumentException)
        {
            throw EnregistrementException.FichierIllisible(e.Message);
        }
    }

    /// <summary>
    /// Chemin complet normalisé (les « .. » sont résolus avant le contrôle du dépôt git) si l'écriture y est admise ; sinon <see cref="MotifErreur.EmplacementRefuse"/>
    /// (chemin relatif, nom invalide, extension, dépôt git) ou <see cref="MotifErreur.EcritureImpossible"/> (dossier absent).
    /// </summary>
    private static string CheminAutorise(string chemin, string extension)
    {
        string complet;
        try
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(chemin);
            var normalise = chemin.Replace('/', '\\');
            if (normalise.StartsWith(@"\\?\", StringComparison.Ordinal) || normalise.StartsWith(@"\\.\", StringComparison.Ordinal))
            {
                throw EnregistrementException.EmplacementRefuse("les chemins à préfixe de périphérique (\\\\?\\ ou \\\\.\\) sont refusés.");
            }

            if (!Path.IsPathFullyQualified(chemin))
            {
                throw EnregistrementException.EmplacementRefuse("le chemin du fichier doit être absolu.");
            }

            ValiderNomsBruts(chemin);
            complet = Path.GetFullPath(chemin);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
        {
            throw EnregistrementException.EmplacementRefuse("chemin invalide.");
        }

        var nom = Path.GetFileName(complet);
        if (!string.Equals(Path.GetExtension(nom), extension, StringComparison.OrdinalIgnoreCase) || Path.GetFileNameWithoutExtension(nom).Length == 0)
        {
            throw EnregistrementException.EmplacementRefuse("l'extension du fichier doit être " + extension + ".");
        }

        if (SousUnDepotGit(complet))
        {
            throw EnregistrementException.EmplacementRefuse("jamais sous un dépôt git (dossier .git dans le chemin ou l'un de ses parents).");
        }

        var dossier = Path.GetDirectoryName(complet);
        if (dossier is null || !Directory.Exists(dossier))
        {
            throw EnregistrementException.EcritureImpossible("le dossier « " + dossier + " » n'existe pas.");
        }

        return complet;
    }

    private static readonly char[] CaracteresInterdits = ['<', '>', ':', '"', '|', '?', '*', '\\'];

    private static readonly string[] NomsReserves = ["CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$"];

    /// <summary>
    /// Règle de nommage identique sur toutes les plateformes, appliquée au chemin <b>brut</b> (avant <c>Path.GetFullPath</c>, qui retire sous Windows les points et espaces
    /// finaux) à chaque segment situé après la racine du volume (<see cref="Path.GetPathRoot(string)"/>), séparateurs alternatifs normalisés. Les segments « . » et « .. »
    /// sont laissés à la normalisation. Chaque autre segment est refusé s'il se termine par « . » ou un espace, contient l'un de <c>&lt; &gt; : " | ? * \</c>
    /// ou un caractère de contrôle (0x00-0x1F), ou porte un nom réservé Windows (partie avant le premier point, espaces finaux retirés, sans tenir compte de la casse).
    /// Sous Windows « \ » est un séparateur et ne peut donc jamais figurer dans un segment ; sous Linux il est refusé comme caractère.
    /// </summary>
    private static void ValiderNomsBruts(string chemin)
    {
        var brut = chemin.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
        var racine = Path.GetPathRoot(brut) ?? string.Empty;
        foreach (var segment in brut[racine.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment is not ("." or "..") && !NomValide(segment))
            {
                throw EnregistrementException.EmplacementRefuse("nom de fichier ou de dossier invalide : « " + segment + " » (point ou espace final, caractère interdit ou nom réservé).");
            }
        }
    }

    private static bool NomValide(string segment)
    {
        if (segment[^1] is '.' or ' ' || segment.AsSpan().IndexOfAny(CaracteresInterdits) >= 0 || segment.Any(c => c < ' '))
        {
            return false;
        }

        var radical = segment.Split('.')[0].TrimEnd(' ');
        if (NomsReserves.Contains(radical, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        return radical.Length != 4
            || !(radical.StartsWith("COM", StringComparison.OrdinalIgnoreCase) || radical.StartsWith("LPT", StringComparison.OrdinalIgnoreCase))
            || !(char.IsAsciiDigit(radical[3]) || radical[3] is '\u00B9' or '\u00B2' or '\u00B3');
    }

    private const int ProfondeurMaxLiens = 8;

    /// <summary>
    /// Vrai si <paramref name="chemin"/> (fichier ou dossier), l'un de ses parents ou la <b>cible finale</b> d'un lien (symbolique ou jonction) rencontré sur le chemin est un
    /// dossier <c>.git</c> ou contient une entrée <c>.git</c> (dossier ou fichier de worktree), en remontant jusqu'à la racine du volume. Un lien dont la cible ne se résout pas
    /// (cycle, profondeur excessive, erreur d'entrée-sortie) est traité comme un dépôt : refus par prudence.
    /// </summary>
    private static bool SousUnDepotGit(string chemin, int profondeur = 0)
    {
        if (profondeur > ProfondeurMaxLiens)
        {
            return true;
        }

        for (var noeud = chemin; noeud is not null; noeud = Path.GetDirectoryName(noeud))
        {
            if (string.Equals(Path.GetFileName(noeud), ".git", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var git = Path.Combine(noeud, ".git");
            if (Directory.Exists(git) || File.Exists(git))
            {
                return true;
            }

            if (CibleDuLien(noeud) is { } cible && SousUnDepotGit(cible, profondeur + 1))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Cible finale du lien situé à <paramref name="noeud"/> ; null si ce n'est pas un lien ; chemin impossible (refus) si la résolution échoue.</summary>
    private static string? CibleDuLien(string noeud)
    {
        try
        {
            FileSystemInfo info = Directory.Exists(noeud) ? new DirectoryInfo(noeud) : new FileInfo(noeud);
            if (info.LinkTarget is null)
            {
                return null;
            }

            return info.ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? Path.Combine(noeud, ".git");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or SecurityException or ArgumentException)
        {
            return Path.Combine(noeud, ".git");
        }
    }

    private static void Supprimer(string chemin)
    {
        try
        {
            File.Delete(chemin);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // Nettoyage au mieux : l'erreur d'origine est déjà signalée à l'appelant.
        }
    }
}
