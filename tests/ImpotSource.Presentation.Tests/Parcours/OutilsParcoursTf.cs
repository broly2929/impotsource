using System.Globalization;
using System.Text.Json;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;
using ImpotSource.Presentation.Parcours;
using ImpotSource.Presentation.Tests.Modules;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Aides de test du parcours « Taxe foncière » (J31) : parcours neuf, saisie du module à plat (code → texte), réponses d'un golden lues dans le JSON (sans passer par le module), rejeu par questions.</summary>
internal static class OutilsParcoursTf
{
    /// <summary>Cases du module que le parcours ne demande pas (rapport du verificateur-fiscal, § A) : saisies par la vue experte seulement.</summary>
    internal static readonly string[] CodesNonDemandes =
        ["teom.base", "teom.part-incitative", "teom.cinq-annees", "situation.maintien-origine", "situation.maintien-annee"];

    internal static (ModuleTaxeFonciere Module, ParcoursTaxeFonciere Parcours) Nouveau()
    {
        var module = OutilsTaxeFonciere.Nouveau();
        return (module, new ParcoursTaxeFonciere(module));
    }

    /// <summary>Texte de chaque champ, case et liste du module (« oui » pour une case cochée), par clé, dans l'ordre de la vue experte.</summary>
    internal static Dictionary<string, string> Textes(ModuleTaxeFonciere m)
    {
        var textes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var c in m.Champs)
        {
            textes[c.Cle] = c.Texte;
        }

        textes[m.Teom.CinqPremieresAnnees.Cle] = m.Teom.CinqPremieresAnnees.Coche ? "oui" : string.Empty;
        foreach (var c in m.Situation.Cases)
        {
            textes[c.Cle] = c.Coche ? "oui" : string.Empty;
        }

        foreach (var l in m.Situation.Listes)
        {
            textes[l.Cle] = l.Valeur;
        }

