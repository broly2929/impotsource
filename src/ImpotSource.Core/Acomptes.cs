using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>
/// Acomptes sur revenus fonciers : chaque ligne (IR, prélèvements sociaux) est arrondie séparément à l'euro. Le seuil de 5 € (art. 1663 C) n'est PAS appliqué,
/// comme le simulateur officiel (V87, V87b, V87c) : <c>MontantMensuelDu</c> égale le total ; <c>MensuelDu</c> est vrai si le total est non nul.
/// </summary>
public sealed record ResultatAcomptes(
    decimal Assiette, decimal TauxPourcent, decimal IrMensuel, decimal PsMensuel, decimal TotalMensuel, bool MensuelDu, decimal MontantMensuelDu,
    decimal IrTrimestriel, decimal PsTrimestriel, decimal TotalTrimestriel, bool TrimestrielDu, decimal MontantTrimestrielDu, IReadOnlyList<LigneTrace> Trace)
{
    /// <summary>Assiette de l'acompte sur pensions alimentaires perçues (1AO) : montant net imposable (J51, V210) ; 0 sans pension.</summary>
    public decimal AssiettePensionsAlimentaires { get; init; }

    /// <summary>Impôt sur le revenu mensuel de l'acompte sur pensions alimentaires (arrondi séparé), inclus dans le total mensuel ; sans prélèvements sociaux.</summary>
    public decimal IrPensionsAlimentairesMensuel { get; init; }

    /// <summary>Impôt sur le revenu trimestriel de l'acompte sur pensions alimentaires, inclus dans le total trimestriel.</summary>
    public decimal IrPensionsAlimentairesTrimestriel { get; init; }
}

/// <summary>Acomptes d'impôt sur le revenu et de prélèvements sociaux sur revenus fonciers (CGI art. 204 C, 204 G, 1663 C). Fonction pure.</summary>
public static class Acomptes
{
    /// <summary>
    /// Mensuel = arrondi(assiette × taux / 12) pour l'IR et arrondi(assiette × taux des PS fonciers / 12) pour les prélèvements sociaux (arrondis séparés :
    /// simulateur officiel, cas V82, AC1 à AC3, AR10014, AR10021, AR10112) ; trimestriel : même calcul avec 4 échéances (NON SOURCÉ) ; seuil de
    /// 5 € (art. 1663 C) non appliqué : le simulateur affiche 3 € et 6 € (V87, V87b, V87c).
    /// </summary>
    /// <param name="assietteFonciere">Revenus fonciers nets imposables de la dernière année établie ; la catégorie négative compte 0 (BasePs du foncier).</param>
    /// <param name="tauxPourcent">Taux de prélèvement du foyer, en pourcentage (12,8 pour 12,8 %).</param>
    /// <exception cref="ArgumentOutOfRangeException">Assiette négative ou taux hors de [0 ; 100[.</exception>
    public static ResultatAcomptes Calculer(decimal assietteFonciere, decimal tauxPourcent, ParametresPas pas, ParametresPrelevementsSociaux prelevementsSociaux, decimal assiettePensionsAlimentaires = 0m)
    {
        ArgumentNullException.ThrowIfNull(pas);
        ArgumentNullException.ThrowIfNull(prelevementsSociaux);
        if (assietteFonciere < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(assietteFonciere), assietteFonciere, "L'assiette ne peut pas être négative.");
        }

