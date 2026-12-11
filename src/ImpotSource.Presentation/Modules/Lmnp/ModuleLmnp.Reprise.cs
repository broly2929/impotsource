using System;
using System.Globalization;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Lmnp;

public sealed partial class ModuleLmnp
{
    private Func<ReprisePourIr, ResultatRepriseIr>? _recepteurIr;
    private string _messageReprise = string.Empty;
    private bool _repriseReussie;

    /// <summary>Segment du message de reprise réussie qui mène au module Impôt sur le revenu (J50) ; ce texte existe déjà dans le message.</summary>
    internal const string LienModuleIr = "module Impôt sur le revenu";

    /// <summary>Vrai si le bouton « Reprendre dans le module IR » est actif : un récepteur est branché par la coquille et le calcul du module est à jour avec au moins un bien.</summary>
    public bool PeutReprendreDansIr => _recepteurIr is not null && _casesPourIr is not null;

    /// <summary>
    /// Raison pour laquelle le bouton de reprise est gris, avec ce qu'il faut faire (une phrase par condition : pas de récepteur, saisie incomplète, aucun logement, calcul refusé) ; vide quand le bouton est actif.
    /// Le texte affiché au clic (<see cref="ReprendreDansIr"/>) reste distinct : proposition de le fondre avec celui-ci notée dans docs/state.md.
    /// </summary>
    public string MessageBlocageReprise
    {
        get
        {
            if (PeutReprendreDansIr)
            {
                return string.Empty;
            }

            if (_recepteurIr is null)
            {
                return TextesBlocageLmnp.RepriseSansRecepteur;
            }

            return _etat switch
            {
                EtatCalcul.Incomplet => string.Format(CultureInfo.InvariantCulture, TextesBlocageLmnp.RepriseSaisieIncomplete, _erreurs.Count),
                EtatCalcul.Refuse => string.Format(CultureInfo.InvariantCulture, TextesBlocageLmnp.RepriseCalculRefuse, _messageRefus),
                _ => TextesBlocageLmnp.RepriseSansLogement,
            };
        }
    }

    /// <summary>Infobulle du bouton de reprise, jamais vide : l'action quand il est actif, la raison quand il est gris.</summary>
    public string InfobulleReprendreDansIr => PeutReprendreDansIr ? TextesBlocageLmnp.RepriseAction : MessageBlocageReprise;

    /// <summary>Résultat de la dernière reprise (appliquée, annulée, refusée) ; vide après toute modification de la saisie.</summary>
    public string MessageReprise
    {
        get => _messageReprise;
        private set
        {
            if (!string.Equals(_messageReprise, value, StringComparison.Ordinal))
            {
                _messageReprise = value;
                Notifier(nameof(MessageReprise));
                NotifierLienReprise();
            }
        }
    }

    /// <summary>Message de reprise en trois segments (J50) : texte, lien « module Impôt sur le revenu », texte, seulement si la dernière reprise a été appliquée ; sinon le message entier puis deux segments vides. Remis bout à bout : <see cref="MessageReprise"/>.</summary>
    public TexteAvecLiens SegmentsMessageReprise => _repriseReussie ? TexteAvecLiens.DecouperSiPresent(_messageReprise, LienModuleIr) : new TexteAvecLiens([_messageReprise, string.Empty, string.Empty]);

    /// <summary>Vrai si le message de reprise porte un lien vers le module Impôt sur le revenu (reprise appliquée, message non vidé).</summary>
    public bool LienRepriseActif => SegmentsMessageReprise.Segments[1].Length > 0;

    /// <summary>Suit le lien du message de reprise : ouvre le module Impôt sur le revenu, sans changer sa vue ni sa saisie (commande unique de la coquille).</summary>
    public void AllerAuModuleIr() => Parcours.Naviguer(new DestinationRenvoi(Ir.ModuleIr.IdentifiantIr, VueRenvoi.Inchangee));

    private void NotifierLienReprise()
    {
        Notifier(nameof(SegmentsMessageReprise));
        Notifier(nameof(LienRepriseActif));
    }

    private void DefinirReprise(bool reussie, string message)
    {
        _repriseReussie = reussie;
        MessageReprise = message;
        NotifierLienReprise();
    }

    /// <summary>Branche le récepteur des cases (la coquille applique au module IR) ; null le débranche. Le module ne sait rien du module IR.</summary>
    public void DefinirRecepteurIr(Func<ReprisePourIr, ResultatRepriseIr>? recepteur)
    {
        _recepteurIr = recepteur;
        Notifier(nameof(PeutReprendreDansIr));
        Notifier(nameof(MessageBlocageReprise));
        Notifier(nameof(InfobulleReprendreDansIr));
    }

    /// <summary>
    /// Commande « Reprendre dans le module IR » : transmet <see cref="CasesPourIr"/> au récepteur et affiche son message dans <see cref="MessageReprise"/>. Refusée, avec message, sans récepteur
    /// ou si le calcul du module est incomplet, refusé ou sans bien.
    /// </summary>
    public void ReprendreDansIr()
    {
        if (_recepteurIr is null)
        {
            DefinirReprise(false, "Reprise indisponible : le module Impôt sur le revenu n'est pas relié.");
            return;
        }

        if (_casesPourIr is not { } cases)
        {
            DefinirReprise(false, "Reprise refusée : le calcul du module n'est pas à jour (saisie incomplète, calcul refusé ou aucun logement) ; corriger la saisie.");
            return;
        }

        var resultat = _recepteurIr(cases);
        DefinirReprise(resultat.Appliquee, resultat.Message);
    }
}
