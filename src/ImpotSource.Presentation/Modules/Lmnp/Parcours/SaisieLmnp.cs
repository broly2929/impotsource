using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Lmnp.Parcours;

/// <summary>Colonne de la déclaration d'une personne (N : vous, O : conjoint ou partenaire, P : personnes à charge) : titulaire du module et cases de l'impôt du régime simplifié et du réel déjà calculé.</summary>
internal sealed record ColonneLmnp(string Nom, string Titulaire, string I, string G, string H, string J, string K, string L, string A, string M, string Y, string We)
{
    internal static ColonneLmnp N { get; } = new("N", "Declarant1", "5NI", "5NG", "5NH", "5NJ", "5NK", "5NL", "5NA", "5NM", "5NY", "5WE");

    internal static ColonneLmnp O { get; } = new("O", "Declarant2", "5OI", "5OG", "5OH", "5OJ", "5OK", "5OL", "5OA", "5OM", "5OY", "5XE");

    internal static ColonneLmnp P { get; } = new("P", "PersonnesACharge", "5PI", "5PG", "5PH", "5PJ", "5PK", "5PL", "5PA", "5PM", "5PY", "5YE");

    internal static IReadOnlyList<ColonneLmnp> Toutes { get; } = [N, O, P];

    /// <summary>Cases du régime simplifié.</summary>
    internal IReadOnlyList<string> Micro => [I, G, H, J, K, L];

    /// <summary>Cases du régime réel déjà calculé.</summary>
    internal IReadOnlyList<string> Calcule => [A, M, Y, We];
}

/// <summary>Valeurs de la réponse « régime » d'une personne.</summary>
internal static class RegimeLmnp
{
    internal const string Aucun = "aucun";
    internal const string Micro = "micro";
    internal const string Reel = "reel";
    internal const string ReelCalcule = "reelCalcule";
}

/// <summary>
/// Saisie du module « Location meublée » et des cases de l'impôt sur le revenu vues par le parcours (D50, J32) : une seule saisie, celle de la vue experte. Les cases de l'impôt sont écrites au travers de l'interface neutre fournie par la
/// coquille. Le logement affiché est un état de l'écran (jamais enregistré). Aucun calcul : les adaptateurs lisent et écrivent le texte des champs, qui restent seuls juges de leur validité.
/// </summary>
public sealed class SaisieLmnp : ISaisieParcours
{
    internal const string LibelleAgencements = "Agencements et équipements";

    private static readonly (string Code, string Nom, string Nature)[] ChargesNommees =
    [
        ("interets", "Intérêts d'emprunt", "ChargesFinancieres"), ("taxe-fonciere", "Taxe foncière", "ImpotsTaxes"), ("copropriete", "Charges de copropriété", "AutresChargesExternes"),
        ("assurance", "Assurance propriétaire non occupant", "AutresChargesExternes"), ("entretien", "Entretien et réparations", "AutresChargesExternes"),
    ];

    private static readonly (string Nom, string Nature)[] FraisNommes = [("Comptabilité", "AutresChargesExternes")];

    internal static (string Nom, string Nature) Comptabilite => FraisNommes.First();

    private readonly Dictionary<string, IChampParcours> _parCode = new(StringComparer.Ordinal);
    private readonly List<IChampParcours> _champs = [];
    private readonly Dictionary<string, string> _regimes = new(StringComparer.Ordinal);
    private readonly ConditionalWeakTable<object, Dictionary<string, string>> _etats = [];
    private int _suspendu;
    private bool _enAttente;

