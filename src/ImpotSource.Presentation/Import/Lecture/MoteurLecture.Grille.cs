using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Lecture;

internal static partial class MoteurLecture
{
    /// <summary>Motif des valeurs lues par la position seule (J53, D57 : ajout du 2026-12-09) : le PDF n'imprime aucun intitulé de ligne ni de colonne dans sa couche texte.</summary>
    internal const string MotifLectureParPosition = "lu par sa position, sans intitulé dans le PDF";

    /// <summary>Motif d'une rangée de la grille qui porte un nombre hors des colonnes déclarées : ce nombre n'est attribué à aucune colonne.</summary>
    private const string MotifNombreHorsGrille = "Un nombre de cette rangée est situé hors des colonnes de la grille : il n'a pas été attribué, à vérifier sur l'avis.";

    /// <summary>Écart horizontal (points) en deçà duquel un mot placé à gauche d'un nombre le touche : ce nombre n'est pas « isolé » (montant glissé dans une phrase).</summary>
    private const double EcartMaxMotAGauche = 15.0;

    /// <summary>Nombre de rangées de nombres du comparatif (cotisation de l'année précédente, de l'année, variation).</summary>
    private const int RangeesDuComparatif = 3;

    /// <summary>Ligne de la page analysée pour la grille : présence de lettres (ou de glyphe non résolu) et nombres lus (jamais d'intitulé : seules les formes comptent).</summary>
    private sealed record LigneAnalysee(LigneLue Ligne, bool Lettres, IReadOnlyList<MontantTrouve> Montants);

    private static List<LigneAnalysee> AnalyserLesLignes(IEnumerable<LigneLue> lignes)
    {
        var resultat = new List<LigneAnalysee>();
        foreach (var ligne in lignes.OrderByDescending(l => l.Y))
        {
            var lettres = ligne.Jetons.Any(j => j.Norm.Any(char.IsLetter) || j.Norm.Contains(GlypheNonResolu, StringComparison.Ordinal));
            var montants = new List<MontantTrouve>();
            var position = 0;
            while (ProchainMontant(ligne.Jetons, position) is { } m)
            {
                montants.Add(m);
                position = m.Fin + 1;
            }

            resultat.Add(new LigneAnalysee(ligne, lettres, montants));
        }

        return resultat;
    }

    /// <summary>Rangée de nombres d'une grille : nombres attribués aux colonnes par leur abscisse, nombres entre deux colonnes, nombres hors des colonnes.</summary>
    private sealed record RangeeLue(Dictionary<string, List<MontantTrouve>> ParColonne, List<(MontantTrouve Montant, string Gauche, string Droite)> EntreDeux, int HorsColonnes);

    /// <summary>
    /// Grille de nombres sans intitulé, lue par positions (J53). Colonnes : intervalle d'abscisse de début du nombre, déclaré dans le descripteur ; un nombre à la marge d'ambiguïté ou moins d'une frontière est ambigu pour les deux
    /// colonnes. Rangées : par ordre vertical, jamais par un libellé — deux rangées de nombres à virgule (taux de l'année précédente puis de l'année), un bloc par bien (ligne d'adresse contenant des lettres, rangée des bases, rangée des
    /// cotisations), le comparatif (trois rangées), puis les deux nombres isolés de la colonne du total sous la grille (frais de gestion, montant de l'impôt). Rien n'est deviné : toute structure inattendue rend la grille illisible.
    /// </summary>
    private sealed class GrilleLue
    {
        private readonly GrilleDePage _grille;
        private readonly List<(string Id, double De, double A)> _colonnes;
        private RangeeLue? _taux;
        private RangeeLue? _base;
        private RangeeLue? _cotisation;
        private MontantTrouve? _frais;
        private MontantTrouve? _impot;
        private string? _erreurIsoles;

        private GrilleLue(GrilleDePage grille, int page)
        {
            _grille = grille;
            Page = page;
            _colonnes = grille.Colonnes.OrderBy(c => c.De).Select(c => (c.Id, (double)c.De, (double)c.A)).ToList();
        }

        /// <summary>Page physique de la grille (0 si la page n'est pas retenue).</summary>
        internal int Page { get; }

        /// <summary>Raison pour laquelle la grille ne peut pas être lue, nulle si elle l'est.</summary>
        internal string? Erreur { get; private set; }

        /// <summary>Nombre de blocs « par bien » qui portent des valeurs (0 si la grille est illisible).</summary>
        internal int NombreDeBiens { get; private set; }

