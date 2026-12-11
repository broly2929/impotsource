using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Lecture;

internal static partial class MoteurLecture
{
    /// <summary>Hauteur maximale (points) sous un libellé, au-delà de laquelle une ligne n'est plus « la ligne dessous » (règle « sous le libellé », J38).</summary>
    private const double HauteurMaxSousLeLibelle = 30.0;

    /// <summary>
    /// Marge d'ambiguïté (points) autour de la frontière de deux colonnes (J38) : un nombre dont le centre est à cette distance ou moins de la frontière n'est attribué à aucune des deux colonnes.
    /// La frontière est à mi-chemin des centres de deux en-têtes voisins (une colonne mesure environ 60 points).
    /// </summary>
    private const double MargeAmbiguiteColonne = 3.0;

    /// <summary>Écart minimal (points) entre les centres de deux en-têtes : en deçà, les colonnes sont confondues.</summary>
    private const double EcartMinEntreEnTetes = 5.0;

    private sealed record ZoneColonne(string Id, double Centre, double Gauche, double Droite);

    /// <summary>Ligne d'un tableau : libellé (jetons de la zone des libellés), nombres par colonne, nombres situés entre deux colonnes.</summary>
    private sealed record LigneTableau(IReadOnlyList<string> Libelle, int NombreTotal, Dictionary<string, List<MontantTrouve>> ParColonne, List<(MontantTrouve Montant, string Gauche, string Droite)> EntreDeux, int HorsColonnes = 0);

    /// <summary>
    /// Tableau lu par colonnes (J38). Les <b>en-têtes</b> sont cherchés entre le début de la section et la première ligne de valeurs ; chaque colonne doit avoir un en-tête, un seul : sinon le tableau est illisible
    /// (<see cref="Erreur"/>), rien n'est deviné. Le <b>centre</b> de chaque en-tête fixe la zone de sa colonne (frontières à mi-chemin des centres voisins) ; la zone des libellés est à gauche de la première colonne.
    /// Un nombre est attribué à la colonne dont la zone contient son centre, par <b>sa position et jamais par son rang</b> ; à moins de <see cref="MargeAmbiguiteColonne"/> d'une frontière il est ambigu pour les deux colonnes.
    /// </summary>
    private sealed class TableauLu
    {
        private readonly Dictionary<LigneLue, LigneTableau> _lignes = new(ReferenceEqualityComparer.Instance);
        private readonly List<ZoneColonne> _zones = [];
        private readonly Portee _portee;
        private double _borneLibelles;
        private double _yPremiere;

        private TableauLu(Portee portee)
        {
            _portee = portee;
        }

        /// <summary>Raison pour laquelle le tableau ne peut pas être lu, nulle s'il l'est.</summary>
        internal string? Erreur { get; private set; }

        /// <summary>Nombre de blocs « par bien » qui portent des valeurs (0 si le tableau n'a pas de blocs ou est illisible).</summary>
        internal int NombreDeBiens { get; private set; }

        internal static TableauLu Construire(TableauDePage tableau, Portee portee, List<LigneLue> lignes)
        {
            var t = new TableauLu(portee);
            if (portee.Erreur is { } erreurPortee)
            {
                t.Erreur = erreurPortee;
                return t;
            }

            var dansSection = lignes.Where(portee.Contient).ToList();
            var cibleDebut = Cible(tableau.PremiereLigne);
            var premiere = dansSection.FirstOrDefault(l => Correspond(l.Jetons, 0, cibleDebut));
            if (premiere is null)
            {
                t.Erreur = "tableau illisible : première ligne de valeurs introuvable";
                return t;
            }

            t._yPremiere = premiere.Y;
            if (!t.PlacerLesColonnes(tableau, dansSection.Where(l => l.Y > premiere.Y).ToList()))
            {
                return t;
            }

            if (tableau.MarqueurDeBloc is not null)
            {
                t.NombreDeBiens = t.CompterLesBiens(tableau, dansSection.Where(l => l.Y <= premiere.Y).ToList());
            }

            return t;
        }

        /// <summary>Lignes du tableau (de la première ligne de valeurs au bas de la section).</summary>
        internal IEnumerable<LigneLue> Lignes(List<LigneLue> toutes) => toutes.Where(l => _portee.Contient(l) && l.Y <= _yPremiere);

