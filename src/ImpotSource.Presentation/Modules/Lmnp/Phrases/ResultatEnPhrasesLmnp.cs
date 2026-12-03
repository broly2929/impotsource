using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules.Lmnp.Parcours;

namespace ImpotSource.Presentation.Modules.Lmnp.Phrases;

/// <summary>Ligne d'origine du montant cité par une phrase : code, libellé propre au parcours (le terme entre parenthèses de la phrase, jamais un sigle seul), valeur brute lue dans le résultat et affichage mis en forme par <see cref="Formats"/>.</summary>
public sealed record OrigineLmnp(string Code, string Libelle, decimal Valeur, string Affichage);

/// <summary>
/// Phrase du résultat en phrases de la location meublée (D50, J32) : son texte, la ligne d'origine du montant cité et, quand elle existe, la ligne de trace de même code et de même montant. Les phrases sans montant n'ont ni origine ni trace.
/// </summary>
public sealed record PhraseLmnp(string Id, string Texte, OrigineLmnp? Origine, LigneTraceAffichee? Trace)
{
    /// <summary>Vrai si la phrase porte une ligne d'origine.</summary>
    public bool ADesOrigine => Origine is not null;

    /// <summary>Vrai si une ligne de trace correspond.</summary>
    public bool ATrace => Trace is not null;

    /// <summary>« Libellé de la ligne : montant » ; vide sans origine.</summary>
    public string TexteOrigine => Origine is null ? string.Empty : string.Concat(Origine.Libelle, " : ", Origine.Affichage);

    /// <summary>« Libellé de la trace : montant (référence) » ; vide sans trace.</summary>
    public string TexteTrace => Trace is null ? string.Empty : string.Concat(Trace.Libelle, " : ", Trace.Montant, " (", Trace.Reference, ")");
}

/// <summary>
/// Résultat en phrases du parcours « Location meublée » (D50, J32). Elle ne calcule rien : chaque montant cité est lu dans le résultat du module (résultat par titulaire, par bien, reprise, contrôle du cumul) ou dans le résultat de l'impôt transmis par
/// le contrat neutre ; seuls des tests de signe ou de nullité choisissent les phrases, jamais une différence « avec ou sans ». Les messages du module et de l'impôt sont repris tels quels. Textes : rapport du verificateur-fiscal du 2026-12-03 (§ C),
/// mot pour mot (<see cref="GabaritsPhrasesLmnp"/>).
/// </summary>
public sealed class ResultatEnPhrasesLmnp
{
    /// <summary>Titre de la zone repliable de chaque phrase : « D'où vient ce montant ? ».</summary>
    public const string TitreOrigine = "D'où vient ce montant ?";

    /// <summary>Titre du bloc.</summary>
    public const string Titre = "Votre résultat en phrases";

    /// <summary>Mention légale de SPEC § 1.</summary>
    public const string MentionLegale = GabaritsPhrasesLmnp.MentionLegale;

    /// <summary>Seconde mention du bloc.</summary>
    public const string MentionNeConseillePas = GabaritsPhrasesLmnp.MentionNeConseillePas;

    private const string LibelleMicro = "Location meublée — Abattement micro-BIC";

    private ResultatEnPhrasesLmnp(IReadOnlyList<PhraseLmnp> phrases, bool estCalcule)
    {
        Phrases = phrases;
        EstCalcule = estCalcule;
    }

    /// <summary>Phrases dans l'ordre d'affichage.</summary>
    public IReadOnlyList<PhraseLmnp> Phrases { get; }

    /// <summary>Vrai si les phrases viennent d'un résultat calculé du module.</summary>
    public bool EstCalcule { get; }

    private static string Remplir(string gabarit, params (string Jeton, string Valeur)[] jetons) =>
        jetons.Aggregate(gabarit, (texte, j) => texte.Replace(string.Concat("{", j.Jeton, "}"), j.Valeur, StringComparison.Ordinal));

    private static string Personne(TitulaireLmnp titulaire) => titulaire switch
    {
        TitulaireLmnp.Declarant1 => "le déclarant 1",
        TitulaireLmnp.Declarant2 => "le déclarant 2",
        _ => "les personnes à charge",
    };

