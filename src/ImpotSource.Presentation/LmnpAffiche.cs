using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Presentation;

/// <summary>Report de déficit de location meublée restant, par année d'origine (R5) : année et ligne affichée (montant restant).</summary>
public sealed record ReportAffiche(int AnneeOrigine, LigneResultat Montant);

/// <summary>
/// Résultat de la location meublée non professionnelle présenté à l'utilisateur (J15, D42) : résultat et assiette des prélèvements sociaux (valeurs du moteur), reports de déficits
/// restants par année d'origine (R5 : affichage ImpotSource, non calculé par le simulateur, V97), alertes (R2 seuils du micro par personne, R7 loueur en meublé professionnel,
/// V98) et mentions. Libellés neutres : « alerte », jamais « vous devez » ni conseil (SPEC § 1). Aucun calcul ici : tout montant vient du moteur.
/// </summary>
public sealed class LmnpAffiche
{
    private LmnpAffiche(
        LigneResultat resultat, LigneResultat assiettePs, IReadOnlyList<ReportAffiche> reports, LigneResultat? soldePerdu, string mentionReports, IReadOnlyList<string> alertes,
        IReadOnlyList<string> mentions)
    {
        Resultat = resultat;
        AssiettePs = assiettePs;
        Reports = reports;
        SoldePerdu = soldePerdu;
        MentionReports = mentionReports;
        Alertes = alertes;
        Mentions = mentions;
    }

    /// <summary>Résultat de la location meublée imposable (revenu brut global, RFR) ; 0 si le résultat du foyer est nul ou déficitaire.</summary>
    public LigneResultat Resultat { get; }

    /// <summary>Assiette des prélèvements sociaux de la location meublée (D42 R4).</summary>
    public LigneResultat AssiettePs { get; }

    /// <summary>Reports restants strictement positifs, du plus ancien au plus récent, déficit de l'année inclus.</summary>
    public IReadOnlyList<ReportAffiche> Reports { get; }

    /// <summary>Solde de la plus ancienne année (5GA) perdu après dix ans ; null s'il est nul.</summary>
    public LigneResultat? SoldePerdu { get; }

    /// <summary>Mention « affichage ImpotSource, non calculé par le simulateur, V97 » ; vide s'il n'y a ni report ni solde perdu.</summary>
    public string MentionReports { get; }

    /// <summary>Alertes (seuils du micro par personne, loueur en meublé professionnel) ; sans effet sur le calcul.</summary>
    public IReadOnlyList<string> Alertes { get; }

    /// <summary>Mentions d'information (contrôle porté sur le bénéfice faute de recettes saisies).</summary>
    public IReadOnlyList<string> Mentions { get; }

    internal static LmnpAffiche Construire(ResultatLmnp r, ParametresLmnp p)
    {
        ArgumentNullException.ThrowIfNull(r);
        ArgumentNullException.ThrowIfNull(p);
        var duree = (int)p.DureeReportAnnees.Valeur;
        var anneeInitiale = p.AnneeRevenus - duree;
        var reports = r.ReportsRestants.Where(x => x.Restant > 0m).Select(x => new ReportAffiche(x.AnneeOrigine, Report(x, p, anneeInitiale))).ToList();
        LigneResultat? perdu = r.SoldePerdu > 0m
            ? Ligne(
                ClesResultat.SoldePerduLmnp,
                string.Create(CultureInfo.InvariantCulture, $"Solde de l'année d'origine {anneeInitiale} ({Code(0)}) perdu : report de {duree} ans écoulé"),
                r.SoldePerdu)
            : null;
        var mention = reports.Count > 0 || perdu is not null
            ? "Reports restants : affichage ImpotSource, non calculé par le simulateur (V97) ; imputation du plus ancien au plus récent, ordre non fixé par le texte (CGI art. 156 I 1° ter)."
            : string.Empty;
        var (alertes, mentions) = Libeller(r.Alertes, p);
        return new LmnpAffiche(
            Ligne(ClesResultat.ResultatLmnp, "Résultat de la location meublée (LMNP)", r.Resultat),
            Ligne(ClesResultat.AssiettePsLmnp, "Assiette des prélèvements sociaux de la location meublée", r.AssiettePs),
            reports, perdu, mention, alertes, mentions);
    }

    internal static LigneResultat Ligne(string cle, string libelle, decimal valeur) => new(cle, libelle, valeur, Formats.Euros(valeur));

    private static string Code(int indice) => "5G" + (char)('A' + indice);

    private static LigneResultat Report(ReportLmnp x, ParametresLmnp p, int anneeInitiale)
    {
        var cle = ClesResultat.ReportLmnp + x.AnneeOrigine.ToString(CultureInfo.InvariantCulture);
        if (x.AnneeOrigine >= p.AnneeRevenus)
        {
            return Ligne(cle, string.Create(CultureInfo.InvariantCulture, $"Déficit de l'année {x.AnneeOrigine} (reportable)"), x.Restant);
        }

        return Ligne(cle, string.Create(CultureInfo.InvariantCulture, $"Report de déficit — année d'origine {x.AnneeOrigine} ({Code(x.AnneeOrigine - anneeInitiale)})"), x.Restant);
    }

    private static (IReadOnlyList<string> Alertes, IReadOnlyList<string> Mentions) Libeller(AlertesLmnp a, ParametresLmnp p)
    {
        var alertes = new List<string>();
        var mentions = new List<string>();
        var seuilMicro = Formats.Euros(p.SeuilMicroRecettes.Valeur);
        var seuilTourisme = Formats.Euros(p.SeuilMicroTourismeNonClasse.Valeur);
        var seuilLmp = Formats.Euros(p.SeuilLmp.Valeur);
        foreach (var nom in a.PersonnesAuDessusSeuilMicro)
        {
            alertes.Add(
                $"Alerte : recettes du micro-BIC de {nom} supérieures au seuil de {seuilMicro}. L'abattement reste appliqué ; la sortie du régime micro dépend des deux années précédentes " +
                "(CGI art. 50-0, 1). Aucun effet sur le calcul.");
        }

        foreach (var nom in a.PersonnesAuDessusSeuilTourismeNonClasse)
        {
            alertes.Add(
                $"Alerte : recettes des meublés de tourisme non classés (5NH + 5NK) de {nom} supérieures au seuil de {seuilTourisme} (CGI art. 50-0, 1). Aucun effet sur le calcul.");
        }

        if (a.Lmp)
        {
            var texte =
                $"Alerte : recettes de location meublée du foyer ({Formats.Euros(a.RecettesFoyer)}) supérieures au seuil de {seuilLmp} et aux revenus d'activité retenus ({Formats.Euros(a.RevenusActivite)}) : " +
                "les conditions du loueur en meublé professionnel (CGI art. 155 IV 2) peuvent être réunies. Ce régime est hors du calcul ; revenus d'activité retenus : traitements, salaires et pensions " +
                "nets, les autres revenus d'activité n'étant pas pris en compte (V98).";
            if (a.ControleSurBeneficeFauteDeRecettes)
            {
                texte += " Du régime réel étant saisi, le bénéfice (5NA + 5NM) sert de minorant des recettes.";
            }

            alertes.Add(texte);
        }
        else if (a.ControleSurBeneficeFauteDeRecettes)
        {
            mentions.Add($"Du régime réel est saisi : le contrôle du seuil de {seuilLmp} porte sur le bénéfice (5NA + 5NM), faute de recettes saisies.");
        }

        return (alertes, mentions);
    }
}
