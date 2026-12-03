using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ImpotSource.Presentation.Modules;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>
/// Contenu en clair d'un fichier (D28) : JSON UTF-8 <c>{"contenu":1,"millesime":2025,"champs":{"&lt;code&gt;":"&lt;texte saisi&gt;"}}</c> des champs dont le texte diffère
/// de la valeur initiale. La saisie est enregistrée, non un résultat : le résultat est recalculé par le moteur. Aucune date ni information machine.
/// Sections de modules (J19, D40, SPEC § 7) : le <b>contenu 2</b> ajoute à la racine une propriété par section non vide (« locationMeublee »). Règle d'écriture : contenu 1 si toutes les sections
/// sont vides (fichier toujours lisible par 0.15 à 0.18), contenu 2 sinon. Règle de lecture : contenus 1 et 2 ; toute autre version, toute section inconnue ou répétée, une section dans un
/// contenu 1, un contenu 2 sans section, ou une section de forme invalide est refusé (un texte de champ de section invalide est rechargé tel quel et signalé à l'écran par le champ).
/// <para>
/// J27 (D49, 0.27.0) : <b>contenu 3 inchangé</b> ; l'objet facultatif « situation » de la section « taxeFonciere » est une propriété de plus de cette section (un fichier de 0.26.0 se relit tel quel ; un fichier qui la porte n'est pas lisible par 0.26.0).
/// J26 (D48, 0.26.0) : le <b>contenu 3</b> porte la section « taxeFonciere ». Écriture : section « taxeFonciere » non vide, contenu 3 (avec la section « locationMeublee » si elle n'est pas vide) ; sinon section
/// « locationMeublee » non vide, contenu 2 ; sinon contenu 1 ; les contenus 1 et 2 sont écrits octet pour octet comme en 0.25.0. Lecture : contenus 1, 2 et 3 ; un contenu 2 refuse « taxeFonciere » ; un contenu 3 exige
/// « taxeFonciere » (« locationMeublee » facultative) ; toute autre version ou section est refusée. Un fichier de contenu 3 n'est pas lisible par 0.25.0 et les versions antérieures.
/// </para>
/// </summary>
public static class ContenuFoyer
{
    /// <summary>Version du contenu sans section (écrite quand toutes les sections sont vides).</summary>
    public const int VersionContenu = 1;

    /// <summary>Version du contenu avec section de module (J19).</summary>
    public const int VersionContenuAvecSections = 2;

    /// <summary>Version du contenu avec la section « taxeFonciere » (J26, D48).</summary>
    public const int VersionContenuAvecTaxeFonciere = 3;

    /// <summary>Clé de la section du module Taxe foncière (identique à <c>ModuleTaxeFonciere.CleSectionTaxeFonciere</c>, contrôlé par test) : sa présence impose le contenu 3.</summary>
    public const string CleSectionTaxeFonciere = "taxeFonciere";

    private static readonly UTF8Encoding Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static IEnumerable<ChampSaisie> Tous(FormulaireSaisie formulaire) => formulaire.Champs.Concat(formulaire.ChampsVariantes);

    /// <summary>Contenu lu : textes des champs de l'IR et sections de modules (copies indépendantes du document JSON lu).</summary>
    public sealed record ContenuLu(IReadOnlyDictionary<string, string> Champs, IReadOnlyDictionary<string, JsonElement> Sections);

    /// <summary>Sérialise les champs modifiés (ordre ordinal des codes, texte brut), en contenu 1.</summary>
    /// <exception cref="EnregistrementException">Texte non représentable en JSON (substitut Unicode isolé).</exception>
    public static byte[] Serialiser(FormulaireSaisie formulaire) => Serialiser(formulaire, []);

