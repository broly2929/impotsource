using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Lecture;

internal static partial class MoteurLecture
{
    /// <summary>Occurrence d'un synonyme d'un poste dans une ligne : jetons <c>[Debut, Debut + Longueur[</c>.</summary>
    private sealed record Occurrence(PosteAttendu Poste, Synonyme Synonyme, LigneLue Ligne, int Debut, int Longueur);

    private enum Etat { Valeur, Illisible, Aucun, Ambigu, Vide }

    /// <summary>Association d'une occurrence à un montant : valeur, ou illisible, ou aucun montant à la place attendue, ou ambigu (candidats).</summary>
    private sealed record Association(Etat Etat, decimal? Valeur, IReadOnlyList<decimal> Candidats, string? Motif, bool Repli = false, string? ARevoir = null, string? TexteLu = null)
    {
        internal static Association Lue(decimal valeur, string? texte = null) => new(Etat.Valeur, valeur, [], null, TexteLu: texte);

        internal static Association Illisible() => new(Etat.Illisible, null, [], "valeur illisible");

        internal static Association Aucune(string motif) => new(Etat.Aucun, null, [], motif);

        internal static Association Ambigue(IReadOnlyList<decimal> candidats, string motif) => new(Etat.Ambigu, null, candidats, motif);

        /// <summary>Le document n'imprime aucune valeur à cette place (J38) : colonne sans objet ou ligne sans montant, sans erreur.</summary>
        internal static Association Videe(string motif) => new(Etat.Vide, null, [], motif);
    }

    /// <summary><paramref name="Repli"/> : montant lu par la colonne parce que le code de ligne était absent de la ligne (J37) ; la valeur est alors « à vérifier ».</summary>
    private sealed record Poste(ValeurLue Valeur, Synonyme? Synonyme, bool Repli = false, string? ARevoir = null);

    /// <summary>
    /// Étendue d'un poste (J37) : page physique retenue pour sa page logique et, pour une section, bornes en ordonnée (début inclus, fin exclue) ; <paramref name="Erreur"/> : section introuvable ou ambiguë.
    /// Sans page : tout le document (descripteurs de J36).
    /// </summary>
    private sealed record Portee(int? Page, double? YHaut, double? YBas, string? Erreur)
    {
        internal static Portee Tout { get; } = new(null, null, null, null);

        internal bool Contient(LigneLue ligne) =>
            Erreur is null && (Page is null || (ligne.Page == Page && (YHaut is null || ligne.Y <= YHaut) && (YBas is null || ligne.Y > YBas)));
    }

    /// <summary>Données communes de la lecture d'un descripteur : lignes, étendue de chaque poste, codes de ligne et codes « dont » du formulaire.</summary>
    private sealed record Contexte(List<LigneLue> Lignes, Dictionary<string, Portee> Portees, HashSet<string> CodesDeLigne, HashSet<string> CodesDont, Dictionary<string, TableauLu> Tableaux, Dictionary<string, GrilleLue> Grilles)
    {
        /// <summary>Lignes qui portent le libellé d'au moins un poste (J53, étape 2b) : renseigné une fois les occurrences calculées ; une telle ligne n'est jamais une sous-ligne « Dont » voisine d'un libellé.</summary>
        internal HashSet<LigneLue> LignesAvecLibelle { get; } = new(ReferenceEqualityComparer.Instance);
    }

    private const string MessageGlyphesIllisiblesSurUneLigneLue =
        "Ce PDF écrit des chiffres avec une police dont l'application ne sait pas lire les caractères (aucune table de correspondance) : l'import automatique est impossible, saisissez les montants à la main.";

