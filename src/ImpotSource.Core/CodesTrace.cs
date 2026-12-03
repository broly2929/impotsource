using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>Codes stables des lignes de trace (<see cref="LigneTrace.Code"/>). Ne jamais modifier un code publié.</summary>
public static class CodesTrace
{
    /// <summary>Décote : impôt avant décote (I).</summary>
    public const string DecoteImpotAvant = "decote.impot-avant";

    /// <summary>Décote : forfait applicable.</summary>
    public const string DecoteForfait = "decote.forfait";

    /// <summary>Décote : fraction de l'impôt (coefficient × I).</summary>
    public const string DecoteFraction = "decote.fraction";

    /// <summary>Décote brute, avant arrondi.</summary>
    public const string DecoteBrute = "decote.brute";

    /// <summary>Arrondi de la décote à l'euro.</summary>
    public const string DecoteArrondi = "decote.arrondi";

    /// <summary>Impôt après décote.</summary>
    public const string DecoteImpotApres = "decote.impot-apres";

    /// <summary>Dons : Dons à 75 % retenus (7UD plafonné, puis 7UQ dans la limite du plafond cumulé).</summary>
    public const string DonsBase75 = "dons.base-75";

    /// <summary>Dons : Excédent de 7UD et 7UQ basculé au taux de 66 %.</summary>
    public const string DonsExcedentVers66 = "dons.excedent-vers-66";

    /// <summary>Dons : Dons à 66 % avant limite : reports, 7UF et excédents à 75 %.</summary>
    public const string DonsBase66Brute = "dons.base-66-brute";

    /// <summary>Dons : Limite de 20 % du revenu imposable.</summary>
    public const string DonsLimite = "dons.limite-20";

    /// <summary>Dons : Dons à 66 % retenus dans la limite.</summary>
    public const string DonsBase66Retenue = "dons.base-66-retenue";

    /// <summary>Dons : Excédent reportable sur les années suivantes (non affiché par le simulateur).</summary>
    public const string DonsReportGenere = "dons.report-genere";

    /// <summary>Dons : Report 7XS non imputé, définitivement perdu (non affiché par le simulateur).</summary>
    public const string DonsReportPerdu = "dons.report-perdu";

    /// <summary>Dons : Réduction à 75 % avant arrondi.</summary>
    public const string DonsReductionBrute75 = "dons.reduction-brute-75";

    /// <summary>Dons : Arrondi à l'euro de la réduction à 75 %.</summary>
    public const string DonsArrondi75 = "dons.arrondi-75";

    /// <summary>Dons : Réduction à 66 % avant arrondi.</summary>
    public const string DonsReductionBrute66 = "dons.reduction-brute-66";

    /// <summary>Dons : Arrondi à l'euro de la réduction à 66 %.</summary>
    public const string DonsArrondi66 = "dons.arrondi-66";

    /// <summary>Dons : Réduction pour dons arrondie.</summary>
    public const string DonsReduction = "dons.reduction";

    /// <summary>Salarié à domicile : Plafond des dépenses (majoré, première année ou invalidité).</summary>
    public const string SalarieDomicilePlafond = "salarie-domicile.plafond";

    /// <summary>Salarié à domicile : Dépenses 7DB diminuées des aides 7DR.</summary>
    public const string SalarieDomicileDepensesNettes = "salarie-domicile.depenses-nettes";

    /// <summary>Salarié à domicile : Dépenses retenues dans la limite du plafond.</summary>
    public const string SalarieDomicileBaseRetenue = "salarie-domicile.base-retenue";

    /// <summary>Salarié à domicile : Crédit salarié à domicile avant arrondi.</summary>
    public const string SalarieDomicileCreditBrut = "salarie-domicile.credit-brut";

    /// <summary>Salarié à domicile : Arrondi du crédit salarié à domicile.</summary>
    public const string SalarieDomicileArrondi = "salarie-domicile.arrondi";

