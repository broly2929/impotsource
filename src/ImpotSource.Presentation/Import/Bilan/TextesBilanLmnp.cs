using System.Globalization;

namespace ImpotSource.Presentation.Import.Bilan;

/// <summary>Textes fixes de la lecture du bilan LMNP (J40, D59) : jamais tirés du PDF ; aucun texte en dur dans les vues.</summary>
public static class TextesBilanLmnp
{
    public const string AucunDocument =
        "Ce PDF ne contient ni la liasse fiscale 2033 ni les pages de bilan et de compte de résultat reconnues : rien ne peut être importé. Saisissez les montants à la main.";

    /// <summary>Préfixe du libellé des postes du cabinet ajoutés, en contrôle seul, à la lecture d'une liasse.</summary>
    public const string PrefixeLibellePoste = "Cabinet — ";

    /// <summary>
    /// J53 (étape 3, D59 point 6) : les pages du cabinet portent des caractères que l'application rejette à l'endroit des montants (chiffres rendus « ? » dans l'empreinte) ; rien n'est deviné, la relecture le dit ainsi au lieu de
    /// contrôles croisés muets. Phrase fixe, jamais tirée du PDF.
    /// </summary>
    public const string RappelMontantsIllisibles =
        "Montants des pages du cabinet non lisibles dans ce PDF : les contrôles croisés avec le cabinet ne sont pas faits ; contrôlez à la main les montants du bilan du cabinet. Pour nous aider, produisez une empreinte anonymisée (menu Aide) et transmettez-la.";

    /// <summary>Refus d'un cabinet seul dont les montants sont illisibles (même constat que <see cref="RappelMontantsIllisibles"/>, sans liasse à lire).</summary>
    public const string RefusMontantsIllisibles =
        "Montants des pages du cabinet non lisibles dans ce PDF : rien ne peut être importé, saisissez les montants à la main. Pour nous aider, produisez une empreinte anonymisée (menu Aide) et transmettez-la.";

    public const string MotifGlyphes = "chiffres écrits avec une police illisible";

    public const string MotifAucuneValeur = "aucune valeur reconnue";

    public const string MotifIncomplet = "pages du cabinet partielles ou en double";

    public const string MotifIllisible = "pages non analysables";

    public static string MotifMillesime(int anneeAttendue) =>
        "exercice autre que " + anneeAttendue.ToString(CultureInfo.InvariantCulture) + ", ou date de clôture illisible";

    /// <summary>Rappel quand la liasse est lue et que les pages du cabinet, présentes, ne l'ont pas été.</summary>
    public static string RappelCabinetNonLu(string motif) => "Les pages du cabinet n'ont pas pu être lues (" + motif + ") : aucun contrôle croisé.";

    public static string RefusMillesimeLu(int attendue, int lue) =>
        "Ce bilan n'est pas celui d'un exercice clos en " + attendue.ToString(CultureInfo.InvariantCulture) + " (année lue : " + lue.ToString(CultureInfo.InvariantCulture) + ") : aucun nombre n'a été lu.";

    public static string RefusMillesimeIllisible(int attendue) =>
        "L'année de clôture de ce bilan est illisible : seul le bilan d'un exercice clos en " + attendue.ToString(CultureInfo.InvariantCulture) + " est accepté, aucun nombre n'a été lu.";

    // --- Contrôles croisés -----------------------------------------------------------------------------------------------------------------------

    public const string PhraseReussi = "réussi";

    public const string PhraseNonVerifiable = "non vérifiable : l'une des deux valeurs n'a pas été lue";

    public const string ExplicationClassement = " ; un classement différent des comptes peut l'expliquer";

    public const string PrefixeInformatif = "Informatif : ";

    public static string PhraseEcart(string ecart) => "en écart de " + ecart + " €";

    public static string ResultatReussi(string cabinet, string liasse, string ecart, string tolerance) =>
        cabinet == liasse ? "réussi : " + cabinet + " = " + liasse : "réussi : " + cabinet + " ≈ " + liasse + " (écart de " + ecart + " € toléré, au plus " + tolerance + " €)";

    public static string ResultatEcart(string cabinet, string liasse, string ecart) => "en écart : " + cabinet + " ≠ " + liasse + " (écart de " + ecart + " €)";

    public const string ResultatNonVerifiable = "non évaluable : l'une des deux valeurs n'a pas été lue";

    public const string ValeurNonLue = "non lu";

    public const string PhraseSigneNonEtabli = "non vérifiable : une perte n'a pas le même signe des deux côtés, la forme imprimée d'une perte n'est pas établie";

    public const string ResultatSigneNonEtabli = "non évaluable : signes différents, forme imprimée d'une perte non établie";

    public const string IntituleResultat = "Résultat de l'exercice du cabinet = bénéfice ou perte de la liasse (ligne 310)";

    public const string TermeCabinetResultat = "Résultat de l'exercice (cabinet)";

    public const string TermeLiasseResultat = "Bénéfice ou perte (liasse, ligne 310)";

    public const string IntituleProduits = "Total des produits d'exploitation du cabinet = ligne 232 de la liasse";

    public const string TermeCabinetProduits = "Total des produits d'exploitation (cabinet)";

    public const string TermeLiasseProduits = "Total des produits d'exploitation (liasse, ligne 232)";

    public const string IntituleCharges = "Total des charges d'exploitation du cabinet = ligne 264 de la liasse";

    public const string TermeCabinetCharges = "Total des charges d'exploitation (cabinet)";

    public const string TermeLiasseCharges = "Total des charges d'exploitation (liasse, ligne 264)";

    public const string IntituleDotations = "Dotations aux amortissements du cabinet = ligne 254 de la liasse";

    public const string TermeCabinetDotations = "Dotations aux amortissements (cabinet)";

    public const string TermeLiasseDotations = "Dotations aux amortissements (liasse, ligne 254)";

}
