using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

internal static class OutilsParcours
{
    /// <summary>Taux de la déduction forfaitaire fourni au parcours, en pourcentage (valeur de test ; la production le lit dans les paramètres du millésime).</summary>
    internal const decimal TauxPourcent = 10m;

    internal const int Annee = 2025;

    internal static (MainViewModel Vm, ParcoursIr Parcours) Nouveau()
    {
        var vm = new MainViewModel(Outils.Parametres);
        return (vm, new ParcoursIr(vm.Formulaire, Annee, TauxPourcent));
    }

    internal static Question Q(this ParcoursIr parcours, string id) => parcours[id];

    /// <summary>Texte de chaque champ (catalogue et alternatives), dans l'ordre du formulaire.</summary>
    internal static Dictionary<string, string> Textes(FormulaireSaisie f) =>
        f.Champs.Concat(f.ChampsVariantes).ToDictionary(c => c.Code, c => c.Texte, StringComparer.Ordinal);
}
