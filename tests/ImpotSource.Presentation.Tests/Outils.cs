using ImpotSource.Presentation;
using ImpotSource.Regles;

namespace ImpotSource.Presentation.Tests;

internal static class Outils
{
    internal static ImpotSource.Core.ParametresFoyer Parametres { get; } = FabriqueParametres.Foyer(2025);

    /// <summary>Remplit des champs comme le ferait l'utilisateur (texte saisi), en une seule modification groupée.</summary>
    internal static FormulaireSaisie Remplir(FormulaireSaisie f, params (string Code, string Texte)[] saisie)
    {
        using (f.GrouperModifications())
        {
            foreach (var (code, texte) in saisie)
            {
                f[code].Texte = texte;
            }
        }

        return f;
    }

    internal static MainViewModel Remplir(MainViewModel vm, params (string Code, string Texte)[] saisie)
    {
        using (vm.GrouperModifications())
        {
            foreach (var (code, texte) in saisie)
            {
                vm.Formulaire[code].Texte = texte;
            }
        }

        return vm;
    }
}
