using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>
/// Ligne de trace d'un calcul : libellé, base, taux, montant, référence. Taux nul pour une ligne sans taux.
/// <c>Code</c> : identifiant stable de la ligne (voir <see cref="CodesTrace"/>), indépendant du libellé, pour que les tests
/// et les consommateurs n'en dépendent pas ; vide tant qu'un calcul ne le renseigne pas.
/// </summary>
public sealed record LigneTrace(string Libelle, decimal Base, decimal Taux, decimal Montant, string Reference, string Code = "");

/// <summary>Résultat du barème pour un revenu par part.</summary>
/// <param name="ImpotParPart">Impôt par part, NON arrondi.</param>
/// <param name="ImpotArrondiFoyerUnePart">Cotisation arrondie (CGI art. 1657, 1) pour un foyer d'une seule part ; pour plusieurs parts, utiliser <see cref="Bareme.ArrondirImpot"/> après multiplication.</param>
/// <param name="Trace">Trace ordonnée : une ligne par tranche atteinte, puis la ligne d'arrondi.</param>
public sealed record ResultatBareme(decimal ImpotParPart, decimal ImpotArrondiFoyerUnePart, IReadOnlyList<LigneTrace> Trace);

/// <summary>Résultat du barème pour un foyer de plusieurs parts, calculé sans division du revenu.</summary>
/// <param name="ImpotFoyer">Impôt du foyer, NON arrondi, exact.</param>
/// <param name="Trace">Une ligne par tranche atteinte (bases mises à l'échelle du nombre de parts) ; aucun arrondi.</param>
public sealed record ResultatBaremeFoyer(decimal ImpotFoyer, IReadOnlyList<LigneTrace> Trace);
