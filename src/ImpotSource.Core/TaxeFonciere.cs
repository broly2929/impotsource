using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>Collectivité ou organisme bénéficiaire d'une ligne de l'avis de taxe foncière sur les propriétés bâties.</summary>
public enum CollectiviteTaxeFonciere
{
    Commune,
    EpciFiscalitePropre,
    Syndicat,
    Tse,
    Gemapi,
    TaxeAdditionnelleIleDeFrance,
}

/// <summary>
/// Ligne d'une collectivité : base (euros entiers, au plus le revenu net de l'article 1388 ; plus faible en cas d'abattement des art. 1388 bis à nonies), taux saisi en pourcentage tel que sur l'avis
/// (23,45 pour 23,45 %, jamais arrondi) et cotisation lue sur l'avis (facultative).
/// </summary>
public sealed record LigneCollectiviteTaxeFonciere(CollectiviteTaxeFonciere Collectivite, decimal Base, decimal TauxPourcent, decimal? CotisationAvis = null);

/// <summary>
/// TEOM (facultative) : taux en pourcentage (nul : pas de TEOM), part incitative saisie en euros (déjà calculée par la collectivité), booléen « cinq premières années de la part incitative »
/// (frais à 3 % sur toute la TEOM, part fixe comprise ; CGI art. 1641, I-A, h) et valeurs lues sur l'avis (facultatives).
/// </summary>
public sealed record TeomTaxeFonciere(decimal? TauxPourcent, decimal? PartIncitative = null, bool CinqPremieresAnnees = false, decimal? BaseAvis = null, decimal? CotisationAvis = null);

/// <summary>Frais de gestion lus sur l'avis, par catégorie de l'article 1641 (chacun facultatif).</summary>
public sealed record FraisAvisTaxeFonciere(decimal? TfpbEtGemapi = null, decimal? SyndicatsEtTaxeIdf = null, decimal? Tse = null, decimal? Teom = null);

/// <summary>
/// Un avis de taxe foncière (un bien) : revenu net de l'article 1388 (base nette de la TFPB, euros entiers), lignes par collectivité, TEOM facultative et montants lus sur l'avis (facultatifs :
/// frais par catégorie, total, montant à payer). Les montants de l'avis ne servent qu'au contrôle.
/// </summary>
public sealed record AvisTaxeFonciere(
    decimal RevenuNet1388,
    IReadOnlyList<LigneCollectiviteTaxeFonciere> Collectivites,
    TeomTaxeFonciere? Teom = null,
    FraisAvisTaxeFonciere? FraisAvis = null,
    decimal? TotalAvis = null,
    decimal? MontantAPayerAvis = null);

/// <summary>Ligne du contrôle : valeur recalculée, valeur de l'avis (si saisie), écart (recalcul − avis) et indicateur « conforme » à tolérance 0 € (nuls sans valeur d'avis).</summary>
public sealed record LigneControleTaxeFonciere(string Code, string Libelle, decimal Recalcul, decimal? Avis, decimal? Ecart, bool? Conforme, string Reference);

/// <summary>
/// Résultat du recalcul d'un avis. <see cref="EcartGlobal"/> : somme des valeurs absolues des écarts des lignes comparées (0 sans valeur d'avis) ; <see cref="Conforme"/> : toutes les lignes comparées sont
/// conformes (nul sans valeur d'avis). <see cref="TotalFraisAlternatif"/> et <see cref="TotalAlternatif"/> : lecture alternative de V132 (frais de chaque composante arrondie séparément), information
/// seulement ; <see cref="TotalAlternatif"/> est calculé entièrement selon la lecture (a), allègements compris (D52). <see cref="Total"/> et <see cref="MontantAPayer"/> sont ceux après dispositifs personnels (J27) ; <see cref="TotalCotisations"/> et <see cref="TotalFrais"/> précèdent l'exonération et le dégrèvement.
/// </summary>
public sealed record ResultatTaxeFonciere(
    IReadOnlyList<LigneControleTaxeFonciere> Lignes,
    decimal TotalCotisations,
    decimal TotalFrais,
    decimal Total,
    decimal MontantAPayer,
    bool NonMisEnRecouvrement,
    decimal TotalFraisAlternatif,
    decimal TotalAlternatif,
    decimal EcartGlobal,
    bool? Conforme,
    IReadOnlyList<LigneTrace> Trace)
{
    /// <summary>Statut de chaque dispositif évalué (J27, D49) ; vide sans situation.</summary>
    public IReadOnlyList<StatutDispositifTaxeFonciere> Dispositifs { get; init; } = [];

    /// <summary>Mentions neutres (art. 1391 B ter non calculé, § 70 du maintien) ; vide sans situation.</summary>
    public IReadOnlyList<MentionTaxeFonciere> Mentions { get; init; } = [];

    /// <summary>Total de l'avis avant tout dispositif personnel (égal à <see cref="Total"/> sans dispositif).</summary>
    public decimal TotalAvantDispositifs { get; init; }

    /// <summary>Montant de l'exonération (positif ; lignes de cotisation et de frais des six collectivités, jamais la TEOM).</summary>
    public decimal Exoneration { get; init; }

    /// <summary>Montant du dégrèvement de l'art. 1391 B (positif).</summary>
    public decimal Degrevement { get; init; }

    /// <summary>Ligne du contrôle de code donné (<see cref="CodesTrace"/>).</summary>
    /// <exception cref="InvalidOperationException">Ligne absente du résultat.</exception>
    public LigneControleTaxeFonciere Ligne(string code)
        => LigneOuNull(code) ?? throw new InvalidOperationException("Ligne absente du résultat : " + code);

    /// <summary>Ligne du contrôle de code donné, ou nul si elle ne figure pas dans le résultat.</summary>
    public LigneControleTaxeFonciere? LigneOuNull(string code) => Lignes.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.Ordinal));
}
