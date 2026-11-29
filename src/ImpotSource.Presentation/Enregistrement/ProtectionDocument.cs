using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>
/// Protection d'un document, conservée entre deux enregistrements. Le mot de passe n'est jamais conservé (D28) : seuls la clé AES, le sel et le vérificateur le sont
/// (mode 2) ; en mode 1, rien, une nouvelle clé de contenu étant tirée à chaque enregistrement.
/// </summary>
public sealed class ProtectionDocument
{
    private readonly byte[]? _cle;
    private readonly byte[]? _sel;
    private readonly byte[]? _verificateur;

    private ProtectionDocument(ModeProtection mode, byte[]? cle, byte[]? sel, byte[]? verificateur)
    {
        Mode = mode;
        _cle = cle;
        _sel = sel;
        _verificateur = verificateur;
    }

    public ModeProtection Mode { get; }

    internal byte[] Cle => _cle ?? throw new InvalidOperationException("Pas de clé en mode compte.");

    internal byte[] Sel => _sel ?? throw new InvalidOperationException("Pas de sel en mode compte.");

    internal byte[] Verificateur => _verificateur ?? throw new InvalidOperationException("Pas de vérificateur en mode compte.");

    /// <summary>Efface la clé AES.</summary>
    public void Effacer()
    {
        if (_cle is not null)
        {
            CryptographicOperations.ZeroMemory(_cle);
        }
    }

    /// <summary>Mode 1 : compte Windows.</summary>
    public static ProtectionDocument Compte() => new(ModeProtection.CompteWindows, null, null, null);

    /// <summary>Mode 2 : mot de passe de 8 caractères au moins ; tire un sel neuf et dérive la clé (PBKDF2, 600 000 itérations : opération lente).</summary>
    /// <exception cref="EnregistrementException">Mot de passe de moins de 8 caractères.</exception>
    public static ProtectionDocument DepuisMotDePasse(string motDePasse)
    {
        ArgumentNullException.ThrowIfNull(motDePasse);
        if (Normaliser(motDePasse).EnumerateRunes().Count() < 8)
        {
            throw EnregistrementException.MotDePasseTropCourt();
        }

        var sel = RandomNumberGenerator.GetBytes(FormatFichier.TailleSel);
        var (cle, verificateur) = Deriver(motDePasse, sel);
        return new ProtectionDocument(ModeProtection.MotDePasse, cle, sel, verificateur);
    }

    /// <summary>Normalisation NFC du mot de passe ; un substitut Unicode isolé (non normalisable) est refusé par un motif dédié.</summary>
    internal static string Normaliser(string motDePasse)
    {
        try
        {
            return motDePasse.Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            throw EnregistrementException.MotDePasseCaractereInvalide();
        }
    }

    internal static ProtectionDocument Mot(byte[] cle, byte[] sel, byte[] verificateur) => new(ModeProtection.MotDePasse, cle, sel, verificateur);

    /// <summary>PBKDF2-HMAC-SHA256 (itérations fixées par la version 1), puis HKDF-Expand pour la clé AES et pour le vérificateur (D28).</summary>
    internal static (byte[] Cle, byte[] Verificateur) Deriver(string motDePasse, byte[] sel)
    {
        var octets = Encoding.UTF8.GetBytes(Normaliser(motDePasse));
        var maitresse = Rfc2898DeriveBytes.Pbkdf2(octets, sel, FormatFichier.IterationsPbkdf2, HashAlgorithmName.SHA256, FormatFichier.TailleCle);
        try
        {
            var cle = HKDF.Expand(HashAlgorithmName.SHA256, maitresse, FormatFichier.TailleCle, "ImpotSource v1 cle"u8.ToArray());
            var verificateur = HKDF.Expand(HashAlgorithmName.SHA256, maitresse, FormatFichier.TailleVerificateur, "ImpotSource v1 verificateur"u8.ToArray());
            return (cle, verificateur);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(octets);
            CryptographicOperations.ZeroMemory(maitresse);
        }
    }
}
