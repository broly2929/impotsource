using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace ImpotSource.Presentation.Import;

/// <summary>
/// Analyse pure du texte extrait du PDF de la déclaration (D32 ; structure attendue : <c>docs/import-declaration-pdf.md</c>, hypothèse à confirmer sur un vrai PDF). Aucune E/S,
/// aucun état : texte par page et par ligne → <see cref="ResultatAnalyse"/>. <b>Rien n'est deviné</b> : toute ligne, valeur ou rubrique non reconnue est ignorée.
/// </summary>
internal static class AnalyseDeclaration
{
    private const string MotifIllisible = "valeur illisible";
    private const string MotifCaseNonGeree = "case non gérée par ImpotSource";
    private const string MotifLettreNonGeree = "lettre non gérée par ImpotSource";
    private const string MotifSens = "sens différent d'un millésime à l'autre";
    private const string MotifRubrique = "case lue dans sa rubrique du formulaire (lettres, dates de naissance), non dans une ligne à code";
    private const string MotifDoublon = "présente plusieurs fois avec des valeurs différentes";
    private const string MotifSituations = "plusieurs situations cochées";

    /// <summary>Cases dont le sens change d'un millésime à l'autre (D32, simulateur officiel) : ignorées pour un PDF du millésime précédent.</summary>
    private static readonly HashSet<string> SensChangeant = new(StringComparer.Ordinal) { "7UD", "7UQ", "7XS", "7XT", "7XU", "7XW", "7XY", "3VH" };

    private static readonly Regex Code = new("(?<![A-Za-z0-9])[0-9][A-Z]{2}(?![A-Za-z0-9])", RegexOptions.CultureInvariant);
    private static readonly Regex Nombre = new("^([0-9]{1,3}(?: [0-9]{3})+|[0-9]+)(?: ?€)?$", RegexOptions.CultureInvariant);
    private static readonly Regex Date = new("(?<![0-9])([0-9]{1,2})[ /]([0-9]{1,2})[ /]([0-9]{4})(?![0-9])", RegexOptions.CultureInvariant);
    private static readonly Regex Deux042 = new("(?<![0-9])2042(?![0-9])", RegexOptions.CultureInvariant);
    // Titre lu ligne à ligne (jamais à travers une fin de ligne) : « declaration des revenus » suivi d'un nombre sur la même ligne, ou terminant la ligne.
    private static readonly Regex TitreAvecAnnee = new("declaration des revenus +(?<n>[0-9]+)(?![0-9])", RegexOptions.CultureInvariant);
    private static readonly Regex TitreSansAnnee = new("declaration des revenus *$", RegexOptions.CultureInvariant);
    private static readonly Regex TitreAvis = new(@"^\s*AVIS D'IMP(?:OT|OSITION)", RegexOptions.CultureInvariant | RegexOptions.Multiline);

    private static readonly Dictionary<string, DefinitionChamp> ParCode = Catalogue.Champs.ToDictionary(c => c.Code, StringComparer.Ordinal);

    /// <summary>Nombre maximal d'observations distinctes (case, valeur, statut, motif) : le catalogue compte une centaine de cases, un PDF réel en produit quelques dizaines.</summary>
    internal const int PlafondObservations = 2000;

    private sealed class TropDeCasException : Exception;

