using ImpotSource.Core;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

/// <summary>
/// Aides des champs du module « Taxe foncière » (J26, D48), centralisées ici : aucun texte d'aide n'est écrit dans le XAML. Chaque aide dit à quoi sert le champ, s'il est obligatoire ou facultatif, son effet s'il reste
/// vide et où trouver la valeur sur l'avis <b>en termes génériques</b> : aucune source admise ne décrit les libellés ni la mise en page de l'avis (note de cadrage, § 6), donc aucun intitulé de l'avis n'est reproduit.
/// Exception (J54, étape 3, D73 partie 3, demande de Broly) : l'aide du revenu net cadastral dit où lire le chiffre sur l'avis (page 2, ligne des bases) et ce qu'il faut en penser. Seules les règles déjà couvertes en J24 et J25 sont citées (CGI art. 1388, 1522, 1641, 1657 ; V132 et V133 de <c>docs/fiscal/a-verifier-simulateur.md</c>). Les textes sont publics (constantes) ; chaque champ les
/// reçoit à sa création (<see cref="IChampAvecAide.Aide"/>), la fenêtre d'aide les affiche par champ. Les textes qui citent un taux de frais ou le seuil de mise en recouvrement sont produits à partir des paramètres du
/// millésime (<see cref="ParametresTaxeFonciere"/>), mis en forme par <see cref="Formats"/> : aucun taux ni seuil écrit en dur.
/// </summary>
public static class AideChampsTaxeFonciere
{
    private const string OuLire = "Cherchez-le sur votre avis de taxe foncière, dans les lignes qui concernent cette taxe ; les intitulés de l'avis ne sont pas reproduits ici.";

    private const string BaseNette =
        "Base nette de cette collectivité, en euros entiers : celle de sa ligne sur l'avis, qui peut différer du revenu net cadastral ; elle ne dépasse pas le revenu net saisi plus haut. ";

    private const string TauxAvis = "Taux en pourcentage, tel qu'il figure sur l'avis, avec sa virgule décimale (par exemple 28,34) ; il n'est jamais arrondi. ";

    private const string CotisationAvis =
        "Cotisation lue sur l'avis, en euros entiers. Facultative et sans effet sur le calcul : elle sert seulement à la comparer au recalcul (écart affiché, tolérance de 0 €). Vide, la ligne n'est pas comparée.";

    private static string Pct(ParametreFiscal taux) => Formats.Pourcentage(taux.Valeur * 100m);

    // Texte général.

    /// <summary>Aide générale du module (fenêtre d'aide).</summary>
    public static string AideGenerale(ParametresTaxeFonciere p) =>
        "Ce module recalcule votre avis de taxe foncière sur les propriétés bâties 2026 à partir de ce que vous y lisez, et le compare à l'avis : tolérance de 0 € par ligne et sur le total. " +
        "Rien n'est repris d'ailleurs : base et taux de chaque collectivité sont ceux de l'avis, aucun taux communal n'est embarqué. " +
        "Règles : cotisation de chaque collectivité = base nette (revenu net cadastral, CGI art. 1388) × taux, arrondie à l'euro (CGI art. 1657, 1, la fraction de 0,50 comptant pour 1) ; frais de gestion par catégorie (CGI art. 1641) calculés sur la somme des cotisations arrondies de la catégorie ; " +
        "TEOM sur le revenu net (CGI art. 1522) ; total = cotisations + frais. Le niveau d'arrondi des frais n'est pas sourcé (V132) : en cas d'écart, la valeur de l'autre lecture est donnée à titre d'information. " +
        "Un total inférieur à " + Formats.Euros(p.SeuilMiseEnRecouvrement.Valeur) + " n'est pas mis en recouvrement (CGI art. 1657, 2) ; l'application lit ce seuil frais compris (V133). " +
        "Propriétés non bâties et taxe d'habitation sur les résidences secondaires : non prises en compte. " +
        "Fichier : un fichier enregistré avec une saisie de taxe foncière (contenu 3) ne s'ouvre pas avec ImpotSource 0.25.0 ou une version antérieure.";

    // Revenu net et valeur locative.

