using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using ImpotSource.Core;

namespace ImpotSource.Presentation.Modules.Lmnp;

public sealed partial class ModuleLmnp
{
    /// <summary>Clé de la section du module dans le contenu du fichier (SPEC § 7).</summary>
    public const string CleSectionLocationMeublee = "locationMeublee";

    public event EventHandler? SaisieModifiee;

    public string CleSection => CleSectionLocationMeublee;

    /// <summary>Vrai si toute la saisie est à sa valeur initiale (aucun bien, choix par défaut, déficits vides).</summary>
    public bool EstVide =>
        Biens.Count == 0 && Titulaires.All(t => t.EstParDefaut) && _optionFrais == OptionFraisAcquisition.Incorporation && !_comptabiliteSuperSimplifiee
        && Deficits.All(d => d.Montant.Texte.Length == 0);

    private static readonly (string Nom, TitulaireLmnp Valeur)[] NomsTitulaires =
        [("declarant1", TitulaireLmnp.Declarant1), ("declarant2", TitulaireLmnp.Declarant2), ("personnesACharge", TitulaireLmnp.PersonnesACharge)];

    private static readonly (string Nom, NatureImmobilisation Valeur)[] NomsNatures =
    [
        ("terrain", NatureImmobilisation.Terrain), ("construction", NatureImmobilisation.Construction), ("agencementsTravaux", NatureImmobilisation.AgencementsTravaux),
        ("mobilier", NatureImmobilisation.Mobilier),
    ];

    private static readonly (string Nom, NatureChargeLmnp Valeur)[] NomsCharges =
    [
        ("autresChargesExternes", NatureChargeLmnp.AutresChargesExternes), ("impotsTaxes", NatureChargeLmnp.ImpotsTaxes), ("chargesFinancieres", NatureChargeLmnp.ChargesFinancieres),
    ];

    private static readonly (string Nom, OptionFraisAcquisition Valeur)[] NomsOptions =
        [("incorporation", OptionFraisAcquisition.Incorporation), ("charge", OptionFraisAcquisition.Charge)];

    private static string NomDe<T>((string Nom, T Valeur)[] noms, T valeur)
        where T : struct, Enum => noms.First(n => EqualityComparer<T>.Default.Equals(n.Valeur, valeur)).Nom;

    /// <summary>Saisie du module, textes tels que saisis ; jamais de résultat. Seuls les champs non vides sont écrits.</summary>
    public JsonNode? EcrireSection()
    {
        if (EstVide)
        {
            return null;
        }

        var racine = new JsonObject { ["optionFrais"] = NomDe(NomsOptions, _optionFrais) };
        if (_comptabiliteSuperSimplifiee)
        {
            racine["comptabiliteSuperSimplifiee"] = true;
        }

        var titulaires = new JsonArray();
        foreach (var t in Titulaires.Where(t => !t.EstParDefaut))
        {
            var o = new JsonObject { ["titulaire"] = NomDe(NomsTitulaires, t.Titulaire) };
            if (t.RecettesSoumisesCotisations)
            {
                o["recettesSoumisesCotisations"] = true;
            }

            if (t.ChargesNonAfferentes.Count > 0)
            {
                o["chargesNonAfferentes"] = new JsonArray(t.ChargesNonAfferentes.Select(c => (JsonNode?)EcrireCharge(c)).ToArray());
            }

            titulaires.Add(o);
        }

        if (titulaires.Count > 0)
        {
            racine["titulaires"] = titulaires;
        }

        racine["biens"] = new JsonArray(Biens.Select(b => (JsonNode?)EcrireBien(b)).ToArray());
        var deficits = new JsonObject();
        foreach (var d in Deficits.Where(d => d.Montant.Texte.Length > 0))
        {
            deficits[d.Code] = d.Montant.Texte;
        }

        if (deficits.Count > 0)
        {
            racine["deficitsAnterieurs"] = deficits;
        }

        return racine;
    }