        private (string? Colonne, (string Gauche, string Droite)? Entre) Classer(double x)
        {
            var marge = (double)_grille.MargeAmbiguite;
            for (var j = 0; j + 1 < _colonnes.Count; j++)
            {
                if (x >= _colonnes[j].A - marge && x <= _colonnes[j + 1].De + marge)
                {
                    return (null, (_colonnes[j].Id, _colonnes[j + 1].Id));
                }
            }

            var k = _colonnes.FindIndex(c => x >= c.De && x < c.A);
            return k < 0 ? (null, null) : (_colonnes[k].Id, null);
        }

        private bool DansLesColonnes(MontantTrouve m)
        {
            var (colonne, entre) = Classer(m.X);
            return colonne is not null || entre is not null;
        }

        private bool DansLaColonneDuTotal(MontantTrouve m) => Classer(m.X).Colonne == _grille.ColonneTotal;

        /// <summary>Rangée de taux : au moins deux nombres lisibles à virgule, dans les colonnes, sans lettre.</summary>
        private bool EstRangeeDeTaux(LigneAnalysee a) =>
            !a.Lettres && a.Montants.Count >= 2 && a.Montants.All(m => m.Lisible && m.Texte.Contains(',', StringComparison.Ordinal) && DansLesColonnes(m));

