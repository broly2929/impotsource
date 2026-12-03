using System.Text.Json;
using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Conversion d'une saisie en cases de la déclaration (JSON : « 1AJ », « 2DC », « 8EA »…, cf. golden <c>simulateur-j8-*.json</c> et
/// <c>tools/simulateur/foyers/</c>) en <see cref="Foyer"/>. Classe autonome (Core et System.Text.Json seulement), liée par fichier depuis d'autres projets de tests.
/// Une case non prise en charge lève <see cref="InvalidOperationException"/>.
/// </summary>
internal static class SaisieCases
{
    internal static decimal Cle(JsonElement saisie, string cle) => saisie.TryGetProperty(cle, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : 0m;

    /// <summary>Plafond d'épargne retraite : clé absente = case non saisie (null, D51), distincte d'une clé à 0 (saisie à 0).</summary>
    internal static decimal? CleOptionnelle(JsonElement saisie, string cle) => saisie.TryGetProperty(cle, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : null;

    internal static readonly HashSet<string> CasesSaisie = new(StringComparer.Ordinal)
    {
        "Situation", "0DA", "0DB", "0CF", "0CG", "0CH", "0CI", "0BT", "0AL", "0AP", "0AF",
        "1AJ", "1AK", "1AS", "1BJ", "1BK", "1BS",
        "2DC", "2FU", "2TS", "2TR", "2CG", "2BH", "2DF", "2CK", "2CA", "2OP", "3VG", "3SG", "3VH", "4BE", "4BA", "4BB", "4BC", "4BD",
        "6DE", "6EL", "6EM", "6GU", "6NS", "6PS", "6NT", "6PT", "6QR",
        "7UD", "7UQ", "7UF", "7XS", "7XT", "7XU", "7XW", "7XY", "7DB", "7DR", "7DQ", "7DG", "7DL", "7GA", "7GB", "7GC", "7GE", "7GF", "7GG",
        "7EA", "7EB", "7EC", "7ED", "7EF", "7EG", "7AC", "7AE", "8EA", "8HV", "8IV", "8HW", "8IW", "8HX", "8IX",
        // Location meublée non professionnelle (J15, D42) : colonnes 5N* (déclarant 1), 5O* (déclarant 2), 5P* (personnes à charge), déficits 5GA à 5GJ.
        "5NG", "5NH", "5NI", "5NJ", "5NK", "5NL", "5NA", "5NM", "5NY", "5WE", "5EY",
        "5OG", "5OH", "5OI", "5OJ", "5OK", "5OL", "5OA", "5OM", "5OY", "5XE", "5FY",
        "5PG", "5PH", "5PI", "5PJ", "5PK", "5PL", "5PA", "5PM", "5PY", "5YE", "5GY",
        "5GA", "5GB", "5GC", "5GD", "5GE", "5GF", "5GG", "5GH", "5GI", "5GJ",
    };

    private static LocationMeubleePersonne Colonne(JsonElement s, string n, string anneeDeficitCotisations, string sourceEtrangere) => new(
        Cle(s, "5" + n + "G"), Cle(s, "5" + n + "H"), Cle(s, "5" + n + "I"), Cle(s, "5" + n + "J"), Cle(s, "5" + n + "K"), Cle(s, "5" + n + "L"),
        Cle(s, "5" + n + "A"), Cle(s, "5" + n + "M"), Cle(s, "5" + n + "Y"), Cle(s, anneeDeficitCotisations), Cle(s, sourceEtrangere));

    /// <summary>
    /// Âge de l'art. 157 bis déduit de l'année de naissance saisie : plus de 65 ans au 31 décembre 2025 pour une naissance en 1960 ou avant, lecture du
    /// simulateur pour la majoration du salarié à domicile (V74, SAD-age-1960) ; vérifiée pour le 157 bis par les bornes B21 et B22.
    /// </summary>
    private const int AnneeNaissanceMaximalePlusDe65Ans = 1960;

    internal static bool Coche(JsonElement s, string cle) => s.TryGetProperty(cle, out var v) && v.ValueKind == JsonValueKind.True;

    internal static int Entier(JsonElement s, string cle) => (int)Cle(s, cle);

    internal static decimal? Optionnel(JsonElement s, string cle) => s.TryGetProperty(cle, out var v) ? v.GetDecimal() : null;

    public static Foyer Construire(JsonElement s)
    {
        foreach (var p in s.EnumerateObject())
        {
            if (!CasesSaisie.Contains(p.Name))
            {
                throw new InvalidOperationException("case de saisie non prise en charge : " + p.Name);
            }
        }

        var situation = s.GetProperty("Situation").GetString() switch
        {
            "M" or "O" => SituationFamiliale.Marie,
            "C" => SituationFamiliale.Celibataire,
            "D" => SituationFamiliale.Divorce,
            "V" => SituationFamiliale.Veuf,
            var x => throw new InvalidOperationException("situation inconnue : " + x),
        };
        var couple = situation == SituationFamiliale.Marie;
        var foyerSituation = new SituationFoyer(
            situation, Entier(s, "0CF"), Entier(s, "0CH"), Entier(s, "0CG"), Entier(s, "0CI"), Coche(s, "0BT"), Coche(s, "0AL"),
            Coche(s, "0AP") ? ConditionPersonnelle.Invalidite : ConditionPersonnelle.Aucune, Coche(s, "0AF") ? ConditionPersonnelle.Invalidite : ConditionPersonnelle.Aucune);
        int? naissance1 = s.TryGetProperty("0DA", out var da) ? da.GetInt32() : null;
        int? naissance2 = s.TryGetProperty("0DB", out var db) ? db.GetInt32() : null;
        var d1 = new RevenusPersonne(Cle(s, "1AJ"), Optionnel(s, "1AK"), Cle(s, "1AS"), naissance1 <= AnneeNaissanceMaximalePlusDe65Ans);
        var d2 = couple ? new RevenusPersonne(Cle(s, "1BJ"), Optionnel(s, "1BK"), Cle(s, "1BS"), naissance2 <= AnneeNaissanceMaximalePlusDe65Ans) : null;
        if (!couple)
        {
            if (s.TryGetProperty("1BJ", out _) || s.TryGetProperty("1BS", out _) || s.TryGetProperty("1BK", out _))
            {
                throw new InvalidOperationException("revenus du déclarant 2 hors couple");
            }
        }

        var enfantsMajeurs = new[] { "6EL", "6EM" }.Where(k => Cle(s, k) > 0m).Select(k => new PensionEnfantMajeur(Cle(s, k))).ToArray();
        ChargesDeductibles? charges = null;
        if (new[] { "6DE", "6EL", "6EM", "6GU", "6NS", "6PS", "6NT", "6PT", "6QR" }.Any(k => s.TryGetProperty(k, out _)))
        {
            VersementsPer? per1 = s.TryGetProperty("6NS", out _) || s.TryGetProperty("6PS", out _) ? new VersementsPer(Cle(s, "6NS"), CleOptionnelle(s, "6PS")) : null;
            VersementsPer? per2 = s.TryGetProperty("6NT", out _) || s.TryGetProperty("6PT", out _) ? new VersementsPer(Cle(s, "6NT"), CleOptionnelle(s, "6PT")) : null;
            charges = new ChargesDeductibles(Cle(s, "6DE"), enfantsMajeurs, Cle(s, "6GU"), per1, per2, Coche(s, "6QR"));
        }

        var capitaux = new RevenusCapitaux(
            Cle(s, "2DC"), Cle(s, "2FU"), Cle(s, "2TS"), Cle(s, "2TR"), Cle(s, "2CG"), Cle(s, "2BH"), Cle(s, "2DF"), Cle(s, "2CK"), Cle(s, "2CA"), Coche(s, "2OP"));
        var plusValues = new PlusValuesMobilieres(Cle(s, "3VG"), Cle(s, "3SG"), Cle(s, "3VH"));
        var fonciers = new RevenusFonciers(Cle(s, "4BE"), Cle(s, "4BA"), Cle(s, "4BB"), Cle(s, "4BC"), Cle(s, "4BD"));
        var reductions = new ReductionsCreditsFoyer(
            Cle(s, "7UD"), Cle(s, "7UQ"), Cle(s, "7UF"), Cle(s, "7XS"), Cle(s, "7XT"), Cle(s, "7XU"), Cle(s, "7XW"), Cle(s, "7XY"), Cle(s, "7DB"), Cle(s, "7DR"),
            Coche(s, "7DQ"), Coche(s, "7DG"), Entier(s, "7DL"), Cle(s, "7GA"), Cle(s, "7GB"), Cle(s, "7GC"), Cle(s, "7GE"), Cle(s, "7GF"), Cle(s, "7GG"),
            Entier(s, "7EA"), Entier(s, "7EB"), Entier(s, "7EC"), Entier(s, "7ED"), Entier(s, "7EF"), Entier(s, "7EG"), Cle(s, "7AC"), Cle(s, "7AE"), Cle(s, "8EA"),
            naissance1, couple ? naissance2 : null);
        var pas = new PrelevementSourceFoyer(Cle(s, "8HV"), Cle(s, "8IV"), Cle(s, "8HW"), Cle(s, "8IW"), Cle(s, "8HX"), Cle(s, "8IX"));
        var locationMeublee = new LocationMeubleeFoyer(
            Colonne(s, "N", "5WE", "5EY"), Colonne(s, "O", "5XE", "5FY"), Colonne(s, "P", "5YE", "5GY"),
            new DeficitsAnterieursLmnp(
                Cle(s, "5GA"), Cle(s, "5GB"), Cle(s, "5GC"), Cle(s, "5GD"), Cle(s, "5GE"), Cle(s, "5GF"), Cle(s, "5GG"), Cle(s, "5GH"), Cle(s, "5GI"), Cle(s, "5GJ")));
        return new Foyer(
            foyerSituation, d1, d2, charges: charges, capitaux: capitaux, plusValues: plusValues, fonciers: fonciers, reductionsCredits: reductions, prelevementSource: pas,
            locationMeublee: locationMeublee);
    }
}
