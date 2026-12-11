using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Regles.Documents;

/// <summary>
/// Validation d'un descripteur (J36) : cohérence interne seulement (aucune règle fiscale). Les libellés sont comparés après <see cref="Normalisation.Libelle"/> : deux postes ne partagent aucun synonyme,
/// un repère d'identité n'est pas un synonyme, les identifiants sont uniques.
/// </summary>
public static class ValidationDescripteur
{
    internal const int MaxSynonymesParPoste = 30;
    internal const int MaxReperes = 20;
    internal const int MaxControles = 20;
    internal const int MaxPages = 10;
    internal const int MaxSections = 10;
    internal const int MaxTableaux = 5;
    internal const int MaxColonnes = 20;
    internal const int MaxGrilles = 3;
    internal const decimal MaxAbscisseGrille = 2000m;
    internal const int MaxLignesDeBloc = 10;
    internal const int MaxComplementsMillesime = 5;
    internal const int MaxTermes = 20;
    internal const int MaxLongueurLibelle = 120;
    internal const int MaxLongueurId = 80;
    internal const int MaxLongueurReserve = 300;
    internal const decimal MaxHauteurSousLibelle = 60m;
    private const int AnneeMin = 2000;
    private const int AnneeMax = 2100;

    /// <summary>Liste des erreurs, vide si le descripteur est valide. Les messages ne citent que des données du descripteur.</summary>
    public static IReadOnlyList<string> Valider(DescripteurDocument d)
    {
        ArgumentNullException.ThrowIfNull(d);
        var erreurs = new List<string>();
        ValiderIdentite(d, erreurs);
        var reperes = ValiderReperes(d, erreurs);
        var reperesDePage = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var pages = ValiderPages(d, reperesDePage, erreurs);
        var sections = ValiderSections(d, pages, erreurs);
        ValiderMillesime(d, pages, erreurs);
        var tableaux = ValiderTableaux(d, pages, sections, erreurs);
        var grilles = ValiderGrilles(d, pages, erreurs);
        var ids = ValiderPostes(d, pages, sections, tableaux, grilles, erreurs);
        ValiderCodes(d, erreurs);
        ValiderSynonymes(d, reperes, reperesDePage, erreurs);
        ValiderControles(d, ids, erreurs);
        return erreurs;
    }

    private static bool IdValide(string? id) =>
        !string.IsNullOrEmpty(id) && id.Length <= MaxLongueurId && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');

    private static void ValiderIdentite(DescripteurDocument d, List<string> erreurs)
    {
        if (!IdValide(d.Id))
        {
            erreurs.Add("Identifiant de descripteur absent ou invalide (lettres, chiffres, « - », « _ », « . »).");
        }

        if (string.IsNullOrWhiteSpace(d.Titre) || d.Titre.Length > MaxLongueurLibelle)
        {
            erreurs.Add("Le titre du document est absent ou trop long.");
        }

        if (d.Version < 1)
        {
            erreurs.Add("La version du descripteur doit être un entier supérieur ou égal à 1.");
        }

        if (!Enum.IsDefined(d.Module))
        {
            erreurs.Add("Module cible inconnu.");
        }

        var m = d.Millesime;
        if (m.AnneeRevenus is < AnneeMin or > AnneeMax || m.AnneeLue is < AnneeMin or > AnneeMax)
        {
            erreurs.Add("Millésime hors du domaine admis (années 2000 à 2100).");
        }

        if (Normalisation.Libelle(m.Libelle ?? string.Empty).Length == 0)
        {
            erreurs.Add("Le libellé qui porte l'année du millésime est vide.");
        }

        if (d.Reserve is not null && (string.IsNullOrWhiteSpace(d.Reserve) || d.Reserve.Length > MaxLongueurReserve))
        {
            erreurs.Add($"La réserve du document est vide ou dépasse {MaxLongueurReserve.ToString(CultureInfo.InvariantCulture)} caractères.");
        }
    }

    private static List<string> ValiderReperes(DescripteurDocument d, List<string> erreurs)
    {
        var reperes = d.ReperesIdentite.Select(r => Normalisation.Libelle(r ?? string.Empty)).ToList();
        if (reperes.Count > MaxReperes || (reperes.Count == 0 && d.Pages.Count == 0))
        {
            erreurs.Add($"Le nombre de repères d'identité doit être de 1 à {MaxReperes.ToString(CultureInfo.InvariantCulture)} (ou 0 si le descripteur déclare des pages).");
        }

        if (reperes.Any(r => r.Length == 0 || r.Length > MaxLongueurLibelle))
        {
            erreurs.Add("Un repère d'identité est vide ou trop long.");
        }

        return reperes;
    }

