using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>
/// Durée proposée par « Je n'ai pas la durée » (J23d, D46) : exacte, entière la plus proche, ou refus motivé. Calcul d'aide à la saisie, en <c>decimal</c> ; aucune règle fiscale (Core n'est pas concerné).
/// </summary>
public sealed record PropositionDuree(decimal? DureeExacte, int? DureeEntiere, bool NonEntiere, string? Refus, decimal? Dotation);

/// <summary>Calcul de la durée déduite : valeur d'origine ÷ dotation d'une année pleine, la dotation venant soit d'une saisie directe (a), soit de la différence de deux cumuls successifs (b).</summary>
public static class CalculDureeDeduite
{
    /// <summary>Bornes du champ « Durée » (entier de 1 à 9999), respectées par toute proposition.</summary>
    public const int DureeMinimale = 1;

    public const int DureeMaximale = 9999;

    /// <summary>Propose une durée ; <paramref name="dotation"/> (méthode a) et les deux cumuls (méthode b) s'excluent. Les montants sont déjà analysés (null : absent ou invalide, géré par l'appelant).</summary>
    public static PropositionDuree Proposer(decimal? valeur, decimal? dotation, decimal? cumulPremier, decimal? cumulSecond)
    {
        if (valeur is null or <= 0m)
        {
            return Refus("la valeur d'origine de l'immobilisation est absente ou nulle : saisissez-la d'abord.");
        }

        decimal annuelle;
        if (dotation is { } d)
        {
            if (cumulPremier is not null || cumulSecond is not null)
            {
                return Refus("une seule méthode à la fois : videz la dotation ou les deux cumuls.");
            }

            if (d <= 0m)
            {
                return Refus("la dotation d'une année pleine doit être positive.");
            }

            annuelle = d;
        }
        else if (cumulPremier is { } premier && cumulSecond is { } second)
        {
            if (second < premier)
            {
                return Refus("les cumuls doivent être croissants : le cumul de l'année suivante est inférieur au premier.");
            }

            if (second == premier)
            {
                return Refus("les deux cumuls sont égaux : la dotation de l'année suivante serait nulle.");
            }

            annuelle = second - premier;
        }
        else
        {
            return Refus("les deux cumuls sont nécessaires (première année, année suivante), ou la dotation d'une année pleine.");
        }

        // Valeur exacte à deux décimales (arrondi au plus proche, demi éloigné de zéro) ; « entier » se décide sur cette valeur affichée.
        var exacte = Math.Round(valeur.Value / annuelle, 2, MidpointRounding.AwayFromZero);
        var entiere = Math.Round(exacte, 0, MidpointRounding.AwayFromZero);
        if (entiere < DureeMinimale || entiere > DureeMaximale)
        {
            return Refus(string.Create(CultureInfo.InvariantCulture, $"la durée obtenue ({Nombre(exacte)}) est hors des bornes admises par le champ Durée (entier entre {DureeMinimale} et {DureeMaximale})."));
        }

        return new PropositionDuree(exacte, (int)entiere, exacte != entiere, null, annuelle);
    }

    private static PropositionDuree Refus(string motif) => new(null, null, false, motif, null);

    /// <summary>Nombre à deux décimales, virgule décimale, sans les décimales nulles (« 50 », « 42,02 ») ; culture fr construite explicitement.</summary>
    public static string Nombre(decimal valeur)
    {
        var francais = new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = " " };
        return valeur == decimal.Truncate(valeur) ? valeur.ToString("0", francais) : valeur.ToString("0.00", francais);
    }
}

/// <summary>
/// Zone « Je n'ai pas la durée » d'une immobilisation amortissable (J23d, D46) : deux méthodes (dotation d'une année pleine ; cumuls de deux années pleines successives), la durée proposée et les messages.
/// Réglage d'affichage et aide à la saisie : aucun champ n'est enregistré, rien ne signale de modification ; la durée n'est remplie que par <see cref="Utiliser"/>.
/// </summary>
public sealed class DeductionDuree : INotifyPropertyChanged
{
    /// <summary>Titre de la zone.</summary>
    public const string TexteTitre = "Je n'ai pas la durée";

    /// <summary>Libellé du bouton de la zone (parcours par questions, J32).</summary>
    public const string TexteUtiliser = "Utiliser cette durée";

    /// <summary>Consignes toujours affichées dans la zone.</summary>
    public const string TexteConsignes =
        "La première année de l'immobilisation est presque toujours partielle (prorata de la date de mise en service) : son cumul ne donne pas la dotation annuelle. " +
        "Dotation d'une année pleine : elle vaut quand une seule immobilisation est amortie sur la ligne des dotations aux amortissements du compte de résultat d'une année entière de location. " +
        "Deux cumuls : la seconde année doit être une année pleine et non la dernière du plan d'amortissement ; les deux cumuls doivent être ceux des amortissements pratiqués " +
        "(dotations différées de l'article 39 C comprises), comme la ligne d'amortissement du bilan. Une seule méthode à la fois ; rien n'est enregistré.";

    private readonly ImmobilisationSaisie _immobilisation;
    private bool _ouverte;
    private PropositionDuree _proposition;

