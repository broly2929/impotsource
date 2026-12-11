using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace ImpotSource.Presentation.Import;

/// <summary>
/// Analyse pure des mots positionnés du PDF « Déclaration en ligne » (D32, D35 ; structure : <c>docs/import-declaration-pdf.md</c>, section « Structure réelle »). Aucune E/S, aucun état.
/// Source des montants : le récapitulatif (pages 3 et suivantes), une ligne par case « &lt;code&gt; &lt;libellé&gt; : &lt;entier&gt; », filtré par le référentiel. Page 2 : lettres et cases cochées lues
/// par coordonnées. <b>Rien n'est deviné</b> : un appariement ambigu ou manquant n'importe rien pour le champ et il est signalé dans la revue.
/// </summary>
internal static class AnalyseDeclaration
{
    private const string MotifIllisible = "valeur illisible";
    private const string MotifCodeInconnu = "code non reconnu (valeur ni affichée ni conservée)";
    private const string MotifLettreNonGeree = "lettre non gérée par ImpotSource";
    private const string MotifSens = "sens différent d'un millésime à l'autre";
    private const string MotifRubrique = "case de la rubrique foyer lue par ses lettres (page 2), non dans le récapitulatif";
    private const string MotifDoublon = "présente plusieurs fois avec des valeurs différentes";
    private const string MotifAmbigu = "signalé : appariement ambigu ou lettre en double, rien importé";
    private const string MotifDateAbsente = "signalé : date de naissance absente ou illisible, à saisir (aucun texte de date affiché)";
    private const string MotifDateSansLibelle = "signalé : libellé « date de naissance » introuvable ou multiple, à saisir";
    private const string MotifDeclarant2HorsCouple = "signalé : déclarant 2 hors situation M ou O, année non importée";
    private const string MotifSituationNonReprise = "signalé : situation non reprise, année du déclarant 2 non importée, à saisir";
    private const string MotifAnneesConformes = "signalé : {0} années lues, conformes à la case ; à saisir (pas de champ dans ImpotSource)";
    private const string MotifAnneesDiscordantes = "signalé : nombre d'années différent de la case, non importées";

    /// <summary>
    /// Cases dont le sens change d'un millésime à l'autre (D32, simulateur officiel) : ignorées pour un PDF du millésime précédent. J15 (D42) y ajoute les déficits de location meublée
    /// 5GA à 5GJ, dont l'année d'origine est décalée d'un an d'un millésime à l'autre, comme les reports de dons 7XS à 7XY.
    /// </summary>
    private static readonly HashSet<string> SensChangeant = new(StringComparer.Ordinal)
    {
        "7UD", "7UQ", "7XS", "7XT", "7XU", "7XW", "7XY", "3VH", "5GA", "5GB", "5GC", "5GD", "5GE", "5GF", "5GG", "5GH", "5GI", "5GJ",
    };

    /// <summary>Une ligne du récapitulatif est une case si elle commence par un code (chiffre et deux majuscules) suivi d'une espace ; « 1AJ) » n'est pas un code.</summary>
    private static readonly Regex DebutCode = new("^[0-9][A-Z]{2} ", RegexOptions.CultureInvariant);

    /// <summary>Entier : chiffres seuls, ou groupes de trois chiffres séparés par une espace.</summary>
    private static readonly Regex Entier = new("^(?:[0-9]{1,3}(?: [0-9]{3})+|[0-9]+)$", RegexOptions.CultureInvariant);

    private static readonly Regex Deux042 = new("(?<![0-9])2042(?![0-9])", RegexOptions.CultureInvariant);

    // Titre lu ligne à ligne (jamais à travers une fin de ligne) : « declaration [en ligne] des revenus » suivi d'un nombre sur la même ligne, ou terminant la ligne.
    private static readonly Regex TitreAvecAnnee = new("declaration (?:en ligne )?des revenus +(?<n>[0-9]+)(?![0-9])", RegexOptions.CultureInvariant);
    private static readonly Regex TitreSansAnnee = new("declaration (?:en ligne )?des revenus *$", RegexOptions.CultureInvariant);
    private static readonly Regex TitreAvis = new(@"^\s*AVIS D'IMP(?:OT|OSITION)", RegexOptions.CultureInvariant | RegexOptions.Multiline);

    private static readonly Dictionary<string, DefinitionChamp> ParCode = Catalogue.Champs.ToDictionary(c => c.Code, StringComparer.Ordinal);

    /// <summary>Nombre maximal d'observations distinctes (case, valeur, statut, motif) : le catalogue compte une centaine de cases, un PDF réel en produit quelques dizaines.</summary>
    internal const int PlafondObservations = 2000;

    /// <summary>Première page du récapitulatif : les pages 1 (état civil) et 2 (cerfa) ne fournissent aucun montant.</summary>
    private const int PremierePageRecapitulatif = 3;

    private const int PageCerfa = 2;

    /// <summary>Tolérance verticale fixe (points) du regroupement des mots en lignes de texte.</summary>
    private const double ToleranceLigne = 2.0;

    /// <summary>Écart vertical maximal (points) pour le calcul de l'isolement d'une valeur (mots voisins sur la même ligne).</summary>
    private const double ToleranceValeur = 2.0;

    /// <summary>Écart vertical maximal (points) entre une lettre et ses points de conduite : même ligne de base.</summary>
    private const double ToleranceConduite = 0.5;

    /// <summary>Distance horizontale (points) sous laquelle un mot est « collé » à une valeur : celle-ci fait alors partie d'un libellé, elle n'est pas isolée.</summary>
    private const double DistanceIsolement = 12.0;

    /// <summary>Au-delà de ce nombre de mots, la page 2 n'est pas un cerfa : elle n'est pas lue (l'appariement est quadratique).</summary>
    private const int PlafondMotsPage2 = 5000;

    private sealed class TropDeCasException : Exception;

    private enum Nature { Absent, Coche, Nombre, Illisible }

    /// <summary>Une observation dans le texte : ligne appliquée (reprise ou à vérifier) ou ignorée. <c>Cle</c> regroupe les observations d'une même case.</summary>
    private sealed record Observation(string Cle, string Code, string Libelle, string Valeur, StatutImport Statut, string? Motif);

    private sealed class Recueil(int millesime, bool anneePrecedente)
    {
        private readonly Dictionary<string, List<Observation>> _groupes = new(StringComparer.Ordinal);
        private readonly List<string> _ordre = [];
        private readonly HashSet<Observation> _vues = [];

        internal int Millesime { get; } = millesime;

