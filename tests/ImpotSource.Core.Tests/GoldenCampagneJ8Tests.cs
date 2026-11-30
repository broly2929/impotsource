using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Campagne différentielle J8 contre le simulateur officiel impots.gouv.fr (<c>simulateur-j8-*.json</c>, écrits par <c>tools/simulateur/simulateur.py</c>
/// à partir des jeux de foyers de <c>tools/simulateur/foyers/</c> ; docs/fiscal/campagne-j8.md). Chaque golden porte la saisie en cases de la
/// déclaration et TOUS les champs nommés de la page de résultat du simulateur : chaque champ est soit comparé au moteur sans tolérance (euro, décimale
/// des taux), soit attendu nul (revenus hors v1), soit écarté avec une justification écrite ci-dessous. Un champ inconnu fait échouer le test.
/// </summary>
public class GoldenCampagneJ8Tests
{
    private const string Motif = "simulateur-j8-*.json";
    private const string Prefixe = "simulateur-j8-";
    private const string MotifJ9 = "simulateur-j9-*.json";
    private const string PrefixeJ9 = "simulateur-j9-";

    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    private static readonly string[] MotifsExistants =
    {
        "bareme-*.json", "qf-*.json", "parts-*.json", "decote-*.json", "per-*.json", "arrondi-*.json", "simulateur-qf-*.json", "simulateur-foyer-*.json",
        "simulateur-verdicts-*.json", "simulateur-j5-*.json", "simulateur-j6-*.json", "simulateur-j7-*.json",
    };

    /// <summary>Motifs des golden J8 et J9 : chacun ne doit attraper aucun fichier de l'autre ni des motifs existants.</summary>
    private static readonly string[] MotifsExistantsEtJ9 = MotifsExistants.Append(MotifJ9).ToArray();

    /// <summary>Champs écartés de la comparaison : information que le moteur ne produit pas (justification de chacun).</summary>
    internal static readonly Dictionary<string, string> NonCompares = new(StringComparer.Ordinal)
    {
        ["TXMARJ"] = "taux marginal d'imposition : information du simulateur, non calculée par le moteur",
        ["PERPPLAFTV"] = "plafond d'épargne retraite des revenus 2026 du déclarant 1 : non modélisé (le moteur reçoit le plafond saisi, 6PS)",
        ["PERPPLAFTC"] = "plafond d'épargne retraite des revenus 2026 du déclarant 2 : non modélisé",
        ["PERPPLAFTP"] = "plafond d'épargne retraite des revenus 2026 des personnes à charge : non modélisé",
        ["TESTBLOC"] = "indicateur technique d'affichage du bloc de régularisation, sans valeur fiscale",
        ["NUMBADEC1"] = "composante de B (revenus nets PAS du déclarant 1) : non exposée par le moteur ; la somme B (NUMBA) est comparée",
        ["NUMBADEC2"] = "composante de B du déclarant 2 : non exposée ; la somme B (NUMBA) est comparée",
        ["PASTSNTV"] = "salaires nets du déclarant 1 (composante de B) : non exposés ; B est comparé",
        ["PASTSNTC"] = "salaires nets du déclarant 2 (composante de B) : non exposés ; B est comparé",
        ["PASPRNV"] = "pensions nettes du déclarant 1 (composante de B) : non exposées ; B est comparé",
        ["PASPRNC"] = "pensions nettes du déclarant 2 (composante de B) : non exposées ; B est comparé",
    };

    /// <summary>Champs relatifs aux revenus hors v1 (BIC, BNC, BA, revenus des personnes à charge, crédit d'impôt étranger, acompte de CDHR…) : attendus nuls.</summary>
    internal static readonly HashSet<string> Nuls = new(StringComparer.Ordinal)
    {
        "IRETS2", "AGASSUR", "BATAUXF", "BICPROTAUX", "BICNPROTAUX", "BICTAUXF", "BNCPROTAUX", "BNCNPROTAUX", "BNCTAUXF", "CIPAS", "GERANT", "INDBICTAUX",
        "INDBNCTAUX", "LOCNPROTAUX", "NUMBAPAC", "PASPRNAOM", "PASPRNBOM", "PASPRNPAC", "PASPRNP", "PASTSN1AG", "PASTSN1BG", "PASTSN1PAC", "PASTSNTP",
        "RASASSO1", "RASASSO2", "RASASSOP", "RASAUSA1", "RASAUSA2", "RASGASSUP", "RVTOTAUXF", "SALAGGE1", "SALAGGE2", "SALAGGEP", "TSPETAUXF",
        "TSTAUXRASP", "TSTAUXRPSV", "TSTAUXRPSC", "TSTAUXRPSP",
    };

    /// <summary>
    /// Champs comparés qui peuvent être ABSENTS de la page alors que le moteur donne une valeur non nulle : le simulateur n'affiche alors pas la ligne et le
    /// montant figure sous un autre champ de la même page (la règle d'affichage exacte n'est pas établie par la campagne). Plutôt que d'écarter le champ, le
    /// moteur est comparé à l'équivalent lu sur la même page (valeur attendue ci-dessous) ; tout autre champ comparé absent est attendu nul.
    /// </summary>
    internal static readonly Dictionary<string, (string Justification, Func<Contexte, JsonElement, decimal> Equivalent)> AbsentsEquivalents = new(StringComparer.Ordinal)
    {
        ["NAPTIR"] = (
            "impôt net positif avant seuil : ligne non affichée quand elle est identique à l'impôt net IINETIR, qui porte alors le montant ; ramené à 0 si l'impôt net est négatif, comme le moteur qui compare Math.Max(0, ImpotNet)",
            (c, r) => Math.Max(0m, Page(r, "IINETIR"))),
        ["NAPTIRNET"] = (
            "net à payer d'impôt après imputation du prélèvement à la source (RASSALIR) et des acomptes (RASACOIR) : ligne non affichée quand il est identique à IINETIR, nul quand l'impôt est imputé en totalité ou inférieur au seuil de 61 € (V73b, D7)",
            (c, r) =>
            {
                var net = Math.Max(0m, Page(r, "IINETIR") + Page(r, "RASSALIR") + Page(r, "RASACOIR"));
                return net >= c.P.ReductionsCredits.SeuilRecouvrement.Valeur ? net : 0m;
            }),
        ["NAPCRP"] = (
            "prélèvements sociaux : NAPCRP et PSNET sont deux affichages du même total ; si l'un est absent, le montant est porté par l'autre",
            (c, r) => Page(r, "PSNET")),
        ["PSNET"] = (
            "prélèvements sociaux : NAPCRP et PSNET sont deux affichages du même total ; si l'un est absent, le montant est porté par l'autre",
            (c, r) => Page(r, "NAPCRP")),
        ["PRELPS"] = (
            "prélèvements sociaux restants : ligne non affichée hors régularisation ; équivaut au total des prélèvements sociaux s'il atteint 61 € (D6), nul sinon, diminué des acomptes imputés (RASACOPS)",
            (c, r) => RestantPs(c, r)),
        ["PREVSOCNET"] = (
            "prélèvements sociaux restants : même montant que PRELPS (même justification)",
            (c, r) => RestantPs(c, r)),
    };

    internal static decimal Page(JsonElement resultat, string champ) => resultat.TryGetProperty(champ, out var v) ? v.GetDecimal() : 0m;

    private static decimal RestantPs(Contexte c, JsonElement r)
    {
        var total = Math.Max(Page(r, "NAPCRP"), Page(r, "PSNET"));
        return (total >= c.P.ReductionsCredits.SeuilRecouvrement.Valeur ? total : 0m) + Page(r, "RASACOPS");
    }

    internal sealed record Contexte(JsonElement Saisie, Foyer Foyer, ResultatImpotFoyer R, ResultatPrelevementSource Pas, ParametresFoyer P);

    private static decimal Cle(JsonElement saisie, string cle) => SaisieCases.Cle(saisie, cle);

    // Arrondi à l'euro le plus proche, 0,50 compté pour 1 (CGI art. 1657, 1), comme le moteur.
    private static decimal Arrondi(decimal x) => Math.Round(x, 0, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Champs comparés : nom du champ du simulateur → valeur du moteur (sans tolérance) ; null = déduction PER répartie par déclarant non fournie
    /// par le moteur en cas de mutualisation (6QR), comparée en somme à part. Un champ absent de la page est nul pour le simulateur :
    /// le moteur doit alors donner 0, sauf exception justifiée dans <see cref="AbsentsEquivalents"/>.
    /// </summary>
    internal static readonly Dictionary<string, Func<Contexte, decimal?>> Compares = new(StringComparer.Ordinal)
    {
        // Foyer, revenu, charges.
        ["NBPT"] = c => c.R.Impot.QuotientFamilial.NombreParts,
        ["NBPOTE"] = c => c.Foyer.Situation.EnfantsExclusifs + c.Foyer.Situation.EnfantsResidenceAlternee,
        ["REVKIRE"] = c => c.R.RfrRetenu,
        ["RRBG"] = c => c.R.RevenuImposable.RevenuBrutGlobal,
        // Charges déductibles hors CSG déductible, affichée à part (RDCSG) : cas A05.
        ["CHTOT"] = c => c.R.RevenuImposable.TotalCharges - (Cle(c.Saisie, "6DE") + c.R.RevenuImposable.CsgDeductibleCalculee),
        ["RDCSG"] = c => Cle(c.Saisie, "6DE") + c.R.RevenuImposable.CsgDeductibleCalculee,
        ["RPALE"] = c => PensionsAlimentaires.Calculer(c.Foyer.Charges?.PensionsEnfantsMajeurs ?? Array.Empty<PensionEnfantMajeur>(), 0m, c.P.RevenuImposable).Total,
        ["RPALP"] = c => c.Foyer.Charges?.AutresPensionsAlimentaires ?? 0m,
        ["APERPV"] = c => Per(c).DeductionDeclarant1,
        ["APERPC"] = c => Per(c).DeductionDeclarant2,
        ["ABSRE"] = c => c.R.RevenuImposable.AbattementSpecial,
        ["RNICOL"] = c => c.R.RevenuImposable.RevenuImposable,

        // Impôt au barème.
        ["IDRS2"] = c => Bareme.ArrondirImpot(
            c.R.Impot.QuotientFamilial.ImpotAvantArrondi + c.R.Impot.QuotientFamilial.ReductionComplementaire, c.P.Impot.QuotientFamilial.Bareme.Arrondi).Montant,
        ["RECOMP"] = c => c.R.Impot.QuotientFamilial.ReductionComplementaire,
        ["IDEC"] = c => c.R.Impot.ImpotAvantDecote - c.R.Impot.ImpotApresDecote,

        // Réductions et crédits.
        ["ITRED"] = c => c.R.Reductions,
        // Dons : montants imputés (limités à l'impôt), la part à 75 % d'abord.
        ["RREPA"] = c => Math.Min(Arrondi(c.R.ReductionsCredits.Dons.Base75 * c.P.ReductionsCredits.DonsTauxAidePersonnes.Valeur), c.R.ReductionsCredits.ReductionDonsImputee),
        ["RDONS"] = c => c.R.ReductionsCredits.ReductionDonsImputee
            - Math.Min(Arrondi(c.R.ReductionsCredits.Dons.Base75 * c.P.ReductionsCredits.DonsTauxAidePersonnes.Valeur), c.R.ReductionsCredits.ReductionDonsImputee),
        ["AVFISCOPTER"] = c => c.R.ExcedentPlafonnement,
        ["AVRICIIR"] = c => c.R.Avance8Ea,
        ["RRETU"] = c => c.R.ReductionsCredits.Scolarite.Reduction,
        ["CIGARD"] = c => c.R.CreditGarde,
        ["CISYND"] = c => c.R.CreditCotisationsSyndicales,
        ["CIADCRE"] = c => c.R.CreditSalarieDomicile,

        // PFU, contributions, impôt.
        ["IPROP"] = c => c.R.Pfu.Montant,
        ["IAVIM"] = c => c.R.ImpotAvantCredits,
        ["IINETIR"] = c => Math.Max(0m, c.R.ImpotNet),
        ["IRESTIR"] = c => Math.Min(0m, c.R.ImpotNet),
        // NAPTIR : impôt net positif avant le seuil de mise en recouvrement de 61 € (V73b : 46 affiché, non recouvré ; D7).
        ["NAPTIR"] = c => Math.Max(0m, c.R.ImpotNet),
        ["HAUTREVNET"] = c => c.R.Cehr.Contribution,
        ["RFRCDHR"] = c => c.R.RevenuCdhr,
        // Montants intermédiaires de la CDHR : le simulateur les affiche aussi quand R ne dépasse pas le seuil ; le moteur expose B et 20 % × R hors champ
        // (sans effet sur la contribution) ; décote et A sont nuls hors champ pour le simulateur comme pour le moteur.
        ["IMPCDHR"] = c => c.R.Cdhr.MontantB,
        ["COTTAUX"] = c => CotTaux(c),
        ["DECCDH"] = c => c.R.Cdhr.Applicable ? c.R.Cdhr.ImpotMinimum - c.R.Cdhr.MontantA : 0m,
        ["COTCDH"] = c => c.R.Cdhr.Applicable ? c.R.Cdhr.MontantA : 0m,
        ["CDHRNET"] = c => c.R.Cdhr.Contribution,
        ["CDHRACI"] = c => c.R.Cdhr.Contribution,

        // Prélèvements sociaux.
        ["BCSG"] = c => c.R.PrelevementsSociaux.BaseCsgCrds1110,
        ["CSGC"] = c => c.R.PrelevementsSociaux.MontantCsgCrds1110,
        ["BCSGTD"] = c => c.R.PrelevementsSociaux.BaseCsgCrds970,
        ["CSGCTD"] = c => c.R.PrelevementsSociaux.MontantCsgCrds970,
        ["BPSOL"] = c => c.R.PrelevementsSociaux.BaseSolidarite,
        ["MPSOL"] = c => c.R.PrelevementsSociaux.MontantSolidarite,
        ["NAPCRP"] = c => c.R.PrelevementsSociaux.Total,
        ["PSNET"] = c => c.R.PrelevementsSociaux.Total,
        ["PRELPS"] = c => c.Pas.Regularisation.PrelevementsSociauxRestants,
        ["PREVSOCNET"] = c => c.Pas.Regularisation.PrelevementsSociauxRestants,

        // Régularisation du prélèvement à la source.
        ["RASSALIR"] = c => -c.Pas.Regularisation.PasPreleve,
        ["RASACOIR"] = c => -c.Pas.Regularisation.AcomptesVerses,
        ["RASACOPS"] = c => -c.Pas.Regularisation.AcomptesPsVerses,
        ["NAPTIRNET"] = c => c.Pas.Regularisation.MontantAPayer,
        ["IINET"] = c => c.Pas.Regularisation.MontantRestantAPayerTotal,
        ["IREST"] = c => c.Pas.Regularisation.MontantRembourse,

        // Taux de prélèvement et acomptes.
        ["RASTXFOYER"] = c => c.Pas.TauxFoyer.Taux,
        ["RASTXDEC1"] = c => c.Pas.Individualises?.TauxDeclarant1 ?? 0m,
        ["RASTXDEC2"] = c => c.Pas.Individualises?.TauxDeclarant2 ?? 0m,
        ["BOOL_0AM"] = c => c.Pas.Individualises is null ? 0m : 1m,
        ["IRTOTAL"] = c => c.Pas.TauxFoyer.ImpotA,
        // B hors revenus fonciers (salaires et pensions nets) : la part foncière de B est l'assiette des acomptes (RFTAUXF).
        ["NUMBA"] = c => c.Pas.TauxFoyer.RevenusPasB - c.Pas.Acomptes.Assiette,
        ["TSRASF"] = c => c.Pas.TauxFoyer.RevenusPasB - c.Pas.Acomptes.Assiette,
        ["REVTOT"] = c => c.Pas.TauxFoyer.RevenusTotauxC,
        ["PASNUMF"] = c => c.Pas.TauxFoyer.NumerateurE,
        ["PASDENF"] = c => c.Pas.TauxFoyer.DenominateurF,
        ["TSTAUXRASV"] = c => c.Foyer.Declarant1.Salaires + c.Foyer.Declarant1.Pensions,
        ["TSTAUXRASC"] = c => (c.Foyer.Declarant2?.Salaires ?? 0m) + (c.Foyer.Declarant2?.Pensions ?? 0m),
        ["TSTAUXRAS"] = c => c.Foyer.Declarant1.Salaires + c.Foyer.Declarant1.Pensions + (c.Foyer.Declarant2?.Salaires ?? 0m) + (c.Foyer.Declarant2?.Pensions ?? 0m),
        ["REVACOMP"] = c => c.Pas.Acomptes.Assiette,
        ["RFTAUXF"] = c => c.Pas.Acomptes.Assiette,
        ["RASRFM"] = c => c.Pas.Acomptes.MontantMensuelDu,
        ["RASTOTF"] = c => c.Pas.Acomptes.MontantMensuelDu,
        ["RASTOTFM"] = c => c.Pas.Acomptes.MontantMensuelDu,
    };

    /// <summary>
    /// COTTAUX : taux minimal × R. Dans le champ de la CDHR, valeur du moteur. Hors champ (R ≤ seuil), le simulateur affiche 20 % × R TRONQUÉ à l'euro
    /// (golden : 5 465,4 affiché 5 465 ; 31 085,6 affiché 31 085), alors que le moteur arrondit dans le champ : valeur d'affichage tronquée hors champ,
    /// sans effet sur l'impôt (A et la contribution sont nuls hors champ). Le moteur expose 20 % × R non arrondi (<c>ResultatCdhr.ImpotMinimum</c>) ;
    /// le test en compare la partie entière : aucune règle de troncature n'est ajoutée au moteur.
    /// </summary>
    private static decimal CotTaux(Contexte c) => c.R.Cdhr.Applicable ? c.R.Cdhr.ImpotMinimum : Math.Floor(c.R.Cdhr.ImpotMinimum);

    private static ResultatEpargneRetraite Per(Contexte c)
    {
        var charges = c.Foyer.Charges;
        return EpargneRetraite.Calculer(charges?.PerDeclarant1 ?? new VersementsPer(0m, 0m), charges?.PerDeclarant2 ?? new VersementsPer(0m, 0m), charges?.Mutualisation ?? false);
    }

    private static IEnumerable<string> Fichiers(string motif)
        => Directory.GetFiles(Dossier, motif).Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal);

    public static IEnumerable<object[]> FichiersJ8() => Fichiers(Motif).Select(f => new object[] { f });

    public static IEnumerable<object[]> FichiersJ9() => Fichiers(MotifJ9).Select(f => new object[] { f });

    private static JsonDocument Lire(string fichier) => JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));

    /// <summary>Racine du dépôt (dossier contenant ImpotSource.sln), pour relire les jeux de foyers de tools/simulateur/foyers.</summary>
    private static string Racine()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "ImpotSource.sln")))
        {
            d = d.Parent;
        }

        return d?.FullName ?? throw new InvalidOperationException("Racine du dépôt introuvable depuis " + AppContext.BaseDirectory);
    }

    private static readonly string[] JeuxDeFoyers = { "types.json", "bornes.json", "aleatoires.json", "verifications.json", "divergences.json" };

    internal static Foyer Construire(JsonElement s) => SaisieCases.Construire(s);

    [Fact]
    public void Campagne_d_au_moins_80_foyers_repartis_30_types_30_bornes_20_aleatoires()
    {
        var categories = Fichiers(Motif).Select(f =>
        {
            using var d = Lire(f);
            return d.RootElement.GetProperty("Categorie").GetString()!;
        }).ToList();
        Assert.True(categories.Count(c => c == "type") >= 30, "foyers types : " + categories.Count(c => c == "type"));
        Assert.True(categories.Count(c => c == "borne") >= 30, "foyers aux bornes : " + categories.Count(c => c == "borne"));
        Assert.Equal(20, categories.Count(c => c == "aleatoire"));
        Assert.True(categories.Count(c => c is "type" or "borne" or "aleatoire") >= 80);
        Assert.Equal(123, categories.Count);
        Assert.All(categories, c => Assert.Contains(c, new[] { "type", "borne", "aleatoire", "verification", "divergence" }));
    }

    [Fact]
    public void Chaque_golden_reprend_exactement_un_foyer_du_jeu_ecrit_avant_l_interrogation()
    {
        var jeu = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var nom in JeuxDeFoyers)
        {
            using var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Racine(), "tools", "simulateur", "foyers", nom)));
            foreach (var f in d.RootElement.GetProperty("Foyers").EnumerateArray())
            {
                Assert.True(f.GetProperty("FoyerFictif").GetBoolean());
                jeu.Add(f.GetProperty("Cas").GetString()!, f.GetProperty("Saisie").GetRawText());
            }
        }

        var golden = Fichiers(Motif).ToList();
        Assert.Equal(jeu.Count, golden.Count);
        foreach (var f in golden)
        {
            using var d = Lire(f);
            var cas = d.RootElement.GetProperty("Cas").GetString()!;
            Assert.Equal(Prefixe + cas + ".json", f);
            Assert.True(jeu.ContainsKey(cas), "golden sans foyer dans le jeu : " + cas);
            Assert.Equal(Normaliser(jeu[cas]), Normaliser(d.RootElement.GetProperty("Saisie").GetRawText()));
        }
    }

    private static string Normaliser(string json) => JsonSerializer.Serialize(JsonDocument.Parse(json).RootElement);

    [Fact]
    public void Chaque_golden_J9_reprend_exactement_un_foyer_du_jeu_optimiseur_ecrit_avant_l_interrogation()
    {
        var jeu = new Dictionary<string, string>(StringComparer.Ordinal);
        using (var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Racine(), "tools", "simulateur", "foyers", "optimiseur.json"))))
        {
            foreach (var f in d.RootElement.GetProperty("Foyers").EnumerateArray())
            {
                Assert.True(f.GetProperty("FoyerFictif").GetBoolean());
                jeu.Add(f.GetProperty("Cas").GetString()!, f.GetProperty("Saisie").GetRawText());
            }
        }

        var golden = Fichiers(MotifJ9).ToList();
        Assert.Equal(21, golden.Count);
        Assert.Equal(jeu.Count, golden.Count);
        foreach (var f in golden)
        {
            using var d = Lire(f);
            var cas = d.RootElement.GetProperty("Cas").GetString()!;
            Assert.Equal(PrefixeJ9 + cas + ".json", f);
            Assert.True(jeu.ContainsKey(cas), "golden sans foyer dans le jeu : " + cas);
            Assert.Equal(Normaliser(jeu[cas]), Normaliser(d.RootElement.GetProperty("Saisie").GetRawText()));
            Assert.Equal("J9", d.RootElement.GetProperty("Campagne").GetString());
        }
    }

    [Fact]
    public void Les_motifs_des_autres_golden_n_attrapent_pas_les_golden_J8_et_reciproquement()
    {
        foreach (var motif in MotifsExistantsEtJ9)
        {
            Assert.NotEmpty(Fichiers(motif));
            Assert.DoesNotContain(Fichiers(motif), f => f.StartsWith(Prefixe, StringComparison.Ordinal));
        }

        foreach (var motif in MotifsExistants)
        {
            Assert.DoesNotContain(Fichiers(motif), f => f.StartsWith(PrefixeJ9, StringComparison.Ordinal));
        }

        Assert.All(Fichiers(Motif), f => Assert.StartsWith(Prefixe, f, StringComparison.Ordinal));
        Assert.All(Fichiers(MotifJ9), f => Assert.StartsWith(PrefixeJ9, f, StringComparison.Ordinal));
        Assert.DoesNotContain(Fichiers(Motif), f => Fichiers(MotifJ9).Contains(f));
    }

    [Fact]
    public void Les_listes_de_champs_sont_disjointes()
    {
        Assert.Empty(Compares.Keys.Intersect(NonCompares.Keys));
        Assert.Empty(Compares.Keys.Intersect(Nuls));
        Assert.Empty(NonCompares.Keys.Intersect(Nuls));
    }

    [Theory]
    [MemberData(nameof(FichiersJ8))]
    [MemberData(nameof(FichiersJ9))]
    public void Foyer_egal_au_simulateur_sur_tous_les_champs(string fichier)
    {
        using var document = Lire(fichier);
        var racine = document.RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2025 / imposition 2026", racine.GetProperty("Millesime").GetString());
        var cas = racine.GetProperty("Cas").GetString()!;
        var source = racine.GetProperty("Source").GetString()!;
        Assert.Contains("simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/", source, StringComparison.Ordinal);
        Assert.Contains("consulté le 2026-11-28", source, StringComparison.Ordinal);
        Assert.Contains("saisie : ", source, StringComparison.Ordinal);
        var campagne = racine.GetProperty("Campagne").GetString()!;
        Assert.Equal(fichier.StartsWith(PrefixeJ9, StringComparison.Ordinal) ? "J9" : "J8", campagne);
        Assert.Contains($"(cas {cas}, campagne {campagne}", source, StringComparison.Ordinal);

        var saisie = racine.GetProperty("Saisie");
        var parametres = FabriqueParametres.Foyer(2025);
        if (racine.TryGetProperty("Refus", out _))
        {
            // Le simulateur refuse la saisie (« Calcul impossible ») : le moteur doit la refuser aussi.
            Assert.ThrowsAny<ArgumentException>(() => ImpotFoyer.Calculer(Construire(saisie), parametres));
            return;
        }

        var foyer = Construire(saisie);
        var r = ImpotFoyer.Calculer(foyer, parametres);
        var contexte = new Contexte(saisie, foyer, r, r.PrelevementSource!, parametres);
        var libelles = racine.GetProperty("Libelles");
        var ecarts = new List<string>();
        foreach (var champ in racine.GetProperty("Resultat").EnumerateObject())
        {
            var attendu = champ.Value.GetDecimal();
            decimal obtenu;
            if (Compares.TryGetValue(champ.Name, out var calcul))
            {
                if (calcul(contexte) is not { } valeur)
                {
                    continue;
                }

                obtenu = valeur;
            }
            else if (Nuls.Contains(champ.Name))
            {
                obtenu = 0m;
            }
            else if (NonCompares.ContainsKey(champ.Name))
            {
                continue;
            }
            else
            {
                ecarts.Add($"{champ.Name} : champ inconnu du test (valeur {attendu})");
                continue;
            }

            if (attendu != obtenu)
            {
                var libelle = libelles.TryGetProperty(champ.Name, out var l) ? l.GetString() : "";
                ecarts.Add($"{champ.Name} : simulateur {attendu}, moteur {obtenu} ({libelle})");
            }
        }

        // Champs absents de la page = nuls pour le simulateur : tout champ comparé absent est attendu nul pour le moteur, sauf exception justifiée.
        var resultat = racine.GetProperty("Resultat");
        foreach (var (absent, calcul) in Compares)
        {
            if (resultat.TryGetProperty(absent, out _))
            {
                continue;
            }

            var attenduAbsent = AbsentsEquivalents.TryGetValue(absent, out var equivalent) ? equivalent.Equivalent(contexte, resultat) : 0m;
            if (calcul(contexte) is { } v && v != attenduAbsent)
            {
                ecarts.Add($"{absent} : absent de la page du simulateur, attendu {attenduAbsent}, moteur {v}");
            }
        }

        // PER mutualisé (6QR) : le moteur ne répartit pas la déduction entre déclarants ; la somme affichée est comparée.
        if (foyer.Charges?.Mutualisation == true)
        {
            var somme = (resultat.TryGetProperty("APERPV", out var pv) ? pv.GetDecimal() : 0m) + (resultat.TryGetProperty("APERPC", out var pc) ? pc.GetDecimal() : 0m);
            if (somme != r.RevenuImposable.DeductionPer)
            {
                ecarts.Add($"APERPV + APERPC : simulateur {somme}, moteur {r.RevenuImposable.DeductionPer}");
            }
        }

        Assert.True(ecarts.Count == 0, $"{fichier} : {ecarts.Count} écart(s) avec le simulateur :\n" + string.Join("\n", ecarts));
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }
}
