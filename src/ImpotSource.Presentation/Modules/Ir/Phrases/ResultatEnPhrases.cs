using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Presentation.Modules.Ir.Phrases;

/// <summary>
/// Phrase du résultat en phrases (D50, choix 5 a) : son texte, la ligne d'origine du montant cité (clé, libellé, valeur brute et affichage) et, quand elle existe, la ligne de trace de même montant
/// (libellé, montant, référence) pour l'affichage « d'où vient ce montant ». Les phrases sans montant (liaison, phrase neutre) n'ont ni origine ni trace.
/// </summary>
/// <param name="Id">Numéro de la phrase (« 1 », « 1b », « 12 »…) ou « liaison » / « neutre ».</param>
/// <param name="Texte">Texte affiché, montants mis en forme par <see cref="Formats"/>.</param>
/// <param name="Origine">Ligne d'origine du montant cité ; null pour une phrase sans montant.</param>
/// <param name="Trace">Ligne de trace de même montant ; null si le moteur n'en publie pas pour cette ligne.</param>
public sealed record PhraseResultat(string Id, string Texte, LigneResultat? Origine, LigneTraceAffichee? Trace)
{
    /// <summary>Vrai si la phrase cite un montant d'une ligne du résultat.</summary>
    public bool ADesOrigine => Origine is not null;

    /// <summary>Vrai si une ligne de trace correspond au montant cité.</summary>
    public bool ATrace => Trace is not null;

    /// <summary>« Libellé de la ligne : montant » ; vide sans origine.</summary>
    public string TexteOrigine => Origine is null ? string.Empty : string.Concat(Origine.Libelle, " : ", Origine.Affichage);

    /// <summary>« Libellé de la trace : montant (référence) » ; vide sans trace.</summary>
    public string TexteTrace => Trace is null ? string.Empty : string.Concat(Trace.Libelle, " : ", Trace.Montant, " (", Trace.Reference, ")");
}

/// <summary>
/// Résultat en phrases du parcours IR (D50, choix 5 a ; J30). Elle ne calcule rien : chaque montant cité est la valeur d'une ligne de <see cref="ResultatDetaille.Lignes"/> ou, pour le reste à payer global,
/// la valeur déjà calculée par le moteur (<c>MontantRestantAPayerTotal</c>), sans ajouter de ligne au résultat détaillé. Seuls des tests de signe ou de nullité choisissent les phrases. Textes : rapport du
/// verificateur-fiscal du 2026-12-03 (§ D), mot pour mot, avec « calculés » à la phrase 10 (aucune ligne ne dit si les prélèvements sociaux sont dus sous le seuil, D22).
/// </summary>
public sealed class ResultatEnPhrases
{
    /// <summary>Titre du bloc.</summary>
    public const string Titre = "Votre résultat en phrases";

    /// <summary>Titre de la zone repliée « d'où vient ce montant ».</summary>
    public const string TitreOrigine = "D'où vient ce montant ?";

    /// <summary>Mention légale de SPEC § 1 (bandeau commun, exclu du balayage des mots de conseil).</summary>
    public const string MentionLegale = "Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi.";

    /// <summary>Seconde mention du bloc (bandeau commun, exclu du balayage des mots de conseil).</summary>
    public const string MentionNeConseillePas = "ImpotSource simule, il ne conseille pas.";

    /// <summary>Phrase affichée tant que le calcul n'est pas fait (saisie incomplète ou refus du moteur) : aucun montant.</summary>
    public const string PhraseNeutre = "Le résultat s'affichera quand la saisie sera complète.";

    /// <summary>Phrase de liaison entre l'impôt (phrase 1) et ses étapes (phrase 2).</summary>
    public const string LiaisonEtapes = "Voici le détail du calcul.";

    /// <summary>Clé de la ligne d'origine du reste à payer global (valeur du moteur, absente de <see cref="ResultatDetaille.Lignes"/>).</summary>
    public const string CleMontantRestantAPayerTotal = "MontantRestantAPayerTotal";

    private const string LibelleRestantAPayerTotal = "Montant restant à payer (impôt et prélèvements sociaux restants, après prélèvement à la source et acomptes)";
    private const string JetonMontant = "{X}";
    private const string JetonAnnee = "{N}";

