using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

public sealed partial class ModuleTaxeFonciere : ISectionEnregistrable
{
    /// <summary>Clé de la section du module dans le contenu du fichier (SPEC § 7, contenu 3).</summary>
    public const string CleSectionTaxeFonciere = "taxeFonciere";

    /// <summary>Noms JSON des six lignes de collectivité, dans l'ordre de <see cref="Lignes"/>.</summary>
    private static readonly string[] NomsLignes = ["commune", "epci", "syndicat", "tse", "gemapi", "taxeIdf"];

    public string CleSection => CleSectionTaxeFonciere;

    private static void Texte(JsonObject o, string cle, ChampTaxeFonciere champ)
    {
        if (champ.Texte.Length > 0)
        {
            o[cle] = champ.Texte;
        }
    }

    /// <summary>Saisie du module, textes tels que saisis et état de la case ; jamais de résultat, jamais la valeur locative. Seuls les champs non vides sont écrits ; null si le module est vide.</summary>
    public JsonNode? EcrireSection()
    {
        if (EstVide)
        {
            return null;
        }

        var racine = new JsonObject();
        Texte(racine, "revenuNet", RevenuNet);
        var collectivites = new JsonObject();
        for (var i = 0; i < Lignes.Count; i++)
        {
            var o = new JsonObject();
            Texte(o, "base", Lignes[i].Base);
            Texte(o, "taux", Lignes[i].Taux);
            Texte(o, "cotisation", Lignes[i].Cotisation);
            if (o.Count > 0)
            {
                collectivites[NomsLignes[i]] = o;
            }
        }

        if (collectivites.Count > 0)
        {
            racine["collectivites"] = collectivites;
        }

        var teom = new JsonObject();
        Texte(teom, "taux", Teom.Taux);
        Texte(teom, "baseAvis", Teom.BaseAvis);
        Texte(teom, "partIncitative", Teom.PartIncitative);
        if (Teom.CinqPremieresAnnees.Coche)
        {
            teom["cinqPremieresAnnees"] = true;
        }

        Texte(teom, "cotisation", Teom.CotisationAvis);
        if (teom.Count > 0)
        {
            racine["teom"] = teom;
        }

        var frais = new JsonObject();
        Texte(frais, "tfpbGemapi", FraisTfpbEtGemapi);
        Texte(frais, "syndicatsTaxeIdf", FraisSyndicatsEtTaxeIdf);
        Texte(frais, "tse", FraisTse);
        Texte(frais, "teom", FraisTeom);
        if (frais.Count > 0)
        {
            racine["frais"] = frais;
        }

        Texte(racine, "totalAvis", TotalAvis);
        Texte(racine, "aPayerAvis", MontantAPayerAvis);
        var situation = EcrireSituation();
        if (situation is not null)
        {
            racine["situation"] = situation;
        }

        return racine;
    }

    /// <summary>Objet « situation » (J27, D49) : textes tels que saisis, seuls les champs non vides ; null si la situation est vide.</summary>
    private JsonObject? EcrireSituation()
    {
        var s = Situation;
        var o = new JsonObject();
        Texte(o, "dateNaissance", s.DateNaissance);
        if (s.AspaOuAsi.Coche)
        {
            o["aspaOuAsi"] = true;
        }

        if (s.Aah.Coche)
        {
            o["aah"] = true;
        }

        if (!s.Occupation.EstVide)
        {
            o["occupation"] = s.Occupation.Valeur;
        }

        var maintien = new JsonObject();
        if (!s.MaintienOrigine.EstVide)
        {
            maintien["origine"] = s.MaintienOrigine.Valeur;
        }

        Texte(maintien, "derniereAnnee", s.MaintienAnnee);
        if (maintien.Count > 0)
        {
            o["maintien"] = maintien;
        }

        Texte(o, "quotePart", s.QuotePart);
        Texte(o, "rfr", s.Rfr);
        Texte(o, "parts", s.Parts);
        return o.Count > 0 ? o : null;
    }