    /// <summary>Revenu net cadastral.</summary>
    public const string RevenuNet =
        "Revenu net cadastral, en euros entiers : base nette de la taxe foncière sur les propriétés bâties, tel que porté sur l'avis. Obligatoire. C'est aussi la base de la TEOM (CGI art. 1522) et la borne des bases ci-dessous. " +
        "Sur l'avis de taxe foncière, page 2, la ligne des bases donne une base par colonne. Si toutes les bases sont égales, c'est en principe le revenu net cadastral ; la colonne des ordures ménagères le suit, sauf plafonnement voté. Si elles diffèrent, une exonération ou un abattement propre à une collectivité a réduit une base : aucune n'est sûre. Le revenu net est la moitié de la valeur locative cadastrale (CGI art. 1388). " +
        "Sinon, voyez la zone « J'ai la valeur locative cadastrale ».";

    /// <summary>Valeur locative cadastrale (aide à la saisie, non enregistrée).</summary>
    public const string ValeurLocative =
        "Valeur locative cadastrale du bien, en euros. Facultative, hors calcul et jamais enregistrée : elle sert seulement à proposer une base nette (valeur locative réduite de l'abattement de l'article 1388, arrondie à l'euro, CGI art. 1657, 1 ; arrondi non sourcé par un exemple officiel : V137). " +
        "Rien n'est rempli seul : le bouton « Utiliser cette base » recopie la base proposée dans le champ « Revenu net cadastral ». Cherchez la valeur locative sur votre avis ; son intitulé n'est pas reproduit ici.";

    // Commune.

    public const string CommuneBase = BaseNette + "Obligatoire. " + OuLire;

    public const string CommuneTaux = TauxAvis + "Obligatoire : c'est le taux de la commune. " + OuLire;

    public const string CommuneCotisation = "Cotisation de la commune. " + CotisationAvis;

    // Intercommunalité (EPCI à fiscalité propre).

    public const string EpciBase =
        BaseNette + "Facultative tant que la ligne est vide : dès qu'un champ de la ligne est rempli, la base et le taux deviennent obligatoires (aucune valeur n'est reprise du revenu net). " + OuLire;

    public const string EpciTaux = TauxAvis + "Facultatif tant que la ligne est vide ; obligatoire dès qu'un champ de la ligne est rempli. Taux de l'intercommunalité (EPCI à fiscalité propre). " + OuLire;

    public const string EpciCotisation = "Cotisation de l'intercommunalité (EPCI). " + CotisationAvis;

    // Cas particuliers.

    public const string SyndicatBase = BaseNette + "Ligne d'un syndicat de communes, à renseigner seulement si l'avis en comporte une ; obligatoire dès qu'un champ de la ligne est rempli. " + OuLire;

    public const string SyndicatTaux = TauxAvis + "Ligne d'un syndicat de communes ; obligatoire dès qu'un champ de la ligne est rempli. " + OuLire;

    public const string SyndicatCotisation = "Cotisation du syndicat. " + CotisationAvis;

    public const string TseBase =
        BaseNette + "Ligne de la taxe spéciale d'équipement (TSE), à renseigner seulement si l'avis en comporte une ; obligatoire dès qu'un champ de la ligne est rempli. " + OuLire;

    public const string TseTaux = TauxAvis + "Taux de la taxe spéciale d'équipement (TSE) ; obligatoire dès qu'un champ de la ligne est rempli. " + OuLire;

    public const string TseCotisation = "Cotisation de la taxe spéciale d'équipement (TSE). " + CotisationAvis;

    public const string GemapiBase =
        BaseNette + "Ligne de la taxe GEMAPI, à renseigner seulement si l'avis en comporte une ; obligatoire dès qu'un champ de la ligne est rempli. " + OuLire;

    public const string GemapiTaux = TauxAvis + "Taux de la taxe GEMAPI ; obligatoire dès qu'un champ de la ligne est rempli. " + OuLire;

    public const string GemapiCotisation = "Cotisation de la taxe GEMAPI. " + CotisationAvis;

    public const string TaxeIdfBase =
        BaseNette + "Ligne de la taxe additionnelle spéciale annuelle d'Île-de-France, à renseigner seulement si l'avis en comporte une ; obligatoire dès qu'un champ de la ligne est rempli. " + OuLire;