        private bool PlacerLesColonnes(TableauDePage tableau, List<LigneLue> entetes)
        {
            var trouvees = new List<(string Id, LigneLue Ligne, double X0, double X1, int Debut, int Fin)>();
            foreach (var colonne in tableau.Colonnes)
            {
                var occurrences = new List<(LigneLue Ligne, int Debut, int Fin)>();
                foreach (var ligne in entetes)
                {
                    foreach (var enTete in colonne.EnTetes)
                    {
                        var cible = Cible(enTete);
                        occurrences.AddRange(Trouver(ligne, cible).Select(d => (ligne, d, d + cible.Length)));
                    }
                }

                // Deux libellés d'une même colonne qui se recouvrent (« Taxes spéciales » et « spéciales ») forment un seul en-tête : leur réunion.
                var fusion = new List<(LigneLue Ligne, int Debut, int Fin)>();
                foreach (var o in occurrences.OrderBy(o => o.Ligne.Page).ThenByDescending(o => o.Ligne.Y).ThenBy(o => o.Debut))
                {
                    var i = fusion.FindIndex(f => ReferenceEquals(f.Ligne, o.Ligne) && o.Debut < f.Fin && f.Debut < o.Fin);
                    fusion = i < 0 ? [.. fusion, o] : [.. fusion.Take(i), (o.Ligne, Math.Min(fusion[i].Debut, o.Debut), Math.Max(fusion[i].Fin, o.Fin)), .. fusion.Skip(i + 1)];
                }

                if (fusion.Count == 0)
                {
                    Erreur = "tableau illisible : en-tête de colonne introuvable";
                    return false;
                }

                if (fusion.Count > 1)
                {
                    Erreur = "tableau illisible : en-tête de colonne ambigu";
                    return false;
                }

                var (l, d, f) = fusion[0];
                trouvees.Add((colonne.Id, l, l.Jetons[d].Mot.X, l.Jetons[f - 1].Mot.XFin, d, f));
            }

            // Un même mot ne peut pas être l'en-tête de deux colonnes.
            if (trouvees.Any(a => trouvees.Any(b => !ReferenceEquals(a.Ligne, b.Ligne) ? false : a.Id != b.Id && a.Debut < b.Fin && b.Debut < a.Fin)))
            {
                Erreur = "tableau illisible : en-tête de colonne ambigu";
                return false;
            }

            var ordonnees = trouvees.Select(x => (x.Id, Centre: (x.X0 + x.X1) / 2)).OrderBy(x => x.Centre).ToList();
            for (var i = 1; i < ordonnees.Count; i++)
            {
                if (ordonnees[i].Centre - ordonnees[i - 1].Centre < EcartMinEntreEnTetes)
                {
                    Erreur = "tableau illisible : en-têtes de colonnes confondus";
                    return false;
                }
            }

            var demiPas = ordonnees.Count > 1 ? (ordonnees[1].Centre - ordonnees[0].Centre) / 2 : 30.0;
            var demiPasFin = ordonnees.Count > 1 ? (ordonnees[^1].Centre - ordonnees[^2].Centre) / 2 : 30.0;
            for (var i = 0; i < ordonnees.Count; i++)
            {
                var gauche = i == 0 ? ordonnees[0].Centre - demiPas : (ordonnees[i - 1].Centre + ordonnees[i].Centre) / 2;
                var droite = i == ordonnees.Count - 1 ? ordonnees[i].Centre + demiPasFin : (ordonnees[i].Centre + ordonnees[i + 1].Centre) / 2;
                _zones.Add(new ZoneColonne(ordonnees[i].Id, ordonnees[i].Centre, gauche, droite));
            }

            _borneLibelles = _zones[0].Gauche;
            return true;
        }

