using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using ImpotSource.Presentation.Modules;

namespace ImpotSource.Presentation.Parcours;

/// <summary>
/// Source des lignes d'un groupe répétable (J32) : les éléments de la saisie (identité), leurs champs, l'ajout et le retrait. Les lignes sont celles de la saisie du module : le groupe ne garde aucune donnée.
/// </summary>
public interface ISourceGroupe
{
    /// <summary>Éléments courants, dans l'ordre d'affichage (identité par référence).</summary>
    IReadOnlyList<object> Elements { get; }

    /// <summary>Champs de la ligne d'un élément, dans l'ordre des questions du groupe.</summary>
    IReadOnlyList<IChampParcours> Champs(object element);

    /// <summary>Ajoute un élément vide ; null si l'ajout est impossible (aucun logement affiché).</summary>
    object? Ajouter();

    /// <summary>Retire l'élément ; faux s'il n'existe pas.</summary>
    bool Retirer(object element);
}

/// <summary>Définition d'un groupe répétable : identifiant, questions d'une ligne, libellés des boutons.</summary>
public sealed record DefinitionGroupe(string Id, IReadOnlyList<DefinitionQuestion> Questions, string LibelleAjouter, string LibelleRetirer);

/// <summary>Une ligne d'un groupe répétable (J32) : son rang (à partir de un) et ses questions, liées aux champs d'un élément de la saisie.</summary>
public sealed class LigneGroupe
{
    private readonly GroupeRepetable _groupe;

    internal LigneGroupe(GroupeRepetable groupe, object element, IReadOnlyList<Question> questions, IReadOnlyList<IChampParcours> champs)
    {
        _groupe = groupe;
        Element = element;
        Questions = questions;
        Champs = champs;
    }

    internal object Element { get; }

    internal IReadOnlyList<IChampParcours> Champs { get; }

    /// <summary>Rang de la ligne, à partir de un (affiché).</summary>
    public int Rang { get; internal set; }

    /// <summary>Libellé du bouton de retrait de la ligne (celui du groupe).</summary>
    public string LibelleRetirer => _groupe.LibelleRetirer;

    /// <summary>Retire la ligne de son groupe (confirmation si elle porte des valeurs).</summary>
    public bool Retirer() => _groupe.Retirer(this);

    /// <summary>Questions de la ligne, dans l'ordre de la définition du groupe.</summary>
    public IReadOnlyList<Question> Questions { get; }
}

/// <summary>
/// Groupe répétable de questions (J32) : « autres charges » d'un logement, frais de l'activité d'une personne, amortissements différés. Une ligne par élément de la saisie ; ajouter une ligne ajoute un élément vide, la retirer le supprime après
/// confirmation si elle porte des valeurs (liste ancienne vers nouvelle, comme une porte). Aucune donnée propre, aucun calcul.
/// </summary>
public sealed class GroupeRepetable : INotifyPropertyChanged
{
    private readonly ParcoursBase _parcours;
    private readonly DefinitionGroupe _definition;
    private readonly ISourceGroupe _source;
    private IReadOnlyList<LigneGroupe> _lignes = [];

    internal GroupeRepetable(ParcoursBase parcours, DefinitionGroupe definition, ISourceGroupe source)
    {
        _parcours = parcours;
        _definition = definition;
        _source = source;
        Actualiser();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Identifiant du groupe (« C6 », « P2 »).</summary>
    public string Id => _definition.Id;

    /// <summary>Libellé du bouton d'ajout d'une ligne.</summary>
    public string LibelleAjouter => _definition.LibelleAjouter;

    /// <summary>Libellé du bouton de retrait d'une ligne.</summary>
    public string LibelleRetirer => _definition.LibelleRetirer;

    /// <summary>Lignes courantes (une par élément de la saisie).</summary>
    public IReadOnlyList<LigneGroupe> Lignes => _lignes;

    /// <summary>Vrai tant que le groupe n'a aucune ligne (J46, C6) : la vue montre alors <see cref="TexteAucuneLigne"/> au-dessus du bouton d'ajout.</summary>
    public bool AucuneLigne => _lignes.Count == 0;

    /// <summary>Texte de l'état vide du groupe : il nomme le bouton d'ajout.</summary>
    public string TexteAucuneLigne => "Rien de saisi ici : « " + LibelleAjouter + " » pour ajouter une ligne.";

    /// <summary>Ajoute une ligne (un élément vide dans la saisie) ; faux si l'ajout est impossible.</summary>
    public bool Ajouter()
    {
        if (_source.Ajouter() is null)
        {
            return false;
        }

        _parcours.Actualiser();
        return true;
    }

    /// <summary>Retire la ligne ; si elle porte des valeurs, la confirmation du parcours est demandée (refus ou absence de dialogue : rien ne change et le résultat est faux).</summary>
    public bool Retirer(LigneGroupe ligne)
    {
        ArgumentNullException.ThrowIfNull(ligne);
        if (!_lignes.Contains(ligne))
        {
            return false;
        }

        var remplis = ligne.Champs.Where(c => !c.EstVide).ToList();
        if (remplis.Count > 0)
        {
            var changements = remplis.Select(c => new ChangementCaseIr(c.Code, _parcours.Designer(c), ValidationSaisie.Normaliser(c.Texte), string.Empty)).ToList();
            if (_parcours.Confirmation is not { } confirmer || !confirmer(changements))
            {
                return false;
            }
        }

        var retire = _source.Retirer(ligne.Element);
        _parcours.Actualiser();
        return retire;
    }

    /// <summary>Recale les lignes sur les éléments de la saisie (appelée à chaque actualisation du parcours) ; les lignes déjà connues sont conservées.</summary>
    internal void Actualiser()
    {
        var elements = _source.Elements;
        var existantes = _lignes.ToDictionary(l => l.Element, ReferenceEqualityComparer.Instance);
        var lignes = new List<LigneGroupe>();
        foreach (var element in elements)
        {
            if (!existantes.TryGetValue(element, out var ligne))
            {
                var champs = _source.Champs(element);
                var questions = _definition.Questions.Select((d, i) => _parcours.NouvelleQuestion(d, [champs[i]])).ToList();
                ligne = new LigneGroupe(this, element, questions, champs);
            }

            ligne.Rang = lignes.Count + 1;
            lignes.Add(ligne);
        }

        foreach (var l in lignes)
        {
            foreach (var q in l.Questions)
            {
                q.Actualiser();
            }
        }

        if (!lignes.SequenceEqual(_lignes))
        {
            _lignes = lignes;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Lignes)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AucuneLigne)));
        }
    }
}
