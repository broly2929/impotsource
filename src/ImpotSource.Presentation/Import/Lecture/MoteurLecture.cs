using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Lecture;

/// <summary>
/// Moteur de lecture commun des documents décrits par un <see cref="DescripteurDocument"/> (J36, D53) : reconnaissance par repères d'identité, millésime, repérage des postes par synonymes
/// normalisés, association du montant selon la règle du poste, ambiguïté, confiance déterministe, contrôles de cohérence arithmétiques. <b>Aucune règle fiscale</b>, aucune E/S, aucun état ;
/// n'utilise que <see cref="MotPositionne"/> (PdfPig reste confiné à <c>Import.Pdf</c>). <b>Rien n'est deviné</b> : poste manquant, illisible ou ambigu = aucune valeur retenue.
/// Les positions (points PDF) sont des <see cref="double"/>, comme <see cref="MotPositionne"/> ; les montants sont des <see cref="decimal"/>.
/// </summary>
internal static partial class MoteurLecture
{
    /// <summary>Au-delà de ce nombre de mots, le texte est aberrant (un PDF réel de quelques pages en compte quelques milliers).</summary>
    internal const int PlafondMots = 100_000;

    /// <summary>Nombre maximal d'occurrences de libellés repères (celui de l'analyse de la déclaration, J13).</summary>
    internal const int PlafondObservations = AnalyseDeclaration.PlafondObservations;

    /// <summary>Nombre maximal de candidats conservés pour un poste ambigu.</summary>
    private const int PlafondCandidats = 5;

    /// <summary>Écart horizontal maximal (points) entre deux mots d'un même nombre (« 42 », « 000,00 », « € ») : au-delà ce sont deux montants distincts.</summary>
    private const double EcartMaxEntreGroupes = 5.0;

    /// <summary>Nombre maximal de mots consécutifs formant un nombre (« 12 345 678,90 € » en compte quatre).</summary>
    private const int MaxMotsParMontant = 5;

    /// <summary>Glyphe sans correspondance Unicode que le repli de lecture n'a pas pu résoudre (U+FFFD, D55).</summary>
    internal const char GlypheNonResolu = '\uFFFD';

    private const string MessagePdfSansTexte = "Ce PDF ne contient pas de texte (document scanné ou image) : il ne peut pas être importé.";

    private sealed class TropDObservationsException : Exception;

    /// <summary>Lit les mots d'un document selon les descripteurs fournis (ceux du module visé, éventuellement plusieurs millésimes).</summary>
    internal static ResultatLecture Lire(IReadOnlyList<MotPositionne> mots, IReadOnlyList<DescripteurDocument> descripteurs) => Lire(mots, descripteurs, [], true);

    private static ResultatLecture Lire(IReadOnlyList<MotPositionne> mots, IReadOnlyList<DescripteurDocument> descripteurs, IReadOnlyList<int> pagesNonResolues, bool refuserSansPages)
    {
        ArgumentNullException.ThrowIfNull(mots);
        ArgumentNullException.ThrowIfNull(descripteurs);
        if (mots.Count > PlafondMots)
        {
            return ResultatLecture.Refus(MotifImport.TropDeCases, "Ce PDF contient un nombre aberrant de mots : il ne peut pas être importé.");
        }

        if (!mots.Any(m => m.Texte.Any(TexteDeclaration.EstImprimable)))
        {
            return ResultatLecture.Refus(MotifImport.PdfSansTexte, MessagePdfSansTexte);
        }

        try
        {
            return Analyser(mots, descripteurs, pagesNonResolues, refuserSansPages);
        }
        catch (TropDObservationsException)
        {
            return ResultatLecture.Refus(MotifImport.TropDeCases, "Ce PDF contient un nombre aberrant d'occurrences de libellés : il ne peut pas être importé.");
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Message fixe : ni celui de l'exception ni du texte du PDF (D29).
            return ResultatLecture.Refus(MotifImport.AnalyseImpossible, "Ce document n'a pas pu être analysé : il ne peut pas être importé.");
        }
    }

    private const string MessageGlyphesIllisibles =
        "Ce PDF écrit des chiffres avec une police dont l'application ne sait pas lire les caractères (aucune table de correspondance) : l'import automatique est impossible, saisissez les montants à la main.";