    private static HashSet<string> ValiderPages(DescripteurDocument d, Dictionary<string, List<string>> reperesDePage, List<string> erreurs)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (d.Pages.Count > MaxPages)
        {
            erreurs.Add($"Au plus {MaxPages.ToString(CultureInfo.InvariantCulture)} pages logiques.");
        }

        foreach (var page in d.Pages)
        {
            if (!IdValide(page.Id) || !ids.Add(page.Id))
            {
                erreurs.Add("Identifiant de page absent, invalide ou en double.");
            }

            // J40 : les repères « ligne entière » sont requis comme les repères d'identité ; la page en porte de 1 à 20 en tout, sans répétition.
            var normalises = page.ReperesIdentite.Concat(page.ReperesLigneEntiere).Select(r => Normalisation.Libelle(r ?? string.Empty)).ToList();
            if ((normalises.Count == 0 && page.Grille is null) || normalises.Count > MaxReperes || normalises.Any(r => r.Length == 0 || r.Length > MaxLongueurLibelle) || normalises.Distinct(StringComparer.Ordinal).Count() != normalises.Count)
            {
                erreurs.Add($"Page {page.Id} : de 1 à {MaxReperes.ToString(CultureInfo.InvariantCulture)} repères non vides et distincts (repères d'identité et repères de ligne entière).");
            }

            if (page.SuitDe is not null && (!IdValide(page.SuitDe) || !ids.Contains(page.SuitDe) || string.Equals(page.SuitDe, page.Id, StringComparison.Ordinal)))
            {
                erreurs.Add($"Page {page.Id} : la page qu'elle suit est inconnue, identique à elle-même ou déclarée après elle.");
            }

            if (IdValide(page.Id))
            {
                reperesDePage[page.Id] = normalises;
            }
        }

        if (d.Pages.Count > 0 && d.ReperesIdentite.Count == 0 && d.Pages.All(p => p.Facultative))
        {
            erreurs.Add("Au moins une page logique obligatoire (ou un repère d'identité du document) est nécessaire pour identifier le document.");
        }

