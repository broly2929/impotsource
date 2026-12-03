using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ImpotSource.Presentation.Modules.Ir.Phrases;

/// <summary>
/// Bloc du résultat en phrases affiché au-dessus du panneau de résultat dans le parcours (D50, J30) : suit le résultat du <see cref="MainViewModel"/> (recalculé à chaque changement, notification de
/// <see cref="Phrases"/>), porte le titre et les deux mentions. Il ne calcule rien : voir <see cref="ResultatEnPhrases"/>.
/// </summary>
public sealed class BlocPhrasesIr : INotifyPropertyChanged
{
    private readonly MainViewModel _viewModel;
    private readonly int _anneeRevenus;
    private ResultatEnPhrases _phrases;

    internal BlocPhrasesIr(MainViewModel viewModel, int anneeRevenus)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _anneeRevenus = anneeRevenus;
        _phrases = ResultatEnPhrases.Construire(viewModel.Resultat, anneeRevenus, viewModel.MessagesRefusMoteur);
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.Resultat))
            {
                Actualiser();
            }
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Titre du bloc.</summary>
    public string Titre => ResultatEnPhrases.Titre;

    /// <summary>Titre de la zone « d'où vient ce montant ».</summary>
    public string TitreOrigine => ResultatEnPhrases.TitreOrigine;

    /// <summary>Mention légale de SPEC § 1.</summary>
    public string MentionLegale => ResultatEnPhrases.MentionLegale;

    /// <summary>« ImpotSource simule, il ne conseille pas. »</summary>
    public string MentionNeConseillePas => ResultatEnPhrases.MentionNeConseillePas;

    /// <summary>Vrai si les phrases viennent d'un résultat calculé.</summary>
    public bool EstCalcule => _phrases.EstCalcule;

    /// <summary>Phrases courantes (une phrase neutre sans résultat).</summary>
    public IReadOnlyList<PhraseResultat> Phrases => _phrases.Phrases;

    private void Actualiser()
    {
        _phrases = ResultatEnPhrases.Construire(_viewModel.Resultat, _anneeRevenus, _viewModel.MessagesRefusMoteur);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Phrases)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EstCalcule)));
    }
}
