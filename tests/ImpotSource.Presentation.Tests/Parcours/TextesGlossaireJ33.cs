namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Entrée de glossaire attendue, mot pour mot (rapport du verificateur-fiscal du 2026-12-03, repris par la demande de J33, étape 2).</summary>
internal sealed record EntreeAttendue(string Terme, string MotSimple, string Explication, string Source);

/// <summary>Entrées ajoutées ou corrigées par J33, étape 2 : textes de la demande, mot pour mot, vérifiés le 2026-12-03.</summary>
internal static class TextesGlossaireJ33
{
    /// <summary>Entrées nouvelles du glossaire commun (<c>GlossaireCommun</c>).</summary>
    internal static readonly EntreeAttendue PlusValue = new(
        "Plus-value",
        "Gain réalisé à la vente",
        "Différence entre le prix de vente d'un bien (prix de cession) et son prix d'achat (prix d'acquisition), calculée selon les règles propres à chaque catégorie de biens. Si cette différence est négative, c'est une moins-value.",
        "CGI art. 150 V, 1er al. (version en vigueur depuis le 2005-12-31) ; CGI art. 150-0 D, 1 (version en vigueur depuis le 2026-02-21)");

    internal static readonly EntreeAttendue Bofip = new(
        "Bulletin officiel des finances publiques-Impôts (BOFiP)",
        "Commentaires officiels de l'administration fiscale",
        "Site où l'administration fiscale publie ses commentaires officiels des dispositions fiscales (doctrine administrative). Ces commentaires engagent l'administration dans les conditions fixées par la loi ; ils ne sont pas la loi elle-même.",
        "bofip.impots.gouv.fr, mentions légales, I à III (consultées le 2026-12-03)");

    /// <summary>« Crédit d'impôt » : explication nouvelle, source complétée ; terme et mot simple inchangés.</summary>
    internal static readonly EntreeAttendue CreditDImpot = new(
        "Crédit d'impôt",
        "Somme retirée de l'impôt et remboursable",
        "Somme retirée de l'impôt dans les cas prévus par la loi, par exemple pour l'emploi à domicile, la garde des jeunes enfants ou l'impôt déjà prélevé par la banque sur les placements. Pour ces crédits, ce qui dépasse l'impôt est remboursé.",
        "Brochure pratique IR 2026, p. 123 et p. 382 (imputations) ; libellé IREST du simulateur officiel 2026 ; BOI-IR-RICI-150-20-20260812 § 340");

