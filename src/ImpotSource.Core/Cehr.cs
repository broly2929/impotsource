using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>Éléments du lissage de la CEHR (CGI art. 223 sexies II-1) : revenus fiscaux de référence N-1 et N-2 et condition d'imposition en France.</summary>
/// <param name="RfrN1">Revenu fiscal de référence de l'année N-1.</param>
/// <param name="RfrN2">Revenu fiscal de référence de l'année N-2.</param>
/// <param name="PassibleIrPlusDeLaMoitieN1">Passible de l'impôt sur le revenu en France en N-1 pour plus de la moitié de ses revenus.</param>
/// <param name="PassibleIrPlusDeLaMoitieN2">Idem en N-2.</param>
public sealed record LissageCehr(decimal RfrN1, decimal RfrN2, bool PassibleIrPlusDeLaMoitieN1, bool PassibleIrPlusDeLaMoitieN2);

/// <summary>Résultat de la CEHR.</summary>
/// <param name="Rfr">Revenu fiscal de référence de l'année (entrée).</param>
/// <param name="ImpositionCommune">Vrai si le barème de l'imposition commune a été utilisé.</param>
/// <param name="ContributionDroitCommun">Contribution sans lissage, non arrondie.</param>
/// <param name="LissageApplique">Vrai si le lissage a été appliqué.</param>
/// <param name="ContributionAvantArrondi">Contribution retenue (avec lissage le cas échéant), non arrondie.</param>
/// <param name="Contribution">Contribution retenue arrondie à l'euro (inférence art. 1657, 1).</param>
public sealed record ResultatCehr(
    decimal Rfr, bool ImpositionCommune, decimal ContributionDroitCommun, bool LissageApplique,
    decimal ContributionAvantArrondi, decimal Contribution, IReadOnlyList<LigneTrace> Trace);

/// <summary>Contribution exceptionnelle sur les hauts revenus (CGI art. 223 sexies). Fonction pure.</summary>
public static class Cehr
{
    /// <summary>
    /// Calcule la CEHR sur le revenu fiscal de référence (fourni : son calcul relève de J5), au barème de la personne seule ou de
    /// l'imposition commune (Marie). Le lissage (II-1) n'est appliqué que si les trois conditions sont réunies ; la trace dit pourquoi.
    /// Le montant final est arrondi à l'euro (inférence de l'art. 1657, 1 : NON SOURCÉE explicitement). Contribution distincte de l'impôt :
    /// non réduite par la décote.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Revenu fiscal de référence (ou N-1, N-2) négatif.</exception>
    public static ResultatCehr Calculer(decimal rfr, SituationFoyer situation, ParametresCehr parametres, LissageCehr? lissage = null)
    {
        ArgumentNullException.ThrowIfNull(situation);
        ArgumentNullException.ThrowIfNull(parametres);
        if (rfr < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(rfr), rfr, "Le revenu fiscal de référence ne peut pas être négatif.");
        }

        if (lissage is not null && (lissage.RfrN1 < 0m || lissage.RfrN2 < 0m))
        {
            throw new ArgumentOutOfRangeException(nameof(lissage), "Les revenus fiscaux de référence N-1 et N-2 ne peuvent pas être négatifs.");
        }

        var commune = situation.Situation == SituationFamiliale.Marie;
        var seuil1 = commune ? parametres.SeuilTranche1ImpositionCommune : parametres.SeuilTranche1PersonneSeule;
        var seuil2 = commune ? parametres.SeuilTranche2ImpositionCommune : parametres.SeuilTranche2PersonneSeule;
        var trace = new List<LigneTrace>();
        var droitCommun = CalculerBareme(rfr, seuil1, seuil2, parametres, "Droit commun : ", trace);
        var retenue = droitCommun;
        var applique = false;

