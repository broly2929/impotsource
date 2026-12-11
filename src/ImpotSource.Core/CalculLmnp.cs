using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>Location meublée non professionnelle d'une colonne (déclarant 1, déclarant 2, personnes à charge).</summary>
/// <param name="Personne">Libellé de la colonne.</param>
/// <param name="RecettesMicro">Recettes du micro-BIC (5NG à 5NL).</param>
/// <param name="AbattementMicro">Abattements du micro-BIC, un par groupe de taux, arrondis à l'euro, minimum de 305 € compris.</param>
/// <param name="MicroNet">Recettes − abattements.</param>
/// <param name="MicroPartPs">Part du micro net soumise aux prélèvements sociaux (recettes 5xG, 5xH, 5xI au prorata de leur groupe), arrondie à l'euro.</param>
/// <param name="PartSoumiseAuxPs">5xA − 5xY + part du micro soumise aux PS (S de la personne).</param>
/// <param name="PartHorsPs">5xM − 5xWE + part du micro soumise aux cotisations sociales (C de la personne).</param>
/// <param name="ResultatPas">Part de la personne dans la base du prélèvement à la source : résultat plancher 0, réduit au prorata des déficits antérieurs imputés (NON SOURCÉ hors L07 : V99).</param>
public sealed record ResultatLmnpPersonne(
    string Personne, decimal RecettesMicro, decimal AbattementMicro, decimal MicroNet, decimal MicroPartPs, decimal PartSoumiseAuxPs, decimal PartHorsPs, decimal ResultatPas)
{
    /// <summary>Résultat de la personne avant compensation au niveau du foyer.</summary>
    public decimal Resultat => PartSoumiseAuxPs + PartHorsPs;
}

/// <summary>Déficit reportable restant à la fin de l'année, par année d'origine.</summary>
public sealed record ReportLmnp(int AnneeOrigine, decimal Restant);

/// <summary>
/// Alertes sans effet de calcul (D42 R7) : seuils du micro-BIC par personne (CGI art. 50-0, 1) et conditions du loueur en meublé professionnel (art. 155 IV 2 ; V98).
/// </summary>
/// <param name="PersonnesAuDessusSeuilMicro">Personnes dont les recettes micro excèdent 77 700 €.</param>
/// <param name="PersonnesAuDessusSeuilTourismeNonClasse">Personnes dont les recettes 5NH + 5NK excèdent 15 000 €.</param>
/// <param name="RecettesFoyer">Recettes micro de toutes les personnes + bénéfices du réel (5NA, 5NM), minorant des recettes.</param>
/// <param name="RevenusActivite">Revenus d'activité du foyer comparés (traitements, salaires et pensions nets catégoriels : V98).</param>
/// <param name="Lmp">Les recettes excèdent 23 000 € et les revenus d'activité du foyer.</param>
/// <param name="ControleSurBeneficeFauteDeRecettes">Du réel est saisi : le contrôle porte sur le bénéfice, faute de recettes.</param>
/// <param name="PersonnesAuDessusSeuilTourismeClasse">Revenus 2024 : personnes dont les recettes des chambres d'hôtes et meublés de tourisme classés (5NG + 5NJ) excèdent 188 700 € ; vide en 2025.</param>
public sealed record AlertesLmnp(
    IReadOnlyList<string> PersonnesAuDessusSeuilMicro, IReadOnlyList<string> PersonnesAuDessusSeuilTourismeNonClasse, decimal RecettesFoyer, decimal RevenusActivite,
    bool Lmp, bool ControleSurBeneficeFauteDeRecettes, IReadOnlyList<string>? PersonnesAuDessusSeuilTourismeClasse = null)
{
    public IReadOnlyList<string> PersonnesAuDessusSeuilTourismeClasse { get; init; } = PersonnesAuDessusSeuilTourismeClasse ?? Array.Empty<string>();
}

