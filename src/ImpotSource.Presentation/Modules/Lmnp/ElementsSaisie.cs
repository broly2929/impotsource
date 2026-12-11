using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>Choix d'une liste déroulante (valeur et libellé français).</summary>
public sealed record ChoixLmnp<T>(T Valeur, string Libelle);

/// <summary>Listes de choix du module (titulaire, nature d'immobilisation, nature de charge, option des frais d'acquisition).</summary>
public static class ChoixModuleLmnp
{
    public static IReadOnlyList<ChoixLmnp<TitulaireLmnp>> Titulaires { get; } =
    [
        new(TitulaireLmnp.Declarant1, "Déclarant 1"), new(TitulaireLmnp.Declarant2, "Déclarant 2"), new(TitulaireLmnp.PersonnesACharge, "Personnes à charge"),
    ];

    public static IReadOnlyList<ChoixLmnp<NatureImmobilisation>> Natures { get; } =
    [
        new(NatureImmobilisation.Terrain, "Terrain (non amorti)"), new(NatureImmobilisation.Construction, "Construction"),
        new(NatureImmobilisation.AgencementsTravaux, "Agencements, installations, travaux"), new(NatureImmobilisation.Mobilier, "Mobilier et autres immobilisations"),
    ];

    public static IReadOnlyList<ChoixLmnp<NatureChargeLmnp>> NaturesCharges { get; } =
    [
        new(NatureChargeLmnp.AutresChargesExternes, "Autres charges externes"), new(NatureChargeLmnp.ImpotsTaxes, "Impôts et taxes"),
        new(NatureChargeLmnp.ChargesFinancieres, "Charges financières"),
    ];

    public static IReadOnlyList<ChoixLmnp<OptionFraisAcquisition>> OptionsFrais { get; } =
    [
        new(OptionFraisAcquisition.Incorporation, "Frais d'acquisition incorporés au prix de revient"), new(OptionFraisAcquisition.Charge, "Frais d'acquisition déduits en charges"),
    ];

    internal static string Libelle(TitulaireLmnp t) => Titulaires.First(c => c.Valeur == t).Libelle;
}

/// <summary>Base d'un élément de saisie : notifications de propriétés, signal de modification relayé au module, champs à valider.</summary>
public abstract class ElementSaisie : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Levé à chaque modification d'un champ ou d'une sous-liste de l'élément.</summary>
    internal event Action? Modifie;

    /// <summary>Champs de l'élément, avec leur contexte d'erreur.</summary>
    internal abstract IEnumerable<(string Contexte, ChampLmnp Champ)> Champs { get; }

    internal ChampLmnp Nouveau(string libelle, TypeChampLmnp type, string aide, bool obligatoire = false, int minimum = 0, int maximum = 9999, bool sansMention = false, string? messageObligatoire = null)
    {
        var champ = new ChampLmnp(libelle, type, aide, obligatoire, minimum, maximum, sansMention, messageObligatoire);
        champ.Modifie += Signaler;
        return champ;
    }

    internal ObservableCollection<T> Liste<T>()
        where T : ElementSaisie
    {
        var liste = new ObservableCollection<T>();
        liste.CollectionChanged += (_, e) =>
        {
            foreach (var x in e.OldItems?.OfType<T>() ?? [])
            {
                x.Modifie -= Signaler;
            }

            foreach (var x in e.NewItems?.OfType<T>() ?? [])
            {
                x.Modifie += Signaler;
            }

            Signaler();
        };
        return liste;
    }

    protected bool Definir<T>(ref T champ, T valeur, string nom)
    {
        if (EqualityComparer<T>.Default.Equals(champ, valeur))
        {
            return false;
        }

        champ = valeur;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
        Signaler();
        return true;
    }

    protected void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));

    internal void Signaler() => Modifie?.Invoke();

    /// <summary>Champs des éléments d'une liste, contexte préfixé par le rang de l'élément.</summary>
    internal static IEnumerable<(string Contexte, ChampLmnp Champ)> Sous<T>(string prefixe, IEnumerable<T> elements)
        where T : ElementSaisie
        => elements.SelectMany((e, i) => e.Champs.Select(c => ($"{prefixe} {i + 1} — {c.Contexte}", c.Champ)));
}

