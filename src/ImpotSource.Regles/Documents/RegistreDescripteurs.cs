using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace ImpotSource.Regles.Documents;

/// <summary>Identité figée d'une version publiée d'un descripteur : id, version et empreinte SHA-256 (hexadécimal majuscule) de son JSON.</summary>
public sealed record EmpreinteDescripteur(string Id, int Version, string Sha256);

/// <summary>
/// Registre des descripteurs embarqués (ressources <c>Documents/Descripteurs/*.json</c>), vide en J36, premier descripteur réel en J37 (liasse 2033 ; les autres arrivent en J38 à J40). Une version publiée est figée comme un millésime
/// fiscal : sa liste (id, version, empreinte) est recopiée dans un test, qui échoue à toute modification tant que la version n'est pas incrémentée (<see cref="Ecarts"/>).
/// </summary>
public static class RegistreDescripteurs
{
    private const string Prefixe = "ImpotSource.Regles.Documents.";
    private const string Suffixe = ".json";

    /// <summary>Descripteurs embarqués, validés, triés par id puis version.</summary>
    /// <exception cref="InvalidDataException">Ressource invalide ou version en double.</exception>
    public static IReadOnlyList<DescripteurDocument> Tous() => LesPlusRecentes(Ressources());

    /// <summary>Toutes les versions embarquées (publiées, donc figées), validées, triées par id puis version : pour la garde du registre et les tests de chaque version.</summary>
    /// <exception cref="InvalidDataException">Ressource invalide ou version en double.</exception>
    public static IReadOnlyList<DescripteurDocument> ToutesLesVersions() =>
        Ressources().Select(r => LecteurDescripteur.Lire(r.Json)).OrderBy(d => d.Id, StringComparer.Ordinal).ThenBy(d => d.Version).ToList();

    /// <summary>
    /// Une seule version par identifiant, la plus récente : jamais deux descripteurs du même document en concurrence pour la lecture (le moteur refuse un document que plusieurs descripteurs reconnaissent). Les versions
    /// antérieures restent embarquées, figées et inscrites à la liste publiée (<see cref="ToutesLesVersions"/>), mais ne servent plus à lire : une correction passe par une nouvelle version.
    /// </summary>
    internal static IReadOnlyList<DescripteurDocument> LesPlusRecentes(IEnumerable<(string Nom, string Json)> ressources) =>
        ressources.Select(r => LecteurDescripteur.Lire(r.Json)).GroupBy(d => d.Id, StringComparer.Ordinal).Select(g => g.MaxBy(d => d.Version)!).OrderBy(d => d.Id, StringComparer.Ordinal).ToList();

    /// <summary>Empreintes des descripteurs embarqués, triées par id puis version.</summary>
    public static IReadOnlyList<EmpreinteDescripteur> Empreintes() => EmpreintesDe(Ressources());

    /// <summary>Empreintes d'un ensemble de ressources (nom, JSON) : chaque JSON est validé ; (id, version) en double refusé.</summary>
    /// <exception cref="InvalidDataException">Ressource invalide ou version en double.</exception>
    internal static IReadOnlyList<EmpreinteDescripteur> EmpreintesDe(IEnumerable<(string Nom, string Json)> ressources)
    {
        var liste = new List<EmpreinteDescripteur>();
        foreach (var (_, json) in ressources)
        {
            var d = LecteurDescripteur.Lire(json);
            if (liste.Any(e => e.Id == d.Id && e.Version == d.Version))
            {
                throw new InvalidDataException("Deux descripteurs portent le même identifiant et la même version : " + d.Id + ".");
            }

            liste.Add(new EmpreinteDescripteur(d.Id, d.Version, Empreinte(json)));
        }

        return liste.OrderBy(e => e.Id, StringComparer.Ordinal).ThenBy(e => e.Version).ToList();
    }

    /// <summary>SHA-256 (hexadécimal majuscule) du JSON en UTF-8 sans BOM, fins de ligne ramenées à « \n » (indépendant de l'extraction git).</summary>
    public static string Empreinte(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var octets = Encoding.UTF8.GetBytes(json.Replace("\r\n", "\n", StringComparison.Ordinal));
        return Convert.ToHexString(SHA256.HashData(octets));
    }

    /// <summary>Écarts entre la liste publiée et la liste actuelle : version publiée absente ou modifiée, version actuelle non inscrite. Vide si les listes sont identiques.</summary>
    public static IReadOnlyList<string> Ecarts(IReadOnlyList<EmpreinteDescripteur> publie, IReadOnlyList<EmpreinteDescripteur> actuel)
    {
        ArgumentNullException.ThrowIfNull(publie);
        ArgumentNullException.ThrowIfNull(actuel);
        var ecarts = new List<string>();
        foreach (var p in publie)
        {
            var courant = actuel.FirstOrDefault(a => a.Id == p.Id && a.Version == p.Version);
            if (courant is null)
            {
                ecarts.Add($"Version publiée absente : {p.Id} version {p.Version}.");
            }
            else if (!string.Equals(courant.Sha256, p.Sha256, StringComparison.Ordinal))
            {
                ecarts.Add($"Descripteur {p.Id} version {p.Version} modifié sans incrément de version (une version publiée est figée : créer la version suivante).");
            }
        }

        foreach (var a in actuel.Where(a => !publie.Any(p => p.Id == a.Id && p.Version == a.Version)))
        {
            ecarts.Add($"Descripteur {a.Id} version {a.Version} non inscrit à la liste publiée.");
        }

        return ecarts;
    }

    private static List<(string Nom, string Json)> Ressources()
    {
        var assembly = typeof(RegistreDescripteurs).Assembly;
        var liste = new List<(string Nom, string Json)>();
        foreach (var nom in assembly.GetManifestResourceNames().Where(n => n.StartsWith(Prefixe, StringComparison.Ordinal) && n.EndsWith(Suffixe, StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var flux = assembly.GetManifestResourceStream(nom) ?? throw new InvalidDataException("Ressource de descripteur introuvable.");
            using var lecteur = new StreamReader(flux, Encoding.UTF8);
            liste.Add((nom, lecteur.ReadToEnd()));
        }

        return liste;
    }
}
