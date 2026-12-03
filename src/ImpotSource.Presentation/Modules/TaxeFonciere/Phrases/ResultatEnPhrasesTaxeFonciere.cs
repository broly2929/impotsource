using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Presentation.Modules.TaxeFonciere.Phrases;

/// <summary>Ligne d'origine du montant cité par une phrase : code de la ligne du résultat, libellé du parcours (sans sigle seul), valeur brute lue dans le résultat et affichage mis en forme par <see cref="Formats"/>.</summary>
/// <param name="Code">Code stable de la ligne, du statut ou de la trace (<see cref="CodesTrace"/>).</param>
/// <param name="Libelle">Libellé propre au parcours.</param>
/// <param name="Valeur">Valeur brute du résultat (un écart garde son signe).</param>
/// <param name="Affichage">Montant tel qu'il est cité dans la phrase (un écart est cité sans signe).</param>
public sealed record OrigineTaxeFonciere(string Code, string Libelle, decimal Valeur, string Affichage);

/// <summary>
/// Phrase du résultat en phrases de la taxe foncière (D50, J31) : son texte, la ligne d'origine du montant cité et, quand elle existe, la ligne de trace de même code et de même montant. Les phrases sans montant n'ont
/// ni origine ni trace, hors la phrase sur les allègements (F4b), qui porte la ligne d'exonération ou de dégrèvement.
/// </summary>
public sealed record PhraseTaxeFonciere(string Id, string Texte, OrigineTaxeFonciere? Origine, LigneTraceAffichee? Trace)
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
/// Résultat en phrases du parcours « Taxe foncière » (D50, J31). Elle ne calcule rien : chaque montant cité est lu dans <see cref="ResultatTaxeFonciere"/> (lignes, statuts, total avant dispositifs) ; seuls des tests de
/// présence, de booléen ou de statut choisissent les phrases. Les messages du module (non mise en recouvrement, autre lecture de V132, état d'un calcul refusé) sont repris tels quels. Textes : rapport du
/// verificateur-fiscal du 2026-12-03 (§ C), mot pour mot, avec une table de libellés propre au parcours (aucun sigle seul).
/// </summary>
public sealed class ResultatEnPhrasesTaxeFonciere
{
    /// <summary>Titre de la zone repliable de chaque phrase : « D'où vient ce montant ? ».</summary>
    public const string TitreOrigine = "D'où vient ce montant ?";

    /// <summary>Titre du bloc.</summary>
    public const string Titre = "Votre résultat en phrases";

    /// <summary>Mention légale de SPEC § 1.</summary>
    public const string MentionLegale = "Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi.";

    /// <summary>Seconde mention du bloc.</summary>
    public const string MentionNeConseillePas = "ImpotSource simule, il ne conseille pas.";

    /// <summary>Phrase F9 : périmètre du module (identique à <see cref="ModuleTaxeFonciere.MentionHorsPerimetre"/>).</summary>
    public const string MentionHorsPerimetre = "Propriétés non bâties et taxe d'habitation sur les résidences secondaires : non prises en compte.";

    /// <summary>Phrase affichée tant que la saisie est incomplète : aucun montant.</summary>
    public const string PhraseNeutre = "Le résultat s'affichera quand la saisie sera complète.";

    private const string JetonMontant = "{X}";
    private const string JetonAnnee = "{TAXE}";

    private const string F1 = "Votre taxe foncière {TAXE} est recalculée à {X} (total, frais de gestion compris).";
    private const string F2 = "Montant à payer recalculé : {X}.";
    private const string F3 = "Sans les allègements liés à votre situation (exonérations et dégrèvements), le total recalculé serait de {X}.";
    private const string F4b = "Les allègements liés à votre situation ne portent ni sur la taxe d'enlèvement des ordures ménagères ni sur ses frais de gestion.";
    private const string F6 = "Un plafonnement en fonction du revenu peut s'appliquer ; il n'est pas calculé.";
    private const string F6b = "Ici, le dégrèvement s'applique après la réduction de base du maintien ; dans ce cas, ce dégrèvement n'est pas accordé d'office (BOI-IF-TFB-10-55-30 § 70) : l'avis peut ne pas le comporter.";
    private const string F7 = "Les montants de votre avis recopiés ici sont égaux au recalcul : aucun écart.";
    private const string F7b = "Le recalcul diffère des montants recopiés de votre avis :";
    private const string F7c = "Aucun montant de votre avis n'est recopié : rien n'est comparé.";

