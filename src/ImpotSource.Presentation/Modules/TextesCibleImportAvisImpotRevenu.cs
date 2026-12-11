namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Textes fixes de la cible d'import de l'avis d'impôt sur le revenu composée par la coquille (J39, passe B ; D58) : ceux qui nomment la taxe foncière ou le revenu fiscal de référence recalculé, placés hors de l'espace
/// du module Impôt sur le revenu (qui ne connaît pas la taxe foncière). La vue n'écrit aucun texte. Neutres, sans verbe de conseil ; aucune règle fiscale.
/// </summary>
public static class TextesCibleImportAvisImpotRevenu
{
    /// <summary>Intitulé du contrôle de comparaison du revenu fiscal de référence lu au recalcul du module.</summary>
    public const string IntituleRfr = "Revenu fiscal de référence comparé au recalcul du module Impôt sur le revenu";

    /// <summary>Phrase du contrôle quand le module n'a aucun résultat (foyer incomplet ou refusé).</summary>
    public const string PhraseSansResultat = "non évaluable : le module Impôt sur le revenu n'a pas de résultat";

    /// <summary>Rappel : où vont le revenu fiscal de référence et le nombre de parts d'un avis des revenus du millésime, et ce qui n'est jamais écrit (J39b : les parts sont proposées ; J54 : le nombre d'enfants l'est aussi, à la case 0CF, mais l'impôt et les taux jamais).</summary>
    public const string RappelPlacementRfr =
        "Le revenu fiscal de référence est proposé au champ de la zone « Ma situation » du module Taxe foncière ; le nombre de parts l'est au champ « Nombre de parts » de la même zone ; l'impôt net, l'impôt dû et les taux ne sont jamais écrits.";

    /// <summary>Phrase unique de l'écran de relecture d'un avis des revenus du millésime (J53 étape 4 ; D58) : ce que l'avis fait (valeurs proposées à la taxe foncière, comparées au calcul) et ne fait pas (impôt non comparé, saisie de l'impôt sur le revenu depuis la déclaration). Vocabulaire de D60.</summary>
    public const string PhraseUsageAvisDeLAnnee =
        "Cet avis propose des cases : le revenu fiscal de référence et le nombre de parts au module Taxe foncière (comparés au calcul du module Impôt sur le revenu), et des cases de l'impôt sur le revenu, non cochées, à vérifier une à une ; l'impôt de l'avis est lu sans être comparé. Après « Appliquer », un contrôle de bouclage compare le revenu imposable et l'impôt avant réductions recalculés avec votre saisie à ceux de l'avis. La déclaration de revenus reste le document le plus complet à importer.";

    /// <summary>Phrase de destination, en tête de la relecture d'un avis des revenus du millésime (J46) : les valeurs cochées vont à la taxe foncière, jamais à l'impôt sur le revenu.</summary>
    public const string PhraseDestination =
        "Les valeurs cochées seront écrites : le revenu fiscal de référence et le nombre de parts dans le module Taxe foncière (zone « Ma situation »), les cases du détail des revenus, de la situation et des réductions dans le module Impôt sur le revenu. Un contrôle de bouclage s'affiche après « Appliquer ».";

    /// <summary>Message du module Impôt sur le revenu après « Appliquer » un avis du millésime (J46 ; J54 : et dans l'impôt sur le revenu) : ce qui a été écrit dans la taxe foncière ; si rien ne change dans la taxe foncière, dit que les valeurs sont déjà identiques (jamais appelé pour l'avis 2024).</summary>
    public static string MessageApresImport(bool rfrEcrit, bool partsEcrites, bool impotSurLeRevenuEcrit = false, string? controleDeBouclage = null)
        => MessageSansControle(rfrEcrit, partsEcrites, impotSurLeRevenuEcrit) + (controleDeBouclage is null ? string.Empty : " " + controleDeBouclage);

