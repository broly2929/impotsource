using System.Windows;
using ImpotSource.Presentation.Import.Empreinte;

namespace ImpotSource.App;

/// <summary>Presse-papiers de Windows (D34) : aucune logique ; une indisponibilité (presse-papiers utilisé par un autre processus) lève une exception que <c>DocumentFoyer</c> traduit en message d'erreur.</summary>
internal sealed class PressePapiersWindows : IPressePapiers
{
    public void Copier(string texte) => Clipboard.SetText(texte);
}
