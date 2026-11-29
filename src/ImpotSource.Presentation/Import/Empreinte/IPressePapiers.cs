namespace ImpotSource.Presentation.Import.Empreinte;

/// <summary>Presse-papiers du système (D34), injecté : App l'implémente (<c>Clipboard.SetText</c>) ; les tests, par un double. Presentation n'accède à aucune API de l'interface.</summary>
public interface IPressePapiers
{
    /// <summary>Place <paramref name="texte"/> dans le presse-papiers. Peut lever une exception si le presse-papiers est indisponible.</summary>
    void Copier(string texte);
}