    /// <summary>Salarié à domicile : Crédit salarié à domicile arrondi.</summary>
    public const string SalarieDomicileCredit = "salarie-domicile.credit";

    /// <summary>Garde des enfants : Frais de garde retenus après plafonds par enfant.</summary>
    public const string GardeBaseRetenue = "garde.base-retenue";

    /// <summary>Garde des enfants : Crédit de garde avant arrondi.</summary>
    public const string GardeCreditBrut = "garde.credit-brut";

    /// <summary>Garde des enfants : Arrondi du crédit de garde.</summary>
    public const string GardeArrondi = "garde.arrondi";

    /// <summary>Garde des enfants : Crédit de garde arrondi.</summary>
    public const string GardeCredit = "garde.credit";

    /// <summary>Frais de scolarité : Réduction pour frais de scolarité avant arrondi.</summary>
    public const string ScolariteBrut = "scolarite.brut";

    /// <summary>Frais de scolarité : Arrondi de la réduction pour frais de scolarité.</summary>
    public const string ScolariteArrondi = "scolarite.arrondi";

    /// <summary>Frais de scolarité : Réduction pour frais de scolarité arrondie.</summary>
    public const string ScolariteReduction = "scolarite.reduction";

    /// <summary>Cotisations syndicales : Crédit du déclarant 1 avant arrondi.</summary>
    public const string SyndicatsDeclarant1 = "syndicats.declarant-1";

    /// <summary>Cotisations syndicales : Crédit du déclarant 2 avant arrondi.</summary>
    public const string SyndicatsDeclarant2 = "syndicats.declarant-2";

    /// <summary>Cotisations syndicales : Crédit de cotisations syndicales du foyer avant arrondi.</summary>
    public const string SyndicatsBrut = "syndicats.brut";

    /// <summary>Cotisations syndicales : Arrondi du crédit de cotisations syndicales.</summary>
    public const string SyndicatsArrondi = "syndicats.arrondi";

    /// <summary>Cotisations syndicales : Crédit de cotisations syndicales arrondi.</summary>
    public const string SyndicatsCredit = "syndicats.credit";

    /// <summary>Plafonnement global : Avantages fiscaux soumis au plafonnement (salarié à domicile et garde).</summary>
    public const string PlafonnementAvantages = "plafonnement.avantages";

    /// <summary>Plafonnement global : Plafond des avantages fiscaux.</summary>
    public const string PlafonnementPlafond = "plafonnement.plafond";

    /// <summary>Plafonnement global : Excédent ajouté à l'impôt.</summary>
    public const string PlafonnementExcedent = "plafonnement.excedent";

    /// <summary>Assemblage et impôt du foyer : Réductions d'impôt imputées (limitées à l'impôt après décote).</summary>
    public const string ReductionsTotal = "reductions.total";

    /// <summary>Assemblage et impôt du foyer : Réductions non imputées faute d'impôt, perdues.</summary>
    public const string ReductionsPerdues = "reductions.perdues";

    /// <summary>Assemblage et impôt du foyer : Crédits d'impôt de salarié à domicile, garde et cotisations syndicales.</summary>
    public const string CreditsTotal = "credits.total";

    /// <summary>Assemblage et impôt du foyer : Impôt au barème après décote et réductions.</summary>
    public const string FoyerImpotApresReductions = "foyer.impot-apres-reductions";

    /// <summary>Assemblage et impôt du foyer : Impôt avant crédits.</summary>
    public const string FoyerImpotAvantCredits = "foyer.impot-avant-credits";

    /// <summary>Assemblage et impôt du foyer : Crédit 2CK.</summary>
    public const string FoyerCredit2Ck = "foyer.credit-2ck";

    /// <summary>Assemblage et impôt du foyer : Impôt net.</summary>
    public const string FoyerImpotNet = "foyer.impot-net";

    /// <summary>Assemblage et impôt du foyer : Seuil de mise en recouvrement.</summary>
    public const string FoyerSeuilRecouvrement = "foyer.seuil-recouvrement";

