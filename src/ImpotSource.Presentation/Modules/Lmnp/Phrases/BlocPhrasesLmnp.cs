using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ImpotSource.Presentation.Modules.Lmnp.Phrases;

/// <summary>
/// Bloc du résultat en phrases affiché dans le parcours de la location meublée (D50, J32) : suit le résultat du <see cref="ModuleLmnp"/> et celui de l'impôt transmis par la coquille (notification de <see cref="Phrases"/>), porte le titre et les
/// mentions. Il ne calcule rien : voir <see cref="ResultatEnPhrasesLmnp"/>.
/// </summary>
public sealed class BlocPhrasesLmnp : INotifyPropertyChanged
{
    private readonly ModuleLmnp _module;
    private ResultatEnPhrasesLmnp _phrases;

    public BlocPhrasesLmnp(ModuleLmnp module)
    {
        _module = module ?? throw new ArgumentNullException(nameof(module));
        _phrases = ResultatEnPhrasesLmnp.Construire(module);
        module.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(ModuleLmnp.MessageEtat) or nameof(ModuleLmnp.ResultatIr))
            {
                Actualiser();
            }
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Titre du bloc.</summary>
    public string Titre => ResultatEnPhrasesLmnp.Titre;

    /// <summary>Mention légale de SPEC § 1.</summary>
    public string MentionLegale => ResultatEnPhrasesLmnp.MentionLegale;

    /// <summary>« ImpotSource simule, il ne conseille pas. »</summary>
    public string MentionNeConseillePas => ResultatEnPhrasesLmnp.MentionNeConseillePas;

    /// <summary>Vrai si les phrases viennent d'un résultat calculé du module.</summary>
    public bool EstCalcule => _phrases.EstCalcule;

    /// <summary>Phrases courantes.</summary>
    public IReadOnlyList<PhraseLmnp> Phrases => _phrases.Phrases;

    private void Actualiser()
    {
        _phrases = ResultatEnPhrasesLmnp.Construire(_module);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Phrases)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EstCalcule)));
    }
}
