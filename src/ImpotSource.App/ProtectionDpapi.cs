using System.Security.Cryptography;
using System.Text;
using ImpotSource.Presentation.Enregistrement;

namespace ImpotSource.App;

/// <summary>
/// Protection de la clé de contenu par le compte Windows courant (D28, mode 1) : DPAPI, <c>DataProtectionScope.CurrentUser</c>, entropie complémentaire
/// UTF-8 « ImpotSource.Enregistrement.v1 ». <c>ProtectedData</c> vient du framework Windows Desktop : aucun paquet. Aucune logique : un blob d'un autre compte
/// ou d'une autre machine fait lever <see cref="CryptographicException"/>, traduite par Presentation.
/// </summary>
internal sealed class ProtectionDpapi : IProtectionCompte
{
    private static readonly byte[] Entropie = Encoding.UTF8.GetBytes("ImpotSource.Enregistrement.v1");

    public byte[] Proteger(byte[] donnees) => ProtectedData.Protect(donnees, Entropie, DataProtectionScope.CurrentUser);

    public byte[] Deproteger(byte[] donnees) => ProtectedData.Unprotect(donnees, Entropie, DataProtectionScope.CurrentUser);
}
