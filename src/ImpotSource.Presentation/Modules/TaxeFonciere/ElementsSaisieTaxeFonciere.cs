using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

/// <summary>
/// Ligne d'une collectivité de l'avis (J26, D48) : base nette, taux en pourcentage et cotisation lue (facultative). La commune est toujours utilisée ; une autre ligne est « utilisée » dès qu'un de ses champs est rempli,
/// et ses base et taux deviennent alors obligatoires (aucune valeur par défaut : une base vide n'est jamais remplacée par le revenu net).
/// </summary>
public sealed class LigneCollectiviteSaisie
{
    internal LigneCollectiviteSaisie(string cle, string titre, CollectiviteTaxeFonciere collectivite, string aideBase, string aideTaux, string aideCotisation)
    {
        Cle = cle;
        Titre = titre;
        Collectivite = collectivite;
        var commune = collectivite == CollectiviteTaxeFonciere.Commune;
        Base = new ChampTaxeFonciere(cle + ".base", titre + " : base nette", TypeChampTaxeFonciere.Euros, aideBase, commune);
        Taux = new ChampTaxeFonciere(cle + ".taux", titre + " : taux (%)", TypeChampTaxeFonciere.Taux, aideTaux, commune);
        Cotisation = new ChampTaxeFonciere(cle + ".cotisation", titre + " : cotisation lue sur l'avis", TypeChampTaxeFonciere.Euros, aideCotisation);
    }

    /// <summary>Clé stable (« commune », « epci », « syndicat », « tse », « gemapi », « taxe-idf »).</summary>
    public string Cle { get; }

    /// <summary>Nom de la collectivité affiché (« Commune »).</summary>
    public string Titre { get; }

    public CollectiviteTaxeFonciere Collectivite { get; }

    public bool EstCommune => Collectivite == CollectiviteTaxeFonciere.Commune;

    public ChampTaxeFonciere Base { get; }

    public ChampTaxeFonciere Taux { get; }

    public ChampTaxeFonciere Cotisation { get; }

    /// <summary>Champs de la ligne, dans l'ordre d'affichage.</summary>
    public IReadOnlyList<ChampTaxeFonciere> Champs => [Base, Taux, Cotisation];

    /// <summary>Vrai pour la commune, ou dès qu'un champ de la ligne est rempli.</summary>
    public bool Utilisee => EstCommune || Champs.Any(c => !c.EstVide);

    internal void ActualiserObligation()
    {
        var utilisee = Utilisee;
        Base.Obligatoire = utilisee;
        Taux.Obligatoire = utilisee;
    }
}

/// <summary>
/// TEOM de l'avis (J26, D48) : taux, base lue (facultative), part incitative (facultative), case « cinq premières années de la part incitative » et cotisation lue (facultative). La TEOM est « utilisée » dès qu'un champ
/// est rempli ou la case cochée ; son taux devient alors obligatoire.
/// </summary>
public sealed class TeomSaisie
{
    internal TeomSaisie(ParametresTaxeFonciere parametres)
    {
        Taux = new ChampTaxeFonciere("teom.taux", "TEOM : taux (%)", TypeChampTaxeFonciere.Taux, AideChampsTaxeFonciere.TeomTaux);
        BaseAvis = new ChampTaxeFonciere("teom.base", "TEOM : base lue sur l'avis", TypeChampTaxeFonciere.Euros, AideChampsTaxeFonciere.TeomBaseAvis);
        PartIncitative = new ChampTaxeFonciere("teom.part-incitative", "TEOM : part incitative", TypeChampTaxeFonciere.Euros, AideChampsTaxeFonciere.TeomPartIncitative);
        CinqPremieresAnnees = new CaseTaxeFonciere("teom.cinq-annees", "TEOM : cinq premières années de la part incitative", AideChampsTaxeFonciere.TeomCinqAnnees(parametres));
        CotisationAvis = new ChampTaxeFonciere("teom.cotisation", "TEOM : cotisation lue sur l'avis", TypeChampTaxeFonciere.Euros, AideChampsTaxeFonciere.TeomCotisation);
    }

    public ChampTaxeFonciere Taux { get; }

    public ChampTaxeFonciere BaseAvis { get; }

    public ChampTaxeFonciere PartIncitative { get; }

    public CaseTaxeFonciere CinqPremieresAnnees { get; }

    public ChampTaxeFonciere CotisationAvis { get; }

    /// <summary>Champs texte de la TEOM, dans l'ordre d'affichage.</summary>
    public IReadOnlyList<ChampTaxeFonciere> Champs => [Taux, BaseAvis, PartIncitative, CotisationAvis];

    /// <summary>Nombre de valeurs présentes (champs remplis, case cochée).</summary>
    public int Renseignes => Champs.Count(c => !c.EstVide) + (CinqPremieresAnnees.Coche ? 1 : 0);

    public bool Utilisee => Renseignes > 0;

    internal void ActualiserObligation() => Taux.Obligatoire = Utilisee;
}

/// <summary>Ligne du tableau de contrôle (montants formatés en fr-FR) : valeur recalculée, valeur lue sur l'avis (vide si non saisie), écart (recalcul − avis, vide si non comparé) et référence.</summary>
public sealed record LigneControleAffichee(string Code, string Libelle, string Recalcul, string Avis, string Ecart, bool EnEcart, string Reference);

/// <summary>Erreur de saisie : contexte (champ concerné) et message en français.</summary>
public sealed record ErreurTaxeFonciere(string Contexte, string Message);

