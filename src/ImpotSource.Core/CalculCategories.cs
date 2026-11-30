using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>Résultat des revenus de capitaux mobiliers.</summary>
/// <param name="TotalBrut">2DC + 2FU + 2TS + 2TR.</param>
/// <param name="AssiettePfu">Assiette du PFU (total brut sans option 2OP, sinon 0).</param>
/// <param name="Abattement">Abattement de 40 % sur 2DC + 2FU (option 2OP), arrondi à l'euro.</param>
/// <param name="Frais">Frais et charges 2CA retenus (option 2OP), limités au revenu restant.</param>
/// <param name="AuBareme">Revenu soumis au barème (option 2OP) : total − abattement − frais, plancher 0.</param>
/// <param name="BasePs">Base des prélèvements sociaux : total − 2BH − 2CG − 2DF.</param>
/// <param name="CsgDeductible">CSG déductible du revenu global : 6,8 % de (2BH + 2DF) avec l'option 2OP seulement, arrondie à l'euro.</param>
/// <param name="AbattementReintegreRfr">Abattement réintégré au revenu fiscal de référence.</param>
public sealed record ResultatRcm(
    decimal TotalBrut, decimal AssiettePfu, decimal Abattement, decimal Frais, decimal AuBareme, decimal BasePs, decimal CsgDeductible,
    decimal AbattementReintegreRfr, IReadOnlyList<LigneTrace> Trace);

/// <summary>Revenus de capitaux mobiliers : part au PFU, part au barème, base des PS, CSG déductible. Fonction pure.</summary>
public static class CalculRcm
{
    public static ResultatRcm Calculer(RevenusCapitaux capitaux, ParametresCategories parametres)
    {
        ArgumentNullException.ThrowIfNull(capitaux);
        ArgumentNullException.ThrowIfNull(parametres);
        capitaux.Valider();
        var trace = new List<LigneTrace>();
        var total = capitaux.TotalBrut;
        var option = capitaux.OptionBareme;
        var abattement = 0m;
        var frais = 0m;
        var auBareme = 0m;
        var assiettePfu = 0m;
        var pfu = parametres.Rcm.TauxPfu;
        var tauxAbattement = parametres.Rcm.TauxAbattementDividendes;
        if (total > 0m)
        {
            trace.Add(new LigneTrace("RCM — Total brut (2DC + 2FU + 2TS + 2TR)", total, 0m, total, pfu.Source.Reference));
            if (option)
            {
                abattement = Montants.Euro(tauxAbattement.Valeur * (capitaux.Case2DC + capitaux.Case2FU));
                frais = Math.Min(capitaux.Case2CA, total - abattement);
                auBareme = total - abattement - frais;
                if (abattement > 0m)
                {
                    trace.Add(new LigneTrace(
                        string.Create(CultureInfo.InvariantCulture, $"RCM — Abattement de {tauxAbattement.Valeur * 100:0.##} % sur les revenus distribués (2DC + 2FU), option 2OP, arrondi à l'euro"),
                        capitaux.Case2DC + capitaux.Case2FU, tauxAbattement.Valeur, abattement,
                        tauxAbattement.Source.Reference + " ; " + Montants.ReferenceArrondi("V44, V46")));
                }

                if (frais > 0m)
                {
                    trace.Add(new LigneTrace("RCM — Frais et charges (2CA), déduits après l'abattement, sans créer de déficit", capitaux.Case2CA, 0m, frais, tauxAbattement.Source.Reference));
                }

                trace.Add(new LigneTrace("RCM — Revenus soumis au barème (option 2OP)", total, 0m, auBareme, tauxAbattement.Source.Reference));
            }
            else
            {
                assiettePfu = total;
                trace.Add(new LigneTrace("RCM — Assiette du PFU (montant brut, sans abattement ni frais)", total, 0m, assiettePfu, pfu.Source.Reference));
            }
        }

        var basePs = Math.Max(0m, total - capitaux.Case2BH - capitaux.Case2CG - capitaux.Case2DF);
        if (total > 0m)
        {
            trace.Add(new LigneTrace(
                "RCM — Base des prélèvements sociaux (total − 2BH − 2CG − 2DF)", total, 0m, basePs, parametres.PrelevementsSociaux.TauxCsgPatrimoine.Source.Reference));
        }

        var baseCsg = option ? capitaux.Case2BH + capitaux.Case2DF : 0m;
        var tauxCsg = parametres.PrelevementsSociaux.TauxCsgDeductible;
        var csgDeductible = Montants.Euro(tauxCsg.Valeur * baseCsg);
        if (baseCsg > 0m)
        {
            trace.Add(new LigneTrace("RCM — CSG déductible du revenu global (6,8 % de 2BH + 2DF, avec option 2OP seulement), arrondie à l'euro", baseCsg, tauxCsg.Valeur, csgDeductible,
                tauxCsg.Source.Reference + " ; " + Montants.ReferenceArrondi("V44")));
        }

        return new ResultatRcm(total, assiettePfu, abattement, frais, auBareme, basePs, csgDeductible, abattement, trace);
    }
}

