using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

public sealed partial class ModuleTaxeFonciere
{
    private EtatCalcul _etat;
    private string _messageEtat = string.Empty;
    private string? _messageRefus;
    private IReadOnlyList<ErreurTaxeFonciere> _erreurs = [];
    private ResultatTaxeFonciere? _resultat;
    private IReadOnlyList<LigneControleAffichee> _lignesControle = [];
    private IReadOnlyList<string> _messagesEcart = [];
    private string _messageArrondi = string.Empty;
    private string _messageNonMisEnRecouvrement = string.Empty;
    private string _totalAffiche = string.Empty;
    private string _montantAPayerAffiche = string.Empty;
    private IReadOnlyList<LigneTraceAffichee> _trace = [];
    private IReadOnlyList<DispositifAffiche> _dispositifsAffiches = [];
    private IReadOnlyList<string> _mentionsDispositifs = [];
    private string _totalAvantDispositifsAffiche = string.Empty;
    private string _messageAvantApres = string.Empty;

    /// <summary>Libellés génériques des lignes du contrôle (aucun intitulé de l'avis n'est prétendu reproduit : note de cadrage, § 6).</summary>
    private static readonly Dictionary<string, string> LibellesLignes = new(StringComparer.Ordinal)
    {
        [CodesTrace.TfCotisationCommune] = "Commune",
        [CodesTrace.TfCotisationEpci] = "Intercommunalité (EPCI)",
        [CodesTrace.TfCotisationSyndicat] = "Syndicat",
        [CodesTrace.TfCotisationTse] = "TSE",
        [CodesTrace.TfCotisationGemapi] = "GEMAPI",
        [CodesTrace.TfCotisationTaxeIdf] = "Taxe additionnelle d'Île-de-France",
        [CodesTrace.TfBaseTeom] = "Base de la TEOM",
        [CodesTrace.TfCotisationTeom] = "TEOM",
        [CodesTrace.TfFraisTfpbGemapi] = "Frais de gestion (commune, EPCI et GEMAPI)",
        [CodesTrace.TfFraisSyndicatsTaxeIdf] = "Frais de gestion (syndicats et taxe d'Île-de-France)",
        [CodesTrace.TfFraisTse] = "Frais de gestion (TSE)",
        [CodesTrace.TfFraisTeom] = "Frais de gestion (TEOM)",
        [CodesTrace.TfTotal] = "Total",
        [CodesTrace.TfAPayer] = "Montant à payer",
    };

    /// <summary>État du calcul : incomplet (champs invalides ou obligatoires vides, module vide), refusé par le moteur, ou à jour.</summary>
    public EtatCalcul EtatCalcul => _etat;

    public bool EstIncomplet => _etat == EtatCalcul.Incomplet;

    public bool EstRefuse => _etat == EtatCalcul.Refuse;

    public bool EstCalcule => _etat == EtatCalcul.Calcule;

    /// <summary>« Saisie incomplète… », « Calcul refusé : … » ou « Calcul à jour. ».</summary>
    public string MessageEtat => _messageEtat;

    /// <summary>Message du moteur (repris tel quel) si celui-ci refuse la saisie ; null sinon.</summary>
    public string? MessageRefus => _messageRefus;

    /// <summary>Erreurs de saisie (par champ dans <see cref="ChampTaxeFonciere.Erreur"/> ; liste globale avec le contexte ici).</summary>
    public IReadOnlyList<ErreurTaxeFonciere> Erreurs => _erreurs;

    /// <summary>Résultat du moteur de Core ; null si la saisie est incomplète ou refusée.</summary>
    public ResultatTaxeFonciere? Resultat => _resultat;

    /// <summary>Tableau de contrôle ligne par ligne (cotisations, base et cotisation de la TEOM, frais, total, montant à payer) ; vide sans résultat.</summary>
    public IReadOnlyList<LigneControleAffichee> LignesControle => _lignesControle;