    public const string TaxeIdfTaux = TauxAvis + "Taux de la taxe additionnelle d'Île-de-France ; obligatoire dès qu'un champ de la ligne est rempli. " + OuLire;

    public const string TaxeIdfCotisation = "Cotisation de la taxe additionnelle d'Île-de-France. " + CotisationAvis;

    // TEOM.

    public const string TeomTaux =
        "Taux de la taxe d'enlèvement des ordures ménagères (TEOM), en pourcentage tel que sur l'avis, avec sa virgule décimale ; il n'est jamais arrondi. Facultatif tant que la TEOM n'est pas utilisée ; obligatoire dès qu'un champ de la TEOM est rempli ou la case cochée. " +
        "La TEOM est calculée sur le revenu net saisi (CGI art. 1522). " + OuLire;

    public const string TeomBaseAvis =
        "Base de la TEOM lue sur l'avis, en euros entiers. Facultative et sans effet sur le calcul : le recalcul prend le revenu net (CGI art. 1522), la valeur lue sert seulement à la comparer. Vide, elle n'est pas comparée. " + OuLire;

    public const string TeomPartIncitative =
        "Part incitative de la TEOM, en euros entiers, telle que calculée par la collectivité. Facultative : vide, elle compte pour zéro. Elle s'ajoute à la TEOM calculée par le taux, sans arrondi supplémentaire (V132). " + OuLire;

    public static string TeomCinqAnnees(ParametresTaxeFonciere p) =>
        "À cocher si la TEOM est dans les cinq premières années de la part incitative : les frais de gestion sont alors de " + Pct(p.TeomPartIncitative.Total) + " sur toute la TEOM, part fixe comprise (CGI art. 1641, I-A, h), au lieu de " + Pct(p.Teom.Total) + ". " +
        "Facultatif, décoché par défaut : c'est un choix de votre part, aucun critère n'est appliqué automatiquement. Cocher la case rend le taux de la TEOM obligatoire.";

    public const string TeomCotisation = "Cotisation de la TEOM. " + CotisationAvis;

    // Frais, total, montant à payer.

    private const string LuSurAvis = "Facultatif et sans effet sur le calcul : il sert seulement à la comparer au recalcul (tolérance de 0 €). Vide, il n'est pas comparé. En euros entiers. ";

    public static string FraisTfpbGemapi(ParametresTaxeFonciere p) =>
        "Frais de gestion lus sur l'avis pour la commune, l'intercommunalité (EPCI) et la GEMAPI (taux de " + Pct(p.Tfpb.Total) + ", CGI art. 1641, calculés sur la somme des cotisations arrondies de la catégorie). " + LuSurAvis + OuLire;

    public static string FraisSyndicatsTaxeIdf(ParametresTaxeFonciere p) =>
        "Frais de gestion lus sur l'avis pour les syndicats et la taxe additionnelle d'Île-de-France (taux de " + Pct(p.Syndicats.Total) + ", CGI art. 1641). " + LuSurAvis + OuLire;

    public static string FraisTse(ParametresTaxeFonciere p) => "Frais de gestion lus sur l'avis pour la taxe spéciale d'équipement (taux de " + Pct(p.Tse.Total) + ", CGI art. 1641). " + LuSurAvis + OuLire;

    public static string FraisTeom(ParametresTaxeFonciere p) => "Frais de gestion lus sur l'avis pour la TEOM (" + Pct(p.Teom.Total) + ", ou " + Pct(p.TeomPartIncitative.Total) + " dans les cinq premières années de la part incitative, CGI art. 1641). " + LuSurAvis + OuLire;

    public const string TotalAvis = "Total de l'avis, frais compris, en euros entiers. " + LuSurAvis + OuLire;

    public static string MontantAPayerAvis(ParametresTaxeFonciere p) =>
        "Montant à payer lu sur l'avis, en euros entiers. Il vaut 0 € quand le total est inférieur à " + Formats.Euros(p.SeuilMiseEnRecouvrement.Valeur) + " et n'est donc pas mis en recouvrement (CGI art. 1657, 2 ; lecture V133). " + LuSurAvis + OuLire;

