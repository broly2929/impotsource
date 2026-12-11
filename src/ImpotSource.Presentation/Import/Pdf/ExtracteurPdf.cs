using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Empreinte;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Exceptions;

namespace ImpotSource.Presentation.Import.Pdf;

/// <summary>
/// Octets d'un PDF → mots positionnés (D32, D35) ou lignes positionnées de l'empreinte (D34). <b>Seul type de Presentation autorisé à utiliser PdfPig</b> (test d'architecture) ;
/// lecture en mémoire d'un tableau d'octets, aucune E/S. Les octets sont effacés (<see cref="Array.Clear(Array)"/>) après l'extraction, document disposé d'abord, y compris en cas d'échec ;
/// le texte extrait n'est pas conservé ici.
/// </summary>
internal static class ExtracteurPdf
{
    private static readonly ParsingOptions Options = new() { UseLenientParsing = true, SkipMissingFonts = true };

    /// <summary>
    /// Mots positionnés de toutes les pages (D35), triés par page, ordonnée décroissante (haut de page d'abord) puis abscisse croissante : l'ordre du flux de contenu n'est pas monotone en y
    /// (les saisies d'un cerfa sont placées par coordonnées, ailleurs dans le flux). Un mot est une suite de lettres consécutives du flux sur la même ligne de base, sans espace ni écart
    /// horizontal supérieur à <see cref="SeuilEspace"/> fois la taille de la police ; les points de conduite forment donc un mot.
    /// </summary>
    /// <exception cref="ImportException"><see cref="MotifImport.PdfChiffre"/> (mot de passe requis) ou <see cref="MotifImport.PasUnPdf"/> (format ou lecture en échec).</exception>
    internal static IReadOnlyList<MotPositionne> ExtraireMots(byte[] octets) => ExtraireMotsDiagnostiques(octets).Mots;

    /// <summary>
    /// Comme <see cref="ExtraireMots"/>, avec le repli de lecture des glyphes sans correspondance Unicode (D55) et les numéros des pages où des glyphes sont restés non résolus (U+FFFD dans le texte des
    /// mots) : c'est le point d'entrée par page du refus d'un import (<see cref="MotifImport.GlyphesIllisibles"/>), que l'appelant limite aux pages utiles.
    /// </summary>
    internal static ExtractionMots ExtraireMotsDiagnostiques(byte[] octets) => Ouvrir(octets, document =>
    {
        var polices = new PolicesDocument(document);
        var mots = new List<MotPositionne>();
        foreach (var page in document.GetPages())
        {
            mots.AddRange(MotsDePage(page.Number, Lettres(page, polices)));
        }

        return new ExtractionMots(mots.OrderBy(m => m.Page).ThenByDescending(m => m.Y).ThenBy(m => m.X).ToList(), polices.PagesNonResolues, polices.PagesCaracteresRejetes);
    });

    private static IEnumerable<LettreLue> Lettres(Page page, PolicesDocument polices)
    {
        foreach (var lettre in page.Letters)
        {
            yield return polices.Lire(lettre, page.Number);
        }
    }

    /// <summary>
    /// Extraction avec positions pour l'empreinte (D34) : par page, les lettres dans l'ordre du contenu (<c>Page.Letters</c>), regroupées en lignes (nouvelle ligne quand la ligne de base
    /// change ou que l'abscisse recule) puis en segments (rupture quand l'écart horizontal dépasse la taille de la police) ; ordonnée de la ligne et abscisse de chaque segment arrondies
    /// au point PDF (<see cref="MidpointRounding.AwayFromZero"/>). Aucune métadonnée du document n'est lue. <paramref name="maxLignes"/> : plafond du nombre total de lignes, au-delà
    /// <see cref="ExtractionPositionnee.Tronquee"/> est vrai. Mêmes erreurs et même effacement des octets que <see cref="Extraire"/>.
    /// </summary>
    internal static ExtractionPositionnee ExtrairePositions(byte[] octets, int maxLignes) => Ouvrir(octets, document =>
    {
        var polices = new PolicesDocument(document);
        var pages = new List<PagePositionnee>();
        var total = 0;
        var tronquee = false;
        foreach (var page in document.GetPages())
        {
            var lignes = new List<LignePositionnee>();
            if (!tronquee)
            {
                foreach (var ligne in LignesPositionnees(Lettres(page, polices)))
                {
                    if (total >= maxLignes)
                    {
                        tronquee = true;
                        break;
                    }

                    lignes.Add(ligne);
                    total++;
                }
            }

            pages.Add(new PagePositionnee(page.Number, lignes));
        }

        return new ExtractionPositionnee(pages, tronquee, polices.Polices());
    });

    private static T Ouvrir<T>(byte[] octets, Func<PdfDocument, T> lire)
    {
        ArgumentNullException.ThrowIfNull(octets);
        try
        {
            using var document = PdfDocument.Open(octets, Options);
            return lire(document);
        }
        catch (PdfDocumentEncryptedException)
        {
            throw new ImportException(MotifImport.PdfChiffre, "Ce PDF est protégé par un mot de passe : il ne peut pas être importé. Téléchargez de nouveau la déclaration depuis votre espace particulier.");
        }
        catch (ImportException)
        {
            // Refus à message fixe levé par l'extraction elle-même (plafonds, D55).
            throw;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // PdfDocumentFormatException et toute autre exception de lecture (PDF tronqué ou corrompu) : le fichier n'est pas un PDF lisible. Le message de PdfPig n'est jamais repris.
            throw new ImportException(MotifImport.PasUnPdf, "Ce fichier n'est pas un PDF lisible.");
        }
        finally
        {
            Array.Clear(octets);
        }
    }