/// <summary>
/// Zone « Ma situation » du module (J27, D49) : date de naissance, titulaire de l'ASPA ou de l'ASI, titulaire de l'AAH, occupation du logement, maintien (dispositif d'origine et dernière année d'exonération),
/// quote-part, revenu fiscal de référence des revenus 2025 et nombre de parts. Tout est facultatif ; le module est vide si la situation est vide. Le maintien est « utilisé » dès que l'origine ou l'année est renseignée :
/// l'autre devient alors obligatoire. Aucune règle fiscale ici : la saisie est transmise telle quelle au moteur de Core.
/// </summary>
public sealed class SituationSaisie
{
    private static readonly OptionTaxeFonciere[] OptionsOccupation =
    [
        new("", "Non renseignée"),
        new("habitationPrincipale", "Habitation principale"),
        new("autreLogementHabite", "Autre logement habité par la personne"),
        new("nonHabite", "Logement non habité par la personne"),
    ];

    private static readonly OptionTaxeFonciere[] OptionsOrigine =
    [
        new("", "Aucun maintien"),
        new("art1390", "Art. 1390 (ASPA, ASI ou AAH)"),
        new("art1391", "Art. 1391 (exonération liée à l'âge)"),
    ];

    internal SituationSaisie(ParametresDispositifsTaxeFonciere dispositifs)
    {
        var anneeRevenus = dispositifs.DateAppreciation.Year - 1;
        DateNaissance = new ChampTaxeFonciere("situation.date-naissance", "Date de naissance", TypeChampTaxeFonciere.Date, AideChampsTaxeFonciere.SituationDateNaissance(dispositifs));
        AspaOuAsi = new CaseTaxeFonciere("situation.aspa-asi", "Titulaire de l'ASPA ou de l'ASI", AideChampsTaxeFonciere.SituationAspaOuAsi, facultatif: true);
        Aah = new CaseTaxeFonciere("situation.aah", "Titulaire de l'AAH", AideChampsTaxeFonciere.SituationAah, facultatif: true);
        Occupation = new ListeTaxeFonciere("situation.occupation", "Occupation du logement", AideChampsTaxeFonciere.SituationOccupation, OptionsOccupation);
        MaintienOrigine = new ListeTaxeFonciere("situation.maintien-origine", "Maintien : dispositif d'origine", AideChampsTaxeFonciere.SituationMaintienOrigine, OptionsOrigine);
        MaintienAnnee = new ChampTaxeFonciere("situation.maintien-annee", "Maintien : dernière année d'exonération", TypeChampTaxeFonciere.Annee, AideChampsTaxeFonciere.SituationMaintienAnnee(dispositifs));
        QuotePart = new ChampTaxeFonciere("situation.quote-part", "Quote-part de la personne (%)", TypeChampTaxeFonciere.QuotePart, AideChampsTaxeFonciere.SituationQuotePart);
        Rfr = new ChampTaxeFonciere(
            "situation.rfr", string.Create(CultureInfo.InvariantCulture, $"Revenu fiscal de référence (revenus {anneeRevenus})"), TypeChampTaxeFonciere.Euros, AideChampsTaxeFonciere.SituationRfr(dispositifs));
        Parts = new ChampTaxeFonciere("situation.parts", "Nombre de parts", TypeChampTaxeFonciere.Parts, AideChampsTaxeFonciere.SituationParts(dispositifs));
    }

    public ChampTaxeFonciere DateNaissance { get; }

    public CaseTaxeFonciere AspaOuAsi { get; }

    public CaseTaxeFonciere Aah { get; }

    public ListeTaxeFonciere Occupation { get; }

    public ListeTaxeFonciere MaintienOrigine { get; }

    public ChampTaxeFonciere MaintienAnnee { get; }

    public ChampTaxeFonciere QuotePart { get; }

    public ChampTaxeFonciere Rfr { get; }

    public ChampTaxeFonciere Parts { get; }

    /// <summary>Champs texte de la situation, dans l'ordre d'affichage.</summary>
    public IReadOnlyList<ChampTaxeFonciere> Champs => [DateNaissance, MaintienAnnee, QuotePart, Rfr, Parts];

    public IReadOnlyList<CaseTaxeFonciere> Cases => [AspaOuAsi, Aah];

    public IReadOnlyList<ListeTaxeFonciere> Listes => [Occupation, MaintienOrigine];

    /// <summary>Nombre de valeurs présentes (champs remplis, cases cochées, choix faits).</summary>
    public int Renseignes => Champs.Count(c => !c.EstVide) + Cases.Count(c => c.Coche) + Listes.Count(l => !l.EstVide);

    public bool EstVide => Renseignes == 0;

    /// <summary>Le maintien est utilisé dès que l'origine ou l'année est renseignée.</summary>
    public bool MaintienUtilise => !MaintienOrigine.EstVide || !MaintienAnnee.EstVide;

    internal void ActualiserObligation()
    {
        MaintienAnnee.Obligatoire = !MaintienOrigine.EstVide;
        MaintienOrigine.DefinirErreur(MaintienOrigine.EstVide && !MaintienAnnee.EstVide ? "Choisir le dispositif d'origine du maintien." : null);
    }

    internal void Vider()
    {
        foreach (var c in Champs)
        {
            c.Definir(string.Empty);
        }

        foreach (var c in Cases)
        {
            c.Definir(false);
        }

        foreach (var l in Listes)
        {
            l.Definir(string.Empty);
        }

        MaintienOrigine.DefinirErreur(null);
    }
}

/// <summary>Dispositif affiché (J27, D49) : libellé, statut « Appliqué » ou « Non appliqué », détail (motif avec la valeur en cause), effet sur le total (euros, vide si non appliqué) et référence.</summary>
public sealed record DispositifAffiche(string Code, string Libelle, string Statut, string Detail, string Montant, string Reference, bool Applique);