        if (rfr <= seuil1.Valeur)
        {
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"Revenu fiscal de référence ne dépassant pas {seuil1.Valeur:0.##} € : contribution nulle, lissage sans objet"),
                rfr, 0m, 0m, seuil1.Source.Reference));
        }
        else if (lissage is null)
        {
            trace.Add(new LigneTrace("Lissage non demandé (aucun revenu fiscal de référence N-1 / N-2 fourni)", rfr, 0m, droitCommun, parametres.CoefficientLissage.Source.Reference));
        }
        else
        {
            var moyenne = (lissage.RfrN1 + lissage.RfrN2) / 2m;
            var refLissage = parametres.CoefficientLissage.Source.Reference;
            var coefficient = parametres.CoefficientLissage.Valeur;
            var motifs = new List<string>();
            if (rfr < coefficient * moyenne)
            {
                motifs.Add(string.Create(CultureInfo.InvariantCulture,
                    $"RFR N ({rfr:0.##} €) inférieur à {coefficient.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',')} × la moyenne des RFR N-1 et N-2 ({moyenne:0.##} €)"));
            }

            if (lissage.RfrN1 > seuil1.Valeur)
            {
                motifs.Add(string.Create(CultureInfo.InvariantCulture, $"RFR N-1 ({lissage.RfrN1:0.##} €) supérieur au seuil de {seuil1.Valeur:0.##} €"));
            }

            if (lissage.RfrN2 > seuil1.Valeur)
            {
                motifs.Add(string.Create(CultureInfo.InvariantCulture, $"RFR N-2 ({lissage.RfrN2:0.##} €) supérieur au seuil de {seuil1.Valeur:0.##} €"));
            }

            if (!lissage.PassibleIrPlusDeLaMoitieN1)
            {
                motifs.Add("non passible de l'impôt sur le revenu en France en N-1 pour plus de la moitié de ses revenus");
            }

            if (!lissage.PassibleIrPlusDeLaMoitieN2)
            {
                motifs.Add("non passible de l'impôt sur le revenu en France en N-2 pour plus de la moitié de ses revenus");
            }

            if (motifs.Count > 0)
            {
                foreach (var motif in motifs)
                {
                    trace.Add(new LigneTrace("Lissage non appliqué : " + motif, rfr, 0m, droitCommun, refLissage));
                }
            }
            else
            {
                applique = true;
                var assietteLissee = moyenne + (rfr - moyenne) / 2m;
                trace.Add(new LigneTrace(
                    string.Create(CultureInfo.InvariantCulture, $"Lissage appliqué : les trois conditions sont réunies ; revenu de référence M + (RFR N − M) / 2, M = {moyenne:0.##} €"),
                    rfr, 0m, assietteLissee, refLissage));
                var sur = CalculerBareme(assietteLissee, seuil1, seuil2, parametres, "Lissage : ", trace);
                retenue = 2m * sur;
                trace.Add(new LigneTrace("Lissage : contribution = 2 × contribution sur le revenu de référence lissé", sur, 2m, retenue, refLissage));
            }
        }

        var arrondi = Bareme.ArrondirImpot(retenue, parametres.Arrondi);
        trace.Add(arrondi.Ligne with { Libelle = "CEHR : " + arrondi.Ligne.Libelle + " (inférence de l'art. 1657, 1, non sourcée explicitement)" });
        return new ResultatCehr(rfr, commune, droitCommun, applique, retenue, arrondi.Montant, trace);
    }

    /// <summary>Barème à deux taux sur une assiette : taux 1 de seuil 1 à seuil 2, taux 2 au-delà ; une ligne de trace par tranche atteinte.</summary>
    private static decimal CalculerBareme(decimal assiette, ParametreFiscal seuil1, ParametreFiscal seuil2, ParametresCehr p, string prefixe, List<LigneTrace> trace)
    {
        var total = 0m;
        var base1 = Math.Max(0m, Math.Min(assiette, seuil2.Valeur) - seuil1.Valeur);
        if (base1 > 0m)
        {
            var montant = base1 * p.TauxTranche1.Valeur;
            total += montant;
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"{prefixe}tranche de {seuil1.Valeur:0.##} € à {seuil2.Valeur:0.##} € au taux de {p.TauxTranche1.Valeur * 100:0.##} %"),
                base1, p.TauxTranche1.Valeur, montant, p.TauxTranche1.Source.Reference));
        }

        var base2 = Math.Max(0m, assiette - seuil2.Valeur);
        if (base2 > 0m)
        {
            var montant = base2 * p.TauxTranche2.Valeur;
            total += montant;
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"{prefixe}tranche au-delà de {seuil2.Valeur:0.##} € au taux de {p.TauxTranche2.Valeur * 100:0.##} %"),
                base2, p.TauxTranche2.Valeur, montant, p.TauxTranche2.Source.Reference));
        }

        return total;
    }
}