    /// <summary>Écart vertical (points) au-delà duquel une lettre appartient à une autre ligne de base.</summary>
    private const double ToleranceBaseLine = 0.5;

    /// <summary>Recul horizontal toléré, en fraction de la taille de la police, avant de compter une nouvelle ligne.</summary>
    private const double ToleranceRecul = 0.25;

    /// <summary>Écart horizontal, en fraction de la taille de la police, à partir duquel une espace est insérée entre deux lettres (sans glyphe d'espace).</summary>
    private const double SeuilEspace = 0.15;

    /// <summary>Écart horizontal, en fraction de la taille de la police, à partir duquel un nouveau segment commence.</summary>
    private const double SeuilSegment = 1.0;

    private static IEnumerable<LignePositionnee> LignesPositionnees(IEnumerable<LettreLue> lettres)
    {
        var segments = new List<SegmentPositionne>();
        var texte = new StringBuilder();
        var debutSegment = 0.0;
        string? policeSegment = null;
        var aliasSegment = string.Empty;
        var xGlyphe = 0.0;
        var yGlyphe = 0.0;
        var yLigne = 0.0;
        var finPrecedente = 0.0;
        var enCours = false;

        LignePositionnee? Vider()
        {
            Terminer(segments, texte, debutSegment, policeSegment, aliasSegment, xGlyphe, yGlyphe);
            var ligne = segments.Count > 0 ? new LignePositionnee(Arrondir(yLigne), segments.ToArray()) : null;
            segments.Clear();
            return ligne;
        }

        foreach (var lettre in lettres)
        {
            if (string.IsNullOrEmpty(lettre.Valeur))
            {
                continue;
            }

            var x = lettre.X;
            var y = lettre.Y;
            var taille = Math.Max(lettre.Taille, 1.0);
            if (enCours)
            {
                var nouvelleLigne = Math.Abs(y - yLigne) > ToleranceBaseLine || x < finPrecedente - (ToleranceRecul * taille);
                if (nouvelleLigne)
                {
                    if (Vider() is { } ligne)
                    {
                        yield return ligne;
                    }

                    debutSegment = x;
                    yLigne = y;
                }
                else
                {
                    var ecart = x - finPrecedente;
                    if (ecart > SeuilSegment * taille)
                    {
                        Terminer(segments, texte, debutSegment, policeSegment, aliasSegment, xGlyphe, yGlyphe);
                        debutSegment = x;
                    }
                    else if (ecart > SeuilEspace * taille)
                    {
                        texte.Append(' ');
                    }
                }
            }
            else
            {
                debutSegment = x;
                yLigne = y;
                enCours = true;
            }

            if (texte.Length == 0)
            {
                debutSegment = x;
                policeSegment = lettre.Police;
                aliasSegment = lettre.Alias;
            }

            texte.Append(lettre.Valeur);
            finPrecedente = lettre.XFin;
            if (!string.IsNullOrWhiteSpace(lettre.Valeur))
            {
                // Position exacte du dernier glyphe visible du segment (D37).
                xGlyphe = x;
                yGlyphe = y;
            }
        }

        if (enCours && Vider() is { } derniere)
        {
            yield return derniere;
        }
    }

    /// <summary>Clôt le segment en cours : espaces ASCII d'extrémité retirées, segment vide ignoré ; position exacte de son dernier glyphe visible conservée (D37).</summary>
    private static void Terminer(List<SegmentPositionne> segments, StringBuilder texte, double debut, string? police, string alias, double xGlyphe, double yGlyphe)
    {
        var contenu = texte.ToString().Trim(' ');
        texte.Clear();
        if (contenu.Length > 0)
        {
            segments.Add(new SegmentPositionne(Arrondir(debut), contenu, police, xGlyphe, yGlyphe, alias));
        }
    }

    private static List<MotPositionne> MotsDePage(int page, IEnumerable<LettreLue> lettres)
    {
        var mots = new List<MotPositionne>();
        var texte = new StringBuilder();
        var debut = 0.0;
        var y = 0.0;
        var fin = 0.0;
        string? police = null;

        void Terminer()
        {
            if (texte.Length > 0)
            {
                mots.Add(new MotPositionne(page, texte.ToString(), debut, fin, y, police));
                texte.Clear();
            }
        }

        foreach (var lettre in lettres)
        {
            var valeur = lettre.Valeur;
            if (string.IsNullOrWhiteSpace(valeur))
            {
                Terminer();
                continue;
            }

            var x = lettre.X;
            var yLettre = lettre.Y;
            var taille = Math.Max(lettre.Taille, 1.0);
            if (texte.Length > 0 && (Math.Abs(yLettre - y) > ToleranceBaseLine || x < fin - (ToleranceRecul * taille) || x - fin > SeuilEspace * taille))
            {
                Terminer();
            }

            if (texte.Length == 0)
            {
                debut = x;
                y = yLettre;
                // Police de la première lettre du mot (D36) ; nom vide = inconnue.
                police = lettre.Police;
            }

            texte.Append(valeur);
            fin = lettre.XFin;
        }

        Terminer();
        return mots;
    }

    private static int Arrondir(double valeur) => (int)Math.Round(valeur, MidpointRounding.AwayFromZero);
}
