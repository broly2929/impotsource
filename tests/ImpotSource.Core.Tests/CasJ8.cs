using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Rejeu d'un golden <c>simulateur-j8-*.json</c> (foyer fictif saisi en cases) par le moteur : commun aux tests de capture des divergences D1 à D7
/// (<c>DivergenceJ8D1Tests</c> à <c>DivergenceJ8D7Tests</c>).
/// </summary>
internal static class CasJ8
{
    internal static readonly ParametresFoyer Parametres = FabriqueParametres.Foyer(2025);

    internal sealed record Cas(JsonElement Saisie, JsonElement Resultat, Foyer Foyer, ResultatImpotFoyer R, ResultatPrelevementSource Pas)
    {
        /// <summary>Valeur du champ du simulateur ; 0 si le champ est absent de la page (nul pour le simulateur).</summary>
        public decimal Champ(string nom) => Resultat.TryGetProperty(nom, out var v) ? v.GetDecimal() : 0m;
    }

    internal static Cas Rejouer(string cas)
    {
        var fichier = Path.Combine(AppContext.BaseDirectory, "Golden", "2025", "simulateur-j8-" + cas + ".json");
        var racine = JsonDocument.Parse(File.ReadAllText(fichier)).RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        var saisie = racine.GetProperty("Saisie");
        var foyer = SaisieCases.Construire(saisie);
        var r = ImpotFoyer.Calculer(foyer, Parametres);
        return new Cas(saisie, racine.GetProperty("Resultat"), foyer, r, r.PrelevementSource!);
    }
}