/// <summary>Immobilisation d'un bien : nature, valeur d'origine, date de mise en service, durée d'amortissement (sauf terrain), date de sortie.</summary>
public sealed class ImmobilisationSaisie : ElementSaisie
{
    /// <summary>Libellé du champ de valeur (J23b, V131 ; demandé par Broly) : la valeur d'origine, ou la valeur d'inscription à l'actif d'un bien possédé avant sa mise en location.</summary>
    public const string LibelleValeur = "Valeur d'origine (ou valeur d'inscription à l'actif)";

    private NatureImmobilisation _nature = NatureImmobilisation.Construction;

    internal ImmobilisationSaisie()
    {
        Libelle = Nouveau("Libellé", TypeChampLmnp.Texte, AideChampsLmnp.LibelleImmobilisation, obligatoire: true);
        Valeur = Nouveau(LibelleValeur, TypeChampLmnp.Montant, AideChampsLmnp.ValeurOrigine, obligatoire: true);
        DureeAnnees = Nouveau("Durée d'amortissement (années)", TypeChampLmnp.Entier, AideChampsLmnp.DureeAmortissement, obligatoire: true, minimum: 1);
        MiseEnService = Nouveau("Date de mise en service", TypeChampLmnp.Date, AideChampsLmnp.MiseEnService, obligatoire: true, messageObligatoire: AideChampsLmnp.MessageDateMiseEnServiceObligatoire);
        Sortie = Nouveau("Date de sortie", TypeChampLmnp.Date, AideChampsLmnp.DateSortie);
        DeductionDuree = new DeductionDuree(this);
    }

    public ChampLmnp Libelle { get; }

    public NatureImmobilisation Nature
    {
        get => _nature;
        set
        {
            if (Definir(ref _nature, value, nameof(Nature)))
            {
                DureeAnnees.Obligatoire = value != NatureImmobilisation.Terrain;
                DureeAnnees.Revalider();
                Notifier(nameof(DureeApplicable));
                DeductionDuree.ActualiserApplicable();
            }
        }
    }

    /// <summary>Nature sous forme de nom (« Terrain », « Construction », « AgencementsTravaux », « Mobilier ») : accès sans type de calcul pour le parcours par questions (J32) ; un nom inconnu est ignoré.</summary>
    public string NatureCode
    {
        get => _nature.ToString();
        set
        {
            if (Enum.TryParse<NatureImmobilisation>(value, out var nature) && Enum.IsDefined(nature))
            {
                Nature = nature;
            }
        }
    }

    public ChampLmnp Valeur { get; }

    /// <summary>Durée en années entières ; sans objet pour un terrain (jamais amorti).</summary>
    public ChampLmnp DureeAnnees { get; }

    /// <summary>Faux pour un terrain : la durée n'est pas applicable.</summary>
    public bool DureeApplicable => _nature != NatureImmobilisation.Terrain;

    public ChampLmnp MiseEnService { get; }

    public ChampLmnp Sortie { get; }

    /// <summary>Zone « Je n'ai pas la durée » (J23d, D46) : aide à la saisie de la durée, hors du fichier et hors des champs validés.</summary>
    public DeductionDuree DeductionDuree { get; }

    internal override IEnumerable<(string Contexte, ChampLmnp Champ)> Champs =>
        [("Libellé", Libelle), (LibelleValeur, Valeur), ("Durée", DureeAnnees), ("Mise en service", MiseEnService), ("Sortie", Sortie)];
}

