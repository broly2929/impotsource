using System;

namespace ImpotSource.Presentation.Import;

/// <summary>Motif d'échec d'un import de déclaration PDF (D32).</summary>
public enum MotifImport
{
    /// <summary>Fichier introuvable, illisible ou trop volumineux (lecture par le stockage, 16 Mio).</summary>
    FichierIllisible,

    /// <summary>Le fichier n'est pas un PDF lisible.</summary>
    PasUnPdf,

    /// <summary>PDF protégé par mot de passe.</summary>
    PdfChiffre,

    /// <summary>PDF sans texte (scanné ou image).</summary>
    PdfSansTexte,

    /// <summary>Autre document que la déclaration de revenus (avis d'impôt : renvoi à D7 ; 2044, accusé de réception, avis de situation déclarative…).</summary>
    AutreFormulaire,

    /// <summary>Millésime du PDF ni celui du ViewModel ni le précédent, ou illisible ; pour un document décrit par un descripteur (J36) : année lue différente de celle attendue, ou libellé de l'année introuvable.</summary>
    MillesimeDifferent,

    /// <summary>Aucune case reprise ni à vérifier : rien à appliquer.</summary>
    AucuneCaseReconnue,

    /// <summary>Texte hostile ou aberrant : plus de cases distinctes lues que le plafond admis (D32, précisions de J13).</summary>
    TropDeCases,

    /// <summary>Document décrit par un descripteur (J36) : aucun descripteur reconnu, ou plusieurs (jamais de choix au hasard).</summary>
    DocumentNonReconnu,

    /// <summary>Document décrit par un descripteur (J36) : au moins un repère d'identité obligatoire est manquant, aucun descripteur n'est entièrement reconnu.</summary>
    RepereIdentiteManquant,

    /// <summary>Document reconnu (J36) mais aucun poste n'a de valeur ni de candidat : rien à proposer.</summary>
    AucuneValeurReconnue,

    /// <summary>PDF (J37, D55) dont des chiffres sont écrits avec une police sans correspondance Unicode que le repli par nom de glyphe ne sait pas lire : refus, saisie manuelle des montants (pas d'OCR, D53).</summary>
    GlyphesIllisibles,

    /// <summary>Avis de taxe foncière (J38, D57) : plus d'un bien porte des valeurs ; l'import s'arrête, rien n'est réparti (saisie à la main).</summary>
    PlusieursBiens,

    /// <summary>Exception imprévue pendant l'extraction ou l'analyse (message fixe, jamais celui de l'exception : D29).</summary>
    AnalyseImpossible,
}

/// <summary>Échec d'import : un <see cref="MotifImport"/> et un message en français destiné à l'utilisateur (jamais de contenu du PDF).</summary>
public sealed class ImportException : Exception
{
    public ImportException(MotifImport motif, string message)
        : base(message)
    {
        Motif = motif;
    }

    public MotifImport Motif { get; }
}