    /// <summary>
    /// Valide la <b>forme</b> de la section (objet, propriétés connues et non répétées, types JSON) sur un module jetable, sans toucher à celui-ci. Le texte d'un champ n'est pas contrôlé : un texte invalide est rechargé
    /// tel quel et signalé à l'écran par le champ (<see cref="ChampTaxeFonciere.Erreur"/>), comme dans l'IR et le module LMNP.
    /// </summary>
    public string? VerifierSection(JsonElement section)
    {
        var essai = new ModuleTaxeFonciere(_parametres, _dispositifs);
        try
        {
            essai.Appliquer(section);
        }
        catch (FormatException e)
        {
            return e.Message;
        }
        catch (InvalidOperationException e)
        {
            return "Section « taxeFonciere » : texte JSON illisible (" + e.Message + ").";
        }

        return null;
    }

    public void ChargerSection(JsonElement? section)
    {
        if (section is { } s)
        {
            if (VerifierSection(s) is { } message)
            {
                throw new ArgumentException(message, nameof(section));
            }

            Appliquer(s);
        }
        else
        {
            Vider();
            Recalculer();
        }

        SectionChargee?.Invoke();
    }

    /// <summary>Levé après chaque chargement de la section (nouveau foyer, ouverture, exemple, import d'une déclaration) : la coquille s'en sert pour effacer le message du dernier import d'avis (J46). Interne : aucun module ne l'écoute.</summary>
    internal event Action? SectionChargee;

    private void Vider()
    {
        _chargement = true;
        try
        {
            foreach (var champ in Champs)
            {
                champ.Definir(string.Empty);
            }

            Teom.CinqPremieresAnnees.Definir(false);
            Situation.Vider();
            // Aide à la saisie jamais enregistrée : vidée aussi (base proposée comprise), zone refermée.
            ValeurLocative.Definir(string.Empty);
            ValeurLocativeOuverte = false;
            Notifier(nameof(BaseProposeeValeur));
            Notifier(nameof(BaseProposee));
            Notifier(nameof(PeutUtiliserBase));
            Notifier(nameof(MessageBlocageUtiliserBase));
            Notifier(nameof(InfobulleUtiliserBase));
            ActualiserZones();
        }
        finally
        {
            _chargement = false;
        }
    }

    /// <summary>Remplace la saisie par la section (forme stricte) sans signaler de modification ; lève <see cref="FormatException"/> si la forme est refusée (le module est alors à moitié rempli : appelé sur un module jetable ou après vérification).</summary>
    private void Appliquer(JsonElement section)
    {
        Vider();
        _chargement = true;
        try
        {
            var proprietes = new Dictionary<string, Action<JsonElement>>
            {
                ["revenuNet"] = Champ("revenuNet", RevenuNet),
                ["collectivites"] = LireCollectivites,
                ["teom"] = LireTeom,
                ["frais"] = LireFrais,
                ["totalAvis"] = Champ("totalAvis", TotalAvis),
                ["aPayerAvis"] = Champ("aPayerAvis", MontantAPayerAvis),
                ["situation"] = LireSituation,
            };
            Objet(section, "la section", proprietes);
            ActualiserZones();
        }
        finally
        {
            _chargement = false;
        }

        Recalculer();
    }

    private static void Objet(JsonElement e, string nom, Dictionary<string, Action<JsonElement>> proprietes)
    {
        if (e.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException($"Section « taxeFonciere » : {nom} doit être un objet.");
        }

        var vues = new HashSet<string>(StringComparer.Ordinal);
        foreach (var p in e.EnumerateObject())
        {
            if (!proprietes.TryGetValue(p.Name, out var lire))
            {
                throw new FormatException($"Section « taxeFonciere » : propriété inconnue « {p.Name} » dans {nom}.");
            }

            if (!vues.Add(p.Name))
            {
                throw new FormatException($"Section « taxeFonciere » : propriété « {p.Name} » répétée dans {nom}.");
            }

            lire(p.Value);
        }
    }

