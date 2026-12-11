using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Bilan;

/// <summary>
/// Adaptateur de lecture du bilan LMNP (J40, étape 1, D59) : le module Location meublée a deux descripteurs, la liasse 2033 (<c>liasse-2033-…</c>) et les pages de bilan et de compte de résultat d'un cabinet (<c>bilan-cabinet-…</c>).
/// Le moteur de lecture refuse un document que plusieurs descripteurs reconnaissent ; l'adaptateur lit donc chaque descripteur <b>séparément</b> et choisit sans ambiguïté : liasse seule (comportement de J37, inchangé), liasse et cabinet
/// (le document reste celui de la liasse, seule source des valeurs applicables, D56 ; les valeurs du cabinet s'y ajoutent en lignes de contrôle seul, identifiants préfixés, avec des contrôles croisés), cabinet seul, ou aucun des deux
/// (refus à phrase fixe). Pages du cabinet présentes mais refusées avec une liasse lue : la liasse seule et un rappel ; sans liasse : le refus du cabinet avec son motif. La période de la page de garde est exposée (dotation d'une année pleine, étape 2).
/// Aucune règle fiscale : les contrôles croisés ne font que comparer deux lectures, ne sont jamais enregistrés et ne rétrogradent aucune valeur de la liasse. N'applique rien au module : avec une liasse toute valeur du cabinet est de contrôle seul ;
/// sans liasse, trois valeurs du cabinet portent un champ cible (J40, étape 2), appliqué sous conditions par <c>CibleImportLmnp</c>.
/// </summary>
internal static class LectureBilanLmnp
{
    /// <summary>Préfixe des identifiants des postes du cabinet dans un document de liasse (jamais applicables).</summary>
    internal const string PrefixeCabinet = "cabinet-";

    internal const string MessageAucunDocument = TextesBilanLmnp.AucunDocument;

    /// <summary>Écart toléré (euros) d'un contrôle croisé : la liasse est sans centimes, son arrondi (ou sa troncature) n'est pas dit ; V191.</summary>
    internal const decimal ToleranceCroisee = 1m;

    private const string FamilleLiasse = "liasse-2033-";
    private const string FamilleCabinet = "bilan-cabinet-";
    private const string PageGarde = "garde";

    private static bool EstLiasse(DescripteurDocument d) => d.Id.StartsWith(FamilleLiasse, StringComparison.Ordinal);

    private static bool EstCabinet(DescripteurDocument d) => d.Id.StartsWith(FamilleCabinet, StringComparison.Ordinal);

    /// <summary>Vrai si le document lu est celui des pages du cabinet seules (sans liasse) : seul cas où ses valeurs ont un champ cible (J40, étape 2) ; avec une liasse, le document est celui de la liasse.</summary>
    internal static bool EstDocumentCabinet(DocumentLu document) => EstCabinet(document.Descripteur);

    /// <summary>Vrai si les descripteurs sont exactement ceux du module Location meublée (liasse 2033 et bilan de cabinet) : seuls ceux-là passent par cet adaptateur.</summary>
    internal static bool Concerne(IReadOnlyList<DescripteurDocument> descripteurs) =>
        descripteurs.Count > 0 && descripteurs.All(d => d.Module == ModuleCible.LocationMeublee && (EstLiasse(d) || EstCabinet(d))) && descripteurs.Any(EstLiasse) && descripteurs.Any(EstCabinet);

