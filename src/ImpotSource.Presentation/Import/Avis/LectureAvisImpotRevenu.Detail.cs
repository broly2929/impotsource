using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;
using ImpotSource.Presentation.Import.Lecture;

namespace ImpotSource.Presentation.Import.Avis;

/// <summary>
/// « Détail des revenus » de l'avis du millésime (J54, étape 2a ; D73 partie 2). <b>Réserve</b> : aucune source admise ne décrit la mise en page de l'avis ; la correspondance ligne de l'avis ↔ case de la déclaration est « non
/// sourcée » (V243 à V252). Aucune ligne n'est donc « sans ambiguïté » : les lignes défendables sont <b>proposées non cochées</b> (<see cref="ValeurAvis.MotifNonProposee"/> non nul, phrase fixe sans montant), les autres sont
/// montrées en contrôle seul ou ne sont pas proposées. Rien n'est jamais deviné : libellé en double, cellule illisible ou à deux nombres, colonne absente = aucune proposition. Les positions des colonnes sont celles de leurs
/// en-têtes sur la ligne « Détail des revenus » : le mot qui précède le « 1 » et celui qui précède le « 2 » (quel que soit leur texte : ils sont masqués dans l'empreinte de l'avis réel, D74), et « Total » ; la colonne intermédiaire
/// n'est jamais lue. J55 : un libellé n'est reconnu que par ses mots visibles, et la relecture n'est jamais muette (voir <c>Etat</c>). Aucune règle fiscale ici : le forfait de 10 %, l'abattement du micro-BIC, les montants du forfait
/// de scolarité et le quotient familial viennent des paramètres du millésime (<see cref="ParametresLectureAvis"/>) et des fonctions de Core.
/// </summary>
internal static partial class LectureAvisImpotRevenu
{
    /// <summary>Un nombre des colonnes Décl. 1 et Décl. 2 commence au plus de cette distance (points) avant l'abscisse de son en-tête et au plus <see cref="LargeurColonne"/> après ; relevé sur un seul avis, réserve.</summary>
    private const double MargeAvantColonne = 15;

    /// <summary>Largeur (points) de la zone d'un nombre après l'abscisse de l'en-tête (colonnes Décl. 1 et Décl. 2) et de part et d'autre de celle de « Total » ; relevé sur un seul avis, réserve.</summary>
    private const double LargeurColonne = 40;

    private const string MotifSalairesDeclarant1 = "Ce montant peut regrouper plusieurs cases de salaires (1AJ, 1AP, 1AA, 1GB, 1GF, 1AG, 1AF) ; vérifiez la case 1AJ sur votre déclaration.";
    private const string MotifSalairesDeclarant2 = "Ce montant peut regrouper plusieurs cases de salaires du déclarant 2 ; vérifiez la case 1BJ sur votre déclaration.";
    private const string MotifSalairesNets = "Contrôle : salaires moins déduction. Un écart signale d'autres revenus (pensions, abattement) à saisir vous-même.";
    private const string MotifDeductionForfait = "Déduction égale au forfait de 10 % calculé sur les salaires lus : aucune case à saisir.";
    private const string MotifDeficits = "L'avis donne le total des déficits antérieurs, pas leur année d'origine ; les cases 5GA à 5GJ se remplissent depuis l'avis de l'année précédente ou la déclaration.";
    private const string MotifRecettesSansCase = "La nature de cette ligne (abattement ou déficit) n'est pas lisible sur l'avis : aucune case n'est proposée ; saisissez vos locations meublées dans le module Location meublée.";
    private const string MotifScolarite = "Le niveau d'études se déduit du montant de la réduction ; vérifiez les cases 7EA, 7EC et 7EF sur votre déclaration.";
    private const string MotifRetenue = "Montant du foyer, sans répartition par déclarant ; les cases 8HV et 8IV se remplissent depuis la déclaration.";
    private const string MotifAvance = "Avance de janvier déduite par l'avis ; vérifiez la case 8EA sur votre déclaration.";
    private const string MotifSituation = "La lettre de situation est lue seule dans le cadre de la situation, sans intitulé lisible ; vérifiez la situation de famille sur votre déclaration.";
    private const string MotifEnfants = "Le nombre d'enfants est lu dans la rangée de valeurs du cadre de la situation, sans intitulé lisible, et confirmé par le nombre de parts recalculé ; vérifiez la case 0CF sur votre déclaration.";
    private const string MotifEnfantsSansParts = "le nombre de parts recalculé avec la situation et cet entier ne retrouve pas celui de l'avis : la case 0CF n'est pas proposée";

    // J55 (D74) : la relecture n'est jamais muette. Une ligne attendue de l'avis donne une proposition, ou une ligne « non lue : … » (la lecture a échoué) ou « non proposée : … » (la lecture a réussi, la case n'est pas proposée) ;
    // textes fixes, sans montant. Une ligne facultative (location meublée, forfait de scolarité, avance) ou la colonne du déclarant 2 absente est dite en UNE seule phrase (rappel), pas par une ligne par case.
    private const string PrefixeNonLue = "non lue : ";
    private const string PrefixeNonProposee = "non proposée : ";
    private const string RaisonMontantAbsent = "montant non trouvé en face de l'intitulé";
    private const string RaisonMontantIllisible = "montant illisible ou double en face de l'intitulé";
    private const string RaisonIntituleAbsent = "intitulé absent de l'avis";
    private const string RaisonIntituleDouble = "plusieurs lignes portent cet intitulé";
    private const string RaisonColonnes = "colonnes du détail des revenus non repérées";
    private const string RaisonMontantNul = "montant lu nul ou négatif";
    private const string RaisonDeductionForfait = "déduction égale au forfait de 10 %, aucune case à saisir";
    private const string RaisonDeductionSansSalaires = "salaires du déclarant non lus, forfait de 10 % non recalculable";
    private const string RaisonDeductionPositive = "montant lu non négatif, une déduction est imprimée en négatif";
    private const string RaisonLocationSansCase = "la nature de cette ligne (abattement ou déficit) n'est pas lisible sur l'avis : aucune case n'est proposée ; saisissez vos locations meublées dans le module Location meublée";
    private const string RaisonLocationIncomplete = "intitulés de location meublée incomplets ou en double";
    private const string RaisonSituationSansLettre = "lettre de situation non trouvée dans le cadre de la situation";
    private const string RaisonSituationDouble = "plusieurs lettres de situation différentes dans le cadre de la situation";
    private const string RaisonCadreNonLu = "cadre de la situation non trouvé";
    private const string RaisonSansSituation = "sans situation lue, le nombre de parts ne se recalcule pas";
    private const string RaisonEnfantsNonLus = "nombre d'enfants non trouvé ou ambigu dans la rangée de valeurs du cadre de la situation";
    private const string RaisonEnfantsNuls = "nombre d'enfants nul ou non entier : aucune case à saisir";
    private const string RaisonSansParts = "nombre de parts non lu : la case 0CF ne peut pas être confirmée";
    private const string LibelleEnfantsExclusive = "Enfants mineurs ou handicapés (résidence exclusive)";
    private const string NomDeclarant2 = "colonne du déclarant 2 non repérée (1BJ, 1BK)";
    private const string NomLocationMeublee = "location meublée (5NI, 5NH, 5OI, 5OH)";
    private const string NomScolarite = "forfait de scolarité (7EA, 7EC, 7EF)";
    private const string NomRetenue = "retenue à la source (contrôle seul, aucune case)";
    private const string NomAvance = "avance sur réductions et crédits d'impôt (8EA)";