    /// <summary>Assemblage et impôt du foyer : Montant mis en recouvrement.</summary>
    public const string FoyerMontantMisEnRecouvrement = "foyer.mis-en-recouvrement";

    /// <summary>Assemblage et impôt du foyer : Restitution.</summary>
    public const string FoyerRestitution = "foyer.restitution";

    /// <summary>Assemblage et impôt du foyer : Avance de janvier 8EA.</summary>
    public const string FoyerAvance8Ea = "foyer.avance-8ea";

    /// <summary>Assemblage et impôt du foyer : Solde à payer ou à rembourser.</summary>
    public const string FoyerSolde = "foyer.solde";

    /// <summary>Assemblage et impôt du foyer : Impôt retenu dans B de la CDHR : barème après réductions et crédits J6, non plafonné à 0 (V71).</summary>
    public const string FoyerCdhrBCreditsJ6 = "cdhr.b-credits-j6";

    /// <summary>Taux de prélèvement à la source : A, impôt après décote avant réductions et crédits (0 si non mis en recouvrement).</summary>
    public const string PasImpotA = "pas.impot-a";

    /// <summary>Taux de prélèvement à la source : B, revenus du champ du PAS (montants nets imposables).</summary>
    public const string PasRevenusB = "pas.revenus-b";

    /// <summary>Taux de prélèvement à la source : C, total des revenus imposables avant déficits globaux, charges et abattements.</summary>
    public const string PasRevenusC = "pas.revenus-c";

    /// <summary>Taux de prélèvement à la source : D, crédit d'impôt égal à l'impôt étranger (0 en v1).</summary>
    public const string PasCreditD = "pas.credit-d";

    /// <summary>Taux de prélèvement à la source : E = A × B / C − D, arrondi à l'euro.</summary>
    public const string PasNumerateurE = "pas.numerateur-e";

    /// <summary>Taux de prélèvement à la source : F, revenus du champ du PAS pour leur montant déclaré.</summary>
    public const string PasDenominateurF = "pas.denominateur-f";

    /// <summary>Taux de prélèvement à la source : taux = E / F × 100, arrondi à une décimale.</summary>
    public const string PasTaux = "pas.taux";

    /// <summary>Taux de prélèvement à la source : impôt non mis en recouvrement, A ramené à 0.</summary>
    public const string PasSeuilRecouvrement = "pas.seuil-recouvrement";

    /// <summary>Taux de prélèvement à la source : taux nul de l'art. 204 H II.</summary>
    public const string PasTauxNul = "pas.taux-nul";

    /// <summary>Taux individualisé : conjoint aux revenus personnels les plus faibles.</summary>
    public const string PasIndividualiseConjointFaible = "pas.individualise.conjoint-faible";

    /// <summary>Taux individualisé : revenu imposable du conjoint aux revenus les plus faibles.</summary>
    public const string PasIndividualiseRevenuImposable = "pas.individualise.revenu-imposable";

    /// <summary>Taux individualisé : détail de l'impôt du conjoint aux revenus les plus faibles (lignes du quotient familial sans code propre).</summary>
    public const string PasIndividualiseImpotConjoint = "pas.individualise.impot-conjoint";

    /// <summary>Taux individualisé : taux du déclarant 1.</summary>
    public const string PasIndividualiseTaux1 = "pas.individualise.taux-1";

    /// <summary>Taux individualisé : taux du déclarant 2.</summary>
    public const string PasIndividualiseTaux2 = "pas.individualise.taux-2";

    /// <summary>Taux par défaut (grille) : ligne retenue.</summary>
    public const string PasTauxNeutre = "pas.taux-neutre";

    /// <summary>Acomptes : assiette (revenus fonciers nets, catégorie négative comptée 0).</summary>
    public const string AcomptesAssiette = "acomptes.assiette";

    /// <summary>Acomptes : impôt sur le revenu mensuel.</summary>
    public const string AcomptesIrMensuel = "acomptes.ir-mensuel";