    internal static ResultatLecture LireDocument(ExtractionMots extraction, IReadOnlyList<DescripteurDocument> descripteurs)
    {
        ArgumentNullException.ThrowIfNull(extraction);
        ArgumentNullException.ThrowIfNull(descripteurs);
        var liasse = MoteurLecture.Lire(extraction, [.. descripteurs.Where(EstLiasse)]);
        var cabinet = LireCabinet(extraction, [.. descripteurs.Where(EstCabinet)]);

        // Refus généraux (pas de texte, plafond, analyse impossible) : les mêmes pour les deux lectures, rendus tels quels.
        if (!liasse.EstReconnu && liasse.Motif is MotifImport.PdfSansTexte or MotifImport.TropDeCases or MotifImport.AnalyseImpossible)
        {
            return liasse;
        }

        if (liasse.EstReconnu)
        {
            // J53 (étape 3) : des montants du cabinet rendus « ? » (caractères rejetés) : rien n'est deviné ; une phrase fixe remplace les contrôles croisés, les valeurs de la liasse sont inchangées.
            if (cabinet.EstReconnu ? MontantsIllisibles(extraction, cabinet.Document!) : AucuneValeurAvecCaracteresRejetes(extraction, cabinet))
            {
                return ResultatLecture.Reussi(liasse.Document! with { Rappels = [.. liasse.Document!.Rappels, TextesBilanLmnp.RappelMontantsIllisibles] });
            }

            if (cabinet.EstReconnu)
            {
                return ResultatLecture.Reussi(Combiner(liasse.Document!, cabinet.Document!));
            }

            return EstAbsent(cabinet)
                ? liasse
                : ResultatLecture.Reussi(liasse.Document! with { Rappels = [TextesBilanLmnp.RappelCabinetNonLu(MotifDeRefus(cabinet, descripteurs))] });
        }

        // Liasse présente mais refusée (millésime, chiffres illisibles…) : refusée telle quelle (comportement de J37), le cabinet ne la remplace jamais.
        if (!EstAbsent(liasse))
        {
            return liasse;
        }

        if (cabinet.EstReconnu)
        {
            return cabinet;
        }

        if (AucuneValeurAvecCaracteresRejetes(extraction, cabinet))
        {
            return ResultatLecture.Refus(MotifImport.GlyphesIllisibles, TextesBilanLmnp.RefusMontantsIllisibles);
        }

        return cabinet.Motif is MotifImport.DocumentNonReconnu or MotifImport.RepereIdentiteManquant ? ResultatLecture.Refus(MotifImport.DocumentNonReconnu, MessageAucunDocument) : cabinet;
    }

    /// <summary>
    /// Document absent : aucun repère du format n'est présent. Un format présent mais partiel (page manquante) ou en double (une page deux fois) n'est <b>pas</b> absent : la liasse refusée n'est jamais remplacée par le cabinet,
    /// et des pages de cabinet partielles ou en double ne sont pas ignorées en silence (rappel).
    /// </summary>
    private static bool EstAbsent(ResultatLecture r) => !r.EstReconnu && !r.FormatPresent && r.Motif is MotifImport.DocumentNonReconnu or MotifImport.RepereIdentiteManquant;