    /// <summary>Rappel fixe : les colonnes du détail des revenus n'ont pas été repérées (en-tête absent, ambigu ou sans « 1 »).</summary>
    internal const string RappelColonnesNonReperees = "Les colonnes du détail des revenus n'ont pas été repérées sur l'avis : aucune case de salaires, de déduction, de location meublée, de scolarité ni d'avance n'est proposée ; saisissez-les depuis votre déclaration.";

    /// <summary>Rappel fixe : la page du détail des revenus n'a pas été trouvée.</summary>
    internal const string RappelDetailNonLu = "Le détail des revenus n'a pas été trouvé sur l'avis : aucune case de salaires, de déduction, de location meublée, de scolarité ni d'avance n'est proposée ; saisissez-les depuis votre déclaration.";

    private static string RappelAbsents(IReadOnlyList<string> noms) =>
        "Non lus sur l'avis (intitulé absent, colonne non repérée ou sans montant), donc non proposés : " + string.Join(" ; ", noms) + ".";

    /// <summary>Rappel fixe : l'avis ne porte jamais les années de naissance (0DA, 0DB).</summary>
    internal const string RappelNaissance = "Les années de naissance ne figurent pas sur l'avis : saisissez-les dans l'onglet Foyer.";

    private enum ColonneDetail
    {
        Declarant1,
        Declarant2,
        Intermediaire,
        Total,
    }

    /// <summary>
    /// Colonnes du détail : positions des en-têtes « Décl. 1 », « Décl. 2 » et « Total » ; <paramref name="Intermediaire"/> : zone de la colonne intermédiaire (x ≈ 413 à 430 sur l'avis relevé), repérée par l'en-tête « réduction » du
    /// tableau des réductions, sinon par l'intervalle entre la dernière colonne de déclarant et « Total ».
    /// </summary>
    private sealed record ColonnesDetail(double X1, double? X2, double? XTotal, (double Min, double Max)? Intermediaire = null)
    {
        internal bool Contient(ColonneDetail colonne, double x) => colonne switch
        {
            ColonneDetail.Declarant1 => x >= X1 - MargeAvantColonne && x <= X1 + LargeurColonne,
            ColonneDetail.Declarant2 => X2 is { } x2 && x >= x2 - MargeAvantColonne && x <= x2 + LargeurColonne,
            ColonneDetail.Intermediaire => Intermediaire is { } zone && x >= zone.Min && x <= zone.Max,
            _ => XTotal is { } xt && Math.Abs(x - xt) <= LargeurColonne,
        };

        internal bool Existe(ColonneDetail colonne) => colonne switch { ColonneDetail.Declarant1 => true, ColonneDetail.Declarant2 => X2 is not null, ColonneDetail.Intermediaire => Intermediaire is not null, _ => XTotal is not null };
    }

    private enum EtatCellule
    {
        Vide,
        Valeur,
        Invalide,
    }

    private sealed record CelluleDetail(EtatCellule Etat, decimal Valeur, string? Texte);

    /// <summary>Ligne du détail : libellé (mots à gauche des colonnes, sans points de conduite ni virgules) et cellules par colonne.</summary>
    private sealed record LigneDetail(LigneLibre Ligne, IReadOnlyList<string> Libelle, ColonnesDetail Colonnes, IReadOnlyList<string>? LignePrecedente = null)
    {
        private static readonly ColonneDetail[] Toutes = [ColonneDetail.Declarant1, ColonneDetail.Declarant2, ColonneDetail.Intermediaire, ColonneDetail.Total];

        internal int Page => Ligne.Page;

        /// <summary>Libellé de la ligne précédente quand celle-ci n'a aucun montant (libellé sur deux lignes : le montant est sur la seconde) ; vide sinon.</summary>
        internal IReadOnlyList<string> Joint => [.. LignePrecedente ?? [], .. Libelle];

        internal bool ASansMontant => Libelle.Count > 0 && Toutes.All(c => Cellule(c).Etat == EtatCellule.Vide);

        internal bool AUnMontant => Toutes.Any(c => Cellule(c).Etat == EtatCellule.Valeur);

        /// <summary>Vrai si une cellule est illisible ou si plusieurs colonnes portent un montant : l'absence de valeur du foyer n'est alors pas celle d'un montant « non trouvé ».</summary>
        internal bool AMontantNonLisible => Toutes.Any(c => Cellule(c).Etat == EtatCellule.Invalide) || Toutes.Count(c => Cellule(c).Etat == EtatCellule.Valeur) > 1;

        internal CelluleDetail Cellule(ColonneDetail colonne)
        {
            if (!Colonnes.Existe(colonne))
            {
                return new CelluleDetail(EtatCellule.Vide, 0m, null);
            }

            var nombres = Ligne.Nombres.Where(n => Colonnes.Contient(colonne, Abscisse(Ligne, n))).ToList();
            if (nombres.Count == 0)
            {
                return new CelluleDetail(EtatCellule.Vide, 0m, null);
            }

            // Un nombre qui tombe dans deux zones (colonnes qui se chevauchent) n'est lu dans aucune : jamais le montant d'un déclarant pris pour celui d'une autre colonne.
            if (nombres.Count > 1 || !nombres[0].Lisible || nombres.Any(n => Toutes.Any(c => c != colonne && Colonnes.Existe(c) && Colonnes.Contient(c, Abscisse(Ligne, n)))))
            {
                return new CelluleDetail(EtatCellule.Invalide, 0m, null);
            }

            var n = nombres[0];
            var negatif = n.Valeur < 0m || (n.Debut > 0 && Ligne.Jetons[n.Debut - 1] is "-" or "−");
            return new CelluleDetail(EtatCellule.Valeur, negatif ? -Math.Abs(n.Valeur) : n.Valeur, n.Texte);
        }

        internal decimal? Valeur(ColonneDetail colonne) => Cellule(colonne) is { Etat: EtatCellule.Valeur } c ? c.Valeur : null;

        /// <summary>Valeur de la ligne pour un montant du foyer : la colonne « Total » si elle porte un montant, sinon la colonne intermédiaire, sinon l'unique montant des colonnes des déclarants ; nulle si rien ou si plusieurs.</summary>
        internal CelluleDetail? Foyer()
        {
            if (Cellule(ColonneDetail.Total).Etat == EtatCellule.Invalide || Cellule(ColonneDetail.Intermediaire).Etat == EtatCellule.Invalide)
            {
                return null;
            }

            if (Cellule(ColonneDetail.Total) is { Etat: EtatCellule.Valeur } total)
            {
                return total;
            }

            if (Cellule(ColonneDetail.Intermediaire) is { Etat: EtatCellule.Valeur } milieu)
            {
                return milieu;
            }

            var seules = new[] { Cellule(ColonneDetail.Declarant1), Cellule(ColonneDetail.Declarant2) }.Where(c => c.Etat != EtatCellule.Vide).ToList();
            return seules.Count == 1 && seules[0].Etat == EtatCellule.Valeur ? seules[0] : null;
        }
    }

