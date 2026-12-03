namespace ImpotSource.Presentation.Parcours;

/// <summary>
/// Entrées de glossaire communes à plusieurs parcours (impôt sur le revenu, taxe foncière, location meublée ; D50, J31 à J33) : une seule définition par terme, la même dans chaque glossaire qui la porte (rapport du verificateur-fiscal du 2026-12-03, § D,
/// points 16, 17 et 24). Le glossaire de chaque parcours référence ces entrées, il ne les recopie pas.
/// </summary>
public static class GlossaireCommun
{
    /// <summary>Nombre de parts.</summary>
    public static EntreeGlossaire NombreDeParts { get; } = new(
        Terme: "Nombre de parts",
        MotSimple: "Parts du foyer",
        Explication: "Nombre fixé par la loi selon la situation de famille et les personnes à charge ; il sert à calculer le quotient familial. Ce n'est pas le nombre de personnes du foyer.",
        Source: "CGI art. 194, I ; brochure pratique IR 2026, p. 369");

    /// <summary>Revenu fiscal de référence.</summary>
    public static EntreeGlossaire RevenuFiscalDeReference { get; } = new(
        Terme: "Revenu fiscal de référence",
        MotSimple: "Revenu du foyer retenu pour les conditions de revenu",
        Explication: "Montant net des revenus et plus-values retenus pour l'impôt sur le revenu, majoré de certains revenus exonérés ou soumis à un prélèvement libératoire, de certaines charges déduites et de certaines plus-values, énumérés par la loi. Pour la taxe foncière, c'est celui de l'année qui précède l'imposition ; il sert aux conditions de revenu des exonérations et dégrèvements.",
        Source: "CGI art. 1417, IV, 1° (version en vigueur au 2026-12-03) ; BOI-IF-TFB-10-55-10-20230627 § 40 (remarque)");

    /// <summary>Seuil de mise en recouvrement.</summary>
    public static EntreeGlossaire SeuilMiseEnRecouvrement { get; } = new(
        Terme: "Seuil de mise en recouvrement",
        MotSimple: "Montant trop faible pour être demandé",
        Explication: "Montant fixé par la loi en dessous duquel un impôt n'est pas mis en recouvrement : son paiement n'est pas demandé. Le seuil de l'impôt sur le revenu et celui des impôts directs locaux, comme la taxe foncière, sont différents.",
        Source: "CGI art. 1657, 1 bis et 2 ; brochure pratique IR 2026, p. 372");

    /// <summary>Location meublée (parcours de l'IR et de la location meublée, J32).</summary>
    public static EntreeGlossaire LocationMeublee { get; } = new(
        Terme: "Location meublée",
        MotSimple: "Logement loué avec ses meubles",
        Explication: "Location d'un logement garni de meubles, y compris de tourisme ou en chambre d'hôtes, même occasionnelle. Ses loyers ne sont pas des revenus fonciers et se déclarent dans d'autres cases.",
        Source: "CGI art. 35, I, 5° bis ; Brochure pratique IR 2026, p. 157");

    /// <summary>Impôt sur le revenu net (parcours de l'IR et de la location meublée, J32).</summary>
    public static EntreeGlossaire ImpotSurLeRevenuNet { get; } = new(
        Terme: "Impôt sur le revenu net",
        MotSimple: "Votre impôt de l'année",
        Explication: "Impôt après décote, réductions et crédits d'impôt, y compris l'imposition à taux fixe des revenus de placement et, le cas échéant, les contributions sur les hauts revenus. Il est calculé avant déduction du prélèvement à la source déjà payé ; les prélèvements sociaux n'en font pas partie.",
        Source: "Libellé IINETIR du simulateur officiel 2026");

