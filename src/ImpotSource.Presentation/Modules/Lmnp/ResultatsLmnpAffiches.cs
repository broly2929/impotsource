using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>Liste immuable à égalité par valeur (éléments dans l'ordre) : les enregistrements d'affichage restent comparables malgré leurs listes.</summary>
public sealed class ListeAffichee<T>(IEnumerable<T> elements) : IReadOnlyList<T>, IEquatable<ListeAffichee<T>>
{
    private readonly T[] _elements = elements.ToArray();

    public int Count => _elements.Length;

    public T this[int index] => _elements[index];

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)_elements).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => _elements.GetEnumerator();

    public bool Equals(ListeAffichee<T>? other) => other is not null && _elements.SequenceEqual(other._elements);

    public override bool Equals(object? obj) => obj is ListeAffichee<T> autre && Equals(autre);

    public override int GetHashCode()
    {
        var h = new HashCode();
        foreach (var e in _elements)
        {
            h.Add(e);
        }

        return h.ToHashCode();
    }
}

/// <summary>Montant différé d'une année d'origine (montant formaté).</summary>
public sealed record OrigineAffichee(int Annee, string Montant);

/// <summary>Suivi des amortissements différés d'un bien (BOI-BIC-AMT-20-40-10-40 § 1) : stock de début, différé de l'année, imputé, éteint, stock de fin, avec le détail par année d'origine.</summary>
public sealed record SuiviDifferesAffiche(
    string StockDebut, string Differe, string Imputes, string Eteint, string StockFin,
    ListeAffichee<OrigineAffichee> OriginesDebut, ListeAffichee<OrigineAffichee> OriginesImputees, ListeAffichee<OrigineAffichee> OriginesEteintes, ListeAffichee<OrigineAffichee> OriginesFin,
    decimal StockFinBrut = 0m);

/// <summary>Résultat d'un bien (montants formatés) : recettes, charges, résultat comptable, dotation, limite de l'art. 39 C, déduit, différé, imputé, résultat fiscal, cumuls des amortissements pratiqués et admis.</summary>
public sealed record ResultatBienAffiche(
    string Identifiant, string Libelle, TitulaireLmnp Titulaire, string NomTitulaire, string Recettes, string Charges, string ResultatComptable, string Dotation, string Plafond,
    string DotationDeduite, string DiffereExercice, string TotalDifferesImputes, string ResultatFiscal, string CumulPratique, string CumulAdmis, int JoursLoues, bool EnCessationLocation,
    bool Cede, SuiviDifferesAffiche Suivi);

/// <summary>Résultat d'un titulaire (liasse 2033-B, montants formatés) : recettes, charges, dotation, résultat comptable, limite 39 C (globale), déduit, différé, imputé, résultat fiscal arrondi, case d'affectation.</summary>
public sealed record ResultatTitulaireAffiche(
    TitulaireLmnp Titulaire, string Nom, string Recettes, string Charges, string Dotation, string ResultatComptable, string Limite, string DotationDeduite, string Differe,
    string DifferesImputes, string Reintegration, string Deduction, string ResultatFiscal, string CaseAffectation, string MontantAffecte, bool Benefice, bool SoumisCotisationsSociales,
    bool RecettesAuDessusSeuil, decimal RecettesBrut = 0m, decimal ChargesBrut = 0m, decimal DotationBrut = 0m, decimal DotationDeduiteBrut = 0m, decimal LimiteBrut = 0m, decimal DiffereBrut = 0m,
    decimal DifferesImputesBrut = 0m, decimal MontantAffecteBrut = 0m);

/// <summary>Ligne du tableau des immobilisations et amortissements (2033-C) : brut et amortissements, début, mouvements et fin d'exercice.</summary>
public sealed record Ligne2033CAffichee(
    string Libelle, string BrutDebut, string Augmentations, string Diminutions, string BrutFin, string AmortDebut, string Dotations, string AmortDiminutions, string AmortFin);

/// <summary>
/// Contrôle du cumul des amortissements repris du comptable (J23b), pour un bien : cumul calculé au 31/12/N-1 (« Amort. début »), cumul saisi, écart (calculé − saisi), note éventuelle (vide si l'écart est nul).
/// Choix de présentation, sans effet de calcul.
/// </summary>
public sealed record ControleCumulAffiche(string Bien, string AmortDebutCalcule, string CumulComptable, string Ecart, string Note);

/// <summary>Stock différé repris d'un bien à l'exercice suivant, par année d'origine.</summary>
public sealed record StockBienAffiche(string Libelle, ListeAffichee<OrigineAffichee> Origines, string Total);

/// <summary>Déficit antérieur de l'exercice suivant (case 5GA à 5GJ, année d'origine décalée d'un an).</summary>
public sealed record DeficitAffiche(string Code, int AnneeOrigine, string Montant, decimal MontantBrut = 0m);

/// <summary>Reprise de l'exercice suivant : stocks différés par bien, déficits antérieurs de l'exercice N + 1, imputation et solde perdu.</summary>
public sealed record RepriseAffichee(
    int Exercice, ListeAffichee<StockBienAffiche> Stocks, ListeAffichee<DeficitAffiche> Deficits, string ResultatFoyer, string DeficitsImputes, string SoldePerdu, decimal DeficitsImputesBrut = 0m,
    decimal SoldePerduBrut = 0m);

/// <summary>Erreur de saisie : contexte (bien, élément, champ) et message en français.</summary>
public sealed record ErreurLmnp(string Contexte, string Message);
