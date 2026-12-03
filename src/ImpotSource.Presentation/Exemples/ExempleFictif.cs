using System;
using System.Globalization;
using System.Resources;
using System.Text;

namespace ImpotSource.Presentation.Exemples;

/// <summary>
/// Foyer type fictif ouvert d'un clic (J33, D50, choix 6 (a)). Le contenu est un <b>contenu de fichier du foyer</b> (format de <c>ContenuFoyer</c>, en clair, mêmes versions de contenu que celles écrites par « Enregistrer »), embarqué dans
/// l'assembly (<c>ContenusExemples.resx</c>, une ressource par exemple) et relu par le même chemin qu'un fichier (<c>ContenuFoyer.LireContenu</c>). Ce type ne porte aucune valeur fiscale ni aucun résultat.
/// </summary>
/// <param name="Identifiant">Identifiant stable (aussi le nom de la ressource) ; jamais affiché.</param>
/// <param name="Titre">Titre affiché.</param>
/// <param name="Phrase">Phrase de présentation affichée sous le titre.</param>
/// <param name="IdentifiantModule">Identifiant du module de la coquille qui s'ouvre sur son parcours par questions (« ir », « lmnp », « taxe-fonciere »).</param>
/// <param name="GoldenOrigine">Nom (sans extension) du golden fictif dont le contenu est tiré ; sert aux tests, jamais à l'exécution.</param>
public sealed record ExempleFictif(string Identifiant, string Titre, string Phrase, string IdentifiantModule, string GoldenOrigine)
{
    private static readonly ResourceManager Ressources = new("ImpotSource.Presentation.Exemples.ContenusExemples", typeof(ExempleFictif).Assembly);

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Contenu du fichier du foyer de l'exemple (JSON UTF-8), tel que le lirait <c>ContenuFoyer.LireContenu</c>.</summary>
    internal byte[] Contenu() =>
        Utf8.GetBytes(Ressources.GetString(Identifiant, CultureInfo.InvariantCulture) ?? throw new InvalidOperationException("Contenu de l'exemple absent : " + Identifiant));
}