/// <summary>Charge d'un bien ou charge non afférente d'un titulaire : libellé, nature (ligne de la liasse 2033-B), montant.</summary>
public sealed class ChargeSaisie : ElementSaisie
{
    private NatureChargeLmnp _nature = NatureChargeLmnp.AutresChargesExternes;

    /// <param name="nonAfferente">Vrai pour une charge non afférente aux biens d'un titulaire (aides différentes de celles d'une charge de bien).</param>
    internal ChargeSaisie(bool nonAfferente = false)
    {
        Libelle = Nouveau("Libellé", TypeChampLmnp.Texte, nonAfferente ? AideChampsLmnp.LibelleChargeNonAfferente : AideChampsLmnp.LibelleCharge, obligatoire: true);
        Montant = Nouveau("Montant", TypeChampLmnp.Montant, nonAfferente ? AideChampsLmnp.MontantChargeNonAfferente : AideChampsLmnp.MontantCharge, obligatoire: true);
    }

    public ChampLmnp Libelle { get; }

    public NatureChargeLmnp Nature
    {
        get => _nature;
        set => Definir(ref _nature, value, nameof(Nature));
    }

    /// <summary>Nature sous forme de nom (« AutresChargesExternes », « ImpotsTaxes », « ChargesFinancieres ») : accès sans type de calcul pour le parcours par questions (J32) ; un nom inconnu est ignoré.</summary>
    public string NatureCode
    {
        get => _nature.ToString();
        set
        {
            if (Enum.TryParse<NatureChargeLmnp>(value, out var nature) && Enum.IsDefined(nature))
            {
                Nature = nature;
            }
        }
    }

    public ChampLmnp Montant { get; }

    internal override IEnumerable<(string Contexte, ChampLmnp Champ)> Champs => [("Libellé", Libelle), ("Montant", Montant)];
}

/// <summary>Stock d'amortissements différés repris d'un exercice antérieur, pour une année d'origine.</summary>
public sealed class DiffereSaisie : ElementSaisie
{
    internal DiffereSaisie(int anneeMaximale)
    {
        AnneeOrigine = Nouveau("Année d'origine", TypeChampLmnp.Entier, AideChampsLmnp.AnneeOrigineDiffere, obligatoire: true, minimum: 1900, maximum: anneeMaximale);
        Montant = Nouveau("Montant différé", TypeChampLmnp.Montant, AideChampsLmnp.MontantDiffere, obligatoire: true);
    }

    public ChampLmnp AnneeOrigine { get; }

    public ChampLmnp Montant { get; }

    internal override IEnumerable<(string Contexte, ChampLmnp Champ)> Champs => [("Année d'origine", AnneeOrigine), ("Montant différé", Montant)];
}

/// <summary>Déficit antérieur d'une case 5GA à 5GJ (année d'origine fixée par le millésime), en euros entiers comme la case de la déclaration.</summary>
public sealed class DeficitSaisie : ElementSaisie
{
    internal DeficitSaisie(string code, int anneeOrigine)
    {
        Code = code;
        AnneeOrigine = anneeOrigine;
        Montant = Nouveau("Déficit " + code, TypeChampLmnp.Entier, AideChampsLmnp.Deficit, maximum: (int)ChampLmnp.MontantMaximal);
    }

    /// <summary>Case de la déclaration (« 5GA »).</summary>
    public string Code { get; }

    public int AnneeOrigine { get; }

    public string Libelle => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Déficit antérieur {Code} — année d'origine {AnneeOrigine}");

    /// <summary>Libellé affiché (J23c, D45) : les déficits sont facultatifs ; <see cref="Libelle"/> (contexte d'erreur) ne change pas.</summary>
    public string LibelleAffiche => Libelle + " (facultatif)";

    /// <summary>Montant en euros entiers (la case de la déclaration n'a pas de décimales).</summary>
    public ChampLmnp Montant { get; }

    internal override IEnumerable<(string Contexte, ChampLmnp Champ)> Champs => [(Libelle, Montant)];
}