    private static string MessageSansControle(bool rfrEcrit, bool partsEcrites, bool impotSurLeRevenuEcrit)
    {
        if (!rfrEcrit && !partsEcrites)
        {
            return impotSurLeRevenuEcrit
                ? "Avis appliqué : cases de l'impôt sur le revenu écrites, à vérifier. Taxe foncière inchangée."
                : "Avis appliqué : valeurs déjà identiques dans Taxe foncière. Impôt sur le revenu inchangé.";
        }

        var quoi = rfrEcrit && partsEcrites ? "revenu fiscal de référence et nombre de parts écrits" : rfrEcrit ? "revenu fiscal de référence écrit" : "nombre de parts écrit";
        return "Avis appliqué : " + quoi + " dans Taxe foncière, zone « Ma situation », à vérifier. "
            + (impotSurLeRevenuEcrit ? "Cases de l'impôt sur le revenu écrites, à vérifier." : "Impôt sur le revenu inchangé.");
    }

    /// <summary>Intitulé du contrôle de comparaison du nombre de parts lu au recalcul du module (J39b).</summary>
    public const string IntituleParts = "Nombre de parts comparé au recalcul du module Impôt sur le revenu";

    /// <summary>Phrase du contrôle des parts quand le nombre de parts n'a pas de valeur sur l'avis lu (absent, ambigu ou hors zone).</summary>
    public const string PhrasePartsNonLues = "non évaluable : le nombre de parts n'a pas été lu sur l'avis";

    /// <summary>Phrase du contrôle des parts en écart (écart déjà mis en forme).</summary>
    public static string PhraseEcartParts(string ecart) => "en écart de " + ecart + " part(s)";

    /// <summary>Réserve portée par la ligne du nombre de parts quand il diffère du recalcul du module (nombres déjà mis en forme).</summary>
    public static string MotifEcartParts(string calcule, string lu) => $"Nombre de parts différent du recalcul du module Impôt sur le revenu (calculé {calcule}, lu {lu})";

    /// <summary>Réserve portée par la ligne du revenu fiscal de référence quand il diffère du recalcul du module (montants déjà mis en forme).</summary>
    public static string MotifEcartRfr(string calcule, string lu) => $"Revenu fiscal de référence différent du recalcul du module Impôt sur le revenu (calculé {calcule}, lu {lu})";

    /// <summary>Motif d'une case de location meublée non proposée parce que le module Location meublée suit déjà des logements (J54, étape 2a).</summary>
    public const string MotifLogementsSuivis =
        "non proposée : un logement existe déjà dans la Location meublée ; vos logements sont suivis dans le module Location meublée, les recettes se saisissent dans ce module, l'avis ne les écrit pas dans les cases de location meublée de l'impôt sur le revenu.";

    /// <summary>Motif d'une case de scolarité non proposée parce qu'une résidence alternée est saisie (J54, étape 2a).</summary>
    public const string MotifResidenceAlternee =
        "non proposée : un enfant en résidence alternée est saisi (case 0CH) ; la réduction ne se décompose plus par niveau d'études à partir du seul montant ; saisissez les cases de scolarité vous-même.";

    /// <summary>Contrôle de bouclage (J54, passe b) : le revenu imposable et l'impôt avant réductions recalculés avec la saisie sont ceux de l'avis.</summary>
    public const string BouclageEgal = "Contrôle : le revenu imposable et l'impôt avant réductions recalculés avec votre saisie sont ceux de l'avis.";

    /// <summary>Contrôle de bouclage : l'un des deux diffère.</summary>
    public const string BouclageEcart =
        "Contrôle : l'impôt recalculé avec votre saisie diffère de celui de l'avis (revenu imposable ou impôt avant réductions) : votre saisie est sans doute incomplète. La déclaration de revenus est le document le plus complet à importer : utilisez le même bouton.";

    /// <summary>Contrôle de bouclage : une valeur de l'avis n'a pas été lue ou le calcul du module est incomplet.</summary>
    public const string BouclageNonEvaluable =
        "Contrôle : le revenu imposable et l'impôt avant réductions n'ont pas pu être comparés à ceux de l'avis (valeur non lue ou saisie incomplète). La déclaration de revenus est le document le plus complet à importer : utilisez le même bouton.";
}
