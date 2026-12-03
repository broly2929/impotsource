namespace ImpotSource.Presentation.Modules.Lmnp.Phrases;

/// <summary>
/// Gabarits des phrases du résultat en phrases de la location meublée (D50, J32), copiés mot pour mot du rapport du verificateur-fiscal du 2026-12-03 (§ C) et de ses retouches (phrase du régime simplifié par colonne, L12b, I4b) ; les jetons entre
/// accolades sont remplacés par les montants lus dans le résultat. Fichier produit par extraction du rapport (aucune saisie à la main).
/// </summary>
internal static class GabaritsPhrasesLmnp
{
    internal const string L1 = "Pour {personne}, le résultat de la location meublée de {N} au régime réel est un bénéfice de {MontantAffecte} (résultat fiscal) ; case de la déclaration : {CaseAffectation}.";

    internal const string L1b = "Pour {personne}, le résultat de la location meublée de {N} au régime réel est un déficit de {MontantAffecte} (résultat fiscal) ; case de la déclaration : {CaseAffectation}.";

    internal const string L1d = "Ce déficit ne se déduit pas de vos autres revenus : il se reporte sur les revenus de location meublée non professionnelle des années suivantes, pendant une durée fixée par la loi.";

    internal const string L1c = "Pour {personne}, le résultat de la location meublée de {N} au régime réel est nul : aucune case de résultat n'est remplie.";

    internal const string L2 = "Loyers retenus : {Recettes} (recettes) ; charges déduites : {Charges}.";

    internal const string L3 = "Amortissement de l'année (dotation aux amortissements) : {Dotation} ; part déduite cette année : {DotationDeduite}.";

    internal const string L4 = "La part déductible de l'amortissement est limitée à {Limite} (loyers moins les autres charges des logements) ; un montant de {Differe} est mis de côté pour les années suivantes (amortissement différé).";

    internal const string L5 = "Un montant de {DifferesImputes} d'amortissement mis de côté les années passées est déduit cette année (amortissements différés imputés).";

    internal const string L6 = "Amortissement mis de côté restant pour « {Libelle} » à la fin de {N} : {StockFin}. Il n'est pas recopié automatiquement d'une année sur l'autre.";

    internal const string L7 = "Un montant de {DeficitsImputes} de déficits des années passées est déduit du résultat de {N} (déficits antérieurs imputés).";

    internal const string L8 = "Déficit de {N} reportable sur les revenus de location meublée des années suivantes : {Montant}.";

    internal const string L9 = "Un montant de {SoldePerdu} de déficit de {année de 5GA} n'a pas été déduit dans le délai fixé par la loi : il est perdu.";

    internal const string L11 = "Contrôle du cumul repris du comptable pour « {Bien} » : cumul calculé {AmortDebutCalcule}, cumul saisi {CumulComptable}, écart {Ecart}.";

    internal const string L12 = "Le résultat de ce module entre dans le calcul de l'impôt après un clic sur « Reprendre dans l'impôt sur le revenu ».";

    internal const string L12b = "Le résultat de ce module est repris dans le module Impôt sur le revenu.";

    internal const string MN = "Au régime simplifié (micro-BIC), vous déclarez {RecettesMicro} de loyers ; une somme forfaitaire de {AbattementMicro} est retirée pour les charges (abattement forfaitaire) ; reste : {MicroNet}.";

    internal const string MO = "Au régime simplifié (micro-BIC), votre conjoint ou partenaire déclare {RecettesMicro} de loyers ; une somme forfaitaire de {AbattementMicro} est retirée pour les charges (abattement forfaitaire) ; reste : {MicroNet}.";

    internal const string MP = "Au régime simplifié (micro-BIC), les personnes à votre charge déclarent {RecettesMicro} de loyers ; une somme forfaitaire de {AbattementMicro} est retirée pour les charges (abattement forfaitaire) ; reste : {MicroNet}.";

    internal const string Rc = "Au régime réel, le résultat déjà calculé saisi pour {personne} est repris tel quel dans le calcul de l'impôt.";

    internal const string I1 = "Dans le calcul de l'impôt de votre foyer, le résultat de location meublée retenu est de {X} (résultat de la location meublée).";

    internal const string I1b = "Dans le calcul de l'impôt de votre foyer, la location meublée n'ajoute aucun revenu : résultat retenu {X} (résultat de la location meublée).";

    internal const string I2 = "Les contributions sociales sur ce résultat sont calculées sur {X} (assiette des prélèvements sociaux de la location meublée).";

    internal const string I2b = "Aucune part de ce résultat n'entre dans les prélèvements sociaux calculés avec l'impôt : il relève des revenus soumis aux cotisations sociales.";

    internal const string I3 = "Déficit restant à reporter : {libellé de la ligne} : {montant}.";

    internal const string I4 = "Votre impôt sur les revenus de {N}, tous revenus du foyer compris, est estimé à {X} (impôt sur le revenu net).";

    internal const string I4b = "Vos crédits d'impôt dépassent de {X} votre impôt sur les revenus de {N} (impôt sur le revenu net négatif).";

    internal const string I5 = "Prélèvements sociaux de votre foyer, tous revenus du patrimoine compris : {X}.";

    internal const string IrNonCalcule = "Le calcul de l'impôt du foyer s'affichera quand la saisie du module Impôt sur le revenu sera complète.";

    internal const string ModuleIncomplet = "Le résultat s'affichera quand la saisie sera complète.";

    internal const string MentionLegale = "Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi.";

    internal const string MentionNeConseillePas = "ImpotSource simule, il ne conseille pas.";

}