    /// <summary>Acomptes : prélèvements sociaux mensuels.</summary>
    public const string AcomptesPsMensuel = "acomptes.ps-mensuel";

    /// <summary>Acomptes : total mensuel et seuil de versement.</summary>
    public const string AcomptesTotalMensuel = "acomptes.total-mensuel";

    /// <summary>Acomptes : impôt sur le revenu trimestriel.</summary>
    public const string AcomptesIrTrimestriel = "acomptes.ir-trimestriel";

    /// <summary>Acomptes : prélèvements sociaux trimestriels.</summary>
    public const string AcomptesPsTrimestriel = "acomptes.ps-trimestriel";

    /// <summary>Acomptes : total trimestriel et seuil de versement.</summary>
    public const string AcomptesTotalTrimestriel = "acomptes.total-trimestriel";

    /// <summary>Modulation : taux modulé (taux de foyer recalculé sur le foyer estimé).</summary>
    public const string ModulationTauxModule = "modulation.taux-module";

    /// <summary>Modulation : prélèvement estimé de l'année en cours.</summary>
    public const string ModulationPrelevementEstime = "modulation.prelevement-estime";

    /// <summary>Modulation : prélèvement sans modulation (pondération 2/3 - 1/3).</summary>
    public const string ModulationPrelevementSansModulation = "modulation.prelevement-sans-modulation";

    /// <summary>Modulation : écart relatif entre le prélèvement sans modulation et le prélèvement estimé.</summary>
    public const string ModulationEcart = "modulation.ecart";

    /// <summary>Modulation : décision (hausse libre, baisse admise si l'écart dépasse le seuil).</summary>
    public const string ModulationDecision = "modulation.decision";

    /// <summary>Régularisation : impôt sur le revenu dû.</summary>
    public const string RegularisationImpotDu = "regularisation.impot-du";

    /// <summary>Régularisation : prélèvement à la source déjà payé (8HV + 8IV).</summary>
    public const string RegularisationPas = "regularisation.pas";

    /// <summary>Régularisation : acomptes d'impôt déjà payés (8HW + 8IW).</summary>
    public const string RegularisationAcomptes = "regularisation.acomptes";

    /// <summary>Régularisation : solde de l'impôt sur le revenu.</summary>
    public const string RegularisationSolde = "regularisation.solde";

    /// <summary>Régularisation : prélèvements sociaux restant à payer (après acomptes 8HX et 8IX).</summary>
    public const string RegularisationPrelevementsSociaux = "regularisation.prelevements-sociaux";

    /// <summary>Régularisation : montant restant à payer total (solde IR positif + prélèvements sociaux).</summary>
    public const string RegularisationRestantAPayer = "regularisation.restant-a-payer";

    /// <summary>Régularisation : Montant remboursé (opposé du montant global négatif, impôt et prélèvements sociaux compensés).</summary>
    public const string RegularisationRembourse = "regularisation.rembourse";

    /// <summary>Régularisation : Prélèvements sociaux inférieurs au seuil de mise en recouvrement, non dus (règle du simulateur).</summary>
    public const string RegularisationPsSousSeuil = "regularisation.ps-sous-seuil";

    /// <summary>Taux individualisé : taux nuls (impôt du foyer non recouvré ou taux nul de l'art. 204 H II).</summary>
    public const string PasIndividualiseNuls = "pas.individualise.nuls";

    /// <summary>Taux PAS individualisés : revenus propres nets égaux, taux du foyer pour les deux conjoints.</summary>
    public const string PasIndividualiseRevenusEgaux = "pas.individualise.revenus-egaux";

    /// <summary>Taux individualisé, détail du conjoint aux revenus les plus faibles : A, impôt après décote.</summary>
    public const string ConjointFaibleImpotA = "pas.conjoint-faible.impot-a";

    /// <summary>Taux individualisé, détail du conjoint aux revenus les plus faibles : B, revenus du champ du PAS.</summary>
    public const string ConjointFaibleRevenusB = "pas.conjoint-faible.revenus-b";

