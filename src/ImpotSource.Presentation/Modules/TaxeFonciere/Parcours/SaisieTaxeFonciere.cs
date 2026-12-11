using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;

/// <summary>
/// Saisie du module « Taxe foncière » vue par le parcours (D50, J31) : adaptateurs neutres (<see cref="IChampParcours"/>) des champs texte, de la case et des listes du module. Aucune donnée propre : écrire dans un
/// adaptateur écrit dans le champ du module (qui revalide, recalcule et signale la modification), le champ du module reste seul juge de la validité. Le signal de modification est celui du module, y compris après le
/// chargement d'un fichier (le module notifie alors la mise à jour de son état).
/// </summary>
public sealed class SaisieTaxeFonciere : ISaisieParcours
{
    private readonly Dictionary<string, IChampParcours> _parCode = new(StringComparer.Ordinal);
    private readonly List<IChampParcours> _champs = [];
    private int _suspendu;
    private bool _enAttente;

    /// <param name="module">Module dont les champs sont lus et écrits.</param>
    public SaisieTaxeFonciere(ModuleTaxeFonciere module)
    {
        ArgumentNullException.ThrowIfNull(module);
        foreach (var c in module.Champs.Where(c => !module.Situation.Champs.Contains(c)))
        {
            Ajouter(new ChampTexte(c));
            if (ReferenceEquals(c, module.Teom.PartIncitative))
            {
                Ajouter(new CaseCochee(module.Teom.CinqPremieresAnnees));
            }
        }

        Ajouter(new ChampTexte(module.Situation.DateNaissance));
        Ajouter(new CaseCochee(module.Situation.AspaOuAsi));
        Ajouter(new CaseCochee(module.Situation.Aah));
        Ajouter(new ListeChoix(module.Situation.Occupation));
        Ajouter(new ListeChoix(module.Situation.MaintienOrigine));
        Ajouter(new ChampTexte(module.Situation.MaintienAnnee));
        Ajouter(new ChampTexte(module.Situation.QuotePart));
        Ajouter(new ChampTexte(module.Situation.Rfr));
        Ajouter(new ChampTexte(module.Situation.Parts));
        module.SaisieModifiee += (_, _) => Signaler();
        module.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ModuleTaxeFonciere.EstVide))
            {
                Signaler();
            }
        };
    }

    public event EventHandler? SaisieModifiee;

    public IChampParcours this[string code] => _parCode.TryGetValue(code, out var champ) ? champ : throw new ArgumentException("Champ inconnu : " + code, nameof(code));

    public IEnumerable<IChampParcours> ChampsParcours => _champs;

    /// <summary>Jamais un couple : le module décrit une seule personne.</summary>
    public bool EstCouple => false;

    public IDisposable GrouperModifications()
    {
        _suspendu++;
        return new Regroupement(this);
    }

    private void Ajouter(IChampParcours champ)
    {
        _parCode.Add(champ.Code, champ);
        _champs.Add(champ);
    }

    private void Signaler()
    {
        if (_suspendu > 0)
        {
            _enAttente = true;
            return;
        }

        SaisieModifiee?.Invoke(this, EventArgs.Empty);
    }

    private void FinRegroupement()
    {
        _suspendu--;
        if (_suspendu == 0 && _enAttente)
        {
            _enAttente = false;
            SaisieModifiee?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class Regroupement(SaisieTaxeFonciere saisie) : IDisposable
    {
        private bool _termine;

        public void Dispose()
        {
            if (!_termine)
            {
                _termine = true;
                saisie.FinRegroupement();
            }
        }
    }

    private sealed class ChampTexte(ChampTaxeFonciere champ) : IChampParcours
    {
        public string Code => champ.Cle;

        public string Libelle => champ.Libelle;

        public string Texte
        {
            get => champ.Texte;
            set => champ.Texte = value;
        }

        public bool EstVide => champ.EstVide;

        public bool Coche => false;

        public decimal? Valeur => champ.Valeur;

        public string? Erreur => champ.Erreur;

        public string ValeurChoix => champ.Texte;

        public bool AfficheCode => false;

        /// <summary>Marque « importé, à vérifier » (J38) : portée par le champ réel du module, jamais par l'adaptateur.</summary>
        public bool AVerifier => champ.AVerifier;

        public string LibelleAVerifier => champ.LibelleAVerifier;
    }

    private sealed class CaseCochee(CaseTaxeFonciere caseModule) : IChampParcours
    {
        private const string Oui = "oui";

        public string Code => caseModule.Cle;

        public string Libelle => caseModule.Libelle;

        public string Texte
        {
            get => caseModule.Coche ? Oui : string.Empty;
            set => caseModule.Coche = string.Equals(ValidationSaisie.Normaliser(value), Oui, StringComparison.OrdinalIgnoreCase);
        }

        public bool EstVide => !caseModule.Coche;

        public bool Coche => caseModule.Coche;

        public decimal? Valeur => caseModule.Coche ? decimal.One : null;

        public string? Erreur => null;

        public string ValeurChoix => Texte;

        public bool AfficheCode => false;
    }

    private sealed class ListeChoix(ListeTaxeFonciere liste) : IChampParcours
    {
        public string Code => liste.Cle;

        public string Libelle => liste.Libelle;

        public string Texte
        {
            get => liste.Valeur;
            set => liste.Valeur = value;
        }

        public bool EstVide => liste.EstVide;

        public bool Coche => false;

        public decimal? Valeur => null;

        public string? Erreur => liste.Erreur;

        public string ValeurChoix => liste.Valeur;

        public bool AfficheCode => false;
    }
}