/// <summary>Résultat des plus-values de cession de valeurs mobilières.</summary>
/// <param name="AssiettePfu">3VG au PFU (sans option 2OP), sinon 0.</param>
/// <param name="Abattement">3SG retenu (option 2OP), limité à 3VG.</param>
/// <param name="AuBareme">3VG − 3SG (option 2OP), sinon 0.</param>
/// <param name="BasePs">3VG avant abattement.</param>
/// <param name="AbattementReintegreRfr">Abattement réintégré au revenu fiscal de référence.</param>
public sealed record ResultatPlusValues(
    decimal AssiettePfu, decimal Abattement, decimal AuBareme, decimal BasePs, decimal AbattementReintegreRfr, IReadOnlyList<LigneTrace> Trace);

/// <summary>Plus-values de cession de valeurs mobilières. Fonction pure.</summary>
public static class CalculPlusValues
{
    public static ResultatPlusValues Calculer(PlusValuesMobilieres plusValues, bool optionBareme, ParametresCategories parametres)
    {
        ArgumentNullException.ThrowIfNull(plusValues);
        ArgumentNullException.ThrowIfNull(parametres);
        plusValues.Valider();
        var trace = new List<LigneTrace>();
        var vg = plusValues.Case3VG;
        var reference = parametres.PlusValues.TauxAbattementAuPfu.Source.Reference;
        var abattement = optionBareme ? Math.Min(plusValues.Case3SG, vg) : 0m;
        var auBareme = optionBareme ? vg - abattement : 0m;
        var assiettePfu = optionBareme ? 0m : vg;
        if (vg > 0m)
        {
            if (optionBareme)
            {
                trace.Add(new LigneTrace("Plus-values — Abattement pour durée de détention (3SG), option 2OP", vg, 0m, abattement, reference));
                trace.Add(new LigneTrace("Plus-values — Plus-values soumises au barème (3VG − 3SG)", vg, 0m, auBareme, reference));
            }
            else
            {
                trace.Add(new LigneTrace("Plus-values — Assiette du PFU (3VG brut, sans abattement)", vg, 0m, assiettePfu, reference));
            }

            trace.Add(new LigneTrace(
                "Plus-values — Base des prélèvements sociaux (3VG avant abattement)", vg, 0m, vg, parametres.PrelevementsSociaux.TauxCsgPatrimoine.Source.Reference));
        }

        return new ResultatPlusValues(assiettePfu, abattement, auBareme, vg, abattement, trace);
    }
}

/// <summary>Résultat des revenus fonciers.</summary>
/// <param name="AbattementMicro">Abattement de 30 % du micro-foncier, arrondi à l'euro.</param>
/// <param name="RevenuNet">Revenu foncier net ; négatif = déficit 4BC imputé sur le revenu global.</param>
/// <param name="BasePs">Base des prélèvements sociaux : revenu net positif.</param>
public sealed record ResultatFoncier(decimal AbattementMicro, decimal RevenuNet, decimal BasePs, IReadOnlyList<LigneTrace> Trace);

