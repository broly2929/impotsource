using System;
using System.Globalization;
using System.Resources;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

/// <summary>
/// Guide d'utilisation du module Taxe foncière (J49), embarqué dans l'assembly comme celui de la location meublée : le fichier <c>docs/guide/guide-taxe-fonciere.md</c> est référencé par <c>GuideTaxeFonciere.resx</c>
/// (<c>ResXFileRef</c>), sans accès réseau ni lecture de fichier à l'exécution. Source unique : le fichier markdown du dépôt, affiché tel quel.
/// </summary>
public static class GuideTaxeFonciere
{
    private static readonly Lazy<string> TexteEmbarque = new(() =>
        new ResourceManager("ImpotSource.Presentation.Modules.TaxeFonciere.GuideTaxeFonciere", typeof(GuideTaxeFonciere).Assembly).GetString("GuideTaxeFonciere", CultureInfo.InvariantCulture)
        ?? throw new InvalidOperationException("Ressource du guide de la taxe foncière absente."));

    private static readonly Lazy<ListeAffichee<BlocAide>> BlocsAnalyses = new(() => AnalyseurAide.Analyser(Texte));

    /// <summary>Texte markdown du guide (tel que le fichier du dépôt).</summary>
    public static string Texte => TexteEmbarque.Value;

    /// <summary>Blocs du guide, construits une seule fois.</summary>
    public static ListeAffichee<BlocAide> Blocs => BlocsAnalyses.Value;
}
