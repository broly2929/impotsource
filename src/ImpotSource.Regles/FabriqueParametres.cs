using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using ImpotSource.Core;

namespace ImpotSource.Regles;

/// <summary>Charge les paramètres fiscaux figés par millésime (ressources incorporées, sans culture implicite).</summary>
public static class FabriqueParametres
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    private static readonly JsonSerializerOptions OptionsStrictes = new() { PropertyNameCaseInsensitive = true, UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow };

    /// <summary>Barème de l'impôt (CGI art. 197 I-1) pour les revenus du millésime donné.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresBareme Bareme(int millesime)
        => Charger(LireRessource(millesime, "bareme", "Aucun barème pour ce millésime."), millesime);

    /// <summary>Quotient familial et plafonnement (CGI art. 194, 195, 197 I-2) pour les revenus du millésime donné, avec le barème.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresQuotientFamilial QuotientFamilial(int millesime)
        => ChargerQuotientFamilial(
            LireRessource(millesime, "quotient-familial", "Aucun paramètre de quotient familial pour ce millésime."), millesime, Bareme(millesime));

    /// <summary>Décote (CGI art. 197 I-4 a) pour les revenus du millésime donné ; arrondi du barème.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresDecote Decote(int millesime)
        => ChargerDecote(LireRessource(millesime, "decote", "Aucun paramètre de décote pour ce millésime."), millesime, Bareme(millesime).Arrondi);

    /// <summary>Contribution exceptionnelle sur les hauts revenus (CGI art. 223 sexies) pour les revenus du millésime donné ; arrondi du barème.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresCehr Cehr(int millesime)
        => ChargerCehr(LireRessource(millesime, "cehr", "Aucun paramètre de CEHR pour ce millésime."), millesime, Bareme(millesime).Arrondi);

    /// <summary>Contribution différentielle sur les hauts revenus (CGI art. 224) pour les revenus du millésime donné ; arrondi du barème.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresCdhr Cdhr(int millesime)
        => ChargerCdhr(LireRessource(millesime, "cdhr", "Aucun paramètre de CDHR pour ce millésime."), millesime, Bareme(millesime).Arrondi);

    /// <summary>Paramètres de l'impôt avant réductions : quotient familial (avec barème) et décote.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresImpot Impot(int millesime) => new(QuotientFamilial(millesime), Decote(millesime));

    /// <summary>
    /// Abattements et déductions du revenu imposable (CGI art. 83 3°, 157 bis, 158 5 a, 156 II 2°, 193) pour les revenus du millésime donné.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresRevenuImposable RevenuImposable(int millesime)
        => ChargerRevenuImposable(
            LireRessource(millesime, "abattements", "Aucun paramètre d'abattements pour ce millésime."),
            LireRessource(millesime, "deductions", "Aucun paramètre de déductions pour ce millésime."), millesime);

    /// <summary>Revenus de capitaux mobiliers (CGI art. 200 A, 158 3 2°) : taux du PFU et abattement des dividendes.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresRcm Rcm(int millesime)
        => ChargerRcm(LireRessource(millesime, "rcm", "Aucun paramètre de RCM pour ce millésime."), millesime);

    /// <summary>Plus-values de cession de valeurs mobilières (CGI art. 200 A 1 A 2°).</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresPlusValues PlusValues(int millesime)
        => ChargerPlusValues(LireRessource(millesime, "plus-values", "Aucun paramètre de plus-values pour ce millésime."), millesime);

    /// <summary>Revenus fonciers (CGI art. 32 1, 156 I 3°).</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresFoncier Foncier(int millesime)
        => ChargerFoncier(LireRessource(millesime, "foncier", "Aucun paramètre de revenus fonciers pour ce millésime."), millesime);

    /// <summary>Prélèvements sociaux sur les revenus du patrimoine et CSG déductible.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresPrelevementsSociaux PrelevementsSociaux(int millesime)
        => ChargerPrelevementsSociaux(LireRessource(millesime, "prelevements-sociaux", "Aucun paramètre de prélèvements sociaux pour ce millésime."), millesime);

    /// <summary>Revenu fiscal de référence (CGI art. 1417 IV 1°).</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresRfr Rfr(int millesime)
        => ChargerRfr(LireRessource(millesime, "rfr", "Aucun paramètre de RFR pour ce millésime."), millesime);

    /// <summary>Paramètres des revenus catégoriels du jalon J5.</summary>
    public static ParametresCategories Categories(int millesime)
        => new(Rcm(millesime), PlusValues(millesime), Foncier(millesime), PrelevementsSociaux(millesime), Rfr(millesime), Lmnp(millesime));

    /// <summary>Location meublée non professionnelle (CGI art. 50-0, 155 IV 2, 156 I 1° ter) : micro-BIC, seuil du loueur professionnel, report des déficits.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresLmnp Lmnp(int millesime)
        => ChargerLmnp(LireRessource(millesime, "lmnp", "Aucun paramètre de location meublée pour ce millésime."), millesime);

    /// <summary>Taxe foncière sur les propriétés bâties 2026 (CGI art. 1641, 1657, 1388) : frais de gestion par catégorie, seuil de mise en recouvrement, abattement (jalon J25, D47).</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresTaxeFonciere TaxeFonciere(int millesime)
        => ChargerTaxeFonciere(LireRessource(millesime, "taxe-fonciere", "Aucun paramètre de taxe foncière pour ce millésime."), millesime);

    /// <summary>Dispositifs personnels de la taxe foncière 2026 (CGI art. 1390, 1391, 1391 B, 1417) : date d'appréciation, âges, dégrèvement, seuils, fractions du maintien (jalon J27, D49).</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresDispositifsTaxeFonciere DispositifsTaxeFonciere(int millesime)
        => ChargerDispositifsTaxeFonciere(LireRessource(millesime, "taxe-fonciere-dispositifs", "Aucun paramètre de dispositifs de taxe foncière pour ce millésime."), millesime);

    /// <summary>Réductions et crédits d'impôt (dons, salarié à domicile, garde, scolarité, cotisations syndicales, plafonnement global, seuil de recouvrement) du millésime donné ; arrondi du barème.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresReductionsCredits ReductionsCredits(int millesime)
        => ChargerReductionsCredits(
            LireRessource(millesime, "reductions-credits", "Aucun paramètre de réductions et crédits d'impôt pour ce millésime."), millesime, Bareme(millesime).Arrondi);

    /// <summary>Prélèvement à la source (CGI art. 204 A à 204 N, 1663 C) : arrondis, taux nul, grilles de taux par défaut, acomptes, modulation.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresPas Pas(int millesime)
        => ChargerPas(LireRessource(millesime, "pas", "Aucun paramètre de prélèvement à la source pour ce millésime."), millesime);

    /// <summary>Tous les paramètres du calcul de l'impôt d'un foyer (impôt, revenu imposable, CEHR, CDHR, revenus catégoriels, réductions et crédits, prélèvement à la source).</summary>
    public static ParametresFoyer Foyer(int millesime)
        => new(Impot(millesime), RevenuImposable(millesime), Cehr(millesime), Cdhr(millesime), Categories(millesime), ReductionsCredits(millesime), Pas(millesime), Rattachement(millesime), Recouvrement(millesime));

    /// <summary>Rattachement d'un enfant majeur (CGI art. 6-3, 196 B) : limites d'âge, majorité, abattement par personne rattachée (J51, complément au millésime publié).</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresRattachement Rattachement(int millesime)
        => ChargerRattachement(LireRessource(millesime, "rattachement", "Aucun paramètre de rattachement pour ce millésime."), millesime);

    /// <summary>Seuil de recouvrement du solde à payer (CGI art. 1657, 2 : 12 €) (J52, complément au millésime publié).</summary>
    /// <exception cref="ArgumentOutOfRangeException">Millésime sans paramètres.</exception>
    /// <exception cref="InvalidDataException">Fichier de paramètres invalide.</exception>
    public static ParametresRecouvrement Recouvrement(int millesime)
        => ChargerRecouvrement(LireRessource(millesime, "recouvrement", "Aucun paramètre de recouvrement pour ce millésime."), millesime);

    private static string LireRessource(int millesime, string fichier, string messageAbsent)
    {
        var nom = string.Create(CultureInfo.InvariantCulture, $"ImpotSource.Regles.Millesimes.{millesime}.{fichier}.json");
        using var flux = typeof(FabriqueParametres).Assembly.GetManifestResourceStream(nom)
            ?? throw new ArgumentOutOfRangeException(nameof(millesime), millesime, messageAbsent);
        using var lecteur = new StreamReader(flux);
        return lecteur.ReadToEnd();
    }

    private static readonly string[] ClesQuotientFamilial =
    {
        "partsCelibataireDivorceVeuf", "partsMarieOuPacse", "majorationEnfantRang1Et2", "majorationEnfantRang3EtPlus",
        "coefficientResidenceAlternee", "demiPartEnfantInvalide", "partSupplementaireVeuf", "majorationCaseT",
        "majorationCaseTResidenceAlterneeSeule", "demiPartArticle195", "plafondDemiPart", "plafondParentIsolePremierePart",
        "plafondCaseL", "reductionDemiPartInvaliditeAncienCombattant", "reductionVeufAvecEnfants",
    };

    private static readonly string[] ClesDecote = { "forfaitPersonneSeule", "forfaitImpositionCommune", "coefficient" };

    private static readonly string[] ClesCehr =
    {
        "seuilTranche1PersonneSeule", "seuilTranche2PersonneSeule", "seuilTranche1ImpositionCommune", "seuilTranche2ImpositionCommune",
        "tauxTranche1", "tauxTranche2", "coefficientLissage",
    };

    private static readonly string[] ClesCdhr =
    {
        "seuilPersonneSeule", "seuilImpositionCommune", "tauxMinimal", "majorationPersonneACharge", "majorationImpositionCommune",
        "plafondDecotePersonneSeule", "plafondDecoteImpositionCommune", "coefficientDecote",
    };

    private static readonly string[] ClesRcm = { "tauxPfuImpotRevenu", "tauxAbattementDividendes" };

    private static readonly string[] ClesPlusValues = { "tauxAbattementPlusValuesAuPfu" };

    private static readonly string[] ClesFoncier = { "seuilMicroFoncier", "tauxAbattementMicroFoncier", "plafondDeficitFoncierRevenuGlobal" };

    private static readonly string[] ClesPrelevementsSociaux =
    {
        "tauxCsgPatrimoine", "tauxCsgRevenusFonciers", "tauxCrds", "tauxPrelevementSolidarite", "tauxCsgDeductible",
    };

    private static readonly string[] ClesLmnp =
    {
        "seuilMicroBic", "seuilMicroTourismeNonClasse", "tauxAbattementMicroBic50", "tauxAbattementMicroBic30", "minimumAbattementMicroBic", "seuilLmp",
        "dureeReportDeficits", "seuilCotisationsSocialesLoueursMeubles",
    };

    private static readonly string[] ClesLmnpDeuxGroupes =
    {
        "seuilMicroBic", "seuilMicroTourismeClasse", "tauxAbattementMicroBic71", "tauxAbattementMicroBic50", "minimumAbattementMicroBic", "seuilLmp",
        "dureeReportDeficits", "seuilCotisationsSocialesLoueursMeubles",
    };

    private static readonly string[] ClesTaxeFonciere =
    {
        "fraisTfpbDegrevement", "fraisTfpbAssiette", "fraisTfpbTotal", "fraisGemapiDegrevement", "fraisGemapiAssiette", "fraisGemapiTotal",
        "fraisTseDegrevement", "fraisTseAssiette", "fraisTseTotal", "fraisTaxeIdfDegrevement", "fraisTaxeIdfAssiette", "fraisTaxeIdfTotal",
        "fraisSyndicatsDegrevement", "fraisSyndicatsAssiette", "fraisSyndicatsTotal", "fraisTeomDegrevement", "fraisTeomAssiette", "fraisTeomTotal",
        "fraisTeomPartIncitativeDegrevement", "fraisTeomPartIncitativeAssiette", "fraisTeomPartIncitativeTotal", "seuilMiseEnRecouvrement", "tauxAbattementArt1388",
    };

    private static readonly string[] ClesDispositifsTaxeFonciere =
    {
        "dateAppreciation", "ageExoneration1391", "ageDegrevement1391B", "degrevement1391B", "seuil1417IPremierePart", "seuil1417IDemiPart", "seuil1417IQuartDePart",
        "seuil1417IIBase", "seuil1417IIPremiereDemiPart", "seuil1417IIDemiPartSuivante", "seuil1417IIPremierQuart", "seuil1417IIQuartSuivant",
        "maintienDenominateur", "maintienAbattementAnnee3", "maintienAbattementAnnee4",
    };

    private static readonly string[] ClesRfr = { "coefficientReintegrationAbattements" };

    private static readonly string[] ClesReductionsCredits =
    {
        "donsTauxDroitCommun", "donsLimiteRevenuImposable", "donsTauxAidePersonnesDifficulte", "donsPlafondAidePersonnes7UD", "donsPlafondAidePersonnes7UQ",
        "donsDureeReportAnnees", "salarieDomicileTaux", "salarieDomicilePlafondBase", "salarieDomicileMajorationParPersonne",
        "salarieDomicileMajorationResidenceAlternee", "salarieDomicilePlafondMajoreMaximal", "salarieDomicilePlafondPremiereAnnee",
        "salarieDomicilePlafondMajoreMaximalPremiereAnnee", "salarieDomicilePlafondInvalidite", "salarieDomicileAgeMajoration", "gardeTaux",
        "gardePlafondEnfant", "gardePlafondEnfantResidenceAlternee", "scolariteCollege", "scolariteLycee", "scolariteSuperieur",
        "scolariteCoefficientResidenceAlternee", "syndicatsTaux", "syndicatsLimiteSalairesPensions", "plafonnementGlobal", "seuilMiseEnRecouvrement",
    };

    private static readonly string[] ClesAbattements =
    {
        "tauxDeductionSalaires", "minimumDeductionSalaires", "plafondDeductionSalaires", "tauxAbattementPensions", "minimumAbattementPensions",
        "plafondAbattementPensions", "abattementSpecialMontant1", "abattementSpecialSeuil1", "abattementSpecialMontant2", "abattementSpecialSeuil2",
        "arrondiRevenuImposable",
    };

    private static readonly string[] ClesRecouvrement = { "seuilRecouvrementSolde" };

    private static readonly string[] ClesRattachement =
    {
        "ageLimiteRattachement", "ageLimiteRattachementEtudes", "ageMajorite", "abattementRattachementParPersonne",
        "forfaitHebergementEnfantMajeur", "coefficientForfaitHebergementEnfantMarie",
    };

    private static readonly string[] ClesDeductions = { "plafondPensionEnfantMajeur", "coefficientPlafondEnfantMarieOuChargeDeFamille" };

    /// <summary>
    /// Lecture stricte d'un fichier « une clé = un paramètre sourcé » : JSON lisible et non vide, aucune clé inconnue,
    /// aucune clé absente ou null, chaque paramètre avec valeur, millésime cohérent, référence et date AAAA-MM-JJ.
    /// </summary>
    private static Func<string, ParametreFiscal> LireParametres(string json, string fichier, int millesime, string[] cles, string? complementMillesime = null)
    {
        Dictionary<string, ParametreDto?>? dto;
        try
        {
            dto = JsonSerializer.Deserialize<Dictionary<string, ParametreDto?>>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{fichier}.json illisible : " + ex.Message, ex);
        }

        if (dto is null)
        {
            throw new InvalidDataException($"{fichier}.json vide.");
        }

        var attendu = string.Create(CultureInfo.InvariantCulture, $"revenus {millesime} / imposition {millesime + 1}") + complementMillesime;
        foreach (var cle in dto.Keys)
        {
            if (!cles.Contains(cle, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"Paramètre inconnu « {cle} ».");
            }
        }

        return cle =>
        {
            var d = dto.FirstOrDefault(kv => string.Equals(kv.Key, cle, StringComparison.OrdinalIgnoreCase)).Value
                ?? throw new InvalidDataException($"Paramètre « {cle} » absent ou null.");
            var valeur = Exiger(d.Valeur, "valeur", cle);
            return new ParametreFiscal(valeur, Source(d.Millesime, d.Reference, d.DateVerification, cle, attendu));
        };
    }

    internal static ParametresQuotientFamilial ChargerQuotientFamilial(string json, int millesime, ParametresBareme bareme)
    {
        var lire = LireParametres(json, "quotient-familial", millesime, ClesQuotientFamilial);
        try
        {
            return new ParametresQuotientFamilial(
                bareme,
                lire(ClesQuotientFamilial[0]), lire(ClesQuotientFamilial[1]), lire(ClesQuotientFamilial[2]),
                lire(ClesQuotientFamilial[3]), lire(ClesQuotientFamilial[4]), lire(ClesQuotientFamilial[5]),
                lire(ClesQuotientFamilial[6]), lire(ClesQuotientFamilial[7]), lire(ClesQuotientFamilial[8]),
                lire(ClesQuotientFamilial[9]), lire(ClesQuotientFamilial[10]), lire(ClesQuotientFamilial[11]),
                lire(ClesQuotientFamilial[12]), lire(ClesQuotientFamilial[13]), lire(ClesQuotientFamilial[14]));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de quotient familial incohérents : " + ex.Message, ex);
        }
    }

    internal static ParametresDecote ChargerDecote(string json, int millesime, ParametreArrondi arrondi)
    {
        var lire = LireParametres(json, "decote", millesime, ClesDecote);
        try
        {
            return new ParametresDecote(lire(ClesDecote[0]), lire(ClesDecote[1]), lire(ClesDecote[2]), arrondi);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de décote incohérents : " + ex.Message, ex);
        }
    }

    internal static ParametresCehr ChargerCehr(string json, int millesime, ParametreArrondi arrondi)
    {
        var lire = LireParametres(json, "cehr", millesime, ClesCehr);
        try
        {
            return new ParametresCehr(
                lire(ClesCehr[0]), lire(ClesCehr[1]), lire(ClesCehr[2]), lire(ClesCehr[3]), lire(ClesCehr[4]), lire(ClesCehr[5]), lire(ClesCehr[6]), arrondi);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de CEHR incohérents : " + ex.Message, ex);
        }
    }

    /// <summary>Clé de déclaration « sans objet » de cdhr.json : présente, le fichier est du schéma « CDHR sans objet » (revenus 2024) et ne porte que cette clé.</summary>
    private const string CleCdhrSansObjet = "applicable";

    internal static ParametresCdhr ChargerCdhr(string json, int millesime, ParametreArrondi arrondi)
    {
        if (ContientCle(json, CleCdhrSansObjet))
        {
            var sansObjet = LireParametres(json, "cdhr", millesime, new[] { CleCdhrSansObjet })(CleCdhrSansObjet);
            if (sansObjet.Valeur != 0m)
            {
                throw new InvalidDataException($"cdhr.json : « {CleCdhrSansObjet} » ne peut valoir que 0 (CDHR sans objet pour le millésime).");
            }

            return ParametresCdhr.SansObjet(sansObjet.Source, arrondi);
        }

        var lire = LireParametres(json, "cdhr", millesime, ClesCdhr);
        try
        {
            return new ParametresCdhr(
                lire(ClesCdhr[0]), lire(ClesCdhr[1]), lire(ClesCdhr[2]), lire(ClesCdhr[3]), lire(ClesCdhr[4]),
                lire(ClesCdhr[5]), lire(ClesCdhr[6]), lire(ClesCdhr[7]), arrondi);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de CDHR incohérents : " + ex.Message, ex);
        }
    }

    /// <summary>Vrai si le JSON est un objet portant la clé (sans tenir compte de la casse) ; faux si le JSON est illisible (l'erreur est alors levée par la lecture stricte).</summary>
    private static bool ContientCle(string json, string cle)
    {
        try
        {
            return JsonNode.Parse(json) is JsonObject racine && racine.Any(kv => string.Equals(kv.Key, cle, StringComparison.OrdinalIgnoreCase));
        }
        catch (JsonException)
        {
            return false;
        }
    }

    internal static ParametresRcm ChargerRcm(string json, int millesime)
    {
        var lire = LireParametres(json, "rcm", millesime, ClesRcm);
        try
        {
            return new ParametresRcm(lire(ClesRcm[0]), lire(ClesRcm[1]));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de RCM incohérents : " + ex.Message, ex);
        }
    }

    internal static ParametresPlusValues ChargerPlusValues(string json, int millesime)
    {
        var lire = LireParametres(json, "plus-values", millesime, ClesPlusValues);
        try
        {
            return new ParametresPlusValues(lire(ClesPlusValues[0]));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de plus-values incohérents : " + ex.Message, ex);
        }
    }

    internal static ParametresFoncier ChargerFoncier(string json, int millesime)
    {
        var lire = LireParametres(json, "foncier", millesime, ClesFoncier);
        try
        {
            return new ParametresFoncier(lire(ClesFoncier[0]), lire(ClesFoncier[1]), lire(ClesFoncier[2]));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de revenus fonciers incohérents : " + ex.Message, ex);
        }
    }

    internal static ParametresPrelevementsSociaux ChargerPrelevementsSociaux(string json, int millesime)
    {
        var lire = LireParametres(json, "prelevements-sociaux", millesime, ClesPrelevementsSociaux);
        try
        {
            return new ParametresPrelevementsSociaux(
                lire(ClesPrelevementsSociaux[0]), lire(ClesPrelevementsSociaux[1]), lire(ClesPrelevementsSociaux[2]),
                lire(ClesPrelevementsSociaux[3]), lire(ClesPrelevementsSociaux[4]));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de prélèvements sociaux incohérents : " + ex.Message, ex);
        }
    }

    internal static ParametresLmnp ChargerLmnp(string json, int millesime)
    {
        if (ContientCle(json, ClesLmnpDeuxGroupes[1]))
        {
            return ChargerLmnpDeuxGroupes(json, millesime);
        }

        var lire = LireParametres(json, "lmnp", millesime, ClesLmnp);
        try
        {
            return new ParametresLmnp(
                millesime, lire(ClesLmnp[0]), lire(ClesLmnp[1]), lire(ClesLmnp[2]), lire(ClesLmnp[3]), lire(ClesLmnp[4]), lire(ClesLmnp[5]), lire(ClesLmnp[6]), lire(ClesLmnp[7]));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de location meublée incohérents : " + ex.Message, ex);
        }
    }

    /// <summary>Schéma des revenus 2024 : deux groupes de taux (cas général 50 %, chambres d'hôtes et meublés de tourisme classés 71 %), sans seuil ni taux du tourisme non classé.</summary>
    private static ParametresLmnp ChargerLmnpDeuxGroupes(string json, int millesime)
    {
        var c = ClesLmnpDeuxGroupes;
        var lire = LireParametres(json, "lmnp", millesime, c);
        try
        {
            return ParametresLmnp.DeuxGroupes(millesime, lire(c[0]), lire(c[1]), lire(c[2]), lire(c[3]), lire(c[4]), lire(c[5]), lire(c[6]), lire(c[7]));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de location meublée incohérents : " + ex.Message, ex);
        }
    }

    internal static ParametresTaxeFonciere ChargerTaxeFonciere(string json, int millesime)
    {
        // Millésime de la taxe foncière : « revenus N / imposition N+1 (taxe foncière N+1) » (D47).
        var complement = string.Create(CultureInfo.InvariantCulture, $" (taxe foncière {millesime + 1})");
        var lire = LireParametres(json, "taxe-fonciere", millesime, ClesTaxeFonciere, complement);
        try
        {
            TauxFraisTaxeFonciere Frais(int i) => new(lire(ClesTaxeFonciere[i]), lire(ClesTaxeFonciere[i + 1]), lire(ClesTaxeFonciere[i + 2]));
            return new ParametresTaxeFonciere(
                millesime, Frais(0), Frais(3), Frais(6), Frais(9), Frais(12), Frais(15), Frais(18), lire(ClesTaxeFonciere[21]), lire(ClesTaxeFonciere[22]));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de taxe foncière incohérents : " + ex.Message, ex);
        }
    }

    internal static ParametresDispositifsTaxeFonciere ChargerDispositifsTaxeFonciere(string json, int millesime)
    {
        var complement = string.Create(CultureInfo.InvariantCulture, $" (taxe foncière {millesime + 1})");
        var lire = LireParametres(json, "taxe-fonciere-dispositifs", millesime, ClesDispositifsTaxeFonciere, complement);
        try
        {
            var c = ClesDispositifsTaxeFonciere;
            return new ParametresDispositifsTaxeFonciere(
                lire(c[0]), lire(c[1]), lire(c[2]), lire(c[3]), lire(c[4]), lire(c[5]), lire(c[6]), lire(c[7]), lire(c[8]), lire(c[9]), lire(c[10]), lire(c[11]), lire(c[12]), lire(c[13]), lire(c[14]));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres des dispositifs de taxe foncière incohérents : " + ex.Message, ex);
        }
    }

    internal static ParametresRfr ChargerRfr(string json, int millesime)
    {
        var lire = LireParametres(json, "rfr", millesime, ClesRfr);
        try
        {
            return new ParametresRfr(lire(ClesRfr[0]));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de RFR incohérents : " + ex.Message, ex);
        }
    }

    /// <summary>Clé du schéma des revenus 2024 de reductions-credits.json : déclare la case 7UQ sans objet (valeur 0) ; remplace la clé du plafond cumulé 7UD + 7UQ.</summary>
    private const string CleCase7UqExiste = "case7UqExiste";

    private const string ClePlafond7Uq = "donsPlafondAidePersonnes7UQ";

    private const string ClePlafond7Ud = "donsPlafondAidePersonnes7UD";

    internal static ParametresReductionsCredits ChargerReductionsCredits(string json, int millesime, ParametreArrondi arrondi)
    {
        var sans7Uq = ContientCle(json, CleCase7UqExiste);
        var cles = sans7Uq ? ClesReductionsCredits.Where(k => k != ClePlafond7Uq).Append(CleCase7UqExiste).ToArray() : ClesReductionsCredits;
        var lire = LireParametres(json, "reductions-credits", millesime, cles);
        if (sans7Uq && lire(CleCase7UqExiste).Valeur != 0m)
        {
            throw new InvalidDataException($"reductions-credits.json : « {CleCase7UqExiste} » ne peut valoir que 0 (case 7UQ sans objet pour le millésime).");
        }

        // Sans 7UQ, le plafond cumulé est celui de 7UD seul.
        var p = ClesReductionsCredits.Select(k => lire(sans7Uq && k == ClePlafond7Uq ? ClePlafond7Ud : k)).ToArray();
        try
        {
            return new ParametresReductionsCredits(
                p[0], p[1], p[2], p[3], p[4], p[5], p[6], p[7], p[8], p[9], p[10], p[11], p[12], p[13], p[14], p[15], p[16], p[17], p[18], p[19], p[20],
                p[21], p[22], p[23], p[24], p[25], arrondi, millesime, !sans7Uq);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de réductions et crédits d'impôt incohérents : " + ex.Message, ex);
        }
    }

    private static readonly string[] ClesPas =
    {
        "arrondiTauxDecimales", "arrondiNumerateurDecimales", "seuilTauxNulParPart", "seuilModulationBaisse", "ponderationNumerateurJanvierAout",
        "ponderationDenominateur", "acomptesParAnMensuel", "acomptesParAnTrimestriel", "arrondiAcomptesDecimales", "seuilVersementAcompte",
    };

    /// <summary>
    /// pas.json : les paramètres scalaires passent par la lecture stricte commune (<see cref="LireParametres"/>) ; la clé « grilles » est un tableau de
    /// grilles (zone, date d'application, source, vingt lignes borne/taux) lu et contrôlé ici.
    /// </summary>
    internal static ParametresPas ChargerPas(string json, int millesime)
    {
        JsonObject? racine;
        try
        {
            racine = JsonNode.Parse(json) as JsonObject;
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("pas.json illisible : " + ex.Message, ex);
        }

        if (racine is null)
        {
            throw new InvalidDataException("pas.json vide.");
        }

        var cleGrilles = racine.Select(kv => kv.Key).FirstOrDefault(k => string.Equals(k, "grilles", StringComparison.OrdinalIgnoreCase));
        if (cleGrilles is null || racine[cleGrilles] is not JsonArray tableau || tableau.Count == 0)
        {
            throw new InvalidDataException("Champ « grilles » absent ou vide.");
        }

        racine.Remove(cleGrilles);
        var lire = LireParametres(racine.ToJsonString(), "pas", millesime, ClesPas);
        var p = ClesPas.Select(lire).ToArray();
        var attendu = string.Create(CultureInfo.InvariantCulture, $"revenus {millesime} / imposition {millesime + 1}");
        var grilles = new List<GrilleTauxNeutre>();
        for (var i = 0; i < tableau.Count; i++)
        {
            grilles.Add(ChargerGrille(tableau[i], string.Create(CultureInfo.InvariantCulture, $"grilles[{i}]"), attendu));
        }

        try
        {
            return new ParametresPas(p[0], p[1], p[2], p[3], p[4], p[5], p[6], p[7], p[8], p[9], grilles);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres du prélèvement à la source incohérents : " + ex.Message, ex);
        }
    }

    private static GrilleTauxNeutre ChargerGrille(JsonNode? noeud, string lieu, string millesimeAttendu)
    {
        if (noeud is null)
        {
            throw new InvalidDataException($"{lieu} absent (null).");
        }

        GrilleDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<GrilleDto>(noeud.ToJsonString(), OptionsStrictes);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{lieu} invalide (clé inconnue ou type incorrect) : " + ex.Message, ex);
        }

        if (dto is null)
        {
            throw new InvalidDataException($"{lieu} absent (null).");
        }

        Exiger(dto.Zone, "zone", lieu);
        Exiger(dto.ApplicableDepuis, "applicableDepuis", lieu);
        if (!Enum.TryParse<ZoneGrille>(dto.Zone, false, out var zone) || !Enum.IsDefined(zone))
        {
            throw new InvalidDataException($"{lieu}.zone « {dto.Zone} » inconnue.");
        }

        if (!DateOnly.TryParseExact(dto.ApplicableDepuis, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var depuis))
        {
            throw new InvalidDataException($"{lieu}.applicableDepuis « {dto.ApplicableDepuis} » n'est pas au format AAAA-MM-JJ.");
        }

        var source = Source(dto.Millesime, dto.Reference, dto.DateVerification, lieu, millesimeAttendu);
        if (dto.Lignes is null)
        {
            throw new InvalidDataException($"{lieu}.lignes absent.");
        }

        var lignes = new List<LigneGrille>();
        for (var j = 0; j < dto.Lignes.Count; j++)
        {
            var lieuLigne = string.Create(CultureInfo.InvariantCulture, $"{lieu}.lignes[{j}]");
            var l = dto.Lignes[j] ?? throw new InvalidDataException($"{lieuLigne} absent (null).");
            lignes.Add(new LigneGrille(Exiger(l.Borne, "borne", lieuLigne), Exiger(l.Taux, "taux", lieuLigne)));
        }

        try
        {
            return new GrilleTauxNeutre(zone, depuis, lignes, source);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException($"Grille incohérente ({lieu}) : " + ex.Message, ex);
        }
    }

    private sealed class GrilleDto
    {
        public string? Zone { get; set; }
        public string? ApplicableDepuis { get; set; }
        public string? Millesime { get; set; }
        public string? Reference { get; set; }
        public string? DateVerification { get; set; }
        public List<LigneGrilleDto?>? Lignes { get; set; }
    }

    private sealed class LigneGrilleDto
    {
        public decimal? Borne { get; set; }
        public decimal? Taux { get; set; }
    }

    internal static ParametresRecouvrement ChargerRecouvrement(string json, int millesime)
    {
        var lire = LireParametres(json, "recouvrement", millesime, ClesRecouvrement);
        try
        {
            return new ParametresRecouvrement(lire(ClesRecouvrement[0]));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de recouvrement incohérents : " + ex.Message, ex);
        }
    }

    internal static ParametresRattachement ChargerRattachement(string json, int millesime)
    {
        var lire = LireParametres(json, "rattachement", millesime, ClesRattachement);
        try
        {
            return new ParametresRattachement(lire(ClesRattachement[0]), lire(ClesRattachement[1]), lire(ClesRattachement[2]), lire(ClesRattachement[3]), lire(ClesRattachement[4]), lire(ClesRattachement[5]), millesime);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de rattachement incohérents : " + ex.Message, ex);
        }
    }

    internal static ParametresRevenuImposable ChargerRevenuImposable(string jsonAbattements, string jsonDeductions, int millesime)
    {
        var abattements = LireParametres(jsonAbattements, "abattements", millesime, ClesAbattements);
        var deductions = LireParametres(jsonDeductions, "deductions", millesime, ClesDeductions);
        var arrondi = abattements(ClesAbattements[10]);
        try
        {
            if (arrondi.Valeur != 0.5m)
            {
                throw new ArgumentException("La fraction d'euro comptée pour 1 est 0,50 (CGI art. 193).");
            }

            return new ParametresRevenuImposable(
                abattements(ClesAbattements[0]), abattements(ClesAbattements[1]), abattements(ClesAbattements[2]), abattements(ClesAbattements[3]),
                abattements(ClesAbattements[4]), abattements(ClesAbattements[5]), abattements(ClesAbattements[6]), abattements(ClesAbattements[7]),
                abattements(ClesAbattements[8]), abattements(ClesAbattements[9]), deductions(ClesDeductions[0]), deductions(ClesDeductions[1]),
                new ParametreArrondi(arrondi.Source));
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Paramètres de revenu imposable incohérents : " + ex.Message, ex);
        }
    }

    internal static ParametresBareme Charger(string json, int millesime)
    {
        BaremeDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<BaremeDto>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("bareme.json illisible : " + ex.Message, ex);
        }

        if (dto is null)
        {
            throw new InvalidDataException("bareme.json vide.");
        }

        if (dto.Tranches is null || dto.Tranches.Count == 0)
        {
            throw new InvalidDataException("Champ « tranches » absent ou vide.");
        }

        if (dto.Arrondi is null)
        {
            throw new InvalidDataException("Champ « arrondi » absent.");
        }

        var attendu = string.Create(CultureInfo.InvariantCulture, $"revenus {millesime} / imposition {millesime + 1}");
        var tranches = new List<TrancheBareme>();
        for (var i = 0; i < dto.Tranches.Count; i++)
        {
            var lieu = string.Create(CultureInfo.InvariantCulture, $"tranches[{i}]");
            var t = dto.Tranches[i] ?? throw new InvalidDataException($"{lieu} absent (null).");
            var seuilBas = Exiger(t.SeuilBas, "seuilBas", lieu);
            var taux = Exiger(t.Taux, "taux", lieu);
            try
            {
                tranches.Add(new TrancheBareme(seuilBas, taux, Source(t.Millesime, t.Reference, t.DateVerification, lieu, attendu)));
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException($"{lieu} invalide : {ex.Message}", ex);
            }
        }

        var a = dto.Arrondi;
        var arrondi = new ParametreArrondi(Source(a.Millesime, a.Reference, a.DateVerification, "arrondi", attendu));
        try
        {
            return new ParametresBareme(tranches, arrondi);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException("Barème incohérent : " + ex.Message, ex);
        }
    }

    private static SourceFiscale Source(string? millesime, string? reference, string? date, string lieu, string millesimeAttendu)
    {
        Exiger(millesime, "millesime", lieu);
        Exiger(reference, "reference", lieu);
        Exiger(date, "dateVerification", lieu);
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            throw new InvalidDataException($"{lieu}.dateVerification « {date} » n'est pas au format AAAA-MM-JJ.");
        }

        if (!string.Equals(millesime, millesimeAttendu, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"{lieu}.millesime « {millesime} » différent du millésime demandé « {millesimeAttendu} ».");
        }

        return new SourceFiscale(millesime!, reference!, date!);
    }

    private static void Exiger(string? valeur, string champ, string lieu)
    {
        if (string.IsNullOrWhiteSpace(valeur))
        {
            throw new InvalidDataException($"{lieu}.{champ} absent ou vide.");
        }
    }

    private static decimal Exiger(decimal? valeur, string champ, string lieu)
        => valeur ?? throw new InvalidDataException($"{lieu}.{champ} absent.");

    private sealed class BaremeDto
    {
        public List<TrancheDto>? Tranches { get; set; }
        public ArrondiDto? Arrondi { get; set; }
    }

    private sealed class TrancheDto
    {
        public decimal? SeuilBas { get; set; }
        public decimal? Taux { get; set; }
        public string? Millesime { get; set; }
        public string? Reference { get; set; }
        public string? DateVerification { get; set; }
    }

    private sealed class ParametreDto
    {
        public decimal? Valeur { get; set; }
        public string? Millesime { get; set; }
        public string? Reference { get; set; }
        public string? DateVerification { get; set; }
    }

    private sealed class ArrondiDto
    {
        public string? Millesime { get; set; }
        public string? Reference { get; set; }
        public string? DateVerification { get; set; }
    }
}