/// <summary>Revenus fonciers (micro-foncier et régime réel). Fonction pure.</summary>
public static class CalculFoncier
{
    /// <exception cref="ArgumentException">4BE au-delà du seuil du micro-foncier, ou 4BC au-delà du plafond (saisie refusée).</exception>
    public static ResultatFoncier Calculer(RevenusFonciers fonciers, ParametresCategories parametres)
    {
        ArgumentNullException.ThrowIfNull(fonciers);
        ArgumentNullException.ThrowIfNull(parametres);
        fonciers.Valider();
        var p = parametres.Foncier;
        if (fonciers.Case4BE > p.SeuilMicro.Valeur)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"Le montant porté ligne 4BE ne peut dépasser {p.SeuilMicro.Valeur:0} € : saisie refusée par le simulateur officiel (cas V37)."), nameof(fonciers));
        }

        if (fonciers.Case4BC > p.PlafondDeficitRevenuGlobal.Valeur)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"Le montant porté ligne 4BC ne peut dépasser {p.PlafondDeficitRevenuGlobal.Valeur:0} €."), nameof(fonciers));
        }

        var trace = new List<LigneTrace>();
        var abattementMicro = 0m;
        var net = 0m;
        if (fonciers.Case4BE > 0m)
        {
            abattementMicro = Montants.Euro(p.TauxAbattementMicro.Valeur * fonciers.Case4BE);
            net = fonciers.Case4BE - abattementMicro;
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"Foncier — Abattement forfaitaire du micro-foncier ({p.TauxAbattementMicro.Valeur * 100:0.##} %), arrondi à l'euro"),
                fonciers.Case4BE, p.TauxAbattementMicro.Valeur, abattementMicro,
                p.TauxAbattementMicro.Source.Reference + " ; " + Montants.ReferenceArrondi("V29, V42")));
            trace.Add(new LigneTrace("Foncier — Revenu foncier net du micro-foncier (4BE − abattement)", fonciers.Case4BE, 0m, net, p.SeuilMicro.Source.Reference));
        }
        else if (fonciers.Case4BA > 0m || fonciers.Case4BC > 0m || fonciers.Case4BB > 0m || fonciers.Case4BD > 0m)
        {
            var benefice = Math.Max(0m, fonciers.Case4BA - fonciers.Case4BD);
            net = benefice - fonciers.Case4BC;
            if (fonciers.Case4BA > 0m)
            {
                trace.Add(new LigneTrace("Foncier — Bénéfice du régime réel (4BA − déficits antérieurs 4BD, plancher 0)", fonciers.Case4BA, 0m, benefice, p.SeuilMicro.Source.Reference));
            }

            if (fonciers.Case4BC > 0m)
            {
                trace.Add(new LigneTrace(
                    "Foncier — Déficit imputable sur le revenu global (4BC) ; 4BD sans effet l'année d'un 4BC", fonciers.Case4BC, 0m, -fonciers.Case4BC, p.PlafondDeficitRevenuGlobal.Source.Reference));
            }

            if (fonciers.Case4BB > 0m)
            {
                trace.Add(new LigneTrace("Foncier — Déficit 4BB imputable sur les seuls revenus fonciers : sans effet sur l'impôt de l'année", fonciers.Case4BB, 0m, 0m, p.PlafondDeficitRevenuGlobal.Source.Reference));
            }
        }

        var basePs = Math.Max(0m, net);
        if (trace.Count > 0)
        {
            trace.Add(new LigneTrace(
                "Foncier — Base des prélèvements sociaux (revenu foncier net positif)", net, 0m, basePs, parametres.PrelevementsSociaux.TauxCsgRevenusFonciers.Source.Reference));
        }

        return new ResultatFoncier(abattementMicro, net, basePs, trace);
    }
}

/// <summary>Prélèvement forfaitaire unique (part impôt sur le revenu).</summary>
/// <param name="MontantAvantArrondi">12,8 % × (assiette RCM + assiette plus-values).</param>
/// <param name="Montant">Arrondi à l'euro le plus proche (0,50 compté pour 1).</param>
public sealed record ResultatPfu(decimal AssietteRcm, decimal AssiettePlusValues, decimal MontantAvantArrondi, decimal Montant, IReadOnlyList<LigneTrace> Trace);

