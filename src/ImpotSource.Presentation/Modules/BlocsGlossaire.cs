using System.Collections.Generic;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Glossaire d'un parcours en blocs d'aide (J49), pour la fenêtre d'aide réutilisée : un titre par terme, puis le mot simple, l'explication et « Source : … ». Les textes sont ceux du glossaire, sans rien ajouter ni modifier.
/// </summary>
public static class BlocsGlossaire
{
    /// <summary>Construit les blocs, dans l'ordre des entrées.</summary>
    public static ListeAffichee<BlocAide> Construire(Glossaire glossaire)
    {
        System.ArgumentNullException.ThrowIfNull(glossaire);
        var blocs = new List<BlocAide>();
        foreach (var entree in glossaire.Entrees)
        {
            blocs.Add(new BlocTitre(2, entree.Terme));
            blocs.Add(new BlocParagraphe(entree.MotSimple));
            blocs.Add(new BlocParagraphe(entree.Explication));
            blocs.Add(new BlocParagraphe(entree.SourceAffichee));
        }

        return new ListeAffichee<BlocAide>(blocs);
    }
}