/// <summary>Titulaire des recettes (déclarant 1, déclarant 2, personnes à charge) : choix « recettes soumises aux cotisations sociales » et charges non afférentes aux biens.</summary>
public sealed class TitulaireSaisie : ElementSaisie
{
    private bool _recettesSoumisesCotisations;

    internal TitulaireSaisie(TitulaireLmnp titulaire)
    {
        Titulaire = titulaire;
        ChargesNonAfferentes = Liste<ChargeSaisie>();
        ChargesNonAfferentes.CollectionChanged += (_, _) => Notifier(nameof(AucuneChargeNonAfferente));
    }

    public TitulaireLmnp Titulaire { get; }

    public string Nom => ChoixModuleLmnp.Libelle(Titulaire);

    /// <summary>Titulaire sous forme de nom (« Declarant1 », « Declarant2 », « PersonnesACharge ») : accès sans type de calcul pour le parcours par questions (J32).</summary>
    public string Code => Titulaire.ToString();

    /// <summary>Choix saisi (aucun critère automatique) : détermine les cases 5NM / 5WE (et équivalents) au lieu de 5NA / 5NY.</summary>
    public bool RecettesSoumisesCotisations
    {
        get => _recettesSoumisesCotisations;
        set => Definir(ref _recettesSoumisesCotisations, value, nameof(RecettesSoumisesCotisations));
    }

    /// <summary>Charges de l'activité non afférentes aux biens (comptabilité, honoraires, domiciliation) : déductibles hors limite de l'art. 39 C.</summary>
    public ObservableCollection<ChargeSaisie> ChargesNonAfferentes { get; }

    /// <summary>Vrai tant qu'aucune charge non afférente n'est saisie (J46, C6).</summary>
    public bool AucuneChargeNonAfferente => ChargesNonAfferentes.Count == 0;

    /// <summary>Texte de l'état vide de la liste des charges non afférentes.</summary>
    public string TexteAucuneChargeNonAfferente => TextesEtatsVidesLmnp.AucuneChargeNonAfferente;

    public ChargeSaisie AjouterCharge()
    {
        var charge = new ChargeSaisie(nonAfferente: true);
        ChargesNonAfferentes.Add(charge);
        return charge;
    }

    public bool SupprimerCharge(ChargeSaisie charge) => ChargesNonAfferentes.Remove(charge);

    internal bool EstParDefaut => !_recettesSoumisesCotisations && ChargesNonAfferentes.Count == 0;

    internal override IEnumerable<(string Contexte, ChampLmnp Champ)> Champs => Sous("Charge non afférente", ChargesNonAfferentes);
}

/// <summary>Bien loué meublé : titulaire, dates, recettes, charges, immobilisations et stock différé repris.</summary>
public sealed class BienSaisie : ElementSaisie
{
    private TitulaireLmnp _titulaire = TitulaireLmnp.Declarant1;
    private bool _nonLoueSurExercice;
    private bool _casParticuliersOuverts;
    private readonly int _exercice;