        /// <summary>Lecture (mise en cache) d'une ligne du tableau.</summary>
        internal LigneTableau Ligne(LigneLue ligne)
        {
            if (_lignes.TryGetValue(ligne, out var deja))
            {
                return deja;
            }

            var jetons = ligne.Jetons;
            var debutValeurs = jetons.Count;
            for (var i = 0; i < jetons.Count; i++)
            {
                if (((jetons[i].Mot.X + jetons[i].Mot.XFin) / 2) >= _borneLibelles)
                {
                    debutValeurs = i;
                    break;
                }
            }

            // J40 : un nombre dont le premier groupe de chiffres déborde à gauche de la zone des valeurs (« 1 072 000 » : le groupe « 1 » est centré avant la frontière de la première colonne) est entier dans les valeurs ;
            // ses groupes contigus ne deviennent jamais des mots du libellé de la ligne. Seul un groupe de 1 à 3 chiffres (premier groupe d'un nombre à milliers) est concerné : une année de quatre chiffres
            // qui termine un libellé (« Taux 2026 ») reste dans le libellé, même collée à un montant.
            while (debutValeurs > 0 && debutValeurs < jetons.Count && jetons[debutValeurs - 1].Norm is { Length: >= 1 and <= 3 } groupe && groupe.All(char.IsAsciiDigit) && Contigus(jetons, debutValeurs - 1, 2))
            {
                debutValeurs--;
            }

            var libelle = LibelleDeLigne(jetons.Take(debutValeurs));
            var parColonne = new Dictionary<string, List<MontantTrouve>>(StringComparer.Ordinal);
            var entreDeux = new List<(MontantTrouve, string, string)>();
            var total = 0;
            var horsColonnes = 0;
            var position = debutValeurs;
            while (ProchainMontant(jetons, position) is { } m)
            {
                position = m.Fin + 1;
                var centre = (m.X + m.XFin) / 2;
                if (centre < _zones[0].Gauche || centre >= _zones[^1].Droite)
                {
                    horsColonnes++;
                    continue;
                }

                total++;
                var k = _zones.FindIndex(z => centre >= z.Gauche && centre < z.Droite);
                if (k > 0 && centre - _zones[k].Gauche <= MargeAmbiguiteColonne)
                {
                    entreDeux.Add((m, _zones[k - 1].Id, _zones[k].Id));
                }
                else if (k < _zones.Count - 1 && _zones[k].Droite - centre <= MargeAmbiguiteColonne)
                {
                    entreDeux.Add((m, _zones[k].Id, _zones[k + 1].Id));
                }
                else
                {
                    if (!parColonne.TryGetValue(_zones[k].Id, out var liste))
                    {
                        liste = [];
                        parColonne[_zones[k].Id] = liste;
                    }

                    liste.Add(m);
                }
            }

            var resultat = new LigneTableau(libelle, total, parColonne, entreDeux, horsColonnes);
            _lignes[ligne] = resultat;
            return resultat;
        }

        /// <summary>Blocs « par bien » : un bloc s'ouvre à chaque ligne dont le libellé commence par le marqueur ; il porte des valeurs si l'une de ses lignes de bloc (libellé entier) a un nombre dans le tableau. Les lignes avant le premier marqueur ne forment pas un bien.</summary>
        private int CompterLesBiens(TableauDePage tableau, List<LigneLue> lignes)
        {
            var marqueur = Cible(tableau.MarqueurDeBloc!);
            var libelles = (tableau.LignesDeBloc ?? []).Select(Cible).ToList();
            var bloc = 0;
            var avecValeurs = new HashSet<int>();
            foreach (var ligne in lignes)
            {
                var l = Ligne(ligne);
                if (l.Libelle.Count >= marqueur.Length && l.Libelle.Take(marqueur.Length).SequenceEqual(marqueur, StringComparer.Ordinal))
                {
                    bloc++;
                }
                else if (bloc > 0 && l.NombreTotal > 0 && libelles.Any(c => LibelleEgal(l.Libelle, c)))
                {
                    // Le « bloc 0 » (lignes avant la première « Adresse ») n'appartient à aucun bien : il ne compte jamais.
                    avecValeurs.Add(bloc);
                }
            }

            return avecValeurs.Count;
        }
    }

    /// <summary>Motif (J38b) des valeurs d'une ligne qui porte un nombre au-delà de la zone de la dernière colonne ; ce nombre n'est attribué à aucune colonne.</summary>
    private const string MotifNombreADroite = "Un nombre a été lu à droite de la dernière colonne du tableau : il n'a pas été attribué à une collectivité, à vérifier sur l'avis.";

    /// <summary>Libellé d'une ligne : jetons normalisés, ponctuation isolée finale (« Taux 2026 : ») retirée, ponctuation finale du dernier mot ignorée.</summary>
    private static List<string> LibelleDeLigne(IEnumerable<Jeton> jetons)
    {
        var mots = jetons.Select(j => j.Norm).ToList();
        while (mots.Count > 0 && Normalisation.SansPonctuationFinale(mots[^1]).Length == 0)
        {
            mots.RemoveAt(mots.Count - 1);
        }

        if (mots.Count > 0)
        {
            mots[^1] = Normalisation.SansPonctuationFinale(mots[^1]);
        }

        return mots;
    }

    private static bool LibelleEgal(IReadOnlyList<string> libelle, string[] cible) => libelle.Count == cible.Length && libelle.SequenceEqual(cible, StringComparer.Ordinal);

