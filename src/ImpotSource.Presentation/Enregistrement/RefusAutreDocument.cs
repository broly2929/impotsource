using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>
/// Refus nommé d'un document d'un autre type connu (J54, D73) : quand le PDF choisi n'est pas celui que le bouton importe, mais qu'il est reconnu par la lecture d'un autre bouton (déclaration de revenus, avis d'impôt sur le
/// revenu, avis de taxe foncière, liasse 2033, bilan de cabinet), le refus dit ce que c'est, dans quel module et par quel bouton l'importer. Reconnaissance sur la <b>même extraction</b> que la lecture du bouton, par la
/// reconnaissance de la déclaration (<see cref="AnalyseDeclaration.EstDeclaration"/>) puis par les descripteurs des autres modules de <see cref="RegistreDescripteurs.Tous"/> : le document est reconnu dès que son identité l'est
/// (même si son millésime est refusé ou sa lecture impossible). Un PDF inconnu n'est jamais nommé. Aucun texte du PDF n'est repris.
/// </summary>
internal static class RefusAutreDocument
{
    private const string NomModuleIr = "Impôt sur le revenu";
    private const string NomModuleTaxeFonciere = "Taxe foncière";
    private const string NomModuleLmnp = "Location meublée";

    private const string FamilleAvisIr = "avis-impot-revenu-";
    private const string FamilleAvisTf = "avis-taxe-fonciere-";
    private const string FamilleLiasse = "liasse-2033-";
    private const string FamilleCabinet = "bilan-cabinet-";

    /// <summary>Vrai si la lecture du bouton a refusé le document faute de le reconnaître (aucun repère d'identité, ou identité partielle sans format présent) : seul cas où un autre type peut être nommé.</summary>
    internal static bool PeutNommer(ResultatLecture refus) =>
        !refus.EstReconnu && !refus.FormatPresent && refus.Motif is MotifImport.DocumentNonReconnu or MotifImport.RepereIdentiteManquant;

    /// <summary>
    /// Refus nommé du document, ou nul s'il n'est d'aucun autre type connu. <paramref name="moduleDuBouton"/> : module du bouton cliqué (ses propres descripteurs ne sont pas retestés) ;
    /// <paramref name="declarationNommee"/> : vrai si le bouton n'importe pas la déclaration (location meublée, taxe foncière), qui est alors nommée ; le bouton de l'impôt sur le revenu l'importe lui-même.
    /// </summary>
    internal static ErreurImport? Nommer(ExtractionMots extraction, ModuleCible moduleDuBouton, bool declarationNommee)
    {
        ArgumentNullException.ThrowIfNull(extraction);
        if (declarationNommee && AnalyseDeclaration.EstDeclaration(extraction.Mots))
        {
            return Refus(Message("la déclaration de revenus", "la", NomModuleIr, TextesImportAvisImpotRevenu.LibelleImporterAvis));
        }

        foreach (var descripteur in RegistreDescripteurs.Tous().Where(d => d.Module != moduleDuBouton))
        {
            // Toutes les versions publiées d'un document lisent encore (J53 : un avis à intitulés en texte reste lisible à côté de l'avis sans intitulé) ; chacune est essayée seule (le moteur refuse un document que plusieurs reconnaissent).
            if (Message(descripteur) is { } message
                && Versions(descripteur).Any(v => EstReconnu(MoteurLecture.Lire(extraction, [v]))))
            {
                return Refus(message);
            }
        }

        return null;
    }

    /// <summary>Identité du document reconnue : lu, ou refusé après reconnaissance (format présent, millésime, valeurs), jamais « ni reconnu, ni refusé pour son identité ». Les refus généraux (sans texte, glyphes, trop de mots) ne comptent pas.</summary>
    private static bool EstReconnu(ResultatLecture lecture) =>
        lecture.EstReconnu || lecture.FormatPresent || lecture.Motif is MotifImport.MillesimeDifferent or MotifImport.PlusieursBiens or MotifImport.AucuneValeurReconnue;

    private static IEnumerable<DescripteurDocument> Versions(DescripteurDocument d) =>
        RegistreDescripteurs.ToutesLesVersions().Where(v => v.Id == d.Id && v.Version < d.Version).Prepend(d);

    private static ErreurImport Refus(string message) => new(MotifImport.AutreFormulaire, message);

    private static string? Message(DescripteurDocument d) => d.Id switch
    {
        var id when id.StartsWith(FamilleAvisIr, StringComparison.Ordinal) => Message("un avis d'impôt sur le revenu", "le", NomModuleIr, TextesImportAvisImpotRevenu.LibelleImporterAvis),
        var id when id.StartsWith(FamilleAvisTf, StringComparison.Ordinal) => Message("un avis de taxe foncière", "le", NomModuleTaxeFonciere, TextesImportTaxeFonciere.LibelleImporterAvis),
        var id when id.StartsWith(FamilleLiasse, StringComparison.Ordinal) => Message("une liasse fiscale 2033", "la", NomModuleLmnp, TextesImportLmnp.LibelleImporterLiasse),
        var id when id.StartsWith(FamilleCabinet, StringComparison.Ordinal) => Message("un bilan de cabinet", "le", NomModuleLmnp, TextesImportLmnp.LibelleImporterLiasse),
        _ => null,
    };

    /// <summary>« Ce document est <paramref name="nature"/> : importez-<paramref name="pronom"/> dans le module <paramref name="module"/>, par « <paramref name="bouton"/> ». »</summary>
    private static string Message(string nature, string pronom, string module, string bouton) =>
        string.Create(CultureInfo.InvariantCulture, $"Ce document est {nature} : importez-{pronom} dans le module {module}, par « {bouton} ».");
}