    internal BienSaisie(int exercice)
    {
        _exercice = exercice;
        Libelle = Nouveau("Libellé du logement", TypeChampLmnp.Texte, AideChampsLmnp.LibelleBien, obligatoire: true);
        DateAcquisition = Nouveau("Date d'acquisition", TypeChampLmnp.Date, AideChampsLmnp.DateAcquisition);
        FraisAcquisition = Nouveau("Frais d'acquisition", TypeChampLmnp.Montant, AideChampsLmnp.FraisAcquisition);
        DebutLocation = Nouveau("Début de la période de location", TypeChampLmnp.Date, AideChampsLmnp.DebutLocation);
        FinLocation = Nouveau("Fin de la période de location", TypeChampLmnp.Date, AideChampsLmnp.FinLocation);
        DateCession = Nouveau("Date de cession", TypeChampLmnp.Date, AideChampsLmnp.DateCession);
        Loyers = Nouveau("Loyers de l'année", TypeChampLmnp.Montant, AideChampsLmnp.Loyers, sansMention: true);
        ValeurLocative = Nouveau("Valeur locative de l'occupation privée", TypeChampLmnp.Montant, AideChampsLmnp.ValeurLocative);
        // Libellé du champ (J23c, D45) : l'année est l'exercice moins un, calculée à partir de l'exercice du module (jamais écrite en dur).
        CumulComptable = Nouveau("Cumul des amortissements du comptable au 31/12/" + (exercice - 1).ToString(System.Globalization.CultureInfo.InvariantCulture), TypeChampLmnp.Montant, AideChampsLmnp.CumulComptable);
        Immobilisations = Liste<ImmobilisationSaisie>();
        Immobilisations.CollectionChanged += (_, e) =>
        {
            foreach (var x in e.NewItems?.OfType<ImmobilisationSaisie>() ?? [])
            {
                x.DeductionDuree.LibelleCumulComptable = CumulComptable.Libelle;
                x.MiseEnService.Controle = ControleMiseEnService;
                x.MiseEnService.Revalider();
                x.Sortie.Valide += ActualiserCasParticuliers;
            }

            ActualiserCasParticuliers();
            Notifier(nameof(AucuneImmobilisation));
        };
        DateCession.Valide += RevaliderMisesEnService;
        DateCession.Valide += ActualiserCasParticuliers;
        ValeurLocative.Valide += ActualiserCasParticuliers;
        Charges = Liste<ChargeSaisie>();
        Charges.CollectionChanged += (_, _) => Notifier(nameof(AucuneCharge));
        Differes = Liste<DiffereSaisie>();
        Differes.CollectionChanged += (_, _) => Notifier(nameof(AucunDiffere));
    }

    public ChampLmnp Libelle { get; }

    public TitulaireLmnp Titulaire
    {
        get => _titulaire;
        set => Definir(ref _titulaire, value, nameof(Titulaire));
    }

    /// <summary>Titulaire sous forme de nom (« Declarant1 », « Declarant2 », « PersonnesACharge ») : accès sans type de calcul pour le parcours par questions (J32) ; un nom inconnu est ignoré.</summary>
    public string TitulaireCode
    {
        get => _titulaire.ToString();
        set
        {
            if (Enum.TryParse<TitulaireLmnp>(value, out var titulaire) && Enum.IsDefined(titulaire))
            {
                Titulaire = titulaire;
            }
        }
    }

    public ChampLmnp DateAcquisition { get; }

    /// <summary>Frais d'acquisition du bien (option de traitement choisie une fois pour tous les biens dans le module).</summary>
    public ChampLmnp FraisAcquisition { get; }

    public ChampLmnp DebutLocation { get; }

    public ChampLmnp FinLocation { get; }

    /// <summary>Case « non loué sur tout l'exercice » : aucun jour de location (cessation de la location).</summary>
    public bool NonLoueSurExercice
    {
        get => _nonLoueSurExercice;
        set
        {
            if (Definir(ref _nonLoueSurExercice, value, nameof(NonLoueSurExercice)))
            {
                ActualiserCasParticuliers();
            }
        }
    }

    /// <summary>
    /// Zone repliable « Cas particuliers » du bien (J23c, D45), liée en TwoWay à un Expander : repliée par défaut, dépliée d'elle-même dès qu'une valeur y est saisie ou chargée (date de cession,
    /// non loué sur tout l'exercice, valeur locative, date de sortie d'une immobilisation), repliable par l'utilisateur. Réglage d'affichage : jamais enregistré, ne signale aucune modification.
    /// </summary>
    public bool CasParticuliersOuverts
    {
        get => _casParticuliersOuverts;
        set
        {
            if (_casParticuliersOuverts != value)
            {
                _casParticuliersOuverts = value;
                Notifier(nameof(CasParticuliersOuverts));
            }
        }
    }