    /// <summary>
    /// Sérialise les champs modifiés et les sections non vides : contenu 1 si toutes les sections sont vides (octets identiques à 0.18), contenu 3 si la section « taxeFonciere » est non vide (J26), contenu 2 sinon
    /// (octets identiques à 0.25.0).
    /// </summary>
    /// <exception cref="EnregistrementException">Texte non représentable en JSON (substitut Unicode isolé).</exception>
    public static byte[] Serialiser(FormulaireSaisie formulaire, IReadOnlyList<ISectionEnregistrable> sections)
    {
        ArgumentNullException.ThrowIfNull(formulaire);
        ArgumentNullException.ThrowIfNull(sections);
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

        var ecrites = sections.Where(s => !s.EstVide).Select(s => (s.CleSection, Noeud: s.EcrireSection())).Where(x => x.Noeud is not null).ToList();
        foreach (var (cle, noeud) in ecrites)
        {
            VerifierTextes(noeud!, cle);
        }

        if (ecrites.Count == 0)
        {
            return JsonSerializer.SerializeToUtf8Bytes(new Document { Contenu = VersionContenu, Millesime = formulaire.AnneeRevenus, Champs = champs });
        }

        var version = ecrites.Any(e => string.Equals(e.CleSection, CleSectionTaxeFonciere, StringComparison.Ordinal)) ? VersionContenuAvecTaxeFonciere : VersionContenuAvecSections;
        var racine = new JsonObject
        {
            ["contenu"] = version,
            ["millesime"] = formulaire.AnneeRevenus,
            ["champs"] = new JsonObject(champs.Select(c => KeyValuePair.Create<string, JsonNode?>(c.Key, JsonValue.Create(c.Value)))),
        };
        foreach (var (cle, noeud) in ecrites)
        {
            racine[cle] = noeud;
        }

        return JsonSerializer.SerializeToUtf8Bytes(racine);
    }

    /// <summary>Contrôle strict des textes d'une section à l'écriture : un substitut Unicode isolé serait remplacé en silence par U+FFFD par le sérialiseur.</summary>
    private static void VerifierTextes(JsonNode noeud, string cle)
    {
        switch (noeud)
        {
            case JsonObject objet:
                foreach (var (nom, valeur) in objet)
                {
                    ControlerTexte(nom, cle);
                    if (valeur is not null)
                    {
                        VerifierTextes(valeur, cle);
                    }
                }

                break;
            case JsonArray tableau:
                foreach (var valeur in tableau)
                {
                    if (valeur is not null)
                    {
                        VerifierTextes(valeur, cle);
                    }
                }

                break;
            case JsonValue valeur when valeur.TryGetValue<string>(out var texte):
                ControlerTexte(texte, cle);
                break;
        }
    }

    private static void ControlerTexte(string texte, string cle)
    {
        try
        {
            _ = Strict.GetByteCount(texte);
        }
        catch (EncoderFallbackException)
        {
            throw EnregistrementException.ContenuInvalide($"la section « {cle} » contient un caractère non enregistrable (substitut Unicode isolé).");
        }
    }

    /// <summary>Lit et valide un contenu sans section (version 1 seule : toute section est inconnue), sans toucher au formulaire.</summary>
    /// <returns>Texte par code de champ ; les champs absents reprennent leur valeur initiale.</returns>
    /// <exception cref="EnregistrementException">Contenu invalide.</exception>
    public static IReadOnlyDictionary<string, string> Lire(byte[] contenu, FormulaireSaisie formulaire) => LireContenu(contenu, formulaire, []).Champs;

