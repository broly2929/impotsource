using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Core;
using ImpotSource.Optimiseur;

namespace ImpotSource.Presentation;

/// <summary>
/// Correspondance des champs de saisie vers le <see cref="Foyer"/> du Core (D27). Même présence ou absence des cases que la conversion de référence des tests du
/// moteur : un champ vide est une case absente (1AK vide = forfait ; 6NS ou 6PS présents ou non ; charges présentes seulement si une case de charge l'est). Aucune
/// règle fiscale : seule dérivation, l'indicateur « plus de 65 ans » (art. 157 bis) déduit de l'année de naissance par <c>naissance ≤ année des revenus - âge</c>
/// avec les paramètres du millésime (lecture du simulateur, V74, bornes B21 et B22).
/// </summary>
public static class CorrespondanceFoyer
{
    private static readonly string[] CasesCharges = ["6DE", "6EL", "6EM", "6GU", "6NS", "6PS", "6NT", "6PT"];

    /// <summary>Construit le foyer ; les refus de cohérence du moteur (<see cref="ArgumentException"/>) se propagent tels quels.</summary>
    /// <exception cref="InvalidOperationException">La saisie comporte des erreurs.</exception>
    public static Foyer Construire(FormulaireSaisie formulaire, ParametresFoyer parametres)
    {
        ArgumentNullException.ThrowIfNull(formulaire);
        ArgumentNullException.ThrowIfNull(parametres);
        if (!formulaire.EstValide)
        {
            throw new InvalidOperationException("La saisie comporte des erreurs : aucun foyer ne peut être construit.");
        }

        var f = formulaire;
        var situation = f[Catalogue.CodeSituation].SituationNormalisee switch
        {
            "M" or "O" => SituationFamiliale.Marie,
            "D" => SituationFamiliale.Divorce,
            "V" => SituationFamiliale.Veuf,
            _ => SituationFamiliale.Celibataire,
        };
        var couple = situation == SituationFamiliale.Marie;
        var ageMajoration = parametres.ReductionsCredits.AnneeRevenus - (int)parametres.ReductionsCredits.SalarieDomicileAgeMajoration.Valeur;
        var naissance1 = Annee(f, "0DA");
        var naissance2 = couple ? Annee(f, "0DB") : null;

        var foyerSituation = new SituationFoyer(
            situation, Entier(f, "0CF"), Entier(f, "0CH"), Entier(f, "0CG"), Entier(f, "0CI"), Coche(f, "0BT"), Coche(f, "0AL"),
            Coche(f, "0AP") ? ConditionPersonnelle.Invalidite : ConditionPersonnelle.Aucune,
            Coche(f, "0AF") ? ConditionPersonnelle.Invalidite : ConditionPersonnelle.Aucune);
        var d1 = new RevenusPersonne(Montant(f, "1AJ"), Optionnel(f, "1AK"), Montant(f, "1AS"), naissance1 <= ageMajoration);
        var d2 = couple ? new RevenusPersonne(Montant(f, "1BJ"), Optionnel(f, "1BK"), Montant(f, "1BS"), naissance2 <= ageMajoration) : null;

        // 6QR « non » ou vide seule n'ouvre pas de charges : la conversion de référence des tests du moteur en crée dès que la clé est présente, mais le résultat est
        // identique (prouvé par La_case_6QR_a_non_seule_ne_change_pas_le_resultat_du_moteur).
        ChargesDeductibles? charges = null;
        if (CasesCharges.Any(c => f[c].EstRenseigne) || Coche(f, "6QR"))
        {
            var enfantsMajeurs = new[] { "6EL", "6EM" }.Where(c => Montant(f, c) > 0m).Select(c => new PensionEnfantMajeur(Montant(f, c))).ToArray();
            VersementsPer? per1 = f["6NS"].EstRenseigne || f["6PS"].EstRenseigne ? new VersementsPer(Montant(f, "6NS"), Optionnel(f, "6PS")) : null;
            VersementsPer? per2 = f["6NT"].EstRenseigne || f["6PT"].EstRenseigne ? new VersementsPer(Montant(f, "6NT"), Optionnel(f, "6PT")) : null;
            charges = new ChargesDeductibles(Montant(f, "6DE"), enfantsMajeurs, Montant(f, "6GU"), per1, per2, Coche(f, "6QR"));
        }

        var capitaux = new RevenusCapitaux(
            Montant(f, "2DC"), Montant(f, "2FU"), Montant(f, "2TS"), Montant(f, "2TR"), Montant(f, "2CG"), Montant(f, "2BH"), Montant(f, "2DF"), Montant(f, "2CK"),
            Montant(f, "2CA"), Coche(f, "2OP"));
        var plusValues = new PlusValuesMobilieres(Montant(f, "3VG"), Montant(f, "3SG"), Montant(f, "3VH"));
        var fonciers = new RevenusFonciers(Montant(f, "4BE"), Montant(f, "4BA"), Montant(f, "4BB"), Montant(f, "4BC"), Montant(f, "4BD"));
        var reductions = new ReductionsCreditsFoyer(
            Montant(f, "7UD"), Montant(f, "7UQ"), Montant(f, "7UF"), Montant(f, "7XS"), Montant(f, "7XT"), Montant(f, "7XU"), Montant(f, "7XW"), Montant(f, "7XY"),
            Montant(f, "7DB"), Montant(f, "7DR"), Coche(f, "7DQ"), Coche(f, "7DG"), Entier(f, "7DL"), Montant(f, "7GA"), Montant(f, "7GB"), Montant(f, "7GC"),
            Montant(f, "7GE"), Montant(f, "7GF"), Montant(f, "7GG"), Entier(f, "7EA"), Entier(f, "7EB"), Entier(f, "7EC"), Entier(f, "7ED"), Entier(f, "7EF"),
            Entier(f, "7EG"), Montant(f, "7AC"), Montant(f, "7AE"), Montant(f, "8EA"), naissance1, naissance2);
        var pas = new PrelevementSourceFoyer(Montant(f, "8HV"), Montant(f, "8IV"), Montant(f, "8HW"), Montant(f, "8IW"), Montant(f, "8HX"), Montant(f, "8IX"));
        var locationMeublee = new LocationMeubleeFoyer(
            ColonneLmnp(f, "N", "5WE", "5EY"), couple ? ColonneLmnp(f, "O", "5XE", "5FY") : null, ColonneLmnp(f, "P", "5YE", "5GY"),
            new DeficitsAnterieursLmnp(
                Montant(f, "5GA"), Montant(f, "5GB"), Montant(f, "5GC"), Montant(f, "5GD"), Montant(f, "5GE"), Montant(f, "5GF"), Montant(f, "5GG"), Montant(f, "5GH"), Montant(f, "5GI"),
                Montant(f, "5GJ")));
        return new Foyer(
            foyerSituation, d1, d2, charges: charges, capitaux: capitaux, plusValues: plusValues, fonciers: fonciers, reductionsCredits: reductions, prelevementSource: pas,
            locationMeublee: locationMeublee);
    }