        return ids;
    }

    /// <summary>
    /// Grilles de nombres sans intitulé (J53) : identifiant valide et unique, page déclarée qui la désigne en retour (une page, une grille ; page obligatoire), de 1 à 20 colonnes aux identifiants distincts, intervalles
    /// [de ; a[ dans [0 ; 2000], non vides, disjoints ; colonne du total déclarée ; marge d'ambiguïté strictement positive et inférieure à la moitié de la plus petite colonne.
    /// </summary>
    private static Dictionary<string, GrilleDePage> ValiderGrilles(DescripteurDocument d, HashSet<string> pages, List<string> erreurs)
    {
        var grilles = new Dictionary<string, GrilleDePage>(StringComparer.Ordinal);
        if (d.Grilles.Count > MaxGrilles)
        {
            erreurs.Add($"Au plus {MaxGrilles.ToString(CultureInfo.InvariantCulture)} grilles.");
        }

        foreach (var g in d.Grilles)
        {
            if (!IdValide(g.Id) || !grilles.TryAdd(g.Id, g))
            {
                erreurs.Add("Identifiant de grille absent, invalide ou en double.");
            }

            var page = d.Pages.FirstOrDefault(p => string.Equals(p.Id, g.Page, StringComparison.Ordinal));
            if (!pages.Contains(g.Page) || page is null)
            {
                erreurs.Add($"Grille {g.Id} : la page désignée est inconnue.");
            }
            else if (!string.Equals(page.Grille, g.Id, StringComparison.Ordinal) || page.Facultative)
            {
                erreurs.Add($"Grille {g.Id} : la page désignée déclare cette grille (et n'est pas facultative).");
            }

            ValiderColonnesDeGrille(g, erreurs);
        }

        foreach (var p in d.Pages.Where(p => p.Grille is not null))
        {
            var portees = d.Grilles.Where(g => string.Equals(g.Id, p.Grille, StringComparison.Ordinal)).ToList();
            if (portees.Count != 1 || !string.Equals(portees[0].Page, p.Id, StringComparison.Ordinal) || d.Pages.Count(x => string.Equals(x.Grille, p.Grille, StringComparison.Ordinal)) != 1)
            {
                erreurs.Add($"Page {p.Id} : la grille désignée est inconnue, ne désigne pas cette page ou est partagée par plusieurs pages.");
            }
        }

        return grilles;
    }

    private static void ValiderColonnesDeGrille(GrilleDePage g, List<string> erreurs)
    {
        if (g.Colonnes.Count is 0 or > MaxColonnes)
        {
            erreurs.Add($"Grille {g.Id} : de 1 à {MaxColonnes.ToString(CultureInfo.InvariantCulture)} colonnes.");
            return;
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var c in g.Colonnes)
        {
            if (!IdValide(c.Id) || !ids.Add(c.Id))
            {
                erreurs.Add($"Grille {g.Id} : identifiant de colonne absent, invalide ou en double.");
            }

            if (c.De < 0m || c.A > MaxAbscisseGrille || c.De >= c.A)
            {
                erreurs.Add($"Grille {g.Id}, colonne {c.Id} : l'intervalle horizontal est non vide et compris entre 0 et {MaxAbscisseGrille.ToString("0", CultureInfo.InvariantCulture)} points.");
            }
        }

        var triees = g.Colonnes.OrderBy(c => c.De).ToList();
        for (var i = 1; i < triees.Count; i++)
        {
            if (triees[i].De < triees[i - 1].A)
            {
                erreurs.Add($"Grille {g.Id} : les intervalles de deux colonnes se recouvrent.");
                break;
            }
        }

        if (!g.Colonnes.Any(c => string.Equals(c.Id, g.ColonneTotal, StringComparison.Ordinal)))
        {
            erreurs.Add($"Grille {g.Id} : la colonne du total n'existe pas.");
        }

        var plusEtroite = g.Colonnes.Where(c => c.De < c.A).Select(c => c.A - c.De).DefaultIfEmpty(0m).Min();
        if (g.MargeAmbiguite <= 0m || g.MargeAmbiguite >= plusEtroite / 2m)
        {
            erreurs.Add($"Grille {g.Id} : la marge d'ambiguïté est strictement positive et inférieure à la moitié de la plus étroite des colonnes.");
        }
    }

    private static Dictionary<string, SectionDePage> ValiderSections(DescripteurDocument d, HashSet<string> pages, List<string> erreurs)
    {
        var sections = new Dictionary<string, SectionDePage>(StringComparer.Ordinal);
        if (d.Sections.Count > MaxSections)
        {
            erreurs.Add($"Au plus {MaxSections.ToString(CultureInfo.InvariantCulture)} sections.");
        }

        foreach (var s in d.Sections)
        {
            if (!IdValide(s.Id) || !sections.TryAdd(s.Id, s))
            {
                erreurs.Add("Identifiant de section absent, invalide ou en double.");
            }

            if (!pages.Contains(s.Page))
            {
                erreurs.Add($"Section {s.Id} : la page désignée est inconnue.");
            }

            if (Normalisation.Libelle(s.Debut ?? string.Empty).Length == 0 || (s.Fin is not null && Normalisation.Libelle(s.Fin).Length == 0))
            {
                erreurs.Add($"Section {s.Id} : repère de début vide, ou repère de fin vide.");
            }

            if (s.FinFacultative && s.Fin is null)
            {
                erreurs.Add($"Section {s.Id} : une fin facultative suppose un repère de fin.");
            }

            if (s.FinPremiere && s.Fin is null)
            {
                erreurs.Add($"Section {s.Id} : une fin « première occurrence » suppose un repère de fin.");
            }
        }

        return sections;
    }

    private static void ValiderMillesime(DescripteurDocument d, HashSet<string> pages, List<string> erreurs)
    {
        var complements = d.Millesime.Complements ?? [];
        if (complements.Count > MaxComplementsMillesime)
        {
            erreurs.Add($"Au plus {MaxComplementsMillesime.ToString(CultureInfo.InvariantCulture)} vérifications complémentaires du millésime.");
        }

        foreach (var v in d.Millesime.Verifications)
        {
            if (!Enum.IsDefined(v.Forme) || !Enum.IsDefined(v.Emplacement))
            {
                erreurs.Add("Millésime : forme ou emplacement de l'année inconnu.");
            }

            if (Normalisation.Libelle(v.Libelle ?? string.Empty).Length == 0 || v.AnneeLue is < AnneeMin or > AnneeMax)
            {
                erreurs.Add("Millésime : libellé vide ou année hors du domaine admis (années 2000 à 2100).");
            }

            if (v.HauteurMax is { } hauteur && (!(hauteur > 0 && hauteur <= MaxHauteurSousLibelle) || v.Emplacement != EmplacementAnnee.SousLeLibelle))
            {
                erreurs.Add($"Millésime : la hauteur maximale est de 0 (exclu) à {MaxHauteurSousLibelle.ToString("0", CultureInfo.InvariantCulture)} points et réservée à l'emplacement « sous le libellé ».");
            }

            if (v.Apres is not null && Normalisation.Libelle(v.Apres).Length == 0)
            {
                erreurs.Add("Millésime : le libellé d'ancrage (« apres ») ne peut pas être vide.");
            }

            if (d.Pages.Count > 0 ? v.Page is null || !pages.Contains(v.Page) : v.Page is not null)
            {
                erreurs.Add("Millésime : chaque vérification se rattache à une page déclarée (et à aucune si le descripteur n'a pas de pages).");
            }
            else if (v.Page is not null && d.Pages.First(p => p.Id == v.Page).Facultative)
            {
                erreurs.Add("Millésime : une vérification ne peut pas se rattacher à une page facultative.");
            }
        }
    }

    private static Dictionary<string, TableauDePage> ValiderTableaux(DescripteurDocument d, HashSet<string> pages, Dictionary<string, SectionDePage> sections, List<string> erreurs)
    {
        var tableaux = new Dictionary<string, TableauDePage>(StringComparer.Ordinal);
        if (d.Tableaux.Count > MaxTableaux)
        {
            erreurs.Add($"Au plus {MaxTableaux.ToString(CultureInfo.InvariantCulture)} tableaux.");
        }

        foreach (var t in d.Tableaux)
        {
            if (!IdValide(t.Id) || !tableaux.TryAdd(t.Id, t))
            {
                erreurs.Add("Identifiant de tableau absent, invalide ou en double.");
            }

            if (!pages.Contains(t.Page))
            {
                erreurs.Add($"Tableau {t.Id} : la page désignée est inconnue.");
            }

            if (!sections.TryGetValue(t.Section, out var section) || section.Page != t.Page)
            {
                erreurs.Add($"Tableau {t.Id} : la section est inconnue ou n'appartient pas à la page du tableau.");
            }

            if (Normalisation.Libelle(t.PremiereLigne ?? string.Empty).Length is 0 or > MaxLongueurLibelle)
            {
                erreurs.Add($"Tableau {t.Id} : le libellé de la première ligne est vide ou trop long.");
            }

            ValiderColonnes(t, erreurs);
            var avecMarqueur = t.MarqueurDeBloc is not null;
            var lignes = t.LignesDeBloc ?? [];
            if (avecMarqueur != (lignes.Count > 0) || lignes.Count > MaxLignesDeBloc
                || (avecMarqueur && Normalisation.Libelle(t.MarqueurDeBloc!).Length == 0)
                || lignes.Any(l => Normalisation.Libelle(l ?? string.Empty).Length == 0))
            {
                erreurs.Add($"Tableau {t.Id} : le marqueur de bloc et les libellés des lignes de bloc vont ensemble (de 1 à {MaxLignesDeBloc.ToString(CultureInfo.InvariantCulture)} libellés non vides).");
            }
        }

        return tableaux;
    }

    private static void ValiderColonnes(TableauDePage t, List<string> erreurs)
    {
        if (t.Colonnes.Count is 0 or > MaxColonnes)
        {
            erreurs.Add($"Tableau {t.Id} : de 1 à {MaxColonnes.ToString(CultureInfo.InvariantCulture)} colonnes.");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var enTetes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var c in t.Colonnes)
        {
            if (!IdValide(c.Id) || !ids.Add(c.Id))
            {
                erreurs.Add($"Tableau {t.Id} : identifiant de colonne absent, invalide ou en double.");
            }

            var normalises = c.EnTetes.Select(e => Normalisation.Libelle(e ?? string.Empty)).ToList();
            if (normalises.Count is 0 or > MaxSynonymesParPoste || normalises.Any(e => e.Length == 0 || e.Length > MaxLongueurLibelle))
            {
                erreurs.Add($"Tableau {t.Id}, colonne {c.Id} : de 1 à {MaxSynonymesParPoste.ToString(CultureInfo.InvariantCulture)} en-têtes non vides.");
            }

            foreach (var e in normalises.Distinct(StringComparer.Ordinal).Where(e => !enTetes.Add(e)))
            {
                erreurs.Add($"Tableau {t.Id} : l'en-tête « {e} » est partagé par deux colonnes.");
            }
        }
    }

    private static HashSet<string> ValiderPostes(DescripteurDocument d, HashSet<string> pages, Dictionary<string, SectionDePage> sections, Dictionary<string, TableauDePage> tableaux, Dictionary<string, GrilleDePage> grilles, List<string> erreurs)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (d.Postes.Count == 0 || d.Postes.Count > LecteurDescripteur.MaxPostes)
        {
            erreurs.Add($"Le nombre de postes doit être de 1 à {LecteurDescripteur.MaxPostes.ToString(CultureInfo.InvariantCulture)}.");
        }

        foreach (var p in d.Postes)
        {
            if (!IdValide(p.Id))
            {
                erreurs.Add("Identifiant de poste absent ou invalide.");
            }
            else if (!ids.Add(p.Id))
            {
                erreurs.Add($"Identifiant de poste en double : {p.Id}.");
            }

            if (p.ChampCible is not null && string.IsNullOrWhiteSpace(p.ChampCible))
            {
                erreurs.Add($"Poste {p.Id} : champ cible vide (omis seulement pour un poste de contrôle seul).");
            }

            ValiderRattachement(p, d.Pages.Count > 0, pages, sections, erreurs);

            if (string.IsNullOrWhiteSpace(p.LibellePoste))
            {
                erreurs.Add($"Poste {p.Id} : libellé du poste absent.");
            }

            ValiderRegle(p, tableaux, grilles, erreurs);
        }

        return ids;
    }

    private static void ValiderCodes(DescripteurDocument d, List<string> erreurs)
    {
        const int maxCodes = 400;
        var codes = d.CodesDeLigne.Select(c => Normalisation.Mot(c ?? string.Empty)).ToList();
        var dont = d.CodesDont.Select(c => Normalisation.Mot(c ?? string.Empty)).ToList();
        if (codes.Count > maxCodes || dont.Count > maxCodes)
        {
            erreurs.Add($"Au plus {maxCodes.ToString(CultureInfo.InvariantCulture)} codes de ligne et autant de codes « dont ».");
        }

        if (codes.Concat(dont).Any(c => c.Length == 0 || c.Length > 12 || c.Any(char.IsWhiteSpace)))
        {
            erreurs.Add("Un code de ligne ou « dont » est vide, trop long ou contient une espace.");
        }

        if (codes.Distinct(StringComparer.Ordinal).Count() != codes.Count || dont.Distinct(StringComparer.Ordinal).Count() != dont.Count)
        {
            erreurs.Add("Un code de ligne ou « dont » est répété.");
        }

        var codesPostes = d.Postes.Where(p => p.Regle.Type == TypeRegle.CodeDeLigne && p.Regle.Parametre is not null).Select(p => Normalisation.Mot(p.Regle.Parametre!));
        if (dont.Intersect(codes.Concat(codesPostes), StringComparer.Ordinal).Any())
        {
            erreurs.Add("Un code « dont » ne peut pas être le code d'une ligne.");
        }
    }

    private static void ValiderRattachement(PosteAttendu p, bool avecPages, HashSet<string> pages, Dictionary<string, SectionDePage> sections, List<string> erreurs)
    {
        if (avecPages ? p.Page is null || !pages.Contains(p.Page) : p.Page is not null)
        {
            erreurs.Add($"Poste {p.Id} : le poste se rattache à une page déclarée (et à aucune si le descripteur n'a pas de pages).");
        }

        if (p.Section is not null && (!sections.TryGetValue(p.Section, out var section) || section.Page != p.Page))
        {
            erreurs.Add($"Poste {p.Id} : la section est inconnue ou n'appartient pas à la page du poste.");
        }
    }

    private static void ValiderRegle(PosteAttendu p, Dictionary<string, TableauDePage> tableaux, Dictionary<string, GrilleDePage> grilles, List<string> erreurs)
    {
        var parametre = p.Regle.Parametre;
        if ((p.Regle.Grille is not null || p.Regle.Rangee is not null) && p.Regle.Type != TypeRegle.CelluleDeGrille)
        {
            erreurs.Add($"Poste {p.Id} : la grille et la rangée sont réservées à la règle « cellule de grille ».");
        }

        if (p.Regle.Tableau is not null && p.Regle.Type != TypeRegle.CelluleDeTableau)
        {
            erreurs.Add($"Poste {p.Id} : le tableau est réservé à la règle « cellule de tableau ».");
        }

        if (p.Regle.VideAdmis && p.Regle.Type != TypeRegle.MemeLigne)
        {
            erreurs.Add($"Poste {p.Id} : « vide admis » est réservé à la règle « même ligne ».");
        }

        if (p.Regle.Colonne is not null && (p.Regle.Type != TypeRegle.CodeDeLigne || Normalisation.Libelle(p.Regle.Colonne).Length == 0))
        {
            erreurs.Add($"Poste {p.Id} : la colonne de repli est un en-tête non vide, réservé à la règle « code de ligne ».");
        }

        if (p.Regle.VideVautZero && (p.Regle.Type != TypeRegle.CodeDeLigne || p.Regle.Colonne is null))
        {
            erreurs.Add($"Poste {p.Id} : « vide vaut zéro » est réservé à la règle « code de ligne » avec colonne de repli.");
        }

        if (p.Regle.CodeSuivant is not null
            && (p.Regle.Type != TypeRegle.CodeDeLigne || p.Regle.Colonne is null || Normalisation.Mot(p.Regle.CodeSuivant).Length == 0 || p.Regle.CodeSuivant.Any(char.IsWhiteSpace)
                || string.Equals(Normalisation.Mot(p.Regle.CodeSuivant), Normalisation.Mot(p.Regle.Parametre ?? string.Empty), StringComparison.Ordinal)))
        {
            erreurs.Add($"Poste {p.Id} : le code de la case suivante est un code d'un seul mot, distinct du code du poste, réservé à la règle « code de ligne » avec colonne de repli.");
        }

        switch (p.Regle.Type)
        {
            case TypeRegle.MemeLigne:
                if (parametre is not null)
                {
                    erreurs.Add($"Poste {p.Id} : la règle « même ligne » n'a pas de paramètre.");
                }

                break;
            case TypeRegle.Colonne or TypeRegle.CodeDeLigne:
                if (parametre is null || Normalisation.Libelle(parametre).Length == 0)
                {
                    erreurs.Add($"Poste {p.Id} : la règle {p.Regle.Type} exige un paramètre (en-tête de colonne ou code de ligne).");
                }
                else if (p.Regle.Type == TypeRegle.CodeDeLigne && parametre.Any(char.IsWhiteSpace))
                {
                    // Le code est comparé à un seul mot de la ligne : un code à espace ne pourrait jamais être retrouvé.
                    erreurs.Add($"Poste {p.Id} : un code de ligne est un seul mot, sans espace.");
                }

                break;
            case TypeRegle.SousLeLibelle:
                if (parametre is not null)
                {
                    erreurs.Add($"Poste {p.Id} : la règle « sous le libellé » n'a pas de paramètre.");
                }

                break;
            case TypeRegle.CelluleDeTableau:
                ValiderCellule(p, tableaux, erreurs);
                break;
            case TypeRegle.CelluleDeGrille:
                ValiderCelluleDeGrille(p, grilles, erreurs);
                break;
            default:
                erreurs.Add($"Poste {p.Id} : règle d'association inconnue.");
                break;
        }
    }

    private static void ValiderCellule(PosteAttendu p, Dictionary<string, TableauDePage> tableaux, List<string> erreurs)
    {
        if (p.Regle.Colonne is not null || p.Regle.VideVautZero || p.Regle.CodeSuivant is not null)
        {
            erreurs.Add($"Poste {p.Id} : la règle « cellule de tableau » n'admet ni colonne de repli, ni « vide vaut zéro », ni code suivant.");
        }

        if (p.Regle.Tableau is null || !tableaux.TryGetValue(p.Regle.Tableau, out var tableau))
        {
            erreurs.Add($"Poste {p.Id} : la règle « cellule de tableau » désigne un tableau déclaré.");
            return;
        }

        if (p.Regle.Parametre is null || !tableau.Colonnes.Any(c => string.Equals(c.Id, p.Regle.Parametre, StringComparison.Ordinal)))
        {
            erreurs.Add($"Poste {p.Id} : la colonne désignée n'existe pas dans le tableau {tableau.Id}.");
        }

        if (!string.Equals(p.Page, tableau.Page, StringComparison.Ordinal) || !string.Equals(p.Section, tableau.Section, StringComparison.Ordinal))
        {
            erreurs.Add($"Poste {p.Id} : la page et la section du poste sont celles du tableau {tableau.Id}.");
        }
    }

    private static void ValiderCelluleDeGrille(PosteAttendu p, Dictionary<string, GrilleDePage> grilles, List<string> erreurs)
    {
        if (p.Regle.Colonne is not null || p.Regle.VideVautZero || p.Regle.CodeSuivant is not null || p.Regle.Tableau is not null || p.Regle.VideAdmis || p.Section is not null)
        {
            erreurs.Add($"Poste {p.Id} : la règle « cellule de grille » n'admet ni colonne de repli, ni « vide vaut zéro », ni code suivant, ni tableau, ni « vide admis », ni section.");
        }

        if (p.Regle.Grille is null || !grilles.TryGetValue(p.Regle.Grille, out var grille))
        {
            erreurs.Add($"Poste {p.Id} : la règle « cellule de grille » désigne une grille déclarée.");
            return;
        }

        if (p.Regle.Parametre is null || !grille.Colonnes.Any(c => string.Equals(c.Id, p.Regle.Parametre, StringComparison.Ordinal)))
        {
            erreurs.Add($"Poste {p.Id} : la colonne désignée n'existe pas dans la grille {grille.Id}.");
        }

        if (p.Regle.Rangee is not { } rangee || !Enum.IsDefined(rangee))
        {
            erreurs.Add($"Poste {p.Id} : la règle « cellule de grille » désigne une rangée connue.");
        }
        else if (rangee is RangeeDeGrille.Frais or RangeeDeGrille.MontantImpot && !string.Equals(p.Regle.Parametre, grille.ColonneTotal, StringComparison.Ordinal))
        {
            erreurs.Add($"Poste {p.Id} : les nombres isolés (frais, montant de l'impôt) se lisent dans la colonne du total.");
        }

        if (!string.Equals(p.Page, grille.Page, StringComparison.Ordinal))
        {
            erreurs.Add($"Poste {p.Id} : la page du poste est celle de la grille {grille.Id}.");
        }
    }

    private static void ValiderSynonymes(DescripteurDocument d, List<string> reperes, Dictionary<string, List<string>> reperesDePage, List<string> erreurs)
    {
        var proprietaire = new Dictionary<string, List<PosteAttendu>>(StringComparer.Ordinal);
        foreach (var p in d.Postes)
        {
            if (p.Regle.Type == TypeRegle.CelluleDeGrille)
            {
                if (p.Synonymes.Count != 0)
                {
                    erreurs.Add($"Poste {p.Id} : une cellule de grille se lit par sa position et n'a aucun synonyme.");
                }
            }
            else if (p.Synonymes.Count is 0 or > MaxSynonymesParPoste)
            {
                erreurs.Add($"Poste {p.Id} : le nombre de synonymes doit être de 1 à {MaxSynonymesParPoste.ToString(CultureInfo.InvariantCulture)}.");
            }

            foreach (var s in p.Synonymes)
            {
                var normalise = Normalisation.Libelle(s.Libelle ?? string.Empty);
                if (normalise.Length == 0 || normalise.Length > MaxLongueurLibelle)
                {
                    erreurs.Add($"Poste {p.Id} : synonyme vide ou trop long.");
                    continue;
                }

                ValiderOrigine(p, s, erreurs);
                // Un repère du document n'est jamais un synonyme ; un repère de page peut l'être pour un poste de cette même page (J38 : « Montant de votre impôt » identifie la page et libelle le poste).
                if (reperes.Contains(normalise, StringComparer.Ordinal)
                    || reperesDePage.Any(kv => !string.Equals(kv.Key, p.Page, StringComparison.Ordinal) && kv.Value.Contains(normalise, StringComparer.Ordinal)))
                {
                    erreurs.Add($"Le repère d'identité « {normalise} » ne peut pas être un synonyme (poste {p.Id}).");
                }

                if (!proprietaire.TryGetValue(normalise, out var deja))
                {
                    deja = [];
                    proprietaire[normalise] = deja;
                }

                // Un libellé peut servir à deux postes de portées disjointes (autre page, ou autre section d'une même page : « Terrains » des cadres I et II) ; une portée sans section recouvre toutes celles de sa page.
                var autre = deja.FirstOrDefault(a => a.Id == p.Id) ?? deja.FirstOrDefault(a => a.Page == p.Page && (a.Section == p.Section || a.Section is null || p.Section is null) && !DeuxColonnesDUneLigne(a, p));
                if (autre is not null)
                {
                    erreurs.Add(autre.Id == p.Id
                        ? $"Le synonyme « {normalise} » est répété dans le poste {p.Id}."
                        : $"Le synonyme « {normalise} » est partagé par les postes {autre.Id} et {p.Id}.");
                }
                else
                {
                    deja.Add(p);
                }
            }
        }
    }

    /// <summary>
    /// Deux postes peuvent porter le libellé d'une même ligne s'ils en lisent deux colonnes : tous deux en « code de ligne » avec colonne de repli, sur des codes de ligne distincts (une ligne d'un tableau à quatre colonnes
    /// donne quatre postes) ; la ligne est trouvée par le libellé, le montant par le code.
    /// </summary>
    private static bool DeuxColonnesDUneLigne(PosteAttendu a, PosteAttendu b) =>
        (a.Regle is { Type: TypeRegle.CodeDeLigne, Colonne: not null, Parametre: { } ca }
            && b.Regle is { Type: TypeRegle.CodeDeLigne, Colonne: not null, Parametre: { } cb }
            && !string.Equals(Normalisation.Mot(ca), Normalisation.Mot(cb), StringComparison.Ordinal))
        || (a.Regle is { Type: TypeRegle.CelluleDeTableau, Tableau: { } ta, Parametre: { } colA }
            && b.Regle is { Type: TypeRegle.CelluleDeTableau, Tableau: { } tb, Parametre: { } colB }
            && string.Equals(ta, tb, StringComparison.Ordinal)
            && !string.Equals(colA, colB, StringComparison.Ordinal));

    private static void ValiderOrigine(PosteAttendu p, Synonyme s, List<string> erreurs)
    {
        if (!Enum.IsDefined(s.Origine))
        {
            erreurs.Add($"Poste {p.Id} : origine de synonyme inconnue.");
        }

        if (!DateOnly.TryParseExact(s.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            erreurs.Add($"Poste {p.Id} : la date d'un synonyme doit être au format AAAA-MM-JJ.");
        }

        if (s.Origine == OrigineSynonyme.Officiel && string.IsNullOrWhiteSpace(s.Reference))
        {
            erreurs.Add($"Poste {p.Id} : un synonyme d'origine officielle exige sa référence (formulaire et code).");
        }

        if (s.Origine == OrigineSynonyme.ReleveSurAvisReel && string.IsNullOrWhiteSpace(s.Reference))
        {
            erreurs.Add($"Poste {p.Id} : un libellé relevé sur un document réel exige sa référence (provenance du relevé).");
        }
    }

    private static void ValiderControles(DescripteurDocument d, HashSet<string> ids, List<string> erreurs)
    {
        if (d.Controles.Count > MaxControles)
        {
            erreurs.Add($"Au plus {MaxControles.ToString(CultureInfo.InvariantCulture)} contrôles de cohérence.");
        }

        var vus = new HashSet<string>(StringComparer.Ordinal);
        foreach (var c in d.Controles)
        {
            if (!IdValide(c.Id) || !vus.Add(c.Id))
            {
                erreurs.Add("Identifiant de contrôle absent, invalide ou en double.");
            }

            if (!ids.Contains(c.Total))
            {
                erreurs.Add($"Contrôle {c.Id} : le total désigne un poste inconnu.");
            }

            var tous = c.Termes.Concat(c.TermesSoustraits).ToList();
            var minimum = c.Informatif ? 1 : 2;
            if (tous.Count < minimum || tous.Count > MaxTermes)
            {
                erreurs.Add($"Contrôle {c.Id} : une somme compte de {minimum.ToString(CultureInfo.InvariantCulture)} à {MaxTermes.ToString(CultureInfo.InvariantCulture)} postes (un seul terme : égalité, contrôle informatif seulement).");
            }

            if (tous.Any(t => !ids.Contains(t)))
            {
                erreurs.Add($"Contrôle {c.Id} : un terme désigne un poste inconnu.");
            }

            if (tous.Contains(c.Total, StringComparer.Ordinal))
            {
                erreurs.Add($"Contrôle {c.Id} : le total ne peut pas être un de ses termes.");
            }

            if (tous.Distinct(StringComparer.Ordinal).Count() != tous.Count)
            {
                erreurs.Add($"Contrôle {c.Id} : un poste est répété dans la somme.");
            }
        }
    }
}