    /// <summary>Vrai si au moins une ligne comparée est en écart (tolérance 0 €).</summary>
    public bool AEcart => _messagesEcart.Count > 0;

    /// <summary>Un message neutre par ligne en écart : « Écart de 1 € sur la ligne Commune » (valeur absolue). Aucun conseil.</summary>
    public IReadOnlyList<string> MessagesEcart => _messagesEcart;

    /// <summary>Rappel de V132 (niveau d'arrondi non sourcé) avec le total de l'autre lecture, à titre d'information ; vide sans écart.</summary>
    public string MessageArrondi => _messageArrondi;

    /// <summary>« Montant inférieur à 12 € : non mis en recouvrement » (lecture V133) ; vide sinon.</summary>
    public string MessageNonMisEnRecouvrement => _messageNonMisEnRecouvrement;

    /// <summary>Total recalculé, formaté ; vide sans résultat.</summary>
    public string TotalAffiche => _totalAffiche;

    /// <summary>Quand rien n'est calculé : le message d'état si le moteur a refusé le calcul ou si la saisie est commencée mais incomplète, sinon la phrase qui dit quoi faire (le total et le montant à payer sont alors vides) ; vide quand c'est calculé.</summary>
    public string MessageChiffresCles => EstCalcule ? string.Empty : EstRefuse || (EstIncomplet && !EstVide) ? MessageEtat : Libelles.ChiffresClesTaxeFonciereACompleter;

    /// <summary>Montant à payer recalculé (0 € si non mis en recouvrement), formaté ; vide sans résultat.</summary>
    public string MontantAPayerAffiche => _montantAPayerAffiche;

    /// <summary>Trace du calcul (libellé, base, taux, montant, référence, code) ; vide sans résultat.</summary>
    public IReadOnlyList<LigneTraceAffichee> Trace => _trace;

    /// <summary>Dispositifs évalués (J27, D49) : « Appliqué » ou « Non appliqué » avec le motif et la valeur en cause, en termes neutres (« d'après la saisie ») ; vide sans situation ou sans résultat.</summary>
    public IReadOnlyList<DispositifAffiche> Dispositifs => _dispositifsAffiches;

    /// <summary>Mentions neutres du moteur (plafonnement de l'art. 1391 B ter non calculé ; dégrèvement non accordé d'office après un maintien) ; vide sinon.</summary>
    public IReadOnlyList<string> MentionsDispositifs => _mentionsDispositifs;

    /// <summary>Vrai si des dispositifs ou des mentions sont à afficher.</summary>
    public bool ADesDispositifs => _dispositifsAffiches.Count > 0 || _mentionsDispositifs.Count > 0;

    /// <summary>Total de l'avis avant tout dispositif personnel, formaté ; vide sans résultat.</summary>
    public string TotalAvantDispositifsAffiche => _totalAvantDispositifsAffiche;

    /// <summary>« Total avant dispositifs : … ; après dispositifs : … » si au moins un dispositif est appliqué ; vide sinon.</summary>
    public string MessageAvantApres => _messageAvantApres;

    private static string Nettoyer(string message)
    {
        // Les exceptions d'argument ajoutent « (Parameter 'x') » en anglais : le message français s'arrête avant.
        var fin = message.IndexOf(" (Parameter '", StringComparison.Ordinal);
        return fin >= 0 ? message[..fin] : message;
    }

    private void ActualiserObligations()
    {
        foreach (var ligne in Lignes)
        {
            ligne.ActualiserObligation();
        }

        Teom.ActualiserObligation();
        Situation.ActualiserObligation();
        var signale = !EstVide;
        foreach (var champ in Champs)
        {
            champ.SignalerObligation(signale);
        }
    }

