using System.Reflection;
using ImpotSource.Core;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Assemblies analysées par les tests d'architecture.
/// Core est ancrée sur le type <see cref="Montant"/> ; Regles, Optimiseur et Presentation sont chargées par nom
/// (références de projet copiées dans le dossier de sortie).
/// </summary>
internal static class Assemblies
{
    public static Assembly Core => typeof(Montant).Assembly;

    public static Assembly Regles => Assembly.Load(new AssemblyName("ImpotSource.Regles"));

    public static Assembly Optimiseur => Assembly.Load(new AssemblyName("ImpotSource.Optimiseur"));

    public static Assembly Presentation => Assembly.Load(new AssemblyName("ImpotSource.Presentation"));

    /// <summary>Tous les projets hors App (App n'est construite que sous Windows).</summary>
    public static TheoryData<string> HorsApp => new() { "ImpotSource.Core", "ImpotSource.Regles", "ImpotSource.Optimiseur", "ImpotSource.Presentation" };

    public static Assembly ParNom(string nom) => Assembly.Load(new AssemblyName(nom));

    /// <summary>Noms des assemblies référencées (niveau métadonnées, indépendant des types présents).</summary>
    public static IReadOnlyList<string> References(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty).ToList();
}
