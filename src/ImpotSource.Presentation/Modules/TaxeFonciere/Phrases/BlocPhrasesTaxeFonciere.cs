using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ImpotSource.Presentation.Modules.TaxeFonciere.Phrases;

/// <summary>
/// Bloc du résultat en phrases affiché dans le parcours de la taxe foncière (D50, J31) : suit le résultat du <see cref="ModuleTaxeFonciere"/> (recalculé à chaque modification, notification de <see cref="Phrases"/>), porte le
/// titre et les mentions. Il ne calcule rien : voir <see cref="ResultatEnPhrasesTaxeFonciere"/>.
/// </summary>
public sealed class BlocPhrasesTaxeFonciere : INotifyPropertyChanged
{
    private readonly ModuleTaxeFonciere _module;
    private ResultatEnPhrasesTaxeFonciere _phrases;

    public BlocPhrasesTaxeFonciere(ModuleTaxeFonciere module)
    {
        _module = module ?? throw new ArgumentNullException(nameof(module));
        _phrases = ResultatEnPhrasesTaxeFonciere.Construire(module);
        module.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ModuleTaxeFonciere.MessageEtat))
            {
                Actualiser();
            }
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Titre du bloc.</summary>
    public string Titre => ResultatEnPhrasesTaxeFonciere.Titre;

    /// <summary>Mention légale de SPEC § 1.</summary>
    public string MentionLegale => ResultatEnPhrasesTaxeFonciere.MentionLegale;

    /// <summary>« ImpotSource simule, il ne conseille pas. »</summary>
    public string MentionNeConseillePas => ResultatEnPhrasesTaxeFonciere.MentionNeConseillePas;

    /// <summary>Mention du périmètre du module (propriétés non bâties, taxe d'habitation).</summary>
    public string MentionHorsPerimetre => ResultatEnPhrasesTaxeFonciere.MentionHorsPerimetre;

    /// <summary>Vrai si les phrases viennent d'un résultat calculé.</summary>
    public bool EstCalcule => _phrases.EstCalcule;

    /// <summary>Phrases courantes (une phrase neutre ou de refus sans résultat).</summary>
    public IReadOnlyList<PhraseTaxeFonciere> Phrases => _phrases.Phrases;

    private void Actualiser()
    {
        _phrases = ResultatEnPhrasesTaxeFonciere.Construire(_module);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Phrases)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EstCalcule)));
    }
}