    private const string P1 = "Votre impôt sur les revenus de {N} est estimé à {X} (impôt sur le revenu net).";
    private const string P1b = "Vos crédits d'impôt dépassent de {X} votre impôt sur les revenus de {N} (impôt sur le revenu net négatif).";
    private const string P1c = "Il n'est pas réclamé, car il est inférieur au seuil fixé par la loi (seuil de mise en recouvrement).";
    private const string P2 = "Votre revenu soumis au barème est de {X} (revenu net imposable).";
    private const string P3 = "Le barème s'applique à ce revenu divisé par le nombre de parts de votre foyer (quotient familial) ; nombre de parts de votre foyer : {X}.";
    private const string P4 = "L'impôt calculé selon le barème est de {X} (droits simples).";
    private const string P5 = "Une réduction accordée aux foyers dont l'impôt est faible le diminue de {X} (décote).";
    private const string P6 = "Des réductions d'impôt le diminuent de {X}.";
    private const string P7 = "Des crédits d'impôt de {X} sont déduits ; contrairement aux réductions, ce qui dépasse l'impôt n'est pas perdu.";
    private const string P8 = "Vos revenus de placement (intérêts, dividendes, plus-values de valeurs mobilières) sont imposés à part, à un taux fixe : {X} (prélèvement forfaitaire unique), compris dans votre impôt.";
    private const string P9 = "Votre impôt comprend {X} de contribution exceptionnelle sur les hauts revenus.";
    private const string P9b = "Votre impôt comprend {X} de contribution différentielle sur les hauts revenus.";
    private const string P10 = "Des contributions sociales sur vos revenus de placement ou vos loyers sont calculées en plus de l'impôt : {X} (prélèvements sociaux).";
    private const string P11 = "Vous avez déjà payé {X} retenus sur vos salaires et pensions (retenue à la source).";
    private const string P11b = "Vous avez déjà payé {X} d'acomptes d'impôt sur le revenu prélevés sur votre compte (acomptes).";
    private const string P12Reste = "Au total, impôt et prélèvements sociaux réunis, et après déduction de ce qui a déjà été payé, il resterait {X} à payer (montant restant à payer).";
    private const string P12Rembourse = "Au total, impôt et prélèvements sociaux réunis, et après déduction de ce qui a déjà été payé, il vous serait remboursé {X} (restitution).";
    private const string P12Rien = "Au total, il ne reste rien à payer.";

    // Ligne de trace du moteur correspondant à une ligne du résultat (code stable) : retenue seulement si son montant est celui de la ligne.
    private static readonly Dictionary<string, string> CodesDeTrace = new(StringComparer.Ordinal)
    {
        [ClesResultat.ImpotNet] = CodesTrace.FoyerImpotNet,
        [ClesResultat.MontantMisEnRecouvrement] = CodesTrace.FoyerMontantMisEnRecouvrement,
        [ClesResultat.Restitution] = CodesTrace.FoyerRestitution,
        [ClesResultat.Reductions] = CodesTrace.ReductionsTotal,
        [ClesResultat.Credits] = CodesTrace.CreditsTotal,
        [ClesResultat.Decote] = CodesTrace.DecoteArrondi,
        [ClesResultat.PasPreleve] = CodesTrace.RegularisationPas,
        [ClesResultat.AcomptesVerses] = CodesTrace.RegularisationAcomptes,
        [ClesResultat.MontantRembourse] = CodesTrace.RegularisationRembourse,
        [CleMontantRestantAPayerTotal] = CodesTrace.RegularisationRestantAPayer,
    };

    private ResultatEnPhrases(IReadOnlyList<PhraseResultat> phrases, bool estCalcule)
    {
        Phrases = phrases;
        EstCalcule = estCalcule;
    }

    /// <summary>Phrases dans l'ordre d'affichage ; une seule phrase neutre sans résultat.</summary>
    public IReadOnlyList<PhraseResultat> Phrases { get; }

    /// <summary>Vrai si les phrases viennent d'un résultat calculé.</summary>
    public bool EstCalcule { get; }