    // Libellés des lignes du résultat propres au parcours : le mot simple du glossaire, jamais un sigle seul (TSE, GEMAPI, TEOM, EPCI), choisis par code de ligne.
    private static readonly Dictionary<string, string> LibellesLignes = new(StringComparer.Ordinal)
    {
        [CodesTrace.TfCotisationCommune] = "Commune",
        [CodesTrace.TfCotisationEpci] = "Intercommunalité",
        [CodesTrace.TfCotisationSyndicat] = "Syndicat de communes",
        [CodesTrace.TfCotisationTse] = "Taxe spéciale d'équipement",
        [CodesTrace.TfCotisationGemapi] = "Taxe pour les milieux aquatiques et les inondations",
        [CodesTrace.TfCotisationTaxeIdf] = "Taxe de la région Île-de-France",
        [CodesTrace.TfBaseTeom] = "Base de la taxe des ordures ménagères",
        [CodesTrace.TfCotisationTeom] = "Taxe des ordures ménagères",
        [CodesTrace.TfFraisTfpbGemapi] = "Frais de gestion (commune, intercommunalité et taxe pour les milieux aquatiques)",
        [CodesTrace.TfFraisSyndicatsTaxeIdf] = "Frais de gestion (syndicats et taxe de la région Île-de-France)",
        [CodesTrace.TfFraisTse] = "Frais de gestion (taxe spéciale d'équipement)",
        [CodesTrace.TfFraisTeom] = "Frais de gestion (taxe des ordures ménagères)",
        [CodesTrace.TfTotal] = "Total",
        [CodesTrace.TfAPayer] = "Montant à payer",
        [CodesTrace.TfTotalAvantDispositifs] = "Total avant les allègements liés à votre situation",
        [CodesTrace.TfExoneration] = "Exonération liée à votre situation",
        [CodesTrace.TfDegrevement] = "Dégrèvement (art. 1391 B)",
    };

    // Libellés des dispositifs dont le libellé du moteur porte un sigle seul, choisis par code de statut ; les autres libellés du moteur sont repris tels quels.
    private static readonly Dictionary<string, string> LibellesDispositifs = new(StringComparer.Ordinal)
    {
        [CodesTrace.TfDispositif1390] = "Exonération des titulaires du minimum vieillesse (allocation de solidarité aux personnes âgées) ou de l'allocation supplémentaire d'invalidité",
        [CodesTrace.TfDispositifAah] = "Exonération des titulaires de l'allocation aux adultes handicapés (BOFiP)",
    };

    private ResultatEnPhrasesTaxeFonciere(IReadOnlyList<PhraseTaxeFonciere> phrases, bool estCalcule)
    {
        Phrases = phrases;
        EstCalcule = estCalcule;
    }

    /// <summary>Phrases dans l'ordre d'affichage ; une seule phrase neutre (saisie incomplète) ou de refus (calcul refusé) sans résultat.</summary>
    public IReadOnlyList<PhraseTaxeFonciere> Phrases { get; }

    /// <summary>Vrai si les phrases viennent d'un résultat calculé.</summary>
    public bool EstCalcule { get; }