    private static ResultatLecture LirePostes(DescripteurDocument descripteur, List<LigneLue> lignes, Dictionary<string, int> retenues, IReadOnlyList<int> pagesNonResolues)
    {
        var contexte = ConstruireContexte(descripteur, lignes, retenues);
        if (contexte.Tableaux.Values.Any(t => t.NombreDeBiens > 1) || contexte.Grilles.Values.Any(g => g.NombreDeBiens > 1))
        {
            // J38 : un seul bien par import ; rien n'est lu ni réparti (message fixe, jamais tiré du document).
            return ResultatLecture.Refus(MotifImport.PlusieursBiens, "Ce document porte plusieurs biens : saisissez-les à la main ; rien n'est réparti entre eux.");
        }

        var occurrences = Occurrences(descripteur, lignes, contexte);
        contexte.LignesAvecLibelle.UnionWith(occurrences.Values.SelectMany(l => l).Select(o => o.Ligne));
        var postes = descripteur.Postes.Select(p => Resoudre(p, occurrences.GetValueOrDefault(p.Id) ?? [], contexte)).ToList();
        if (!postes.Any(p => p.Valeur.Valeur is not null || p.Valeur.Candidats.Count > 0))
        {
            return ResultatLecture.Refus(MotifImport.AucuneValeurReconnue, "Aucune valeur reconnue dans ce document : rien à importer.");
        }

        // J53 (D55 : ajout du 2026-12-09) : sur une page qui tolère les glyphes non résolus hors des lignes lues, un glyphe non résolu sur une ligne effectivement lue fait refuser le document ; sinon il est compté et signalé.
        var rappels = new List<string>();
        foreach (var page in descripteur.Pages.Where(p => p.TolereGlyphesHorsLignesLues && retenues.TryGetValue(p.Id, out var n) && n != PageAmbigue && pagesNonResolues.Contains(n)))
        {
            var numero = retenues[page.Id];
            if (LignesLuesDeLaPage(descripteur, page, numero, lignes, occurrences, contexte).Any(l => l.Jetons.Any(j => j.Norm.Contains(GlypheNonResolu, StringComparison.Ordinal))))
            {
                return ResultatLecture.Refus(MotifImport.GlyphesIllisibles, MessageGlyphesIllisiblesSurUneLigneLue);
            }

            rappels.Add($"Des caractères illisibles figurent sur la page {numero.ToString(CultureInfo.InvariantCulture)}, hors des lignes lues : ils ont été ignorés.");
        }

        var controles = EvaluerControles(descripteur, postes);
        var valeurs = postes.Select(p => Confiance(p, descripteur, controles)).ToList();
        return ResultatLecture.Reussi(new DocumentLu(descripteur, descripteur.Millesime.AnneeRevenus, valeurs, controles)
        {
            PagesRetenues = retenues.Where(kv => kv.Value != PageAmbigue).ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal),
            Rappels = rappels,
        });
    }

    private static Contexte ConstruireContexte(DescripteurDocument descripteur, List<LigneLue> lignes, Dictionary<string, int> retenues)
    {
        var codesPostes = descripteur.Postes.Where(p => p.Regle is { Type: TypeRegle.CodeDeLigne, Parametre: not null }).Select(p => Normalisation.Mot(p.Regle.Parametre!));
        var codes = descripteur.CodesDeLigne.Select(c => Normalisation.Mot(c)).Concat(codesPostes).ToHashSet(StringComparer.Ordinal);
        var dont = descripteur.CodesDont.Select(c => Normalisation.Mot(c)).ToHashSet(StringComparer.Ordinal);
        var portees = new Dictionary<string, Portee>(StringComparer.Ordinal);
        var sections = new Dictionary<string, Portee>(StringComparer.Ordinal);

        // Étendue d'une page logique, éventuellement bornée à une section (J38 : une page facultative peut manquer ou être ambiguë, ses postes sont alors « non trouvés »).
        Portee PorteeDe(string page, string? section)
        {
            if (!retenues.TryGetValue(page, out var physique))
            {
                return new Portee(null, null, null, "page absente du document");
            }

            if (physique == PageAmbigue)
            {
                return new Portee(null, null, null, "page ambiguë : plusieurs pages du document portent les repères de cette page");
            }

            if (section is null)
            {
                return new Portee(physique, null, null, null);
            }

            if (!sections.TryGetValue(section, out var portee))
            {
                portee = PorteeDeSection(descripteur.Sections.First(s => s.Id == section), physique, lignes);
                sections[section] = portee;
            }

            return portee;
        }

        foreach (var poste in descripteur.Postes)
        {
            portees[poste.Id] = poste.Page is null ? Portee.Tout : PorteeDe(poste.Page, poste.Section);
        }

        var tableaux = new Dictionary<string, TableauLu>(StringComparer.Ordinal);
        foreach (var t in descripteur.Tableaux)
        {
            tableaux[t.Id] = TableauLu.Construire(t, PorteeDe(t.Page, t.Section), lignes);
        }

        var grilles = new Dictionary<string, GrilleLue>(StringComparer.Ordinal);
        foreach (var g in descripteur.Grilles)
        {
            grilles[g.Id] = GrilleLue.Construire(g, PorteeDe(g.Page, null), lignes);
        }

        return new Contexte(lignes, portees, codes, dont, tableaux, grilles);
    }

    /// <summary>
    /// Lignes d'une page effectivement lues (J53) : celles qui portent un repère d'identité de la page, le libellé du millésime et sa date, le libellé d'un poste (et, pour « sous le libellé », les lignes situées dessous dans la
    /// fenêtre de lecture), et toute la page si elle porte une grille (page lue en entier). Les autres lignes de la page ne sont pas lues : un glyphe non résolu qui s'y trouve n'est que compté.
    /// </summary>
    private static List<LigneLue> LignesLuesDeLaPage(DescripteurDocument descripteur, PageLogique page, int numero, List<LigneLue> lignes, Dictionary<string, List<Occurrence>> occurrences, Contexte contexte)
    {
        var dePage = lignes.Where(l => l.Page == numero).ToList();
        if (page.Grille is not null)
        {
            return dePage;
        }

        var lues = new HashSet<LigneLue>(ReferenceEqualityComparer.Instance as IEqualityComparer<LigneLue>);
        foreach (var repere in page.ReperesIdentite.Concat(page.ReperesLigneEntiere))
        {
            lues.UnionWith(dePage.Where(l => Trouver(l, Cible(repere)).Count > 0));
        }

        foreach (var v in descripteur.Millesime.Verifications.Where(v => v.Page == page.Id))
        {
            var hauteur = v.Emplacement == EmplacementAnnee.SousLeLibelle ? (v.HauteurMax is { } h ? (double)h : HauteurMaxSousLibelle) : 0.0;
            foreach (var l in SousLAncre(v, dePage).Where(l => Trouver(l, Cible(v.Libelle)).Count > 0))
            {
                lues.Add(l);
                lues.UnionWith(dePage.Where(d => d.Y < l.Y && l.Y - d.Y <= hauteur));
            }
        }

        foreach (var poste in descripteur.Postes.Where(p => p.Page == page.Id))
        {
            foreach (var o in occurrences.GetValueOrDefault(poste.Id) ?? [])
            {
                lues.Add(o.Ligne);
                if (poste.Regle.Type == TypeRegle.SousLeLibelle)
                {
                    lues.UnionWith(dePage.Where(d => d.Y < o.Ligne.Y && o.Ligne.Y - d.Y <= HauteurMaxSousLeLibelle));
                }
            }
        }

        return [.. lues];
    }

    /// <summary>
    /// Section d'une page : du repère de début (inclus, une seule ligne de la page) au repère de fin (exclu, facultatif, une seule ligne, sauf « première occurrence » : la première ligne sous le début). Repère introuvable ou présent sur plusieurs lignes : section inutilisable
    /// (<see cref="Portee.Erreur"/>), les postes de la section sont « non trouvés » : rien n'est deviné.
    /// </summary>
    private static Portee PorteeDeSection(SectionDePage section, int page, List<LigneLue> lignes)
    {
        List<LigneLue> Reperer(string repere) => lignes.Where(l => l.Page == page && Trouver(l, Cible(repere)).Count > 0).ToList();

        var debut = Reperer(section.Debut);
        if (debut.Count != 1)
        {
            return new Portee(page, null, null, debut.Count == 0 ? "section introuvable : repère de début absent de la page" : "section ambiguë : repère de début présent sur plusieurs lignes");
        }

        if (section.Fin is null)
        {
            return new Portee(page, debut[0].Y, null, null);
        }

        var fin = Reperer(section.Fin);
        if (section.FinPremiere)
        {
            // J39b : seules comptent les lignes sous le début ; la première (la plus haute) ferme la section, les suivantes (phrase d'explication qui reprend le repère) sont ignorées.
            fin = [.. fin.Where(l => l.Y < debut[0].Y).OrderByDescending(l => l.Y).Take(1)];
        }

        if (fin.Count == 0 && section.FinFacultative)
        {
            // J38 : sans repère de fin, la section va jusqu'au bas de la page.
            return new Portee(page, debut[0].Y, null, null);
        }

        return fin.Count == 1
            ? new Portee(page, debut[0].Y, fin[0].Y, null)
            : new Portee(page, null, null, fin.Count == 0 ? "section introuvable : repère de fin absent de la page" : "section ambiguë : repère de fin présent sur plusieurs lignes");
    }

    // --- Occurrences des synonymes ---------------------------------------------------------------------------------------------------------------

    private static Dictionary<string, List<Occurrence>> Occurrences(DescripteurDocument descripteur, List<LigneLue> lignes, Contexte contexte)
    {
        // Index par premier mot du synonyme : une ligne n'est parcourue qu'une fois, quel que soit le nombre de synonymes.
        var index = new Dictionary<string, List<(PosteAttendu Poste, Synonyme Synonyme, string[] Cible)>>(StringComparer.Ordinal);
        foreach (var poste in descripteur.Postes.Where(p => p.Regle.Type is not (TypeRegle.CelluleDeTableau or TypeRegle.CelluleDeGrille)))
        {
            foreach (var synonyme in poste.Synonymes)
            {
                var cible = Cible(synonyme.Libelle);
                if (cible.Length == 0)
                {
                    continue;
                }

                if (!index.TryGetValue(cible[0], out var liste))
                {
                    liste = [];
                    index[cible[0]] = liste;
                }

                liste.Add((poste, synonyme, cible));
            }
        }

        var resultat = new Dictionary<string, List<Occurrence>>(StringComparer.Ordinal);
        var total = 0;

        void Ajouter(Occurrence o)
        {
            if (++total > PlafondObservations)
            {
                throw new TropDObservationsException();
            }

            if (!resultat.TryGetValue(o.Poste.Id, out var liste))
            {
                liste = [];
                resultat[o.Poste.Id] = liste;
            }

            liste.Add(o);
        }

        foreach (var ligne in lignes)
        {
            var trouvees = new List<Occurrence>();
            for (var i = 0; i < ligne.Jetons.Count; i++)
            {
                var norm = ligne.Jetons[i].Norm;
                foreach (var cle in new[] { norm, Normalisation.SansPonctuationFinale(norm) }.Distinct(StringComparer.Ordinal))
                {
                    if (!index.TryGetValue(cle, out var candidats))
                    {
                        continue;
                    }

                    foreach (var (poste, synonyme, cible) in candidats.Where(c => contexte.Portees[c.Poste.Id].Contient(ligne) && Correspond(ligne.Jetons, i, c.Cible)))
                    {
                        trouvees.Add(new Occurrence(poste, synonyme, ligne, i, cible.Length));
                    }
                }
            }

            // Le libellé le plus long l'emporte : un synonyme inclus dans un libellé plus long (d'un autre poste) n'est pas compté. Plusieurs postes qui lisent des colonnes d'une même ligne (J37) partagent
            // le même libellé, donc la même plage de jetons : ils sont tous comptés.
            var occupes = new HashSet<int>();
            foreach (var groupe in trouvees.GroupBy(o => (o.Debut, o.Longueur)).OrderByDescending(g => g.Key.Longueur).ThenBy(g => g.Key.Debut))
            {
                var plage = Enumerable.Range(groupe.Key.Debut, groupe.Key.Longueur).ToList();
                if (plage.Any(occupes.Contains))
                {
                    continue;
                }

                occupes.UnionWith(plage);
                foreach (var o in groupe)
                {
                    Ajouter(o);
                }
            }
        }

        foreach (var o in OccurrencesSurDeuxLignes(descripteur, lignes, contexte, resultat).ToList())
        {
            Ajouter(o);
        }

        return resultat;
    }

    // --- Association du montant ------------------------------------------------------------------------------------------------------------------

    private static Association Associer(Occurrence o, Contexte contexte) => o.Poste.Regle.Type switch
    {
        TypeRegle.MemeLigne => AssocierMemeLigneOuVide(o),
        TypeRegle.SousLeLibelle => AssocierSousLeLibelle(o, contexte),
        TypeRegle.CelluleDeTableau => AssocierCellule(o, contexte),
        TypeRegle.CodeDeLigne when o.Poste.Regle.Colonne is not null => AssocierCodeConfirme(o, contexte),
        TypeRegle.CodeDeLigne => AssocierCode(o),
        TypeRegle.Colonne => AssocierColonne(o, contexte.Lignes.Where(contexte.Portees[o.Poste.Id].Contient).ToList()),
        _ => Association.Aucune("règle d'association inconnue"),
    };

    private static Association DepuisMontant(MontantTrouve? montant, string motifAbsent) => montant switch
    {
        null => Association.Aucune(motifAbsent),
        { Lisible: false } => Association.Illisible(),
        _ => Association.Lue(montant.Valeur, montant.Texte),
    };

    /// <summary>Même ligne ; si le poste admet une case vide et que la ligne n'imprime aucun montant, l'association est « vide » (sans erreur).</summary>
    private static Association AssocierMemeLigneOuVide(Occurrence o)
    {
        var association = AssocierMemeLigne(o);
        return association is { Etat: Etat.Aucun } && o.Poste.Regle.VideAdmis ? Association.Videe("aucun montant imprimé à droite du libellé") : association;
    }

    /// <summary>
    /// Même ligne : montant à droite du libellé. Règle déterministe : si la ligne porte <b>plus d'un montant lisible</b> à droite du libellé (« Total 2025 12 000,00 », deux colonnes d'exercices), le premier
    /// ne peut pas être présumé le bon : le poste est ambigu, les candidats sont montrés et aucun n'est retenu. Un seul montant lisible : il est retenu ; un premier montant illisible reste illisible.
    /// </summary>
    private static Association AssocierMemeLigne(Occurrence o)
    {
        var position = o.Debut + o.Longueur;
        var premier = ProchainMontant(o.Ligne.Jetons, position);
        if (premier is not { Lisible: true })
        {
            return DepuisMontant(premier, "aucun montant à droite du libellé");
        }

        var lisibles = new List<decimal> { premier.Valeur };
        position = premier.Fin + 1;
        while (ProchainMontant(o.Ligne.Jetons, position) is { } suivant)
        {
            if (suivant.Lisible)
            {
                lisibles.Add(suivant.Valeur);
            }

            position = suivant.Fin + 1;
        }

        return lisibles.Count > 1
            ? Association.Ambigue(lisibles.Distinct().Take(PlafondCandidats).ToList(), "ambigu : plusieurs montants à droite du libellé sur la même ligne")
            : Association.Lue(premier.Valeur);
    }

    /// <summary>Code de ligne : montant qui suit le code (premier jeton égal au code dans la ligne) ; code absent de la ligne : aucun montant.</summary>
    private static Association AssocierCode(Occurrence o)
    {
        var position = PositionDuCode(o);
        return position < 0
            ? Association.Aucune("code de ligne absent de la ligne")
            : DepuisMontant(ProchainMontant(o.Ligne.Jetons, position + 1), "aucun montant après le code de ligne");
    }

    /// <summary>Position, dans la ligne, du premier jeton égal au code de ligne du poste ; -1 si la ligne ne le porte pas.</summary>
    private static int PositionDuCode(Occurrence o) => PositionDuCode(o.Ligne.Jetons, o.Poste);

    private static int PositionDuCode(IReadOnlyList<Jeton> jetons, PosteAttendu poste)
    {
        var code = Normalisation.Mot(poste.Regle.Parametre ?? string.Empty);
        for (var i = 0; i < jetons.Count; i++)
        {
            if (string.Equals(Normalisation.SansPonctuationFinale(jetons[i].Norm), code, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// « Libellé + colonne, confirmée par le code » (J37) : la ligne est trouvée par le libellé ; le montant est le premier montant qui suit le <b>code de ligne</b> lu sur cette ligne (un code « dont » placé avant n'est
    /// jamais pris pour le montant). Code présent sans aucun montant après lui : 0 si le poste le prévoit (case vide d'un tableau), sinon aucun montant ; un montant qui est lui-même un code du formulaire (la case vide
    /// est suivie du code de la colonne voisine) n'est jamais retenu. Code absent de la ligne : repli par la colonne (D38), valeur « à vérifier » ; si le montant trouvé par la colonne est précédé du code d'une autre case,
    /// c'est l'autre case qui est lue : aucun montant.
    /// </summary>
    private static Association AssocierCodeConfirme(Occurrence o, Contexte contexte)
    {
        var position = PositionDuCode(o);
        var debutLecture = position >= 0 ? position + 1 : o.Debut + o.Longueur;
        var coupe = JetonsJusquAuCodeSuivant(o, debutLecture);
        var jetons = coupe.Jetons;
        if (coupe.Autres.Count > 0)
        {
            // Le code de la case suivante apparaît plusieurs fois : il peut être le dernier groupe du montant (« 18 422 » puis le code 422). Une lecture par coupe possible ; aucune n'est retenue.
            var candidats = coupe.Autres.Prepend(jetons).Select(c => ProchainMontant(c, debutLecture)).Where(m => m is { Lisible: true }).Select(m => m!.Valeur).Distinct().Take(PlafondCandidats).ToList();
            return Association.Ambigue(candidats, "ambigu : le code de la case suivante apparaît plusieurs fois, il peut terminer le montant");
        }

        if (position >= 0)
        {
            var montant = ProchainMontant(jetons, position + 1);
            if (montant is null)
            {
                return o.Poste.Regle.VideVautZero ? ZeroDeCaseVide(o, contexte, position) : Association.Aucune("aucun montant après le code de ligne");
            }

            if (montant.Debut == montant.Fin && EstUnCode(jetons[montant.Debut].Norm, contexte, avecDont: true))
            {
                return Association.Aucune("aucun montant après le code de ligne : le jeton suivant est un code");
            }

            if (coupe.CodeSuivantDeclare && !coupe.Trouve && ProchainMontant(jetons, montant.Fin + 1) is not null)
            {
                return Association.Ambigue(montant.Lisible ? [montant.Valeur] : [], "ambigu : le code de la case suivante est absent alors que d'autres montants suivent");
            }

            return DepuisMontant(montant, "aucun montant après le code de ligne");
        }

        if (AssocierCodeSurLigneVoisine(o, contexte) is { } voisine)
        {
            return voisine;
        }

        if (CodeColleAuMontant(o, jetons) is { } colle)
        {
            return colle;
        }

        var (association, retenu) = ChoisirParColonne(o, o.Poste.Regle.Colonne!, contexte.Lignes.Where(contexte.Portees[o.Poste.Id].Contient).ToList(), jetons);
        if (retenu is { Lisible: true } && retenu.Debut > o.Debut + o.Longueur
            && EstUnCode(jetons[retenu.Debut - 1].Norm, contexte, avecDont: false))
        {
            return Association.Aucune("autre code de ligne à la place du code attendu");
        }

        return association.Etat == Etat.Valeur ? association with { Repli = true } : association;
    }

    /// <summary>Hauteur maximale (points) entre la ligne du libellé et la sous-ligne voisine qui porte le code de ligne : sous le pas de ligne du formulaire (11 points).</summary>
    private const double HauteurMaxLigneVoisine = 7.0;

    private const string MotifCodeVoisin = "code de ligne sur une ligne voisine du libellé";

    /// <summary>
    /// Code de ligne sur une sous-ligne voisine du libellé (J53, étape 2b ; D56) : le libellé est seul sur sa ligne et le code du poste est imprimé sur la sous-ligne « Dont… » voisine (à au plus
    /// <see cref="HauteurMaxLigneVoisine"/> points, même page, même portée, ligne sans libellé de poste). Ne s'active que si la ligne du libellé ne porte aucun code (ni celui du poste ni un autre code de ligne) ; sinon null.
    /// Exactement une ligne voisine porte le code : premier montant après le code sur cette ligne, sinon montant de la ligne du libellé à droite de l'abscisse du code, sinon 0 (case vide) ; plusieurs lignes
    /// voisines ou plusieurs montants : ambigu. Toujours « à vérifier » (<see cref="Association.Repli"/>), jamais « lu » sans réserve. Rien ne se lit à partir d'une sous-ligne qui ne porte pas le code du poste.
    /// </summary>
    private static Association? AssocierCodeSurLigneVoisine(Occurrence o, Contexte contexte)
    {
        if (o.Ligne.Jetons.Any(j => EstUnCode(j.Norm, contexte, avecDont: true)))
        {
            return null;
        }

        var portee = contexte.Portees[o.Poste.Id];
        var voisines = contexte.Lignes
            .Where(l => !ReferenceEquals(l, o.Ligne) && l.Page == o.Ligne.Page && portee.Contient(l) && Math.Abs(l.Y - o.Ligne.Y) <= HauteurMaxLigneVoisine
                && !contexte.LignesAvecLibelle.Contains(l) && PositionDuCode(l.Jetons, o.Poste) >= 0)
            .ToList();
        if (voisines.Count == 0)
        {
            return null;
        }

        if (voisines.Count > 1)
        {
            return Association.Ambigue([], "ambigu : le code de ligne figure sur plusieurs lignes voisines du libellé");
        }

        var voisine = voisines[0];
        var positionCode = PositionDuCode(voisine.Jetons, o.Poste);
        var xCode = voisine.Jetons[positionCode].Mot.X - MargeMontantEgare;
        var fin = PositionDuProchainCode(voisine.Jetons, positionCode + 1, contexte);
        if (fin < voisine.Jetons.Count && string.Equals(Normalisation.SansPonctuationFinale(voisine.Jetons[fin].Norm), Normalisation.Mot(o.Poste.Regle.Parametre ?? string.Empty), StringComparison.Ordinal))
        {
            return Association.Ambigue([], "ambigu : le code de ligne est répété sur la sous-ligne voisine du libellé");
        }

        // Jamais un montant au-delà du code suivant (« 262 260 1 234 » : 1 234 est la case 260).
        var montants = MontantsDe(voisine.Jetons.Take(fin).ToList(), positionCode + 1, contexte);
        if (montants.Count == 0)
        {
            var surLigneDuLibelle = MontantsDe(o.Ligne.Jetons, 0, contexte).Where(m => m.Fin < o.Debut || m.Debut >= o.Debut + o.Longueur).ToList();
            if (surLigneDuLibelle.Any(m => m.X < xCode))
            {
                // Un montant non rattaché sur la ligne du libellé, à gauche du code : pas de 0 ; repli par la colonne.
                return null;
            }

            montants = surLigneDuLibelle;
        }

        if (montants.Count > 1)
        {
            return Association.Ambigue(montants.Where(m => m.Lisible).Select(m => m.Valeur).Distinct().Take(PlafondCandidats).ToList(), "ambigu : plusieurs montants à droite du code de ligne voisin du libellé");
        }

        if (montants.Count == 1)
        {
            return DepuisMontant(montants[0], "aucun montant après le code de ligne") with { Repli = true, ARevoir = MotifCodeVoisin };
        }

        // Case vide : 0, jamais « lu » sans réserve ; un nombre non rattaché à droite du code sur une ligne du bloc (codes « dont » compris, ZeroDeCaseVide les écarte) le dit.
        var egare = contexte.Lignes.Any(l => l.Page == o.Ligne.Page && portee.Contient(l) && Math.Abs(l.Y - o.Ligne.Y) <= HauteurMaxMontantEgare
            && MontantsDe(l.Jetons, 0, contexte).Any(m => m.X >= xCode));
        return Association.Lue(0m) with { Repli = true, ARevoir = egare ? MotifCodeVoisin + " ; un montant non rattaché figure à proximité" : MotifCodeVoisin };
    }

    /// <summary>Indice du premier code du formulaire (« dont » compris) à partir de <paramref name="depuis"/> ; le nombre de jetons si aucun.</summary>
    private static int PositionDuProchainCode(IReadOnlyList<Jeton> jetons, int depuis, Contexte contexte)
    {
        for (var i = depuis; i < jetons.Count; i++)
        {
            if (EstUnCode(jetons[i].Norm, contexte, avecDont: true))
            {
                return i;
            }
        }

        return jetons.Count;
    }

    /// <summary>Montants des jetons à partir de <paramref name="depuis"/>, sans jamais compter un code du formulaire (« dont » compris) comme un montant.</summary>
    private static List<MontantTrouve> MontantsDe(IReadOnlyList<Jeton> jetons, int depuis, Contexte contexte)
    {
        var resultat = new List<MontantTrouve>();
        var position = depuis;
        while (ProchainMontant(jetons, position) is { } montant)
        {
            if (!(montant.Debut == montant.Fin && EstUnCode(jetons[montant.Debut].Norm, contexte, avecDont: true)))
            {
                resultat.Add(montant);
            }

            position = montant.Fin + 1;
        }

        return resultat;
    }

    /// <summary>
    /// Case vide d'une ligne (code sans montant) : 0. Ce 0 n'est « lu » que si aucun montant non rattaché n'est à proximité : sur une autre ligne située à au plus <see cref="HauteurMaxMontantEgare"/> points qui ne porte aucun code du
    /// formulaire (continuation d'un libellé), un nombre lisible à droite du code de la ligne peut être le montant de celle-ci passé à la ligne ; sinon « à vérifier ».
    /// </summary>
    private static Association ZeroDeCaseVide(Occurrence o, Contexte contexte, int positionCode)
    {
        var x = o.Ligne.Jetons[positionCode].Mot.X - MargeMontantEgare;
        var portee = contexte.Portees[o.Poste.Id];
        var egare = contexte.Lignes.Any(l =>
            !ReferenceEquals(l, o.Ligne) && portee.Contient(l) && l.Page == o.Ligne.Page && Math.Abs(l.Y - o.Ligne.Y) <= HauteurMaxMontantEgare
            && !l.Jetons.Any(j => EstUnCode(j.Norm, contexte, avecDont: true))
            && l.Jetons.Any(j => j.Mot.X >= x && LectureMontant.TryLire(j.Norm, out _)));
        return egare
            ? Association.Lue(0m) with { ARevoir = "case vide lue 0 : un montant non rattaché figure à proximité, à vérifier" }
            : Association.Lue(0m);
    }

    private const double HauteurMaxMontantEgare = 12.0;

    private const double MargeMontantEgare = 5.0;

    /// <summary>Jetons de la ligne bornés au code de la case suivante : <see cref="Jetons"/> coupés au premier ; <see cref="Autres"/> : coupes aux occurrences suivantes si le code apparaît plusieurs fois.</summary>
    private sealed record CoupeCodeSuivant(IReadOnlyList<Jeton> Jetons, IReadOnlyList<IReadOnlyList<Jeton>> Autres, bool CodeSuivantDeclare, bool Trouve);

    /// <summary>
    /// Jetons de la ligne jusqu'au code de la case suivante (exclu), à partir de <paramref name="depuis"/> : dans un tableau serré, le code de la case voisine touche le dernier groupe du montant (« 18 000 » puis « 422 »
    /// à 3 points) et serait lu comme un groupe de plus. Sans code suivant déclaré, ou s'il n'est pas sur la ligne : tous les jetons. Code présent plusieurs fois : coupe au premier et au dernier (ambigu).
    /// </summary>
    private static CoupeCodeSuivant JetonsJusquAuCodeSuivant(Occurrence o, int depuis)
    {
        var jetons = o.Ligne.Jetons;
        if (o.Poste.Regle.CodeSuivant is not { } suivant)
        {
            return new CoupeCodeSuivant(jetons, [], false, false);
        }

        var code = Normalisation.Mot(suivant);
        var positions = new List<int>();
        for (var i = Math.Max(depuis, 0); i < jetons.Count; i++)
        {
            if (string.Equals(Normalisation.SansPonctuationFinale(jetons[i].Norm), code, StringComparison.Ordinal))
            {
                positions.Add(i);
            }
        }

        return positions.Count == 0
            ? new CoupeCodeSuivant(jetons, [], true, false)
            : new CoupeCodeSuivant(jetons.Take(positions[0]).ToList(), positions.Skip(1).Select(q => (IReadOnlyList<Jeton>)jetons.Take(q).ToList()).ToList(), true, true);
    }

    private static bool EstUnCode(string norm, Contexte contexte, bool avecDont)
    {
        var mot = Normalisation.SansPonctuationFinale(norm);
        return contexte.CodesDeLigne.Contains(mot) || (avecDont && contexte.CodesDont.Contains(mot));
    }

    /// <summary>
    /// Colonne : en-tête désigné = occurrence la plus proche au-dessus de la ligne du libellé, sur la même page ; montants de la ligne dans la fenêtre horizontale de D38 (<see cref="AnalyseDeclaration.FenetreX"/>),
    /// plus petite distance pondérée Δx + 4·Δy (D38) ; égalité à <see cref="AnalyseDeclaration.EgaliteX"/> près : ambigu, aucun retenu. Δx : distance entre l'intervalle du montant et celui de l'en-tête.
    /// </summary>
    private static Association AssocierColonne(Occurrence o, List<LigneLue> lignes) => ChoisirParColonne(o, o.Poste.Regle.Parametre ?? string.Empty, lignes).Association;

    private static (Association Association, MontantTrouve? Montant) ChoisirParColonne(Occurrence o, string enTete, List<LigneLue> lignes, IReadOnlyList<Jeton>? jetonsDeLaLigne = null)
    {
        var jetons = jetonsDeLaLigne ?? o.Ligne.Jetons;
        var cible = Cible(enTete);
        var enTetes = lignes
            .Where(l => l.Page == o.Ligne.Page && l.Y > o.Ligne.Y)
            .SelectMany(l => Trouver(l, cible).Select(debut => (Ligne: l, Debut: debut)))
            .ToList();
        if (enTetes.Count == 0)
        {
            return (Association.Aucune("en-tête de colonne introuvable"), null);
        }

        var plusProche = enTetes.Min(e => e.Ligne.Y - o.Ligne.Y);
        var retenus = enTetes.Where(e => e.Ligne.Y - o.Ligne.Y <= plusProche).ToList();
        if (retenus.Count > 1)
        {
            return (Association.Ambigue([], "ambigu : plusieurs en-têtes de colonne à égale distance"), null);
        }

        var (ligneEnTete, debut) = retenus[0];
        var x0 = ligneEnTete.Jetons[debut].Mot.X;
        var x1 = ligneEnTete.Jetons[debut + cible.Length - 1].Mot.XFin;
        var yEnTete = ligneEnTete.Jetons[debut].Mot.Y;

        var proches = new List<(MontantTrouve Montant, double Poids)>();
        var position = o.Debut + o.Longueur;
        while (ProchainMontant(jetons, position) is { } montant)
        {
            var dx = Math.Max(0, Math.Max(x0 - montant.XFin, montant.X - x1));
            if (dx <= AnalyseDeclaration.FenetreX)
            {
                proches.Add((montant, dx + (AnalyseDeclaration.PoidsY * Math.Abs(montant.Y - yEnTete))));
            }

            position = montant.Fin + 1;
        }

        if (proches.Count == 0)
        {
            return (Association.Aucune("aucun montant sous l'en-tête de colonne"), null);
        }

        var minimum = proches.Min(p => p.Poids);
        var egaux = proches.Where(p => p.Poids - minimum <= AnalyseDeclaration.EgaliteX).Select(p => p.Montant).ToList();
        if (egaux.Count > 1)
        {
            return (Association.Ambigue(egaux.Where(m => m.Lisible).Select(m => m.Valeur).Take(PlafondCandidats).ToList(), "ambigu : plusieurs montants à égale distance de l'en-tête de colonne"), null);
        }

        return (DepuisMontant(egaux[0], "aucun montant sous l'en-tête de colonne"), egaux[0]);
    }

    // --- Un poste --------------------------------------------------------------------------------------------------------------------------------

    private static string LibelleSource(Occurrence o) =>
        TexteDeclaration.Tronquer(string.Join(' ', o.Ligne.Jetons.Skip(o.Debut).Take(o.Longueur).Select(j => j.Mot).Distinct().Select(m => m.Texte)));

    private static Poste Resoudre(PosteAttendu poste, List<Occurrence> occurrences, Contexte contexte)
    {
        ValeurLue NonTrouve(string motif, Occurrence? o = null, IReadOnlyList<decimal>? candidats = null) =>
            new(poste.Id, poste.ChampCible, null, o is null ? string.Empty : LibelleSource(o), o?.Ligne.Page ?? 0, NiveauConfiance.NonTrouveOuAmbigu, motif, candidats ?? []);

        if (contexte.Portees[poste.Id].Erreur is { } erreurPortee)
        {
            return new Poste(NonTrouve(erreurPortee), null);
        }

        if (poste.Regle.Type == TypeRegle.CelluleDeGrille)
        {
            return ResoudreCelluleDeGrille(poste, contexte);
        }

        if (poste.Regle.Type == TypeRegle.CelluleDeTableau)
        {
            var (lignesDeCellule, motifCellule, premiere) = OccurrencesDeCellule(poste, contexte);
            if (motifCellule is not null)
            {
                return new Poste(NonTrouve(motifCellule, premiere), null);
            }

            occurrences = lignesDeCellule;
        }
        else if (occurrences.Count == 0)
        {
            return new Poste(NonTrouve("libellé non trouvé dans le document"), null);
        }

        if (poste.Regle is { Type: TypeRegle.CodeDeLigne, Colonne: not null })
        {
            // « Libellé + colonne, confirmée par le code » : entre plusieurs lignes du même libellé, celle qui porte le code ; aucune ne le porte et il y en a plusieurs : ambigu, aucune n'est choisie.
            var avecCode = occurrences.Where(o => PositionDuCode(o) >= 0).ToList();
            if (avecCode.Count > 0)
            {
                occurrences = avecCode;
            }
            else if (occurrences.Count > 1)
            {
                return new Poste(NonTrouve("ambigu : plusieurs lignes portent le libellé, aucune ne porte le code de ligne", occurrences[0]), null);
            }
        }

        var associations = occurrences.Select(o => (Occurrence: o, Association: Associer(o, contexte))).ToList();
        var lues = associations.Where(a => a.Association.Etat == Etat.Valeur).ToList();
        var ambigues = associations.Where(a => a.Association.Etat == Etat.Ambigu).ToList();
        var illisibles = associations.Any(a => a.Association.Etat == Etat.Illisible);
        var distinctes = lues.Select(a => a.Association.Valeur!.Value).Distinct().ToList();

        if (ambigues.Count > 0 || (lues.Count > 0 && illisibles) || distinctes.Count > 1)
        {
            var candidats = distinctes.Concat(ambigues.SelectMany(a => a.Association.Candidats)).Distinct().Take(PlafondCandidats).ToList();
            var motif = ambigues.Count > 0 ? ambigues[0].Association.Motif! : "ambigu : plusieurs occurrences du libellé aux montants différents ou illisibles";
            return new Poste(NonTrouve(motif, occurrences[0], candidats), null);
        }

        if (lues.Count > 0)
        {
            // Occurrences concordantes (même valeur) via des synonymes d'origines différentes : la confiance retenue est la plus basse, soit l'origine la moins sûre (ordre de OrigineSynonyme).
            var (o, a) = lues[0];
            var moinsSure = lues.MaxBy(l => l.Occurrence.Synonyme.Origine).Occurrence.Synonyme;
            return new Poste(new ValeurLue(poste.Id, poste.ChampCible, a.Valeur, LibelleSource(o), o.Ligne.Page, NiveauConfiance.Lu, null, [], false, a.TexteLu), moinsSure, lues.Any(l => l.Association.Repli), lues.Select(l => l.Association.ARevoir).FirstOrDefault(m => m is not null));
        }

        if (associations.All(a => a.Association.Etat == Etat.Vide))
        {
            return new Poste(NonTrouve(associations[0].Association.Motif!, occurrences[0]) with { Vide = true }, null);
        }

        return illisibles
            ? new Poste(NonTrouve("valeur illisible", occurrences[0]), null)
            : new Poste(NonTrouve(associations[0].Association.Motif!, occurrences[0]), null);
    }

    /// <summary>
    /// Valeur d'un poste « cellule de grille » (J53) : lue par la position seule, jamais « lue » au sens du moteur (aucun intitulé dans le PDF : la valeur est « à vérifier », motif <see cref="MotifLectureParPosition"/>, ajouté par
    /// <see cref="Confiance"/>). Colonne vide : sans valeur et sans erreur ; ambiguë, illisible ou introuvable : aucune valeur retenue.
    /// </summary>
    private static Poste ResoudreCelluleDeGrille(PosteAttendu poste, Contexte contexte)
    {
        var grille = contexte.Grilles[poste.Regle.Grille!];
        var source = TexteDeclaration.Tronquer($"grille : {poste.Regle.Rangee!.Value}, {poste.Regle.Parametre}");
        ValeurLue Sans(string motif, IReadOnlyList<decimal>? candidats = null, bool vide = false) =>
            new(poste.Id, poste.ChampCible, null, grille.Erreur is null ? source : string.Empty, grille.Erreur is null ? grille.Page : 0, NiveauConfiance.NonTrouveOuAmbigu, motif, candidats ?? [], vide);

        if (grille.Erreur is { } erreur)
        {
            return new Poste(Sans(erreur), null);
        }

        var a = grille.Cellule(poste.Regle.Rangee!.Value, poste.Regle.Parametre!);
        return a.Etat switch
        {
            Etat.Valeur => new Poste(new ValeurLue(poste.Id, poste.ChampCible, a.Valeur, source, grille.Page, NiveauConfiance.Lu, null, [], false, a.TexteLu), null, false, a.ARevoir),
            Etat.Vide => new Poste(Sans(a.Motif!, vide: true), null),
            Etat.Ambigu => new Poste(Sans(a.Motif!, a.Candidats), null),
            Etat.Illisible => new Poste(Sans("valeur illisible"), null),
            _ => new Poste(Sans(a.Motif ?? "aucun nombre à cette position"), null),
        };
    }

    // --- Contrôles de cohérence et confiance -----------------------------------------------------------------------------------------------------

    private static List<ResultatControle> EvaluerControles(DescripteurDocument descripteur, List<Poste> postes)
    {
        // J38 : un terme (jamais le total) que le document laisse vide vaut 0 quand le contrôle le prévoit (colonne sans objet d'un tableau).
        decimal? ValeurDe(string id, bool videVautZero)
        {
            var valeur = postes.First(p => p.Valeur.PosteId == id).Valeur;
            return valeur.Valeur ?? (videVautZero && valeur.Vide ? 0m : null);
        }

        var resultats = new List<ResultatControle>();
        foreach (var c in descripteur.Controles)
        {
            var total = new TermeControle(c.Total, ValeurDe(c.Total, false));
            var termes = c.Termes.Select(t => new TermeControle(t, ValeurDe(t, c.VidesVautZero))).Concat(c.TermesSoustraits.Select(t => new TermeControle(t, ValeurDe(t, c.VidesVautZero), true))).ToList();
            var evaluable = total.Valeur is not null && termes.All(t => t.Valeur is not null);
            decimal? somme = evaluable ? termes.Sum(t => t.Soustrait ? -t.Valeur!.Value : t.Valeur!.Value) : null;

            // Liasse sans centimes : chaque terme et le total sont arrondis à l'euro (± 0,5 € chacun), l'écart toléré est ⌊(n + 1) / 2⌋ euros, n étant le nombre de termes (décision D56, lecture V-H).
            var tolerance = c.ToleranceArrondi ? decimal.Floor((termes.Count + 1) / 2m) : 0m;
            var reussi = evaluable && Math.Abs(total.Valeur!.Value - somme!.Value) <= tolerance;
            resultats.Add(new ResultatControle(c.Id, total, termes, evaluable, reussi, somme, tolerance, c.Informatif));
        }

        return resultats;
    }

    /// <summary>
    /// Confiance (cadrage J35 § 3.5), déterministe : lu = synonyme officiel, règle « même ligne » ou « code de ligne », contrôle réussi quand le poste en a un ; à vérifier = synonyme constaté sur empreinte
    /// ou de cabinet, règle « colonne », contrôle en échec ou non évaluable ; sans valeur : non trouvé ou ambigu. La valeur lue n'est jamais modifiée.
    /// </summary>
    private static ValeurLue Confiance(Poste poste, DescripteurDocument descripteur, List<ResultatControle> controles)
    {
        var lue = poste.Valeur;
        var regle = descripteur.Postes.First(p => p.Id == lue.PosteId).Regle.Type;
        if (lue.Valeur is null || (poste.Synonyme is null && regle != TypeRegle.CelluleDeGrille))
        {
            return lue;
        }

        var motifs = new List<string>();
        if (descripteur.Reserve is { } reserve)
        {
            // J40 : réserve générale du document : jamais « lu », quelle que soit l'origine du synonyme.
            motifs.Add(reserve);
        }

        if (regle == TypeRegle.CelluleDeGrille)
        {
            // J53 : aucun intitulé dans le PDF, jamais « lu » : la position seule désigne le nombre.
            motifs.Add(MotifLectureParPosition);
        }
        else if (poste.Synonyme!.Origine == OrigineSynonyme.ConstateSurEmpreinte)
        {
            motifs.Add("synonyme constaté sur empreinte, à vérifier");
        }
        else if (poste.Synonyme.Origine == OrigineSynonyme.VarianteDeCabinet)
        {
            motifs.Add("synonyme de cabinet, à vérifier");
        }

        if (regle == TypeRegle.Colonne)
        {
            motifs.Add("association par colonne, à vérifier");
        }

        if (poste.ARevoir is not null)
        {
            motifs.Add(poste.ARevoir);
        }

        if (poste.Repli)
        {
            motifs.Add("code de ligne absent de la ligne : montant lu par la colonne, à vérifier");
        }

        foreach (var c in controles.Where(c => (c.Total.PosteId == lue.PosteId || c.Termes.Any(t => t.PosteId == lue.PosteId)) && !c.Reussi))
        {
            var libelleTotal = descripteur.Postes.First(p => p.Id == c.Total.PosteId).LibellePoste;
            if (c.Informatif)
            {
                // Contrôle informatif : seul son échec compte (un contrôle non évaluable est ignoré).
                if (c.Evaluable)
                {
                    motifs.Add($"contrôle informatif en échec : {libelleTotal}");
                }

                continue;
            }

            motifs.Add(c.Evaluable ? $"contrôle de cohérence en échec : {libelleTotal}" : $"contrôle de cohérence non évaluable : {libelleTotal}");
        }

        return motifs.Count == 0 ? lue : lue with { Confiance = NiveauConfiance.AVerifier, Motif = string.Join(" ; ", motifs) };
    }
}
