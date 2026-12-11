using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Lmnp.Parcours;

/// <summary>Charge à nom et nature fixés (une question nommée) d'une liste du module : créée à la première valeur, supprimée après confirmation par une réponse vide.</summary>
internal sealed class ChampChargeNommee(SaisieLmnp saisie, string code, string libelle, string nom, string nature, Func<ObservableCollection<ChargeSaisie>?> liste, Func<ChargeSaisie?> ajouter) : ChampLmnpBase(code, libelle)
{
    private ChargeSaisie? Charge => SaisieLmnp.ChargeNommee(liste(), nom, nature);

    public override string Texte
    {
        get => Charge?.Montant.Texte ?? string.Empty;
        set
        {
            var charge = Charge;
            if (ValidationSaisie.Normaliser(value).Length == 0)
            {
                if (charge is null)
                {
                    return;
                }

                if (!charge.Montant.EstVide && !saisie.Confirmer([new ChangementCaseIr(Code, Libelle, ValidationSaisie.Normaliser(charge.Montant.Texte), string.Empty)]))
                {
                    return;
                }

                liste()?.Remove(charge);
                return;
            }

            if (charge is null)
            {
                using (saisie.Module.GrouperModifications())
                {
                    charge = ajouter();
                    if (charge is null)
                    {
                        return;
                    }

                    charge.Libelle.Texte = nom;
                    charge.NatureCode = nature;
                }
            }

            charge.Montant.Texte = value;
        }
    }

    public override bool EstVide => Charge?.Montant.EstVide ?? true;

    public override decimal? Valeur => Charge?.Montant.Montant;

    public override string? Erreur => Charge?.Montant.Erreur;
}

/// <summary>Porte « des frais de l'activité » d'une personne : oui s'il y a des charges non afférentes ; vidée (après confirmation de la porte), elle les supprime toutes.</summary>
internal sealed class ChampFraisTitulaire(SaisieLmnp saisie, ColonneLmnp colonne) : ChampLmnpBase("titulaire." + colonne.Nom + ".frais", "Frais de l'activité")
{
    private ObservableCollection<ChargeSaisie> Charges => saisie.Titulaire(colonne).ChargesNonAfferentes;

    public override string Texte
    {
        get => string.Join(" ; ", Charges.Select(c => c.Libelle.Texte + " : " + ValidationSaisie.Normaliser(c.Montant.Texte)));
        set
        {
            if (ValidationSaisie.Normaliser(value).Length == 0)
            {
                Charges.Clear();
            }
        }
    }

    public override bool EstVide => Charges.Count == 0;
}

internal enum PartImmobilisation
{
    Valeur,
    Duree,
    MiseEnService,
}

/// <summary>Valeur, durée ou date de mise en service de l'immobilisation d'une nature (la première, ou la seconde pour les travaux) du logement affiché : créée à la première valeur avec son libellé, retirée quand tout est vide.</summary>
internal sealed class ChampImmobilisation(SaisieLmnp saisie, string code, string libelle, string nature, bool seconde, string creation, PartImmobilisation part) : ChampLmnpBase(code, libelle)
{
    private ImmobilisationSaisie? Cible => saisie.Immobilisation(nature, seconde);

    private ChampLmnp Champ(ImmobilisationSaisie i) => part switch
    {
        PartImmobilisation.Valeur => i.Valeur,
        PartImmobilisation.Duree => i.DureeAnnees,
        _ => i.MiseEnService,
    };

    public override string Texte
    {
        get => Cible is { } i ? Champ(i).Texte : string.Empty;
        set
        {
            if (saisie.Logement is not { } bien)
            {
                return;
            }

            if (ValidationSaisie.Normaliser(value).Length == 0)
            {
                if (Cible is { } existante)
                {
                    Champ(existante).Texte = string.Empty;
                    saisie.RetirerSiVide(bien, existante);
                }

                return;
            }

            Champ(Cible ?? saisie.CreerImmobilisation(bien, nature, seconde, creation)).Texte = value;
        }
    }

    public override bool EstVide => Cible is not { } i || Champ(i).EstVide;

    public override decimal? Valeur => Cible is { } i ? Champ(i).Montant ?? (Champ(i).Entier is { } e ? e : null) : null;

    public override string? Erreur => Cible is { } i ? Champ(i).Erreur : null;

    public override bool AVerifier => Cible is { } i && Champ(i).AVerifier;

    public override string LibelleAVerifier => Cible is { } i ? Champ(i).LibelleAVerifier : string.Empty;
}

/// <summary>Date de mise en service d'origine du logement : recopiée dans le terrain, la construction et le premier agencement ; en lecture seule si leurs dates diffèrent (rien n'est inventé ni écrasé).</summary>
internal sealed class ChampMiseEnServiceOrigine(SaisieLmnp saisie, string code) : ChampLmnpBase(code, "Date de mise en service d'origine")
{
    private IReadOnlyList<string> Dates => [.. saisie.Origines().Select(i => ValidationSaisie.Normaliser(i.MiseEnService.Texte)).Distinct(StringComparer.Ordinal)];

    public override bool EnLectureSeule => Dates.Count > 1;