        private int IndexDesTaux(List<LigneAnalysee> lignes)
        {
            for (var i = 0; i + 2 < lignes.Count; i++)
            {
                if (EstRangeeDeTaux(lignes[i]) && EstRangeeDeTaux(lignes[i + 1]) && lignes[i + 2].Lettres)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Identité : les deux rangées de taux consécutives, suivies d'une ligne d'adresse (la structure de la grille, sans aucun intitulé).</summary>
        internal static bool Reconnue(GrilleDePage grille, IEnumerable<LigneLue> lignesDeLaPage) =>
            new GrilleLue(grille, 0).IndexDesTaux(AnalyserLesLignes(lignesDeLaPage)) >= 0;

        internal static GrilleLue Construire(GrilleDePage grille, Portee portee, IEnumerable<LigneLue> lignes)
        {
            var g = new GrilleLue(grille, portee.Page ?? 0);
            if (portee.Erreur is { } erreurPortee)
            {
                g.Erreur = erreurPortee;
                return g;
            }

            g.Lire(AnalyserLesLignes(lignes.Where(portee.Contient)));
            return g;
        }

        private bool EstRangeeDeTableau(LigneAnalysee a) =>
            !a.Lettres && a.Montants.Any(m => { var (c, e) = Classer(m.X); return (c is not null && c != _grille.ColonneTotal) || e is not null; });

        private void Lire(List<LigneAnalysee> lignes)
        {
            var i = IndexDesTaux(lignes);
            if (i < 0)
            {
                Erreur = "grille illisible : rangées de taux introuvables";
                return;
            }

            _taux = Rangee(lignes[i + 1]);
            var blocs = new List<(LigneAnalysee Adresse, List<LigneAnalysee> Rangees)>();
            for (var k = i + 2; k < lignes.Count; k++)
            {
                var a = lignes[k];
                if (a.Lettres)
                {
                    // Une ligne de texte sous le comparatif (phrase) n'ouvre pas un bien.
                    if (blocs.Count > 0 && blocs[^1].Rangees.Count >= RangeesDuComparatif)
                    {
                        break;
                    }

                    blocs.Add((a, []));
                }
                else if (EstRangeeDeTableau(a))
                {
                    if (blocs.Count == 0)
                    {
                        Erreur = "grille illisible : rangée de nombres avant la ligne d'adresse";
                        return;
                    }

                    blocs[^1].Rangees.Add(a);
                }
                else
                {
                    break;
                }
            }

            var dernier = blocs[^1].Rangees.Count;
            if (blocs.Take(blocs.Count - 1).Any(b => b.Rangees.Count is not (0 or 2)) || dernier is not (RangeesDuComparatif or 2 + RangeesDuComparatif))
            {
                Erreur = "grille illisible : suite de rangées inattendue (bloc du bien, comparatif)";
                return;
            }

            // Les blocs qui portent des valeurs : deux rangées (bases, cotisations) ; le dernier porte en plus les trois rangées du comparatif.
            var biens = new List<List<LigneAnalysee>>();
            for (var b = 0; b < blocs.Count; b++)
            {
                var rangees = blocs[b].Rangees;
                if (rangees.Count == (b == blocs.Count - 1 ? 2 + RangeesDuComparatif : 2))
                {
                    biens.Add(rangees);
                }
            }

            var comparatif = blocs[^1].Rangees.TakeLast(RangeesDuComparatif).ToList();
            NombreDeBiens = biens.Count;
            if (NombreDeBiens == 1)
            {
                _base = Rangee(biens[0][0]);
                _cotisation = Rangee(biens[0][1]);
            }

            LireLesIsoles(lignes, comparatif[^1].Ligne.Y);
        }

        private void LireLesIsoles(List<LigneAnalysee> lignes, double yComparatif)
        {
            var isoles = new List<MontantTrouve>();
            foreach (var a in lignes.Where(l => l.Ligne.Y < yComparatif))
            {
                foreach (var m in a.Montants.Where(DansLaColonneDuTotal))
                {
                    var precedent = m.Debut > 0 ? a.Ligne.Jetons[m.Debut - 1] : null;
                    if (precedent is null || a.Ligne.Jetons[m.Debut].Mot.X - precedent.Mot.XFin > EcartMaxMotAGauche)
                    {
                        isoles.Add(m);
                    }
                }
            }

            if (isoles.Count == 2)
            {
                _frais = isoles[0];
                _impot = isoles[1];
            }
            else
            {
                _erreurIsoles = isoles.Count == 0 ? "aucun nombre isolé dans la colonne du total sous la grille" : isoles.Count == 1 ? "un seul nombre isolé dans la colonne du total sous la grille : frais de gestion et montant de l'impôt ne sont pas distingués" : "plus de deux nombres isolés dans la colonne du total sous la grille : rien n'est deviné";
            }
        }

        private RangeeLue Rangee(LigneAnalysee a)
        {
            var parColonne = new Dictionary<string, List<MontantTrouve>>(StringComparer.Ordinal);
            var entreDeux = new List<(MontantTrouve, string, string)>();
            var hors = 0;
            foreach (var m in a.Montants)
            {
                var (colonne, entre) = Classer(m.X);
                if (entre is { } e)
                {
                    entreDeux.Add((m, e.Gauche, e.Droite));
                }
                else if (colonne is { } c)
                {
                    if (!parColonne.TryGetValue(c, out var liste))
                    {
                        liste = [];
                        parColonne[c] = liste;
                    }

                    liste.Add(m);
                }
                else
                {
                    hors++;
                }
            }

            return new RangeeLue(parColonne, entreDeux, hors);
        }

        /// <summary>Valeur d'une cellule : vide (aucun nombre sous la colonne), valeur, illisible, ambiguë (deux nombres sous la colonne, ou un nombre entre deux colonnes) ou introuvable.</summary>
        internal Association Cellule(RangeeDeGrille rangee, string colonne)
        {
            switch (rangee)
            {
                case RangeeDeGrille.Frais or RangeeDeGrille.MontantImpot:
                    var isole = rangee == RangeeDeGrille.Frais ? _frais : _impot;
                    return isole is null ? Association.Aucune(_erreurIsoles ?? "nombre isolé introuvable") : DepuisMontant(isole, "nombre isolé introuvable");
                default:
                    var ligne = rangee switch { RangeeDeGrille.Taux => _taux, RangeeDeGrille.Base => _base, _ => _cotisation };
                    return ligne is null ? Association.Aucune("rangée introuvable : aucun bien ne porte de valeur") : CelluleDeRangee(ligne, colonne);
            }
        }

        private static Association CelluleDeRangee(RangeeLue ligne, string colonne)
        {
            var propres = ligne.ParColonne.GetValueOrDefault(colonne) ?? [];
            var entre = ligne.EntreDeux.Where(e => e.Gauche == colonne || e.Droite == colonne).Select(e => e.Montant).ToList();
            if (entre.Count > 0)
            {
                var candidats = propres.Concat(entre).Where(m => m.Lisible).Select(m => m.Valeur).Distinct().Take(PlafondCandidats).ToList();
                return Association.Ambigue(candidats, "ambigu : un nombre est situé entre deux colonnes");
            }

            if (propres.Count == 0)
            {
                return Association.Videe(ligne.HorsColonnes > 0 ? MotifNombreHorsGrille : "colonne sans valeur sur cette rangée : la collectivité n'y figure pas");
            }

            if (propres.Count > 1)
            {
                return Association.Ambigue(propres.Where(m => m.Lisible).Select(m => m.Valeur).Distinct().Take(PlafondCandidats).ToList(), "ambigu : plusieurs nombres sous la même colonne");
            }

            var lue = DepuisMontant(propres[0], "aucun montant sous la colonne");
            return lue.Etat == Etat.Valeur && ligne.HorsColonnes > 0 ? lue with { ARevoir = MotifNombreHorsGrille } : lue;
        }
    }
}