    /// <summary>Taux individualisé, détail du conjoint aux revenus les plus faibles : C, total des revenus imposables.</summary>
    public const string ConjointFaibleRevenusC = "pas.conjoint-faible.revenus-c";

    /// <summary>Taux individualisé, détail du conjoint aux revenus les plus faibles : D, crédit d'impôt étranger.</summary>
    public const string ConjointFaibleCreditD = "pas.conjoint-faible.credit-d";

    /// <summary>Taux individualisé, détail du conjoint aux revenus les plus faibles : E = A × B / C − D.</summary>
    public const string ConjointFaibleNumerateurE = "pas.conjoint-faible.numerateur-e";

    /// <summary>Taux individualisé, détail du conjoint aux revenus les plus faibles : F, revenus du champ du PAS déclarés.</summary>
    public const string ConjointFaibleDenominateurF = "pas.conjoint-faible.denominateur-f";

    /// <summary>Taux individualisé, détail du conjoint aux revenus les plus faibles : taux = E / F × 100.</summary>
    public const string ConjointFaibleTaux = "pas.conjoint-faible.taux";

    /// <summary>Codes des lignes du détail du conjoint aux revenus les plus faibles.</summary>
    public static readonly IReadOnlySet<string> CodesConjointFaible = new HashSet<string>
    {
        ConjointFaibleImpotA,
        ConjointFaibleRevenusB,
        ConjointFaibleRevenusC,
        ConjointFaibleCreditD,
        ConjointFaibleNumerateurE,
        ConjointFaibleDenominateurF,
        ConjointFaibleTaux,
    };

    /// <summary>Moitié des parts du foyer (taux individualisé).</summary>
    public const string PartsMoitie = "parts.moitie";

    /// <summary>Majoration de parts d'un conjoint (moitié des parts du foyer).</summary>
    public const string PartsMoitieMajoration = "parts.moitie.majoration";

    /// <summary>Nombre de parts de chaque conjoint (moitié des parts du foyer).</summary>
    public const string PartsMoitieTotal = "parts.moitie.total";

    /// <summary>LMNP au réel : frais d'acquisition ventilés sur une immobilisation (V113).</summary>
    public const string LmnpAmortFrais = "lmnp-amort.frais";

    /// <summary>LMNP au réel : base amortissable d'une immobilisation.</summary>
    public const string LmnpAmortBase = "lmnp-amort.base";

    /// <summary>LMNP au réel : jours de l'exercice amortis (V104, V105).</summary>
    public const string LmnpAmortJours = "lmnp-amort.jours";

    /// <summary>LMNP au réel : dotation de l'exercice (V105).</summary>
    public const string LmnpAmortDotation = "lmnp-amort.dotation";

    /// <summary>LMNP au réel : valeur nette comptable de fin d'exercice ou de sortie.</summary>
    public const string LmnpAmortVnc = "lmnp-amort.vnc";

    /// <summary>LMNP au réel : frais d'acquisition passés en charge.</summary>
    public const string LmnpAmortFraisCharge = "lmnp-amort.frais-charge";

    /// <summary>LMNP au réel : totaux 2033-C des terrains (brut de fin, dotations, amortissements de fin).</summary>
    public const string LmnpAmortTotalTerrains = "lmnp-amort.total-terrains";

    /// <summary>LMNP au réel : totaux 2033-C des constructions.</summary>
    public const string LmnpAmortTotalConstructions = "lmnp-amort.total-constructions";

    /// <summary>LMNP au réel : totaux 2033-C des agencements et travaux.</summary>
    public const string LmnpAmortTotalAgencements = "lmnp-amort.total-agencements";

    /// <summary>LMNP au réel : totaux 2033-C du mobilier (autres immobilisations corporelles).</summary>
    public const string LmnpAmortTotalMobilier = "lmnp-amort.total-mobilier";