    private static void Texte(JsonObject o, string cle, ChampLmnp champ)
    {
        if (champ.Texte.Length > 0)
        {
            o[cle] = champ.Texte;
        }
    }

    private static JsonObject EcrireCharge(ChargeSaisie c)
    {
        var o = new JsonObject();
        Texte(o, "libelle", c.Libelle);
        o["nature"] = NomDe(NomsCharges, c.Nature);
        Texte(o, "montant", c.Montant);
        return o;
    }

    private static JsonObject EcrireBien(BienSaisie b)
    {
        var o = new JsonObject();
        Texte(o, "libelle", b.Libelle);
        o["titulaire"] = NomDe(NomsTitulaires, b.Titulaire);
        Texte(o, "dateAcquisition", b.DateAcquisition);
        Texte(o, "fraisAcquisition", b.FraisAcquisition);
        Texte(o, "debutLocation", b.DebutLocation);
        Texte(o, "finLocation", b.FinLocation);
        if (b.NonLoueSurExercice)
        {
            o["nonLoue"] = true;
        }

        Texte(o, "dateCession", b.DateCession);
        Texte(o, "loyers", b.Loyers);
        Texte(o, "valeurLocative", b.ValeurLocative);
        Texte(o, "cumulComptable", b.CumulComptable);
        if (b.Immobilisations.Count > 0)
        {
            o["immobilisations"] = new JsonArray(b.Immobilisations.Select(i =>
            {
                var x = new JsonObject();
                Texte(x, "libelle", i.Libelle);
                x["nature"] = NomDe(NomsNatures, i.Nature);
                Texte(x, "valeur", i.Valeur);
                Texte(x, "dureeAnnees", i.DureeAnnees);
                Texte(x, "miseEnService", i.MiseEnService);
                Texte(x, "sortie", i.Sortie);
                return (JsonNode?)x;
            }).ToArray());
        }

        if (b.Charges.Count > 0)
        {
            o["charges"] = new JsonArray(b.Charges.Select(c => (JsonNode?)EcrireCharge(c)).ToArray());
        }

        if (b.Differes.Count > 0)
        {
            o["differes"] = new JsonArray(b.Differes.Select(d =>
            {
                var x = new JsonObject();
                Texte(x, "anneeOrigine", d.AnneeOrigine);
                Texte(x, "montant", d.Montant);
                return (JsonNode?)x;
            }).ToArray());
        }

        return o;
    }

    /// <summary>Nombre maximal d'éléments d'un tableau de la section (garde-fou de lecture d'un fichier altéré, sans portée fiscale).</summary>
    public const int ElementsMaximum = 1000;

    /// <summary>
    /// Valide la <b>forme</b> de la section (objet, propriétés connues et non répétées, types JSON, valeurs énumérées, nombre d'éléments) sur un module jetable, sans toucher à celui-ci.
    /// Le texte d'un champ n'est pas contrôlé : un texte invalide est rechargé tel quel et signalé à l'écran par le champ (<see cref="ChampLmnp.Erreur"/>), comme dans l'IR.
    /// </summary>
    public string? VerifierSection(JsonElement section)
    {
        var essai = new ModuleLmnp(_parametres);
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
            return "Section « locationMeublee » : texte JSON illisible (" + e.Message + ").";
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
    }

    private void Vider()
    {
        _chargement = true;
        try
        {
            Biens.Clear();
            foreach (var t in Titulaires)
            {
                t.RecettesSoumisesCotisations = false;
                t.ChargesNonAfferentes.Clear();
            }

            foreach (var d in Deficits)
            {
                d.Montant.Definir(string.Empty);
            }

            _optionFrais = OptionFraisAcquisition.Incorporation;
            _comptabiliteSuperSimplifiee = false;
            _casParticuliersOuverts = false;
        }
        finally
        {
            _chargement = false;
        }

        Notifier(nameof(OptionFrais));
        Notifier(nameof(ComptabiliteSuperSimplifiee));
        ActualiserCasParticuliers();
    }