/// <summary>PFU de 12,8 %. Fonction pure.</summary>
public static class Pfu
{
    public static ResultatPfu Calculer(ResultatRcm rcm, ResultatPlusValues plusValues, ParametresCategories parametres)
    {
        ArgumentNullException.ThrowIfNull(rcm);
        ArgumentNullException.ThrowIfNull(plusValues);
        ArgumentNullException.ThrowIfNull(parametres);
        var trace = new List<LigneTrace>();
        var assiette = rcm.AssiettePfu + plusValues.AssiettePfu;
        var taux = parametres.Rcm.TauxPfu;
        var avantArrondi = taux.Valeur * assiette;
        var montant = Montants.Euro(avantArrondi);
        if (assiette > 0m)
        {
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"PFU — {taux.Valeur * 100:0.##} % × (revenus de capitaux mobiliers + plus-values)"), assiette, taux.Valeur, avantArrondi, taux.Source.Reference));
            trace.Add(new LigneTrace("PFU — Arrondi à l'euro le plus proche (0,50 compté pour 1)", avantArrondi, 0m, montant, Montants.ReferenceArrondi("V34, V54")));
        }

        return new ResultatPfu(rcm.AssiettePfu, plusValues.AssiettePfu, avantArrondi, montant, trace);
    }
}

/// <summary>Prélèvements sociaux sur les revenus du patrimoine.</summary>
public sealed record ResultatPrelevementsSociaux(
    decimal BaseCsgCrds1110, decimal MontantCsgCrds1110, decimal BaseCsgCrds970, decimal MontantCsgCrds970,
    decimal BaseSolidarite, decimal MontantSolidarite, decimal Total, IReadOnlyList<LigneTrace> Trace);

/// <summary>CSG-CRDS et prélèvement de solidarité. Fonction pure.</summary>
public static class PrelevementsSociaux
{
    /// <param name="baseLocationMeublee">Assiette des prélèvements sociaux des BIC de location meublée non professionnelle (J15, D42 R4), cumulée avec les RCM et les plus-values à 18,6 %.</param>
    public static ResultatPrelevementsSociaux Calculer(
        decimal baseRcm, decimal basePlusValues, decimal baseFonciere, ParametresPrelevementsSociaux parametres, decimal baseLocationMeublee = 0m)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        if (baseRcm < 0m || basePlusValues < 0m || baseFonciere < 0m || baseLocationMeublee < 0m)
        {
            throw new ArgumentOutOfRangeException(
                baseRcm < 0m ? nameof(baseRcm) : basePlusValues < 0m ? nameof(basePlusValues) : baseFonciere < 0m ? nameof(baseFonciere) : nameof(baseLocationMeublee),
                "Une base de prélèvements sociaux ne peut pas être négative.");
        }

