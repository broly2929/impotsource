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

    /// <summary>Millésime du PDF ni celui du ViewModel ni le précédent, ou illisible.</summary>
    MillesimeDifferent,

    /// <summary>Aucune case reprise ni à vérifier : rien à appliquer.</summary>
    AucuneCaseReconnue,

    /// <summary>Texte hostile ou aberrant : plus de cases distinctes lues que le plafond admis (D32, précisions de J13).</summary>
    TropDeCases,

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