    /// <summary>Remplace la saisie par la section (forme stricte) sans signaler de modification ; lève <see cref="FormatException"/> si la forme est refusée (le module est alors à moitié rempli : appelé sur un module jetable ou après vérification).</summary>
    private void Appliquer(JsonElement section)
    {
        Vider();
        _chargement = true;
        try
        {
            Objet(section, "la section", new Dictionary<string, Action<JsonElement>>
            {
                ["optionFrais"] = e => _optionFrais = Enumere(e, "optionFrais", NomsOptions),
                ["comptabiliteSuperSimplifiee"] = e => _comptabiliteSuperSimplifiee = Booleen(e, "comptabiliteSuperSimplifiee"),
                ["titulaires"] = LireTitulaires,
                ["biens"] = e => Tableau(e, "biens", LireBien),
                ["deficitsAnterieurs"] = LireDeficits,
            });
        }
        finally
        {
            _chargement = false;
        }

        Notifier(nameof(OptionFrais));
        Notifier(nameof(ComptabiliteSuperSimplifiee));
        ActualiserCasParticuliers();
        Recalculer();
    }

    private static void Objet(JsonElement e, string nom, Dictionary<string, Action<JsonElement>> proprietes)
    {
        if (e.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException($"Section « locationMeublee » : {nom} doit être un objet.");
        }

        var vues = new HashSet<string>(StringComparer.Ordinal);
        foreach (var p in e.EnumerateObject())
        {
            if (!proprietes.TryGetValue(p.Name, out var lire))
            {
                throw new FormatException($"Section « locationMeublee » : propriété inconnue « {p.Name} » dans {nom}.");
            }

            if (!vues.Add(p.Name))
            {
                throw new FormatException($"Section « locationMeublee » : propriété « {p.Name} » répétée dans {nom}.");
            }

            lire(p.Value);
        }
    }

    private static void Tableau(JsonElement e, string nom, Action<JsonElement> lire)
    {
        if (e.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException($"Section « locationMeublee » : « {nom} » doit être un tableau.");
        }

        if (e.GetArrayLength() > ElementsMaximum)
        {
            throw new FormatException($"Section « locationMeublee » : « {nom} » compte plus de {ElementsMaximum.ToString(System.Globalization.CultureInfo.InvariantCulture)} éléments.");
        }

        foreach (var x in e.EnumerateArray())
        {
            lire(x);
        }
    }

    private static string TexteJson(JsonElement e, string nom) =>
        e.ValueKind == JsonValueKind.String ? e.GetString()! : throw new FormatException($"Section « locationMeublee » : « {nom} » doit contenir un texte.");

    private static bool Booleen(JsonElement e, string nom) =>
        e.ValueKind is JsonValueKind.True or JsonValueKind.False ? e.GetBoolean() : throw new FormatException($"Section « locationMeublee » : « {nom} » doit être vrai ou faux.");

    private static T Enumere<T>(JsonElement e, string nom, (string Nom, T Valeur)[] noms)
    {
        var texte = TexteJson(e, nom);
        foreach (var n in noms)
        {
            if (string.Equals(n.Nom, texte, StringComparison.Ordinal))
            {
                return n.Valeur;
            }
        }

        throw new FormatException($"Section « locationMeublee » : valeur inconnue « {texte} » pour « {nom} ».");
    }

    private static Action<JsonElement> Champ(string nom, ChampLmnp champ) => e => champ.Definir(TexteJson(e, nom));

    private void LireTitulaires(JsonElement e)
    {
        var vus = new HashSet<TitulaireLmnp>();
        Tableau(e, "titulaires", x =>
        {
            TitulaireSaisie? cible = null;
            var proprietes = new Dictionary<string, Action<JsonElement>>
            {
                ["titulaire"] = v =>
                {
                    var t = Enumere(v, "titulaire", NomsTitulaires);
                    if (!vus.Add(t))
                    {
                        throw new FormatException($"Section « locationMeublee » : titulaire « {TexteJson(v, "titulaire")} » répété.");
                    }

                    cible = Titulaires.First(s => s.Titulaire == t);
                },
                ["recettesSoumisesCotisations"] = v => Cible(cible).RecettesSoumisesCotisations = Booleen(v, "recettesSoumisesCotisations"),
                ["chargesNonAfferentes"] = v => Tableau(v, "chargesNonAfferentes", c => Cible(cible).ChargesNonAfferentes.Add(LireCharge(c, nonAfferente: true))),
            };
            Objet(x, "un titulaire", proprietes);
            _ = Cible(cible);
        });
    }

