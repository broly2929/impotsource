using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Garde du registre (J39, étape 0.2) : depuis J38b, l'adaptateur de l'avis de taxe foncière tolère un poste absent du descripteur (D57 décision 4) au lieu de lever une exception. Sans cette garde,
/// une version du descripteur qui perdrait un poste attendu ne serait plus détectée. Chaque descripteur aiguillé vers l'adaptateur doit porter tous les postes que celui-ci attend.
/// </summary>
public class PostesAttendusParAdaptateurTests
{
    [Fact]
    public void Chaque_descripteur_aiguille_vers_l_adaptateur_de_l_avis_porte_les_postes_qu_il_attend()
    {
        // J53 : toutes les versions publiées sont gardées (la version 1 reste lue à côté de la version 2).
        var aiguilles = RegistreDescripteurs.ToutesLesVersions().Where(d => LectureAvisTaxeFonciere.Concerne([d])).ToList();

        // Contrôle positif : les deux versions de l'avis 2026 sont bien aiguillées (sinon la garde serait vacueusement verte).
        Assert.Contains(aiguilles, d => d.Id == "avis-taxe-fonciere-2026" && d.Version == 1);
        Assert.Contains(aiguilles, d => d.Id == "avis-taxe-fonciere-2026" && d.Version == 2);
        // Contrôle positif : la liste attendue est complète (3 dégrèvements + 6 collectivités × 3 + 2 montants).
        Assert.Equal(23, LectureAvisTaxeFonciere.PostesAttendus.Count);
        Assert.Equal(LectureAvisTaxeFonciere.PostesAttendus.Count, LectureAvisTaxeFonciere.PostesAttendus.Distinct().Count());

        foreach (var descripteur in aiguilles)
        {
            var portes = descripteur.Postes.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
            // Version à grille sans intitulé (J53) : les lignes de dégrèvement n'ont pas d'intitulé dans le PDF et ne sont pas attendues.
            var absents = LectureAvisTaxeFonciere.PostesAttendusDe(descripteur).Where(p => !portes.Contains(p)).ToList();
            Assert.True(absents.Count == 0, $"{descripteur.Id} v{descripteur.Version} ne porte pas les postes attendus par l'adaptateur : {string.Join(", ", absents)}.");
        }
    }
}
