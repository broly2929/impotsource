// D28 : ce fichier est le seul de Presentation autorisé à utiliser System.IO. L'analyseur d'API bannies (RS0030, BannedSymbols.txt : « N:System.IO ») est donc
// désactivé ici et nulle part ailleurs ; le test d'architecture et le test de sources (SourcesPresentationTests) le contrôlent.
#pragma warning disable RS0030

using System;
using System.IO;
using System.Linq;
using System.Security;

namespace ImpotSource.Presentation.Enregistrement.Disque;

/// <summary>
/// Stockage local des fichiers de foyer (D28, SPEC § 7) : écriture <b>uniquement</b> sous <c>&lt;racine injectée&gt;/ImpotSource</c> (sous-dossiers admis), extension
/// <c>.impotsource</c> obligatoire, jamais sous un dépôt git ; écriture atomique par <c>&lt;nom&gt;.impotsource.tmp</c> puis remplacement ; lecture depuis n'importe où,
/// limitée à 16 Mio. Les erreurs d'entrée-sortie sont traduites en <see cref="EnregistrementException"/>.
/// </summary>
public sealed class StockageLocal : IStockageFoyer
{
    private const string Extension = ".impotsource";
    private const string NomDossier = "ImpotSource";

    /// <param name="racineLocale">Dossier des données locales de l'utilisateur (<c>LocalApplicationData</c>, fourni par App ; un dossier temporaire dans les tests).</param>
    public StockageLocal(string racineLocale)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(racineLocale);
        DossierRacine = Path.Combine(racineLocale, NomDossier);
    }

    /// <inheritdoc />
    public string DossierRacine { get; }

    private static StringComparison Comparaison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <inheritdoc />
    public string NomFichier(string chemin) => Path.GetFileName(chemin);

    /// <inheritdoc />
    public void VerifierEcriture(string chemin) => _ = CheminAutorise(chemin);

    /// <inheritdoc />
    public void Ecrire(string chemin, byte[] donnees)
    {
        ArgumentNullException.ThrowIfNull(donnees);
        var complet = CheminAutorise(chemin);
        var temporaire = complet + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(complet)!);
            using (var flux = new FileStream(temporaire, FileMode.Create, FileAccess.Write, FileShare.None))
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

    /// <summary>Chemin complet normalisé (les « .. » sont résolus avant tout contrôle) si l'écriture y est admise ; sinon <see cref="MotifErreur.EmplacementRefuse"/>.</summary>
    private string CheminAutorise(string chemin)
    {
        string complet;
        string racine;
        try
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(chemin);
            racine = Path.GetFullPath(DossierRacine).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            ValiderNomsBruts(chemin, racine);
            complet = Path.GetFullPath(chemin);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
        {
            throw EnregistrementException.EmplacementRefuse("chemin invalide.");
        }

        if (!complet.StartsWith(racine, Comparaison))
        {
            throw EnregistrementException.EmplacementRefuse("l'enregistrement n'est admis que dans le dossier " + DossierRacine + " (ou un sous-dossier).");
        }

        var nom = Path.GetFileName(complet);
        if (!string.Equals(Path.GetExtension(nom), Extension, StringComparison.OrdinalIgnoreCase) || Path.GetFileNameWithoutExtension(nom).Length == 0)
        {
            throw EnregistrementException.EmplacementRefuse("l'extension du fichier doit être " + Extension + ".");
        }

        if (SousUnDepotGit(complet))
        {
            throw EnregistrementException.EmplacementRefuse("jamais sous un dépôt git (dossier .git dans le chemin ou l'un de ses parents).");
        }

        return complet;
    }

    private static readonly char[] CaracteresInterdits = ['<', '>', ':', '"', '|', '?', '*', '\\'];

    private static readonly string[] NomsReserves = ["CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$"];

    /// <summary>
    /// Règle de nommage identique sur toutes les plateformes, appliquée au chemin <b>brut</b> (avant <c>Path.GetFullPath</c>, qui retire sous Windows les points et espaces
    /// finaux) et à la seule partie située sous la racine, obtenue par préfixe textuel (séparateurs alternatifs normalisés). Un chemin qui ne commence pas textuellement par la
    /// racine est refusé. Les segments « . » et « .. » sont laissés à la normalisation (le contrôle de racine suit). Chaque autre segment relatif est refusé s'il se termine par « . » ou un espace, contient l'un de <c>&lt; &gt; : " | ? * \</c>
    /// ou un caractère de contrôle (0x00-0x1F), ou porte un nom réservé Windows (partie avant le premier point, espaces finaux retirés, sans tenir compte de la casse).
    /// Sous Windows « \ » est un séparateur et ne peut donc jamais figurer dans un segment ; sous Linux il est refusé comme caractère.
    /// </summary>
    private static void ValiderNomsBruts(string chemin, string racine)
    {
        var brut = chemin.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
        if (!brut.StartsWith(racine, Comparaison))
        {
            throw EnregistrementException.EmplacementRefuse("l'enregistrement n'est admis que dans le dossier " + racine + " (ou un sous-dossier).");
        }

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

    private static bool SousUnDepotGit(string complet)
    {
        for (var dossier = Path.GetDirectoryName(complet); dossier is not null; dossier = Path.GetDirectoryName(dossier))
        {
            if (string.Equals(Path.GetFileName(dossier), ".git", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var git = Path.Combine(dossier, ".git");
            if (Directory.Exists(git) || File.Exists(git))
            {
                return true;
            }
        }

        return false;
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