    /// <summary>
    /// J53 (étape 3) : les montants d'une page retenue du cabinet sont illisibles si cette page porte des caractères rejetés (rendus « ? » dans l'empreinte) <b>et</b> qu'aucune de ses valeurs n'a été lue. Un caractère rejeté isolé
    /// sur une page dont les montants sont lus ne compte pas. Seules comptent les pages dotées de postes (pas la page de garde). Aucune correspondance « zone privée vers chiffres » n'est tentée.
    /// </summary>
    private static bool MontantsIllisibles(ExtractionMots extraction, DocumentLu cabinet)
    {
        if (extraction.PagesCaracteresRejetes is not { Count: > 0 } rejetees)
        {
            return false;
        }

        foreach (var page in cabinet.Descripteur.Pages)
        {
            if (cabinet.PagesRetenues.TryGetValue(page.Id, out var numero) && rejetees.Contains(numero)
                && cabinet.Descripteur.Postes.Any(p => p.Page == page.Id) && !cabinet.Valeurs.Any(v => v.Page == numero && v.Valeur is not null)
                && JetonMontantRejete(extraction, numero))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Jeton d'un montant dont des caractères sont rejetés : un mot de la page (de toutes les pages si <paramref name="page"/> est nul) sans aucune lettre, d'au moins deux caractères, dont au moins un est rejeté (hors U+FFFD).
    /// Un caractère rejeté isolé (jeton d'un seul caractère : « ® », « ☐ ») ou collé à un libellé (jeton portant des lettres) n'est pas à l'endroit d'un montant et ne compte pas. Limite : un montant d'un seul chiffre rejeté, seul
    /// dans son jeton, n'est pas reconnu (D59, V242).
    /// </summary>
    private static bool JetonMontantRejete(ExtractionMots extraction, int? page) =>
        extraction.Mots.Any(m => (page is null || m.Page == page) && m.Texte.EnumerateRunes().Count() >= 2 && !m.Texte.Any(char.IsLetter)
            && m.Texte.EnumerateRunes().Any(r => r.Value != 0xFFFD && AnonymiseurEmpreinte.EstRejete(r)));

    /// <summary>Pages du cabinet reconnues sans aucune valeur lue (« aucune valeur reconnue ») alors que le PDF porte des caractères rejetés : les montants sont illisibles (même constat que <see cref="MontantsIllisibles"/>).</summary>
    private static bool AucuneValeurAvecCaracteresRejetes(ExtractionMots extraction, ResultatLecture cabinet) =>
        !cabinet.EstReconnu && cabinet.Motif == MotifImport.AucuneValeurReconnue && extraction.PagesCaracteresRejetes is { Count: > 0 } && JetonMontantRejete(extraction, null);

    private static string MotifDeRefus(ResultatLecture cabinet, IReadOnlyList<DescripteurDocument> descripteurs) => cabinet.Motif switch
    {
        MotifImport.GlyphesIllisibles => TextesBilanLmnp.MotifGlyphes,
        MotifImport.MillesimeDifferent => TextesBilanLmnp.MotifMillesime(AnneeAttendue(descripteurs)),
        MotifImport.AucuneValeurReconnue => TextesBilanLmnp.MotifAucuneValeur,
        MotifImport.DocumentNonReconnu or MotifImport.RepereIdentiteManquant => TextesBilanLmnp.MotifIncomplet,
        _ => TextesBilanLmnp.MotifIllisible,
    };

    private static int AnneeAttendue(IReadOnlyList<DescripteurDocument> descripteurs) => descripteurs.Where(EstCabinet).Max(d => d.Millesime.AnneeLue);

    // --- Pages du cabinet --------------------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Lecture des pages du cabinet : le moteur, puis la page de garde. Si la page de garde est retenue et que la date de fin de son exercice est lue, son année doit être celle du bilan (l'année de clôture acceptée) : sinon refus
    /// « millésime » sans lecture partielle. Garde absente, ambiguë ou illisible : acceptée, période non lue. Le refus « millésime » porte une phrase propre au bilan (le moteur parle d'une édition de formulaire).
    /// </summary>
    private static ResultatLecture LireCabinet(ExtractionMots extraction, IReadOnlyList<DescripteurDocument> descripteurs)
    {
        var lecture = MoteurLecture.Lire(extraction, descripteurs);
        var attendue = AnneeAttendue(descripteurs);
        if (!lecture.EstReconnu)
        {
            return lecture.Motif == MotifImport.MillesimeDifferent
                ? ResultatLecture.Refus(MotifImport.MillesimeDifferent, lecture.AnneeLue is { } lue ? TextesBilanLmnp.RefusMillesimeLu(attendue, lue) : TextesBilanLmnp.RefusMillesimeIllisible(attendue), lecture.AnneeLue)
                : lecture;
        }

        var document = lecture.Document!;
        var (periode, anneeDeFin) = LirePeriode(extraction, document);
        if (anneeDeFin is { } fin && fin != attendue)
        {
            return ResultatLecture.Refus(MotifImport.MillesimeDifferent, TextesBilanLmnp.RefusMillesimeLu(attendue, fin), fin);
        }

        // Étape 2 : seul, le cabinet garde les champs cibles de son descripteur (trois valeurs applicables, toujours « à vérifier ») ; avec une liasse, Combiner les retire (contrôle seul).
        return ResultatLecture.Reussi(document with { PeriodeCabinet = periode });
    }

    /// <summary>
    /// Période de la page de garde retenue : une seule occurrence de « Exercice du jj/mm/aaaa au jj/mm/aaaa » dans la page ; année de la date de fin si elle est lisible ; période civile de douze mois si les deux dates sont lisibles
    /// et vont du 1er janvier au 31 décembre de la même année, autre période si elles sont lisibles et ordonnées ; sinon non lue.
    /// </summary>
    private static (PeriodeExercice Periode, int? AnneeDeFin) LirePeriode(ExtractionMots extraction, DocumentLu cabinet)
    {
        if (!cabinet.PagesRetenues.TryGetValue(PageGarde, out var page))
        {
            return (PeriodeExercice.NonLue, null);
        }

        var mots = extraction.Mots.Where(m => m.Page == page).OrderByDescending(m => m.Y).ThenBy(m => m.X).ToList();
        var occurrences = new List<(DateOnly? Debut, DateOnly? Fin)>();
        foreach (var ligne in AnalyseDeclaration.Regrouper(mots).Select(LigneLue.Construire).OfType<LigneLue>())
        {
            var jetons = ligne.Jetons.Select(j => Normalisation.SansPonctuationFinale(j.Norm)).ToList();
            for (var i = 0; i + 4 < jetons.Count; i++)
            {
                if (jetons[i] == "exercice" && jetons[i + 1] == "du" && jetons[i + 3] == "au")
                {
                    occurrences.Add((Date(jetons[i + 2]), Date(jetons[i + 4])));
                }
            }
        }

        if (occurrences.Count != 1)
        {
            return (PeriodeExercice.NonLue, null);
        }

        var (debut, fin) = occurrences[0];
        if (fin is not { } dateDeFin)
        {
            return (PeriodeExercice.NonLue, null);
        }

        if (debut is not { } dateDeDebut || dateDeDebut > dateDeFin)
        {
            return (PeriodeExercice.NonLue, dateDeFin.Year);
        }

        var civile = dateDeDebut.Year == dateDeFin.Year && dateDeDebut is { Month: 1, Day: 1 } && dateDeFin is { Month: 12, Day: 31 };
        return (civile ? PeriodeExercice.CivileDouzeMois : PeriodeExercice.Autre, dateDeFin.Year);
    }

    private static DateOnly? Date(string jeton) =>
        DateOnly.TryParseExact(jeton, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    // --- Liasse et cabinet --------------------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Document de la liasse, complété par les valeurs et le contrôle du cabinet en lignes de contrôle seul (identifiants et postes préfixés, aucun champ cible) et par les contrôles croisés. Les valeurs de la liasse sont inchangées.
    /// </summary>
    private static DocumentLu Combiner(DocumentLu liasse, DocumentLu cabinet)
    {
        var postes = cabinet.Descripteur.Postes.Select(p => p with { Id = PrefixeCabinet + p.Id, ChampCible = null, LibellePoste = TextesBilanLmnp.PrefixeLibellePoste + p.LibellePoste }).ToList();
        var valeurs = cabinet.Valeurs.Select(v => v with { PosteId = PrefixeCabinet + v.PosteId, ChampCible = null }).ToList();
        var controles = cabinet.Controles.Select(c => c with
        {
            Id = PrefixeCabinet + c.Id,
            Total = c.Total with { PosteId = PrefixeCabinet + c.Total.PosteId },
            Termes = [.. c.Termes.Select(t => t with { PosteId = PrefixeCabinet + t.PosteId })],
        }).ToList();
        return liasse with
        {
            Descripteur = liasse.Descripteur with { Postes = [.. liasse.Descripteur.Postes, .. postes] },
            Valeurs = [.. liasse.Valeurs, .. valeurs],
            Controles = [.. liasse.Controles, .. controles],
            ControlesCroises = Croiser(liasse, cabinet),
            PeriodeCabinet = cabinet.PeriodeCabinet,
        };
    }

    private static decimal? Valeur(DocumentLu document, string poste) => document.Valeurs.FirstOrDefault(v => v.PosteId == poste)?.Valeur;

    /// <summary>Les quatre contrôles croisés : résultat de l'exercice et ligne 310 (égalité attendue) ; produits, charges et dotations et lignes 232, 264 et 254 (égalité « en principe » : les classements peuvent différer).</summary>
    private static List<ControleCroise> Croiser(DocumentLu liasse, DocumentLu cabinet) =>
    [
        Croisement(cabinet, liasse, "resultat-310", "resultat-exercice", "b-310", TextesBilanLmnp.IntituleResultat, TextesBilanLmnp.TermeCabinetResultat, TextesBilanLmnp.TermeLiasseResultat, false),
        Croisement(cabinet, liasse, "produits-232", "total-produits-exploitation", "b-232", TextesBilanLmnp.IntituleProduits, TextesBilanLmnp.TermeCabinetProduits, TextesBilanLmnp.TermeLiasseProduits, true),
        Croisement(cabinet, liasse, "charges-264", "total-charges-exploitation", "b-264", TextesBilanLmnp.IntituleCharges, TextesBilanLmnp.TermeCabinetCharges, TextesBilanLmnp.TermeLiasseCharges, true),
        Croisement(cabinet, liasse, "dotations-254", "dotations-amortissements", "b-254", TextesBilanLmnp.IntituleDotations, TextesBilanLmnp.TermeCabinetDotations, TextesBilanLmnp.TermeLiasseDotations, true),
    ];

    private static ControleCroise Croisement(DocumentLu cabinet, DocumentLu liasse, string id, string posteCabinet, string posteLiasse, string intitule, string termeCabinet, string termeLiasse, bool enPrincipe)
    {
        var c = Valeur(cabinet, posteCabinet);
        var l = Valeur(liasse, posteLiasse);
        var prefixe = enPrincipe ? TextesBilanLmnp.PrefixeInformatif : string.Empty;
        string Texte(decimal? v) => v is { } n ? LigneRelecture.TexteNombre(n) : TextesBilanLmnp.ValeurNonLue;
        IReadOnlyList<string> termes = [termeCabinet + " : " + Texte(c), termeLiasse + " : " + Texte(l)];
        var libelle = intitule;
        if (c is not { } valeurCabinet || l is not { } valeurLiasse)
        {
            return new ControleCroise(id, libelle, TextesBilanLmnp.ResultatNonVerifiable, termes, intitule, prefixe + intitule + " : " + TextesBilanLmnp.PhraseNonVerifiable, EtatControleCroise.NonVerifiable, null);
        }

        if ((valeurCabinet < 0) != (valeurLiasse < 0))
        {
            // Une perte imprimée avec un signe d'un côté et sans signe de l'autre : la forme d'une perte sur la 2033-B n'est pas établie ; échec fermé (non vérifiable), jamais un faux écart (V199).
            return new ControleCroise(id, libelle, TextesBilanLmnp.ResultatSigneNonEtabli, termes, intitule, prefixe + intitule + " : " + TextesBilanLmnp.PhraseSigneNonEtabli, EtatControleCroise.NonVerifiable, null);
        }

        var ecart = Math.Abs(valeurCabinet - valeurLiasse);
        var texteEcart = LigneRelecture.TexteNombre(ecart);
        if (ecart <= ToleranceCroisee)
        {
            return new ControleCroise(
                id, libelle, TextesBilanLmnp.ResultatReussi(Texte(c), Texte(l), texteEcart, LigneRelecture.TexteNombre(ToleranceCroisee)), termes, intitule, prefixe + intitule + " : " + TextesBilanLmnp.PhraseReussi, EtatControleCroise.Reussi, ecart);
        }

        var phrase = prefixe + intitule + " : " + TextesBilanLmnp.PhraseEcart(texteEcart) + (enPrincipe ? TextesBilanLmnp.ExplicationClassement : string.Empty);
        return new ControleCroise(id, libelle, TextesBilanLmnp.ResultatEcart(Texte(c), Texte(l), texteEcart), termes, intitule, phrase, EtatControleCroise.Ecart, ecart);
    }
}
