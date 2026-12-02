using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>
/// Analyseur de markdown minimal du guide (D44, J22) : titres (niveaux 1 à 3), paragraphes, listes (« - » et « 1. », un niveau de retrait), tableaux, citations. Supprime les commentaires HTML,
/// les « ** » et les accents graves ; ne produit aucun bloc vide. Pur : ni WPF ni E/S.
/// </summary>
public static class AnalyseurAide
{
    private static readonly Regex Commentaire = new(@"<!--.*?-->", RegexOptions.Singleline | RegexOptions.CultureInvariant);
    private static readonly Regex Espaces = new(@"[ \t]{2,}", RegexOptions.CultureInvariant);
    private static readonly Regex Titre = new(@"^(?<d>#{1,3})[ \t]+(?<t>.*)$", RegexOptions.CultureInvariant);
    private static readonly Regex Puce = new(@"^(?<i>[ \t]*)(?<m>-|\d+\.)[ \t]+(?<t>.*)$", RegexOptions.CultureInvariant);
    private static readonly Regex Separateur = new(@"^\|?[ \t]*:?-{3,}:?[ \t]*(\|[ \t]*:?-{3,}:?[ \t]*)*\|?$", RegexOptions.CultureInvariant);

    /// <summary>Analyse le markdown (fins de ligne « \n » ou « \r\n ») en blocs, dans l'ordre du texte.</summary>
    public static ListeAffichee<BlocAide> Analyser(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        var lignes = Commentaire.Replace(markdown, string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var blocs = new List<BlocAide>();
        var i = 0;
        while (i < lignes.Length)
        {
            var ligne = lignes[i];
            if (Nettoyer(ligne).Length == 0)
            {
                i++;
                continue;
            }

            var titre = Titre.Match(ligne);
            if (titre.Success)
            {
                Ajouter(blocs, Nettoyer(titre.Groups["t"].Value), t => new BlocTitre(titre.Groups["d"].Length, t));
                i++;
            }
            else if (ligne.TrimStart().StartsWith('|'))
            {
                i = Tableau(lignes, i, blocs);
            }
            else if (ligne.TrimStart().StartsWith('>'))
            {
                i = Citation(lignes, i, blocs);
            }
            else if (Puce.IsMatch(ligne))
            {
                i = Liste(lignes, i, blocs);
            }
            else
            {
                i = Paragraphe(lignes, i, blocs);
            }
        }

        return new ListeAffichee<BlocAide>(blocs);
    }

    private static string Nettoyer(string texte)
        => Espaces.Replace(texte.Replace("**", string.Empty, StringComparison.Ordinal).Replace("`", string.Empty, StringComparison.Ordinal), " ").Trim();

    private static void Ajouter(List<BlocAide> blocs, string texte, Func<string, BlocAide> fabrique)
    {
        if (texte.Length > 0)
        {
            blocs.Add(fabrique(texte));
        }
    }

    private static bool DebutDeBloc(string ligne)
        => Titre.IsMatch(ligne) || Puce.IsMatch(ligne) || ligne.TrimStart().StartsWith('|') || ligne.TrimStart().StartsWith('>');

    private static int Paragraphe(string[] lignes, int debut, List<BlocAide> blocs)
    {
        var morceaux = new List<string>();
        var i = debut;
        while (i < lignes.Length && Nettoyer(lignes[i]).Length > 0 && (i == debut || !DebutDeBloc(lignes[i])))
        {
            morceaux.Add(Nettoyer(lignes[i]));
            i++;
        }

        Ajouter(blocs, string.Join(' ', morceaux), t => new BlocParagraphe(t));
        return i;
    }

    private static int Liste(string[] lignes, int debut, List<BlocAide> blocs)
    {
        var elements = new List<ElementListeAide>();
        var i = debut;
        while (i < lignes.Length)
        {
            var m = Puce.Match(lignes[i]);
            if (!m.Success)
            {
                break;
            }

            var texte = Nettoyer(m.Groups["t"].Value);
            if (texte.Length > 0)
            {
                var repere = m.Groups["m"].Value == "-" ? "•" : m.Groups["m"].Value;
                elements.Add(new ElementListeAide(repere, texte, m.Groups["i"].Length >= 2 ? 1 : 0));
            }

            i++;
        }

        if (elements.Count > 0)
        {
            blocs.Add(new BlocListe(new ListeAffichee<ElementListeAide>(elements)));
        }

        return i;
    }

    private static int Tableau(string[] lignes, int debut, List<BlocAide> blocs)
    {
        var rangees = new List<LigneTableauAide>();
        var i = debut;
        var entete = true;
        while (i < lignes.Length && lignes[i].TrimStart().StartsWith('|'))
        {
            var brut = lignes[i].Trim();
            i++;
            if (Separateur.IsMatch(brut))
            {
                continue;
            }

            var corps = brut.Substring(1);
            if (corps.EndsWith('|'))
            {
                corps = corps.Substring(0, corps.Length - 1);
            }

            var cellules = new List<CelluleAide>();
            foreach (var c in corps.Split('|'))
            {
                cellules.Add(new CelluleAide(Nettoyer(c), entete));
            }

            rangees.Add(new LigneTableauAide(new ListeAffichee<CelluleAide>(cellules)));
            entete = false;
        }

        if (rangees.Count > 0)
        {
            blocs.Add(new BlocTableau(new ListeAffichee<LigneTableauAide>(rangees)));
        }

        return i;
    }

    private static int Citation(string[] lignes, int debut, List<BlocAide> blocs)
    {
        var paragraphes = new List<string>();
        var courant = new List<string>();
        var i = debut;
        while (i < lignes.Length && lignes[i].TrimStart().StartsWith('>'))
        {
            var texte = Nettoyer(lignes[i].TrimStart().Substring(1));
            i++;
            if (texte.Length == 0)
            {
                Vider(paragraphes, courant);
            }
            else
            {
                courant.Add(texte);
            }
        }

        Vider(paragraphes, courant);
        if (paragraphes.Count > 0)
        {
            blocs.Add(new BlocCitation(new ListeAffichee<string>(paragraphes)));
        }

        return i;
    }

    private static void Vider(List<string> paragraphes, List<string> courant)
    {
        if (courant.Count > 0)
        {
            paragraphes.Add(string.Join(' ', courant));
            courant.Clear();
        }
    }
}