    /// <summary>Construit les phrases à partir du résultat du module (montants lus dans <see cref="ModuleTaxeFonciere.Resultat"/>) et des messages du module.</summary>
    public static ResultatEnPhrasesTaxeFonciere Construire(ModuleTaxeFonciere module)
    {
        ArgumentNullException.ThrowIfNull(module);
        if (module.Resultat is not { } resultat)
        {
            var phrase = module.EstRefuse ? new PhraseTaxeFonciere("refus", module.MessageEtat, null, null) : new PhraseTaxeFonciere("neutre", PhraseNeutre, null, null);
            return new ResultatEnPhrasesTaxeFonciere([phrase], false);
        }

        var annee = module.AnneeImposition.ToString(CultureInfo.InvariantCulture);
        var phrases = new List<PhraseTaxeFonciere>();

        LigneTraceAffichee? Trace(string code, decimal valeur) => module.Trace.FirstOrDefault(t => t.Code == code && t.MontantBrut == valeur);

        void Ajouter(string id, string gabarit, string code, string libelle, decimal valeur)
        {
            var origine = new OrigineTaxeFonciere(code, libelle, valeur, Formats.Euros(valeur));
            phrases.Add(new PhraseTaxeFonciere(id, gabarit.Replace(JetonAnnee, annee, StringComparison.Ordinal).Replace(JetonMontant, origine.Affichage, StringComparison.Ordinal), origine, Trace(code, valeur)));
        }

        void AjouterLigne(string id, string gabarit, string code) => Ajouter(id, gabarit, code, LibelleLigne(code), resultat.Ligne(code).Recalcul);

        AjouterLigne("F1", F1, CodesTrace.TfTotal);
        if (resultat.NonMisEnRecouvrement)
        {
            var aPayer = resultat.Ligne(CodesTrace.TfAPayer);
            Ajouter("F2b", string.Concat(module.MessageNonMisEnRecouvrement, " ; montant à payer recalculé : {X}."), aPayer.Code, LibelleLigne(aPayer.Code), aPayer.Recalcul);
        }
        else
        {
            AjouterLigne("F2", F2, CodesTrace.TfAPayer);
        }

        if (resultat.Dispositifs.Any(d => d.Applique))
        {
            Ajouter("F3", F3, CodesTrace.TfTotalAvantDispositifs, LibelleLigne(CodesTrace.TfTotalAvantDispositifs), resultat.TotalAvantDispositifs);
        }

        foreach (var d in resultat.Dispositifs.Where(d => d.Applique))
        {
            var debut = string.Concat("« ", LibelleDispositif(d), " » : appliqué, ", d.Detail);
            var origine = new OrigineTaxeFonciere(d.Code, LibelleDispositif(d), d.Montant, Formats.Euros(d.Montant));
            var texte = d.Montant == decimal.Zero ? string.Concat(debut, ".") : string.Concat(debut, " ; le total en est diminué de ", origine.Affichage, ".");
            phrases.Add(new PhraseTaxeFonciere("F4", texte, origine, Trace(d.Code, d.Montant)));
        }

        var allegement = resultat.LigneOuNull(CodesTrace.TfExoneration) ?? resultat.LigneOuNull(CodesTrace.TfDegrevement);
        if (allegement is not null)
        {
            var origine = new OrigineTaxeFonciere(allegement.Code, LibelleLigne(allegement.Code), allegement.Recalcul, Formats.Euros(allegement.Recalcul));
            phrases.Add(new PhraseTaxeFonciere("F4b", F4b, origine, Trace(allegement.Code, allegement.Recalcul)));
        }

        foreach (var d in resultat.Dispositifs.Where(d => !d.Applique))
        {
            var origine = new OrigineTaxeFonciere(d.Code, LibelleDispositif(d), d.Montant, Formats.Euros(d.Montant));
            phrases.Add(new PhraseTaxeFonciere("F5", string.Concat("« ", LibelleDispositif(d), " » : non appliqué, ", d.Detail, "."), origine, Trace(d.Code, d.Montant)));
        }

        if (resultat.Mentions.Any(m => m.Code == CodesTrace.TfMention1391BTer))
        {
            phrases.Add(new PhraseTaxeFonciere("F6", F6, null, null));
        }

        if (resultat.Mentions.Any(m => m.Code == CodesTrace.TfMentionMaintien1391B))
        {
            phrases.Add(new PhraseTaxeFonciere("F6b", F6b, null, null));
        }

        switch (resultat.Conforme)
        {
            case null:
                phrases.Add(new PhraseTaxeFonciere("F7c", F7c, null, null));
                break;
            case true:
                phrases.Add(new PhraseTaxeFonciere("F7", F7, null, null));
                break;
            default:
                phrases.Add(new PhraseTaxeFonciere("F7b", F7b, null, null));
                foreach (var ligne in resultat.Lignes.Where(l => l.Conforme == false))
                {
                    var ecart = ligne.Ecart ?? decimal.Zero;
                    var origine = new OrigineTaxeFonciere(ligne.Code, LibelleLigne(ligne.Code), ecart, SansSigne(Formats.EcartEuros(ecart)));
                    phrases.Add(new PhraseTaxeFonciere("F7b-ecart", string.Concat("Écart de ", origine.Affichage, " sur la ligne ", origine.Libelle, "."), origine, null));
                }

                break;
        }

        if (!string.IsNullOrEmpty(module.MessageArrondi))
        {
            phrases.Add(new PhraseTaxeFonciere("F8", module.MessageArrondi, null, null));
        }

        phrases.Add(new PhraseTaxeFonciere("F9", MentionHorsPerimetre, null, null));
        return new ResultatEnPhrasesTaxeFonciere(phrases, true);
    }

    private static string LibelleLigne(string code) => LibellesLignes.TryGetValue(code, out var libelle) ? libelle : code;

    private static string LibelleDispositif(StatutDispositifTaxeFonciere statut) => LibellesDispositifs.TryGetValue(statut.Code, out var libelle) ? libelle : statut.Libelle;

    // Montant d'un écart cité sans signe : « +1 € » ou « −1 € » devient « 1 € » (mise en forme, aucun calcul).
    private static string SansSigne(string ecart) => ecart.TrimStart('+', Formats.SigneMoins);
}