/// <summary>Résultat de la location meublée non professionnelle du foyer (jalon J15, D42 R1 à R7).</summary>
/// <param name="Personnes">Trois entrées : déclarant 1, déclarant 2, personnes à charge.</param>
/// <param name="PartSoumiseAuxPs">S : somme des parts soumises aux prélèvements sociaux.</param>
/// <param name="PartHorsPs">C : somme des parts soumises aux cotisations sociales.</param>
/// <param name="ResultatAvantReports">R = S + C (compensation au niveau du foyer) ; négatif = déficit.</param>
/// <param name="DeficitsImputes">Déficits antérieurs 5GA à 5GJ imputés (si R &gt; 0), du plus ancien au plus récent.</param>
/// <param name="Resultat">Résultat LMNP imposable : R − déficits imputés, 0 si R ≤ 0 ; entre au revenu brut global et au RFR.</param>
/// <param name="DeficitAnnee">−R si R &lt; 0 : déficit de l'année, reportable ; jamais imputé sur le revenu global.</param>
/// <param name="AssiettePs">Assiette des prélèvements sociaux : S × résultat / R arrondi, 0 si S ≤ 0 ou R ≤ 0 ; s'ajoute aux revenus du patrimoine.</param>
/// <param name="ResultatPas">Base du prélèvement à la source : somme des résultats positifs par personne, moins les déficits imputés, plancher 0 (V99).</param>
/// <param name="ReportsRestants">Reports restants par année d'origine, du plus ancien au plus récent, déficit de l'année inclus (V97).</param>
/// <param name="SoldePerdu">Solde non imputé de la plus ancienne année (5GA), perdu après dix ans.</param>
public sealed record ResultatLmnp(
    IReadOnlyList<ResultatLmnpPersonne> Personnes, decimal PartSoumiseAuxPs, decimal PartHorsPs, decimal ResultatAvantReports, decimal DeficitsImputes, decimal Resultat,
    decimal DeficitAnnee, decimal AssiettePs, decimal ResultatPas, IReadOnlyList<ReportLmnp> ReportsRestants, decimal SoldePerdu, AlertesLmnp Alertes,
    IReadOnlyList<LigneTrace> Trace);

/// <summary>Location meublée non professionnelle : micro-BIC, résultat du foyer, déficits, assiette des PS, alertes (D42). Fonction pure.</summary>
public static class CalculLmnp
{
    private static readonly string[] Noms = { "Déclarant 1", "Déclarant 2", "Personnes à charge" };

    private static string Texte(FormattableString texte) => texte.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// R1 micro par personne et par groupe de taux (abattement = max(arrondi(taux × recettes), min(305, recettes)), arrondi à l'euro, 0,50 vers le haut ; part soumise aux PS au prorata) ;
    /// R3 résultat du foyer ; R4 assiette des PS ; R5 reports restants ; R7 alertes. Le résultat n'est jamais négatif ; un déficit n'est pas imputé sur le revenu global.
    /// </summary>
    /// <param name="revenusActiviteNets">Revenus d'activité nets catégoriels du foyer pour la comparaison LMP (V98).</param>
    /// <exception cref="ArgumentException">Durée du report des déficits incompatible avec les cases 5GA à 5GJ.</exception>
    public static ResultatLmnp Calculer(LocationMeubleeFoyer cases, ParametresLmnp parametres, decimal revenusActiviteNets = 0m)
    {
        ArgumentNullException.ThrowIfNull(cases);
        ArgumentNullException.ThrowIfNull(parametres);
        var colonnes = new[] { cases.Declarant1, cases.Declarant2, cases.PersonnesACharge };
        var trace = new List<LigneTrace>();
        var personnes = new List<ResultatLmnpPersonne>();
        for (var i = 0; i < colonnes.Length; i++)
        {
            personnes.Add(Personne(Noms[i], colonnes[i], parametres, trace));
        }

        var s = personnes.Sum(p => p.PartSoumiseAuxPs);
        var c = personnes.Sum(p => p.PartHorsPs);
        var r = s + c;
        var reference = parametres.DureeReportAnnees.Source.Reference;
        var report = Reports(cases.Deficits, r, parametres);
        var resultat = r > 0m ? r - report.Imputes : 0m;
        var deficitAnnee = r < 0m ? -r : 0m;
        var assiette = s > 0m && r > 0m ? Montants.Euro(s * resultat / r) : 0m;
        var positifs = personnes.Sum(p => Math.Max(0m, p.Resultat));
        var resultatPas = Math.Max(0m, positifs - report.Imputes);
        var avecPas = personnes.Select(p => p with { ResultatPas = positifs > 0m ? Math.Max(0m, p.Resultat) * resultatPas / positifs : 0m }).ToList();
        var alertes = Alertes(colonnes, parametres, revenusActiviteNets);

        var avecSaisie = !cases.Vide;
        if (avecSaisie)
        {
            trace.Add(new LigneTrace("Location meublée — Part soumise aux prélèvements sociaux S (5NA − 5NY + part du micro soumise aux PS)", s, 0m, s, parametres.MinimumAbattement.Source.Reference));
            trace.Add(new LigneTrace("Location meublée — Part soumise aux cotisations sociales C (5NM − 5WE + part du micro soumise aux cotisations)", c, 0m, c, parametres.MinimumAbattement.Source.Reference));
            trace.Add(new LigneTrace(
                "Location meublée — Résultat du foyer R = S + C (compensation au niveau du foyer, déficits du foyer)", s, 0m, r, reference));
            if (r <= 0m)
            {
                trace.Add(new LigneTrace(
                    "Location meublée — Résultat nul ou déficitaire : déficit de l'année reportable, déficits antérieurs 5GA à 5GJ non utilisés, aucune imputation sur le revenu global",
                    r, 0m, deficitAnnee, reference));
            }
            else if (cases.Deficits.ParAnnee.Any(m => m > 0m))
            {
                trace.Add(new LigneTrace(
                    "Location meublée — Déficits antérieurs imputés (5GA à 5GJ, du plus ancien au plus récent : V97)", r, 0m, report.Imputes, reference + " ; docs/fiscal/a-verifier-simulateur.md V97"));
            }

            trace.Add(new LigneTrace("Location meublée — Résultat imposable (revenu brut global, RFR)", r, 0m, resultat, reference));
            trace.Add(new LigneTrace(
                "Location meublée — Assiette des prélèvements sociaux (S × résultat / R, arrondie à l'euro, 0,50 vers le haut)", resultat, 0m, assiette,
                parametres.MinimumAbattement.Source.Reference + " ; " + Montants.ReferenceArrondi("L10")));
            if (resultatPas != resultat)
            {
                trace.Add(new LigneTrace(
                    "Location meublée — Base du prélèvement à la source : résultats positifs par personne, sans compensation entre personnes, moins les déficits imputés (V99)",
                    positifs, 0m, resultatPas, reference + " ; docs/fiscal/a-verifier-simulateur.md V99 ; simulateur officiel, cas L07"));
            }

            foreach (var rep in report.Restants.Where(x => x.Restant > 0m))
            {
                trace.Add(new LigneTrace(
                    Texte($"Location meublée — Report restant de l'année d'origine {rep.AnneeOrigine}"), rep.Restant, 0m, rep.Restant, reference));
            }

            if (report.Perdu > 0m)
            {
                trace.Add(new LigneTrace(
                    Texte($"Location meublée — Solde de l'année {parametres.AnneeRevenus - (int)parametres.DureeReportAnnees.Valeur} (5GA) perdu : dix ans écoulés (156 I 1° ter)"),
                    report.Perdu, 0m, report.Perdu, reference));
            }
        }

        AjouterAlertes(alertes, parametres, trace);
        return new ResultatLmnp(avecPas, s, c, r, report.Imputes, resultat, deficitAnnee, assiette, resultatPas, report.Restants, report.Perdu, alertes, trace);
    }

