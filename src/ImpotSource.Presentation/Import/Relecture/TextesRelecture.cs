using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Presentation.Import.Relecture;

/// <summary>Textes fixes de la fenêtre de relecture d'un document importé (J36, D53) : la vue n'écrit aucun texte, tout vient d'ici (neutres, sans verbe de conseil).</summary>
public static class TextesRelecture
{
    public const string TitreFenetre = "Relecture de l'import";

    public const string Consigne = "Chaque valeur est à vérifier avant d'appliquer. Rien n'est écrit tant que vous n'avez pas choisi « Appliquer » : seules les lignes cochées sont reprises, "
        + "une valeur modifiée ici est celle qui sera écrite, et une valeur déjà saisie n'est remplacée qu'après votre confirmation. Une ligne « non trouvé » ou « ambigu » reste vide tant que vous n'y saisissez rien.";

    public const string TitreControles = "Contrôles de cohérence";

    public const string EnTeteRetenir = "Retenir";

    public const string EnTetePoste = "Poste";

    public const string EnTeteChamp = "Champ visé";

    public const string EnTeteValeur = "Valeur trouvée (modifiable)";

    public const string EnTeteSource = "Repère lu";

    public const string EnTetePage = "Page";

    public const string EnTeteConfiance = "Confiance";

    public const string EnTeteAncienne = "Valeur actuelle";

    public const string EnTeteRemarque = "Remarque";

    public const string AfficherControlesSeuls = "Afficher les postes de contrôle seul (jamais applicables)";

    public const string TitreRappels = "À savoir avant d'appliquer";

    /// <summary>Bouton « Appliquer » : volontairement SANS touche d'accès (D69, 2026-12-10), pour qu'un import ne s'applique jamais sur une lettre tapée.</summary>
    public const string Appliquer = "Appliquer";

    public const string Annuler = "Annuler";

    public const string TitreDetailControle = "Détail du calcul";

    public const string PhraseAucunChoix = "Aucun logement choisi : choisissez le logement concerné dans la liste ci-dessus.";

    public const string TitreCreations = "Immobilisations à créer dans le logement";

    public static string PhraseCreationsPossibles(System.Collections.Generic.IEnumerable<string> cases) =>
        "Aucune ligne n'est cochable pour l'instant : cochez " + string.Join(" ou ", cases.Select(c => "« " + c + " »")) + " pour reprendre leurs valeurs.";

    /// <summary>
    /// Bilan affiché près de « Appliquer » quand il est actif (J54, étape 4 ; D73) : valeurs écrites, valeurs non écrites et cases « Créer … » non cochées qui en retiennent. Texte fixe, sans montant ; <paramref name="avecChoixLogement"/>
    /// : relecture d'une liasse ou d'un bilan (logement choisi), sinon forme générique (déclaration, avis).
    /// </summary>
    public static string PhraseBilan(int ecrites, int nonEcrites, bool avecChoixLogement, System.Collections.Generic.IReadOnlyList<string> casesEnAttente)
    {
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        var debut = ecrites == 1
            ? "À « Appliquer », " + ecrites.ToString(ci) + " valeur sera reprise"
            : "À « Appliquer », " + ecrites.ToString(ci) + " valeurs seront reprises";
        if (nonEcrites == 0)
        {
            return debut + ".";
        }

        var non = nonEcrites.ToString(ci) + (nonEcrites == 1 ? " ne le sera pas" : " ne le seront pas");
        if (casesEnAttente.Count == 0)
        {
            var motif = avecChoixLogement
                ? "lignes décochées, non trouvées ou non applicables à ce logement"
                : "lignes décochées ou non trouvées";
            return debut + " ; " + non + " (" + motif + " : voir la colonne « Remarque »).";
        }

        var noms = string.Join(" et ", casesEnAttente.Select(c => "« " + c + " »"));
        return casesEnAttente.Count == 1
            ? debut + " ; " + non + ". Case " + noms + " non cochée (ci-dessus) : cochez-la pour reprendre les valeurs qui en dépendent."
            : debut + " ; " + non + ". Cases " + noms + " non cochées (ci-dessus) : cochez-les pour reprendre les valeurs qui en dépendent.";
    }

    public const string PhraseAucuneCochee = "Aucune ligne cochée : cochez au moins une ligne à reprendre.";

    public const string PrefixeAucuneLigneApplicable = "Aucune ligne n'est applicable à ce logement : ";

    public const string SeparateurMotifs = " ; ";

    public static string PhraseNonConfirme(string libelleConfirmation) => $"Case « {libelleConfirmation} » non cochée : cochez-la pour pouvoir importer.";

    public const string DebutResume = "Contrôles de cohérence : ";

    public static string ResumeReussis(int n) => n.ToString(System.Globalization.CultureInfo.InvariantCulture) + (n > 1 ? " réussis" : " réussi");

    public static string ResumeNonEvaluables(int n) => n.ToString(System.Globalization.CultureInfo.InvariantCulture) + (n > 1 ? " non évaluables" : " non évaluable");

    public static string ResumeEcarts(int n) => n.ToString(System.Globalization.CultureInfo.InvariantCulture) + " en écart";

    public const string PrefixeInformatif = "Informatif : ";

    public const string PhraseReussi = "réussi";

    public static string PhraseNonVerifiable(int nonLues) =>
        "non vérifiable, " + nonLues.ToString(System.Globalization.CultureInfo.InvariantCulture) + (nonLues > 1 ? " lignes non lues" : " ligne non lue");

    /// <summary>J53 (étape 2b) : le contrôle nomme les lignes non lues (intitulé court et code de ligne, jamais un montant) pour que la relecture dise quoi vérifier.</summary>
    public static string PhraseNonVerifiable(IReadOnlyList<string> lignesNonLues)
    {
        var nommees = lignesNonLues.Take(PlafondLignesNommees).ToList();
        if (lignesNonLues.Count > PlafondLignesNommees)
        {
            nommees.Add("… et " + (lignesNonLues.Count - PlafondLignesNommees).ToString(System.Globalization.CultureInfo.InvariantCulture) + (lignesNonLues.Count - PlafondLignesNommees > 1 ? " autres" : " autre"));
        }

        return PhraseNonVerifiable(lignesNonLues.Count) + (nommees.Count > 0 ? " : " + string.Join(SeparateurMotifs, nommees) : string.Empty);
    }

    /// <summary>Nombre maximal de lignes non lues nommées dans la phrase d'un contrôle ; les suivantes sont comptées (« … et N autres », « … et 1 autre » au singulier).</summary>
    public const int PlafondLignesNommees = 5;

    public static string PhraseEcart(string ecart) => "en écart de " + ecart + " €";

    public const string NomGrille = "Valeurs lues dans le document";
}
