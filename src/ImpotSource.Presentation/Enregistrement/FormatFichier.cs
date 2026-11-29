using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>Résultat d'une ouverture : contenu en clair et protection à conserver pour « Enregistrer ».</summary>
public sealed record FichierOuvert(byte[] Contenu, ProtectionDocument Protection);

/// <summary>En-tête analysé d'un fichier ; sert à savoir quel mode demander avant de dériver une clé.</summary>
public sealed class EnTeteFichier
{
    internal EnTeteFichier(byte[] fichier, ModeProtection mode, int finEntete)
    {
        Fichier = fichier;
        Mode = mode;
        FinEntete = finEntete;
    }

    public ModeProtection Mode { get; }

    internal byte[] Fichier { get; }

    /// <summary>Indice du premier octet du nonce ; l'en-tête (donnée associée GCM) est <c>Fichier[0..FinEntete]</c>.</summary>
    internal int FinEntete { get; }
}

/// <summary>
/// Format <c>.impotsource</c> version 1 (D28), sur des <c>byte[]</c> : aucune entrée-sortie. Entiers little-endian :
/// <c>0</c> magie « IMPOTSRC » (8) ; <c>8</c> version (uint16 = 1) ; <c>10</c> mode (1 compte, 2 mot de passe) ;
/// mode 1 : <c>11</c> longueur du blob (uint32, 1 à 4 096) puis le blob ; mode 2 : <c>11</c> sel (16), <c>27</c> vérificateur (32) ;
/// puis nonce (12), étiquette (16), chiffré (reste). AES-256-GCM, l'en-tête entier étant la donnée associée.
/// </summary>
public static class FormatFichier
{
    /// <summary>Version maximale lue et écrite.</summary>
    public const int VersionMax = 1;

    /// <summary>Itérations PBKDF2 : fixées par la version 1 du format, jamais lues du fichier.</summary>
    public const int IterationsPbkdf2 = 600_000;

    /// <summary>Taille maximale d'un fichier à la lecture (16 Mio).</summary>
    public const int TailleMaxLecture = 16 * 1024 * 1024;

    internal const int TailleCle = 32;
    internal const int TailleSel = 16;
    internal const int TailleVerificateur = 32;
    internal const int TailleNonce = 12;
    internal const int TailleEtiquette = 16;
    internal const int BlobMin = 1;
    internal const int BlobMax = 4096;

    private const int OffsetMode = 10;
    private const int OffsetApresMode = 11;
    private const int FinEnteteMode2 = OffsetApresMode + TailleSel + TailleVerificateur;

    private static ReadOnlySpan<byte> Magie => "IMPOTSRC"u8;

    /// <summary>Écrit un fichier. Mode 1 : nouvelle clé de contenu protégée par le compte ; mode 2 : clé, sel et vérificateur de <paramref name="protection"/>. Nonce neuf à chaque appel.</summary>
    /// <exception cref="EnregistrementException">Protection du compte indisponible.</exception>
    public static byte[] Ecrire(byte[] contenu, ProtectionDocument protection, IProtectionCompte compte)
    {
        ArgumentNullException.ThrowIfNull(contenu);
        ArgumentNullException.ThrowIfNull(protection);
        ArgumentNullException.ThrowIfNull(compte);

        // En mode 1, la clé de contenu est propre à cet appel : elle est tirée ici et effacée quoi qu'il arrive (échec de la protection, blob refusé, chiffrement).
        // En mode 2, la clé appartient à la protection du document.
        var cle = protection.Mode == ModeProtection.CompteWindows ? RandomNumberGenerator.GetBytes(TailleCle) : protection.Cle;
        try
        {
            byte[] entete;
            if (protection.Mode == ModeProtection.CompteWindows)
            {
                byte[] blob;
                try
                {
                    blob = compte.Proteger(cle);
                }
                catch (Exception e) when (e is CryptographicException or NotSupportedException)
                {
                    // NotSupportedException couvre PlatformNotSupportedException (DPAPI absente de la plateforme).
                    throw EnregistrementException.ProtectionIndisponible(e.Message);
                }

                if (blob.Length is < BlobMin or > BlobMax)
                {
                    throw EnregistrementException.ProtectionIndisponible("la protection du compte a rendu des données de taille inattendue.");
                }

                entete = new byte[OffsetApresMode + 4 + blob.Length];
                EcrireDebut(entete, ModeProtection.CompteWindows);
                BinaryPrimitives.WriteUInt32LittleEndian(entete.AsSpan(OffsetApresMode, 4), (uint)blob.Length);
                blob.CopyTo(entete, OffsetApresMode + 4);
            }
            else
            {
                entete = new byte[FinEnteteMode2];
                EcrireDebut(entete, ModeProtection.MotDePasse);
                protection.Sel.CopyTo(entete, OffsetApresMode);
                protection.Verificateur.CopyTo(entete, OffsetApresMode + TailleSel);
            }

            var fichier = new byte[entete.Length + TailleNonce + TailleEtiquette + contenu.Length];
            entete.CopyTo(fichier, 0);
            var nonce = fichier.AsSpan(entete.Length, TailleNonce);
            RandomNumberGenerator.Fill(nonce);
            var etiquette = fichier.AsSpan(entete.Length + TailleNonce, TailleEtiquette);
            var chiffre = fichier.AsSpan(entete.Length + TailleNonce + TailleEtiquette);
            try
            {
                using var aes = new AesGcm(cle, TailleEtiquette);
                aes.Encrypt(nonce, contenu, chiffre, etiquette, entete);
            }
            catch (Exception e) when (e is CryptographicException or NotSupportedException)
            {
                throw e is NotSupportedException ? EnregistrementException.ChiffrementIndisponible(e.Message) : EnregistrementException.EcritureImpossible("chiffrement impossible (" + e.Message + ")");
            }

            return fichier;
        }
        finally
        {
            if (protection.Mode == ModeProtection.CompteWindows)
            {
                CryptographicOperations.ZeroMemory(cle);
            }
        }
    }

