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

    /// <summary>
    /// Cases du rattachement d'un enfant majeur (J51, D61), acceptées par <see cref="Construire"/> mais hors de <see cref="CasesSaisie"/> : le catalogue de saisie de
    /// l'application ne les expose pas (aucun écran de rattachement). 0DJ (nombre d'enfants célibataires rattachés), 0DN (nombre de personnes rattachées en case N),
    /// 1AO (pension alimentaire perçue), 0AW (case W, ancien combattant de plus de 74 ans, personne seule, J52) et la colonne « personnes à charge » 1CJ à 1FS (enfants J dans l'ordre, puis l'enfant de la case N et son conjoint).
    /// </summary>
    internal static readonly HashSet<string> CasesRattachement = new(StringComparer.Ordinal)
    {
        "0DJ", "0DN", "1AO", "0AW",
        "1CJ", "1CK", "1CS", "1DJ", "1DK", "1DS", "1EJ", "1EK", "1ES", "1FJ", "1FK", "1FS",
    };

    private static LocationMeubleePersonne Colonne(JsonElement s, string n, string anneeDeficitCotisations, string sourceEtrangere, int millesime) => millesime == 2024
        // Revenus 2024 (2042 C PRO 2025) : 5ND (cas général, 50 %) et 5NW (cas général soumis aux cotisations) remplacent 5NH, 5NI, 5NK et 5NL ; 5NG et 5NJ (71 %) sont inchangées.
        ? new(
            Cle(s, "5" + n + "G"), 0m, Cle(s, "5" + n + "D"), Cle(s, "5" + n + "J"), 0m, Cle(s, "5" + n + "W"),
            Cle(s, "5" + n + "A"), Cle(s, "5" + n + "M"), Cle(s, "5" + n + "Y"), Cle(s, anneeDeficitCotisations), Cle(s, sourceEtrangere))
        : new(
            Cle(s, "5" + n + "G"), Cle(s, "5" + n + "H"), Cle(s, "5" + n + "I"), Cle(s, "5" + n + "J"), Cle(s, "5" + n + "K"), Cle(s, "5" + n + "L"),
            Cle(s, "5" + n + "A"), Cle(s, "5" + n + "M"), Cle(s, "5" + n + "Y"), Cle(s, anneeDeficitCotisations), Cle(s, sourceEtrangere));

    /// <summary>
    /// Âge de l'art. 157 bis déduit de l'année de naissance saisie : plus de 65 ans au 31 décembre de l'année des revenus, soit une naissance en 1960 ou avant pour
    /// 2025 (1959 ou avant pour 2024), lecture du simulateur pour la majoration du salarié à domicile (V74, SAD-age-1960) ; vérifiée pour le 157 bis par les bornes B21 et B22
    /// (revenus 2024 : AB21 et AB22).
    /// </summary>
    private static int AnneeNaissanceMaximalePlusDe65Ans(int millesime) => millesime - 65;

    /// <summary>Millésimes des revenus pris en charge par la saisie en cases : 2025 (par défaut) et 2024 (J52, passe 2b).</summary>
    private static void ControlerMillesime(int millesime)
    {
        if (millesime is not (2024 or 2025))
        {
            throw new ArgumentOutOfRangeException(nameof(millesime), millesime, "Millésime des revenus non pris en charge par la saisie en cases (2024 ou 2025).");
        }
    }

    /// <summary>Cases de location meublée propres à la 2042 C PRO des revenus 2025 (absentes de celle des revenus 2024).</summary>
    private static readonly HashSet<string> CasesLmnpRevenus2025 = new(StringComparer.Ordinal)
    {
        "5NH", "5NI", "5NK", "5NL", "5OH", "5OI", "5OK", "5OL", "5PH", "5PI", "5PK", "5PL",
    };

    /// <summary>Cases de location meublée propres à la 2042 C PRO des revenus 2024 : cas général (5ND, 5OD, 5PD) et cas général soumis aux cotisations (5NW, 5OW, 5PW).</summary>
    private static readonly HashSet<string> CasesLmnpRevenus2024 = new(StringComparer.Ordinal)
    {
        "5ND", "5NW", "5OD", "5OW", "5PD", "5PW",
    };

    internal static bool Coche(JsonElement s, string cle) => s.TryGetProperty(cle, out var v) && v.ValueKind == JsonValueKind.True;

    internal static int Entier(JsonElement s, string cle) => (int)Cle(s, cle);

    internal static decimal? Optionnel(JsonElement s, string cle) => s.TryGetProperty(cle, out var v) ? v.GetDecimal() : null;

    /// <summary>0AP (invalidité) ou 0AW (carte du combattant, plus de 74 ans, art. 195-1 f) ; 0AW n'est prise en charge que pour une personne seule (J52, V221).</summary>
    private static ConditionPersonnelle ConditionDeclarant(JsonElement s, bool couple)
    {
        if (Coche(s, "0AW") && couple)
        {
            throw new InvalidOperationException("0AW n'est prise en charge que pour une personne seule");
        }

        return Coche(s, "0AP") ? ConditionPersonnelle.Invalidite : Coche(s, "0AW") ? ConditionPersonnelle.AncienCombattant : ConditionPersonnelle.Aucune;
    }

    /// <summary>Saisie des revenus 2025 (millésime par défaut), strictement inchangée.</summary>
    public static Foyer Construire(JsonElement s) => Construire(s, 2025);

    /// <summary>
    /// Saisie du millésime des revenus indiqué (2025 ou 2024) : cases de location meublée, âge de 157 bis et de la majoration du salarié à domicile, année de naissance
    /// des enfants rattachés dérivés de l'année des revenus. Une case propre à l'autre millésime est refusée.
    /// </summary>
    public static Foyer Construire(JsonElement s, int millesime)
    {
        ControlerMillesime(millesime);
        foreach (var p in s.EnumerateObject())
        {
            var admise = millesime == 2024
                ? (CasesSaisie.Contains(p.Name) && !CasesLmnpRevenus2025.Contains(p.Name)) || CasesLmnpRevenus2024.Contains(p.Name) || CasesRattachement.Contains(p.Name)
                : CasesSaisie.Contains(p.Name) || CasesRattachement.Contains(p.Name);
            if (!admise)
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
            ConditionDeclarant(s, couple), Coche(s, "0AF") ? ConditionPersonnelle.Invalidite : ConditionPersonnelle.Aucune,
            Entier(s, "0DJ"));
        int? naissance1 = s.TryGetProperty("0DA", out var da) ? da.GetInt32() : null;
        int? naissance2 = s.TryGetProperty("0DB", out var db) ? db.GetInt32() : null;
        // 1AO (pension alimentaire perçue) : champ distinct ; impôt comme les pensions (BOFiP BOI-IR-BASE-20-30-20-20-20200529 § 270), PAS : acompte sur le net (golden J51 R12b, R13).
        var d1 = new RevenusPersonne(Cle(s, "1AJ"), Optionnel(s, "1AK"), Cle(s, "1AS"), naissance1 <= AnneeNaissanceMaximalePlusDe65Ans(millesime), Cle(s, "1AO"));
        var d2 = couple ? new RevenusPersonne(Cle(s, "1BJ"), Optionnel(s, "1BK"), Cle(s, "1BS"), naissance2 <= AnneeNaissanceMaximalePlusDe65Ans(millesime)) : null;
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
            Colonne(s, "N", "5WE", "5EY", millesime), Colonne(s, "O", "5XE", "5FY", millesime), Colonne(s, "P", "5YE", "5GY", millesime),
            new DeficitsAnterieursLmnp(
                Cle(s, "5GA"), Cle(s, "5GB"), Cle(s, "5GC"), Cle(s, "5GD"), Cle(s, "5GE"), Cle(s, "5GF"), Cle(s, "5GG"), Cle(s, "5GH"), Cle(s, "5GI"), Cle(s, "5GJ")));
        return new Foyer(
            foyerSituation, d1, d2, charges: charges, capitaux: capitaux, plusValues: plusValues, fonciers: fonciers, reductionsCredits: reductions, prelevementSource: pas,
            locationMeublee: locationMeublee, enfantsRattaches: Rattaches(s, millesime));
    }

    /// <summary>
    /// Année de naissance des enfants rattachés des golden J51 : la saisie du simulateur n'a pas de champ d'âge en cases J et N ; 2004 est la borne la plus ancienne
    /// des célibataires sans études pour les revenus 2025 (brochure SF p. 82 : nés du 1.1.2004 au 31.12.2006), V211 ; 2003 pour les revenus 2024 (nés du 1.1.2003 au 31.12.2005,
    /// brochure 2025 p. 80).
    /// </summary>
    private static int NaissanceRattache(int millesime) => millesime - 21;

    private static readonly string[] ColonnesPac = { "C", "D", "E", "F" };

    /// <summary>
    /// Enfants rattachés de la saisie : chaque enfant J (0DJ) est un célibataire né en 2004 sans études, revenus dans la colonne « personnes à charge » dans l'ordre
    /// (1CJ, 1DJ…) ; 0DN = n (n ≥ 2) est un enfant marié né en 2004 avec son conjoint né en 2004 (revenus des colonnes suivantes) et n − 2 petits-enfants à charge exclusive.
    /// </summary>
    private static List<EnfantRattache> Rattaches(JsonElement s, int millesime)
    {
        var naissance = NaissanceRattache(millesime);
        var j = Entier(s, "0DJ");
        var n = Entier(s, "0DN");
        if (n == 1 || n < 0)
        {
            throw new InvalidOperationException("0DN doit valoir 0 ou au moins 2 (enfant marié et son conjoint) : " + n);
        }

        var colonne = 0;
        RevenusPersonne Suivante()
        {
            if (colonne >= ColonnesPac.Length)
            {
                throw new InvalidOperationException("plus de quatre personnes rattachées avec revenus");
            }

            var c = ColonnesPac[colonne++];
            return new RevenusPersonne(Cle(s, "1" + c + "J"), Optionnel(s, "1" + c + "K"), Cle(s, "1" + c + "S"));
        }

        var liste = new List<EnfantRattache>();
        for (var i = 0; i < j; i++)
        {
            liste.Add(new EnfantRattache(SituationRattache.CelibataireSansEnfant, naissance, revenus: Suivante()));
        }

        if (n >= 2)
        {
            var enfant = Suivante();
            var conjoint = Suivante();
            liste.Add(new EnfantRattache(
                SituationRattache.MarieOuPacse, naissance, revenus: enfant, conjoint: new PersonneRattachee(naissance, Revenus: conjoint), petitsEnfantsExclusifs: n - 2));
        }

        foreach (var cle in CasesRattachement.Where(c => c[0] == '1' && c[1] != 'A'))
        {
            if (s.TryGetProperty(cle, out _) && ColonnesPac.Select((c, i) => (c, i)).First(x => cle[1].ToString() == x.c).i >= colonne)
            {
                throw new InvalidOperationException("case de la colonne « personnes à charge » sans enfant rattaché : " + cle);
            }
        }

        return liste;
    }
}