    private static TitulaireSaisie Cible(TitulaireSaisie? cible) =>
        cible ?? throw new FormatException("Section « locationMeublee » : « titulaire » doit précéder les autres propriétés d'un titulaire.");

    private static ChargeSaisie LireCharge(JsonElement e, bool nonAfferente = false)
    {
        var c = new ChargeSaisie(nonAfferente);
        Objet(e, "une charge", new Dictionary<string, Action<JsonElement>>
        {
            ["libelle"] = Champ("libelle", c.Libelle),
            ["nature"] = v => c.Nature = Enumere(v, "nature", NomsCharges),
            ["montant"] = Champ("montant", c.Montant),
        });
        return c;
    }

    private void LireBien(JsonElement e)
    {
        var b = new BienSaisie(_exercice);
        Objet(e, "un logement", new Dictionary<string, Action<JsonElement>>
        {
            ["libelle"] = Champ("libelle", b.Libelle),
            ["titulaire"] = v => b.Titulaire = Enumere(v, "titulaire", NomsTitulaires),
            ["dateAcquisition"] = Champ("dateAcquisition", b.DateAcquisition),
            ["fraisAcquisition"] = Champ("fraisAcquisition", b.FraisAcquisition),
            ["debutLocation"] = Champ("debutLocation", b.DebutLocation),
            ["finLocation"] = Champ("finLocation", b.FinLocation),
            ["nonLoue"] = v => b.NonLoueSurExercice = Booleen(v, "nonLoue"),
            ["dateCession"] = Champ("dateCession", b.DateCession),
            ["loyers"] = Champ("loyers", b.Loyers),
            ["valeurLocative"] = Champ("valeurLocative", b.ValeurLocative),
            ["cumulComptable"] = Champ("cumulComptable", b.CumulComptable),
            ["immobilisations"] = v => Tableau(v, "immobilisations", i => b.Immobilisations.Add(LireImmobilisation(i))),
            ["charges"] = v => Tableau(v, "charges", c => b.Charges.Add(LireCharge(c))),
            ["differes"] = v => Tableau(v, "differes", d => b.Differes.Add(LireDiffere(d))),
        });
        Biens.Add(b);
    }

    private static ImmobilisationSaisie LireImmobilisation(JsonElement e)
    {
        var i = new ImmobilisationSaisie();
        Objet(e, "une immobilisation", new Dictionary<string, Action<JsonElement>>
        {
            ["libelle"] = Champ("libelle", i.Libelle),
            ["nature"] = v => i.Nature = Enumere(v, "nature", NomsNatures),
            ["valeur"] = Champ("valeur", i.Valeur),
            ["dureeAnnees"] = Champ("dureeAnnees", i.DureeAnnees),
            ["miseEnService"] = Champ("miseEnService", i.MiseEnService),
            ["sortie"] = Champ("sortie", i.Sortie),
        });
        return i;
    }

    private DiffereSaisie LireDiffere(JsonElement e)
    {
        var d = new DiffereSaisie(_exercice - 1);
        Objet(e, "un différé", new Dictionary<string, Action<JsonElement>>
        {
            ["anneeOrigine"] = Champ("anneeOrigine", d.AnneeOrigine),
            ["montant"] = Champ("montant", d.Montant),
        });
        return d;
    }

    private void LireDeficits(JsonElement e)
    {
        var proprietes = Deficits.ToDictionary(d => d.Code, d => Champ(d.Code, d.Montant), StringComparer.Ordinal);
        Objet(e, "les déficits antérieurs", proprietes);
    }
}
