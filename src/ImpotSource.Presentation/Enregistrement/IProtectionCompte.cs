using System.Security.Cryptography;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>
/// Protection de la clé de contenu par le compte de l'utilisateur (D28, mode 1). App l'implémente par DPAPI (<c>DataProtectionScope.CurrentUser</c>, entropie
/// complémentaire UTF-8 « ImpotSource.Enregistrement.v1 ») ; les tests, par un double qui simule un compte. Seules <see cref="CryptographicException"/> et
/// <see cref="NotSupportedException"/> sont traduites en erreur d'utilisateur (« protection du compte indisponible ») par <see cref="FormatFichier"/> ; toute autre exception est un défaut et remonte.
/// </summary>
public interface IProtectionCompte
{
    /// <summary>Protège des octets pour le compte courant.</summary>
    /// <exception cref="CryptographicException">La protection est indisponible.</exception>
    /// <exception cref="NotSupportedException">La plateforme ne fournit pas la protection (dont <see cref="PlatformNotSupportedException"/>).</exception>
    byte[] Proteger(byte[] donnees);

    /// <summary>Lève la protection ; refuse un blob d'un autre compte, d'une autre machine ou altéré.</summary>
    /// <exception cref="CryptographicException">Le compte courant ne peut pas lever la protection.</exception>
    /// <exception cref="NotSupportedException">La plateforme ne fournit pas la protection (dont <see cref="PlatformNotSupportedException"/>).</exception>
    byte[] Deproteger(byte[] donnees);
}