    /// <summary>Nombre de valeurs présentes dans la zone des cas particuliers.</summary>
    public int NombreCasParticuliers =>
        (DateCession.EstVide ? 0 : 1) + (_nonLoueSurExercice ? 1 : 0) + (ValeurLocative.EstVide ? 0 : 1) + Immobilisations.Count(i => !i.Sortie.EstVide);

    /// <summary>En-tête de la zone : « Cas particuliers », suivi du nombre de valeurs présentes (« 2 renseignés »).</summary>
    public string EnTeteCasParticuliers => EnTete(NombreCasParticuliers);

    internal static string EnTete(int nombre) =>
        nombre == 0
            ? "Cas particuliers"
            : "Cas particuliers (" + nombre.ToString(System.Globalization.CultureInfo.InvariantCulture) + (nombre == 1 ? " renseigné)" : " renseignés)");

    private void ActualiserCasParticuliers()
    {
        Notifier(nameof(NombreCasParticuliers));
        Notifier(nameof(EnTeteCasParticuliers));
        Notifier(nameof(ACessionSaisie));
        Notifier(nameof(MentionCessionHorsPerimetre));
        if (NombreCasParticuliers > 0)
        {
            CasParticuliersOuverts = true;
        }
    }

    /// <summary>Une date de cession valide est saisie pour ce bien (affichage de <see cref="MentionCessionHorsPerimetre"/> dans la zone des cas particuliers).</summary>
    public bool ACessionSaisie => DateCession.Date is not null;

    /// <summary>Message de cession hors périmètre (V128) du bien : non vide dès qu'une date de cession est saisie ; vide sinon. Même texte que <see cref="ModuleLmnp.MentionCessionHorsPerimetre"/>.</summary>
    public string MentionCessionHorsPerimetre => ACessionSaisie ? ModuleLmnp.TexteCessionHorsPerimetre : string.Empty;

    public ChampLmnp DateCession { get; }

    /// <summary>Loyers acquis de l'exercice (recettes).</summary>
    public ChampLmnp Loyers { get; }

    /// <summary>Valeur locative de l'occupation privée du bien par le loueur (comprise dans les recettes, exclue du loyer acquis de la limite).</summary>
    public ChampLmnp ValeurLocative { get; }

    /// <summary>
    /// Cumul des amortissements du comptable au 31/12/N-1 : champ facultatif de <b>contrôle</b> (J23b), jamais utilisé dans le calcul ; le module affiche l'écart avec le cumul calculé.
    /// </summary>
    public ChampLmnp CumulComptable { get; }

    public ObservableCollection<ImmobilisationSaisie> Immobilisations { get; }

    /// <summary>
    /// Note du bloc Immobilisations (J23b) : TVA dans la valeur d'origine (V118, BOI-BIC-AMT-10-30-30-10 § 20, 60, 90) et bien possédé avant sa mise en location (V131, § 480 à 500). Texte d'information, aucun calcul.
    /// </summary>
    public string NoteImmobilisations =>
        "La valeur d'origine comprend la TVA, sauf la part que vous avez le droit de déduire (BOI-BIC-AMT-10-30-30-10 § 20, 60, 90). " +
        "Si vous possédiez le logement avant de le louer en meublé : saisir la valeur réelle à la date d'inscription à l'actif, ventilée entre terrain et construction à cette date " +
        "(BOI-BIC-AMT-10-30-30-10 § 480 à 500 ; cas V131), et non la valeur nette comptable (VNC).";

