namespace ImpotSource.Presentation.Modules.Ir;

/// <summary>
/// Textes fixes de l'import de la déclaration de revenus ou de l'avis d'impôt sur le revenu dans le module (J39, passe B ; D58 ; J54, D73 : un seul bouton reconnaît le document) : la vue n'écrit aucun texte. Neutres, sans verbe de conseil ;
/// aucune règle fiscale. Les noms techniques (« Avis ») sont conservés : seul le libellé change.
/// </summary>
public static class TextesImportAvisImpotRevenu
{
    /// <summary>Libellé du bouton du module (vue experte et parcours par questions) ; même forme que « Importer une liasse ou un bilan (PDF)… ».</summary>
    public const string LibelleImporterAvis = "Importer une déclaration ou un avis d'impôt (PDF)…";

    /// <summary>Contenu du bouton (J47) : le libellé précédé du « _ » de la touche d'accès (I) ; le nom accessible garde <see cref="LibelleImporterAvis"/>.</summary>
    public const string BoutonImporterAvis = "_" + LibelleImporterAvis;

    /// <summary>Infobulle du bouton quand l'import est possible.</summary>
    public const string InfobulleImporterAvis =
        "Lit une déclaration de revenus ou un avis d'impôt sur le revenu au format PDF, vous montre les valeurs lues, puis complète les champs que vous cochez ; un avis de l'année propose des cases, jamais cochées d'office ; rien n'est écrit avant « Appliquer », aucune copie du PDF n'est conservée.";

    /// <summary>Raison de l'inactivité du bouton, dite avant tout choix de fichier : l'import complète un foyer ouvert, il n'en crée pas.</summary>
    public const string InfobulleAucunFoyer = "Aucun foyer ouvert : ouvrez ou créez un foyer avant d'importer une déclaration ou un avis d'impôt.";

    /// <summary>Phrase du contrôle quand le revenu fiscal de référence n'a pas de valeur sur l'avis lu.</summary>
    public const string PhraseRfrNonLu = "non évaluable : le revenu fiscal de référence n'a pas été lu sur l'avis";

    /// <summary>Rappel : ce qui est comparé au recalcul, et ce qui ne l'est pas (J39b : les parts rejoignent le revenu fiscal de référence ; l'impôt net et l'impôt dû sont lus sans comparaison).</summary>
    public const string RappelComparaison =
        "Le revenu fiscal de référence et le nombre de parts sont comparés au recalcul du module Impôt sur le revenu ; l'impôt net et l'impôt dû sont lus sans comparaison (périmètre non établi par une source admise), le nombre d'enfants est confirmé par les parts recalculées avant d'être proposé et les taux imprimés ne sont jamais comparés. Après « Appliquer », le revenu imposable et l'impôt avant réductions recalculés avec votre saisie sont comparés à ceux de l'avis (contrôle de bouclage, qui ne bloque rien).";
}