    private static bool EstRenvoiDeNote(string jeton) =>
        (jeton.Length is >= 1 and <= 2 && jeton.All(char.IsAsciiDigit)) || (jeton.Length >= 3 && jeton[0] == '(' && jeton[^1] == ')' && jeton[1..^1].All(char.IsAsciiDigit));

    /// <summary>Le libellé commence par la suite attendue ; le reste n'est que des renvois de note ou des mots de la suite admise.</summary>
    private static bool Debute(LigneDetail ligne, string[] attendu, params string[] suiteAdmise) =>
        ligne.Libelle.Count >= attendu.Length
        && ligne.Libelle.Take(attendu.Length).SequenceEqual(attendu)
        && ligne.Libelle.Skip(attendu.Length).All(j => EstRenvoiDeNote(j) || suiteAdmise.Contains(j));

    private static bool Contient(LigneDetail ligne, string mot) => ligne.Libelle.Contains(mot);

    private static bool ContientDebut(LigneDetail ligne, string debut) => ligne.Libelle.Any(j => j.StartsWith(debut, StringComparison.Ordinal));

    /// <summary>Vrai si les mots <paramref name="suite"/> se suivent, sans mot entre eux, dans le libellé.</summary>
    private static bool Suite(IReadOnlyList<string> mots, params string[] suite)
    {
        for (var i = 0; i + suite.Length <= mots.Count; i++)
        {
            var egal = true;
            for (var t = 0; t < suite.Length && egal; t++)
            {
                egal = string.Equals(mots[i + t], suite[t], StringComparison.Ordinal);
            }

            if (egal)
            {
                return true;
            }
        }

        return false;
    }

    // J55 (D74) : des mots VISIBLES seulement (le mot de l'en-tête des colonnes, « Déduction », « rentes », « source » et les deux premiers mots de l'avance sont masqués dans l'empreinte : jamais lus ni devinés).
    private static bool EstDeduction(LigneDetail l) => Suite(l.Libelle, "10%", "ou", "frais", "reels") || Suite(l.Libelle, "10", "%", "ou", "frais", "reels");

    private static bool EstSalairesNets(LigneDetail l) => l.Libelle.Count >= 3 && l.Libelle[0] == "salaires" && l.Libelle[1] == "pensions" && l.Libelle.Contains("nettes");

    private static bool EstRetenue(LigneDetail l) => Suite(l.Libelle, "retenue", "a", "la");

    private static bool EstAvance(LigneDetail l) => Suite(l.Libelle, "sur", "les", "reductions", "et", "credits") || Suite(l.Libelle, "sur", "reductions", "et", "credits");

    private static ValeurAvis Etat(string code, string libelle, int page, string prefixe, string raison) =>
        new("detail-etat-" + code.ToLowerInvariant(), code, libelle, null, NiveauValeurAvis.NonTrouve, prefixe + raison, page, [], false, false);

    private static ValeurAvis NonLue(string code, string libelle, int page, string raison) => Etat(code, libelle, page, PrefixeNonLue, raison);

    private static ValeurAvis NonProposee(string code, string libelle, int page, string raison) => Etat(code, libelle, page, PrefixeNonProposee, raison);

    private static string RaisonCellule(CelluleDetail cellule) => cellule.Etat == EtatCellule.Invalide ? RaisonMontantIllisible : RaisonMontantAbsent;

    // Les lignes des locations meublées sont repérées par leurs seuls mots VISIBLES (« locations meublées », « imposables », « déficits », « antérieurs », « imputés », « du foyer ») sur le libellé joint à la ligne précédente sans
    // montant ; un mot masqué dans l'empreinte n'est jamais lu ni deviné. Seules les lignes qui portent un montant sont candidates.
    private static bool AMot(IReadOnlyList<string> l, string mot) => l.Contains(mot);

    private static bool ADebut(IReadOnlyList<string> l, string debut) => l.Any(j => j.StartsWith(debut, StringComparison.Ordinal));

    private static bool EstLocationMeublee(LigneDetail l) => l.AUnMontant && ADebut(l.Joint, "meubl") && AMot(l.Joint, "locations");

    /// <summary>Première ligne (abattement du micro ou résultat déficitaire du réel : sa nature n'est pas lisible) : ni « imposables », ni « déficits », ni « du foyer ».</summary>
    private static bool EstPremiereLigneMeublee(LigneDetail l) => EstLocationMeublee(l) && !ADebut(l.Joint, "imposable") && !ADebut(l.Joint, "deficit") && !AMot(l.Joint, "foyer");

    private static bool EstImposableMeuble(LigneDetail l) => EstLocationMeublee(l) && ADebut(l.Joint, "imposable") && !ADebut(l.Joint, "deficit") && !AMot(l.Joint, "foyer");

    private static bool EstDeficitMeuble(LigneDetail l, bool imputes) =>
        EstLocationMeublee(l) && ADebut(l.Joint, "deficit") && (imputes ? ADebut(l.Joint, "impute") : ADebut(l.Joint, "anterieur") && !ADebut(l.Joint, "impute"));

    private static ValeurAvis Proposition(string id, string code, string libelle, decimal valeur, string? texte, int page, string motif) =>
        new(id, code, libelle, valeur, NiveauValeurAvis.AVerifier, motif, page, [], false, false, texte, motif);

    private static ValeurAvis ControleSeulDetail(string id, string libelle, decimal? valeur, string? texte, int page, string motif, NiveauValeurAvis niveau = NiveauValeurAvis.AVerifier) =>
        new(id, "controle." + id, libelle, valeur, niveau, motif, page, [], false, true, texte);

    private static (LigneDetail? Ligne, int Nombre) Seule(IReadOnlyList<LigneDetail> lignes, Func<LigneDetail, bool> filtre)
    {
        var trouvees = lignes.Where(filtre).ToList();
        return (trouvees.Count == 1 ? trouvees[0] : null, trouvees.Count);
    }