    private static string TexteJson(JsonElement e, string nom) =>
        e.ValueKind == JsonValueKind.String ? e.GetString()! : throw new FormatException($"Section « taxeFonciere » : « {nom} » doit contenir un texte.");

    private static bool Booleen(JsonElement e, string nom) =>
        e.ValueKind is JsonValueKind.True or JsonValueKind.False ? e.GetBoolean() : throw new FormatException($"Section « taxeFonciere » : « {nom} » doit être vrai ou faux.");

    private static Action<JsonElement> Champ(string nom, ChampTaxeFonciere champ) => e => champ.Definir(TexteJson(e, nom));

    private void LireCollectivites(JsonElement e)
    {
        var proprietes = new Dictionary<string, Action<JsonElement>>(StringComparer.Ordinal);
        for (var i = 0; i < Lignes.Count; i++)
        {
            var ligne = Lignes[i];
            var nom = NomsLignes[i];
            proprietes[nom] = v => Objet(v, "la ligne « " + nom + " »", new Dictionary<string, Action<JsonElement>>
            {
                ["base"] = Champ("base", ligne.Base),
                ["taux"] = Champ("taux", ligne.Taux),
                ["cotisation"] = Champ("cotisation", ligne.Cotisation),
            });
        }

        Objet(e, "« collectivites »", proprietes);
    }

    private void LireTeom(JsonElement e) => Objet(e, "« teom »", new Dictionary<string, Action<JsonElement>>
    {
        ["taux"] = Champ("taux", Teom.Taux),
        ["baseAvis"] = Champ("baseAvis", Teom.BaseAvis),
        ["partIncitative"] = Champ("partIncitative", Teom.PartIncitative),
        ["cinqPremieresAnnees"] = v => Teom.CinqPremieresAnnees.Definir(Booleen(v, "cinqPremieresAnnees")),
        ["cotisation"] = Champ("cotisation", Teom.CotisationAvis),
    });

    private void LireFrais(JsonElement e) => Objet(e, "« frais »", new Dictionary<string, Action<JsonElement>>
    {
        ["tfpbGemapi"] = Champ("tfpbGemapi", FraisTfpbEtGemapi),
        ["syndicatsTaxeIdf"] = Champ("syndicatsTaxeIdf", FraisSyndicatsEtTaxeIdf),
        ["tse"] = Champ("tse", FraisTse),
        ["teom"] = Champ("teom", FraisTeom),
    });

    private void LireSituation(JsonElement e) => Objet(e, "« situation »", new Dictionary<string, Action<JsonElement>>
    {
        ["dateNaissance"] = Champ("dateNaissance", Situation.DateNaissance),
        ["aspaOuAsi"] = v => Situation.AspaOuAsi.Definir(Booleen(v, "aspaOuAsi")),
        ["aah"] = v => Situation.Aah.Definir(Booleen(v, "aah")),
        ["occupation"] = v => Choix(v, "occupation", Situation.Occupation),
        ["maintien"] = v => Objet(v, "« maintien »", new Dictionary<string, Action<JsonElement>>
        {
            ["origine"] = o => Choix(o, "origine", Situation.MaintienOrigine),
            ["derniereAnnee"] = Champ("derniereAnnee", Situation.MaintienAnnee),
        }),
        ["quotePart"] = Champ("quotePart", Situation.QuotePart),
        ["rfr"] = Champ("rfr", Situation.Rfr),
        ["parts"] = Champ("parts", Situation.Parts),
    });

    private static void Choix(JsonElement e, string nom, ListeTaxeFonciere liste)
    {
        var cle = TexteJson(e, nom);
        if (cle.Length == 0 || !liste.Definir(cle))
        {
            throw new FormatException($"Section « taxeFonciere » : « {nom} » : choix inconnu « {cle} ».");
        }
    }
}