    private sealed record Groupe(decimal Recettes, decimal Abattement, decimal Net, decimal PartPs);

    /// <summary>Abattement = max(arrondi(taux × R), min(305, R)) ; part soumise aux PS = arrondi(net × recettes soumises aux PS / R).</summary>
    private static Groupe CalculerGroupe(decimal recettesPs, decimal recettesCotisations, ParametreFiscal taux, ParametresLmnp p)
    {
        var recettes = recettesPs + recettesCotisations;
        if (recettes == 0m)
        {
            return new Groupe(0m, 0m, 0m, 0m);
        }

        var abattement = Math.Max(Montants.Euro(taux.Valeur * recettes), Math.Min(p.MinimumAbattement.Valeur, recettes));
        var net = recettes - abattement;
        return new Groupe(recettes, abattement, net, Montants.Euro(net * recettesPs / recettes));
    }

    /// <summary>
    /// Groupes de taux de la personne : les trois lignes de recettes (classé, autres, non classé) dont le taux d'abattement est identique forment un seul groupe, donc un seul
    /// abattement minimal et un seul prorata des prélèvements sociaux (CGI art. 50-0 : « par groupe de taux »). Revenus 2025 : classé et autres à 50 %, non classé à 30 % ;
    /// revenus 2024 : classé à 71 %, autres et non classé à 50 %. Ordre : première apparition dans (classé, autres, non classé).
    /// </summary>
    private static List<(Groupe Groupe, ParametreFiscal Taux)> Groupes(LocationMeubleePersonne c, ParametresLmnp p)
    {
        var lignes = new (decimal Ps, decimal Cotisations, ParametreFiscal Taux)[]
        {
            (c.RecettesTourismeClasse, c.RecettesTourismeClasseCotisations, p.TauxTourismeClasse),
            (c.RecettesAutres, c.RecettesAutresCotisations, p.TauxAutres),
            (c.RecettesTourismeNonClasse, c.RecettesTourismeNonClasseCotisations, p.TauxTourismeNonClasse),
        };
        return lignes
            .GroupBy(l => l.Taux.Valeur)
            .Select(g => (CalculerGroupe(g.Sum(l => l.Ps), g.Sum(l => l.Cotisations), g.First().Taux, p), g.First().Taux))
            .ToList();
    }