    /// <summary>
    /// Colonnes de l'en-tête de la ligne « Détail des revenus » ; nulles si l'en-tête est absent, ambigu ou sans colonne du déclarant 1. J55 (D74) : le mot de l'en-tête des déclarants est masqué dans l'empreinte (« Décl. » sur l'avis du PDF
    /// fictif de J54, un mot inconnu sur l'avis réel) : il n'est <b>jamais lu</b> ; la colonne d'un déclarant est ancrée sur le jeton qui précède le « 1 » (ou le « 2 ») après « revenus », quel que soit son texte, et non sur le « 1 »
    /// lui-même (qui est imprimé à ≈ 20 points à droite du début des montants). Un « 1 » en double, ou sans jeton avant lui, ne donne aucune colonne ; un « 2 » en double ou sans jeton avant lui ne donne que la colonne du déclarant 1.
    /// </summary>
    private static (ColonnesDetail? Colonnes, LigneLibre? Entete) EnteteDuDetail(SectionLue detail)
    {
        var entetes = detail.Lignes.Where(l => IndexDe(l.Jetons, "detail", "des", "revenus") >= 0 && l.Abscisses is not null).ToList();
        if (entetes.Count != 1)
        {
            return (null, null);
        }

        var entete = entetes[0];
        var debut = IndexDe(entete.Jetons, "detail", "des", "revenus") + 3;
        var uns = Indices(entete, debut, "1");
        if (uns.Count != 1 || uns[0] - 1 < debut)
        {
            return (null, null);
        }

        var premier = entete.Abscisses![uns[0] - 1];
        var deux = Indices(entete, uns[0] + 1, "2");
        double? x2 = deux.Count == 1 && deux[0] - 1 > uns[0] ? entete.Abscisses![deux[0] - 1] : null;
        if (x2 is { } proche && proche - premier <= MargeAvantColonne + LargeurColonne)
        {
            // Zones qui se chevaucheraient (un montant serait lu dans les deux colonnes) : la colonne du déclarant 2 n'est pas repérée.
            x2 = null;
        }

        var totaux = Indices(entete, debut, "total");
        double? xTotal = totaux.Count == 1 ? entete.Abscisses![totaux[0]] : null;
        return (new ColonnesDetail(premier, x2, xTotal, ZoneIntermediaire(detail, entete, premier, x2, xTotal)), entete);
    }

    /// <summary>Indices des jetons de la ligne égaux à <paramref name="mot"/> (sans point final), à partir de l'indice <paramref name="depuis"/>.</summary>
    private static List<int> Indices(LigneLibre ligne, int depuis, string mot) =>
        [.. Enumerable.Range(depuis, Math.Max(0, ligne.Jetons.Count - depuis)).Where(i => SansPoints(ligne.Jetons[i]) == mot)];

    /// <summary>
    /// Zone de la colonne intermédiaire : l'en-tête « réduction » (le tableau des réductions) entre la dernière colonne de déclarant et « Total », s'il est unique ; sinon l'intervalle entre ces deux colonnes (nul si « Total » est
    /// introuvable). Un « réduction » à gauche des colonnes (libellé « Montant de la réduction d'impôt ») n'est jamais un en-tête.
    /// </summary>
    private static (double Min, double Max)? ZoneIntermediaire(SectionLue detail, LigneLibre entete, double x1, double? x2, double? xTotal)
    {
        if (xTotal is not { } total)
        {
            return null;
        }

        var apresDeclarants = (x2 ?? x1) + LargeurColonne;
        var avantTotal = total - LargeurColonne;
        var entetes = detail.Lignes
            .Where(l => !ReferenceEquals(l, entete) && l.Abscisses is not null)
            .SelectMany(l => l.Jetons.Select((j, i) => (j, x: l.Abscisses![i])))
            .Where(t => t.j == "reduction" && t.x > apresDeclarants && t.x < avantTotal)
            .ToList();
        if (entetes.Count == 1)
        {
            return (entetes[0].x - MargeAvantColonne, entetes[0].x + LargeurColonne);
        }

        // Sans colonne du déclarant 2 repérée, l'intervalle entre le déclarant 1 et « Total » pourrait absorber les montants non repérés du déclarant 2 : la colonne intermédiaire n'est alors pas lue (choix prudent, D74).
        return x2 is null ? null : (apresDeclarants, avantTotal);
    }

    private static List<LigneDetail> LignesDuDetail(SectionLue detail, ColonnesDetail colonnes, LigneLibre entete)
    {
        var lignes = new List<LigneDetail>();
        foreach (var ligne in detail.Lignes.Where(l => !ReferenceEquals(l, entete) && l.Abscisses is not null))
        {
            // Un montant est un mot numérique d'une colonne, avec son signe « - » ; tout autre mot est du libellé, quelle que soit sa position (un libellé long chevauche la colonne Décl. 1).
            var montants = new HashSet<int>();
            // Un nombre à droite de la zone du déclarant 1 qui n'est dans aucune zone connue (colonne du déclarant 2 non repérée) n'est pas du libellé : il n'est lu nulle part, mais il ne fait pas perdre sa ligne au déclarant 1.
            foreach (var n in ligne.Nombres.Where(n => Abscisse(ligne, n) > colonnes.X1 + LargeurColonne || Enum.GetValues<ColonneDetail>().Any(c => colonnes.Existe(c) && colonnes.Contient(c, Abscisse(ligne, n)))))
            {
                for (var k = n.Debut; k <= n.Fin; k++)
                {
                    montants.Add(k);
                }

                if (n.Debut > 0 && ligne.Jetons[n.Debut - 1] is "-" or "−")
                {
                    montants.Add(n.Debut - 1);
                }
            }

            var libelle = new List<string>();
            for (var i = 0; i < ligne.Jetons.Count; i++)
            {
                var mot = ligne.Jetons[i].TrimEnd('.', '…', ':', ';').Replace(",", string.Empty, StringComparison.Ordinal);
                if (mot.Length > 0 && !montants.Contains(i))
                {
                    libelle.Add(mot);
                }
            }

            var courante = new LigneDetail(ligne, libelle, colonnes);
            if (!courante.AUnMontant && libelle.Count > 0 && libelle.All(EstRenvoiDeNote))
            {
                // Renvoi de note surélevé, seul sur sa ligne : ni libellé ni montant, il ne sépare pas les deux lignes d'un libellé.
                continue;
            }

            lignes.Add(lignes.Count > 0 && lignes[^1].ASansMontant ? courante with { LignePrecedente = lignes[^1].Libelle } : courante);
        }

        return lignes;
    }

    private static void DetailDesRevenus(SectionLue detail, ParametresLectureAvis parametres, List<ValeurAvis> valeurs, List<ControleAvis> controles, List<string> rappels)
    {
        if (detail.Erreur is not null)
        {
            rappels.Add(RappelDetailNonLu);
            return;
        }

        if (EnteteDuDetail(detail) is not ({ } colonnes, { } entete))
        {
            // Colonnes non repérées : ni salaires ni déduction ne peuvent être lus ; les deux lignes toujours imprimées le disent, un rappel fixe le dit en tête.
            rappels.Add(RappelColonnesNonReperees);
            valeurs.Add(NonLue(CaseSalaires(1), LibelleSalaires(1), 0, RaisonColonnes));
            valeurs.Add(NonLue(CaseFraisReels(1), LibelleFraisReels(1), 0, RaisonColonnes));
            return;
        }

        var lignes = LignesDuDetail(detail, colonnes, entete);
        var absents = new List<string>();
        var declarants = new List<(ColonneDetail Colonne, int Numero)> { (ColonneDetail.Declarant1, 1) };
        if (colonnes.X2 is not null)
        {
            declarants.Add((ColonneDetail.Declarant2, 2));
        }
        else
        {
            absents.Add(NomDeclarant2);
        }

        var salaires = Salaires(lignes, declarants, valeurs);
        var deductions = Deductions(lignes, declarants, salaires, parametres, valeurs);
        SalairesNets(lignes, declarants, salaires, deductions, valeurs, controles);
        LocationsMeublees(lignes, declarants, parametres, valeurs, absents);
        DeficitsMeubles(lignes, valeurs);
        Scolarite(lignes, parametres, valeurs, absents);
        RetenueEtAvance(lignes, valeurs, absents);
        LecturesDeBouclage(lignes, valeurs);
        if (absents.Count > 0)
        {
            rappels.Add(RappelAbsents(absents));
        }
    }

