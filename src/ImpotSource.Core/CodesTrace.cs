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
}