    /// <summary>
    /// Lecture d'une extraction (D55) : <b>refus</b> (<see cref="MotifImport.GlyphesIllisibles"/>, message fixe renvoyant à la saisie manuelle) si des glyphes sont restés sans correspondance sur une page
    /// concernée, sinon lecture des mots. <paramref name="pagesUtiles"/> : pages que l'appelant désigne (null : toutes les pages du document, sauf pour un descripteur à pages logiques, J37 : le document est d'abord reconnu
    /// et le refus ne porte alors que sur les <b>pages retenues</b> de la liasse, jamais sur les autres pages du PDF). Pas d'OCR (D53).
    /// </summary>
    internal static ResultatLecture Lire(ExtractionMots extraction, IReadOnlyList<DescripteurDocument> descripteurs, IReadOnlySet<int>? pagesUtiles = null)
    {
        ArgumentNullException.ThrowIfNull(extraction);
        ArgumentNullException.ThrowIfNull(descripteurs);
        if (pagesUtiles is null && descripteurs.Any(d => d.Pages.Count > 0))
        {
            return Lire(extraction.Mots, descripteurs, extraction.PagesGlyphesNonResolus, true);
        }

        if (extraction.PagesGlyphesNonResolus.Any(p => pagesUtiles is null || pagesUtiles.Contains(p)))
        {
            return ResultatLecture.Refus(MotifImport.GlyphesIllisibles, MessageGlyphesIllisibles);
        }

        // Pages utiles passées par l'appelant : elles valent pour les descripteurs sans pages ; un descripteur à pages est refusé sur ses pages retenues, quoi qu'on passe.
        return Lire(extraction.Mots, descripteurs, extraction.PagesGlyphesNonResolus, false);
    }

    private static ResultatLecture Analyser(IReadOnlyList<MotPositionne> mots, IReadOnlyList<DescripteurDocument> descripteurs, IReadOnlyList<int> pagesNonResolues, bool refuserSansPages)
    {
        // Ordre de lecture (D35) : page, haut de page d'abord, puis de gauche à droite ; regroupement en lignes à la tolérance de D35.
        var tries = mots.OrderBy(m => m.Page).ThenByDescending(m => m.Y).ThenBy(m => m.X).ToList();
        var lignes = AnalyseDeclaration.Regrouper(tries).Select(LigneLue.Construire).OfType<LigneLue>().ToList();

        var reconnus = new List<(DescripteurDocument Descripteur, Dictionary<string, int> Pages)>();
        DescripteurDocument? partiel = null;
        DescripteurDocument? doublon = null;
        var partielEntamee = false;
        foreach (var d in descripteurs)
        {
            var (etat, pages) = Identifier(d, lignes);
            switch (etat)
            {
                case Identification.Complete:
                    reconnus.Add((d, pages));
                    break;
                case Identification.Doublon:
                    doublon ??= d;
                    break;
                case Identification.Partielle:
                    partiel ??= d;
                    // J40 : format « présent » seulement si une de ses pages obligatoires est reconnue en entier (un mot commun comme « Terrains » ne suffit pas).
                    partielEntamee |= d.Pages.Any(p => !p.Facultative && pages.ContainsKey(p.Id));
                    break;
            }
        }

        if (reconnus.Count > 1)
        {
            return ResultatLecture.Refus(MotifImport.DocumentNonReconnu, "Document non reconnu : plusieurs formats connus correspondent, aucun n'est choisi au hasard.");
        }

        if (reconnus.Count == 0)
        {
            if (doublon is not null)
            {
                return ResultatLecture.RefusFormatPresent(MotifImport.DocumentNonReconnu, $"Document non reconnu : une page du format « {doublon.Id} » apparaît plusieurs fois, aucune n'est choisie au hasard.");
            }

            return partiel is null
                ? ResultatLecture.Refus(MotifImport.DocumentNonReconnu, "Document non reconnu : aucun format connu ne correspond à ce PDF.")
                : ResultatLecture.Refus(MotifImport.RepereIdentiteManquant, $"Document non reconnu : au moins un repère d'identité du format « {partiel.Id} » est manquant.", partielEntamee);
        }

        var (descripteur, retenues) = reconnus[0];

        // D55 : le refus des glyphes sans correspondance ne porte que sur les pages retenues d'un descripteur à pages (les autres pages du PDF, propres à un cabinet, sont ignorées) ; tout le document sinon.
        // J53 : une page qui tolère les glyphes non résolus hors des lignes lues n'est pas refusée ici : le contrôle se fait après la lecture, sur les lignes effectivement lues (LirePostes).
        if (pagesNonResolues.Any(p => descripteur.Pages.Count == 0 ? refuserSansPages : retenues.Any(kv => kv.Value == p && !descripteur.Pages.First(x => x.Id == kv.Key).TolereGlyphesHorsLignesLues)))
        {
            return ResultatLecture.Refus(MotifImport.GlyphesIllisibles, MessageGlyphesIllisibles);
        }

        var fautive = descripteur.Millesime.Verifications.FirstOrDefault(v => !VerificationConforme(v, LignesDeLaPage(v.Page, retenues, lignes)));
        if (fautive is not null)
        {
            return ResultatLecture.Refus(
                MotifImport.MillesimeDifferent,
                descripteur.Pages.Count == 0
                    ? $"Ce document n'est pas du millésime attendu (année {descripteur.Millesime.AnneeLue.ToString(CultureInfo.InvariantCulture)}), ou son année est illisible."
                    : $"Ce document n'est pas du millésime attendu (revenus {descripteur.Millesime.AnneeRevenus.ToString(CultureInfo.InvariantCulture)} : édition du formulaire et année de clôture de l'exercice), ou son année est illisible.",
                AnneeObservee(fautive, LignesDeLaPage(fautive.Page, retenues, lignes)));
        }

        return LirePostes(descripteur, lignes, retenues, pagesNonResolues);
    }