    /// <summary>
    /// Lit et valide le contenu, sans toucher au formulaire ni aux modules : version 1, 2 ou 3, millésime du formulaire, codes connus, valeurs textuelles, sections connues, uniques et
    /// de forme valide (<see cref="ISectionEnregistrable.VerifierSection"/>).
    /// </summary>
    /// <exception cref="EnregistrementException">Contenu invalide.</exception>
    public static ContenuLu LireContenu(byte[] contenu, FormulaireSaisie formulaire, IReadOnlyList<ISectionEnregistrable> sections)
    {
        ArgumentNullException.ThrowIfNull(contenu);
        ArgumentNullException.ThrowIfNull(formulaire);
        ArgumentNullException.ThrowIfNull(sections);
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
            var autres = new List<JsonProperty>();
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
                    case "contenu" or "millesime" or "champs":
                        anomalie ??= $"propriété inconnue ou répétée « {p.Name} ».";
                        break;
                    default:
                        autres.Add(p);
                        break;
                }
            }

            if (contenuBrut is null || millesimeBrut is null || champsBruts is null)
            {
                throw EnregistrementException.ContenuInvalide("les propriétés contenu, millesime et champs sont obligatoires.");
            }

            // Version de contenu et millésime d'abord : un fichier d'une autre version ou d'un autre millésime est signalé comme tel, avant toute remarque sur son contenu.
            var version = Entier(contenuBrut.Value, "contenu");
            if (version is not (VersionContenu or VersionContenuAvecSections or VersionContenuAvecTaxeFonciere))
            {
                throw EnregistrementException.ContenuInvalide(
                    string.Create(CultureInfo.InvariantCulture, $"version de contenu {version} non prise en charge (versions {VersionContenu}, {VersionContenuAvecSections} et {VersionContenuAvecTaxeFonciere} attendues)."));
            }

            var millesime = Entier(millesimeBrut.Value, "millesime");
            if (millesime != formulaire.AnneeRevenus)
            {
                throw EnregistrementException.ContenuInvalide(string.Create(CultureInfo.InvariantCulture, $"millésime {millesime} différent de celui du simulateur ({formulaire.AnneeRevenus})."));
            }

            if (version == VersionContenu && autres.Count > 0)
            {
                anomalie ??= $"propriété inconnue ou répétée « {autres[0].Name} » (une section exige la version {VersionContenuAvecSections} ou {VersionContenuAvecTaxeFonciere}).";
            }

            if (anomalie is not null)
            {
                throw EnregistrementException.ContenuInvalide(anomalie);
            }

            var champs = LireChamps(champsBruts.Value, connus);
            var lues = version == VersionContenu ? new Dictionary<string, JsonElement>(StringComparer.Ordinal) : LireSections(autres, sections, version);
            return new ContenuLu(champs, lues);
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

    /// <summary>
    /// Sections d'un contenu 2 ou 3 : chacune connue d'un module, unique et valide ; au moins une (sinon le contenu aurait été écrit en version 1). Un contenu 2 refuse « taxeFonciere » (elle impose la version 3) ;
    /// un contenu 3 l'exige (sinon il aurait été écrit en version 2).
    /// </summary>
    private static Dictionary<string, JsonElement> LireSections(List<JsonProperty> proprietes, IReadOnlyList<ISectionEnregistrable> sections, int version)
    {
        var lues = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var p in proprietes)
        {
            if (version == VersionContenuAvecSections && string.Equals(p.Name, CleSectionTaxeFonciere, StringComparison.Ordinal))
            {
                throw EnregistrementException.ContenuInvalide($"la section « {p.Name} » exige la version {VersionContenuAvecTaxeFonciere}.");
            }

            var section = sections.FirstOrDefault(s => string.Equals(s.CleSection, p.Name, StringComparison.Ordinal))
                ?? throw EnregistrementException.ContenuInvalide($"section inconnue « {p.Name} ».");
            if (lues.ContainsKey(p.Name))
            {
                throw EnregistrementException.ContenuInvalide($"section « {p.Name} » répétée.");
            }

            if (p.Value.ValueKind != JsonValueKind.Object)
            {
                throw EnregistrementException.ContenuInvalide($"la section « {p.Name} » doit être un objet.");
            }

            if (section.VerifierSection(p.Value) is { } message)
            {
                throw EnregistrementException.ContenuInvalide($"section « {p.Name} » : {message}");
            }

            lues.Add(p.Name, p.Value.Clone());
        }

        if (version == VersionContenuAvecTaxeFonciere && !lues.ContainsKey(CleSectionTaxeFonciere))
        {
            throw EnregistrementException.ContenuInvalide($"le contenu de version {VersionContenuAvecTaxeFonciere} doit comporter la section « {CleSectionTaxeFonciere} ».");
        }

        if (lues.Count == 0)
        {
            throw EnregistrementException.ContenuInvalide($"le contenu de version {version} doit comporter au moins une section.");
        }

        return lues;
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
