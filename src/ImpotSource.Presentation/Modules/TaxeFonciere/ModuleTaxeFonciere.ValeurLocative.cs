using System;
using System.Globalization;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

public sealed partial class ModuleTaxeFonciere
{
    private bool _valeurLocativeOuverte;

    /// <summary>
    /// Zone « J'ai la valeur locative cadastrale » (J26, D48) : aide à la saisie facultative. Le champ n'est ni enregistré dans le fichier ni compté dans <see cref="EstVide"/>, ne signale aucune modification et n'entre dans aucun calcul :
    /// il sert seulement à proposer une base nette (<see cref="BaseProposee"/>) ; rien n'est rempli seul (<see cref="UtiliserBase"/>).
    /// </summary>
    public ChampTaxeFonciere ValeurLocative { get; private set; } = null!;

    /// <summary>Zone repliée par défaut (réglage d'affichage, jamais enregistré).</summary>
    public bool ValeurLocativeOuverte
    {
        get => _valeurLocativeOuverte;
        set
        {
            if (_valeurLocativeOuverte != value)
            {
                _valeurLocativeOuverte = value;
                Notifier(nameof(ValeurLocativeOuverte));
            }
        }
    }

    /// <summary>
    /// Base nette proposée : valeur locative réduite de l'abattement de l'art. 1388 (paramètre <c>tauxAbattementArt1388</c> du millésime, jamais 50 écrit en dur : valeur locative × (1 − taux)), arrondie à l'euro le plus proche,
    /// 0,50 compté pour 1 (CGI art. 1657, 1, al. 1 et 2 ; BOI-IF-TFB-30-20121210 § 1 ; V137 ; même arrondi que <c>Montants.Euro</c> de Core, interne à Core, donc répété ici explicitement) ; null si la valeur locative est vide ou invalide.
    /// </summary>
    public decimal? BaseProposeeValeur =>
        ValeurLocative.Valeur is { } valeur ? Math.Round(valeur * (1m - _parametres.TauxAbattementArt1388.Valeur), 0, MidpointRounding.AwayFromZero) : null;

    /// <summary>Base proposée formatée (« 1 750 € ») ; vide si aucune base n'est proposée.</summary>
    public string BaseProposee => BaseProposeeValeur is { } base1388 ? Formats.Euros(base1388) : string.Empty;

    /// <summary>Phrase d'explication de la base proposée, avec l'abattement lu dans les paramètres (« abattement de 50 % »).</summary>
    public string ExplicationBaseProposee =>
        "Base proposée : valeur locative cadastrale diminuée de l'abattement de " + Formats.Pourcentage(_parametres.TauxAbattementArt1388.Valeur * 100m) +
        " (CGI art. 1388), arrondie à l'euro (CGI art. 1657, 1 ; arrondi non sourcé par un exemple officiel : V137). Rien n'est rempli seul : « Utiliser cette base » la recopie dans « Revenu net cadastral ».";

    /// <summary>Vrai si une base est proposée (le bouton « Utiliser cette base » est alors actif).</summary>
    public bool PeutUtiliserBase => BaseProposeeValeur is not null;

    /// <summary>Raison du bouton « Utiliser cette base » gris (valeur locative vide, puis invalide) ; vide quand il est actif.</summary>
    public string MessageBlocageUtiliserBase =>
        PeutUtiliserBase ? string.Empty : ValeurLocative.EstVide ? TextesBlocageTaxeFonciere.BaseSansValeurLocative : TextesBlocageTaxeFonciere.BaseValeurLocativeInvalide;

    /// <summary>Infobulle du bouton « Utiliser cette base », jamais vide : l'action quand il est actif, la raison quand il est gris.</summary>
    public string InfobulleUtiliserBase => PeutUtiliserBase ? TextesBlocageTaxeFonciere.BaseAction : MessageBlocageUtiliserBase;

    /// <summary>Remplit SEULEMENT le champ « Revenu net cadastral » avec la base proposée (texte en euros entiers) ; sans effet si aucune base n'est proposée. Les bases des lignes ne sont jamais touchées.</summary>
    public void UtiliserBase()
    {
        if (BaseProposeeValeur is { } base1388)
        {
            RevenuNet.Texte = base1388.ToString("0", CultureInfo.InvariantCulture);
        }
    }

    private void InitialiserValeurLocative()
    {
        ValeurLocative = new ChampTaxeFonciere("valeur-locative", "Valeur locative cadastrale", TypeChampTaxeFonciere.Montant, AideChampsTaxeFonciere.ValeurLocative);
        ValeurLocative.Modifie += () =>
        {
            Notifier(nameof(BaseProposeeValeur));
            Notifier(nameof(BaseProposee));
            Notifier(nameof(PeutUtiliserBase));
            Notifier(nameof(MessageBlocageUtiliserBase));
            Notifier(nameof(InfobulleUtiliserBase));
        };
    }
}