    /// <summary>
    /// Lignes d'un poste « cellule de tableau » : celles de la section dont le libellé (zone des libellés, <b>entier</b>) est l'un de ses synonymes et qui portent au moins un nombre dans le tableau. Motif non nul : tableau
    /// illisible, ligne introuvable, ligne sans montant.
    /// </summary>
    private static (List<Occurrence> Occurrences, string? Motif, Occurrence? Premiere) OccurrencesDeCellule(PosteAttendu poste, Contexte contexte)
    {
        var tableau = contexte.Tableaux[poste.Regle.Tableau!];
        if (tableau.Erreur is { } erreur)
        {
            return ([], erreur, null);
        }

        var trouvees = new List<Occurrence>();
        foreach (var ligne in tableau.Lignes(contexte.Lignes))
        {
            var libelle = tableau.Ligne(ligne).Libelle;
            foreach (var synonyme in poste.Synonymes)
            {
                var cible = Cible(synonyme.Libelle);
                if (LibelleEgal(libelle, cible))
                {
                    trouvees.Add(new Occurrence(poste, synonyme, ligne, 0, cible.Length));
                    break;
                }
            }
        }

        if (trouvees.Count == 0)
        {
            return ([], "ligne introuvable dans le tableau", null);
        }

        var servies = trouvees.Where(o => tableau.Ligne(o.Ligne).NombreTotal > 0).ToList();
        return servies.Count == 0 ? ([], "ligne sans aucun montant dans le tableau", trouvees[0]) : (servies, null, null);
    }

    /// <summary>Valeur d'un poste « cellule de tableau » sur sa ligne : vide (aucun nombre sous la colonne), valeur, illisible ou ambiguë (deux nombres sous la colonne, ou un nombre entre deux colonnes).</summary>
    private static Association AssocierCellule(Occurrence o, Contexte contexte) =>
        AssocierCellule(contexte.Tableaux[o.Poste.Regle.Tableau!].Ligne(o.Ligne), o.Poste.Regle.Parametre!);

    /// <summary>Valeur d'une colonne sur une ligne de tableau déjà lue (J39 : partagée par les postes « cellule de tableau » et par la lecture libre d'une section).</summary>
    private static Association AssocierCellule(LigneTableau ligne, string colonne)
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
            return Association.Videe("colonne sans valeur sur cette ligne : la collectivité n'y figure pas");
        }

        if (propres.Count > 1)
        {
            return Association.Ambigue(propres.Where(m => m.Lisible).Select(m => m.Valeur).Distinct().Take(PlafondCandidats).ToList(), "ambigu : plusieurs nombres sous la même colonne");
        }

        var lue = DepuisMontant(propres[0], "aucun montant sous la colonne");
        // J38b : un nombre lu au-delà de la zone de la dernière colonne n'est attribué à aucune colonne ; la valeur lue sur cette ligne reste lue mais passe « à vérifier », avec une phrase claire.
        return lue.Etat == Etat.Valeur && ligne.HorsColonnes > 0 ? lue with { ARevoir = MotifNombreADroite } : lue;
    }

    /// <summary>
    /// Règle « sous le libellé » (J38) : la première ligne située sous le libellé, à au plus <see cref="HauteurMaxSousLeLibelle"/> points, qui porte un nombre dans la fenêtre horizontale de D38 décide ; un seul montant lisible
    /// est retenu, plusieurs sont ambigus (candidats montrés), aucun lisible est illisible ; aucune ligne : aucun montant.
    /// </summary>
    private static Association AssocierSousLeLibelle(Occurrence o, Contexte contexte)
    {
        var portee = contexte.Portees[o.Poste.Id];
        var x0 = o.Ligne.Jetons[o.Debut].Mot.X;
        var x1 = o.Ligne.Jetons[o.Debut + o.Longueur - 1].Mot.XFin;
        foreach (var dessous in contexte.Lignes.Where(l => portee.Contient(l) && l.Page == o.Ligne.Page && l.Y < o.Ligne.Y && o.Ligne.Y - l.Y <= HauteurMaxSousLeLibelle).OrderByDescending(l => l.Y))
        {
            var montants = new List<MontantTrouve>();
            var position = 0;
            while (ProchainMontant(dessous.Jetons, position) is { } m)
            {
                position = m.Fin + 1;
                if (Math.Max(0, Math.Max(x0 - m.XFin, m.X - x1)) <= AnalyseDeclaration.FenetreX)
                {
                    montants.Add(m);
                }
            }

            if (montants.Count == 0)
            {
                continue;
            }

            var lisibles = montants.Where(m => m.Lisible).Select(m => m.Valeur).ToList();
            if (lisibles.Count == 0)
            {
                return Association.Illisible();
            }

            return lisibles.Count == 1 && montants.Count == 1
                ? Association.Lue(lisibles[0])
                : Association.Ambigue(lisibles.Distinct().Take(PlafondCandidats).ToList(), "ambigu : plusieurs montants sous le libellé");
        }

        return Association.Aucune("aucun montant sous le libellé");
    }
}