    /// <summary>LMNP au réel : total général 2033-C.</summary>
    public const string LmnpAmortTotal = "lmnp-amort.total";

    /// <summary>LMNP au réel : immobilisation exclue de l'exercice (mise en service postérieure ou sortie antérieure).</summary>
    public const string LmnpAmortExclue = "lmnp-amort.exclue";

    /// <summary>LMNP au réel, compte de résultat : recettes d'un bien (loyers et valeur locative, V117).</summary>
    public const string LmnpResRecettes = "lmnp-res.recettes";

    /// <summary>LMNP au réel, compte de résultat : autres charges d'un bien (art. 39 C II, 2 ; V110).</summary>
    public const string LmnpResCharges = "lmnp-res.charges";

    /// <summary>LMNP au réel, compte de résultat : frais d'acquisition passés en charge de l'exercice (V110).</summary>
    public const string LmnpResFraisAcquisition = "lmnp-res.frais-acquisition";

    /// <summary>LMNP au réel, compte de résultat : VNC des immobilisations sorties, passée en charges.</summary>
    public const string LmnpResVncSorties = "lmnp-res.vnc-sorties";

    /// <summary>LMNP au réel, compte de résultat : dotation comptabilisée d'un bien.</summary>
    public const string LmnpResDotation = "lmnp-res.dotation";

    /// <summary>LMNP au réel, compte de résultat : plafond de déduction de l'amortissement (art. 39 C II, 2 ; V109).</summary>
    public const string LmnpResPlafond = "lmnp-res.plafond";

    /// <summary>LMNP au réel, compte de résultat : dotation déduite et différé de l'exercice (V108).</summary>
    public const string LmnpResDotationDeduite = "lmnp-res.dotation-deduite";

    /// <summary>LMNP au réel, compte de résultat : différés antérieurs imputés (art. 39 C II, 3 ; V108).</summary>
    public const string LmnpResDifferes = "lmnp-res.differes";

    /// <summary>LMNP au réel, compte de résultat : stock différé de fin d'exercice.</summary>
    public const string LmnpResStockFin = "lmnp-res.stock-fin";

    /// <summary>LMNP au réel, compte de résultat : résultats comptable et fiscal d'un bien, réintégration et déduction (V112).</summary>
    public const string LmnpResResultat = "lmnp-res.resultat";

    /// <summary>LMNP au réel, compte de résultat : cumul des amortissements pratiqués et admis en déduction (affichage).</summary>
    public const string LmnpResCumul = "lmnp-res.cumul";

    /// <summary>LMNP au réel, compte de résultat : ligne exacte de la 2033-B d'un titulaire.</summary>
    public const string LmnpResLiasse = "lmnp-res.liasse";

    /// <summary>LMNP au réel, compte de résultat : ligne arrondie de la 2033-B d'un titulaire (V119).</summary>
    public const string LmnpResArrondi = "lmnp-res.arrondi";

    /// <summary>LMNP au réel, compte de résultat : comptabilité super-simplifiée (V107), sans effet de calcul.</summary>
    public const string LmnpResSuperSimplifiee = "lmnp-res.super-simplifiee";

    /// <summary>LMNP au réel : limite de l'art. 39 C II appréciée globalement pour un titulaire (BOI-BIC-AMT-20-40-10-20 § 100 ; V109).</summary>
    public const string LmnpResLimiteTitulaire = "lmnp-res.limite-titulaire";

    /// <summary>LMNP au réel : répartition de la fraction exclue entre les biens du titulaire (V120).</summary>
    public const string LmnpResRepartitionExclue = "lmnp-res.repartition-exclue";

    /// <summary>LMNP au réel : charges de l'activité non afférentes aux biens, hors limite (BOI-BIC-AMT-20-40-10-20 § 70).</summary>
    public const string LmnpResChargesNonAfferentes = "lmnp-res.charges-non-afferentes";

