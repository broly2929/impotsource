using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Lecture;

/// <summary>Nombre lu dans une ligne libre : indices des jetons <c>[Debut, Fin]</c>, lisibilité, valeur et texte imprimé (J39).</summary>
internal sealed record NombreLibre(int Debut, int Fin, bool Lisible, decimal Valeur, string Texte);

/// <summary>Cellule d'une ligne de tableau libre (J39) : vide (rien d'imprimé), ambiguë (candidats), valeur, ou illisible (ni vide, ni ambiguë, sans valeur).</summary>
internal sealed record CelluleLibre(bool Vide, bool Ambigue, decimal? Valeur, string? Texte, IReadOnlyList<decimal> Candidats, string? Motif);

/// <summary>Ligne d'une section lue librement (J39) : page, jetons normalisés, libellé (jetons à gauche des colonnes d'un tableau, sinon tous les jetons), nombres et cellules par colonne ; <paramref name="HorsColonnes"/> : nombres lus à droite de la dernière colonne, attribués à aucune ; <paramref name="Abscisses"/> (J39b) : abscisse (bord gauche du mot, points PDF) de chaque jeton de <paramref name="Jetons"/>, dans le même ordre.</summary>
internal sealed record LigneLibre(int Page, IReadOnlyList<string> Jetons, IReadOnlyList<string> Libelle, IReadOnlyList<NombreLibre> Nombres, IReadOnlyDictionary<string, CelluleLibre> Cellules, int HorsColonnes = 0, IReadOnlyList<double>? Abscisses = null);

/// <summary>Résultat de la lecture libre d'une section : <paramref name="Erreur"/> non nulle si la section ou le tableau est inutilisable (aucune ligne n'est alors rendue).</summary>
internal sealed record SectionLue(string? Erreur, IReadOnlyList<LigneLibre> Lignes);

internal static partial class MoteurLecture
{
    /// <summary>
    /// Lecture libre d'une section (J39, D58) : les lignes d'une section déclarée par le descripteur, telles que le moteur les lit (jetons normalisés, nombres lus par <see cref="ProchainMontant"/>), pour les libellés dont un mot
    /// est masqué et les lignes en nombre variable (déficits annuels, taux) que les postes du descripteur ne savent pas désigner. Avec <paramref name="tableau"/> (tableau déclaré sur cette section), les lignes sont celles du
    /// tableau et chaque ligne porte une cellule par colonne, attribuée par la <b>position horizontale</b> (jamais par le rang), avec les règles des postes « cellule de tableau ». Le moteur ne classe aucune ligne, ne
    /// refuse rien : section ou tableau inutilisable, ou document qui n'est pas celui du descripteur : <see cref="SectionLue.Erreur"/> et aucune ligne. Les glyphes sans correspondance sont refusés en amont (<see cref="Lire(ExtractionMots, IReadOnlyList{DescripteurDocument}, IReadOnlySet{int}?)"/>).
    /// </summary>
    /// <exception cref="ArgumentException">Section ou tableau inconnu du descripteur, ou tableau d'une autre section (erreur de programmation).</exception>
    internal static SectionLue LireSection(IReadOnlyList<MotPositionne> mots, DescripteurDocument descripteur, string section, string? tableau = null)
    {
        ArgumentNullException.ThrowIfNull(mots);
        ArgumentNullException.ThrowIfNull(descripteur);
        var definition = descripteur.Sections.FirstOrDefault(s => s.Id == section) ?? throw new ArgumentException("Section inconnue du descripteur.", nameof(section));
        var table = tableau is null ? null : descripteur.Tableaux.FirstOrDefault(t => t.Id == tableau) ?? throw new ArgumentException("Tableau inconnu du descripteur.", nameof(tableau));
        if (table is not null && (table.Section != definition.Id || table.Page != definition.Page))
        {
            throw new ArgumentException("Le tableau n'est pas celui de cette section.", nameof(tableau));
        }

        if (mots.Count > PlafondMots)
        {
            return new SectionLue("document aberrant : trop de mots", []);
        }

        var tries = mots.OrderBy(m => m.Page).ThenByDescending(m => m.Y).ThenBy(m => m.X).ToList();
        var lignes = AnalyseDeclaration.Regrouper(tries).Select(LigneLue.Construire).OfType<LigneLue>().ToList();
        var (etat, pages) = Identifier(descripteur, lignes);
        if (etat != Identification.Complete)
        {
            return new SectionLue("document non reconnu : le descripteur ne correspond pas à ce PDF", []);
        }

        if (!pages.TryGetValue(definition.Page, out var physique) || physique == PageAmbigue)
        {
            return new SectionLue("page absente ou ambiguë", []);
        }

        var portee = PorteeDeSection(definition, physique, lignes);
        if (portee.Erreur is { } erreurPortee)
        {
            return new SectionLue(erreurPortee, []);
        }

        TableauLu? lu = null;
        if (table is not null)
        {
            lu = TableauLu.Construire(table, portee, lignes);
            if (lu.Erreur is { } erreurTableau)
            {
                return new SectionLue(erreurTableau, []);
            }
        }

        var retenues = lu is null ? lignes.Where(portee.Contient) : lu.Lignes(lignes);
        return new SectionLue(null, retenues.Select(l => Decrire(l, lu, table)).ToList());
    }

    private static LigneLibre Decrire(LigneLue ligne, TableauLu? tableau, TableauDePage? definition)
    {
        var nombres = new List<NombreLibre>();
        var position = 0;
        while (ProchainMontant(ligne.Jetons, position) is { } m)
        {
            nombres.Add(new NombreLibre(m.Debut, m.Fin, m.Lisible, m.Valeur, m.Texte));
            position = m.Fin + 1;
        }

        var jetons = ligne.Jetons.Select(j => j.Norm).ToList();
        var abscisses = ligne.Jetons.Select(j => j.Mot.X).ToList();
        if (tableau is null || definition is null)
        {
            return new LigneLibre(ligne.Page, jetons, jetons, nombres, new Dictionary<string, CelluleLibre>(), 0, abscisses);
        }

        var lue = tableau.Ligne(ligne);
        var cellules = definition.Colonnes.ToDictionary(c => c.Id, c => Cellule(AssocierCellule(lue, c.Id)), StringComparer.Ordinal);
        return new LigneLibre(ligne.Page, jetons, lue.Libelle, nombres, cellules, lue.HorsColonnes, abscisses);
    }

    private static CelluleLibre Cellule(Association a) => a.Etat switch
    {
        Etat.Valeur => new CelluleLibre(false, false, a.Valeur, a.TexteLu, [], a.ARevoir),
        Etat.Vide => new CelluleLibre(true, false, null, null, [], a.Motif),
        Etat.Ambigu => new CelluleLibre(false, true, null, null, a.Candidats, a.Motif),
        _ => new CelluleLibre(false, false, null, null, [], a.Motif),
    };
}