    /// <summary>Entrées nouvelles du glossaire de l'IR (ordre d'affichage : voir <c>GlossaireIr</c>).</summary>
    internal static readonly EntreeAttendue[] IrNouvelles =
    [
        new("Plan d'épargne en actions (PEA)", "Plan d'épargne en actions",
            "Plan d'épargne composé d'un compte de titres et d'un compte en espèces associés. Les produits et plus-values de ses placements n'entrent pas dans le revenu soumis à l'impôt sur le revenu, sous les réserves prévues par la loi, notamment pour certains titres non cotés.",
            "CGI art. 157, 5° bis (version en vigueur depuis le 2026-02-21) ; BOI-RPPM-RCM-40-50-10-20240730 § 90"),
        new("Valeurs mobilières", "Titres financiers (actions, obligations…)",
            "Titres négociables émis par des collectivités publiques ou privées, comme les actions des sociétés et les obligations. Les gains nets tirés de leur vente sont soumis à l'impôt sur le revenu.",
            "BOI-RPPM-PVBMI-10-10-10-20250410 § 110 et 120 ; CGI art. 150-0 A, I, 1 (version en vigueur depuis le 2026-02-21)"),
        new("Revenus distribués", "Sommes versées par une société à ses associés",
            "Bénéfices d'une société qui ne sont ni mis en réserve ni ajoutés à son capital, et sommes mises à la disposition des associés ou actionnaires sans être prélevées sur les bénéfices.",
            "CGI art. 109, 1, 1° et 2° (version en vigueur depuis le 1979-07-01)"),
        new("Revenu global", "Ensemble des revenus du foyer",
            "Montant total des revenus nets de l'année du foyer, toutes catégories réunies (salaires, pensions, revenus fonciers…). Le déficit d'une catégorie s'en déduit quand la loi le permet ; s'il n'est pas suffisant, l'excédent est reporté sur les années suivantes, pendant une durée fixée par la loi.",
            "CGI art. 156, 1er al. et I, 1re phrase (version en vigueur depuis le 2026-07-01)"),
        new("Recettes brutes (revenus fonciers)", "Loyers perçus, sans les charges",
            "Loyers perçus pour un bien loué vide, sans rien en déduire. Les sommes versées par le locataire pour les charges qui lui incombent n'en font pas partie ; les dépenses du propriétaire mises à la charge du locataire s'y ajoutent.",
            "CGI art. 29, 1er al. (version en vigueur depuis le 2005-01-01)"),
        new("Chèque emploi service universel (CESU)", "Moyen de payer un emploi à domicile",
            "Moyen de paiement des dépenses d'emploi à domicile. L'aide qu'un employeur ou un comité d'entreprise verse par ce moyen (chèques préfinancés) est déduite des dépenses retenues pour le crédit d'impôt.",
            "BOI-IR-RICI-150-20-20260812 § 40 et 50"),
        new("Pajemploi", "Centre national Pajemploi",
            "Centre national qui peut fournir l'attestation annuelle des sommes payées pour un emploi à domicile, comme le centre national du chèque emploi service universel.",
            "BOI-IR-RICI-150-20-20260812 § 360"),
        new("Allocation personnalisée d'autonomie (APA)", "Aide pour financer une aide à domicile",
            "Allocation attribuée pour aider une personne à financer une aide à domicile. Elle est déduite des dépenses retenues pour le crédit d'impôt des services à la personne.",
            "BOI-IR-RICI-150-20-20260812 § 40"),
        new("Prestation de compensation du handicap (PCH)", "Aide liée au handicap",
            "Prestation dont la part « aide humaine » est déduite des dépenses retenues pour le crédit d'impôt des services à la personne, quand ces dépenses rémunèrent un salarié à domicile dont l'emploi est lié à cette prestation.",
            "BOI-IR-RICI-150-20-20260812 § 40 (remarque 2)"),
        new("Avance immédiate du crédit d'impôt", "Crédit d'impôt versé au fil des dépenses",
            "Aide versée au moment des dépenses d'emploi à domicile par le service d'avance immédiate du chèque emploi service universel (CESU). C'est un acompte du crédit d'impôt : elle est retirée du crédit calculé avec l'impôt, et un excédent est régularisé lors du calcul de l'impôt.",
            "BOI-IR-RICI-150-20-20260812 § 340 ; CGI art. 1665 ter, I (cité par le BOFiP)"),
        new("Carte d'invalidité (carte « mobilité inclusion » portant la mention « invalidité »)", "Carte d'invalidité",
            "Carte « mobilité inclusion » portant la mention « invalidité ». Le fait d'en être titulaire, pour un déclarant ou pour un enfant à charge, peut augmenter le nombre de parts du foyer.",
            "CGI art. 195, 1, d bis et 2 (version en vigueur depuis le 2023-01-01)"),
    ];