        internal bool AnneePrecedente { get; } = anneePrecedente;

        /// <summary>Vrai si une personne à charge au moins est reprise (0CF à 0CI non nul) : les années de naissance des enfants sont alors signalées.</summary>
        internal bool AvecEnfants { get; private set; }

        /// <summary>Vrai si un libellé « année de naissance » du cadre C a été rattaché à une lettre (D39) : le signalement générique des années des enfants est alors remplacé.</summary>
        internal bool AnneesEnfantsControlees { get; set; }

        /// <summary>Valeur de la case si elle a été reprise (page 2), sinon <c>null</c>.</summary>
        internal string? ValeurReprise(string code) =>
            _groupes.TryGetValue(code, out var liste) ? liste.FirstOrDefault(o => o.Statut == StatutImport.Repris)?.Valeur : null;

        internal void Ajouter(Observation o)
        {
            // Dédoublonnage à l'insertion et plafond : une observation identique à une existante n'ajoute rien ; au-delà de PlafondObservations, le texte est aberrant.
            if (!_vues.Add(o))
            {
                return;
            }

            if (_vues.Count > PlafondObservations)
            {
                throw new TropDeCasException();
            }

            if (o.Statut == StatutImport.Repris && o.Code is "0CF" or "0CG" or "0CH" or "0CI" && o.Valeur != "0")
            {
                AvecEnfants = true;
            }

            if (!_groupes.TryGetValue(o.Cle, out var liste))
            {
                liste = [];
                _groupes[o.Cle] = liste;
                _ordre.Add(o.Cle);
            }

            liste.Add(o);
        }

        internal List<LigneImport> Lignes() => _ordre.Select(cle => Fusionner(_groupes[cle])).ToList();

        private static LigneImport Fusionner(List<Observation> observations)
        {
            var premiere = observations[0];
            var appliquees = observations.Where(o => o.Statut != StatutImport.Ignore).ToList();
            if (appliquees.Count == 0)
            {
                return new LigneImport(premiere.Code, premiere.Libelle, premiere.Valeur, premiere.Statut, premiere.Motif);
            }

            if (appliquees.Count == observations.Count && appliquees.Select(o => o.Valeur).Distinct(StringComparer.Ordinal).Count() == 1)
            {
                return new LigneImport(premiere.Code, premiere.Libelle, premiere.Valeur, premiere.Statut, premiere.Motif);
            }

            var valeurs = TexteDeclaration.Tronquer(string.Join(" / ", observations.Select(o => o.Valeur).Distinct(StringComparer.Ordinal)));
            return new LigneImport(premiere.Code, premiere.Libelle, valeurs, StatutImport.Ignore, MotifDoublon);
        }
    }

    internal static ResultatAnalyse Analyser(IReadOnlyList<MotPositionne> mots, int millesime)
    {
        ArgumentNullException.ThrowIfNull(mots);
        if (!mots.Any(m => m.Texte.Any(TexteDeclaration.EstImprimable)))
        {
            return ResultatAnalyse.Echec(MotifImport.PdfSansTexte, "Ce PDF ne contient pas de texte (document scanné ou image) : il ne peut pas être importé.");
        }

        // Ordre de lecture : page, haut de page d'abord, puis de gauche à droite (l'ordre du flux n'est pas monotone en y).
        var tries = mots.OrderBy(m => m.Page).ThenByDescending(m => m.Y).ThenBy(m => m.X).ToList();
        var lignes = Lignes(tries);
        var refus = Reconnaitre(lignes.Select(l => l.Texte).ToList(), millesime, out var millesimePdf);
        if (refus is not null)
        {
            return refus;
        }

        var recueil = new Recueil(millesime, millesimePdf == millesime - 1);
        try
        {
            var situation = LirePage2(tries, recueil);
            LireRecapitulatif(lignes, recueil);
            LirePage1(tries, situation, recueil);
            SignalerAnneesEnfants(recueil);
        }
        catch (TropDeCasException)
        {
            return ResultatAnalyse.Echec(MotifImport.TropDeCases, "Ce PDF contient un nombre aberrant de cases : il ne peut pas être importé.");
        }

        var resultat = recueil.Lignes();
        if (!resultat.Any(l => l.Statut != StatutImport.Ignore))
        {
            return ResultatAnalyse.Echec(MotifImport.AucuneCaseReconnue, "Aucune case reconnue dans ce PDF : rien à importer.");
        }

        return ResultatAnalyse.Reussi(new ImportDeclaration(millesimePdf, recueil.AnneePrecedente, resultat));
    }

    // --- Lignes de texte -----------------------------------------------------------------------------------------------------------------------------

    private sealed record LigneTexte(int Page, string Texte);

    /// <summary>Regroupe les mots triés en lignes (même page, ordonnée à moins de <see cref="ToleranceLigne"/> du premier mot de la ligne), mots ordonnés par abscisse, séparés par une espace.</summary>
    private static List<LigneTexte> Lignes(List<MotPositionne> tries)
    {
        var lignes = new List<LigneTexte>();
        foreach (var courante in Regrouper(tries))
        {
            var texte = TexteDeclaration.Normaliser(string.Join(' ', courante.OrderBy(m => m.X).Select(m => m.Texte)));
            if (texte.Length > 0)
            {
                lignes.Add(new LigneTexte(courante[0].Page, texte));
            }
        }

        return lignes;
    }

    /// <summary>Regroupe des mots déjà triés (page, y décroissant, x croissant) en lignes : même page et ordonnée à moins de <see cref="ToleranceLigne"/> du premier mot de la ligne.</summary>
    internal static List<List<MotPositionne>> Regrouper(IEnumerable<MotPositionne> tries)
    {
        var lignes = new List<List<MotPositionne>>();
        List<MotPositionne>? courante = null;
        foreach (var mot in tries)
        {
            if (courante is null || mot.Page != courante[0].Page || courante[0].Y - mot.Y > ToleranceLigne)
            {
                courante = [];
                lignes.Add(courante);
            }

            courante.Add(mot);
        }

        return lignes;
    }

    // --- Reconnaissance du document ------------------------------------------------------------------------------------------------------------------

    /// <summary>Premier titre « déclaration [en ligne] des revenus » lu ligne à ligne : avec une année (le <see cref="Match"/> réussi), sans année (<c>titreSansAnnee</c>), ou aucun.</summary>
    private static (Match AvecAnnee, bool TitreSansAnnee) TrouverTitre(List<string> cles)
    {
        foreach (var cle in cles)
        {
            var m = TitreAvecAnnee.Match(cle);
            if (m.Success || TitreSansAnnee.IsMatch(cle))
            {
                return (m, !m.Success);
            }
        }

        return (Match.Empty, false);
    }

