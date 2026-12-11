using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>
/// Durée proposée par « Je n'ai pas la durée » (J23d, D46) : exacte, entière la plus proche, ou refus motivé. Calcul d'aide à la saisie, en <c>decimal</c> ; aucune règle fiscale (Core n'est pas concerné).
/// </summary>
public sealed record PropositionDuree(decimal? DureeExacte, int? DureeEntiere, bool NonEntiere, string? Refus, decimal? Dotation);

/// <summary>
/// Contexte d'un import de document (J55, étape 2 ; D74 partie 2) posé sur la zone d'une construction quand sa valeur brute est écrite : les rubriques lues (pour la phrase de proposition), l'exercice, les réserves
/// et, si la dotation n'a pas été proposée, la phrase du cas. Jamais enregistré ; aucune règle fiscale (la proposition reste le calcul de D46).
/// </summary>
/// <param name="Rubriques">Origine des deux montants dans la phrase (« valeur brute des constructions divisée par la dotation de l'exercice (lignes 430 et 522 de la liasse) »).</param>
/// <param name="Exercice">Année de l'exercice (début au 1er janvier), pour la contradiction avec la date de mise en service saisie.</param>
/// <param name="AmortissementsAuDebut">Vrai pour une liasse dont la ligne 520 est lue positive (mise en service nécessairement antérieure au début de l'exercice).</param>
/// <param name="Reserves">Réserves écrites à la suite de la proposition (composants, durée de l'exercice, terrain, réévaluation).</param>
/// <param name="Refus">Phrase du cas quand rien n'est proposé ; null quand la dotation peut être proposée.</param>
internal sealed record ImportDuree(string Rubriques, int Exercice, bool AmortissementsAuDebut, IReadOnlyList<string> Reserves, string? Refus);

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

    /// <summary>Invitation affichée sous le champ Durée quand rien n'est saisi ni importé (J55).</summary>
    public const string TexteInvitation =
        "Votre comptable ne donne pas la durée ? Dépliez « Je n'ai pas la durée » ci-dessous : une dotation d'une année pleine ou deux cumuls suffisent pour la proposer.";

    private readonly ImmobilisationSaisie _immobilisation;
    private bool _ouverte;
    private PropositionDuree _proposition;
    private ImportDuree? _import;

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

        // J55 : la marque « importé, à vérifier » se pose après l'écriture du texte ; la date et la durée changent la visibilité et la contradiction.
        foreach (var champ in new[] { Dotation, immobilisation.Valeur })
        {
            champ.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ChampLmnp.AVerifier))
                {
                    Actualiser();
                }
            };
        }

        immobilisation.MiseEnService.Valide += Actualiser;
        immobilisation.DureeAnnees.Valide += Actualiser;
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
                Notifier(nameof(AfficherHorsZone));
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

    /// <summary>Infobulle du bouton « Utiliser cette durée », jamais vide : l'action quand il est actif, le message de la zone (la raison) quand il est gris.</summary>
    public string InfobulleUtiliser => PeutUtiliser || Message.Length == 0 ? TextesBlocageLmnp.DureeAction : Message;

    /// <summary>Raison du bouton gris (le message de la zone) ; vide quand il est actif ou que la zone est sans objet (terrain).</summary>
    public string MessageBlocageUtiliser => PeutUtiliser ? string.Empty : Message;

    /// <summary>Message de la zone : invitation, refus (« Refusé : … ») ou durée proposée.</summary>
    public string Message => Applicable ? Composer() : string.Empty;

    /// <summary>
    /// Vrai si le message et le bouton « Utiliser cette durée » sont affichés hors du repli, sous le champ Durée (J55, D74 partie 2) : zone applicable, et durée encore vide, durée proposée ou repli ouvert (les refus de la saisie des montants restent lisibles).
    /// Constat de la recette 0.51.0 : la zone repliée n'était pas vue.
    /// </summary>
    public bool AfficherHorsZone => Applicable && (_immobilisation.DureeAnnees.EstVide || PeutUtiliser || Ouverte);

    /// <summary>Vrai si la proposition vient d'un import (valeur brute et dotation importées, ni l'une ni l'autre modifiée depuis).</summary>
    private bool ImportActif => _import is not null && Dotation.AVerifier && _immobilisation.Valeur.AVerifier;

    /// <summary>Marque « importé, à vérifier » de la proposition (J55) : levée dès que la valeur ou la dotation importée est modifiée.</summary>
    public bool AVerifier => Applicable && ImportActif;

    public string LibelleAVerifier => AVerifier ? Dotation.LibelleAVerifier : string.Empty;

    /// <summary>Pose le contexte d'un import (appelé par l'écriture de la valeur brute de la construction) ; null l'efface.</summary>
    internal void DefinirImport(ImportDuree? import)
    {
        _import = import;
        Actualiser();
    }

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
        Notifier(nameof(InfobulleUtiliser));
        Notifier(nameof(MessageBlocageUtiliser));
        Notifier(nameof(AfficherHorsZone));
        Notifier(nameof(AVerifier));
        Notifier(nameof(LibelleAVerifier));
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
            if (!vide)
            {
                return "Refusé : " + refus;
            }

            return _import?.Refus ?? TexteInvitation;
        }

        if (ImportActif && _import is { } import)
        {
            return ComposerImport(import);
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

    /// <summary>Proposition venue d'un import : phrase sans montant (sauf la durée), réserves, contradiction avec la date saisie (J55, D74 partie 2).</summary>
    private string ComposerImport(ImportDuree import)
    {
        var debut = new DateOnly(import.Exercice, 1, 1);
        var duree = CalculDureeDeduite.Nombre(_proposition.DureeEntiere!.Value);
        var texte = _proposition.NonEntiere
            ? "Durée exacte : " + CalculDureeDeduite.Nombre(_proposition.DureeExacte!.Value) + " ans, non entière. Durée proposée : " + duree + " ans, " + import.Rubriques + ". À confirmer auprès de votre comptable. " +
                "Le comptable a probablement découpé la ligne en plusieurs composants (gros œuvre, toiture, agencements…) : une seule durée ne reproduira pas exactement ses chiffres. " +
                "L'écart se lit dans le contrôle du cumul (champ « " + LibelleCumulComptable + " »)."
            : "Durée proposée : " + duree + " ans, " + import.Rubriques + ". À confirmer auprès de votre comptable.";
        foreach (var reserve in import.Reserves)
        {
            texte += " " + reserve;
        }

        if (_immobilisation.MiseEnService.Date is { } date && date > debut)
        {
            var dateTexte = date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            var debutTexte = debut.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            texte += import.AmortissementsAuDebut
                ? " Contradiction : la date de mise en service saisie (" + dateTexte + ") est postérieure au " + debutTexte + " alors que des amortissements existaient au début de l'exercice ; la durée proposée suppose une mise en service antérieure. Rien n'est tranché : vérifiez la date avec votre comptable."
                : " Contradiction : la date de mise en service saisie (" + dateTexte + ") est postérieure au " + debutTexte + " : la dotation de l'exercice n'est pas celle d'une année pleine. Rien n'est tranché : vérifiez la date avec votre comptable.";
        }

        return texte;
    }

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