    private enum Rubrique { Aucune, EtatCivil, A, B, C, D }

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
            var motif = premiere.Code == Catalogue.CodeSituation ? MotifSituations : MotifDoublon;
            return new LigneImport(premiere.Code, premiere.Libelle, valeurs, StatutImport.Ignore, motif);
        }
    }

    internal static ResultatAnalyse Analyser(IReadOnlyList<IReadOnlyList<string>> pages, int millesime)
    {
        ArgumentNullException.ThrowIfNull(pages);
        var lignes = pages.SelectMany(p => p).Select(TexteDeclaration.Normaliser).Where(l => l.Length > 0).ToList();
        if (!lignes.Any(l => l.Any(TexteDeclaration.EstImprimable)))
        {
            return ResultatAnalyse.Echec(MotifImport.PdfSansTexte, "Ce PDF ne contient pas de texte (document scanné ou image) : il ne peut pas être importé.");
        }

        var refus = Reconnaitre(lignes, millesime, out var millesimePdf);
        if (refus is not null)
        {
            return refus;
        }

        var recueil = new Recueil(millesime, millesimePdf == millesime - 1);
        try
        {
            Lire(lignes, recueil);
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

    // --- Reconnaissance du document ------------------------------------------------------------------------------------------------------------------

    private static ResultatAnalyse? Reconnaitre(List<string> lignes, int millesime, out int millesimePdf)
    {
        millesimePdf = 0;
        if (lignes.Any(l => TitreAvis.IsMatch(TexteDeclaration.SansAccents(l))))
        {
            return ResultatAnalyse.Echec(MotifImport.AutreFormulaire,
                "Ce document est un avis d'impôt, et non la déclaration de revenus. L'import de l'avis n'est pas disponible (décision D7) : saisissez ses éléments à la main, ou importez la déclaration de revenus (formulaire 2042).");
        }

        var cles = lignes.Select(TexteDeclaration.Cle).ToList();
        var avecAnnee = Match.Empty;
        var titreSansAnnee = false;
        foreach (var cle in cles)
        {
            var m = TitreAvecAnnee.Match(cle);
            if (m.Success || TitreSansAnnee.IsMatch(cle))
            {
                avecAnnee = m;
                titreSansAnnee = !m.Success;
                break;
            }
        }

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

    // --- Lecture des lignes --------------------------------------------------------------------------------------------------------------------------

    private static void Lire(List<string> lignes, Recueil recueil)
    {
        var rubrique = Rubrique.Aucune;
        var datesLues = false;
        foreach (var ligne in lignes)
        {
            var cle = TexteDeclaration.Cle(ligne);
            rubrique = NouvelleRubrique(cle) ?? rubrique;
            var marquee = TexteDeclaration.MarquerConduite(ligne);
            var codes = Code.Matches(marquee);
            if (codes.Count > 0)
            {
                rubrique = Rubrique.Aucune;
                LireCodes(marquee, codes, recueil);
            }
            else if (rubrique == Rubrique.EtatCivil)
            {
                if (!datesLues && cle.Contains("date de naissance", StringComparison.Ordinal))
                {
                    datesLues = LireDates(marquee, recueil);
                }
            }
            else if (rubrique != Rubrique.Aucune)
            {
                LireLettres(marquee, rubrique, recueil);
            }
        }
    }

    private static Rubrique? NouvelleRubrique(string cle)
    {
        (string Mot, Rubrique Rubrique)[] titres =
        [
            ("etat civil", Rubrique.EtatCivil),
            ("situation du foyer fiscal", Rubrique.A),
            ("parent isole", Rubrique.B),
            ("personnes a charge", Rubrique.C),
            ("rattachement", Rubrique.D),
        ];
        Rubrique? trouvee = null;
        var meilleur = int.MaxValue;
        foreach (var (mot, rubrique) in titres)
        {
            var index = cle.IndexOf(mot, StringComparison.Ordinal);
            if (index >= 0 && index < meilleur)
            {
                meilleur = index;
                trouvee = rubrique;
            }
        }

        return trouvee;
    }

    // --- Cases à code --------------------------------------------------------------------------------------------------------------------------------

    private static void LireCodes(string ligne, MatchCollection codes, Recueil recueil)
    {
        for (var i = 0; i < codes.Count; i++)
        {
            var debut = codes[i].Index + codes[i].Length;
            var fin = i + 1 < codes.Count ? codes[i + 1].Index : ligne.Length;
            var conduite = ligne.IndexOf(TexteDeclaration.Conduite, debut, fin - debut);
            if (conduite >= 0)
            {
                fin = conduite;
            }

            LireCase(codes[i].Value, ligne[debut..fin].Trim(), recueil);
        }
    }

    private static void LireCase(string code, string brut, Recueil recueil)
    {
        var (nature, texte) = LireValeur(brut);
        if (nature == Nature.Absent)
        {
            return;
        }

        if (!ParCode.TryGetValue(code, out var definition))
        {
            // Code inconnu : listé seulement si la valeur ressemble à une case (X ou nombre) ; un mot (« 1ER ENFANT ») n'est pas une case.
            if (nature is Nature.Coche or Nature.Nombre)
            {
                recueil.Ajouter(new Observation(code, code, "Case non gérée", TexteDeclaration.Tronquer(brut), StatutImport.Ignore, MotifCaseNonGeree));
            }

            return;
        }

        if (definition.Section == SectionSaisie.Foyer)
        {
            recueil.Ajouter(new Observation(code + " (ligne à code)", code, definition.Libelle, TexteDeclaration.Tronquer(brut), StatutImport.Ignore, MotifRubrique));
            return;
        }

        if (recueil.AnneePrecedente && SensChangeant.Contains(code))
        {
            recueil.Ajouter(new Observation(code, code, definition.Libelle, TexteDeclaration.Tronquer(brut), StatutImport.Ignore, MotifSens));
            return;
        }

        var valeur = Convertir(definition.Type, nature, texte, recueil.Millesime);
        recueil.Ajouter(valeur is null
            ? new Observation(code, code, definition.Libelle, TexteDeclaration.Tronquer(brut), StatutImport.Ignore, MotifIllisible)
            : new Observation(code, code, definition.Libelle, valeur, StatutImport.AVerifier, null));
    }

    /// <summary>Lit le texte qui suit un code : absent (vide ou « cochez »), case cochée (« X »), nombre (euros entiers groupés par trois, « € » final facultatif) ou illisible.</summary>
    private static (Nature Nature, string Texte) LireValeur(string brut)
    {
        var t = brut.Trim();
        if (t.Length == 0 || TexteDeclaration.Cle(t).Trim('(', ')', ' ') == "cochez")
        {
            return (Nature.Absent, string.Empty);
        }

        if (t is "X" or "x")
        {
            return (Nature.Coche, t);
        }

        var m = Nombre.Match(t);
        return m.Success ? (Nature.Nombre, m.Groups[1].Value.Replace(" ", string.Empty, StringComparison.Ordinal)) : (Nature.Illisible, t);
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

    // --- Dates de naissance --------------------------------------------------------------------------------------------------------------------------

    /// <summary>Années de naissance : première date → 0DA, deuxième → 0DB, au-delà ignorées. Vrai si la ligne portait au moins une date valide.</summary>
    private static bool LireDates(string ligne, Recueil recueil)
    {
        var rang = 0;
        foreach (Match m in Date.Matches(ligne))
        {
            if (!JourMoisValides(m.Groups[1].Value, m.Groups[2].Value))
            {
                continue;
            }

            rang++;
            var annee = m.Groups[3].Value;
            if (rang > 2)
            {
                recueil.Ajouter(new Observation("Naissance", "Naissance", "Date de naissance supplémentaire", annee, StatutImport.Ignore, "date supplémentaire"));
                continue;
            }

            var code = rang == 1 ? "0DA" : "0DB";
            var libelle = ParCode[code].Libelle;
            var r = ValidationSaisie.Valider(TypeChamp.Annee, annee, recueil.Millesime);
            recueil.Ajouter(r.Erreur is null && r.Valeur is { } v
                ? new Observation(code, code, libelle, TexteDeclaration.Invariant(v), StatutImport.Repris, null)
                : new Observation(code, code, libelle, annee, StatutImport.Ignore, MotifIllisible));
        }

        return rang > 0;
    }

    private static bool JourMoisValides(string jour, string mois) =>
        int.Parse(jour, NumberStyles.None, CultureInfo.InvariantCulture) is >= 1 and <= 31 && int.Parse(mois, NumberStyles.None, CultureInfo.InvariantCulture) is >= 1 and <= 12;

    // --- Rubriques à lettres -------------------------------------------------------------------------------------------------------------------------

    private static readonly Dictionary<string, string> LettresA = new(StringComparer.Ordinal) { ["L"] = "0AL", ["P"] = "0AP", ["F"] = "0AF" };
    private static readonly Dictionary<string, string> LettresC = new(StringComparer.Ordinal) { ["F"] = "0CF", ["G"] = "0CG", ["H"] = "0CH", ["I"] = "0CI" };
    private static readonly string[] SituationsA = ["M", "O", "D", "C", "V"];
    private static readonly string[] IgnoreesA = ["B", "Y", "Z", "W", "S", "G"];
    private static readonly string[] IgnoreesC = ["R"];
    private static readonly string[] IgnoreesD = ["J", "N"];

    private static void LireLettres(string ligne, Rubrique rubrique, Recueil recueil)
    {
        var jetons = ligne.Split([' ', TexteDeclaration.Conduite], StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < jetons.Length; i++)
        {
            var lettre = jetons[i];
            if (lettre.Length != 1 || lettre[0] is < 'A' or > 'Z' || lettre[0] == 'X')
            {
                continue;
            }

            // Valeur : le jeton qui suit immédiatement la lettre (« X » ou nombre) ; « cochez », vide ou un mot : case absente.
            var suivant = i + 1 < jetons.Length ? jetons[i + 1] : string.Empty;
            var estX = suivant is "X" or "x";
            var estNombre = suivant.Length > 0 && suivant.All(char.IsAsciiDigit);
            if (!estX && !estNombre)
            {
                continue;
            }

            LireLettre(lettre, suivant, estX, rubrique, recueil);
        }
    }

    private static void LireLettre(string lettre, string valeur, bool estX, Rubrique rubrique, Recueil recueil)
    {
        string? code = rubrique switch
        {
            Rubrique.A when SituationsA.Contains(lettre) => Catalogue.CodeSituation,
            Rubrique.A when LettresA.TryGetValue(lettre, out var a) => a,
            Rubrique.B when lettre == "T" => "0BT",
            Rubrique.C when LettresC.TryGetValue(lettre, out var c) => c,
            _ => null,
        };

        if (code is null)
        {
            var ignoree = rubrique switch
            {
                Rubrique.A => IgnoreesA.Contains(lettre),
                Rubrique.C => IgnoreesC.Contains(lettre),
                Rubrique.D => IgnoreesD.Contains(lettre),
                _ => false,
            };
            if (ignoree)
            {
                var nom = rubrique.ToString().ToLowerInvariant() + "/" + lettre;
                recueil.Ajouter(new Observation(nom, nom, "Lettre " + lettre + " de la rubrique " + rubrique.ToString().ToLowerInvariant(), valeur, StatutImport.Ignore, MotifLettreNonGeree));
            }

            return;
        }

        var definition = ParCode[code];
        if (code == Catalogue.CodeSituation)
        {
            recueil.Ajouter(estX
                ? new Observation(code, code, definition.Libelle, lettre, StatutImport.Repris, null)
                : new Observation(code, code, definition.Libelle, valeur, StatutImport.Ignore, MotifIllisible));
            return;
        }

        var texte = Convertir(definition.Type, estX ? Nature.Coche : Nature.Nombre, valeur, recueil.Millesime);
        recueil.Ajouter(texte is null
            ? new Observation(code, code, definition.Libelle, valeur, StatutImport.Ignore, MotifIllisible)
            : new Observation(code, code, definition.Libelle, texte, StatutImport.Repris, null));
    }
}