    /// <summary>Prélèvements sociaux, amendés le 2026-12-03 (J32, rapport du verificateur-fiscal, § D) : revenus de location meublée non professionnelle ajoutés ; une seule définition pour les parcours de l'IR et de la location meublée.</summary>
    public static EntreeGlossaire PrelevementsSociaux { get; } = new(
        Terme: "Prélèvements sociaux",
        MotSimple: "Contributions sociales sur le patrimoine",
        Explication: "Contributions dues en plus de l'impôt sur le revenu sur les revenus du patrimoine : revenus fonciers, rentes viagères achetées, revenus de capitaux et revenus de location meublée non professionnelle, sauf ceux soumis aux cotisations sociales. Elles regroupent la contribution sociale généralisée, la contribution au remboursement de la dette sociale et le prélèvement de solidarité.",
        Source: "Code de la sécurité sociale, art. L136-6, I, a, b, c et f ; ordonnance n° 96-50, art. 15 ; CGI art. 235 ter ; brochure pratique IR 2026, p. 174");

    /// <summary>Pacte civil de solidarité (parcours de l'IR, de la taxe foncière et de la location meublée, J33).</summary>
    public static EntreeGlossaire Pacs { get; } = new(
        Terme: "Pacte civil de solidarité (Pacs)",
        MotSimple: "Pacs",
        Explication: "Contrat de vie commune prévu par le code civil. Pour l'impôt, les partenaires de Pacs sont imposés ensemble, comme des époux, dès l'année de la signature, sauf option cette année-là pour des impositions distinctes.",
        Source: "CGI art. 6, 1 (2e al.) et 6, 5");

    /// <summary>Habitation principale (parcours de la taxe foncière, de l'IR et de la location meublée, J33).</summary>
    public static EntreeGlossaire HabitationPrincipale { get; } = new(
        Terme: "Habitation principale",
        MotSimple: "Logement où vous vivez",
        Explication: "Logement qui constitue le domicile fiscal de la personne, occupé de façon habituelle la plus grande partie de l'année, avec ses dépendances imposées avec lui ; une résidence secondaire n'en est pas une.",
        Source: "BOI-IF-TFB-10-55-10-20230627 § 70 et 80");

    /// <summary>Micro-BIC (parcours de la location meublée et de l'IR, J33).</summary>
    public static EntreeGlossaire MicroBic { get; } = new(
        Terme: "Micro-BIC (régime des micro-entreprises)",
        MotSimple: "Régime simplifié des loyers meublés",
        Explication: "On déclare seulement ses loyers : une somme forfaitaire pour les charges est retirée automatiquement, sans tenir compte des charges réelles. Il s'applique lorsque les recettes de l'année précédente ou de l'avant-dernière année ne dépassent pas un plafond fixé par la loi selon le type de location ; une option pour le régime réel est possible.",
        Source: "CGI art. 50-0, 1 et 4 ; brochure pratique IR 2026, p. 174 ; BOI-BIC-CHAMP-40-20-20260819 § 55");

    /// <summary>Régime réel (parcours de la location meublée et de l'IR, J33).</summary>
    public static EntreeGlossaire RegimeReel { get; } = new(
        Terme: "Régime réel (bénéfice réel)",
        MotSimple: "Calcul avec les charges et l'amortissement",
        Explication: "Le résultat est calculé comme pour une entreprise : loyers, moins les charges, moins l'amortissement du logement et des meubles. Il demande une comptabilité, un compte de résultat et un bilan. Il s'applique au-delà des plafonds du régime simplifié, ou sur option.",
        Source: "BOI-BIC-CHAMP-40-20-20260819 § 56 ; CGI art. 50-0, 4 ; brochure pratique IR 2026, p. 174");

    /// <summary>Déficit de location meublée non professionnelle (parcours de la location meublée et de l'IR, J33).</summary>
    public static EntreeGlossaire DeficitLmnp { get; } = new(
        Terme: "Déficit (location meublée non professionnelle)",
        MotSimple: "Résultat négatif",
        Explication: "Résultat de l'année quand les charges et l'amortissement déduits dépassent les loyers. Il ne se déduit ni du revenu global ni d'autres revenus : il se reporte sur les revenus de location meublée non professionnelle des années suivantes, pendant une durée fixée par la loi.",
        Source: "CGI art. 156, I, 1° ter ; brochure pratique IR 2026, p. 174");