    /// <summary>Construit les phrases à partir du module (montants lus dans ses résultats) et du résultat de l'impôt transmis par le contrat neutre.</summary>
    public static ResultatEnPhrasesLmnp Construire(ModuleLmnp module)
    {
        ArgumentNullException.ThrowIfNull(module);
        var annee = module.Exercice.ToString(CultureInfo.InvariantCulture);
        var phrases = new List<PhraseLmnp>();
        var trace = module.Trace;

        LigneTraceAffichee? Trace(string code, decimal valeur) => trace.FirstOrDefault(t => t.Code == code && t.MontantBrut == valeur);

        void Ajouter(string id, string texte, string code, string libelle, decimal valeur, string affichage, string? codeTrace = null) =>
            phrases.Add(new PhraseLmnp(id, texte, new OrigineLmnp(code, libelle, valeur, affichage), codeTrace is null ? null : Trace(codeTrace, valeur)));

        void Simple(string id, string texte) => phrases.Add(new PhraseLmnp(id, texte, null, null));

        var aResultat = module.EstCalcule && module.ResultatsTitulaires.Any();
        if (module.EstIncomplet)
        {
            Simple("neutre", GabaritsPhrasesLmnp.ModuleIncomplet);
        }
        else if (module.EstRefuse)
        {
            Simple("refus", module.MessageEtat);
        }

        if (aResultat)
        {
            foreach (var t in module.ResultatsTitulaires)
            {
                var jetons = new[] { ("personne", Personne(t.Titulaire)), ("N", annee), ("MontantAffecte", t.MontantAffecte), ("CaseAffectation", t.CaseAffectation) };
                if (t.MontantAffecteBrut == decimal.Zero)
                {
                    Simple("L1c", Remplir(GabaritsPhrasesLmnp.L1c, jetons));
                }
                else
                {
                    Ajouter(t.Benefice ? "L1" : "L1b", Remplir(t.Benefice ? GabaritsPhrasesLmnp.L1 : GabaritsPhrasesLmnp.L1b, jetons), CodesTrace.LmnpResAffectation, "Montant affecté à la case", t.MontantAffecteBrut, t.MontantAffecte, CodesTrace.LmnpResAffectation);
                    if (!t.Benefice)
                    {
                        Simple("L1d", GabaritsPhrasesLmnp.L1d);
                    }
                }

                Ajouter("L2", Remplir(GabaritsPhrasesLmnp.L2, ("Recettes", t.Recettes), ("Charges", t.Charges)), CodesTrace.LmnpResRecettes, "Recettes", t.RecettesBrut, t.Recettes, CodesTrace.LmnpResRecettes);
                Ajouter("L3", Remplir(GabaritsPhrasesLmnp.L3, ("Dotation", t.Dotation), ("DotationDeduite", t.DotationDeduite)), CodesTrace.LmnpResDotation, "Dotation aux amortissements", t.DotationBrut, t.Dotation, CodesTrace.LmnpResDotation);
                if (t.DiffereBrut > decimal.Zero)
                {
                    Ajouter("L4", Remplir(GabaritsPhrasesLmnp.L4, ("Limite", t.Limite), ("Differe", t.Differe)), CodesTrace.LmnpResPlafond, "Limite de déduction de l'amortissement", t.LimiteBrut, t.Limite, CodesTrace.LmnpResPlafond);
                }

                if (t.DifferesImputesBrut > decimal.Zero)
                {
                    Ajouter("L5", Remplir(GabaritsPhrasesLmnp.L5, ("DifferesImputes", t.DifferesImputes)), CodesTrace.LmnpResDifferes, "Amortissements différés imputés", t.DifferesImputesBrut, t.DifferesImputes);
                }
            }

            foreach (var b in module.ResultatsBiens.Where(b => b.Suivi.StockFinBrut > decimal.Zero))
            {
                Ajouter("L6", Remplir(GabaritsPhrasesLmnp.L6, ("Libelle", b.Libelle), ("N", annee), ("StockFin", b.Suivi.StockFin)), CodesTrace.LmnpResStockFin, "Amortissement différé restant", b.Suivi.StockFinBrut, b.Suivi.StockFin, CodesTrace.LmnpResStockFin);
            }

            if (module.Reprise is { } reprise)
            {
                if (reprise.DeficitsImputesBrut > decimal.Zero)
                {
                    Ajouter("L7", Remplir(GabaritsPhrasesLmnp.L7, ("DeficitsImputes", reprise.DeficitsImputes), ("N", annee)), CodesTrace.LmnpResReprise, "Déficits antérieurs imputés", reprise.DeficitsImputesBrut, reprise.DeficitsImputes, CodesTrace.LmnpResReprise);
                }

                foreach (var d in reprise.Deficits.Where(d => d.AnneeOrigine == module.Exercice && d.MontantBrut > decimal.Zero))
                {
                    Ajouter("L8", Remplir(GabaritsPhrasesLmnp.L8, ("N", annee), ("Montant", d.Montant)), CodesTrace.LmnpResReprise, "Déficit reportable", d.MontantBrut, d.Montant);
                }

                if (reprise.SoldePerduBrut > decimal.Zero)
                {
                    var annee5Ga = module.Deficits.First().AnneeOrigine.ToString(CultureInfo.InvariantCulture);
                    Ajouter("L9", Remplir(GabaritsPhrasesLmnp.L9, ("SoldePerdu", reprise.SoldePerdu), ("année de 5GA", annee5Ga)), CodesTrace.LmnpResReprise, "Déficit perdu", reprise.SoldePerduBrut, reprise.SoldePerdu);
                }
            }

            foreach (var alerte in module.AlertesCotisations)
            {
                Simple("L10", alerte);
            }

            if (!string.IsNullOrEmpty(module.MentionCessionHorsPerimetre))
            {
                Simple("L10", module.MentionCessionHorsPerimetre);
            }

            foreach (var c in module.ControleCumulComptable)
            {
                Simple("L11", Remplir(GabaritsPhrasesLmnp.L11, ("Bien", c.Bien), ("AmortDebutCalcule", c.AmortDebutCalcule), ("CumulComptable", c.CumulComptable), ("Ecart", c.Ecart)));
                if (!string.IsNullOrEmpty(c.Note))
                {
                    Simple("L11-note", c.Note);
                }
            }

            Simple(ADesCasADifferer(module) ? "L12" : "L12b", ADesCasADifferer(module) ? GabaritsPhrasesLmnp.L12 : GabaritsPhrasesLmnp.L12b);
        }

        AjouterImpot(module, phrases, Ajouter, Simple);
        return new ResultatEnPhrasesLmnp(phrases, aResultat);
    }

