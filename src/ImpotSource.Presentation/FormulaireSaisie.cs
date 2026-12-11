using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation;

/// <summary>
/// Ensemble des champs de saisie : cases de la déclaration (catalogue) et alternatives de l'optimiseur. Chaque modification d'un texte revalide tous les champs
/// (le passage en couple change les obligations et les cases du déclarant 2), puis met à jour la liste globale des erreurs.
/// </summary>
public sealed class FormulaireSaisie : INotifyPropertyChanged, ISaisieParcours
{
    private readonly Dictionary<string, ChampSaisie> _parCode = new(StringComparer.Ordinal);
    private IReadOnlyList<ErreurSaisie> _erreurs = Array.Empty<ErreurSaisie>();
    private bool _couple;
    private int _suspendu;
    private bool _modificationEnAttente;

    /// <param name="anneeRevenus">Année des revenus du millésime (paramètre du millésime) : borne haute des années de naissance.</param>
    public FormulaireSaisie(int anneeRevenus)
    {
        AnneeRevenus = anneeRevenus;
        var aides = Modules.Ir.Parcours.AidesChampsIr.Construire(anneeRevenus);
        Champs = Creer(Catalogue.Champs, aides);
        ChampsVariantes = Creer(Catalogue.Alternatives, null);
        Revalider();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Déclenché après chaque modification de saisie (après revalidation), sauf pendant un regroupement de modifications.</summary>
    public event EventHandler? SaisieModifiee;

    public int AnneeRevenus { get; }

    /// <summary>Cases de la déclaration, dans l'ordre du catalogue (Foyer, Revenus, Charges, Réductions et crédits, PAS).</summary>
    public IReadOnlyList<ChampSaisie> Champs { get; }

    /// <summary>Champs d'alternatives de l'optimiseur.</summary>
    public IReadOnlyList<ChampSaisie> ChampsVariantes { get; }

    /// <summary>Champ par code (« 1AJ », « AltFraisReels1 »).</summary>
    public ChampSaisie this[string code] => _parCode.TryGetValue(code, out var champ) ? champ : throw new ArgumentException("Champ inconnu : " + code, nameof(code));

    IChampParcours ISaisieParcours.this[string code] => this[code];

    IEnumerable<IChampParcours> ISaisieParcours.ChampsParcours => Champs.Concat(ChampsVariantes);

    /// <summary>Vrai si la situation saisie est marié(e) ou pacsé(e).</summary>
    public bool EstCouple => _couple;

    /// <summary>Liste globale des erreurs, dans l'ordre des champs.</summary>
    public IReadOnlyList<ErreurSaisie> Erreurs => _erreurs;

    public bool EstValide => _erreurs.Count == 0;

    /// <summary>Regroupe plusieurs modifications : la revalidation et <see cref="SaisieModifiee"/> n'ont lieu qu'à la fin (chargement d'un foyer, tests).</summary>
    public IDisposable GrouperModifications()
    {
        _suspendu++;
        return new Regroupement(this);
    }

    private IReadOnlyList<ChampSaisie> Creer(IReadOnlyList<DefinitionChamp> definitions, IReadOnlyDictionary<string, string>? aides)
    {
        var champs = new List<ChampSaisie>();
        foreach (var d in definitions)
        {
            var champ = new ChampSaisie(d, d.Type == TypeChamp.Situation ? "C" : string.Empty, aides is not null && aides.TryGetValue(d.Code, out var aide) ? aide : null);
            champ.TexteModifie += OnTexteModifie;
            _parCode.Add(d.Code, champ);
            champs.Add(champ);
        }

        return champs;
    }

    private void OnTexteModifie()
    {
        if (_suspendu > 0)
        {
            _modificationEnAttente = true;
            return;
        }

        Revalider();
        SaisieModifiee?.Invoke(this, EventArgs.Empty);
    }

    private void Revalider()
    {
        var couple = _parCode[Catalogue.CodeSituation].SituationNormalisee is "M" or "O";
        var contexte = new ContexteValidation(couple, AnneeRevenus);
        foreach (var champ in Champs.Concat(ChampsVariantes))
        {
            champ.Valider(contexte);
        }

        var erreurs = Champs.Concat(ChampsVariantes).Where(c => c.Erreur is not null).Select(c => new ErreurSaisie(c.Code, c.Libelle, c.Erreur!)).ToList();
        if (couple != _couple)
        {
            _couple = couple;
            Notifier(nameof(EstCouple));
        }

        if (!erreurs.SequenceEqual(_erreurs))
        {
            _erreurs = erreurs;
            Notifier(nameof(Erreurs));
            Notifier(nameof(EstValide));
        }
    }

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));

    private void FinRegroupement()
    {
        _suspendu--;
        if (_suspendu == 0 && _modificationEnAttente)
        {
            _modificationEnAttente = false;
            Revalider();
            SaisieModifiee?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class Regroupement(FormulaireSaisie formulaire) : IDisposable
    {
        private bool _termine;

        public void Dispose()
        {
            if (!_termine)
            {
                _termine = true;
                formulaire.FinRegroupement();
            }
        }
    }
}