        return textes;
    }

    private static string? Optionnel(JsonElement e, string nom) => e.TryGetProperty(nom, out var v) && v.ValueKind == JsonValueKind.Number ? OutilsTaxeFonciere.Texte(v) : null;

    private static void Ajouter(Dictionary<string, string> saisie, string code, string? texte)
    {
        if (texte is not null)
        {
            saisie[code] = texte;
        }
    }

    /// <summary>Saisie d'un golden (« Entrees ») lue dans le JSON : code de champ du module → texte tel que l'utilisateur le saisirait (fr-FR), indépendante du module et du parcours.</summary>
    internal static Dictionary<string, string> SaisieDuGolden(JsonElement entrees)
    {
        var saisie = new Dictionary<string, string>(StringComparer.Ordinal) { ["revenu-net"] = OutilsTaxeFonciere.Texte(entrees.GetProperty("RevenuNet1388")) };
        foreach (var c in entrees.GetProperty("Collectivites").EnumerateArray())
        {
            var prefixe = c.GetProperty("Collectivite").GetString() switch
            {
                "Commune" => "commune",
                "EpciFiscalitePropre" => "epci",
                "Syndicat" => "syndicat",
                "Tse" => "tse",
                "Gemapi" => "gemapi",
                "TaxeAdditionnelleIleDeFrance" => "taxe-idf",
                var autre => throw new InvalidOperationException(autre),
            };
            Ajouter(saisie, prefixe + ".base", Optionnel(c, "Base"));
            Ajouter(saisie, prefixe + ".taux", Optionnel(c, "TauxPourcent"));
            Ajouter(saisie, prefixe + ".cotisation", Optionnel(c, "CotisationAvis"));
        }

        if (entrees.TryGetProperty("Teom", out var t))
        {
            Ajouter(saisie, "teom.taux", Optionnel(t, "TauxPourcent"));
            Ajouter(saisie, "teom.base", Optionnel(t, "BaseAvis"));
            Ajouter(saisie, "teom.part-incitative", Optionnel(t, "PartIncitative"));
            Ajouter(saisie, "teom.cotisation", Optionnel(t, "CotisationAvis"));
            if (t.TryGetProperty("CinqPremieresAnnees", out var c5) && c5.GetBoolean())
            {
                saisie["teom.cinq-annees"] = "oui";
            }
        }

        if (entrees.TryGetProperty("FraisAvis", out var f))
        {
            Ajouter(saisie, "frais.tfpb-gemapi", Optionnel(f, "TfpbEtGemapi"));
            Ajouter(saisie, "frais.syndicats-taxe-idf", Optionnel(f, "SyndicatsEtTaxeIdf"));
            Ajouter(saisie, "frais.tse", Optionnel(f, "Tse"));
            Ajouter(saisie, "frais.teom", Optionnel(f, "Teom"));
        }

        Ajouter(saisie, "total", Optionnel(entrees, "TotalAvis"));
        Ajouter(saisie, "a-payer", Optionnel(entrees, "MontantAPayerAvis"));
        if (entrees.TryGetProperty("Situation", out var s))
        {
            if (s.TryGetProperty("DateNaissance", out var n))
            {
                saisie["situation.date-naissance"] = DateOnly.ParseExact(n.GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            }

            if (s.TryGetProperty("TitulaireAspaOuAsi", out var a) && a.GetBoolean())
            {
                saisie["situation.aspa-asi"] = "oui";
            }

            if (s.TryGetProperty("TitulaireAah", out var h) && h.GetBoolean())
            {
                saisie["situation.aah"] = "oui";
            }

            var occupation = s.GetProperty("Occupation").GetString()!;
            if (occupation != "NonRenseignee")
            {
                saisie["situation.occupation"] = char.ToLowerInvariant(occupation[0]) + occupation[1..];
            }

            if (s.TryGetProperty("Maintien", out var mt))
            {
                saisie["situation.maintien-origine"] = mt.GetProperty("Origine").GetString()!.ToLowerInvariant();
                saisie["situation.maintien-annee"] = mt.GetProperty("DerniereAnneeExoneration").GetInt32().ToString(CultureInfo.InvariantCulture);
            }

            Ajouter(saisie, "situation.quote-part", Optionnel(s, "QuotePartPourcent"));
            Ajouter(saisie, "situation.rfr", Optionnel(s, "Rfr"));
            Ajouter(saisie, "situation.parts", Optionnel(s, "Parts"));
        }

        return saisie;
    }

    /// <summary>Saisie du golden par la vue experte (module champ par champ), comme les tests de J26 et J27 : référence du rejeu.</summary>
    internal static ModuleTaxeFonciere SaisirExpert(JsonElement entrees)
    {
        var m = OutilsTaxeFonciere.Saisir(entrees);
        if (entrees.TryGetProperty("Situation", out _))
        {
            var saisie = SaisieDuGolden(entrees);
            if (saisie.TryGetValue("situation.date-naissance", out var d))
            {
                m.Situation.DateNaissance.Texte = d;
            }

            m.Situation.AspaOuAsi.Coche = saisie.ContainsKey("situation.aspa-asi");
            m.Situation.Aah.Coche = saisie.ContainsKey("situation.aah");
            if (saisie.TryGetValue("situation.occupation", out var o))
            {
                m.Situation.Occupation.Valeur = o;
            }

            if (saisie.TryGetValue("situation.maintien-origine", out var mo))
            {
                m.Situation.MaintienOrigine.Valeur = mo;
                m.Situation.MaintienAnnee.Texte = saisie["situation.maintien-annee"];
            }

            m.Situation.QuotePart.Texte = saisie.GetValueOrDefault("situation.quote-part", string.Empty);
            m.Situation.Rfr.Texte = saisie.GetValueOrDefault("situation.rfr", string.Empty);
            m.Situation.Parts.Texte = saisie.GetValueOrDefault("situation.parts", string.Empty);
        }

        return m;
    }

    /// <summary>Pose sur le module, par la vue experte et non par une question, les cases que le parcours ne demande pas.</summary>
    internal static void PoserParLaVueExperte(ModuleTaxeFonciere m, IReadOnlyDictionary<string, string> saisie)
    {
        if (saisie.TryGetValue("teom.base", out var b) && b.Length > 0)
        {
            m.Teom.BaseAvis.Texte = b;
        }

        if (saisie.TryGetValue("teom.part-incitative", out var p) && p.Length > 0)
        {
            m.Teom.PartIncitative.Texte = p;
        }

        m.Teom.CinqPremieresAnnees.Coche = saisie.TryGetValue("teom.cinq-annees", out var c) && c.Length > 0;
        if (saisie.TryGetValue("situation.maintien-origine", out var mo) && mo.Length > 0)
        {
            m.Situation.MaintienOrigine.Valeur = mo;
            m.Situation.MaintienAnnee.Texte = saisie["situation.maintien-annee"];
        }
    }

    /// <summary>Applique la saisie par l'API du parcours : portes à « oui » si l'une de leurs cases est saisie, cases cochées, puis textes, dans l'ordre des questions ; les cases non demandées sont ignorées.</summary>
    internal static void Repondre(ParcoursTaxeFonciere parcours, IReadOnlyDictionary<string, string> saisie)
    {
        foreach (var q in parcours.Questions)
        {
            if (q.Type == TypeQuestion.OuiNon && q.EstPorte)
            {
                if (q.Codes.Any(saisie.ContainsKey))
                {
                    q.Reponse = "oui";
                }
            }
            else if (q.Codes.Count == 1 && saisie.TryGetValue(q.Codes[0], out var valeur))
            {
                q.Reponse = valeur;
            }
        }
    }

    /// <summary>Foyer A2-75 du rapport du verificateur-fiscal (plus de 75 ans, art. 1391) : saisie de A2 sans total lu ni montant à payer lu, situation par les questions S1 à S7b.</summary>
    internal static (ModuleTaxeFonciere Module, ParcoursTaxeFonciere Parcours) FoyerA275()
    {
        using var doc = OutilsTaxeFonciere.Golden("tf-A2");
        var (m, p) = Nouveau();
        Repondre(p, SaisieDuGolden(doc.RootElement.GetProperty("Entrees")));
        PoserParLaVueExperte(m, SaisieDuGolden(doc.RootElement.GetProperty("Entrees")));
        p["T11e"].Reponse = string.Empty;
        p["T11f"].Reponse = string.Empty;
        p["S1"].Reponse = "10/05/1949";
        p["S2"].Reponse = "non";
        p["S3"].Reponse = "non";
        p["S4"].Reponse = "habitationPrincipale";
        p["S7a"].Reponse = "11000";
        p["S7b"].Reponse = "1";
        return (m, p);
    }
}