    // --- Pages logiques --------------------------------------------------------------------------------------------------------------------------

    private enum Identification { Aucune, Partielle, Complete, Doublon }

    /// <summary>Valeur retenue pour une page facultative présente en plusieurs exemplaires (les numéros de page commencent à 1).</summary>
    private const int PageAmbigue = 0;

    /// <summary>
    /// Identité d'un document : repères du document tous présents ; pour chaque page logique, la page physique retenue est celle où <b>tous</b> ses repères sont (exactement une : aucune est un repère manquant, plusieurs
    /// est un refus). Descripteur sans pages : tous les repères du document, comme en J36. Repère partiel : au moins un repère vu sans que l'identité soit complète.
    /// </summary>
    private static (Identification Etat, Dictionary<string, int> Pages) Identifier(DescripteurDocument d, List<LigneLue> lignes)
    {
        var pages = new Dictionary<string, int>(StringComparer.Ordinal);
        bool Present(IEnumerable<LigneLue> ls, string repere) => ls.Any(l => Trouver(l, Cible(repere)).Count > 0);

        // J40 : repère « ligne entière » : le libellé normalisé de la ligne (ponctuation finale ignorée) est exactement le repère.
        bool LigneEntiere(IEnumerable<LigneLue> ls, string repere) => ls.Any(l => LibelleEgal(LibelleDeLigne(l.Jetons), Cible(repere)));

        var presents = d.ReperesIdentite.Count(r => Present(lignes, r));
        var complet = presents == d.ReperesIdentite.Count;
        var vu = presents > 0;
        var doublon = false;
        var parPage = lignes.GroupBy(l => l.Page).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var logique in d.Pages)
        {
            // J53 : une page identifiée par sa structure (grille de nombres sans intitulé) doit en plus porter la grille.
            var grille = logique.Grille is null ? null : d.Grilles.First(g => g.Id == logique.Grille);
            var trouvees = parPage.Where(kv => logique.ReperesIdentite.All(r => Present(kv.Value, r)) && logique.ReperesLigneEntiere.All(r => LigneEntiere(kv.Value, r)) && (grille is null || GrilleLue.Reconnue(grille, kv.Value))).Select(kv => kv.Key).Order().ToList();
            if (logique.SuitDe is { } suivie)
            {
                // J40 : seule la page qui suit immédiatement la page retenue de la page logique suivie peut être retenue ; celle-ci absente ou ambiguë, aucune ne l'est.
                trouvees = pages.TryGetValue(suivie, out var numero) && numero != PageAmbigue ? trouvees.Where(n => n == numero + 1).ToList() : [];
            }

            if (logique.Facultative)
            {
                // J38 : une page facultative n'entre jamais dans l'identité du document ; absente, ses postes sont « non trouvés » ; en plusieurs exemplaires (0), inutilisable, jamais un refus.
                if (trouvees.Count == 1)
                {
                    pages[logique.Id] = trouvees[0];
                }
                else if (trouvees.Count > 1)
                {
                    pages[logique.Id] = PageAmbigue;
                }

                continue;
            }

            vu |= logique.ReperesIdentite.Any(r => Present(lignes, r)) || logique.ReperesLigneEntiere.Any(r => LigneEntiere(lignes, r)) || (grille is not null && parPage.Values.Any(ls => GrilleLue.Reconnue(grille, ls)));
            switch (trouvees.Count)
            {
                case 0:
                    complet = false;
                    break;
                case 1:
                    pages[logique.Id] = trouvees[0];
                    break;
                default:
                    doublon = true;
                    break;
            }
        }

