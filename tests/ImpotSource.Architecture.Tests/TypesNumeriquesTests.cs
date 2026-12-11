using System.Reflection;

namespace ImpotSource.Architecture.Tests;

public class TypesNumeriquesTests
{
    private static readonly Type[] TypesInterdits = [typeof(double), typeof(float)];

    private const BindingFlags MembresPublics =
        BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>Vrai si le type est double/float, ou en contient (tableau, Nullable, générique, ref).</summary>
    private static bool ContientFlottant(Type type)
    {
        if (type.HasElementType)
        {
            return ContientFlottant(type.GetElementType()!);
        }

        if (TypesInterdits.Contains(type))
        {
            return true;
        }

        return type.IsGenericType && type.GetGenericArguments().Any(ContientFlottant);
    }

    internal static IEnumerable<string> SignaturesFautives(Type type)
    {
        foreach (var champ in type.GetFields(MembresPublics).Where(c => ContientFlottant(c.FieldType)))
        {
            yield return $"{type.FullName}.{champ.Name} (champ)";
        }

        foreach (var propriete in type.GetProperties(MembresPublics).Where(p => ContientFlottant(p.PropertyType)))
        {
            yield return $"{type.FullName}.{propriete.Name} (propriété)";
        }

        foreach (var methode in type.GetMethods(MembresPublics).Cast<MethodBase>().Concat(type.GetConstructors(MembresPublics)))
        {
            var retour = methode is MethodInfo mi ? mi.ReturnType : typeof(void);
            if (ContientFlottant(retour) || methode.GetParameters().Any(p => ContientFlottant(p.ParameterType)))
            {
                yield return $"{type.FullName}.{methode.Name} (signature)";
            }
        }
    }

    [Fact]
    public void Aucun_type_public_de_Core_n_expose_double_ou_float()
    {
        var typesPublics = Assemblies.Core.GetExportedTypes();
        Assert.NotEmpty(typesPublics);

        var fautes = typesPublics.SelectMany(SignaturesFautives).ToList();

        Assert.True(fautes.Count == 0, "Montants en decimal uniquement. Fautes : " + string.Join(" ; ", fautes));
    }
}