    /// <summary>Colonne de la location meublée (J15, D42) : <paramref name="lettre"/> N (déclarant 1), O (déclarant 2) ou P (personnes à charge) ; 5EY, 5FY et 5GY sont transmises au moteur, qui les refuse (R6).</summary>
    private static LocationMeubleePersonne ColonneLmnp(FormulaireSaisie f, string lettre, string deficitCotisations, string sourceEtrangere) => new(
        Montant(f, "5" + lettre + "G"), Montant(f, "5" + lettre + "H"), Montant(f, "5" + lettre + "I"), Montant(f, "5" + lettre + "J"), Montant(f, "5" + lettre + "K"),
        Montant(f, "5" + lettre + "L"), Montant(f, "5" + lettre + "A"), Montant(f, "5" + lettre + "M"), Montant(f, "5" + lettre + "Y"), Montant(f, deficitCotisations),
        Montant(f, sourceEtrangere));

    /// <summary>Données d'alternatives de l'optimiseur : champ vide = non fourni ; le résultat de la 2044 n'existe que si une de ses cases est renseignée.</summary>
    public static AlternativesSaisies Alternatives(FormulaireSaisie formulaire)
    {
        ArgumentNullException.ThrowIfNull(formulaire);
        var f = formulaire;
        var codes2044 = new[] { Catalogue.CodeAlt4Ba, Catalogue.CodeAlt4Bb, Catalogue.CodeAlt4Bc, Catalogue.CodeAlt4Bd };
        ResultatReel2044? reel = codes2044.Any(c => f[c].EstRenseigne)
            ? new ResultatReel2044(Montant(f, Catalogue.CodeAlt4Ba), Montant(f, Catalogue.CodeAlt4Bb), Montant(f, Catalogue.CodeAlt4Bc), Montant(f, Catalogue.CodeAlt4Bd))
            : null;
        return new AlternativesSaisies(
            Optionnel(f, Catalogue.CodeAltFraisReels1), f.EstCouple ? Optionnel(f, Catalogue.CodeAltFraisReels2) : null, Optionnel(f, Catalogue.CodeAltMicroFoncier), reel);
    }

    private static decimal Montant(FormulaireSaisie f, string code) => f[code].Valeur ?? 0m;

    private static decimal? Optionnel(FormulaireSaisie f, string code) => f[code].Valeur;

    private static int Entier(FormulaireSaisie f, string code) => (int)(f[code].Valeur ?? 0m);

    private static int? Annee(FormulaireSaisie f, string code) => f[code].Valeur is { } v ? (int)v : null;

    private static bool Coche(FormulaireSaisie f, string code) => f[code].Valeur == 1m;
}