        if (tauxPourcent < 0m || tauxPourcent >= 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(tauxPourcent), tauxPourcent, "Le taux est un pourcentage dans [0 ; 100[.");
        }

        var decimales = (int)pas.ArrondiAcomptesDecimales.Valeur;
        var tauxPs = prelevementsSociaux.TauxCsgRevenusFonciers.Valeur + prelevementsSociaux.TauxCrds.Valeur + prelevementsSociaux.TauxSolidarite.Valeur;
        var seuil = pas.SeuilVersementAcompte;
        var mensuel = pas.AcomptesParAnMensuel;
        var trimestriel = pas.AcomptesParAnTrimestriel;
        var refAcompte = pas.ArrondiAcomptesDecimales.Source.Reference;
        var refPs = prelevementsSociaux.TauxCsgRevenusFonciers.Source.Reference;
        var trace = new List<LigneTrace>
        {
            new("Acomptes — Assiette : revenus fonciers nets (catégorie négative comptée 0)", assietteFonciere, 0m, assietteFonciere, refAcompte, CodesTrace.AcomptesAssiette),
        };

        if (assiettePensionsAlimentaires < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(assiettePensionsAlimentaires), assiettePensionsAlimentaires, "L'assiette ne peut pas être négative.");
        }

        decimal Ligne(decimal taux, decimal echeances) => Math.Round(assietteFonciere * taux / echeances, decimales, MidpointRounding.AwayFromZero);

        var irMensuel = Ligne(tauxPourcent / 100m, mensuel.Valeur);
        var psMensuel = Ligne(tauxPs, mensuel.Valeur);
        // Pensions alimentaires perçues (CGI art. 204 C ; BOI-IR-PAS-20-20-10-20260407 § 10, 30, 60 ; golden J51 R13) : acompte d'impôt sur le montant net imposable, arrondi
        // séparément, sans prélèvements sociaux (aucun dans le golden ; non sourcé par le CSS).
        decimal LignePension(decimal echeances) => Math.Round(assiettePensionsAlimentaires * tauxPourcent / 100m / echeances, decimales, MidpointRounding.AwayFromZero);
        var irPensionsMensuel = LignePension(mensuel.Valeur);
        var irPensionsTrimestriel = LignePension(trimestriel.Valeur);
        var totalMensuel = irMensuel + psMensuel + irPensionsMensuel;
        var mensuelDu = totalMensuel > 0m;
        var irTrimestriel = Ligne(tauxPourcent / 100m, trimestriel.Valeur);
        var psTrimestriel = Ligne(tauxPs, trimestriel.Valeur);
        var totalTrimestriel = irTrimestriel + psTrimestriel + irPensionsTrimestriel;
        var trimestrielDu = totalTrimestriel > 0m;

        trace.Add(new LigneTrace(
            Texte($"Acomptes — Impôt sur le revenu mensuel : assiette × {tauxPourcent:0.##} % / {mensuel.Valeur:0}, arrondi à l'euro"), assietteFonciere,
            tauxPourcent / 100m, irMensuel, refAcompte, CodesTrace.AcomptesIrMensuel));
        trace.Add(new LigneTrace(
            Texte($"Acomptes — Prélèvements sociaux mensuels : assiette × {tauxPs * 100:0.##} % / {mensuel.Valeur:0}, arrondi à l'euro"), assietteFonciere, tauxPs, psMensuel,
            refAcompte + " ; " + refPs, CodesTrace.AcomptesPsMensuel));
        if (assiettePensionsAlimentaires > 0m)
        {
            trace.Add(new LigneTrace(
                "Acomptes — Assiette : pensions alimentaires perçues, montant net imposable (1AO)", assiettePensionsAlimentaires, 0m, assiettePensionsAlimentaires, refAcompte, CodesTrace.AcomptesAssiette));
            trace.Add(new LigneTrace(
                Texte($"Acomptes — Impôt sur le revenu mensuel des pensions alimentaires : assiette × {tauxPourcent:0.##} % / {mensuel.Valeur:0}, arrondi à l'euro"),
                assiettePensionsAlimentaires, tauxPourcent / 100m, irPensionsMensuel, refAcompte, CodesTrace.AcomptesIrMensuel));
        }

        trace.Add(new LigneTrace(
            mensuelDu ? "Acomptes — Total mensuel dû (seuil de 5 € non appliqué : V87, simulateur)" : "Acomptes — Total mensuel nul : aucun acompte", totalMensuel, 0m, mensuelDu ? totalMensuel : 0m,
            seuil.Source.Reference, CodesTrace.AcomptesTotalMensuel));
        trace.Add(new LigneTrace(
            Texte($"Acomptes — Impôt sur le revenu trimestriel : assiette × {tauxPourcent:0.##} % / {trimestriel.Valeur:0}, arrondi à l'euro"), assietteFonciere,
            tauxPourcent / 100m, irTrimestriel, trimestriel.Source.Reference, CodesTrace.AcomptesIrTrimestriel));
        trace.Add(new LigneTrace(
            Texte($"Acomptes — Prélèvements sociaux trimestriels : assiette × {tauxPs * 100:0.##} % / {trimestriel.Valeur:0}, arrondi à l'euro"), assietteFonciere, tauxPs,
            psTrimestriel, trimestriel.Source.Reference + " ; " + refPs, CodesTrace.AcomptesPsTrimestriel));
        trace.Add(new LigneTrace(
            trimestrielDu ? "Acomptes — Total trimestriel dû (seuil de 5 € non appliqué : V87, simulateur)" : "Acomptes — Total trimestriel nul : aucun acompte", totalTrimestriel, 0m,
            trimestrielDu ? totalTrimestriel : 0m, seuil.Source.Reference, CodesTrace.AcomptesTotalTrimestriel));

        return new ResultatAcomptes(
            assietteFonciere, tauxPourcent, irMensuel, psMensuel, totalMensuel, mensuelDu, mensuelDu ? totalMensuel : 0m,
            irTrimestriel, psTrimestriel, totalTrimestriel, trimestrielDu, trimestrielDu ? totalTrimestriel : 0m, trace)
        {
            AssiettePensionsAlimentaires = assiettePensionsAlimentaires,
            IrPensionsAlimentairesMensuel = irPensionsMensuel,
            IrPensionsAlimentairesTrimestriel = irPensionsTrimestriel,
        };
    }

    private static string Texte(FormattableString texte) => texte.ToString(CultureInfo.InvariantCulture);
}