    private void Recalculer()
    {
        ActualiserObligations();
        ActualiserZones();
        var erreurs = Champs.Where(c => c.Erreur is not null).Select(c => new ErreurTaxeFonciere(c.Libelle, c.Erreur!))
            .Concat(Situation.Listes.Where(l => l.Erreur is not null).Select(l => new ErreurTaxeFonciere(l.Libelle, l.Erreur!))).ToList();
        if (EstVide)
        {
            Appliquer(EtatCalcul.Incomplet, Libelles.SaisieIncomplete + " : renseigner le revenu net cadastral, puis la base et le taux de la commune.", null, erreurs, null);
            return;
        }

        if (erreurs.Count > 0)
        {
            Appliquer(EtatCalcul.Incomplet, string.Create(CultureInfo.InvariantCulture, $"{Libelles.SaisieIncomplete} : corriger les champs signalés ({erreurs.Count})."), null, erreurs, null);
            return;
        }

        ResultatTaxeFonciere resultat;
        try
        {
            resultat = CalculTaxeFonciere.Calculer(ConstruireAvis(), _parametres, ConstruireSituation(), _dispositifs);
        }
        catch (ArgumentException e)
        {
            // Refus du moteur : message de Core repris tel quel, aucun résultat périmé.
            var message = Nettoyer(e.Message);
            Appliquer(EtatCalcul.Refuse, "Calcul refusé : " + message, message, erreurs, null);
            return;
        }

        Appliquer(EtatCalcul.Calcule, Libelles.CalculAJour, null, erreurs, resultat);
    }

    private AvisTaxeFonciere ConstruireAvis()
    {
        var lignes = Lignes.Where(l => l.Utilisee)
            .Select(l => new LigneCollectiviteTaxeFonciere(l.Collectivite, l.Base.Valeur!.Value, l.Taux.Valeur!.Value, l.Cotisation.Valeur))
            .ToList();
        var teom = Teom.Utilisee
            ? new TeomTaxeFonciere(Teom.Taux.Valeur, Teom.PartIncitative.Valeur, Teom.CinqPremieresAnnees.Coche, Teom.BaseAvis.Valeur, Teom.CotisationAvis.Valeur)
            : null;
        var frais = new FraisAvisTaxeFonciere(FraisTfpbEtGemapi.Valeur, FraisSyndicatsEtTaxeIdf.Valeur, FraisTse.Valeur, FraisTeom.Valeur);
        var aDesFrais = frais.TfpbEtGemapi is not null || frais.SyndicatsEtTaxeIdf is not null || frais.Tse is not null || frais.Teom is not null;
        return new AvisTaxeFonciere(RevenuNet.Valeur!.Value, lignes, teom, aDesFrais ? frais : null, TotalAvis.Valeur, MontantAPayerAvis.Valeur);
    }

    private SituationTaxeFonciere? ConstruireSituation()
    {
        var s = Situation;
        if (s.EstVide)
        {
            return null;
        }

        MaintienTaxeFonciere? maintien = !s.MaintienOrigine.EstVide && s.MaintienAnnee.Valeur is { } annee
            ? new MaintienTaxeFonciere(s.MaintienOrigine.Valeur == "art1390" ? OrigineMaintienTaxeFonciere.Art1390 : OrigineMaintienTaxeFonciere.Art1391, (int)annee)
            : null;
        var occupation = s.Occupation.Valeur switch
        {
            "habitationPrincipale" => OccupationTaxeFonciere.HabitationPrincipale,
            "autreLogementHabite" => OccupationTaxeFonciere.AutreLogementHabite,
            "nonHabite" => OccupationTaxeFonciere.NonHabite,
            _ => OccupationTaxeFonciere.NonRenseignee,
        };
        return new SituationTaxeFonciere(s.DateNaissance.Date, s.AspaOuAsi.Coche, s.Aah.Coche, occupation, maintien, s.QuotePart.Valeur, s.Rfr.Valeur, s.Parts.Valeur);
    }

    private static string Libelle(LigneControleTaxeFonciere l) =>
        LibellesLignes.TryGetValue(l.Code, out var libelle) ? libelle : l.Code is CodesTrace.TfExoneration or CodesTrace.TfDegrevement ? l.Libelle : l.Code;