    // --- Salaires et déduction -----------------------------------------------------------------------------------------------------------------

    private static string CaseSalaires(int numero) => numero == 1 ? "1AJ" : "1BJ";

    private static string CaseFraisReels(int numero) => numero == 1 ? "1AK" : "1BK";

    private static string LibelleSalaires(int numero) => "Salaires (déclarant " + numero.ToString(CultureInfo.InvariantCulture) + ")";

    private static string LibelleFraisReels(int numero) => "Frais réels (déclarant " + numero.ToString(CultureInfo.InvariantCulture) + ")";

    private static Dictionary<int, decimal> Salaires(List<LigneDetail> lignes, List<(ColonneDetail Colonne, int Numero)> declarants, List<ValeurAvis> valeurs)
    {
        var lus = new Dictionary<int, decimal>();
        var (ligne, nombre) = Seule(lignes, l => Debute(l, ["salaires"]));
        if (nombre > 1)
        {
            valeurs.Add(ControleSeulDetail("detail-salaires-ambigu", "Salaires (détail des revenus)", null, null, 0, "ambigu : plusieurs lignes « Salaires » dans le détail des revenus ; aucune case n'est proposée", NiveauValeurAvis.Ambigu));
        }

        if (ligne is null)
        {
            valeurs.AddRange(declarants.Select(d => NonLue(CaseSalaires(d.Numero), LibelleSalaires(d.Numero), 0, nombre > 1 ? RaisonIntituleDouble : RaisonIntituleAbsent)));
            return lus;
        }

        foreach (var (colonne, numero) in declarants)
        {
            var cellule = ligne.Cellule(colonne);
            if (cellule is { Etat: EtatCellule.Valeur, Valeur: > 0m })
            {
                lus[numero] = cellule.Valeur;
                var motif = numero == 1 ? MotifSalairesDeclarant1 : MotifSalairesDeclarant2;
                valeurs.Add(Proposition("detail-salaires-declarant-" + numero.ToString(CultureInfo.InvariantCulture), CaseSalaires(numero), LibelleSalaires(numero), cellule.Valeur, cellule.Texte, ligne.Page, motif));
            }
            else
            {
                valeurs.Add(cellule.Etat == EtatCellule.Valeur
                    ? NonProposee(CaseSalaires(numero), LibelleSalaires(numero), ligne.Page, RaisonMontantNul)
                    : NonLue(CaseSalaires(numero), LibelleSalaires(numero), ligne.Page, RaisonCellule(cellule)));
            }
        }

        return lus;
    }

    /// <summary>Déduction imprimée de chaque déclarant (valeur absolue, imprimée négative) ; la case 1AK / 1BK n'est proposée que si elle diffère du forfait de 10 % recalculé sur les salaires lus (minimum et plafond du millésime).</summary>
    private static Dictionary<int, decimal> Deductions(
        List<LigneDetail> lignes, List<(ColonneDetail Colonne, int Numero)> declarants, Dictionary<int, decimal> salaires, ParametresLectureAvis parametres, List<ValeurAvis> valeurs)
    {
        var lues = new Dictionary<int, decimal>();
        var (ligne, nombre) = Seule(lignes, EstDeduction);
        if (ligne is null)
        {
            valeurs.AddRange(declarants.Select(d => NonLue(CaseFraisReels(d.Numero), LibelleFraisReels(d.Numero), 0, nombre > 1 ? RaisonIntituleDouble : RaisonIntituleAbsent)));
            return lues;
        }

        foreach (var (colonne, numero) in declarants)
        {
            var chiffre = numero.ToString(CultureInfo.InvariantCulture);
            var code = CaseFraisReels(numero);
            var libelle = LibelleFraisReels(numero);
            var lue = ligne.Cellule(colonne);
            if (lue.Etat != EtatCellule.Valeur)
            {
                valeurs.Add(NonLue(code, libelle, ligne.Page, RaisonCellule(lue)));
                continue;
            }

            if (lue.Valeur >= 0m)
            {
                valeurs.Add(NonProposee(code, libelle, ligne.Page, RaisonDeductionPositive));
                continue;
            }

            var montant = Math.Abs(lue.Valeur);
            lues[numero] = montant;
            if (!salaires.TryGetValue(numero, out var salairesLus))
            {
                valeurs.Add(NonProposee(code, libelle, ligne.Page, RaisonDeductionSansSalaires));
                continue;
            }

            var forfait = DeductionSalaires.Calculer("Déclarant " + chiffre, new RevenusPersonne(salairesLus, null, 0m, false), parametres.RevenuImposable).Deduction;
            if (montant == forfait)
            {
                valeurs.Add(ControleSeulDetail("detail-deduction-declarant-" + chiffre, "Déduction de 10 % ou frais réels (déclarant " + chiffre + ")", montant, lue.Texte, ligne.Page, MotifDeductionForfait));
                valeurs.Add(NonProposee(code, libelle, ligne.Page, RaisonDeductionForfait));
                continue;
            }

            var motif = $"La déduction diffère du forfait de 10 % calculé sur les salaires lus : des frais réels ont été déclarés ; vérifiez la case {code} sur votre déclaration.";
            valeurs.Add(Proposition("detail-deduction-declarant-" + chiffre, code, libelle, montant, lue.Texte, ligne.Page, motif));
        }

        return lues;
    }

    // --- Salaires, pensions, rentes nettes : contrôle seul -----------------------------------------------------------------------------------

    private static void SalairesNets(
        List<LigneDetail> lignes, List<(ColonneDetail Colonne, int Numero)> declarants, Dictionary<int, decimal> salaires, Dictionary<int, decimal> deductions, List<ValeurAvis> valeurs, List<ControleAvis> controles)
    {
        var (ligne, _) = Seule(lignes, EstSalairesNets);
        if (ligne is null)
        {
            return;
        }

        var nets = new Dictionary<int, decimal>();
        foreach (var (colonne, numero) in declarants)
        {
            if (ligne.Cellule(colonne) is not { Etat: EtatCellule.Valeur } cellule)
            {
                continue;
            }

            var chiffre = numero.ToString(CultureInfo.InvariantCulture);
            nets[numero] = cellule.Valeur;
            valeurs.Add(ControleSeulDetail("detail-nets-declarant-" + chiffre, "Salaires, pensions, rentes nettes (déclarant " + chiffre + ")", cellule.Valeur, cellule.Texte, ligne.Page, MotifSalairesNets));
            var evaluable = salaires.TryGetValue(numero, out var brut) && deductions.TryGetValue(numero, out var deduction);
            controles.Add(new ControleAvis(
                "salaires-nets-declarant-" + chiffre,
                $"Salaires moins déduction = salaires, pensions, rentes nettes (déclarant {chiffre})",
                evaluable,
                evaluable && salaires[numero] - deductions[numero] == cellule.Valeur,
                evaluable ? $"salaires lus {Formater(salaires[numero])} ; déduction lue {Formater(deductions[numero])} ; net lu {Formater(cellule.Valeur)}" : "non évaluable : les salaires ou la déduction du déclarant n'ont pas été lus"));
        }

        if (ligne.Cellule(ColonneDetail.Total) is { Etat: EtatCellule.Valeur } total)
        {
            valeurs.Add(ControleSeulDetail("detail-nets-total", "Salaires, pensions, rentes nettes (total)", total.Valeur, total.Texte, ligne.Page, MotifSalairesNets));
            var evaluable = declarants.Count == nets.Count && nets.Count > 0;
            controles.Add(new ControleAvis(
                "salaires-nets-total",
                "Somme des colonnes des déclarants = total des salaires, pensions, rentes nettes",
                evaluable,
                evaluable && nets.Values.Sum() == total.Valeur,
                evaluable ? $"somme lue {Formater(nets.Values.Sum())} ; total lu {Formater(total.Valeur)}" : "non évaluable : une colonne de déclarant n'a pas été lue"));
        }
    }