    /// <summary>Loueur en meublé non professionnel (parcours de la location meublée et de l'IR, J33).</summary>
    public static EntreeGlossaire LoueurNonProfessionnel { get; } = new(
        Terme: "Loueur en meublé non professionnel (LMNP)",
        MotSimple: "Loueur dont la location n'est pas professionnelle",
        Explication: "Loueur en meublé qui ne remplit pas l'une des deux conditions du loueur professionnel : recettes du foyer au-delà d'un montant fixé par la loi, et supérieures aux autres revenus d'activité du foyer.",
        Source: "CGI art. 155, IV, 2 ; brochure pratique IR 2026, p. 173");

    /// <summary>Revenus soumis aux cotisations sociales (parcours de la location meublée et de l'IR, J33).</summary>
    public static EntreeGlossaire RevenusSoumisAuxCotisations { get; } = new(
        Terme: "Revenus soumis aux cotisations sociales",
        MotSimple: "Loyers soumis aux cotisations d'un organisme social",
        Explication: "Revenus de location meublée soumis aux cotisations et contributions sociales par les organismes de sécurité sociale. Ils se déclarent dans des cases à part et ne sont pas soumis aux prélèvements sociaux calculés avec l'impôt.",
        Source: "Brochure pratique IR 2026, p. 173 et 174 ; code de la sécurité sociale, art. L. 611-1, 5° et 6° (cité par la brochure)");

    /// <summary>Crédit d'impôt (parcours de l'IR et de la location meublée, J33) : explication élargie le 2026-12-03.</summary>
    public static EntreeGlossaire CreditDImpot { get; } = new(
        Terme: "Crédit d'impôt",
        MotSimple: "Somme retirée de l'impôt et remboursable",
        Explication: "Somme retirée de l'impôt dans les cas prévus par la loi, par exemple pour l'emploi à domicile, la garde des jeunes enfants ou l'impôt déjà prélevé par la banque sur les placements. Pour ces crédits, ce qui dépasse l'impôt est remboursé.",
        Source: "Brochure pratique IR 2026, p. 123 et p. 382 (imputations) ; libellé IREST du simulateur officiel 2026 ; BOI-IR-RICI-150-20-20260812 § 340");

    /// <summary>Plus-value (parcours de l'IR et de la location meublée, J33) ; rapport du verificateur-fiscal du 2026-12-03.</summary>
    public static EntreeGlossaire PlusValue { get; } = new(
        Terme: "Plus-value",
        MotSimple: "Gain réalisé à la vente",
        Explication: "Différence entre le prix de vente d'un bien (prix de cession) et son prix d'achat (prix d'acquisition), calculée selon les règles propres à chaque catégorie de biens. Si cette différence est négative, c'est une moins-value.",
        Source: "CGI art. 150 V, 1er al. (version en vigueur depuis le 2005-12-31) ; CGI art. 150-0 D, 1 (version en vigueur depuis le 2026-02-21)");

    /// <summary>Bulletin officiel des finances publiques-Impôts (parcours de la taxe foncière et de la location meublée, J33) ; rapport du verificateur-fiscal du 2026-12-03.</summary>
    public static EntreeGlossaire Bofip { get; } = new(
        Terme: "Bulletin officiel des finances publiques-Impôts (BOFiP)",
        MotSimple: "Commentaires officiels de l'administration fiscale",
        Explication: "Site où l'administration fiscale publie ses commentaires officiels des dispositions fiscales (doctrine administrative). Ces commentaires engagent l'administration dans les conditions fixées par la loi ; ils ne sont pas la loi elle-même.",
        Source: "bofip.impots.gouv.fr, mentions légales, I à III (consultées le 2026-12-03)");
}