    public SaisieLmnp(ModuleLmnp module, ISaisieParcours ir)
    {
        ArgumentNullException.ThrowIfNull(module);
        ArgumentNullException.ThrowIfNull(ir);
        Module = module;
        Ir = ir;
        Logement = module.Biens.FirstOrDefault();
        foreach (var colonne in ColonneLmnp.Toutes)
        {
            Ajouter(new ChampRegime(this, colonne));
            foreach (var code in colonne.Micro)
            {
                Ajouter(new ChampIr(ir[code], () => Mixte(colonne), () => false));
            }

            foreach (var code in colonne.Calcule)
            {
                Ajouter(new ChampIr(ir[code], () => Mixte(colonne), () => ABiens(colonne)));
            }

            var titulaire = Titulaire(colonne);
            Ajouter(new ChampCaseModule("titulaire." + colonne.Nom + ".cotisations", titulaire.Nom, () => titulaire.RecettesSoumisesCotisations, v => titulaire.RecettesSoumisesCotisations = v));
            Ajouter(new ChampFraisTitulaire(this, colonne));
            Ajouter(new ChampChargeNommee(this, "titulaire." + colonne.Nom + ".comptabilite", "Comptabilité", Comptabilite.Nom, Comptabilite.Nature, () => titulaire.ChargesNonAfferentes, titulaire.AjouterCharge));
        }

        foreach (var code in new[] { "5EY", "5FY", "5GY" })
        {
            Ajouter(ir[code]);
        }

        for (var i = 0; i < module.Deficits.Count; i++)
        {
            Ajouter(new ChampDeficit(this, i, ir[module.Deficits[i].Code]));
        }

        Ajouter(new ChampEtat("option-frais", "Option des frais d'acquisition", () => module.OptionFraisCode, v => module.OptionFraisCode = v));
        Ajouter(new ChampEtat("etat.cas-particuliers", "Cas particuliers", () => CasParticuliers() ? "oui" : Etat(module, "cas"), v => DefinirEtat(module, "cas", v)));
        AjouterChampsLogement();
        module.SaisieModifiee += (_, _) => Signaler();
        module.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ModuleLmnp.EstVide))
            {
                Signaler();
            }
        };
        ir.SaisieModifiee += (_, _) => Signaler();
    }

    public event EventHandler? SaisieModifiee;

    internal ModuleLmnp Module { get; }

    internal ISaisieParcours Ir { get; }

    /// <summary>Logement affiché (sélecteur) ; nul sans logement.</summary>
    internal BienSaisie? Logement { get; set; }

    /// <summary>Confirmation fournie par le parcours (refus par défaut).</summary>
    internal Func<IReadOnlyList<ChangementCaseIr>, bool> Confirmer { get; set; } = _ => false;

    public IChampParcours this[string code] => _parCode.TryGetValue(code, out var champ) ? champ : throw new ArgumentException("Champ inconnu : " + code, nameof(code));

    public IEnumerable<IChampParcours> ChampsParcours => _champs;

    public bool EstCouple => Ir.EstCouple;

    public IDisposable GrouperModifications()
    {
        _suspendu++;
        return new Regroupement(this, Module.GrouperModifications(), Ir.GrouperModifications());
    }

    internal TitulaireSaisie Titulaire(ColonneLmnp colonne) => Module.Titulaires.First(t => t.Code == colonne.Titulaire);

    private void Ajouter(IChampParcours champ)
    {
        _parCode.Add(champ.Code, champ);
        _champs.Add(champ);
    }

    private void AjouterChampsLogement()
    {
        ChampElement Champ(string code, string libelle, Func<BienSaisie, ChampLmnp> champ) => new(code, libelle, () => Logement is { } b ? champ(b) : null);
        Ajouter(Champ("logement.libelle", "Libellé du logement", b => b.Libelle));
        Ajouter(Champ("logement.loyers", "Loyers", b => b.Loyers));
        Ajouter(new ChampNomElement("logement.titulaire", "Titulaire", () => Logement?.TitulaireCode, v => Logement?.TitulaireCode = v));
        Ajouter(Champ("logement.debut", "Début de la période de location", b => b.DebutLocation));
        Ajouter(Champ("logement.fin", "Fin de la période de location", b => b.FinLocation));
        Ajouter(Champ("logement.acquisition", "Date d'acquisition", b => b.DateAcquisition));
        Ajouter(Champ("logement.frais", "Frais d'acquisition", b => b.FraisAcquisition));
        Ajouter(Champ("logement.cession", "Date de cession", b => b.DateCession));
        Ajouter(Champ("logement.cumul", "Cumul des amortissements du comptable", b => b.CumulComptable));
        Ajouter(new ChampEtat("logement.bilan", "Bilan du comptable", () => Logement is { } b ? (b.CumulComptable.EstVide ? Etat(b, "bilan", "non") : "oui") : "non", v =>
        {
            if (Logement is { } b)
            {
                DefinirEtat(b, "bilan", v);
            }
        }));
        foreach (var (code, nom, nature) in ChargesNommees)
        {
            Ajouter(new ChampChargeNommee(this, "logement.charge." + code, nom, nom, nature, () => Logement?.Charges, () => Logement?.AjouterCharge()));
        }

        Ajouter(new ChampPorteGroupe(this, "logement.autres-charges", "Autres charges du logement", new SourceChargesLogement(this), () => Logement, "charges"));
        Ajouter(new ChampPorteGroupe(this, "logement.differes", "Amortissements mis de côté du logement", new SourceDifferesLogement(this), () => Logement, "differes"));
        foreach (var (role, nature, seconde, creation) in new[]
        {
            ("terrain", "Terrain", false, "Terrain"), ("construction", "Construction", false, "Gros œuvre"), ("agencements", "AgencementsTravaux", false, LibelleAgencements), ("mobilier", "Mobilier", false, "Mobilier"),
            ("travaux", "AgencementsTravaux", true, "Travaux"),
        })
        {
            foreach (var part in new[] { PartImmobilisation.Valeur, PartImmobilisation.Duree, PartImmobilisation.MiseEnService })
            {
                if (part == PartImmobilisation.Duree && role == "terrain")
                {
                    continue;
                }

                var suffixe = part switch { PartImmobilisation.Valeur => "valeur", PartImmobilisation.Duree => "duree", _ => "mise-en-service" };
                Ajouter(new ChampImmobilisation(this, "logement." + role + "." + suffixe, role, nature, seconde, creation, part));
            }
        }

        Ajouter(new ChampImmobilisation(this, "logement.construction.valeur.bilan", "construction", "Construction", false, "Constructions", PartImmobilisation.Valeur));
        Ajouter(new ChampMiseEnServiceOrigine(this, "logement.mise-en-service"));
    }

    // --- Régimes ---------------------------------------------------------------------------------------------------------------------------------------------

    internal bool ABiens(ColonneLmnp colonne) => Module.Biens.Any(b => b.TitulaireCode == colonne.Titulaire);

    internal IReadOnlyList<string> CasesRemplies(IEnumerable<string> codes) => [.. codes.Where(c => !Ir[c].EstVide)];

    /// <summary>
    /// Vrai si la colonne a des cases du régime simplifié et, à la fois, des cases du réel déjà calculé ou un logement. Les cases du réel d'une personne qui a des logements sont la sortie de la reprise du module : elles ne rendent pas la colonne mixte.
    /// </summary>
    internal bool Mixte(ColonneLmnp colonne) => CasesRemplies(colonne.Micro).Count > 0 && (CasesRemplies(colonne.Calcule).Count > 0 || ABiens(colonne));

    /// <summary>Régime de la colonne : un logement au nom de la personne (réel), sinon une case du régime simplifié (micro), sinon une case du réel déjà calculé ; sinon l'état de la session ; vide si la colonne est mixte.</summary>
    internal string Regime(ColonneLmnp colonne)
    {
        if (Mixte(colonne))
        {
            return string.Empty;
        }

        if (ABiens(colonne))
        {
            return RegimeLmnp.Reel;
        }

        if (CasesRemplies(colonne.Micro).Count > 0)
        {
            return RegimeLmnp.Micro;
        }

        if (CasesRemplies(colonne.Calcule).Count > 0)
        {
            return RegimeLmnp.ReelCalcule;
        }

        return _regimes.TryGetValue(colonne.Nom, out var session) ? session : RegimeLmnp.Aucun;
    }

    internal void ChangerRegime(ColonneLmnp colonne, string valeur)
    {
        var courant = Regime(colonne);
        if (courant.Length == 0 || valeur is not (RegimeLmnp.Aucun or RegimeLmnp.Micro or RegimeLmnp.Reel or RegimeLmnp.ReelCalcule) || string.Equals(valeur, courant, StringComparison.Ordinal))
        {
            return;
        }

        if (ABiens(colonne))
        {
            // Les logements ne sont jamais supprimés par cette question.
            return;
        }

        var autresRegimes = ColonneLmnp.Toutes.Where(c => c != colonne).Select(Regime).ToList();
        if ((valeur == RegimeLmnp.Reel && autresRegimes.Contains(RegimeLmnp.ReelCalcule)) || (valeur == RegimeLmnp.ReelCalcule && autresRegimes.Contains(RegimeLmnp.Reel)))
        {
            // « réel » et « réel déjà calculé » s'excluent d'une personne à l'autre, aussi par l'API de la question.
            return;
        }

        var anciennes = CasesRemplies(courant == RegimeLmnp.Micro ? colonne.Micro : courant == RegimeLmnp.ReelCalcule ? colonne.Calcule : []);
        if (anciennes.Count > 0)
        {
            var changements = anciennes.Select(c => new ChangementCaseIr(c, Ir[c].Libelle, ValidationSaisie.Normaliser(Ir[c].Texte), string.Empty)).ToList();
            if (!Confirmer(changements))
            {
                return;
            }

            using (GrouperModifications())
            {
                // Le nouveau régime est posé avant l'effacement : la vue ne reçoit jamais l'état « aucun » intermédiaire.
                _regimes[colonne.Nom] = valeur;
                foreach (var c in anciennes)
                {
                    Ir[c].Texte = string.Empty;
                }
            }

            Signaler();
            return;
        }

        _regimes[colonne.Nom] = valeur;
        Signaler();
    }

    // --- États de session (jamais enregistrés) ---------------------------------------------------------------------------------------------------------------

    internal string Etat(object cle, string nom, string defaut = "") => _etats.TryGetValue(cle, out var etats) && etats.TryGetValue(nom, out var valeur) ? valeur : defaut;

    internal void DefinirEtat(object cle, string nom, string valeur)
    {
        _etats.GetOrCreateValue(cle)[nom] = valeur;
        Signaler();
    }

    /// <summary>Oui si une date de cession, un amortissement différé ou un déficit antérieur est renseigné.</summary>
    internal bool CasParticuliers() =>
        Module.Biens.Any(b => !b.DateCession.EstVide || b.Differes.Count > 0) || Module.Deficits.Any(d => !Ir[d.Code].EstVide || !d.Montant.EstVide);

    // --- Charges, immobilisations ------------------------------------------------------------------------------------------------------------------------------

    /// <summary>Charges non rattachées à une question nommée (la première charge au libellé et à la nature exacts d'une question lui revient) : montrées dans le groupe « autres charges ».</summary>
    internal static IReadOnlyList<ChargeSaisie> AutresCharges(IEnumerable<ChargeSaisie> charges, bool frais = false)
    {
        var liste = charges.ToList();
        var prises = (frais ? FraisNommes.AsEnumerable() : ChargesNommees.Select(c => (c.Nom, c.Nature))).Select(n => liste.FirstOrDefault(c => string.Equals(c.Libelle.Texte, n.Nom, StringComparison.Ordinal) && c.NatureCode == n.Nature)).Where(c => c is not null).ToList();
        return [.. liste.Where(c => !prises.Contains(c))];
    }

    internal static ChargeSaisie? ChargeNommee(IEnumerable<ChargeSaisie>? charges, string nom, string nature) =>
        charges?.FirstOrDefault(c => string.Equals(c.Libelle.Texte, nom, StringComparison.Ordinal) && c.NatureCode == nature);

    internal ImmobilisationSaisie? Immobilisation(string nature, bool seconde) =>
        Logement?.Immobilisations.Where(i => i.NatureCode == nature).Skip(seconde ? 1 : 0).FirstOrDefault();

    /// <summary>Immobilisations d'origine dont la date de mise en service est recopiée par une seule question : terrain, construction et premier agencement.</summary>
    internal IReadOnlyList<ImmobilisationSaisie> Origines() =>
        [.. new[] { "Terrain", "Construction", "AgencementsTravaux" }.Select(n => Immobilisation(n, false)).Where(i => i is not null).Select(i => i!)];

    internal ImmobilisationSaisie CreerImmobilisation(BienSaisie bien, string nature, bool seconde, string libelle)
    {
        using (Module.GrouperModifications())
        {
            ImmobilisationSaisie? creee = null;
            while (bien.Immobilisations.Count(i => i.NatureCode == nature) <= (seconde ? 1 : 0))
            {
                var premiere = bien.Immobilisations.All(i => i.NatureCode != nature);
                creee = bien.AjouterImmobilisation();
                creee.NatureCode = nature;
                creee.Libelle.Texte = seconde && premiere ? LibelleAgencements : libelle;
                if (nature != "Mobilier" && !(seconde && !premiere) && Etat(bien, "date") is { Length: > 0 } date)
                {
                    creee.MiseEnService.Texte = date;
                }
            }

            return creee!;
        }
    }

    internal void RetirerSiVide(BienSaisie bien, ImmobilisationSaisie immobilisation)
    {
        if (immobilisation.Valeur.EstVide && immobilisation.DureeAnnees.EstVide && immobilisation.MiseEnService.EstVide && immobilisation.Sortie.EstVide)
        {
            bien.SupprimerImmobilisation(immobilisation);
        }
    }

    // --- Signal de modification ----------------------------------------------------------------------------------------------------------------------------------

    internal void Signaler()
    {
        Reconcilier();
        if (_suspendu > 0)
        {
            _enAttente = true;
            return;
        }

        SaisieModifiee?.Invoke(this, EventArgs.Empty);
    }

    private void Reconcilier()
    {
        if (Logement is null || !Module.Biens.Contains(Logement))
        {
            Logement = Module.Biens.FirstOrDefault();
        }
    }

    private void FinRegroupement()
    {
        _suspendu--;
        if (_suspendu == 0 && _enAttente)
        {
            _enAttente = false;
            Reconcilier();
            SaisieModifiee?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class Regroupement(SaisieLmnp saisie, IDisposable module, IDisposable ir) : IDisposable
    {
        private bool _termine;

        public void Dispose()
        {
            if (_termine)
            {
                return;
            }

            _termine = true;
            module.Dispose();
            ir.Dispose();
            saisie.FinRegroupement();
        }
    }
}