        var trace = new List<LigneTrace>();
        var base1110 = baseRcm + basePlusValues + baseLocationMeublee;
        var taux1110 = parametres.TauxCsgPatrimoine.Valeur + parametres.TauxCrds.Valeur;
        var montant1110 = Montants.Euro(taux1110 * base1110);
        var taux970 = parametres.TauxCsgRevenusFonciers.Valeur + parametres.TauxCrds.Valeur;
        var montant970 = Montants.Euro(taux970 * baseFonciere);
        var baseSolidarite = base1110 + baseFonciere;
        var montantSolidarite = Montants.Euro(parametres.TauxSolidarite.Valeur * baseSolidarite);
        if (base1110 > 0m)
        {
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"Prélèvements sociaux — CSG-CRDS {taux1110 * 100:0.00} % sur les revenus de capitaux mobiliers{(baseLocationMeublee > 0m ? ", les plus-values et les BIC de location meublée" : " et les plus-values")}, arrondie à l'euro"),
                base1110, taux1110, montant1110,
                parametres.TauxCsgPatrimoine.Source.Reference + " ; " + parametres.TauxCrds.Source.Reference + " ; " + Montants.ReferenceArrondi("V29, V42")));
        }

        if (baseFonciere > 0m)
        {
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"Prélèvements sociaux — CSG-CRDS {taux970 * 100:0.00} % sur les revenus fonciers, arrondie à l'euro"),
                baseFonciere, taux970, montant970,
                parametres.TauxCsgRevenusFonciers.Source.Reference + " ; " + parametres.TauxCrds.Source.Reference + " ; " + Montants.ReferenceArrondi("V29, V42")));
        }

        if (baseSolidarite > 0m)
        {
            trace.Add(new LigneTrace(
                "Prélèvements sociaux — Prélèvement de solidarité sur la base cumulée, arrondi à l'euro", baseSolidarite, parametres.TauxSolidarite.Valeur, montantSolidarite,
                parametres.TauxSolidarite.Source.Reference + " ; " + Montants.ReferenceArrondi("V29, V42")));
        }

        var total = montant1110 + montant970 + montantSolidarite;
        if (trace.Count > 0)
        {
            trace.Add(new LigneTrace("Prélèvements sociaux — Total (aucun seuil de non-mise en recouvrement appliqué)", baseSolidarite, 0m, total, parametres.TauxSolidarite.Source.Reference));
        }

        return new ResultatPrelevementsSociaux(base1110, montant1110, baseFonciere, montant970, baseSolidarite, montantSolidarite, total, trace);
    }
}

/// <summary>Revenu fiscal de référence.</summary>
/// <param name="RevenuImposable">Revenu net imposable.</param>
/// <param name="RevenusPfu">Revenus et gains au PFU, bruts.</param>
/// <param name="Abattements">Abattements réintégrés (40 % et 3SG).</param>
/// <param name="DeductionPer">Déduction PER réintégrée.</param>
/// <param name="Valeur">Revenu fiscal de référence.</param>
public sealed record ResultatRfr(decimal RevenuImposable, decimal RevenusPfu, decimal Abattements, decimal DeductionPer, decimal Valeur, IReadOnlyList<LigneTrace> Trace);

/// <summary>Revenu fiscal de référence (CGI art. 1417 IV 1°). Fonction pure.</summary>
public static class Rfr
{
    public static ResultatRfr Calculer(decimal revenuImposable, ResultatRcm rcm, ResultatPlusValues plusValues, decimal deductionPer, ParametresCategories parametres)
    {
        ArgumentNullException.ThrowIfNull(rcm);
        ArgumentNullException.ThrowIfNull(plusValues);
        ArgumentNullException.ThrowIfNull(parametres);
        if (revenuImposable < 0m || deductionPer < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(revenuImposable), "Le revenu imposable et la déduction PER ne peuvent pas être négatifs.");
        }

        var coefficient = parametres.Rfr.CoefficientReintegrationAbattements;
        var revenusPfu = rcm.AssiettePfu + plusValues.AssiettePfu;
        var abattements = Montants.Euro(coefficient.Valeur * (rcm.AbattementReintegreRfr + plusValues.AbattementReintegreRfr));
        var valeur = revenuImposable + revenusPfu + abattements + deductionPer;
        var reference = coefficient.Source.Reference;
        var trace = new List<LigneTrace> { new("RFR — Revenu net imposable", revenuImposable, 0m, revenuImposable, reference) };
        if (revenusPfu > 0m)
        {
            trace.Add(new LigneTrace("RFR — Revenus et gains soumis au PFU, bruts", revenusPfu, 0m, revenusPfu, reference));
        }

        if (abattements > 0m)
        {
            trace.Add(new LigneTrace("RFR — Abattements réintégrés (40 % sur les dividendes, 3SG)", abattements, coefficient.Valeur, abattements, reference));
        }

        if (deductionPer > 0m)
        {
            trace.Add(new LigneTrace("RFR — Cotisations PER déduites, réintégrées", deductionPer, 0m, deductionPer, reference));
        }

        trace.Add(new LigneTrace("RFR — Revenu fiscal de référence", revenuImposable, 0m, valeur, reference));
        return new ResultatRfr(revenuImposable, revenusPfu, abattements, deductionPer, valeur, trace);
    }
}
