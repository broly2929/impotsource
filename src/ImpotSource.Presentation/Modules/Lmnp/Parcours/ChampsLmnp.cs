using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Lmnp.Parcours;

/// <summary>Base des adaptateurs (J32) : un champ vu par le parcours, qui lit et écrit les champs du module ou de l'impôt sans rien valider ni calculer lui-même.</summary>
internal abstract class ChampLmnpBase(string code, string libelle) : IChampParcours
{
    public string Code => code;

    public virtual string Libelle => libelle;

    public abstract string Texte { get; set; }

    public virtual bool EstVide => ValidationSaisie.Normaliser(Texte).Length == 0;

    public virtual bool Coche => false;

    public virtual decimal? Valeur => null;

    public virtual string? Erreur => null;

    public virtual string ValeurChoix => Texte;

    public virtual bool AfficheCode => false;

    public virtual bool EnLectureSeule => false;

    /// <summary>Marque « importé, à vérifier » (J37) : portée par le champ réel du module, jamais par l'adaptateur.</summary>
    public virtual bool AVerifier => false;

    public virtual string LibelleAVerifier => string.Empty;
}

/// <summary>Champ d'un élément de la saisie du module (un <see cref="ChampLmnp"/>), ou vide si l'élément n'existe pas.</summary>
internal sealed class ChampElement(string code, string libelle, Func<ChampLmnp?> champ) : ChampLmnpBase(code, libelle)
{
    public override string Texte
    {
        get => champ()?.Texte ?? string.Empty;
        set
        {
            if (champ() is { } c)
            {
                c.Texte = value;
            }
        }
    }

    public override bool EstVide => champ()?.EstVide ?? true;

    public override decimal? Valeur => champ() is { } c ? c.Montant ?? (c.Entier is { } e ? e : null) : null;

    public override string? Erreur => champ()?.Erreur;

    public override bool AVerifier => champ()?.AVerifier ?? false;

    public override string LibelleAVerifier => champ()?.LibelleAVerifier ?? string.Empty;
}

/// <summary>Nature (ou titulaire) d'un élément, par son nom : liste de choix. La nature d'une charge a toujours une valeur par défaut : elle ne compte pas comme une saisie (<paramref name="compteCommeSaisie"/> faux) dans les listes de confirmation.</summary>
internal sealed class ChampNomElement(string code, string libelle, Func<string?> lire, Action<string> ecrire, bool compteCommeSaisie = true) : ChampLmnpBase(code, libelle)
{
    public override string Texte
    {
        get => lire() ?? string.Empty;
        set => ecrire(value);
    }

    public override bool EstVide => !compteCommeSaisie || lire() is null;
}

/// <summary>Case cochée du module (choix « recettes soumises aux cotisations sociales » d'un titulaire).</summary>
internal sealed class ChampCaseModule(string code, string libelle, Func<bool> lire, Action<bool> ecrire) : ChampLmnpBase(code, libelle)
{
    private const string Oui = "oui";

    public override string Texte
    {
        get => lire() ? Oui : string.Empty;
        set => ecrire(string.Equals(ValidationSaisie.Normaliser(value), Oui, StringComparison.OrdinalIgnoreCase));
    }

    public override bool Coche => lire();

    public override bool EstVide => !lire();

    public override decimal? Valeur => lire() ? decimal.One : null;
}

/// <summary>Champ qui ne fait que porter un état déduit de la saisie (régime, bilan, cas particuliers, option des frais) : jamais « rempli » pour l'affichage des questions masquées.</summary>
internal sealed class ChampEtat(string code, string libelle, Func<string> lire, Action<string> ecrire) : ChampLmnpBase(code, libelle)
{
    public override string Texte
    {
        get => lire();
        set => ecrire(value);
    }

    public override bool EstVide => true;
}

/// <summary>Case de l'impôt de la colonne d'une personne ; en lecture seule quand la colonne mêle des cases du régime simplifié et du réel (rien n'est écrit ni effacé) ; « masquée » (vue comme vide) pour une case du réel d'une personne qui a des logements : c'est la sortie de la reprise du module, pas une réponse.</summary>
internal sealed class ChampIr(IChampParcours interne, Func<bool> lectureSeule, Func<bool> masquee) : ChampLmnpBase(interne.Code, interne.Libelle)
{
    public override string Texte
    {
        get => interne.Texte;
        set
        {
            if (!lectureSeule())
            {
                interne.Texte = value;
            }
        }
    }

    public override bool EstVide => masquee() || interne.EstVide;

    public override decimal? Valeur => interne.Valeur;

    public override string? Erreur => interne.Erreur;

    public override bool AfficheCode => interne.AfficheCode;

    public override bool EnLectureSeule => lectureSeule();
}

/// <summary>Déficit antérieur d'une case 5GA à 5GJ : dans le module dès qu'il a un logement (la reprise les recopie), sinon dans la case de l'impôt ; lu aux deux endroits.</summary>
internal sealed class ChampDeficit(SaisieLmnp saisie, int rang, IChampParcours cible) : ChampLmnpBase(cible.Code, cible.Libelle)
{
    private DeficitSaisie Deficit => saisie.Module.Deficits[rang];

    public override string Texte
    {
        get => Deficit.Montant.EstVide ? cible.Texte : Deficit.Montant.Texte;
        set
        {
            if (saisie.Module.Biens.Count > 0)
            {
                Deficit.Montant.Texte = value;
                if (ValidationSaisie.Normaliser(value).Length == 0)
                {
                    cible.Texte = string.Empty;
                }
            }
            else
            {
                cible.Texte = value;
            }
        }
    }

    public override bool EstVide => Deficit.Montant.EstVide && cible.EstVide;

    public override decimal? Valeur => Deficit.Montant.EstVide ? cible.Valeur : Deficit.Montant.Entier;

    public override string? Erreur => Deficit.Montant.Erreur ?? cible.Erreur;

    public override bool AfficheCode => true;
}

/// <summary>Régime d'une personne (aucun, micro, réel, réel déjà calculé) : déduit des logements et des cases, jamais écrit directement ; le changement efface les cases de l'ancien régime après confirmation.</summary>
internal sealed class ChampRegime(SaisieLmnp saisie, ColonneLmnp colonne) : ChampLmnpBase("regime." + colonne.Nom, colonne.Nom)
{
    public override string Texte
    {
        get => saisie.Regime(colonne);
        set => saisie.ChangerRegime(colonne, value);
    }

    public override bool EstVide => true;
}