    /// <summary>Analyse l'en-tête : magie, version, mode, cohérence des longueurs. Aucune dérivation de clé.</summary>
    /// <exception cref="EnregistrementException">Format non reconnu, version ou mode inconnus, fichier corrompu.</exception>
    public static EnTeteFichier Analyser(byte[] fichier)
    {
        ArgumentNullException.ThrowIfNull(fichier);
        if (fichier.Length <= OffsetMode || !fichier.AsSpan(0, Magie.Length).SequenceEqual(Magie))
        {
            throw EnregistrementException.FormatNonReconnu("ce fichier n'est pas un dossier ImpotSource.");
        }

        var version = BinaryPrimitives.ReadUInt16LittleEndian(fichier.AsSpan(Magie.Length, 2));
        if (version is 0 or > VersionMax)
        {
            throw EnregistrementException.VersionInconnue(version);
        }

        var mode = fichier[OffsetMode];
        switch (mode)
        {
            case (byte)ModeProtection.CompteWindows:
                if (fichier.Length < OffsetApresMode + 4)
                {
                    throw EnregistrementException.Corrompu("en-tête tronqué.");
                }

                var longueur = BinaryPrimitives.ReadUInt32LittleEndian(fichier.AsSpan(OffsetApresMode, 4));
                if (longueur is < BlobMin or > BlobMax)
                {
                    throw EnregistrementException.Corrompu("longueur des données de protection incohérente.");
                }

                var fin = OffsetApresMode + 4 + (int)longueur;
                VerifierLongueur(fichier, fin);
                return new EnTeteFichier(fichier, ModeProtection.CompteWindows, fin);
            case (byte)ModeProtection.MotDePasse:
                VerifierLongueur(fichier, FinEnteteMode2);
                return new EnTeteFichier(fichier, ModeProtection.MotDePasse, FinEnteteMode2);
            default:
                throw EnregistrementException.ModeInconnu(mode);
        }
    }

