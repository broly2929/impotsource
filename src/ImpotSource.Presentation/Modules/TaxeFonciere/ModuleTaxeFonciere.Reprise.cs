using System;
using System.Globalization;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

public sealed partial class ModuleTaxeFonciere
{
    /// <summary>Infobulle du bouton « Reprendre de l'impôt sur le revenu » quand l'IR n'a pas de résultat.</summary>
    public const string InfobulleRepriseSansResultat = "Aucun résultat dans le module Impôt sur le revenu : rien à reprendre.";

    /// <summary>Mention d'origine affichée après une reprise, jusqu'à la modification suivante du RFR ou des parts.</summary>
    public const string MentionRepriseDeLIr = "repris du module Impôt sur le revenu";

    private Func<ValeursIrPourTaxeFonciere?>? _fournisseurIr;
    private bool _repriseEnCours;
    private string _mentionOrigineReprise = string.Empty;

    /// <summary>
    /// Branche le fournisseur des valeurs calculées par le module IR (la coquille le fournit ; contrat neutre <see cref="ValeursIrPourTaxeFonciere"/>) ; null le débranche. Le module ne sait rien du module IR et n'appelle
    /// le fournisseur que pour l'état du bouton et au clic : jamais de copie continue.
    /// </summary>
    public void DefinirFournisseurValeursIr(Func<ValeursIrPourTaxeFonciere?>? fournisseur)
    {
        _fournisseurIr = fournisseur;
        ActualiserReprise();
    }

    /// <summary>Réévalue l'état du bouton de reprise (la coquille l'appelle quand le résultat de l'IR change) ; ne copie rien.</summary>
    public void ActualiserReprise()
    {
        Notifier(nameof(PeutReprendreDeLIr));
        Notifier(nameof(InfobulleReprise));
    }

    /// <summary>Vrai si le module IR a un résultat dont reprendre le RFR et les parts.</summary>
    public bool PeutReprendreDeLIr => _fournisseurIr?.Invoke() is not null;

    /// <summary>Infobulle du bouton : l'effet du clic, ou « Aucun résultat dans le module Impôt sur le revenu : rien à reprendre. ».</summary>
    public string InfobulleReprise => PeutReprendreDeLIr
        ? "Remplace le revenu fiscal de référence et le nombre de parts saisis par ceux que le module Impôt sur le revenu a calculés ; copie unique, rien n'est repris ensuite."
        : InfobulleRepriseSansResultat;

    /// <summary>« repris du module Impôt sur le revenu » après une reprise, jusqu'à la modification suivante du RFR ou des parts ; vide sinon.</summary>
    public string MentionOrigineReprise
    {
        get => _mentionOrigineReprise;
        private set
        {
            if (!string.Equals(_mentionOrigineReprise, value, StringComparison.Ordinal))
            {
                _mentionOrigineReprise = value;
                Notifier(nameof(MentionOrigineReprise));
            }
        }
    }

    /// <summary>
    /// Bouton « Reprendre de l'impôt sur le revenu » : au clic seulement, remplace le RFR et les parts saisis par ceux calculés par le module IR ; sans résultat, ne change rien. Le RFR est un entier d'euros (copié tel quel,
    /// sans arrondi) et les parts s'écrivent avec la virgule décimale.
    /// </summary>
    public void ReprendreDeLIr()
    {
        if (_fournisseurIr?.Invoke() is not { } valeurs)
        {
            return;
        }

        _repriseEnCours = true;
        try
        {
            Situation.Rfr.Texte = valeurs.Rfr.ToString("0.##", Francais);
            Situation.Parts.Texte = valeurs.Parts.ToString("0.##", Francais);
        }
        finally
        {
            _repriseEnCours = false;
        }

        MentionOrigineReprise = MentionRepriseDeLIr;
    }

    private void SurModificationRfrOuParts()
    {
        if (!_repriseEnCours)
        {
            MentionOrigineReprise = string.Empty;
        }
    }

    private static readonly NumberFormatInfo Francais = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = string.Empty };
}