    /// <summary>Vrai si au moins une case à reprendre diffère, en texte, de la même case de la saisie de l'impôt (égalité de textes, aucun calcul) ; vrai aussi sans saisie de l'impôt connue.</summary>
    private static bool ADesCasADifferer(ModuleLmnp module) =>
        module.CasesPourIr is not { } reprise || module.Parcours?.Saisie is not SaisieLmnp saisie || reprise.Cases.Any(c => c.Valeur != ValidationSaisie.Normaliser(saisie.Ir[c.Code].Texte));

    private static void AjouterImpot(ModuleLmnp module, List<PhraseLmnp> phrases, Action<string, string, string, string, decimal, string, string?> ajouter, Action<string, string> simple)
    {
        var annee = module.Exercice.ToString(CultureInfo.InvariantCulture);
        var ir = module.ResultatIr;
        if (ir is null)
        {
            return;
        }

        var noms = new[] { "vous", "votre conjoint ou partenaire", "les personnes à votre charge" };
        var gabarits = new[] { GabaritsPhrasesLmnp.MN, GabaritsPhrasesLmnp.MO, GabaritsPhrasesLmnp.MP };
        var parcours = module.Parcours;
        var colonnes = new[] { nameof(IdQuestionLmnp.A1N), nameof(IdQuestionLmnp.A1O), nameof(IdQuestionLmnp.A1P) };
        var resultat = ir.Resultat;
        var personnes = resultat?.Moteur.RevenuImposable.Lmnp?.Personnes ?? [];
        foreach (var (id, nom, rang) in colonnes.Select((c, i) => (c, noms[i], i)))
        {
            if (rang < personnes.Count && personnes[rang].RecettesMicro > decimal.Zero)
            {
                var p = personnes[rang];
                var origine = new OrigineLmnp("micro.recettes", "Recettes du régime simplifié", p.RecettesMicro, Formats.Euros(p.RecettesMicro));
                var trace = resultat!.Trace.FirstOrDefault(t => t.Libelle.StartsWith(LibelleMicro, StringComparison.Ordinal) && t.MontantBrut == p.AbattementMicro);
                var texte = Remplir(gabarits[rang], ("personne", nom), ("RecettesMicro", Formats.Euros(p.RecettesMicro)), ("AbattementMicro", Formats.Euros(p.AbattementMicro)), ("MicroNet", Formats.Euros(p.MicroNet)));
                phrases.Add(new PhraseLmnp("M", texte, origine, trace));
            }

            if (parcours is not null && parcours[id].Reponse == "reelCalcule")
            {
                simple("Rc", Remplir(GabaritsPhrasesLmnp.Rc, ("personne", nom)));
            }
        }

        if (ir.Refuse)
        {
            foreach (var (message, rang) in ir.Messages.Select((m, i) => (m, i)))
            {
                simple(string.Concat("ir-refus", rang.ToString(CultureInfo.InvariantCulture)), message);
            }

            return;
        }

        if (resultat is null)
        {
            simple("ir-non-calcule", GabaritsPhrasesLmnp.IrNonCalcule);
            return;
        }

        if (resultat.Lmnp is not { } lmnp)
        {
            return;
        }

        LigneTraceAffichee? Trace(string code, decimal valeur) => resultat.Trace.FirstOrDefault(t => t.Code == code && t.MontantBrut == valeur);

        void Ligne(string id, string gabarit, LigneResultat ligne, string? codeTrace = null) =>
            phrases.Add(new PhraseLmnp(id, Remplir(gabarit, ("X", ligne.Affichage), ("N", annee)), new OrigineLmnp(ligne.Cle, ligne.Libelle, ligne.Valeur, ligne.Affichage), codeTrace is null ? null : Trace(codeTrace, ligne.Valeur)));

        Ligne(lmnp.Resultat.Valeur > decimal.Zero ? "I1" : "I1b", lmnp.Resultat.Valeur > decimal.Zero ? GabaritsPhrasesLmnp.I1 : GabaritsPhrasesLmnp.I1b, lmnp.Resultat);
        if (lmnp.AssiettePs.Valeur > decimal.Zero)
        {
            Ligne("I2", GabaritsPhrasesLmnp.I2, lmnp.AssiettePs);
        }
        else if (lmnp.Resultat.Valeur > decimal.Zero)
        {
            simple("I2b", GabaritsPhrasesLmnp.I2b);
        }

        foreach (var report in lmnp.Reports)
        {
            phrases.Add(new PhraseLmnp("I3", Remplir(GabaritsPhrasesLmnp.I3, ("libellé de la ligne", report.Montant.Libelle), ("montant", report.Montant.Affichage)), new OrigineLmnp(report.Montant.Cle, report.Montant.Libelle, report.Montant.Valeur, report.Montant.Affichage), null));
        }

        if (lmnp.SoldePerdu is { } perdu)
        {
            phrases.Add(new PhraseLmnp("I3", Remplir(GabaritsPhrasesLmnp.I3, ("libellé de la ligne", perdu.Libelle), ("montant", perdu.Affichage)), new OrigineLmnp(perdu.Cle, perdu.Libelle, perdu.Valeur, perdu.Affichage), null));
        }

        if (!string.IsNullOrEmpty(lmnp.MentionReports))
        {
            simple("I3-mention", lmnp.MentionReports);
        }

        var impot = resultat.Ligne(ClesResultat.ImpotNet);
        if (impot.Valeur >= decimal.Zero)
        {
            Ligne("I4", GabaritsPhrasesLmnp.I4, impot, CodesTrace.FoyerImpotNet);
        }
        else
        {
            Ligne("I4b", GabaritsPhrasesLmnp.I4b, resultat.Ligne(ClesResultat.Restitution), CodesTrace.FoyerRestitution);
        }

        var sociaux = resultat.Ligne(ClesResultat.PrelevementsSociaux);
        if (sociaux.Valeur > decimal.Zero)
        {
            Ligne("I5", GabaritsPhrasesLmnp.I5, sociaux);
        }

        foreach (var alerte in lmnp.Alertes.Concat(lmnp.Mentions))
        {
            simple("I6", alerte);
        }
    }
}