    /// <summary>
    /// Construit les phrases à partir du résultat détaillé (null : calcul non fait) et de l'année des revenus. Sans résultat, <paramref name="messagesRefus"/> (textes des motifs typés du refus des plafonds
    /// d'épargne retraite repris du moteur, D51 : M3 seul, ou M1 puis M2) remplace la phrase neutre, une phrase par message, sans montant ; vide ou null : phrase neutre.
    /// </summary>
    public static ResultatEnPhrases Construire(ResultatDetaille? resultat, int anneeRevenus, IReadOnlyList<string>? messagesRefus = null)
    {
        if (resultat is null && messagesRefus is not null && messagesRefus.Any())
        {
            return new ResultatEnPhrases(messagesRefus.Select((m, i) => new PhraseResultat(string.Concat("refus", i.ToString(CultureInfo.InvariantCulture)), m, null, null)).ToArray(), false);
        }

        if (resultat is null)
        {
            return new ResultatEnPhrases([new PhraseResultat("neutre", PhraseNeutre, null, null)], false);
        }

        var annee = anneeRevenus.ToString(CultureInfo.InvariantCulture);
        var phrases = new List<PhraseResultat>();

        void Ajouter(string id, string gabarit, LigneResultat ligne) =>
            phrases.Add(new PhraseResultat(id, gabarit.Replace(JetonAnnee, annee, StringComparison.Ordinal).Replace(JetonMontant, ligne.Affichage, StringComparison.Ordinal), ligne, Trace(resultat, ligne)));

        void AjouterSiPositif(string id, string gabarit, string cle)
        {
            var ligne = resultat.Ligne(cle);
            if (ligne.Valeur > decimal.Zero)
            {
                Ajouter(id, gabarit, ligne);
            }
        }

        var impotNet = resultat.Ligne(ClesResultat.ImpotNet);
        var miseEnRecouvrement = resultat.Ligne(ClesResultat.MontantMisEnRecouvrement);
        if (impotNet.Valeur >= decimal.Zero)
        {
            Ajouter("1", P1, impotNet);
        }
        else
        {
            Ajouter("1b", P1b, resultat.Ligne(ClesResultat.Restitution));
        }

        if (impotNet.Valeur > decimal.Zero && miseEnRecouvrement.Valeur == decimal.Zero)
        {
            Ajouter("1c", P1c, miseEnRecouvrement);
        }

        phrases.Add(new PhraseResultat("liaison", LiaisonEtapes, null, null));
        Ajouter("2", P2, resultat.Ligne(ClesResultat.RevenuNetImposable));
        Ajouter("3", P3, resultat.Ligne(ClesResultat.NombreParts));
        Ajouter("4", P4, resultat.Ligne(ClesResultat.DroitsSimples));
        AjouterSiPositif("5", P5, ClesResultat.Decote);
        AjouterSiPositif("6", P6, ClesResultat.Reductions);
        AjouterSiPositif("7", P7, ClesResultat.Credits);
        AjouterSiPositif("8", P8, ClesResultat.Pfu);
        AjouterSiPositif("9", P9, ClesResultat.Cehr);
        AjouterSiPositif("9b", P9b, ClesResultat.Cdhr);
        AjouterSiPositif("10", P10, ClesResultat.PrelevementsSociaux);
        AjouterSiPositif("11", P11, ClesResultat.PasPreleve);
        AjouterSiPositif("11b", P11b, ClesResultat.AcomptesVerses);

        // Phrase 12 : valeur déjà calculée par le moteur (IINET du simulateur), jamais recalculée ici.
        var regularisation = (resultat.Moteur.PrelevementSource ?? throw new ArgumentException("Le résultat doit comporter le prélèvement à la source.", nameof(resultat))).Regularisation;
        var restant = regularisation.MontantRestantAPayerTotal;
        var ligneRestant = new LigneResultat(CleMontantRestantAPayerTotal, LibelleRestantAPayerTotal, restant, Formats.Euros(restant));
        var rembourse = resultat.Ligne(ClesResultat.MontantRembourse);
        if (restant > decimal.Zero)
        {
            Ajouter("12", P12Reste, ligneRestant);
        }
        else if (rembourse.Valeur > decimal.Zero)
        {
            Ajouter("12", P12Rembourse, rembourse);
        }
        else
        {
            phrases.Add(new PhraseResultat("12", P12Rien, ligneRestant, Trace(resultat, ligneRestant)));
        }

        return new ResultatEnPhrases(phrases, true);
    }

    private static LigneTraceAffichee? Trace(ResultatDetaille resultat, LigneResultat ligne) =>
        CodesDeTrace.TryGetValue(ligne.Cle, out var code) ? resultat.Trace.FirstOrDefault(t => t.Code == code && t.MontantBrut == ligne.Valeur) : null;
}
