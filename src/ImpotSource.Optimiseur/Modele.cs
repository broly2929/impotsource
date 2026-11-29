using System;
using System.Collections.Generic;
using ImpotSource.Core;

namespace ImpotSource.Optimiseur;

/// <summary>Résultat de la déclaration 2044 (revenus fonciers au régime réel) saisi par l'utilisateur ; le moteur ne calcule pas la 2044 (SPEC § 2).</summary>
/// <param name="Case4BA">4BA : bénéfice foncier.</param>
/// <param name="Case4BB">4BB : déficit imputable sur les seuls revenus fonciers.</param>
/// <param name="Case4BC">4BC : déficit imputable sur le revenu global.</param>
/// <param name="Case4BD">4BD : déficits antérieurs.</param>
public sealed record ResultatReel2044(decimal Case4BA = 0m, decimal Case4BB = 0m, decimal Case4BC = 0m, decimal Case4BD = 0m);

/// <summary>
/// Données que l'utilisateur fournit pour les leviers et que le moteur ne peut pas déduire de la situation saisie. Chaque champ absent (null) signifie « non fourni » :
/// le levier correspondant ne s'applique que si le foyer saisi ou ce champ porte la donnée.
/// </summary>
/// <param name="FraisReelsDeclarant1">Frais réels du déclarant 1 (1AK), pris en compte seulement si le foyer saisi n'en porte pas.</param>
/// <param name="FraisReelsDeclarant2">Frais réels du déclarant 2 (1BK), idem.</param>
/// <param name="RecettesMicroFoncier">Recettes du micro-foncier (4BE) à comparer au régime réel saisi (foyer ou <paramref name="ResultatReelFoncier"/>).</param>
/// <param name="ResultatReelFoncier">Résultat de la 2044 (4BA à 4BD) à comparer au micro-foncier saisi (foyer ou <paramref name="RecettesMicroFoncier"/>).</param>
public sealed record AlternativesSaisies(
    decimal? FraisReelsDeclarant1 = null, decimal? FraisReelsDeclarant2 = null, decimal? RecettesMicroFoncier = null, ResultatReel2044? ResultatReelFoncier = null);

/// <summary>Options des simulations d'effet marginal.</summary>
/// <param name="Pas">Pas, en euros entiers strictement positifs, entre deux points (500 par défaut) ; relevé si besoin pour ne pas dépasser <see cref="NombreMaximalDePoints"/> points.</param>
public sealed record OptionsEffetMarginal(decimal Pas = 500m)
{
    /// <summary>Nombre maximal de points d'un effet marginal.</summary>
    public const int NombreMaximalDePoints = 20;

    public decimal Pas { get; init => field = Verifier(value); } = Verifier(Pas);

    private static decimal Verifier(decimal pas)
    {
        if (pas <= 0m || pas != decimal.Truncate(pas))
        {
            throw new ArgumentOutOfRangeException(nameof(pas), pas, "Le pas doit être un nombre entier d'euros strictement positif.");
        }

        return pas;
    }
}

/// <summary>Entrée de l'optimiseur : situation saisie, données complémentaires pour les leviers, options.</summary>
/// <param name="Saisi">Foyer saisi (la situation saisie est une des variantes).</param>
/// <param name="Alternatives">Données complémentaires fournies pour les leviers.</param>
/// <param name="Options">Options de l'effet marginal ; null = valeurs par défaut.</param>
public sealed record EntreeOptimisation(Foyer Saisi, AlternativesSaisies Alternatives, OptionsEffetMarginal? Options);