    /// <summary>LMNP au réel : suivi des différés d'un bien par année d'origine (BOI-BIC-AMT-20-40-10-40 § 1).</summary>
    public const string LmnpResSuivi = "lmnp-res.suivi";

    /// <summary>LMNP au réel : période de location d'un bien, fraction de dotation soumise à la limite (BOI-BIC-AMT-20-40-10-20 § 1, al. 2 ; V122).</summary>
    public const string LmnpResPeriodeLocation = "lmnp-res.periode-location";

    /// <summary>LMNP au réel : cessation de la location, stock des biens non loués imputé sur le bénéfice restant (BOI-BIC-AMT-20-40-10-30 § 130 à 150 ; V111).</summary>
    public const string LmnpResCessationLocation = "lmnp-res.cessation-location";

    /// <summary>LMNP au réel : cession d'un bien, stock différé éteint, plus-value hors périmètre (V111, V123).</summary>
    public const string LmnpResCession = "lmnp-res.cession";

    /// <summary>LMNP au réel : affectation du résultat d'un titulaire aux cases de la 2042 C PRO selon le choix saisi (5NA / 5NM / 5NY / 5WE et équivalents ; V124).</summary>
    public const string LmnpResAffectation = "lmnp-res.affectation";

    /// <summary>LMNP au réel : alerte d'information, recettes d'un titulaire au-delà de 23 000 € (CSS art. L. 611-1, 6° ; V125), sans effet de calcul.</summary>
    public const string LmnpResAlerteCotisations = "lmnp-res.alerte-cotisations";

    /// <summary>LMNP au réel : reprise de l'exercice suivant (stocks différés par bien, déficits antérieurs du foyer).</summary>
    public const string LmnpResReprise = "lmnp-res.reprise";

    /// <summary>Taxe foncière : cotisation de la commune (base × taux, arrondie à l'euro ; CGI art. 1657, 1, al. 4).</summary>
    public const string TfCotisationCommune = "tf.cotisation.commune";

    /// <summary>Taxe foncière : cotisation de l'EPCI à fiscalité propre.</summary>
    public const string TfCotisationEpci = "tf.cotisation.epci";

    /// <summary>Taxe foncière : cotisation d'un syndicat de communes.</summary>
    public const string TfCotisationSyndicat = "tf.cotisation.syndicat";

    /// <summary>Taxe foncière : cotisation de la taxe spéciale d'équipement.</summary>
    public const string TfCotisationTse = "tf.cotisation.tse";

    /// <summary>Taxe foncière : cotisation de la taxe GEMAPI.</summary>
    public const string TfCotisationGemapi = "tf.cotisation.gemapi";

    /// <summary>Taxe foncière : cotisation de la taxe additionnelle spéciale annuelle d'Île-de-France.</summary>
    public const string TfCotisationTaxeIdf = "tf.cotisation.taxe-idf";

    /// <summary>Taxe foncière : base de la TEOM = revenu net de l'article 1388 (CGI art. 1522, I), abattements des art. 1388 bis et suivants non appliqués (BOI-IF-AUT-90-10-20240703 § 320).</summary>
    public const string TfBaseTeom = "tf.base-teom";

    /// <summary>Taxe foncière : cotisation de TEOM (base × taux arrondie, plus la part incitative saisie).</summary>
    public const string TfCotisationTeom = "tf.cotisation.teom";

    /// <summary>Taxe foncière : frais de gestion de la catégorie commune, EPCI et GEMAPI (CGI art. 1641 ; V132).</summary>
    public const string TfFraisTfpbGemapi = "tf.frais.tfpb-gemapi";

    /// <summary>Taxe foncière : frais de gestion de la catégorie syndicats et taxe additionnelle d'Île-de-France (CGI art. 1641 ; V132).</summary>
    public const string TfFraisSyndicatsTaxeIdf = "tf.frais.syndicats-taxe-idf";

    /// <summary>Taxe foncière : frais de gestion de la taxe spéciale d'équipement (CGI art. 1641 ; V132).</summary>
    public const string TfFraisTse = "tf.frais.tse";