    /// <summary>
    /// Vrai si les mots sont ceux d'une déclaration de revenus (J54, D73) : titre « déclaration [en ligne] des revenus » et formulaire 2042, sans titre d'avis d'impôt. Reconnaissance seule, sans lecture ni contrôle du
    /// millésime : le même bouton d'import aiguille la déclaration vers <see cref="Analyser"/> (qui refuse un millésime non admis) et tout autre document vers la lecture des avis.
    /// </summary>
    internal static bool EstDeclaration(IReadOnlyList<MotPositionne> mots)
    {
        ArgumentNullException.ThrowIfNull(mots);
        var tries = mots.OrderBy(m => m.Page).ThenByDescending(m => m.Y).ThenBy(m => m.X).ToList();
        var lignes = Lignes(tries).Select(l => l.Texte).ToList();
        if (lignes.Any(l => TitreAvis.IsMatch(TexteDeclaration.SansAccents(l))))
        {
            return false;
        }

        var cles = lignes.Select(TexteDeclaration.Cle).ToList();
        var (avecAnnee, titreSansAnnee) = TrouverTitre(cles);
        return cles.Any(c => Deux042.IsMatch(c)) && (avecAnnee.Success || titreSansAnnee);
    }

    private static ResultatAnalyse? Reconnaitre(List<string> lignes, int millesime, out int millesimePdf)
    {
        millesimePdf = 0;
        if (lignes.Any(l => TitreAvis.IsMatch(TexteDeclaration.SansAccents(l))))
        {
            return ResultatAnalyse.Echec(MotifImport.AutreFormulaire,
                "Ce document est un avis d'impôt, et non la déclaration de revenus : importez-le par « Importer une déclaration ou un avis d'impôt (PDF)… » du module Impôt sur le revenu, ou importez la déclaration de revenus (formulaire 2042).");
        }

        var cles = lignes.Select(TexteDeclaration.Cle).ToList();
        var (avecAnnee, titreSansAnnee) = TrouverTitre(cles);
        if (!cles.Any(c => Deux042.IsMatch(c)) || !(avecAnnee.Success || titreSansAnnee))
        {
            return ResultatAnalyse.Echec(MotifImport.AutreFormulaire,
                "Ce document n'est pas la déclaration de revenus (formulaire 2042). Téléchargez la déclaration depuis votre espace particulier, rubrique « Documents », puis importez-la.");
        }

        var admis = string.Create(CultureInfo.InvariantCulture, $"ImpotSource traite les revenus {millesime} et {millesime - 1}.");
        // Le millésime n'est cité dans le message que s'il a exactement 4 chiffres : aucun texte du PDF de longueur non bornée n'est repris.
        var annee = avecAnnee.Success ? avecAnnee.Groups["n"] : null;
        if (annee is null || annee.Length != 4)
        {
            return ResultatAnalyse.Echec(MotifImport.MillesimeDifferent, "Le millésime du PDF est non lisible. " + admis);
        }

        millesimePdf = int.Parse(annee.Value, NumberStyles.None, CultureInfo.InvariantCulture);
        if (millesimePdf != millesime && millesimePdf != millesime - 1)
        {
            return ResultatAnalyse.Echec(MotifImport.MillesimeDifferent, string.Create(CultureInfo.InvariantCulture, $"Ce PDF concerne les revenus {millesimePdf}. ") + admis);
        }

        return null;
    }

    // --- Récapitulatif (pages 3 et suivantes) --------------------------------------------------------------------------------------------------------

    private static void LireRecapitulatif(List<LigneTexte> lignes, Recueil recueil)
    {
        foreach (var ligne in lignes.Where(l => l.Page >= PremierePageRecapitulatif))
        {
            var texte = ligne.Texte;
            var deuxPoints = texte.LastIndexOf(':');
            if (!DebutCode.IsMatch(texte))
            {
                // Intertitres, blocs de détail (« 1AJ) … », SIRET, « Total »), « Déclarant 1 : … », réponses « NON » : jamais une case.
                continue;
            }

            if (deuxPoints < 0)
            {
                // Code sans « : » : ligne non lue, listée par son code seulement.
                recueil.Ajouter(new Observation(texte[..3], texte[..3], "Code non lu", string.Empty, StatutImport.Ignore, "code non lu (ligne sans « : », valeur ni affichée ni conservée)"));
                continue;
            }

            LireCase(texte[..3], texte[(deuxPoints + 1)..].Trim(), recueil);
        }
    }

    private static void LireCase(string code, string brut, Recueil recueil)
    {
        if (!ParCode.TryGetValue(code, out var definition))
        {
            // Code absent du catalogue (case non gérée, ex. 5CD, 5DD, 5FD, 5CF, 5CI, 5CM de la série 5 : D42 ; les autres cases de la série 5 sont au catalogue et lues depuis J15) : listé par son code seulement ; la valeur n'est ni affichée ni conservée.
            recueil.Ajouter(new Observation(code, code, "Code non reconnu", string.Empty, StatutImport.Ignore, MotifCodeInconnu));
            return;
        }

        if (definition.Section == SectionSaisie.Foyer)
        {
            recueil.Ajouter(new Observation(code + " (récapitulatif)", code, definition.Libelle, string.Empty, StatutImport.Ignore, MotifRubrique));
            return;
        }

        if (recueil.AnneePrecedente && SensChangeant.Contains(code))
        {
            recueil.Ajouter(new Observation(code, code, definition.Libelle, TexteDeclaration.Tronquer(brut), StatutImport.Ignore, MotifSens));
            return;
        }

        // Une valeur de plus de 40 caractères n'est pas un entier lisible (borne aussi le coût de l'analyse).
        var nature = brut.Length <= 40 && Entier.IsMatch(brut) ? Nature.Nombre : Nature.Illisible;
        var valeur = nature == Nature.Nombre ? Convertir(definition.Type, nature, brut.Replace(" ", string.Empty, StringComparison.Ordinal), recueil.Millesime) : null;
        recueil.Ajouter(valeur is null
            ? new Observation(code, code, definition.Libelle, TexteDeclaration.Tronquer(brut), StatutImport.Ignore, MotifIllisible)
            : new Observation(code, code, definition.Libelle, valeur, StatutImport.AVerifier, null));
    }

