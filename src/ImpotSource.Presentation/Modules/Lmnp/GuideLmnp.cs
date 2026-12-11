using System;
using System.Globalization;
using System.Resources;

namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>
/// Guide d'utilisation du module Location meublée (D44, J22), embarqué dans l'assembly : le fichier <c>docs/guide/guide-lmnp.md</c> est référencé par <c>GuideLmnp.resx</c> (<c>ResXFileRef</c>),
/// sans accès réseau ni lecture de fichier à l'exécution. Source unique : le fichier markdown du dépôt.
/// </summary>
public static class GuideLmnp
{
    private static readonly Lazy<string> TexteEmbarque = new(() =>
        new ResourceManager("ImpotSource.Presentation.Modules.Lmnp.GuideLmnp", typeof(GuideLmnp).Assembly).GetString("GuideLmnp", CultureInfo.InvariantCulture)
        ?? throw new InvalidOperationException("Ressource du guide de la location meublée absente."));

    private static readonly Lazy<ListeAffichee<BlocAide>> BlocsAnalyses = new(() => AnalyseurAide.Analyser(Texte));

    /// <summary>Texte markdown du guide (tel que le fichier du dépôt).</summary>
    public static string Texte => TexteEmbarque.Value;

    /// <summary>Blocs du guide, construits une seule fois.</summary>
    public static ListeAffichee<BlocAide> Blocs => BlocsAnalyses.Value;
}
