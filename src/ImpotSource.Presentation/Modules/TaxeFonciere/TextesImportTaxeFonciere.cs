using System.Collections.Generic;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

/// <summary>Textes fixes de l'import de l'avis de taxe foncière dans le module (J38, D57) : la vue n'écrit aucun texte. Neutres, sans verbe de conseil ; aucune règle fiscale.</summary>
public static class TextesImportTaxeFonciere
{
    /// <summary>Libellé du bouton du module (vue experte et parcours par questions).</summary>
    public const string LibelleImporterAvis = "Importer un avis de taxe foncière (PDF)…";

    /// <summary>Contenu du bouton (J47) : le libellé précédé du « _ » de la touche d'accès (I) ; le nom accessible garde <see cref="LibelleImporterAvis"/>.</summary>
    public const string BoutonImporterAvis = "_" + LibelleImporterAvis;

    /// <summary>Infobulle du bouton quand l'import est possible.</summary>
    public const string InfobulleImporterAvis =
        "Lit un avis de taxe foncière au format PDF, vous montre les valeurs lues, puis complète les champs que vous cochez ; rien n'est écrit avant « Appliquer », aucune copie du PDF n'est conservée.";

    /// <summary>Raison de l'inactivité du bouton, dite avant tout choix de fichier : l'import complète un foyer ouvert, il n'en crée pas.</summary>
    public const string InfobulleAucunFoyer = "Aucun foyer ouvert : ouvrez ou créez un foyer avant d'importer un avis de taxe foncière.";

    /// <summary>Rappel propre au module (en plus de ceux de la lecture de l'avis) : d'où viennent le revenu fiscal de référence et les parts.</summary>
    public const string RappelRfrEtParts =
        "Le revenu fiscal de référence et le nombre de parts se reprennent du module Impôt sur le revenu (bouton « Reprendre de l'impôt sur le revenu ») ou, plus tard, de l'avis d'impôt sur le revenu : ils ne sont pas lus sur l'avis de taxe foncière.";

    /// <summary>Rappel en tête de la relecture (J54, étape 3) : le revenu net cadastral reste à saisir, l'avis n'en propose aucune valeur ; dit où le saisir et d'où il se déduit.</summary>
    public const string RappelRevenuNetASaisir =
        "Le revenu net cadastral reste à saisir : l'avis n'en propose aucune valeur (voir la ligne « Revenu net cadastral »). Après « Appliquer », saisissez-le dans le champ « Revenu net cadastral » de la vue experte ou dans la question « " + Parcours.DefinitionsParcoursTaxeFonciere.TexteQuestionRevenuNet +
        " » du parcours ; il est égal à la moitié de la valeur locative cadastrale du bien (CGI art. 1388) : voir « J'ai la valeur locative cadastrale ».";

    /// <summary>Message après « Appliquer » un avis quand le revenu net cadastral est resté vide (J54, étape 3) : phrase fixe, la vue n'écrit aucun texte.</summary>
    public const string MessageRevenuNetASaisir =
        "Le revenu net cadastral reste à saisir : il n'a pas été écrit. Saisissez-le dans le champ « Revenu net cadastral » de la vue experte ou dans la question « " + Parcours.DefinitionsParcoursTaxeFonciere.TexteQuestionRevenuNet +
        " » du parcours ; il est égal à la moitié de la valeur locative cadastrale du bien (CGI art. 1388) : voir « J'ai la valeur locative cadastrale ».";

    /// <summary>Précision ajoutée au détail d'un comparatif calculé avec le revenu net proposé d'après les bases (J54, étape 3) : le comparatif n'est pas recalculé si la ligne est décochée ensuite (V173).</summary>
    public const string NoteRevenuNetPropose = "calculé avec le revenu net proposé, s'il est coché à l'ouverture";

    /// <summary>Intitulés des contrôles de comparaison au recalcul du module.</summary>
    public const string IntituleImpot = "Montant de votre impôt comparé au recalcul du module";

    public const string IntituleAPayer = "Montant à payer comparé au recalcul du module";

    public const string IntituleFrais = "Total des frais de gestion comparé au recalcul du module";

    /// <summary>Phrase d'un recalcul impossible faute de revenu net (jamais deviné).</summary>
    public const string PhraseRevenuNetAbsent = "non évaluable, saisissez le revenu net";

    public static string PhraseRefus(string message) => "non évaluable, le module refuse le recalcul : " + message;

    public const string PhraseSaisieIncomplete = "non évaluable, la saisie du module est incomplète ou invalide : corrigez les champs signalés";

    public const string PhraseValeurRefusee = "non évaluable, une valeur lue n'est pas acceptée par le champ du module";

    /// <summary>Réserve portée par une ligne dont le montant diffère du recalcul du module.</summary>
    public const string MotifEcartRecalcul = "montant différent du recalcul du module : à vérifier";
}