    private static ResultatLmnpPersonne Personne(string nom, LocationMeubleePersonne c, ParametresLmnp p, List<LigneTrace> trace)
    {
        var groupes = Groupes(c, p);
        foreach (var (groupe, taux) in groupes)
        {
            TracerGroupe(nom, groupe, taux, p, trace);
        }

        var micro = groupes.Sum(g => g.Groupe.Net);
        var partPs = groupes.Sum(g => g.Groupe.PartPs);
        var soumis = c.BeneficeReel - c.DeficitReel + partPs;
        var hors = c.BeneficeReelCotisations - c.DeficitReelCotisations + (micro - partPs);
        if (c.BeneficesReel > 0m || c.DeficitReel > 0m || c.DeficitReelCotisations > 0m)
        {
            trace.Add(new LigneTrace(
                Texte($"Location meublée — {nom} : résultat du régime réel (bénéfices 5NA + 5NM − déficits 5NY + 5WE)"),
                c.BeneficesReel, 0m, c.BeneficesReel - c.DeficitReel - c.DeficitReelCotisations, p.MinimumAbattement.Source.Reference));
        }

        return new ResultatLmnpPersonne(nom, groupes.Sum(g => g.Groupe.Recettes), groupes.Sum(g => g.Groupe.Abattement), micro, partPs, soumis, hors, 0m);
    }

    private static void TracerGroupe(string nom, Groupe g, ParametreFiscal taux, ParametresLmnp p, List<LigneTrace> trace)
    {
        if (g.Recettes == 0m)
        {
            return;
        }

        var libelleTaux = Montants.Pct(taux.Valeur);
        trace.Add(new LigneTrace(
            Texte($"Location meublée — Abattement micro-BIC de {libelleTaux} de {nom} (minimum de {p.MinimumAbattement.Valeur:0} € par personne et par groupe de taux), arrondi à l'euro"),
            g.Recettes, taux.Valeur, g.Abattement, taux.Source.Reference + " ; " + p.MinimumAbattement.Source.Reference + " ; " + Montants.ReferenceArrondi("L01, L02, L20")));
        trace.Add(new LigneTrace(
            Texte($"Location meublée — Résultat micro-BIC net de {nom} (groupe {libelleTaux}) ; part soumise aux prélèvements sociaux : {g.PartPs:0}"),
            g.Recettes, 0m, g.Net, taux.Source.Reference + " ; " + Montants.ReferenceArrondi("L22")));
    }

    internal sealed record Imputation(decimal Imputes, IReadOnlyList<ReportLmnp> Restants, decimal Perdu);

    /// <summary>
    /// R5 : imputation du plus ancien au plus récent (ordre non fixé par le texte : V97) ; le solde de la plus ancienne année est perdu après dix ans ;
    /// le déficit de l'année s'ajoute aux reports restants.
    /// </summary>
    private static Imputation Reports(DeficitsAnterieursLmnp deficits, decimal resultatAvantReports, ParametresLmnp p)
        => Reports(deficits, resultatAvantReports, p.AnneeRevenus, p.DureeReportAnnees.Valeur);

    /// <summary>Règle R5 pour une année de revenus donnée ; réutilisée par la reprise d'un exercice sur le suivant (J19) pour ne pas dupliquer l'imputation.</summary>
    internal static Imputation Reports(DeficitsAnterieursLmnp deficits, decimal resultatAvantReports, int anneeRevenus, decimal dureeReportAnnees)
    {
        var montants = deficits.ParAnnee.ToArray();
        if (dureeReportAnnees != montants.Length)
        {
            throw new ArgumentException("La durée du report des déficits ne correspond pas aux cases 5GA à 5GJ.", nameof(dureeReportAnnees));
        }

        var anneeInitiale = anneeRevenus - montants.Length;
        var aImputer = resultatAvantReports > 0m ? Math.Min(montants.Sum(), resultatAvantReports) : 0m;
        var reste = aImputer;
        var restants = new List<ReportLmnp>();
        var perdu = 0m;
        for (var i = 0; i < montants.Length; i++)
        {
            var pris = Math.Min(montants[i], reste);
            reste -= pris;
            var restant = montants[i] - pris;
            if (i == 0)
            {
                perdu = restant;
            }
            else
            {
                restants.Add(new ReportLmnp(anneeInitiale + i, restant));
            }
        }

        restants.Add(new ReportLmnp(anneeRevenus, resultatAvantReports < 0m ? -resultatAvantReports : 0m));
        return new Imputation(aImputer, restants, perdu);
    }