    /// <summary>Entrées nouvelles du glossaire de la taxe foncière.</summary>
    internal static readonly EntreeAttendue[] TfNouvelles =
    [
        new("Cotisation (taxe foncière)", "Montant de taxe d'une ligne de l'avis",
            "Montant de taxe dû pour une collectivité ou une taxe : sa base nette, arrondie à l'euro, multipliée par son taux. Les frais de gestion perçus par l'État s'y ajoutent.",
            "BOI-IF-TFB-30-20121210 § 1 ; CGI art. 1641 ; BOI-IF-AUT-40-20211220 § 1"),
        new("Propriétés bâties", "Constructions",
            "Constructions situées en France, notamment les installations destinées à abriter des personnes ou des biens, et les sols des bâtiments : la taxe foncière sur les propriétés bâties porte sur elles. Les terrains non construits (propriétés non bâties) relèvent d'une autre taxe foncière, que ImpotSource ne calcule pas.",
            "CGI art. 1380 (version en vigueur depuis le 1979-07-01) ; CGI art. 1381, 1° et 4° ; CGI art. 1393, 1er al."),
        new("Taxe d'habitation sur les résidences secondaires", "Taxe d'habitation des logements secondaires",
            "Taxe due pour les locaux meublés destinés à l'habitation autre que principale, comme une résidence secondaire. Elle est distincte de la taxe foncière et n'est pas prise en compte par ImpotSource.",
            "CGI art. 1407, I, 1er al. (version en vigueur depuis le 2026-02-21)"),
        new("Usufruitier", "Titulaire de l'usufruit d'un bien",
            "Personne qui détient l'usufruit d'un bien, la propriété étant alors partagée (démembrée) avec un nu-propriétaire. Quand un immeuble est grevé d'usufruit, la taxe foncière est établie au nom de l'usufruitier.",
            "CGI art. 1400, I et II (version en vigueur depuis le 2017-03-02) ; BOI-IF-TFB-10-55-40-20230627 § 30 ; BOI-RPPM-PVBMI-10-10-10-20250410 § 190"),
        new("Indivision", "Bien possédé à plusieurs",
            "Situation d'un immeuble qui appartient à plusieurs copropriétaires indivis. La taxe foncière est établie au nom des indivisaires ; une exonération liée à la situation de l'un d'eux ne lui est accordée que dans la limite de sa part de la taxe (quote-part), s'il dispose lui-même d'un logement dans l'immeuble.",
            "BOI-IF-TFB-10-55-40-20230627 § 50 ; BOI-IF-TFB-10-55-10-20230627 § 130"),
        new("Bien commun (bien de communauté)", "Bien du couple ou bien propre d'un époux",
            "Pour les exonérations et le dégrèvement liés à la situation de la personne, le logement doit être un bien de communauté du couple, ou un bien propre de l'époux ou du partenaire de Pacs qui remplit les conditions. Le bien propre de l'autre n'y ouvre pas droit.",
            "BOI-IF-TFB-10-55-10-20230627 § 50 ; BOI-IF-TFB-10-55-40-20230627 § 30"),
        new("Maintien d'une exonération", "Exonération conservée après sa perte",
            "Après la perte d'une exonération liée à certaines allocations ou à l'âge, l'exonération est conservée les premières années, puis la base de la taxe est réduite de façon dégressive, avant le retour à l'imposition normale. Les durées et les fractions sont fixées par la loi ; cette réduction ne porte pas sur la taxe d'enlèvement des ordures ménagères.",
            "CGI art. 1390, II et 1391, II ; BOI-IF-TFB-10-55-30-20230627 § 1, 20 et 40"),
    ];

    /// <summary>Entrées nouvelles du glossaire de la location meublée.</summary>
    internal static readonly EntreeAttendue[] LmnpNouvelles =
    [
        new("Assiette (des prélèvements sociaux)", "Montant sur lequel les contributions sont calculées",
            "Montant auquel s'appliquent les taux d'une contribution. Pour les prélèvements sociaux sur les revenus du patrimoine, c'est en principe le montant net retenu pour l'impôt sur le revenu.",
            "Code de la sécurité sociale, art. L136-6, I, 1er al. (version en vigueur depuis le 2025-02-16)"),
        new("Compte de résultat", "Tableau des loyers et des charges de l'année",
            "Document comptable du régime réel qui réunit les produits et les charges de l'année ; leur différence donne le bénéfice ou le déficit. Dans ImpotSource, la ligne où une charge est rangée ne change pas le calcul.",
            "BOI-BIC-CHAMP-40-20-20260819 § 56"),
        new("Charges financières", "Frais d'emprunt",
            "Charges liées aux sommes empruntées, principalement les intérêts. Elles se déduisent des loyers comme les autres charges du logement.",
            "BOI-BIC-CHG-50-20160106 § 1 ; BOI-BIC-AMT-20-40-10-20-20170301 § 60"),
        new("Valeur nette comptable", "Valeur après amortissements",
            "Valeur d'un élément au bilan après déduction des amortissements déjà pratiqués : sa valeur brute moins ces amortissements. ImpotSource demande la valeur brute, jamais la valeur nette.",
            "BOI-BIC-CHG-20-20-20-20120912 § 150"),
    ];

    /// <summary>Entrée « Composant » corrigée : terme et mot simple inchangés.</summary>
    internal static readonly EntreeAttendue Composant = new(
        "Composant",
        "Partie du logement amortie à part",
        "Élément principal d'un bien dont la durée réelle d'utilisation diffère de celle du bien et qui doit être remplacé pendant cette durée : il est inscrit séparément au bilan et a son propre plan d'amortissement ; le reste du bien (la structure) est amorti à part.",
        "CGI ann. II art. 15 bis, I et II (version en vigueur depuis le 2005-11-25) ; BOI-BIC-AMT-10-30-20-20130923 § 70");
}