    /// <summary>V130 : une immobilisation ne peut pas être mise en service le jour de la cession du bien ni après (la veille est admise).</summary>
    private string? ControleMiseEnService(DateOnly miseEnService) =>
        DateCession.Date is { } cession && miseEnService >= cession
            ? "La mise en service doit être antérieure à la date de cession du logement (" + cession.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture) + ")."
            : null;

    private void RevaliderMisesEnService()
    {
        foreach (var i in Immobilisations)
        {
            i.MiseEnService.Revalider();
        }
    }

    /// <summary>Immobilisation nommée dans un message d'erreur : son rang et, s'il est saisi, son libellé (« Immobilisation 2 « Constructions » »).</summary>
    private static string NomImmobilisation(int rang, ImmobilisationSaisie immobilisation)
    {
        var libelle = immobilisation.Libelle.Texte.Trim();
        var base_ = $"Immobilisation {rang + 1}";
        return libelle.Length == 0 ? base_ : $"{base_} « {libelle} »";
    }

    public ObservableCollection<ChargeSaisie> Charges { get; }

    /// <summary>Vrai tant que le logement n'a aucune immobilisation (J46, C6).</summary>
    public bool AucuneImmobilisation => Immobilisations.Count == 0;

    /// <summary>Vrai tant que le logement n'a aucune charge (J46, C6).</summary>
    public bool AucuneCharge => Charges.Count == 0;

    /// <summary>Vrai tant que le logement n'a aucun stock différé (J46, C6).</summary>
    public bool AucunDiffere => Differes.Count == 0;

    /// <summary>Texte de l'état vide des immobilisations.</summary>
    public string TexteAucuneImmobilisation => TextesEtatsVidesLmnp.AucuneImmobilisation;

    /// <summary>Texte de l'état vide des charges.</summary>
    public string TexteAucuneCharge => TextesEtatsVidesLmnp.AucuneCharge;

    /// <summary>Texte de l'état vide des stocks différés.</summary>
    public string TexteAucunDiffere => TextesEtatsVidesLmnp.AucunDiffere;

    /// <summary>Stock d'amortissements différés repris au début de l'exercice, par année d'origine.</summary>
    public ObservableCollection<DiffereSaisie> Differes { get; }

    public ImmobilisationSaisie AjouterImmobilisation()
    {
        var immobilisation = new ImmobilisationSaisie();
        Immobilisations.Add(immobilisation);
        return immobilisation;
    }

    /// <summary>Ajoute une immobilisation fabriquée par <see cref="ModuleLmnp.CreerImmobilisation"/> (import d'une liasse : créée seulement au clic sur « Appliquer »).</summary>
    internal void AjouterImmobilisationCreee(ImmobilisationSaisie immobilisation) => Immobilisations.Add(immobilisation);

    public bool SupprimerImmobilisation(ImmobilisationSaisie immobilisation) => Immobilisations.Remove(immobilisation);

    public ChargeSaisie AjouterCharge()
    {
        var charge = new ChargeSaisie();
        Charges.Add(charge);
        return charge;
    }

    public bool SupprimerCharge(ChargeSaisie charge) => Charges.Remove(charge);

    public DiffereSaisie AjouterDiffere()
    {
        var differe = new DiffereSaisie(_exercice - 1);
        Differes.Add(differe);
        return differe;
    }

    public bool SupprimerDiffere(DiffereSaisie differe) => Differes.Remove(differe);

    internal override IEnumerable<(string Contexte, ChampLmnp Champ)> Champs =>
        new (string, ChampLmnp)[]
        {
            ("Libellé", Libelle), ("Date d'acquisition", DateAcquisition), ("Frais d'acquisition", FraisAcquisition), ("Début de location", DebutLocation), ("Fin de location", FinLocation),
            ("Date de cession", DateCession), ("Loyers de l'année", Loyers), ("Valeur locative", ValeurLocative),
            ("Cumul du comptable", CumulComptable),
        }
        .Concat(Immobilisations.SelectMany((e, i) => e.Champs.Select(c => ($"{NomImmobilisation(i, e)} — {c.Contexte}", c.Champ))))
        .Concat(Sous("Charge", Charges))
        .Concat(Sous("Différé repris", Differes));
}