    /// <summary>Taxe foncière : frais de gestion de la TEOM (CGI art. 1641 ; V132).</summary>
    public const string TfFraisTeom = "tf.frais.teom";

    /// <summary>Taxe foncière : lecture alternative de V132 (frais de chaque composante arrondie séparément), information seulement, sans effet sur le total.</summary>
    public const string TfFraisAlternatif = "tf.frais-alternatif";

    /// <summary>Taxe foncière : total de l'avis (somme des cotisations arrondies et des frais arrondis).</summary>
    public const string TfTotal = "tf.total";

    /// <summary>Taxe foncière : seuil de mise en recouvrement de 12 € (CGI art. 1657, 2 ; V133).</summary>
    public const string TfSeuil = "tf.seuil";

    /// <summary>Taxe foncière : montant à payer après le seuil de mise en recouvrement.</summary>
    public const string TfAPayer = "tf.a-payer";

    /// <summary>Taxe foncière : exonération du I de l'art. 1390 (ASPA, ASI), sans condition de revenu ni d'âge (D49).</summary>
    public const string TfDispositif1390 = "tf.dispositif.1390-i";

    /// <summary>Taxe foncière : extension de l'exonération aux titulaires de l'AAH (BOI-IF-TFB-10-55-10 § 10 et 40 : seul fondement ; D49).</summary>
    public const string TfDispositifAah = "tf.dispositif.aah";

    /// <summary>Taxe foncière : exonération de l'art. 1391, I (plus de 75 ans, revenu sous le seuil de l'art. 1417, I).</summary>
    public const string TfDispositif1391 = "tf.dispositif.1391-i";

    /// <summary>Taxe foncière : maintien de l'exonération (art. 1390, II ; 1391, II) : exonération les deux premières années, abattement de 2/3 puis de 1/3.</summary>
    public const string TfDispositifMaintien = "tf.dispositif.maintien";

    /// <summary>Taxe foncière : dégrèvement de 100 € de l'art. 1391 B (plus de 65 ans, 75 ans au plus).</summary>
    public const string TfDispositif1391B = "tf.dispositif.1391-b";

    /// <summary>Taxe foncière : âge ne donnant droit ni à l'art. 1391 ni à l'art. 1391 B (V138).</summary>
    public const string TfDispositifAge = "tf.dispositif.age";

    /// <summary>Taxe foncière : base retenue d'une collectivité après l'abattement de maintien, arrondie à l'euro avant la cotisation (V143).</summary>
    public const string TfMaintienBase = "tf.maintien.base";

    /// <summary>Taxe foncière : exonération (montant négatif), cotisations des six collectivités et frais afférents, jamais la TEOM ; quote-part appliquée (V141).</summary>
    public const string TfExoneration = "tf.exoneration";

    /// <summary>Taxe foncière : dégrèvement de l'art. 1391 B (montant négatif), 100 € limités à la cotisation restante, frais compris (V139, V142).</summary>
    public const string TfDegrevement = "tf.degrevement";

    /// <summary>Taxe foncière : total de l'avis avant tout dispositif personnel.</summary>
    public const string TfTotalAvantDispositifs = "tf.total-avant-dispositifs";

    /// <summary>Taxe foncière : total de la lecture alternative (a) de V132, calculé entièrement selon cette lecture (D52), information seulement.</summary>
    public const string TfTotalAlternatif = "tf.total-alternatif";

    /// <summary>Taxe foncière : mention du plafonnement de l'art. 1391 B ter, non calculé (revenu sous le seuil de l'art. 1417, II ; V144).</summary>
    public const string TfMention1391BTer = "tf.mention.1391-b-ter";

    /// <summary>Taxe foncière : mention du dégrèvement de l'art. 1391 B non accordé d'office après un abattement de maintien (BOI-IF-TFB-10-55-30 § 70).</summary>
    public const string TfMentionMaintien1391B = "tf.mention.maintien-1391-b";
}
