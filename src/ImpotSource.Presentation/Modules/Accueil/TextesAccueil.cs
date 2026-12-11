namespace ImpotSource.Presentation.Modules.Accueil;

/// <summary>
/// Textes fixes de la page d'accueil (J47, D60 arbitrage 2 (a), cadrage § 3.2 variante A) : la vue n'écrit aucun texte, tout vient d'ici. Vocabulaire de référence (C8) : aucun sigle seul, « module Impôt sur le revenu » en toutes lettres.
/// Chaque tâche a deux constantes : le libellé (nom accessible, annoncé sans marque) et le libellé avec sa touche d'accès (« _ » devant la lettre).
/// </summary>
public static class TextesAccueil
{
    /// <summary>Nom du module dans la barre latérale.</summary>
    public const string Nom = "Accueil";

    public const string TitreCalculer = "Calculer";

    public const string TitreCommencer = "Commencer";

    public const string LibelleConnaitreImpot = "Connaître mon impôt et mon taux";

    /// <summary>Touche d'accès I (impôt).</summary>
    public const string ConnaitreImpot = "Connaître mon _impôt et mon taux";

    public const string LibelleVerifierTaxeFonciere = "Vérifier ma taxe foncière";

    /// <summary>Touche d'accès T (taxe).</summary>
    public const string VerifierTaxeFonciere = "Vérifier ma _taxe foncière";

    public const string LibelleDeclarerLocationMeublee = "Déclarer une location meublée";

    /// <summary>Touche d'accès L (location).</summary>
    public const string DeclarerLocationMeublee = "Déclarer une _location meublée";

    public const string LibelleImporterDocuments = "Importer mes documents";

    /// <summary>Touche d'accès D (documents).</summary>
    public const string ImporterDocuments = "Importer mes _documents";

    public const string LibelleComparerOptions = "Comparer des options";

    /// <summary>Touche d'accès C (comparer).</summary>
    public const string ComparerOptions = "_Comparer des options";

    public const string LibelleOuvrirExemple = "Ouvrir un exemple";

    /// <summary>Touche d'accès E (exemple).</summary>
    public const string OuvrirExemple = "Ouvrir un _exemple";

    public const string TitreEtapes = "Étapes conseillées";

    public const string PhraseOrdre = "L'ordre est conseillé, jamais imposé.";

    /// <summary>Bouton de chaque étape ; jamais grisé.</summary>
    public const string LibelleAller = "Aller";

    public const string EtatAFaire = "À faire";

    public const string EtatFait = "Fait";

    public const string EtatSansObjet = "Sans objet";

    public const string TitreEtape1 = "Importer la déclaration ou partir de zéro";

    public const string TitreEtape2 = "Location meublée, puis reprise dans l'impôt sur le revenu";

    public const string TitreEtape3 = "Impôt sur le revenu";

    public const string TitreEtape4 = "Taxe foncière, avec le revenu fiscal de référence repris de l'impôt sur le revenu";

    public const string PhraseEtape1AFaire = "Aucune saisie pour l'instant : une déclaration importée, un exemple ou vos revenus saisis à la main permettent de commencer.";

    public const string PhraseEtape1Fait = "Un foyer est ouvert ou saisi.";

    public const string PhraseEtape2SansObjet = "Vous avez répondu ne pas avoir de location meublée : cette étape ne vous concerne pas.";

    public const string PhraseEtape2AFaire = "Si vous louez un logement meublé, son résultat se calcule dans ce module, puis ses cases se reprennent dans l'impôt sur le revenu.";

    public const string PhraseEtape2Fait = "Le résultat de la location meublée est calculé et ses cases sont reprises dans l'impôt sur le revenu.";

    public const string PhraseEtape3AFaire = "L'impôt se calcule dès que les cases utiles sont saisies.";

    public const string PhraseEtape3Fait = "Le calcul de l'impôt est à jour.";

    public const string PhraseEtape4AFaire = "Si vous êtes propriétaire, la taxe foncière se vérifie dans ce module.";

    /// <summary>Ajoutée à la phrase de l'étape 4 quand l'impôt sur le revenu a un résultat à reprendre.</summary>
    public const string PhraseEtape4Reprise = " Le revenu fiscal de référence calculé par l'impôt sur le revenu peut y être repris.";

    public const string PhraseEtape4Fait = "Le calcul de la taxe foncière est à jour.";

    public const string TitreImports = "Où importer";

    /// <summary>J54 (D73) : un seul bouton, dans la barre du module Impôt sur le revenu, importe la déclaration de revenus comme l'avis d'impôt ; il reconnaît le document.</summary>
    public const string ImportDeclarationOuAvisImpot = "La déclaration de revenus ou l'avis d'impôt sur le revenu";

    public const string EmplacementDeclarationOuAvisImpot = "Dans la barre du module Impôt sur le revenu : « Importer une déclaration ou un avis d'impôt (PDF)… » (aussi dans le menu Fichier). Le foyer ouvert est complété, jamais remplacé.";

    public const string ImportLiasse = "La liasse ou le bilan de la location meublée";

    public const string EmplacementLiasse = "Dans la barre du module Location meublée.";

    public const string ImportAvisTaxeFonciere = "L'avis de taxe foncière";

    public const string EmplacementAvisTaxeFonciere = "Dans la barre du module Taxe foncière.";

    public const string AllerModuleIr = "Aller au module Impôt sur le revenu";

    public const string AllerModuleLmnp = "Aller au module Location meublée";

    public const string AllerModuleTaxeFonciere = "Aller au module Taxe foncière";
}