    /// <summary>Texte à saisir dans le champ, ou null si la valeur est incompatible avec le type du catalogue (case : « X » seulement ; montant ou entier : nombre valide).</summary>
    private static string? Convertir(TypeChamp type, Nature nature, string texte, int millesime)
    {
        switch (type)
        {
            case TypeChamp.Case:
                return nature == Nature.Coche ? "oui" : null;
            case TypeChamp.Montant or TypeChamp.Entier or TypeChamp.Annee when nature == Nature.Nombre:
                var r = ValidationSaisie.Valider(type, texte, millesime);
                return r.Erreur is null && r.Valeur is { } v ? TexteDeclaration.Invariant(v) : null;
            default:
                return null;
        }
    }

    // --- Page 2 : lettres et valeurs lues par coordonnées ---------------------------------------------------------------------------------------------

    private static readonly string[] Situations = ["M", "C", "D", "V", "O"];

    /// <summary>Lettre avec « X » : champ repris (cadres A et B).</summary>
    private static readonly Dictionary<string, string> CasesCochees = new(StringComparer.Ordinal) { ["L"] = "0AL", ["P"] = "0AP", ["F"] = "0AF", ["T"] = "0BT" };

    /// <summary>Lettre avec un nombre : champ repris (cadre C).</summary>
    private static readonly Dictionary<string, string> NombresDePersonnes = new(StringComparer.Ordinal) { ["F"] = "0CF", ["G"] = "0CG", ["H"] = "0CH", ["I"] = "0CI" };

    /// <summary>Lettres connues mais non gérées : listées (code « a/G », « c/R »…), jamais importées.</summary>
    private static readonly Dictionary<(string Lettre, Nature Nature), string> NonGerees = new()
    {
        [("W", Nature.Coche)] = "a/W", [("S", Nature.Coche)] = "a/S", [("G", Nature.Coche)] = "a/G", [("N", Nature.Coche)] = "a/N", [("B", Nature.Coche)] = "a/B",
        [("Y", Nature.Coche)] = "a/Y", [("Z", Nature.Coche)] = "a/Z", [("R", Nature.Nombre)] = "c/R", [("J", Nature.Nombre)] = "d/J", [("N", Nature.Nombre)] = "d/N",
    };

    /// <summary>Lettres dont l'ambiguïté est signalée sous leur propre nom (les autres, non gérées ou hors tableau, sont passées sous silence).</summary>
    private static readonly string[] LettresSignalees = ["L", "P", "F", "T", "G", "H", "I"];

    private sealed record Lecture(MotPositionne Lettre, Nature Nature, string Valeur, bool Ambigu);

    private static bool EstConduite(string texte) => texte.EndsWith("..", StringComparison.Ordinal) || texte.EndsWith('…');

    /// <summary>Lettres des cases de la page 2 (D36, critère 2) : jamais une marque.</summary>
    private const string LettresDeCase = "MCDVOLNPFWSGT";

    /// <summary>Points de conduite d'un seul caractère (D36, critère 3) : jamais une marque.</summary>
    private static readonly string[] Conduites = [".", "…", "·", "_"];

    /// <summary>Fragments (sans casse) d'un nom de police de pictogrammes (D36, critère 4).</summary>
    private static readonly string[] PolicesPictogrammes = ["zapfdingbats", "dingbats", "wingdings", "webdings"];

    /// <summary>Intitulé du cadre C (D36, critère 6), comparé sans accents ni casse.</summary>
    private const string IntituleCadreC = "personnes a charge";

