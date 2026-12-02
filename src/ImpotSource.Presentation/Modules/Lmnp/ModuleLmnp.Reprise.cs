using System;

namespace ImpotSource.Presentation.Modules.Lmnp;

public sealed partial class ModuleLmnp
{
    private Func<ReprisePourIr, ResultatRepriseIr>? _recepteurIr;
    private string _messageReprise = string.Empty;

    /// <summary>Vrai si le bouton « Reprendre dans le module IR » est actif : un récepteur est branché par la coquille et le calcul du module est à jour avec au moins un bien.</summary>
    public bool PeutReprendreDansIr => _recepteurIr is not null && _casesPourIr is not null;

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
            }
        }
    }

    /// <summary>Branche le récepteur des cases (la coquille applique au module IR) ; null le débranche. Le module ne sait rien du module IR.</summary>
    public void DefinirRecepteurIr(Func<ReprisePourIr, ResultatRepriseIr>? recepteur)
    {
        _recepteurIr = recepteur;
        Notifier(nameof(PeutReprendreDansIr));
    }

    /// <summary>
    /// Commande « Reprendre dans le module IR » : transmet <see cref="CasesPourIr"/> au récepteur et affiche son message dans <see cref="MessageReprise"/>. Refusée, avec message, sans récepteur
    /// ou si le calcul du module est incomplet, refusé ou sans bien.
    /// </summary>
    public void ReprendreDansIr()
    {
        if (_recepteurIr is null)
        {
            MessageReprise = "Reprise indisponible : le module Impôt sur le revenu n'est pas relié.";
            return;
        }

        if (_casesPourIr is not { } cases)
        {
            MessageReprise = "Reprise refusée : le calcul du module n'est pas à jour (saisie incomplète, calcul refusé ou aucun bien) ; corriger la saisie.";
            return;
        }

        MessageReprise = _recepteurIr(cases).Message;
    }
}
