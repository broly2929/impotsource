using System.Globalization;
using System.Text.Json;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Regles;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>Aides de test du module Taxe foncière (J26) : module neuf, saisie simple, lecture des golden fictifs (A1, A2) sans duplication de leurs valeurs. Foyers et communes fictifs.</summary>
internal static class OutilsTaxeFonciere
{
    private static readonly NumberFormatInfo Francais = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = " " };

    internal static ModuleTaxeFonciere Nouveau() => new(FabriqueParametres.TaxeFonciere(2025));

    /// <summary>Commune seule : revenu net 4 000, base 4 000, taux 25 % : cotisation 1 000, frais 30, total 1 030.</summary>
    internal static ModuleTaxeFonciere Simple() => Remplir(Nouveau());

    /// <summary>Saisie simple sur un module existant (voir <see cref="Simple"/>).</summary>
    internal static ModuleTaxeFonciere Remplir(ModuleTaxeFonciere m)
    {
        m.RevenuNet.Texte = "4000";
        m.Commune.Base.Texte = "4000";
        m.Commune.Taux.Texte = "25";
        return m;
    }

    internal static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden");

    internal static JsonDocument Golden(string debutNom)
    {
        var fichier = Directory.GetFiles(Dossier, debutNom + "-*.json").Single();
        return JsonDocument.Parse(File.ReadAllText(fichier));
    }

    /// <summary>Texte fr-FR d'un nombre JSON (virgule décimale), tel que l'utilisateur le saisirait : 28.34 donne « 28,34 ».</summary>
    internal static string Texte(JsonElement nombre) => nombre.GetDecimal().ToString("0.####", Francais);

    private static string? Optionnel(JsonElement e, string nom) => e.TryGetProperty(nom, out var v) && v.ValueKind == JsonValueKind.Number ? Texte(v) : null;

    private static void Poser(ChampTaxeFonciere champ, string? texte)
    {
        if (texte is not null)
        {
            champ.Texte = texte;
        }
    }

    /// <summary>Saisit les « Entrees » d'un golden champ par champ, comme l'utilisateur (textes fr-FR).</summary>
    internal static ModuleTaxeFonciere Saisir(JsonElement entrees)
    {
        var m = Nouveau();
        m.RevenuNet.Texte = Texte(entrees.GetProperty("RevenuNet1388"));
        foreach (var c in entrees.GetProperty("Collectivites").EnumerateArray())
        {
            var ligne = c.GetProperty("Collectivite").GetString() switch
            {
                "Commune" => m.Commune,
                "EpciFiscalitePropre" => m.Epci,
                "Syndicat" => m.Syndicat,
                "Tse" => m.Tse,
                "Gemapi" => m.Gemapi,
                "TaxeAdditionnelleIleDeFrance" => m.TaxeIdf,
                var autre => throw new InvalidOperationException(autre),
            };
            Poser(ligne.Base, Optionnel(c, "Base"));
            Poser(ligne.Taux, Optionnel(c, "TauxPourcent"));
            Poser(ligne.Cotisation, Optionnel(c, "CotisationAvis"));
        }

        if (entrees.TryGetProperty("Teom", out var t))
        {
            Poser(m.Teom.Taux, Optionnel(t, "TauxPourcent"));
            Poser(m.Teom.BaseAvis, Optionnel(t, "BaseAvis"));
            Poser(m.Teom.PartIncitative, Optionnel(t, "PartIncitative"));
            Poser(m.Teom.CotisationAvis, Optionnel(t, "CotisationAvis"));
            if (t.TryGetProperty("CinqPremieresAnnees", out var c5) && c5.GetBoolean())
            {
                m.Teom.CinqPremieresAnnees.Coche = true;
            }
        }

        if (entrees.TryGetProperty("FraisAvis", out var f))
        {
            Poser(m.FraisTfpbEtGemapi, Optionnel(f, "TfpbEtGemapi"));
            Poser(m.FraisSyndicatsEtTaxeIdf, Optionnel(f, "SyndicatsEtTaxeIdf"));
            Poser(m.FraisTse, Optionnel(f, "Tse"));
            Poser(m.FraisTeom, Optionnel(f, "Teom"));
        }

        Poser(m.TotalAvis, Optionnel(entrees, "TotalAvis"));
        Poser(m.MontantAPayerAvis, Optionnel(entrees, "MontantAPayerAvis"));
        return m;
    }
}
