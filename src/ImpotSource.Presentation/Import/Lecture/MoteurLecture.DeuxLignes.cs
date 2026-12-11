using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Lecture;

internal static partial class MoteurLecture
{
    /// <summary>
    /// Libellé coupé sur deux lignes (J37b, étape 2, D56) : pour un poste à code de ligne dont aucun synonyme n'a été trouvé sur une seule ligne, un synonyme dont les premiers mots terminent une ligne et dont les
    /// mots suivants commencent la ligne immédiatement dessous (même page, écart d'au plus <see cref="HauteurMaxMontantEgare"/> points, deux lignes dans la portée du poste) est une occurrence, à condition que le
    /// <b>code de ligne du poste figure sur l'une de ces deux lignes seulement</b> (sans code, ou sur les deux, rien n'est deviné). L'occurrence est portée par la ligne qui porte le code : le montant se lit comme sur
    /// une ligne simple. Le début du libellé termine la ligne haute (ce qui le suit est un montant, un code ou une parenthèse, jamais un autre mot) ; le code n'est pas un jeton qui termine un montant ou suit un autre code ; deux postes qui revendiquent les mêmes deux lignes sont tous deux écartés. Un poste déjà trouvé sur une seule ligne n'est jamais concerné : la lecture des libellés d'une ligne reste celle de J37.
    /// </summary>
    private static IEnumerable<Occurrence> OccurrencesSurDeuxLignes(DescripteurDocument descripteur, List<LigneLue> lignes, Contexte contexte, Dictionary<string, List<Occurrence>> dejaTrouvees)
    {
        var revendications = new List<(int Paire, Occurrence Occurrence)>();
        foreach (var poste in descripteur.Postes.Where(p => p.Regle is { Type: TypeRegle.CodeDeLigne, Parametre: not null } && !dejaTrouvees.ContainsKey(p.Id)))
        {
            var code = Normalisation.Mot(poste.Regle.Parametre!);
            var portee = contexte.Portees[poste.Id];
            foreach (var synonyme in poste.Synonymes)
            {
                var cible = Cible(synonyme.Libelle);
                for (var k = 1; k < cible.Length; k++)
                {
                    var debut = cible[..k];
                    var suite = cible[k..];
                    for (var n = 0; n + 1 < lignes.Count; n++)
                    {
                        var haute = lignes[n];
                        var basse = lignes[n + 1];
                        if (haute.Page != basse.Page || haute.Y - basse.Y > HauteurMaxMontantEgare || !portee.Contient(haute) || !portee.Contient(basse) || !Correspond(basse.Jetons, 0, suite))
                        {
                            continue;
                        }

                        var position = PositionDuDebut(haute, debut, contexte);
                        if (position < 0)
                        {
                            continue;
                        }

                        var codeHaut = PorteLeCode(haute, code, contexte);
                        var codeBas = PorteLeCode(basse, code, contexte);
                        if (codeHaut == codeBas)
                        {
                            continue;
                        }

                        revendications.Add((n, codeHaut ? new Occurrence(poste, synonyme, haute, position, k) : new Occurrence(poste, synonyme, basse, 0, suite.Length)));
                    }
                }
            }
        }

        // Deux postes qui revendiquent les mêmes deux lignes : aucun n'est choisi.
        return revendications.GroupBy(r => r.Paire).Where(g => g.Select(r => r.Occurrence.Poste.Id).Distinct(StringComparer.Ordinal).Count() == 1).SelectMany(g => g.Select(r => r.Occurrence)).ToList();
    }

    /// <summary>
    /// Le code de ligne du poste est un jeton de la ligne qui n'est ni précédé du code d'une autre ligne ni la suite d'un nombre qui n'est pas un code « dont » (« 1 244 » : « 244 » termine un montant, ce n'est pas le code).
    /// Limite : un montant seul égal au code, sur une ligne qui ne porte aucun autre jeton avant lui, ne se distingue pas d'une case vide.
    /// </summary>
    private static bool PorteLeCode(LigneLue ligne, string code, Contexte contexte)
    {
        for (var i = 0; i < ligne.Jetons.Count; i++)
        {
            if (!string.Equals(Normalisation.SansPonctuationFinale(ligne.Jetons[i].Norm), code, StringComparison.Ordinal))
            {
                continue;
            }

            var apresUnCode = ligne.Jetons.Take(i).Any(j => EstUnCode(j.Norm, contexte, avecDont: false));
            var finDeMontant = i > 0 && LectureMontant.TryLire(ligne.Jetons[i - 1].Norm, out _) && !EstUnCode(ligne.Jetons[i - 1].Norm, contexte, avecDont: true);
            return !apresUnCode && !finDeMontant;
        }

        return false;
    }

    /// <summary>
    /// Position du début du libellé dans la ligne haute, à condition qu'il la termine : ce qui le suit est un montant, un code ou une parenthèse (« (dont …) »), jamais un autre mot. -1 si absent.
    /// </summary>
    private static int PositionDuDebut(LigneLue ligne, string[] debut, Contexte contexte)
    {
        for (var i = 0; i + debut.Length <= ligne.Jetons.Count; i++)
        {
            var egal = true;
            for (var t = 0; t < debut.Length && egal; t++)
            {
                egal = string.Equals(ligne.Jetons[i + t].Norm, debut[t], StringComparison.Ordinal);
            }

            if (!egal)
            {
                continue;
            }

            var apres = i + debut.Length;
            if (apres >= ligne.Jetons.Count)
            {
                return i;
            }

            var norm = ligne.Jetons[apres].Norm;
            if (norm.StartsWith('(') || LectureMontant.TryLire(norm, out _) || EstUnCode(norm, contexte, avecDont: true))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Code de ligne collé au montant (« 244700 », « 2441 234 ») : le code n'est pas un jeton de la ligne, mais un jeton de chiffres commence par lui et en compte davantage. Deux lectures sont possibles (un montant
    /// entier sans code, ou le code suivi du reste) : le poste est ambigu, les deux valeurs sont montrées en candidats, aucune n'est retenue.
    /// </summary>
    private static Association? CodeColleAuMontant(Occurrence o, IReadOnlyList<Jeton> jetons)
    {
        var code = Normalisation.Mot(o.Poste.Regle.Parametre ?? string.Empty);
        for (var i = o.Debut + o.Longueur; i < jetons.Count; i++)
        {
            var norm = jetons[i].Norm;
            if (norm.Length <= code.Length || !norm.StartsWith(code, StringComparison.Ordinal) || !norm.All(char.IsAsciiDigit))
            {
                continue;
            }

            var reste = jetons.ToList();
            reste[i] = new Jeton(norm[code.Length..], jetons[i].Mot);
            var candidats = new[] { ProchainMontant(jetons, i), ProchainMontant(reste, i) }.Where(m => m is { Lisible: true }).Select(m => m!.Valeur).Distinct().Take(PlafondCandidats).ToList();
            return Association.Ambigue(candidats, "ambigu : le code de ligne semble collé au montant");
        }

        return null;
    }
}