    internal DeductionDuree(ImmobilisationSaisie immobilisation)
    {
        _immobilisation = immobilisation;
        // Champs hors de la liste des champs de l'immobilisation : jamais validés pour le calcul, jamais enregistrés, aucun signal de modification.
        Dotation = new ChampLmnp("Dotation d'une année pleine", TypeChampLmnp.Montant, AideChampsLmnp.DureeDotationAnneePleine);
        CumulPremiereAnnee = new ChampLmnp("Cumul des amortissements à la fin de la première année pleine", TypeChampLmnp.Montant, AideChampsLmnp.DureeCumulPremiereAnnee);
        CumulAnneeSuivante = new ChampLmnp("Cumul des amortissements à la fin de l'année pleine suivante", TypeChampLmnp.Montant, AideChampsLmnp.DureeCumulAnneeSuivante);
        _proposition = Recalculer();
        foreach (var champ in new[] { Dotation, CumulPremiereAnnee, CumulAnneeSuivante, immobilisation.Valeur })
        {
            champ.Valide += Actualiser;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Titre => TexteTitre;

    public string Consignes => TexteConsignes;

    /// <summary>Libellé du champ de contrôle du cumul du comptable (renseigné par le bien) : cité dans le message d'une durée non entière.</summary>
    internal string LibelleCumulComptable { get; set; } = "Cumul des amortissements du comptable";

    /// <summary>Zone dépliée (affichage seulement, jamais enregistré).</summary>
    public bool Ouverte
    {
        get => _ouverte;
        set
        {
            if (_ouverte != value)
            {
                _ouverte = value;
                Notifier(nameof(Ouverte));
            }
        }
    }

    /// <summary>Faux pour un terrain (jamais amorti) : la zone est absente et inactive.</summary>
    public bool Applicable => _immobilisation.DureeApplicable;

    public ChampLmnp Dotation { get; }

    public ChampLmnp CumulPremiereAnnee { get; }

    public ChampLmnp CumulAnneeSuivante { get; }

    /// <summary>Durée entière proposée ; null si rien n'est proposé (saisie incomplète ou refus).</summary>
    public int? DureeProposee => Applicable ? _proposition.DureeEntiere : null;

    /// <summary>Vrai si la durée exacte n'est pas entière (composants probables).</summary>
    public bool NonEntiere => DureeProposee is not null && _proposition.NonEntiere;

    /// <summary>Le bouton « Utiliser cette durée » est actif seulement si une durée est proposée.</summary>
    public bool PeutUtiliser => DureeProposee is not null;

    /// <summary>Message de la zone : invitation, refus (« Refusé : … ») ou durée proposée.</summary>
    public string Message => Applicable ? Composer() : string.Empty;

    /// <summary>Remplit le champ Durée avec l'entier proposé (seul moyen de le faire) ; sans effet s'il n'y a rien à utiliser.</summary>
    public void Utiliser()
    {
        if (DureeProposee is { } duree)
        {
            _immobilisation.DureeAnnees.Texte = duree.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Recalcule après un changement de nature de l'immobilisation (terrain ou non).</summary>
    internal void ActualiserApplicable()
    {
        Notifier(nameof(Applicable));
        Actualiser();
    }

    private void Actualiser()
    {
        _proposition = Recalculer();
        Notifier(nameof(DureeProposee));
        Notifier(nameof(NonEntiere));
        Notifier(nameof(PeutUtiliser));
        Notifier(nameof(Message));
    }

    private PropositionDuree Recalculer()
    {
        if (new[] { Dotation, CumulPremiereAnnee, CumulAnneeSuivante, _immobilisation.Valeur }.Any(c => c.HasErreur && !c.EstVide))
        {
            return new PropositionDuree(null, null, false, "un montant est invalide (voir le message sous le champ concerné).", null);
        }

        return CalculDureeDeduite.Proposer(_immobilisation.Valeur.Montant, Dotation.Montant, CumulPremiereAnnee.Montant, CumulAnneeSuivante.Montant);
    }

    private string Composer()
    {
        if (_proposition.Refus is { } refus)
        {
            var vide = Dotation.EstVide && CumulPremiereAnnee.EstVide && CumulAnneeSuivante.EstVide;
            return vide
                ? "Saisissez la dotation d'une année pleine, ou les deux cumuls, pour obtenir une durée."
                : "Refusé : " + refus;
        }

        var texte = "Durée proposée : " + CalculDureeDeduite.Nombre(_proposition.DureeEntiere!.Value) + " ans (valeur d'origine " + Formats.Euros(_immobilisation.Valeur.Montant!.Value)
            + " ÷ dotation d'une année pleine " + Formats.Euros(_proposition.Dotation!.Value) + "). ";
        if (!_proposition.NonEntiere)
        {
            return texte + "Cliquez sur « Utiliser cette durée » pour la reporter dans le champ Durée.";
        }

        return "Durée exacte : " + CalculDureeDeduite.Nombre(_proposition.DureeExacte!.Value) + " ans, non entière. " + texte +
            "Le comptable a probablement découpé la ligne en plusieurs composants (gros œuvre, toiture, agencements…) : une seule durée ne reproduira pas exactement ses chiffres. " +
            "L'écart se lit dans le contrôle du cumul (champ « " + LibelleCumulComptable + " »). " +
            "Pour le supprimer, demandez au comptable le tableau des immobilisations et des amortissements (plan d'amortissement).";
    }

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
