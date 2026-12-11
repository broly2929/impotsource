using System;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>
/// Conditions du rattachement d'un enfant majeur (CGI art. 6-3 et 196 ; BOFiP BOI-IR-LIQ-10-10-20-20160229 § 100 ; brochure IR 2026, « Situation du foyer »
/// p. 82-83). Un rattachement dont les conditions ne sont pas remplies est refusé avec un motif (<see cref="ArgumentException"/>), jamais calculé en silence.
/// Les âges se lisent à l'année près au 1er janvier de l'année des revenus : un enfant né en A−21 ou après (en A−25 s'il poursuit ses études) est rattachable
/// jusqu'à sa naissance en A−19 ; né en A−18 ou après, il est mineur au 1er janvier et se déclare en case F. Fonction pure.
/// </summary>
public static class ControleRattachement
{
    private const string Reference = "CGI art. 6-3 ; brochure pratique IR 2026, « Situation du foyer » p. 82";

    /// <exception cref="ArgumentException">Condition de rattachement non remplie (motif dans le message).</exception>
    public static void Controler(Foyer foyer, ParametresRattachement parametres)
    {
        ArgumentNullException.ThrowIfNull(foyer);
        ArgumentNullException.ThrowIfNull(parametres);
        for (var i = 0; i < foyer.EnfantsRattaches.Count; i++)
        {
            Controler(foyer.EnfantsRattaches[i], i + 1, parametres);
        }
    }

    private static void Controler(EnfantRattache e, int numero, ParametresRattachement p)
    {
        var a = p.AnneeRevenus;
        var majorite = (int)p.AgeMajorite.Valeur;
        var qui = Texte($"Enfant rattaché {numero}");
        if (e.AnneeNaissance >= a - majorite)
        {
            throw new ArgumentException(
                Texte($"{qui} : né en {e.AnneeNaissance}, mineur au 1er janvier {a} (né en {a - majorite} ou après) : il se déclare comme enfant à charge en case F, non en case J ou N ; {Reference}."),
                nameof(e));
        }

        if (e.PetitsEnfantsResidenceAlternee > 0)
        {
            throw new ArgumentException(
                Texte($"{qui} : enfant de l'enfant rattaché en résidence alternée non pris en charge (hors périmètre : demi-abattement de 196 B non établi)."), nameof(e));
        }

        if (!e.EstN)
        {
            if (e.Infirme)
            {
                throw new ArgumentException(
                    Texte($"{qui} : enfant célibataire infirme, à charge au titre de l'art. 196 (case F ou G), non rattachable en case J ; CGI art. 196 ; brochure pratique IR 2026, « Situation du foyer » p. 82."),
                    nameof(e));
            }

            if (!AgeConforme(e.AnneeNaissance, e.PoursuitEtudes, p))
            {
                throw new ArgumentException(MotifAge(qui, e.AnneeNaissance, p), nameof(e));
            }

            return;
        }

        var enfantOk = e.Infirme || AgeConforme(e.AnneeNaissance, e.PoursuitEtudes, p);
        var conjointOk = e.Conjoint is { } c && (c.Infirme || AgeConforme(c.AnneeNaissance, c.PoursuitEtudes, p));
        if (!enfantOk && !conjointOk)
        {
            var conjoint = e.Conjoint is { } c2 ? Texte($", ni son conjoint né en {c2.AnneeNaissance}") : string.Empty;
            throw new ArgumentException(MotifAge(qui, e.AnneeNaissance, p, conjoint + " : aucun des deux ne remplit la condition, il suffit qu'un seul la remplisse"), nameof(e));
        }
    }

    /// <summary>Né en A−21 ou après (en A−25 ou après s'il poursuit ses études) ; la majorité est contrôlée à part.</summary>
    private static bool AgeConforme(int naissance, bool etudes, ParametresRattachement p)
        => naissance >= p.AnneeRevenus - (int)(etudes ? p.AgeLimiteRattachementEtudes.Valeur : p.AgeLimiteRattachement.Valeur);

    private static string MotifAge(string qui, int naissance, ParametresRattachement p, string complement = "")
        => Texte($"{qui} : né en {naissance}, au-delà de {(int)p.AgeLimiteRattachement.Valeur} ans au 1er janvier {p.AnneeRevenus} ({(int)p.AgeLimiteRattachementEtudes.Valeur} ans s'il poursuit ses études){complement} ; {Reference}.");

    private static string Texte(FormattableString texte) => texte.ToString(CultureInfo.InvariantCulture);
}