    // --- Locations meublées ----------------------------------------------------------------------------------------------------------------------

    private static void LocationsMeublees(
        List<LigneDetail> lignes, List<(ColonneDetail Colonne, int Numero)> declarants, ParametresLectureAvis parametres, List<ValeurAvis> valeurs, List<string> absents)
    {
        var (premiere, nombrePremieres) = Seule(lignes, EstPremiereLigneMeublee);
        var (imposables, nombreImposables) = Seule(lignes, EstImposableMeuble);
        if (nombrePremieres == 0 && nombreImposables == 0)
        {
            absents.Add(NomLocationMeublee);
            return;
        }

        string Libelle(int numero) => "Recettes de location meublée (déclarant " + numero.ToString(CultureInfo.InvariantCulture) + ")";
        if (nombrePremieres != 1 || nombreImposables != 1 || premiere is null || imposables is null)
        {
            valeurs.AddRange(declarants.Select(d => NonLue(CaseLocationMeublee(d.Numero, "I"), Libelle(d.Numero), 0, RaisonLocationIncomplete)));
            return;
        }

        var sansMontant = 0;
        foreach (var (colonne, numero) in declarants)
        {
            var premiereCellule = premiere.Cellule(colonne);
            var imposableCellule = imposables.Cellule(colonne);
            var chiffre = numero.ToString(CultureInfo.InvariantCulture);
            var id = "detail-lm-declarant-" + chiffre;
            var libelle = Libelle(numero);
            var caseI = CaseLocationMeublee(numero, "I");
            if (premiereCellule.Etat == EtatCellule.Vide && imposableCellule.Etat == EtatCellule.Vide)
            {
                // Ce déclarant n'a aucun montant sur ces lignes : rien à proposer ni à dire pour lui (le cas où aucun déclarant n'en a est dit par la phrase des lignes absentes).
                sansMontant++;
                continue;
            }

            // La première ligne peut être un abattement (micro) ou un résultat déficitaire (réel) : son mot est masqué, sa nature n'est pas lisible ; seul le rapport des montants la désigne.
            if (premiereCellule.Etat != EtatCellule.Valeur || imposableCellule.Etat != EtatCellule.Valeur)
            {
                valeurs.Add(NonLue(caseI, libelle, premiere.Page, premiereCellule.Etat == EtatCellule.Valeur ? RaisonCellule(imposableCellule) : RaisonCellule(premiereCellule)));
                continue;
            }

            if (premiereCellule.Valeur == 0m)
            {
                valeurs.Add(NonProposee(caseI, libelle, premiere.Page, RaisonMontantNul));
                continue;
            }

            var lu = Math.Abs(premiereCellule.Valeur);
            var recettes = imposableCellule.Valeur + lu;
            var minimum = parametres.Lmnp.MinimumAbattement.Valeur;
            if (imposableCellule.Valeur > 0m && lu > minimum && AbattementMicro(recettes, "autres", numero, parametres) == lu)
            {
                valeurs.Add(Proposition(id, caseI, libelle, recettes, imposableCellule.Texte, imposables.Page, MotifLocation(caseI)));
            }
            else if (imposableCellule.Valeur > 0m && lu > minimum && AbattementMicro(recettes, "non-classe", numero, parametres) == lu)
            {
                valeurs.Add(Proposition(id, CaseLocationMeublee(numero, "H"), libelle, recettes, imposableCellule.Texte, imposables.Page, MotifLocation(CaseLocationMeublee(numero, "H"))));
            }
            else
            {
                valeurs.Add(ControleSeulDetail(id, libelle, imposableCellule.Valeur > 0m ? recettes : null, imposableCellule.Texte, imposables.Page, MotifRecettesSansCase));
                valeurs.Add(NonProposee(caseI, libelle, imposables.Page, RaisonLocationSansCase));
            }
        }

        if (sansMontant == declarants.Count)
        {
            absents.Add(NomLocationMeublee);
        }
    }

    private static string CaseLocationMeublee(int numero, string suffixe) => (numero == 1 ? "5N" : "5O") + suffixe;

    private static string MotifLocation(string code) =>
        $"La catégorie (meublé de tourisme classé, non classé, autres, soumis aux contributions sociales) n'apparaît pas sur l'avis ; vérifiez la case {code} sur votre déclaration.";

    /// <summary>Abattement du micro-BIC calculé par Core (taux, minimum et arrondi du millésime) pour des recettes de la catégorie « autres » (5NI) ou « non classé » (5NH) d'un déclarant.</summary>
    private static decimal AbattementMicro(decimal recettes, string categorie, int numero, ParametresLectureAvis parametres)
    {
        var personne = categorie == "autres" ? new LocationMeubleePersonne(RecettesAutres: recettes) : new LocationMeubleePersonne(RecettesTourismeNonClasse: recettes);
        var foyer = numero == 1 ? new LocationMeubleeFoyer(personne) : new LocationMeubleeFoyer(null, personne);
        return CalculLmnp.Calculer(foyer, parametres.Lmnp).Personnes[numero - 1].AbattementMicro;
    }

    private static void DeficitsMeubles(List<LigneDetail> lignes, List<ValeurAvis> valeurs)
    {
        foreach (var (id, libelle, imputes) in new[] { ("detail-lm-deficits-anterieurs", "Déficits antérieurs de location meublée (total)", false), ("detail-lm-deficits-imputes", "Déficits imputés de location meublée (total)", true) })
        {
            var (ligne, _) = Seule(lignes, l => EstDeficitMeuble(l, imputes));
            if (ligne?.Foyer() is { } cellule)
            {
                valeurs.Add(ControleSeulDetail(id, libelle, cellule.Valeur, cellule.Texte, ligne.Page, MotifDeficits));
            }
        }
    }

    // --- Forfait de scolarité ------------------------------------------------------------------------------------------------------------------

