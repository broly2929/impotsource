using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>Garde (J53, retouche du 2026-12-09) : la tolérance des glyphes non résolus hors des lignes lues est propre à l'avis de taxe foncière 2026 version 2 (page de l'avis) ; aucun autre descripteur du registre ne la porte.</summary>
public class ToleranceGlyphesDuRegistreTests
{
    [Fact]
    public void Seule_la_page_de_l_avis_du_descripteur_avis_taxe_fonciere_2026_version_2_tolere_les_glyphes()
    {
        var porteurs = RegistreDescripteurs.ToutesLesVersions()
            .SelectMany(d => d.Pages.Where(p => p.TolereGlyphesHorsLignesLues).Select(p => (d.Id, d.Version, Page: p.Id)))
            .ToList();

        Assert.Equal([("avis-taxe-fonciere-2026", 2, "avis")], porteurs);
    }
}
