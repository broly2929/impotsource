namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Valeurs reprises du module Impôt sur le revenu par le module Taxe foncière (J27, D49) : revenu fiscal de référence et nombre de parts <b>calculés</b> par l'IR sur les revenus de l'année. Contrat neutre : le module
/// Taxe foncière ne connaît ni le module IR ni son ViewModel ; la coquille lui fournit une fonction qui rend ces valeurs, ou nul si l'IR n'a pas de résultat. Copie unique, au clic seulement.
/// </summary>
public sealed record ValeursIrPourTaxeFonciere(decimal Rfr, decimal Parts);