    // Ma situation (J27, D49) : dispositifs personnels. Aucune source ne décrit les libellés de l'avis ; ces aides citent les articles du CGI et les fiches du BOFiP lus pour le jalon (note de cadrage, § 11).

    private static string DateLongue(System.DateOnly d)
    {
        string[] mois = ["janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre"];
        return (d.Day == 1 ? "1er" : d.Day.ToString(System.Globalization.CultureInfo.InvariantCulture)) + " " + mois[d.Month - 1] + " " + d.Year.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string Eur(ParametreFiscal p) => Formats.Euros(p.Valeur);

    /// <summary>Case « Titulaire de l'ASPA ou de l'ASI » (art. 1390, I).</summary>
    public const string SituationAspaOuAsi =
        "À cocher si la personne décrite est titulaire de l'allocation de solidarité aux personnes âgées (ASPA) ou de l'allocation supplémentaire d'invalidité (ASI) : exonération de l'art. 1390, I, pour son habitation principale, " +
        "sans condition de revenu ni d'âge. Facultative, décochée par défaut. Elle ne concerne ni la TEOM ni ses frais (BOI-IF-TFB-10-55).";

    /// <summary>Case « Titulaire de l'AAH » (extension fondée sur le BOFiP seul).</summary>
    public const string SituationAah =
        "À cocher si la personne décrite est titulaire de l'allocation aux adultes handicapés (AAH) : exonération pour son habitation principale si son revenu fiscal de référence n'excède pas le seuil de l'art. 1417, I. " +
        "Cette extension est fondée sur le BOFiP seul (BOI-IF-TFB-10-55-10 § 10 et 40) : aucune base légale n'a été trouvée sur Légifrance. Facultative, décochée par défaut.";

    /// <summary>Liste « Occupation du logement ».</summary>
    public const string SituationOccupation =
        "Occupation du logement par la personne décrite : habitation principale, autre logement qu'elle habite, ou logement qu'elle n'habite pas. Facultative ; vide, les dispositifs qui exigent une occupation sont non appliqués (« occupation non renseignée »). " +
        "L'exonération de l'art. 1391 vise l'immeuble habité par la personne ; l'art. 1390 et le dégrèvement de l'art. 1391 B, son habitation principale.";

    /// <summary>Liste « Maintien : dispositif d'origine ».</summary>
    public const string SituationMaintienOrigine =
        "Dispositif dont la personne bénéficiait avant de le perdre : art. 1390 (ASPA, ASI ; AAH comprise) ou art. 1391 (âge). Facultatif. Maintien (art. 1390, II ; 1391, II) : exonération les deux premières années suivant la dernière exonération, " +
        "puis abattement des deux tiers, puis d'un tiers sur la base, jamais sur la TEOM ; il s'efface si une exonération du I s'applique. Perte par régularisation : non traitée.";

    /// <summary>Champ « Quote-part ».</summary>
    public const string SituationQuotePart =
        "Part de la personne dans le bien, en pourcentage (de 0 exclu à 100 inclus), avec sa virgule décimale. Facultative : vide, elle vaut 100 %. Elle s'applique à l'exonération et au maintien, frais recalculés (V141 ; BOI-IF-TFB-10-55-10 § 130, " +
        "BOI-IF-TFB-10-55-30 § 30) ; elle ne s'applique pas au dégrèvement de l'art. 1391 B : 100 € entiers, un par logement (V142).";

    /// <summary>Rubrique « Personne décrite ».</summary>
    public const string SituationPersonne =
        "La personne décrite est celle au nom de laquelle le bien est imposé (propriétaire ou usufruitier), ou dont le bien est un bien propre ou un bien commun (BOI-IF-TFB-10-55-10 § 10 et 50). La condition de cohabitation a été supprimée par la loi de finances pour 2023 " +
        "(art. 102) : aucun champ n'en traite. Indivision : saisir la quote-part. Indivision successorale, veuvage et art. 1391 B bis ne sont pas pris en compte.";

    /// <summary>Rubrique « Fichier et version ».</summary>
    public const string SituationFichier =
        "Dans le fichier du foyer, la saisie de « Ma situation » est enregistrée telle que saisie, dans l'objet « situation » de la section « taxeFonciere » (contenu 3 inchangé). Un fichier de ce type ne s'ouvre pas avec ImpotSource 0.26.0 " +
        "(propriété inconnue refusée) ; un fichier de 0.26.0 se relit tel quel.";

    /// <summary>Champ « Date de naissance ».</summary>
    public static string SituationDateNaissance(ParametresDispositifsTaxeFonciere p) =>
        "Date de naissance de la personne décrite, au format jj/mm/aaaa (exemple : 10/05/1949). Facultative. Âge exact au " + DateLongue(p.DateAppreciation) + " (BOI-IF-TFB-10-30 § 10) : plus de " + Formats.Parts(p.AgeExoneration1391.Valeur) +
        " ans, exonération de l'art. 1391 ; plus de " + Formats.Parts(p.AgeDegrevement1391B.Valeur) + " ans et " + Formats.Parts(p.AgeExoneration1391.Valeur) + " ans au plus, dégrèvement de l'art. 1391 B ; " + Formats.Parts(p.AgeExoneration1391.Valeur) +
        " ans exactement relève de l'art. 1391 B (V138). Vide, aucun dispositif d'âge n'est évalué.";

    /// <summary>Champ « Maintien : dernière année d'exonération ».</summary>
    public static string SituationMaintienAnnee(ParametresDispositifsTaxeFonciere p) =>
        "Dernière année au titre de laquelle la personne a bénéficié de l'exonération du I, à quatre chiffres (exemple : " + (p.DateAppreciation.Year - 3).ToString(System.Globalization.CultureInfo.InvariantCulture) + " ; au plus " +
        (p.DateAppreciation.Year - 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + "). Obligatoire dès qu'un dispositif d'origine est choisi. Rang de l'année du maintien : " + p.DateAppreciation.Year.ToString(System.Globalization.CultureInfo.InvariantCulture) +
        " moins cette année.";

    /// <summary>Champ « Revenu fiscal de référence ».</summary>
    public static string SituationRfr(ParametresDispositifsTaxeFonciere p) =>
        "Revenu fiscal de référence des revenus " + (p.DateAppreciation.Year - 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ", en euros entiers. Facultatif ; vide, les dispositifs soumis à condition de revenu sont non appliqués. Seuil de l'art. 1417, I, limite incluse : " +
        Eur(p.Seuil1417PremierePart) + " pour la première part, plus " + Eur(p.Seuil1417DemiPart) + " par demi-part et " + Eur(p.Seuil1417QuartDePart) + " par quart ; seuils de la métropole, outre-mer et anciens bénéficiaires de 2014 non pris en compte. " +
        "Le bouton « Reprendre de l'impôt sur le revenu » le remplit, au clic seulement, depuis le résultat du module Impôt sur le revenu.";

    /// <summary>Champ « Nombre de parts ».</summary>
    public static string SituationParts(ParametresDispositifsTaxeFonciere p) =>
        "Nombre de parts de l'impôt sur le revenu des revenus " + (p.DateAppreciation.Year - 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ", avec sa virgule décimale (exemple : 2,5) : multiple de 0,25, au moins 1. Facultatif ; il fixe le seuil de l'art. 1417, I. " +
        "Le bouton « Reprendre de l'impôt sur le revenu » le remplit, au clic seulement.";

    /// <summary>Rubrique « Bases et dispositifs ».</summary>
    public static string SituationBases(ParametresDispositifsTaxeFonciere p) =>
        "Les bases saisies plus haut sont celles de l'avis avant tout dispositif personnel. Ordre : maintien (abattement sur la base de chaque ligne, jamais celle de la TEOM), exonération, puis dégrèvement de " + Eur(p.Degrevement1391B) +
        " de l'art. 1391 B sur la cotisation restante, frais compris ; le seuil de mise en recouvrement est apprécié après eux (V139, V140). La TEOM et ses frais ne sont jamais concernées. Seuils de la métropole seulement. " +
        "Le plafonnement de l'art. 1391 B ter n'est pas calculé : mention seulement (V144).";
}