    /// <summary>Ouvre un fichier de mode 1 : la clé de contenu est déprotégée par le compte.</summary>
    /// <exception cref="EnregistrementException">Compte indisponible ou fichier corrompu.</exception>
    public static FichierOuvert Ouvrir(EnTeteFichier entete, IProtectionCompte compte)
    {
        ArgumentNullException.ThrowIfNull(entete);
        ArgumentNullException.ThrowIfNull(compte);
        if (entete.Mode != ModeProtection.CompteWindows)
        {
            throw new ArgumentException("Le fichier n'est pas protégé par le compte.", nameof(entete));
        }

        var blob = entete.Fichier[(OffsetApresMode + 4)..entete.FinEntete];
        byte[] cle;
        try
        {
            cle = compte.Deproteger(blob);
        }
        catch (CryptographicException e)
        {
            throw EnregistrementException.ProtectionIndisponible("ce fichier a été enregistré par un autre compte ou sur une autre machine, ou ses données de protection sont altérées (" + e.Message + ")");
        }
        catch (NotSupportedException e)
        {
            // Couvre PlatformNotSupportedException : la protection du compte n'existe pas sur cette plateforme.
            throw EnregistrementException.ProtectionIndisponible("la protection du compte n'est pas disponible sur cet ordinateur (" + e.Message + ")");
        }

        try
        {
            if (cle.Length != TailleCle)
            {
                throw EnregistrementException.Corrompu("clé de contenu de taille inattendue.");
            }

            return new FichierOuvert(Dechiffrer(entete, cle), ProtectionDocument.Compte());
        }
        finally
        {
            CryptographicOperations.ZeroMemory(cle);
        }
    }

    /// <summary>Ouvre un fichier de mode 2. Le mot de passe n'est pas conservé : la protection rendue porte la clé, le sel et le vérificateur.</summary>
    /// <exception cref="EnregistrementException">Mot de passe incorrect ou fichier corrompu.</exception>
    public static FichierOuvert Ouvrir(EnTeteFichier entete, string motDePasse)
    {
        ArgumentNullException.ThrowIfNull(entete);
        ArgumentNullException.ThrowIfNull(motDePasse);
        if (entete.Mode != ModeProtection.MotDePasse)
        {
            throw new ArgumentException("Le fichier n'est pas protégé par un mot de passe.", nameof(entete));
        }

        var sel = entete.Fichier[OffsetApresMode..(OffsetApresMode + TailleSel)];
        var verificateur = entete.Fichier[(OffsetApresMode + TailleSel)..FinEnteteMode2];
        byte[] cle;
        byte[] attendu;
        try
        {
            (cle, attendu) = ProtectionDocument.Deriver(motDePasse, sel);
        }
        catch (EnregistrementException e) when (e.Motif == MotifErreur.MotDePasseCaractereInvalide)
        {
            // Un mot de passe non normalisable ne peut pas être celui du fichier.
            throw EnregistrementException.MotDePasseIncorrect();
        }

        if (!CryptographicOperations.FixedTimeEquals(attendu, verificateur))
        {
            CryptographicOperations.ZeroMemory(cle);
            CryptographicOperations.ZeroMemory(attendu);
            throw EnregistrementException.MotDePasseIncorrect();
        }

        try
        {
            return new FichierOuvert(Dechiffrer(entete, cle), ProtectionDocument.Mot(cle, sel, verificateur));
        }
        catch
        {
            // Déchiffrement refusé : la clé dérivée ne sera pas conservée.
            CryptographicOperations.ZeroMemory(cle);
            throw;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(attendu);
        }
    }

    private static void EcrireDebut(byte[] entete, ModeProtection mode)
    {
        Magie.CopyTo(entete);
        BinaryPrimitives.WriteUInt16LittleEndian(entete.AsSpan(Magie.Length, 2), VersionMax);
        entete[OffsetMode] = (byte)mode;
    }

    private static void VerifierLongueur(byte[] fichier, int finEntete)
    {
        if ((long)fichier.Length < (long)finEntete + TailleNonce + TailleEtiquette)
        {
            throw EnregistrementException.Corrompu("fichier tronqué.");
        }
    }

    private static byte[] Dechiffrer(EnTeteFichier entete, byte[] cle)
    {
        var fichier = entete.Fichier;
        var fin = entete.FinEntete;
        var clair = new byte[fichier.Length - fin - TailleNonce - TailleEtiquette];
        try
        {
            using var aes = new AesGcm(cle, TailleEtiquette);
            aes.Decrypt(
                fichier.AsSpan(fin, TailleNonce),
                fichier.AsSpan(fin + TailleNonce + TailleEtiquette),
                fichier.AsSpan(fin + TailleNonce, TailleEtiquette),
                clair,
                fichier.AsSpan(0, fin));
        }
        catch (CryptographicException)
        {
            throw EnregistrementException.Corrompu("l'étiquette d'authentification est invalide (contenu modifié ou tronqué).");
        }
        catch (NotSupportedException e)
        {
            // Couvre PlatformNotSupportedException : AES-GCM absent de la plateforme (constructeur d'AesGcm).
            throw EnregistrementException.ChiffrementIndisponible(e.Message);
        }

        return clair;
    }
}