    private void Appliquer(EtatCalcul etat, string message, string? refus, IReadOnlyList<ErreurTaxeFonciere> erreurs, ResultatTaxeFonciere? resultat)
    {
        _etat = etat;
        _messageEtat = message;
        _messageRefus = refus;
        _erreurs = erreurs;
        _resultat = resultat;
        _lignesControle = resultat is null
            ? []
            : resultat.Lignes.Select(l => new LigneControleAffichee(
                l.Code, Libelle(l), Formats.Euros(l.Recalcul), l.Avis is { } a ? Formats.Euros(a) : string.Empty, l.Ecart is { } e ? Formats.EcartEuros(e) : string.Empty,
                l.Ecart is not null and not 0m, l.Reference)).ToList();
        _messagesEcart = resultat is null
            ? []
            : resultat.Lignes.Where(l => l.Ecart is not null and not 0m).Select(l => "Écart de " + Formats.Euros(Math.Abs(l.Ecart!.Value)) + " sur la ligne " + Libelle(l)).ToList();
        _messageArrondi = _messagesEcart.Count == 0 || resultat!.TotalAlternatif == resultat.Total
            ? string.Empty
            : "Le niveau d'arrondi des frais n'est pas sourcé (V132) : selon l'autre lecture, le total serait de " + Formats.Euros(resultat!.TotalAlternatif) + ", à titre d'information.";
        _messageNonMisEnRecouvrement = resultat is { NonMisEnRecouvrement: true }
            ? "Montant inférieur à " + Formats.Euros(_parametres.SeuilMiseEnRecouvrement.Valeur) + " : non mis en recouvrement"
            : string.Empty;
        _totalAffiche = resultat is null ? string.Empty : Formats.Euros(resultat.Total);
        _montantAPayerAffiche = resultat is null ? string.Empty : Formats.Euros(resultat.MontantAPayer);
        _trace = resultat is null ? [] : resultat.Trace.Select(l => ResultatDetaille.LigneDeTrace(SectionTrace.TaxeFonciere, l)).ToList();
        _dispositifsAffiches = resultat is null
            ? []
            : resultat.Dispositifs.Select(d => new DispositifAffiche(d.Code, d.Libelle, d.Applique ? "Appliqué" : "Non appliqué", d.Detail, d.Applique ? Formats.Euros(d.Montant) : string.Empty, d.Reference, d.Applique)).ToList();
        _mentionsDispositifs = resultat is null ? [] : resultat.Mentions.Select(m => m.Texte).ToList();
        _totalAvantDispositifsAffiche = resultat is null ? string.Empty : Formats.Euros(resultat.TotalAvantDispositifs);
        _messageAvantApres = resultat is not null && resultat.Dispositifs.Any(d => d.Applique)
            ? "Total avant dispositifs : " + Formats.Euros(resultat.TotalAvantDispositifs) + " ; après dispositifs : " + Formats.Euros(resultat.Total) + "."
            : string.Empty;
        foreach (var nom in new[]
        {
            nameof(EtatCalcul), nameof(EstIncomplet), nameof(EstRefuse), nameof(EstCalcule), nameof(MessageEtat), nameof(MessageRefus), nameof(Erreurs), nameof(Resultat), nameof(LignesControle),
            nameof(AEcart), nameof(MessagesEcart), nameof(MessageArrondi), nameof(MessageNonMisEnRecouvrement), nameof(TotalAffiche), nameof(MontantAPayerAffiche), nameof(MessageChiffresCles), nameof(Trace), nameof(EstVide),
            nameof(Dispositifs), nameof(MentionsDispositifs), nameof(ADesDispositifs), nameof(TotalAvantDispositifsAffiche), nameof(MessageAvantApres),
        })
        {
            Notifier(nom);
        }
    }
}