    public override string Texte
    {
        get
        {
            var dates = Dates;
            if (dates.Count > 1)
            {
                return string.Empty;
            }

            return dates.Count == 1 ? saisie.Origines().First().MiseEnService.Texte : saisie.Logement is { } b ? saisie.Etat(b, "date") : string.Empty;
        }

        set
        {
            if (EnLectureSeule || saisie.Logement is not { } bien)
            {
                return;
            }

            saisie.DefinirEtat(bien, "date", value);
            using (saisie.Module.GrouperModifications())
            {
                foreach (var i in saisie.Origines())
                {
                    i.MiseEnService.Texte = value;
                }
            }
        }
    }

    public override string? Erreur => saisie.Origines().Select(i => i.MiseEnService.Erreur).FirstOrDefault(e => e is not null);
}

/// <summary>Porte d'un groupe répétable (autres charges, amortissements différés) : oui s'il y a des lignes ou si la session l'a dit ; « non » supprime les lignes après confirmation (ancienne vers nouvelle).</summary>
internal sealed class ChampPorteGroupe(SaisieLmnp saisie, string code, string libelle, ISourceGroupe source, Func<object?> cle, string nom) : ChampLmnpBase(code, libelle)
{
    private const string Oui = "oui";
    private const string Non = "non";

    public override string Texte
    {
        get => source.Elements.Count > 0 ? Oui : cle() is { } k ? saisie.Etat(k, nom) : string.Empty;
        set
        {
            if (value == Oui)
            {
                if (cle() is { } k)
                {
                    saisie.DefinirEtat(k, nom, Oui);
                }

                return;
            }

            if (value != Non)
            {
                return;
            }

            var elements = source.Elements.ToList();
            var changements = elements.SelectMany(e => source.Champs(e).Where(c => !c.EstVide).Select(c => new ChangementCaseIr(c.Code, c.Libelle, ValidationSaisie.Normaliser(c.Texte), string.Empty))).ToList();
            if (changements.Count > 0 && !saisie.Confirmer(changements))
            {
                return;
            }

            using (saisie.GrouperModifications())
            {
                foreach (var e in elements)
                {
                    source.Retirer(e);
                }
            }

            if (cle() is { } c)
            {
                saisie.DefinirEtat(c, nom, Non);
            }
        }
    }

    public override bool EstVide => source.Elements.Count == 0;
}

/// <summary>Charges du logement affiché qui ne répondent à aucune question nommée.</summary>
internal sealed class SourceChargesLogement(SaisieLmnp saisie) : ISourceGroupe
{
    public IReadOnlyList<object> Elements => saisie.Logement is { } b ? [.. SaisieLmnp.AutresCharges(b.Charges)] : [];

    public IReadOnlyList<IChampParcours> Champs(object element) => ChargesLigne.Champs((ChargeSaisie)element);

    public object? Ajouter() => saisie.Logement?.AjouterCharge();

    public bool Retirer(object element) => saisie.Logement is { } b && element is ChargeSaisie c && b.SupprimerCharge(c);
}

/// <summary>Charges non afférentes d'une personne qui ne sont pas les frais de comptabilité (question nommée).</summary>
internal sealed class SourceFraisTitulaire(SaisieLmnp saisie, ColonneLmnp colonne) : ISourceGroupe
{
    public IReadOnlyList<object> Elements => [.. SaisieLmnp.AutresCharges(saisie.Titulaire(colonne).ChargesNonAfferentes, frais: true)];

    public IReadOnlyList<IChampParcours> Champs(object element) => ChargesLigne.Champs((ChargeSaisie)element);

    public object? Ajouter() => saisie.Titulaire(colonne).AjouterCharge();

    public bool Retirer(object element) => element is ChargeSaisie c && saisie.Titulaire(colonne).SupprimerCharge(c);
}

internal static class ChargesLigne
{
    internal static IReadOnlyList<IChampParcours> Champs(ChargeSaisie charge) =>
    [
        new ChampElement("charge.libelle", "Nom de la charge", () => charge.Libelle),
        new ChampNomElement("charge.nature", "Ligne du compte de résultat", () => charge.NatureCode, v => charge.NatureCode = v, compteCommeSaisie: false),
        new ChampElement("charge.montant", "Montant de la charge", () => charge.Montant),
    ];
}

/// <summary>Amortissements mis de côté du logement affiché, par année d'origine.</summary>
internal sealed class SourceDifferesLogement(SaisieLmnp saisie) : ISourceGroupe
{
    public IReadOnlyList<object> Elements => saisie.Logement is { } b ? [.. b.Differes] : [];

    public IReadOnlyList<IChampParcours> Champs(object element)
    {
        var differe = (DiffereSaisie)element;
        return [new ChampElement("differe.annee", "Année d'origine", () => differe.AnneeOrigine), new ChampElement("differe.montant", "Montant mis de côté", () => differe.Montant)];
    }

    public object? Ajouter() => saisie.Logement?.AjouterDiffere();

    public bool Retirer(object element) => saisie.Logement is { } b && element is DiffereSaisie d && b.SupprimerDiffere(d);
}