    /// <summary>Police de pictogrammes : le nom PDF (préfixe de sous-ensemble <c>ABCDEF+</c> retiré) contient, sans tenir compte de la casse, ZapfDingbats, Dingbats, Wingdings ou Webdings.</summary>
    internal static bool EstPolicePictogrammes(string? police)
    {
        if (string.IsNullOrEmpty(police))
        {
            return false;
        }

        var nom = police[(police.IndexOf('+', StringComparison.Ordinal) + 1)..];
        return PolicesPictogrammes.Any(f => nom.Contains(f, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Entier de 1 à 2 chiffres (cadres C et D) ; un chiffre écrit en police de pictogrammes est une marque, non un entier (D36, critère 4).</summary>
    private static bool EstEntier(MotPositionne m) => m.Texte.Length <= 2 && m.Texte.Length > 0 && m.Texte.All(char.IsAsciiDigit) && !EstPolicePictogrammes(m.Police);

    /// <summary>Critères 1 à 4 de D36 (hors isolement, zone et appariement) : un seul caractère visible, ni lettre de case, ni point de conduite, ni chiffre hors police de pictogrammes.</summary>
    private static bool EstMarquePotentielle(MotPositionne m)
    {
        // D36 : le texte est comparé sans espaces autour, puis doit tenir en un seul point de code.
        var runes = m.Texte.Trim().EnumerateRunes().ToList();
        if (runes.Count != 1)
        {
            return false;
        }

        var c = runes[0];
        if (System.Text.Rune.IsWhiteSpace(c) || System.Text.Rune.IsControl(c) || System.Text.Rune.GetUnicodeCategory(c) is UnicodeCategory.Format)
        {
            return false;
        }

        if ((c.Value < 128 && LettresDeCase.Contains((char)c.Value, StringComparison.Ordinal)) || Conduites.Contains(m.Texte.Trim(), StringComparer.Ordinal))
        {
            return false;
        }

        return !System.Text.Rune.IsNumber(c) || EstPolicePictogrammes(m.Police);
    }

    private static bool EstValeur(MotPositionne m) => EstEntier(m) || EstMarquePotentielle(m);

    /// <summary>
    /// Limite basse de la zone de saisie des cadres A et B (D36, critère 6) : ordonnée de la ligne de l'intitulé « Personnes à charge » (la plus basse s'il y en a plusieurs) ; à défaut, ordonnée la plus
    /// haute d'une lettre appariée à un entier isolé ; à défaut, <c>null</c> (toute la page). Une marque doit lui être strictement supérieure.
    /// </summary>
    private static double? LimiteCadreC(List<MotPositionne> page, List<MotPositionne> lettres, List<MotPositionne> entiers)
    {
        var intitules = page
            .Where(m => TexteDeclaration.Cle(m.Texte) == "personnes"
                && TexteDeclaration.Cle(string.Join(' ', page.Where(u => Math.Abs(u.Y - m.Y) <= ToleranceLigne).OrderBy(u => u.X).Select(u => u.Texte))).Contains(IntituleCadreC, StringComparison.Ordinal))
            .Select(m => m.Y)
            .ToList();
        if (intitules.Count > 0)
        {
            return intitules.Min();
        }

        var appariees = lettres.Where(l => entiers.Any(e => Math.Abs(e.Y - l.Y) < FenetreY)).Select(l => l.Y).ToList();
        return appariees.Count > 0 ? appariees.Max() : null;
    }

    /// <summary>Lit la page 2 et rend la situation reprise (M, C, D, V, O), ou <c>null</c> si elle est signalée (D39 : l'année du déclarant 2 en dépend).</summary>
    private static string? LirePage2(List<MotPositionne> tous, Recueil recueil)
    {
        var page = tous.Where(m => m.Page == PageCerfa).ToList();
        var lectures = page.Count <= PlafondMotsPage2 ? Apparier(page) : [];

        // Regroupement par lettre : une lettre ambiguë, ou présente deux fois avec la même nature de valeur, n'importe rien.
        var ambiguesSituation = false;
        var cochees = new List<string>();
        foreach (var groupe in lectures.GroupBy(l => l.Lettre.Texte, StringComparer.Ordinal))
        {
            var lettre = groupe.Key;
            var ambigu = groupe.Any(l => l.Ambigu) || groupe.Where(l => l.Nature != Nature.Absent).GroupBy(l => l.Nature).Any(g => g.Count() > 1);
            if (Situations.Contains(lettre))
            {
                ambiguesSituation |= ambigu;
                if (!ambigu && groupe.Any(l => l.Nature == Nature.Coche))
                {
                    cochees.Add(lettre);
                }

                continue;
            }

            if (ambigu)
            {
                if (LettresSignalees.Contains(lettre))
                {
                    recueil.Ajouter(new Observation(lettre, lettre, "Lettre " + lettre + " de la page 2", string.Empty, StatutImport.Ignore, MotifAmbigu));
                }

                continue;
            }

            foreach (var l in groupe.Where(l => l.Nature is Nature.Coche or Nature.Nombre))
            {
                LireLettre(lettre, l.Nature, l.Valeur, recueil);
            }
        }

        var situation = LireSituation(ambiguesSituation, cochees, recueil);
        if (page.Count <= PlafondMotsPage2)
        {
            ControlerAnneesEnfants(page, lectures.Select(l => l.Lettre).ToList(), recueil);
        }

        return situation;
    }

    /// <summary>Deux distances pondérées égales à ce seuil près (points) : égalité, donc ambiguïté (D37, D38).</summary>
    internal const double EgaliteX = 1.0;

    /// <summary>Distance maximale (points) entre deux points de conduite espacés consécutifs (D37).</summary>
    private const double EcartConduiteEspacee = 6.0;

    /// <summary>Abscisse (points) séparant les deux colonnes de la page 2 : gauche (x &lt; limite : cadres A et D), droite (x ≥ limite : cadres B et C) (D38).</summary>
    private const double LimiteColonnes = 300.0;

    /// <summary>Fenêtre de rattachement en y (points) : écart maximal entre les lignes de base d'une valeur et d'une lettre (D38).</summary>
    private const double FenetreY = 4.0;

    /// <summary>Fenêtre de rattachement en x (points) : distance maximale entre l'intervalle d'une valeur et celui du glyphe d'une lettre (D38).</summary>
    internal const double FenetreX = 60.0;

    /// <summary>Poids de Δy dans la distance pondérée Δx + <see cref="PoidsY"/>·Δy (D38).</summary>
    internal const double PoidsY = 4.0;

    /// <summary>Préfixe (sans casse) du nom d'une police du cerfa : jamais une saisie ni une marque (D38).</summary>
    private const string PrefixePoliceCerfa = "DaxPro";

    private static int Colonne(double x) => x < LimiteColonnes ? 0 : 1;

    /// <summary>
    /// Rattache chaque marque ou valeur (entier de 1 à 2 chiffres, « X » ou autre marque) à une lettre de case (D38) : lettres de la même colonne dans la fenêtre Δy ≤ 4 et Δx ≤ 60, puis plus petite
    /// distance pondérée Δx + 4·Δy ; égalités (à 1 point près) → ambigu. La position d'une lettre est celle de son propre glyphe.
    /// </summary>
    private static List<Lecture> Apparier(List<MotPositionne> page)
    {
        // La famille du cerfa n'écarte une marque que si la page porte au moins deux familles connues : avec une seule, la police ne distingue rien (pas d'indice, comme en D37).
        var familleCerfa = page.Select(m => Famille(m.Police)).Where(f => f is not null).Distinct(StringComparer.Ordinal).Count() > 1 ? Famille(PoliceDuCerfa(page)) : null;
        var saisies = Saisies(page);
        var lettres = page.Where(m => EstLettre(m, page)).ToList();
        // Valeurs : entiers isolés (le « 1 » de « déclarant 1 » est écarté) et marques de case (D36) situées dans la zone des cadres A et B. Un « X » est toujours retenu (même non isolé) :
        // écarté en silence il ferait une case vide ; tout autre caractère non isolé est du texte de libellé. Une saisie (D37, police) est retenue même non isolée.
        var entiers = page.Where(m => EstEntier(m) && (saisies.Contains(m) || EstIsolee(m, page, lettres, saisies))).ToList();
        var limite = LimiteCadreC(page, lettres, entiers);
        var marques = page.Where(m => EstMarquePotentielle(m) && !lettres.Contains(m) && !EstPoliceCerfa(m, familleCerfa) && (limite is null || Colonne(m.X) == 0 || m.Y > limite)
            && (m.Texte == "X" || saisies.Contains(m) || EstIsolee(m, page, lettres, saisies))).ToList();

        var tolerances = Tolerances(lettres, limite);
        var pris = lettres.Select(_ => new List<MotPositionne>()).ToList();
        var ambigu = new bool[lettres.Count];
        foreach (var v in entiers.Concat(marques))
        {
            var (indices, egalite) = Rattacher(v, lettres, tolerances);
            foreach (var i in indices)
            {
                pris[i].Add(v);
                ambigu[i] |= egalite;
            }
        }

        var lectures = new List<Lecture>();
        for (var i = 0; i < lettres.Count; i++)
        {
            if (pris[i].Count == 0)
            {
                lectures.Add(new Lecture(lettres[i], Nature.Absent, string.Empty, false));
            }
            else if (ambigu[i] || pris[i].Count > 1 || (!saisies.Contains(pris[i][0]) && !EstIsolee(pris[i][0], page, lettres, saisies)))
            {
                // Égalité, deux valeurs rattachées à la lettre, ou valeur touchant un mot de libellé.
                lectures.Add(new Lecture(lettres[i], Nature.Illisible, string.Empty, true));
            }
            else
            {
                var v = pris[i][0];
                lectures.Add(new Lecture(lettres[i], EstEntier(v) ? Nature.Nombre : Nature.Coche, v.Texte, false));
            }
        }

        return lectures;
    }

    /// <summary>
    /// Demi-interligne de chaque lettre (D38) : plus petit écart en y, supérieur à <see cref="ToleranceLigne"/>, entre deux lettres de la même colonne et de la même zone (cadres A et B au-dessus de la
    /// limite du cadre C, cadres C et D au-dessous ; toute la page si la limite est inconnue), divisé par deux ; <see cref="double.PositiveInfinity"/> si la zone n'a qu'une ligne de lettres.
    /// </summary>
    private static double[] Tolerances(List<MotPositionne> lettres, double? limite)
    {
        var tolerances = new double[lettres.Count];
        foreach (var groupe in Enumerable.Range(0, lettres.Count).GroupBy(i => (Colonne(lettres[i].X), limite is null || Colonne(lettres[i].X) == 0 || lettres[i].Y > limite)))
        {
            var zone = groupe.ToList();
            var ecartMin = double.PositiveInfinity;
            for (var a = 0; a < zone.Count; a++)
            {
                for (var b = a + 1; b < zone.Count; b++)
                {
                    var e = Math.Abs(lettres[zone[a]].Y - lettres[zone[b]].Y);
                    if (e > ToleranceLigne && e < ecartMin)
                    {
                        ecartMin = e;
                    }
                }
            }

            foreach (var i in zone)
            {
                tolerances[i] = ecartMin / 2;
            }
        }

        return tolerances;
    }

    /// <summary>Lettres auxquelles se rattache la valeur (D38) et indicateur d'égalité (ambiguïté) ; liste vide si aucune lettre de sa colonne n'est dans la fenêtre.</summary>
    private static (List<int> Indices, bool Egalite) Rattacher(MotPositionne v, List<MotPositionne> lettres, double[] tolerances)
    {
        var colonne = Colonne(v.X);
        var candidates = new List<(int Indice, double Poids)>();
        for (var i = 0; i < lettres.Count; i++)
        {
            var l = lettres[i];
            var dy = Math.Abs(l.Y - v.Y);
            var dx = Math.Max(0, Math.Max(l.X - v.XFin, v.X - l.XFin));
            if (Colonne(l.X) == colonne && dy <= FenetreY && dy < tolerances[i] && dx <= FenetreX)
            {
                candidates.Add((i, dx + (PoidsY * dy)));
            }
        }

        if (candidates.Count == 0)
        {
            return ([], false);
        }

        var minimum = candidates.Min(c => c.Poids);
        var proches = candidates.Where(c => c.Poids - minimum <= EgaliteX).Select(c => c.Indice).ToList();
        return (proches, proches.Count > 1);
    }

    /// <summary>Un seul caractère visible (un point de code, ni blanc, ni contrôle, ni format).</summary>
    private static bool EstUnCaractereVisible(string texte)
    {
        var runes = texte.Trim().EnumerateRunes().ToList();
        return runes.Count == 1 && !System.Text.Rune.IsWhiteSpace(runes[0]) && !System.Text.Rune.IsControl(runes[0])
            && System.Text.Rune.GetUnicodeCategory(runes[0]) is not UnicodeCategory.Format;
    }

    private static string? NomDePolice(string? police) => string.IsNullOrEmpty(police) ? null : police[(police.IndexOf('+', StringComparison.Ordinal) + 1)..];

    /// <summary>Police du cerfa (D37) : la plus fréquente parmi les mots de la page 2 (préfixe de sous-ensemble retiré) ; égalité ou aucune police connue → <c>null</c> (pas d'indice).</summary>
    internal static string? PoliceDuCerfa(IEnumerable<MotPositionne> page)
    {
        var comptes = page.Select(m => NomDePolice(m.Police)).Where(n => !string.IsNullOrEmpty(n)).GroupBy(n => n!, StringComparer.Ordinal).Select(g => (Nom: g.Key, N: g.Count()))
            .OrderByDescending(t => t.N).Take(2).ToList();
        return comptes.Count == 0 || (comptes.Count > 1 && comptes[0].N == comptes[1].N) ? null : comptes[0].Nom;
    }

    /// <summary>Famille d'une police (D38) : nom sans préfixe de sous-ensemble, coupé au premier « - » (« DaxPro-Medium » → « DaxPro ») ; <c>null</c> si la police est inconnue.</summary>
    internal static string? Famille(string? police)
    {
        var nom = NomDePolice(police);
        if (string.IsNullOrEmpty(nom))
        {
            return null;
        }

        var tiret = nom.IndexOf('-', StringComparison.Ordinal);
        return tiret < 0 ? nom : nom[..tiret];
    }

    /// <summary>Mot écrit dans la famille de la police du cerfa, ou dans une police dont le nom commence par <see cref="PrefixePoliceCerfa"/> : jamais une saisie ni une marque (D38).</summary>
    private static bool EstPoliceCerfa(MotPositionne m, string? familleCerfa)
    {
        var famille = Famille(m.Police);
        return famille is not null && (string.Equals(famille, familleCerfa, StringComparison.Ordinal)
            || NomDePolice(m.Police)!.StartsWith(PrefixePoliceCerfa, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Saisies (D37, D38) : mots d'un seul caractère visible écrits dans une police connue d'une autre famille que celle du cerfa ; jamais lettres de case (précédées d'une conduite) ni mots de libellé.</summary>
    private static HashSet<MotPositionne> Saisies(List<MotPositionne> page)
    {
        var cerfa = PoliceDuCerfa(page);
        var saisies = new HashSet<MotPositionne>(ReferenceEqualityComparer.Instance);
        if (cerfa is null)
        {
            return saisies;
        }

        var familleCerfa = Famille(cerfa);
        foreach (var m in page)
        {
            if (Famille(m.Police) is not null && !EstPoliceCerfa(m, familleCerfa) && EstUnCaractereVisible(m.Texte) && !EstLettre(m, page))
            {
                saisies.Add(m);
            }
        }

        return saisies;
    }

    private static bool EstPointDeConduite(string texte) => Conduites.Contains(texte.Trim(), StringComparer.Ordinal);

    private static MotPositionne? MotAGauche(MotPositionne mot, List<MotPositionne> page)
    {
        MotPositionne? gauche = null;
        foreach (var autre in page)
        {
            if (!ReferenceEquals(autre, mot) && Math.Abs(autre.Y - mot.Y) <= ToleranceConduite && autre.XFin <= mot.X + 1 && (gauche is null || autre.XFin > gauche.XFin))
            {
                gauche = autre;
            }
        }

        return gauche;
    }

    /// <summary>Lettre de case (D35, D37, D38) : majuscule (hors X) précédée d'une conduite, quelle que soit sa police.</summary>
    private static bool EstLettre(MotPositionne mot, List<MotPositionne> page)
    {
        if (mot.Texte.Length != 1 || mot.Texte[0] is < 'A' or > 'Z' || mot.Texte[0] == 'X')
        {
            return false;
        }

        // Le mot précédent sur la même ligne de base doit être une conduite : mot finissant par « .. » ou « … », ou fin d'une suite d'au moins deux points espacés (D37).
        var gauche = MotAGauche(mot, page);
        if (gauche is null)
        {
            return false;
        }

        if (EstConduite(gauche.Texte))
        {
            return true;
        }

        if (!EstPointDeConduite(gauche.Texte))
        {
            return false;
        }

        var avant = MotAGauche(gauche, page);
        return avant is not null && EstPointDeConduite(avant.Texte) && gauche.X - avant.XFin < EcartConduiteEspacee;
    }

    /// <summary>Une valeur est isolée si aucun mot de libellé ne la touche (les points de conduite, les lettres, les autres valeurs et les saisies sont ignorés) : un chiffre de libellé (« déclarant 1 ») n'en est pas une.</summary>
    private static bool EstIsolee(MotPositionne valeur, List<MotPositionne> page, List<MotPositionne> lettres, HashSet<MotPositionne> saisies) =>
        !page.Any(u => !ReferenceEquals(u, valeur) && Math.Abs(u.Y - valeur.Y) <= ToleranceValeur && u.XFin >= valeur.X - DistanceIsolement && u.X <= valeur.XFin + DistanceIsolement
            && !EstConduite(u.Texte) && !EstPointDeConduite(u.Texte) && !EstValeur(u) && !lettres.Contains(u) && !saisies.Contains(u));

    private static void LireLettre(string lettre, Nature nature, string valeur, Recueil recueil)
    {
        var code = nature == Nature.Coche ? CasesCochees.GetValueOrDefault(lettre) : NombresDePersonnes.GetValueOrDefault(lettre);
        if (code is null)
        {
            if (NonGerees.TryGetValue((lettre, nature), out var nom))
            {
                recueil.Ajouter(new Observation(nom, nom, "Lettre " + lettre + " de la rubrique " + nom[..1], string.Empty, StatutImport.Ignore, MotifLettreNonGeree));
            }

            return;
        }

        var definition = ParCode[code];
        var texte = Convertir(definition.Type, nature, valeur, recueil.Millesime);
        recueil.Ajouter(texte is null
            ? new Observation(code, code, definition.Libelle, valeur, StatutImport.Ignore, MotifIllisible)
            : new Observation(code, code, definition.Libelle, texte, StatutImport.Repris, null));
    }

    private static string? LireSituation(bool ambigue, List<string> cochees, Recueil recueil)
    {
        var definition = ParCode[Catalogue.CodeSituation];
        string? motif = null;
        if (ambigue)
        {
            motif = "signalé : appariement ambigu, situation non importée";
        }
        else if (cochees.Count > 1)
        {
            motif = "signalé : plusieurs situations cochées, situation non importée";
        }
        else if (cochees.Count == 0)
        {
            motif = "signalé : aucune situation cochée, situation non importée";
        }

        recueil.Ajouter(motif is null
            ? new Observation(Catalogue.CodeSituation, Catalogue.CodeSituation, definition.Libelle, cochees[0], StatutImport.Repris, null)
            : new Observation(Catalogue.CodeSituation, Catalogue.CodeSituation, definition.Libelle, string.Empty, StatutImport.Ignore, motif));
        return motif is null ? cochees[0] : null;
    }

    // --- Page 1 : années de naissance des déclarants (D39) -------------------------------------------------------------------------------------------

    /// <summary>Écart vertical maximal (points) entre le libellé « date de naissance » et ses saisies (D39).</summary>
    private const double FenetreDateNaissance = 4.0;

    private const string LibelleDateNaissance = "date de naissance";

    private enum EtatDate { Absente, Illisible, Lue }

    private static bool EstMotDeDate(MotPositionne m) => m.Texte.Length > 0 && m.Texte.All(c => char.IsAsciiDigit(c) || c is '/' or '.' or '-');

    /// <summary>
    /// Forme « JJ MM AAAA » (séparateurs « / », « . », « - » traités comme des espaces) des mots d'une colonne : seule l'année est rendue ; le jour et le mois sont contrôlés puis oubliés (D39, minimisation).
    /// </summary>
    private static (EtatDate Etat, string Annee) LireDate(List<MotPositionne> colonne, int millesime)
    {
        var jetons = string.Join(' ', colonne.OrderBy(m => m.X).Select(m => m.Texte)).Split([' ', '/', '.', '-'], StringSplitOptions.RemoveEmptyEntries);
        if (jetons.Length == 0)
        {
            return (EtatDate.Absente, string.Empty);
        }

        if (jetons.Length != 3 || jetons[0].Length > 2 || jetons[1].Length > 2 || jetons[2].Length != 4)
        {
            return (EtatDate.Illisible, string.Empty);
        }

        var jour = int.Parse(jetons[0], NumberStyles.None, CultureInfo.InvariantCulture);
        var mois = int.Parse(jetons[1], NumberStyles.None, CultureInfo.InvariantCulture);
        var annee = Convertir(TypeChamp.Annee, Nature.Nombre, jetons[2], millesime);
        return jour is >= 1 and <= 31 && mois is >= 1 and <= 12 && annee is not null ? (EtatDate.Lue, annee) : (EtatDate.Illisible, string.Empty);
    }

    /// <summary>0DA et 0DB (D39) : libellé « date de naissance » unique de la page 1, saisies à ± 4 points, colonne x &lt; 300 = déclarant 1 ; 0DB seulement si la situation reprise est M ou O.</summary>
    private static void LirePage1(List<MotPositionne> tries, string? situation, Recueil recueil)
    {
        var page = tries.Where(m => m.Page == 1).ToList();
        var libelles = Regrouper(page)
            .Where(l => TexteDeclaration.Cle(TexteDeclaration.Normaliser(string.Join(' ', l.OrderBy(m => m.X).Select(m => m.Texte)))).Contains(LibelleDateNaissance, StringComparison.Ordinal))
            .ToList();

        var date1 = (Etat: EtatDate.Absente, Annee: string.Empty);
        var date2 = date1;
        var libelleUnique = libelles.Count == 1;
        if (libelleUnique)
        {
            var yLibelle = (libelles[0].FirstOrDefault(m => TexteDeclaration.Cle(m.Texte) == "naissance") ?? libelles[0][0]).Y;
            var saisies = page.Where(m => EstMotDeDate(m) && Math.Abs(m.Y - yLibelle) <= FenetreDateNaissance).ToList();
            date1 = LireDate(saisies.Where(m => Colonne(m.X) == 0).ToList(), recueil.Millesime);
            date2 = LireDate(saisies.Where(m => Colonne(m.X) == 1).ToList(), recueil.Millesime);
        }

        var defA = ParCode["0DA"];
        recueil.Ajouter(date1.Etat == EtatDate.Lue
            ? new Observation("0DA", "0DA", defA.Libelle, date1.Annee, StatutImport.Repris, null)
            : new Observation("0DA", "0DA", defA.Libelle, string.Empty, StatutImport.Ignore, libelleUnique ? MotifDateAbsente : MotifDateSansLibelle));

        var defB = ParCode["0DB"];
        if (situation is null)
        {
            recueil.Ajouter(new Observation("0DB", "0DB", defB.Libelle, string.Empty, StatutImport.Ignore, MotifSituationNonReprise));
        }
        else if (situation is "M" or "O")
        {
            recueil.Ajouter(date2.Etat == EtatDate.Lue
                ? new Observation("0DB", "0DB", defB.Libelle, date2.Annee, StatutImport.Repris, null)
                : new Observation("0DB", "0DB", defB.Libelle, string.Empty, StatutImport.Ignore, libelleUnique ? MotifDateAbsente : MotifDateSansLibelle));
        }
        else if (date2.Etat != EtatDate.Absente)
        {
            // Situation C, D ou V : une date (lisible ou non) en colonne 2 est signalée, jamais importée ; aucune date : aucune ligne.
            recueil.Ajouter(new Observation("0DB", "0DB", defB.Libelle, string.Empty, StatutImport.Ignore, MotifDeclarant2HorsCouple));
        }
    }

    // --- Page 2 : années de naissance des enfants (D39) ---------------------------------------------------------------------------------------------

    private const string LibelleAnneeNaissance = "annee de naissance";

    private const string LettresCadreC = "FGHIR";

    /// <summary>
    /// Années de naissance des enfants (D39) : libellé « année de naissance » de la colonne de droite, rattaché à la lettre F, G, H, I ou R la plus proche au-dessus de lui ; saisies de 4 chiffres entre
    /// le libellé et la lettre suivante de la colonne. Jamais importées (aucun champ) : contrôlées contre la case reprise et signalées ; seul le <b>nombre</b> d'années est affiché.
    /// </summary>
    private static void ControlerAnneesEnfants(List<MotPositionne> page, List<MotPositionne> lettres, Recueil recueil)
    {
        var droite = page.Where(m => Colonne(m.X) == 1).ToList();
        var lettresDroite = lettres.Where(l => Colonne(l.X) == 1).ToList();
        var parLettre = new Dictionary<string, (int Libelles, HashSet<MotPositionne> Annees)>(StringComparer.Ordinal);
        var ordre = new List<string>();
        foreach (var ligne in Regrouper(droite))
        {
            if (!TexteDeclaration.Cle(TexteDeclaration.Normaliser(string.Join(' ', ligne.OrderBy(m => m.X).Select(m => m.Texte)))).Contains(LibelleAnneeNaissance, StringComparison.Ordinal))
            {
                continue;
            }

            var y = (ligne.FirstOrDefault(m => TexteDeclaration.Cle(m.Texte) == "naissance") ?? ligne[0]).Y;
            var lettre = lettresDroite.Where(l => l.Y > y && LettresCadreC.Contains(l.Texte, StringComparison.Ordinal)).OrderBy(l => l.Y).FirstOrDefault();
            if (lettre is null)
            {
                continue;
            }

            var suivante = lettresDroite.Where(l => l.Y < y).OrderByDescending(l => l.Y).FirstOrDefault();
            var annees = droite.Where(m => m.Y < y && (suivante is null || m.Y > suivante.Y) && m.Texte.Length == 4 && m.Texte.All(char.IsAsciiDigit)).ToList();
            if (!parLettre.TryGetValue(lettre.Texte, out var etat))
            {
                etat = (0, new HashSet<MotPositionne>(ReferenceEqualityComparer.Instance));
                ordre.Add(lettre.Texte);
            }

            etat.Annees.UnionWith(annees);
            parLettre[lettre.Texte] = (etat.Libelles + 1, etat.Annees);
        }

        foreach (var lettre in ordre)
        {
            recueil.AnneesEnfantsControlees = true;
            var (libelles, annees) = parLettre[lettre];
            var valeurCase = NombresDePersonnes.TryGetValue(lettre, out var code) && int.TryParse(recueil.ValeurReprise(code), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : (int?)null;
            if (annees.Count == 0 && (valeurCase ?? 0) == 0)
            {
                continue;
            }

            var nombre = annees.Count.ToString(CultureInfo.InvariantCulture);
            var motif = libelles == 1 && valeurCase == annees.Count ? string.Format(CultureInfo.InvariantCulture, MotifAnneesConformes, nombre) : MotifAnneesDiscordantes;
            var cle = "NaissanceEnfants/" + lettre;
            recueil.Ajouter(new Observation(cle, cle, "Années de naissance des enfants (case " + lettre + ")", nombre, StatutImport.Ignore, motif));
        }
    }

    /// <summary>Signalement générique (D35) : personnes à charge reprises, mais aucun libellé « année de naissance » rattaché à une lettre du cadre C.</summary>
    private static void SignalerAnneesEnfants(Recueil recueil)
    {
        if (recueil.AvecEnfants && !recueil.AnneesEnfantsControlees)
        {
            recueil.Ajouter(new Observation("NaissanceEnfants", "NaissanceEnfants", "Années de naissance des enfants", string.Empty, StatutImport.Ignore, "signalé : années de naissance des enfants non importées, à saisir (pas de champ dans ImpotSource)"));
        }
    }
}