/// <summary>
/// Une variante (ou un point d'effet marginal) calculée par le moteur. Si le moteur refuse la variante (exception de validation), <see cref="Calculable"/> est faux,
/// <see cref="MessageRefus"/> porte le message du moteur, les montants valent 0 et la trace est vide ; <see cref="Foyer"/> est null si le refus a lieu à la construction du foyer.
/// </summary>
/// <param name="Identifiant">Identifiant stable construit à partir des choix, par exemple « FR1:reels|FR2:forfait|2OP:oui|FONC:micro ».</param>
/// <param name="Description">Description neutre des choix.</param>
/// <param name="Foyer">Foyer de la variante.</param>
/// <param name="Calculable">Vrai si le moteur a calculé la variante.</param>
/// <param name="MessageRefus">Message du moteur si la variante est refusée.</param>
/// <param name="ImpotNet">Impôt net du moteur (<see cref="ResultatImpotFoyer.ImpotNet"/>) : négatif = restitution, avant seuil de mise en recouvrement.</param>
/// <param name="PrelevementsSociauxDus">Prélèvements sociaux dus après le seuil de mise en recouvrement (paramètre du moteur) (<see cref="ResultatRegularisation.PrelevementsSociauxDus"/>).</param>
/// <param name="TotalPaye">Impôt dû (<see cref="ResultatRegularisation.ImpotDu"/> : montant mis en recouvrement, ou opposé de la restitution ; hors avance 8EA, PAS et acomptes) + prélèvements sociaux dus.</param>
/// <param name="Rfr">Revenu fiscal de référence retenu par le moteur.</param>
/// <param name="TauxPasFoyer">Taux de prélèvement à la source du foyer, en pourcentage.</param>
/// <param name="Ecart">Total payé de la variante − total payé de la situation saisie.</param>
/// <param name="Trace">Trace du moteur : impôt, puis prélèvement à la source.</param>
/// <param name="EstSituationSaisie">Vrai pour la variante qui reproduit les choix du foyer saisi.</param>
public sealed record Variante(
    string Identifiant, string Description, Foyer? Foyer, bool Calculable, string? MessageRefus, decimal ImpotNet, decimal PrelevementsSociauxDus, decimal TotalPaye,
    decimal Rfr, decimal TauxPasFoyer, decimal Ecart, IReadOnlyList<LigneTrace> Trace, bool EstSituationSaisie);

/// <summary>Point d'une simulation d'effet marginal.</summary>
/// <param name="MontantSupplementaire">Montant ajouté à la saisie, en euros.</param>
/// <param name="Variante">Sortie du moteur (même forme que les variantes classées) ; son écart est mesuré avec la situation saisie.</param>
/// <param name="EcartParEuro">Écart divisé par le montant supplémentaire, arrondi à 4 décimales (présentation, sans portée fiscale).</param>
public sealed record PointMarginal(decimal MontantSupplementaire, Variante Variante, decimal EcartParEuro);

/// <summary>Simulation d'effet marginal d'un levier : hors classement, sans recommandation.</summary>
/// <param name="Levier">« DONS » (7UF), « PER1 » (6NS) ou « PER2 » (6NT).</param>
/// <param name="Description">Description neutre.</param>
/// <param name="PlafondDisponible">Montant supplémentaire maximal lu dans le moteur, en euros entiers.</param>
/// <param name="PasEffectif">Pas réellement appliqué : le pas des options, relevé si besoin pour ne pas dépasser le nombre maximal de points.</param>
/// <param name="Points">Points simulés jusqu'au plafond inclus.</param>
public sealed record EffetMarginal(string Levier, string Description, decimal PlafondDisponible, decimal PasEffectif, IReadOnlyList<PointMarginal> Points);

/// <summary>Sortie de l'optimiseur.</summary>
/// <param name="MentionLegale">Mention de SPEC § 1.</param>
/// <param name="SituationSaisie">Variante qui reproduit la saisie (aussi présente dans <paramref name="Variantes"/>).</param>
/// <param name="Variantes">Variantes classées par total payé croissant, à égalité par identifiant (ordinal) ; variantes non calculables en dernier.</param>
/// <param name="EffetsMarginaux">Simulations d'effet marginal, hors classement.</param>
public sealed record ResultatOptimisation(string MentionLegale, Variante SituationSaisie, IReadOnlyList<Variante> Variantes, IReadOnlyList<EffetMarginal> EffetsMarginaux);
