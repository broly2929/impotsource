using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>Aides de test de l'adaptateur de l'avis d'impôt sur le revenu (J39, passe A).</summary>
internal static class AvisIr
{
    internal const string MotifHorsMillesime = "concerne la déclaration des revenus 2026, hors du millésime de l'application";

    internal static ResultatAvisImpotRevenu Lire(AvisImpotRevenuFictif avis) => LectureAvisImpotRevenu.Lire(avis.Extraction());

    /// <summary>Paramètres du millésime 2025 (forfait de 10 %, micro-BIC, scolarité, quotient familial) tels que le module les tient.</summary>
    internal static ParametresLectureAvis Parametres { get; } = ParametresLectureAvis.De(Outils.Parametres, ImpotSource.Regles.FabriqueParametres.Lmnp(2025));

    /// <summary>Lecture avec les paramètres du millésime : seule forme qui propose les cases du détail des revenus (J54, étape 2a).</summary>
    internal static ResultatAvisImpotRevenu LireAvecParametres(AvisImpotRevenuFictif avis) =>
        LectureAvisImpotRevenu.Lire(avis.Extraction(), [AvisImpotRevenuFictif.Descripteur()], Parametres);

    internal static ResultatAvisImpotRevenu Reconnu(AvisImpotRevenuFictif avis)
    {
        var r = Lire(avis);
        Assert.True(r.EstReconnu, "Avis attendu reconnu, refus : " + r.Motif + " " + r.Message);
        return r;
    }

    internal static ValeurAvis V(ResultatAvisImpotRevenu r, string poste)
    {
        Assert.True(r.EstReconnu, "Avis attendu reconnu, refus : " + r.Motif + " " + r.Message);
        return Assert.Single(r.Valeurs, v => v.PosteId == poste);
    }

    internal static IEnumerable<ValeurAvis> Deficits(ResultatAvisImpotRevenu r) => r.Valeurs.Where(v => v.PosteId.StartsWith("deficit-", StringComparison.Ordinal));

    internal static ControleAvis C(ResultatAvisImpotRevenu r, string id) => Assert.Single(r.Controles, c => c.Id == id);
}