    private static AlertesLmnp Alertes(LocationMeubleePersonne[] colonnes, ParametresLmnp p, decimal revenusActivite)
    {
        var seuilMicro = new List<string>();
        var seuilTourisme = new List<string>();
        var seuilClasse = new List<string>();
        for (var i = 0; i < colonnes.Length; i++)
        {
            var c = colonnes[i];
            if (p.SeuilMicroTourismeClasse is { } seuilPropre)
            {
                // Deux seuils distincts (revenus 2024) : chambres d'hôtes et meublés de tourisme classés d'un côté, cas général de l'autre ; le cumul des deux n'est pas modélisé.
                var classe = c.RecettesTourismeClasse + c.RecettesTourismeClasseCotisations;
                if (c.RecettesMicro - classe > p.SeuilMicroRecettes.Valeur)
                {
                    seuilMicro.Add(Noms[i]);
                }

                if (classe > seuilPropre.Valeur)
                {
                    seuilClasse.Add(Noms[i]);
                }
            }
            else if (c.RecettesMicro > p.SeuilMicroRecettes.Valeur)
            {
                seuilMicro.Add(Noms[i]);
            }

            if (p.SeuilTourismeNonClasseApplicable && c.RecettesTourismeNonClasseTotal > p.SeuilMicroTourismeNonClasse.Valeur)
            {
                seuilTourisme.Add(Noms[i]);
            }
        }

        var benefices = colonnes.Sum(x => x.BeneficesReel);
        var recettes = colonnes.Sum(x => x.RecettesMicro) + benefices;
        var lmp = recettes > p.SeuilLmp.Valeur && recettes > revenusActivite;
        return new AlertesLmnp(seuilMicro, seuilTourisme, recettes, revenusActivite, lmp, benefices > 0m, seuilClasse);
    }

    private static void AjouterAlertes(AlertesLmnp a, ParametresLmnp p, List<LigneTrace> trace)
    {
        foreach (var nom in a.PersonnesAuDessusSeuilMicro)
        {
            trace.Add(new LigneTrace(
                Texte($"Location meublée — Alerte : recettes micro de {nom} au-delà de {p.SeuilMicroRecettes.Valeur:0} € ; abattement conservé, sortie du régime selon les années précédentes (aucun effet de calcul)"),
                p.SeuilMicroRecettes.Valeur, 0m, 0m, p.SeuilMicroRecettes.Source.Reference));
        }

        foreach (var nom in a.PersonnesAuDessusSeuilTourismeNonClasse)
        {
            trace.Add(new LigneTrace(
                Texte($"Location meublée — Alerte : recettes des meublés de tourisme non classés (5NH + 5NK) de {nom} au-delà de {p.SeuilMicroTourismeNonClasse.Valeur:0} € (aucun effet de calcul)"),
                p.SeuilMicroTourismeNonClasse.Valeur, 0m, 0m, p.SeuilMicroTourismeNonClasse.Source.Reference));
        }

        if (p.SeuilMicroTourismeClasse is { } seuilPropre)
        {
            foreach (var nom in a.PersonnesAuDessusSeuilTourismeClasse)
            {
                trace.Add(new LigneTrace(
                    Texte($"Location meublée — Alerte : recettes des chambres d'hôtes et meublés de tourisme classés de {nom} au-delà de {seuilPropre.Valeur:0} € ; abattement conservé (aucun effet de calcul)"),
                    seuilPropre.Valeur, 0m, 0m, seuilPropre.Source.Reference));
            }
        }

        if (a.Lmp)
        {
            trace.Add(new LigneTrace(
                Texte($"Location meublée — Alerte loueur en meublé professionnel : recettes du foyer au-delà de {p.SeuilLmp.Valeur:0} € et des revenus d'activité nets (V98) ; le LMP reste hors périmètre, aucun effet de calcul"),
                a.RecettesFoyer, 0m, a.RevenusActivite, p.SeuilLmp.Source.Reference + " ; docs/fiscal/a-verifier-simulateur.md V98"));
        }

        if (a.ControleSurBeneficeFauteDeRecettes)
        {
            trace.Add(new LigneTrace(
                "Location meublée — Régime réel saisi : le contrôle des seuils porte sur le bénéfice (5NA + 5NM), faute de recettes saisies", a.RecettesFoyer, 0m, 0m,
                p.SeuilLmp.Source.Reference));
        }
    }
}