    private static void Scolarite(List<LigneDetail> lignes, ParametresLectureAvis parametres, List<ValeurAvis> valeurs, List<string> absents)
    {
        var (nombreLigne, n) = Seule(lignes, l => Debute(l, ["forfait", "scolarite", "nombre", "d'enfants"]));
        if (n == 0)
        {
            absents.Add(NomScolarite);
            return;
        }

        const string Libelle = "Scolarité (7EA, 7EC, 7EF)";
        if (nombreLigne is null)
        {
            valeurs.Add(NonProposee("7EA", Libelle, 0, "plusieurs lignes « Forfait scolarité : nombre d'enfants » dans le détail des revenus"));
            return;
        }

        var (montantLigne, decomposition, echec) = LireScolarite(lignes, nombreLigne, parametres);
        if (echec is { } raison)
        {
            valeurs.Add(raison.EstNonLue ? NonLue("7EA", Libelle, nombreLigne.Page, raison.Texte) : NonProposee("7EA", Libelle, nombreLigne.Page, raison.Texte));
            return;
        }

        var cas = new[] { ("7EA", decomposition.Collegiens), ("7EC", decomposition.Lyceens), ("7EF", decomposition.Etudiants) };
        foreach (var (code, effectif) in cas.Where(x => x.Item2 > 0))
        {
            valeurs.Add(Proposition("detail-scolarite-" + code.ToLowerInvariant(), code, "Scolarité (" + code + ")", effectif, null, montantLigne!.Page, MotifScolarite));
        }
    }

    private sealed record EchecScolarite(bool EstNonLue, string Texte);

    /// <summary>Lit le forfait de scolarité : la ligne du montant, la décomposition par niveau d'études ou la raison pour laquelle rien n'est proposé (lecture échouée ou case non proposée).</summary>
    private static (LigneDetail? Montant, (int Collegiens, int Lyceens, int Etudiants) Decomposition, EchecScolarite? Echec) LireScolarite(List<LigneDetail> lignes, LigneDetail nombreLigne, ParametresLectureAvis parametres)
    {
        (LigneDetail?, (int, int, int), EchecScolarite?) Echec(EchecScolarite e) => (null, default, e);

        var suivante = lignes.IndexOf(nombreLigne) + 1;
        if (suivante >= lignes.Count || !Debute(lignes[suivante], ["montant", "de", "la", "reduction", "d'impot"]) || lignes.Count(l => Debute(l, ["montant", "de", "la", "reduction", "d'impot"])) != 1)
        {
            return Echec(new(false, "la ligne « Montant de la réduction d'impôt » ne suit pas, ou n'est pas unique, après celle du nombre d'enfants"));
        }

        var montantLigne = lignes[suivante];
        var (impotAvant, nImpot) = Seule(lignes, l => Debute(l, ["impot", "avant", "reductions"], "d'impot"));
        var (reductions, nReductions) = Seule(lignes, l => Debute(l, ["total", "des", "reductions"], "d'impot"));
        if (nImpot != 1 || nReductions != 1 || impotAvant?.Valeur(ColonneDetail.Total) is not { } impot || reductions?.Valeur(ColonneDetail.Total) is not { } total || Math.Abs(total) >= impot)
        {
            return Echec(new(false, "le contrôle des réductions ne concorde pas (impôt avant réductions et total des réductions)"));
        }

        var colonnes = new[] { nombreLigne.Cellule(ColonneDetail.Declarant1), nombreLigne.Cellule(ColonneDetail.Declarant2) };
        if (colonnes.Any(c => c.Etat == EtatCellule.Invalide))
        {
            return Echec(new(true, "nombre d'enfants illisible ou double en face de l'intitulé"));
        }

        if (colonnes.All(c => c.Etat == EtatCellule.Vide))
        {
            return Echec(new(true, "nombre d'enfants non trouvé en face de l'intitulé"));
        }

        var nombre = colonnes.Where(c => c.Etat == EtatCellule.Valeur).Sum(c => c.Valeur);
        if (nombreLigne.Cellule(ColonneDetail.Total) is { Etat: EtatCellule.Valeur } annonce && annonce.Valeur != nombre)
        {
            return Echec(new(false, "le total annoncé diffère de la somme des colonnes des déclarants"));
        }

        if (montantLigne.Foyer() is not { } montant)
        {
            return Echec(new(true, montantLigne.AMontantNonLisible ? RaisonMontantIllisible : RaisonMontantAbsent));
        }

        if (nombre <= 0m || nombre != decimal.Truncate(nombre) || nombre > int.MaxValue)
        {
            return Echec(new(false, "nombre d'enfants nul, non entier ou trop grand"));
        }

        return DecomposerScolarite((int)nombre, Math.Abs(montant.Valeur), parametres.ReductionsCredits) is { } decomposition
            ? (montantLigne, decomposition, null)
            : Echec(new(false, "le niveau d'études ne se déduit pas d'une façon unique du montant lu"));
    }

    /// <summary>
    /// Décomposition en collégiens, lycéens et étudiants (montants du millésime) du montant lu pour ce nombre d'enfants : toutes les décompositions (a, b, c) de somme égale au nombre lu sont énumérées (borne : le nombre lu, une
    /// donnée) ; nulle s'il n'y en a aucune ou plusieurs. La boucle s'arrête dès que le montant restant ne peut plus être atteint.
    /// </summary>
    private static (int Collegiens, int Lyceens, int Etudiants)? DecomposerScolarite(int nombre, decimal montant, ParametresReductionsCredits p)
    {
        var lycee = p.ScolariteLycee.Valeur;
        var superieur = p.ScolariteSuperieur.Valeur;
        if (lycee == superieur)
        {
            // Deux niveaux au même montant : la décomposition ne peut jamais être unique.
            return null;
        }

        (int, int, int)? unique = null;
        for (var a = 0; a <= nombre; a++)
        {
            // Pour a collégiens, b lycéens et c = reste étudiants : b × lycée + (reste − b) × supérieur = montant restant, soit un seul b possible.
            var reste = nombre - a;
            var restant = montant - (a * p.ScolariteCollege.Valeur);
            if (restant < 0m)
            {
                break;
            }

            var b = ((reste * superieur) - restant) / (superieur - lycee);
            if (b != decimal.Truncate(b) || b < 0m || b > reste)
            {
                continue;
            }

            if (unique is not null)
            {
                return null;
            }

            unique = (a, (int)b, reste - (int)b);
        }

        return unique;
    }

    // --- Retenue à la source et avance ------------------------------------------------------------------------------------------------------

