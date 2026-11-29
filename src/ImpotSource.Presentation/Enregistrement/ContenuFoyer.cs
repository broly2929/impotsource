using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>
/// Contenu en clair d'un fichier (D28) : JSON UTF-8 <c>{"contenu":1,"millesime":2025,"champs":{"&lt;code&gt;":"&lt;texte saisi&gt;"}}</c> des champs dont le texte diffère
/// de la valeur initiale. La saisie est enregistrée, non un résultat : le résultat est recalculé par le moteur. Aucune date ni information machine.
/// </summary>
public static class ContenuFoyer
{
    /// <summary>Version du contenu écrite et seule lue.</summary>
    public const int VersionContenu = 1;

    private static readonly UTF8Encoding Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static IEnumerable<ChampSaisie> Tous(FormulaireSaisie formulaire) => formulaire.Champs.Concat(formulaire.ChampsVariantes);

    /// <summary>Sérialise les champs modifiés (ordre ordinal des codes, texte brut).</summary>
    /// <exception cref="EnregistrementException">Texte non représentable en JSON (substitut Unicode isolé).</exception>
    public static byte[] Serialiser(FormulaireSaisie formulaire)
    {
        ArgumentNullException.ThrowIfNull(formulaire);
        var champs = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var champ in Tous(formulaire).Where(c => !string.Equals(c.Texte, c.TexteInitial, StringComparison.Ordinal)))
        {
            // Le sérialiseur ne lève rien sur un substitut isolé : il le remplace en silence par U+FFFD. Contrôle strict explicite, pour ne jamais enregistrer un texte altéré.
            try
            {
                _ = Strict.GetByteCount(champ.Texte);
            }
            catch (EncoderFallbackException)
            {
                throw EnregistrementException.ContenuInvalide($"le champ « {champ.Code} » contient un caractère non enregistrable (substitut Unicode isolé).");
            }

            champs.Add(champ.Code, champ.Texte);
        }

        return JsonSerializer.SerializeToUtf8Bytes(new Document { Contenu = VersionContenu, Millesime = formulaire.AnneeRevenus, Champs = champs });
    }

    /// <summary>Lit et valide le contenu, sans toucher au formulaire : version de contenu 1, millésime du formulaire, codes connus, valeurs textuelles.</summary>
    /// <returns>Texte par code de champ ; les champs absents reprennent leur valeur initiale.</returns>
    /// <exception cref="EnregistrementException">Contenu invalide.</exception>
    public static IReadOnlyDictionary<string, string> Lire(byte[] contenu, FormulaireSaisie formulaire)
    {
        ArgumentNullException.ThrowIfNull(contenu);
        ArgumentNullException.ThrowIfNull(formulaire);
        var connus = Tous(formulaire).Select(c => c.Code).ToHashSet(StringComparer.Ordinal);
        try
        {
            using var document = JsonDocument.Parse(contenu);
            var racine = document.RootElement;
            if (racine.ValueKind != JsonValueKind.Object)
            {
                throw EnregistrementException.ContenuInvalide("l'objet racine est attendu.");
            }

            JsonElement? contenuBrut = null;
            JsonElement? millesimeBrut = null;
            JsonElement? champsBruts = null;
            string? anomalie = null;
            foreach (var p in racine.EnumerateObject())
            {
                switch (p.Name)
                {
                    case "contenu" when contenuBrut is null:
                        contenuBrut = p.Value;
                        break;
                    case "millesime" when millesimeBrut is null:
                        millesimeBrut = p.Value;
                        break;
                    case "champs" when champsBruts is null:
                        champsBruts = p.Value;
                        break;
                    default:
                        anomalie ??= $"propriété inconnue ou répétée « {p.Name} ».";
                        break;
                }
            }

            if (contenuBrut is null || millesimeBrut is null || champsBruts is null)
            {
                throw EnregistrementException.ContenuInvalide("les propriétés contenu, millesime et champs sont obligatoires.");
            }

            // Version de contenu et millésime d'abord : un fichier d'une autre version ou d'un autre millésime est signalé comme tel, avant toute remarque sur son contenu.
            var version = Entier(contenuBrut.Value, "contenu");
            if (version != VersionContenu)
            {
                throw EnregistrementException.ContenuInvalide(string.Create(CultureInfo.InvariantCulture, $"version de contenu {version} non prise en charge (version {VersionContenu} attendue)."));
            }

            var millesime = Entier(millesimeBrut.Value, "millesime");
            if (millesime != formulaire.AnneeRevenus)
            {
                throw EnregistrementException.ContenuInvalide(string.Create(CultureInfo.InvariantCulture, $"millésime {millesime} différent de celui du simulateur ({formulaire.AnneeRevenus})."));
            }

            if (anomalie is not null)
            {
                throw EnregistrementException.ContenuInvalide(anomalie);
            }

            var champs = LireChamps(champsBruts.Value, connus);
            return champs;
        }
        catch (JsonException e)
        {
            throw EnregistrementException.ContenuInvalide("JSON invalide (" + e.Message + ")");
        }
        catch (InvalidOperationException e)
        {
            throw EnregistrementException.ContenuInvalide("JSON invalide (" + e.Message + ")");
        }
    }

    private static int Entier(JsonElement valeur, string nom) =>
        valeur.ValueKind == JsonValueKind.Number && valeur.TryGetInt32(out var n) ? n : throw EnregistrementException.ContenuInvalide($"« {nom} » doit être un entier.");

    private static Dictionary<string, string> LireChamps(JsonElement valeur, HashSet<string> connus)
    {
        if (valeur.ValueKind != JsonValueKind.Object)
        {
            throw EnregistrementException.ContenuInvalide("« champs » doit être un objet.");
        }

        var champs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var p in valeur.EnumerateObject())
        {
            if (!connus.Contains(p.Name))
            {
                throw EnregistrementException.ContenuInvalide($"champ inconnu « {p.Name} ».");
            }

            if (p.Value.ValueKind != JsonValueKind.String)
            {
                throw EnregistrementException.ContenuInvalide($"le champ « {p.Name} » doit contenir un texte.");
            }

            if (!champs.TryAdd(p.Name, p.Value.GetString()!))
            {
                throw EnregistrementException.ContenuInvalide($"champ « {p.Name} » répété.");
            }
        }

        return champs;
    }

    private sealed class Document
    {
        [JsonPropertyName("contenu")]
        public int Contenu { get; set; }

        [JsonPropertyName("millesime")]
        public int Millesime { get; set; }

        [JsonPropertyName("champs")]
        public SortedDictionary<string, string> Champs { get; set; } = new(StringComparer.Ordinal);
    }
}