        if (complet && !doublon)
        {
            return (Identification.Complete, pages);
        }

        if (complet)
        {
            return (Identification.Doublon, pages);
        }

        return (vu ? Identification.Partielle : Identification.Aucune, pages);
    }

    /// <summary>Lignes d'une page logique retenue ; toutes les lignes du document si la vérification n'est pas rattachée à une page.</summary>
    private static List<LigneLue> LignesDeLaPage(string? page, Dictionary<string, int> retenues, List<LigneLue> lignes) =>
        page is null ? lignes : lignes.Where(l => l.Page == retenues[page]).ToList();

    // --- Repérage --------------------------------------------------------------------------------------------------------------------------------

    /// <summary>Libellé normalisé découpé en mots : la forme comparée aux jetons d'une ligne.</summary>
    private static string[] Cible(string libelle) => Normalisation.Libelle(libelle).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Positions de début des occurrences de <paramref name="cible"/> dans la ligne (jetons entiers consécutifs ; ponctuation finale ignorée sur le dernier).</summary>
    private static List<int> Trouver(LigneLue ligne, string[] cible)
    {
        var positions = new List<int>();
        for (var i = 0; i + cible.Length <= ligne.Jetons.Count; i++)
        {
            if (Correspond(ligne.Jetons, i, cible))
            {
                positions.Add(i);
            }
        }

        return positions;
    }

    private static bool Correspond(IReadOnlyList<Jeton> jetons, int debut, string[] cible)
    {
        if (cible.Length == 0 || debut + cible.Length > jetons.Count)
        {
            return false;
        }

        for (var t = 0; t < cible.Length; t++)
        {
            var norm = jetons[debut + t].Norm;
            if (t == cible.Length - 1)
            {
                norm = Normalisation.SansPonctuationFinale(norm);
            }

            if (!string.Equals(norm, cible[t], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Hauteur maximale par défaut (points) entre le libellé d'un millésime et la ligne qui porte son année quand elle est « sous le libellé » : le libellé et la date d'une 2033-B sont à environ 7 points l'un de l'autre.
    /// Un descripteur peut la remplacer (<see cref="VerificationMillesime.HauteurMax"/>, J40 : en-tête de colonne d'un bilan de cabinet, date à 13 points).
    /// </summary>
    private const double HauteurMaxSousLibelle = 12.0;

    /// <summary>Marge horizontale (points) de chaque côté du libellé dans laquelle l'année « sous le libellé » doit se trouver.</summary>
    private const double MargeSousLibelle = 30.0;

    /// <summary>
    /// Une vérification du millésime : le premier libellé porteur de l'année qui est suivi d'un jeton à chiffres décide. Sur la ligne du libellé (à sa droite), ou sous lui (ligne la plus haute des lignes situées à au plus
    /// <see cref="HauteurMaxSousLibelle"/> points sous le libellé dont un jeton à chiffres recouvre l'étendue du libellé à <see cref="MargeSousLibelle"/> points près). Ce jeton doit être exactement l'année attendue (quatre
    /// chiffres, ponctuation finale tolérée) ou une date « jj/mm/aaaa » valide dont l'année est l'année attendue. Libellé introuvable ou année illisible : non conforme.
    /// </summary>
    private static bool VerificationConforme(VerificationMillesime verification, List<LigneLue> lignes) =>
        string.Equals(LireAnnee(verification, lignes), verification.AnneeLue.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

    /// <summary>Année (quatre chiffres) lue pour une vérification, nulle si le libellé est introuvable ou n'est suivi d'aucun jeton à chiffres ; vide si le jeton n'est pas une année valide.</summary>
    private static string? LireAnnee(VerificationMillesime verification, List<LigneLue> toutes)
    {
        var cible = Cible(verification.Libelle);
        var lignes = SousLAncre(verification, toutes);
        foreach (var ligne in lignes)
        {
            foreach (var debut in Trouver(ligne, cible))
            {
                var suivant = verification.Emplacement == EmplacementAnnee.MemeLigne
                    ? ligne.Jetons.Skip(debut + cible.Length).FirstOrDefault(j => j.Norm.Any(char.IsAsciiDigit))
                    : JetonSousLibelle(ligne, debut, cible.Length, lignes, verification.HauteurMax is { } h ? (double)h : HauteurMaxSousLibelle);
                if (suivant is not null)
                {
                    return AnneeDe(Normalisation.SansPonctuationFinale(suivant.Norm), verification.Forme);
                }
            }
        }

        return null;
    }

    /// <summary>Lignes cherchées pour le libellé de l'année : toutes sans ancrage ; avec ancrage (J53), celles situées plus bas que la ligne la plus haute qui porte le libellé d'ancrage (aucune si l'ancrage est introuvable).</summary>
    private static List<LigneLue> SousLAncre(VerificationMillesime verification, List<LigneLue> lignes)
    {
        if (verification.Apres is null)
        {
            return lignes;
        }

        var ancre = Cible(verification.Apres);
        var ancres = lignes.Where(l => Trouver(l, ancre).Count > 0).ToList();
        return ancres.Count == 0 ? [] : lignes.Where(l => l.Page == ancres[0].Page && l.Y < ancres.Where(a => a.Page == l.Page).Max(a => a.Y)).ToList();
    }

    /// <summary>Année lue, pour un message de refus (J38) : entier de quatre chiffres, nul si elle est illisible.</summary>
    private static int? AnneeObservee(VerificationMillesime verification, List<LigneLue> lignes) =>
        LireAnnee(verification, lignes) is { Length: 4 } lue && lue.All(char.IsAsciiDigit) ? int.Parse(lue, NumberStyles.None, CultureInfo.InvariantCulture) : null;

    private static Jeton? JetonSousLibelle(LigneLue ligne, int debut, int longueur, List<LigneLue> lignes, double hauteurMax)
    {
        var x0 = ligne.Jetons[debut].Mot.X - MargeSousLibelle;
        var x1 = ligne.Jetons[debut + longueur - 1].Mot.XFin + MargeSousLibelle;
        foreach (var dessous in lignes.Where(l => l.Page == ligne.Page && l.Y < ligne.Y && ligne.Y - l.Y <= hauteurMax).OrderByDescending(l => l.Y))
        {
            var jeton = dessous.Jetons.FirstOrDefault(j => j.Norm.Any(char.IsAsciiDigit) && j.Mot.XFin >= x0 && j.Mot.X <= x1);
            if (jeton is not null)
            {
                return jeton;
            }
        }

        return null;
    }

    /// <summary>Année lue dans un jeton : le jeton lui-même (quatre chiffres) ou l'année d'une date « jj/mm/aaaa » valide ; vide sinon.</summary>
    private static string AnneeDe(string jeton, FormeAnnee forme)
    {
        if (forme == FormeAnnee.Annee)
        {
            return jeton;
        }

        return jeton.Length == 10 && DateOnly.TryParseExact(jeton, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date.Year.ToString(CultureInfo.InvariantCulture)
            : string.Empty;
    }


    // --- Lecture des nombres ---------------------------------------------------------------------------------------------------------------------

    /// <summary>Premier nombre à partir d'un indice : ses jetons, sa lisibilité, sa valeur et son étendue horizontale.</summary>
    private sealed record MontantTrouve(bool Lisible, decimal Valeur, int Debut, int Fin, double X, double XFin, double Y, string Texte = "");

    /// <summary>
    /// Premier jeton à chiffres à partir de <paramref name="depuis"/> : les jetons sans chiffre (points de conduite, « : », « € », texte) sont passés ; le nombre est la plus longue suite de
    /// jetons contigus (écart ≤ <see cref="EcartMaxEntreGroupes"/>) que <see cref="LectureMontant"/> lit ; un jeton à chiffres qu'aucune suite ne rend lisible est un montant illisible.
    /// Un renvoi « (n) » (<see cref="EstRenvoi"/>) n'est jamais un montant : il est passé comme un jeton sans chiffre.
    /// </summary>
    private static MontantTrouve? ProchainMontant(IReadOnlyList<Jeton> jetons, int depuis)
    {
        for (var i = depuis; i < jetons.Count; i++)
        {
            if (jetons[i].Norm.Contains(GlypheNonResolu, StringComparison.Ordinal))
            {
                // D55 : un mot dont un glyphe n'a pas de correspondance n'est jamais passé comme un jeton sans chiffre (un montant lisible plus loin ne serait pas le bon) : montant illisible.
                return new MontantTrouve(false, 0m, i, i, jetons[i].Mot.X, jetons[i].Mot.XFin, jetons[i].Mot.Y);
            }

            if (!jetons[i].Norm.Any(char.IsAsciiDigit) || EstRenvoi(jetons[i].Norm))
            {
                continue;
            }

            for (var longueur = Math.Min(MaxMotsParMontant, jetons.Count - i); longueur >= 1; longueur--)
            {
                if (!Contigus(jetons, i, longueur))
                {
                    continue;
                }

                var texte = string.Join(' ', jetons.Skip(i).Take(longueur).Select(j => j.Norm));
                if (LectureMontant.TryLire(texte, out var valeur))
                {
                    var fin = i + longueur;
                    if (fin < jetons.Count && jetons[fin].Norm.Contains(GlypheNonResolu, StringComparison.Ordinal) && Contigus(jetons, fin - 1, 2))
                    {
                        // Un mot non résolu collé au nombre en est peut-être la suite : le nombre lu n'est peut-être que son début.
                        return new MontantTrouve(false, 0m, i, fin, jetons[i].Mot.X, jetons[fin].Mot.XFin, jetons[i].Mot.Y);
                    }

                    return new MontantTrouve(true, valeur, i, i + longueur - 1, jetons[i].Mot.X, jetons[i + longueur - 1].Mot.XFin, jetons[i].Mot.Y, texte);
                }
            }

            return new MontantTrouve(false, 0m, i, i, jetons[i].Mot.X, jetons[i].Mot.XFin, jetons[i].Mot.Y);
        }

        return null;
    }

    /// <summary>
    /// Renvoi de note « (1) », « (12) » : parenthèses autour d'entiers seuls, sans séparateur de milliers ni décimales. Jamais un montant, même si <see cref="LectureMontant"/> lit « (12) » comme −12
    /// (la forme comptable d'un négatif, « (1 234) » ou « (12,50) », reste lue : espace de groupe ou décimales).
    /// </summary>
    private static bool EstRenvoi(string norm) =>
        norm.Length >= 3 && norm[0] == '(' && norm[^1] == ')' && norm.AsSpan(1, norm.Length - 2).IndexOfAnyExceptInRange('0', '9') < 0;

    private static bool Contigus(IReadOnlyList<Jeton> jetons, int debut, int longueur)
    {
        for (var k = debut + 1; k < debut + longueur; k++)
        {
            var precedent = jetons[k - 1].Mot;
            var courant = jetons[k].Mot;
            if (!ReferenceEquals(precedent, courant) && courant.X - precedent.XFin > EcartMaxEntreGroupes)
            {
                return false;
            }
        }

        return true;
    }
}