    private static void RetenueEtAvance(List<LigneDetail> lignes, List<ValeurAvis> valeurs, List<string> absents)
    {
        var (retenue, _) = Seule(lignes, EstRetenue);
        if (retenue?.Foyer() is { } cellule)
        {
            valeurs.Add(ControleSeulDetail("detail-retenue-source", "Retenue à la source (total du foyer)", Math.Abs(cellule.Valeur), cellule.Texte, retenue.Page, MotifRetenue));
        }
        else
        {
            // Contrôle seul, aucune case : sa disparition ne laisserait aucune trace ; la phrase unique des lignes non lues la nomme (intitulé absent ou en double, montant introuvable).
            absents.Add(NomRetenue);
        }

        const string Libelle = "Avance sur réductions et crédits d'impôt";
        var (avance, nombre) = Seule(lignes, EstAvance);
        if (nombre == 0)
        {
            absents.Add(NomAvance);
        }
        else if (avance is null)
        {
            valeurs.Add(NonLue("8EA", Libelle, 0, RaisonIntituleDouble));
        }
        else if (avance.Foyer() is not { } montant)
        {
            valeurs.Add(NonLue("8EA", Libelle, avance.Page, avance.AMontantNonLisible ? RaisonMontantIllisible : RaisonMontantAbsent));
        }
        else if (montant.Valeur == 0m)
        {
            valeurs.Add(NonProposee("8EA", Libelle, avance.Page, RaisonMontantNul));
        }
        else
        {
            valeurs.Add(Proposition("detail-avance-8ea", "8EA", Libelle, Math.Abs(montant.Valeur), montant.Texte, avance.Page, MotifAvance));
        }
    }

    // --- Lectures pour le contrôle de bouclage (J54, passe b) -----------------------------------------------------------------------------------

    /// <summary>Identifiant du « Revenu imposable » lu (colonne Total) : comparé, après « Appliquer », au revenu imposable recalculé avec la saisie ; jamais saisi.</summary>
    internal const string PosteRevenuImposable = "detail-revenu-imposable";

    /// <summary>Identifiant de l'« Impôt avant réductions d'impôt » lu (colonne Total) : comparé à l'impôt après quotient familial et décote, avant réductions et crédits ; jamais saisi. « Total de l'impôt net » et « impôt dû » ne sont jamais comparés (V187).</summary>
    internal const string PosteImpotAvantReductions = "detail-impot-avant-reductions";

    private const string MotifBouclage = "Lu pour le contrôle de bouclage affiché après « Appliquer » ; jamais saisi.";

    private static void LecturesDeBouclage(List<LigneDetail> lignes, List<ValeurAvis> valeurs)
    {
        foreach (var (id, libelle, ligne) in new[]
        {
            (PosteRevenuImposable, "Revenu imposable (imprimé)", Seule(lignes, l => Debute(l, ["revenu", "imposable"])).Ligne),
            (PosteImpotAvantReductions, "Impôt avant réductions d'impôt (imprimé)", Seule(lignes, l => Debute(l, ["impot", "avant", "reductions"], "d'impot")).Ligne),
        })
        {
            if (ligne?.Cellule(ColonneDetail.Total) is { Etat: EtatCellule.Valeur } cellule)
            {
                valeurs.Add(ControleSeulDetail(id, libelle, cellule.Valeur, cellule.Texte, ligne.Page, MotifBouclage));
            }
        }
    }

    // --- Situation de famille et enfants ----------------------------------------------------------------------------------------------------

    /// <summary>
    /// Lettre de situation (une lettre C, M, O, D ou V seule sur sa ligne du cadre de la situation) proposée à la case « Situation » ; le nombre d'enfants de la résidence exclusive devient 0CF si les parts recalculées par Core
    /// (situation lue, enfants lus) égalent les parts lues, sinon il reste un contrôle seul avec la raison. Les années de naissance ne sont jamais lues.
    /// </summary>
    private static void SituationEtEnfants(SectionLue situation, ParametresLectureAvis parametres, List<ValeurAvis> valeurs)
    {
        const string LibelleSituation = "Situation de famille";
        if (situation.Erreur is not null)
        {
            valeurs.Add(NonLue("Situation", LibelleSituation, 0, RaisonCadreNonLu));
            valeurs.Add(NonLue("0CF", LibelleEnfantsExclusive, 0, RaisonCadreNonLu));
            return;
        }

        var lettres = situation.Lignes.Where(l => l.Jetons.Count == 1 && l.Jetons[0].Length == 1 && "cmodv".Contains(l.Jetons[0], StringComparison.Ordinal)).ToList();
        if (lettres.Count == 0)
        {
            valeurs.Add(NonLue("Situation", LibelleSituation, 0, RaisonSituationSansLettre));
            valeurs.Add(NonProposee("0CF", LibelleEnfantsExclusive, 0, RaisonSansSituation));
            return;
        }

        if (lettres.Select(l => l.Jetons[0]).Distinct().Count() != 1)
        {
            valeurs.Add(ControleSeulDetail("situation-famille", LibelleSituation, null, null, lettres[0].Page, "ambigu : plusieurs lettres de situation différentes dans le cadre de la situation", NiveauValeurAvis.Ambigu));
            valeurs.Add(NonLue("Situation", LibelleSituation, lettres[0].Page, RaisonSituationDouble));
            valeurs.Add(NonProposee("0CF", LibelleEnfantsExclusive, lettres[0].Page, RaisonSansSituation));
            return;
        }

        var lettre = lettres[0].Jetons[0].ToUpperInvariant();
        valeurs.Add(new ValeurAvis("situation-famille", "Situation", LibelleSituation, null, NiveauValeurAvis.AVerifier, MotifSituation, lettres[0].Page, [], false, false, lettre, MotifSituation, lettre));

        var i = valeurs.FindIndex(v => v.PosteId == "enfants-residence-exclusive");
        var page = lettres[0].Page;
        if (i < 0 || valeurs[i].Valeur is null)
        {
            valeurs.Add(NonLue("0CF", LibelleEnfantsExclusive, page, RaisonEnfantsNonLus));
            return;
        }

        if (valeurs[i].Valeur is not { } enfants || enfants <= 0m || enfants != decimal.Truncate(enfants))
        {
            valeurs.Add(NonProposee("0CF", LibelleEnfantsExclusive, page, RaisonEnfantsNuls));
            return;
        }

        if (valeurs.FirstOrDefault(v => v.PosteId == "parts")?.Valeur is not { } partsLues)
        {
            valeurs.Add(NonProposee("0CF", LibelleEnfantsExclusive, page, RaisonSansParts));
            return;
        }

        var famille = lettre switch { "M" or "O" => SituationFamiliale.Marie, "D" => SituationFamiliale.Divorce, "V" => SituationFamiliale.Veuf, _ => SituationFamiliale.Celibataire };
        var recalcul = PartsRecalculees(famille, enfants, parametres);
        if (recalcul == partsLues)
        {
            valeurs[i] = valeurs[i] with { Cle = "0CF", ControleSeul = false, Niveau = NiveauValeurAvis.AVerifier, Motif = MotifEnfants, MotifNonProposee = MotifEnfants };
        }
        else
        {
            valeurs[i] = valeurs[i] with { Motif = Motifs(valeurs[i].Motif, MotifEnfantsSansParts) };
            valeurs.Add(NonProposee("0CF", LibelleEnfantsExclusive, page, MotifEnfantsSansParts));
        }
    }

    private static decimal? PartsRecalculees(SituationFamiliale famille, decimal enfants, ParametresLectureAvis parametres)
    {
        try
        {
            return Parts.Calculer(new SituationFoyer(famille, (int)enfants), parametres.QuotientFamilial).NombreParts;
        }
        catch (ArgumentException)
        {
            // Un nombre d'enfants refusé par Core (hors des bornes de la saisie) : jamais proposé.
            return null;
        }
    }
}
