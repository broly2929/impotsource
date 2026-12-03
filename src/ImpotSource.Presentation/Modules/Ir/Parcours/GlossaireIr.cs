using System;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Ir.Parcours;

/// <summary>
/// Glossaire du parcours IR (D50, J29 et J30) : textes définitifs relus par le verificateur-fiscal ; chaque entrée porte sa source admise (CGI, code de la sécurité sociale, ordonnance, simulateur officiel).
/// Le terme de la déduction forfaitaire est construit avec le taux injecté (jamais écrit en dur).
/// </summary>
internal static class GlossaireIr
{
    /// <summary>Date de vérification de toutes les entrées (verificateur-fiscal), constante unique.</summary>
    internal const string DateVerification = "2026-12-03";

    internal static Glossaire Construire(string taux) => new(
        [
            GlossaireCommun.Pacs,
            new(
                Terme: "Séparé(e)",
                MotSimple: "Époux qui ne vivent plus ensemble",
                Explication: "Époux imposés séparément : séparés de biens ne vivant pas sous le même toit ; en instance de divorce ou de séparation de corps, autorisés à résider séparément ; ou après l'abandon du domicile par l'un d'eux, chacun ayant ses propres revenus.",
                Source: "CGI art. 6, 4 a, b, c"),
            new(
                Terme: "Situation de famille",
                MotSimple: "Votre situation pour l'impôt",
                Explication: "Celle du 1er janvier de l'année des revenus. L'année d'un mariage, d'un Pacs, d'un divorce ou d'une séparation, on retient celle du 31 décembre.",
                Source: "CGI art. 196 bis, 1er al."),
            new(
                Terme: "Enfant à charge",
                MotSimple: "Enfant dont vous assumez la charge",
                Explication: "Enfant mineur ou handicapé, ou enfant recueilli chez vous, dont vous assumez la charge seul(e), principalement ou à égalité avec l'autre parent. Il ne doit pas avoir de revenus déclarés à part : ses revenus sont déclarés avec ceux du foyer. On retient les enfants présents au 1er janvier et ceux arrivés dans l'année.",
                Source: "CGI art. 196 (1er al., 1°, 2°) ; art. 196 bis (2e al.)"),
            new(
                Terme: "Résidence alternée",
                MotSimple: "Garde alternée",
                Explication: "L'enfant mineur vit alternativement chez chacun de ses parents. Sauf accord, convention ou décision du juge contraire, sa charge est réputée partagée à égalité entre eux ; un parent peut prouver qu'il en assume la charge principale.",
                Source: "CGI art. 194, I (alinéa « En cas de résidence alternée… »)"),
            new(
                Terme: "Parent isolé (case T)",
                MotSimple: "Parent qui vit seul avec ses enfants",
                Explication: "Personne célibataire, divorcée ou séparée qui vit seule et assume la charge d'au moins un enfant, y compris en résidence alternée : son nombre de parts de quotient familial est augmenté d'une demi-part, ou d'un quart de part si elle n'a à charge qu'un seul enfant, en résidence alternée. Vivre en couple, même sans mariage ni Pacs, ce n'est pas vivre seul ; vivre avec un ascendant, un descendant ou un collatéral ne l'empêche pas. Ne concerne pas les veufs.",
                Source: "CGI art. 194, II ; brochure pratique IR 2026, p. 79 (note 4) et p. 369 (note 7) ; libellé de la case T du simulateur officiel 2026"),
            new(
                Terme: "Carte d'invalidité (carte « mobilité inclusion » portant la mention « invalidité »)",
                MotSimple: "Carte d'invalidité",
                Explication: "Carte « mobilité inclusion » portant la mention « invalidité ». Le fait d'en être titulaire, pour un déclarant ou pour un enfant à charge, peut augmenter le nombre de parts du foyer.",
                Source: "CGI art. 195, 1, d bis et 2 (version en vigueur depuis le 2023-01-01)"),
            new(
                Terme: "Traitements et salaires",
                MotSimple: "Salaires",
                Explication: "Sommes reçues en rémunération d'un emploi salarié : salaires, primes, indemnités, avantages en nature, indemnités journalières. Elles entrent dans le revenu soumis à l'impôt.",
                Source: "CGI art. 79 ; libellé de la case 1AJ du simulateur officiel 2026"),
            new(
                Terme: "Salaire net imposable",
                MotSimple: "Montant imposable du salaire",
                Explication: "Salaire brut diminué des cotisations sociales et des autres sommes déductibles prévues par la loi. C'est ce montant qui se déclare.",
                Source: "CGI art. 83, 1er alinéa, 1° et 2°"),
            new(
                Terme: "Frais réels",
                MotSimple: "Dépenses professionnelles réelles",
                Explication: "Option : à la place de la déduction forfaitaire, on déduit ses dépenses réelles liées à l'emploi, non couvertes par des allocations de l'employeur, dont on peut justifier le montant.",
                Source: "CGI art. 83, 3°"),
            new(
                Terme: "Déduction forfaitaire de " + taux,
                MotSimple: "Déduction automatique pour frais",
                Explication: "Sans option pour les frais réels, les frais professionnels sont déduits forfaitairement : " + taux + " du montant déclaré, dans certaines limites fixées chaque année.",
                Source: "CGI art. 83, 3°"),
            new(
                Terme: "Pensions et retraites",
                MotSimple: "Retraites, pensions et rentes",
                Explication: "Sommes reçues au titre d'une retraite, d'une pension ou d'une rente. Elles entrent dans le revenu soumis à l'impôt. Les pensions d'invalidité, les pensions alimentaires et les versements en capital se déclarent dans d'autres cases.",
                Source: "CGI art. 79 ; libellés des cases 1AS, 1AZ, 1AO, 1AT, 1AI du simulateur officiel 2026"),
            new(
                Terme: "Prélèvement à la source",
                MotSimple: "Impôt payé au fil de l'année",
                Explication: "L'impôt sur le revenu est payé l'année même où les revenus sont perçus, par une retenue ou par des acomptes. Ces sommes sont déduites de l'impôt dû ; l'excédent est remboursé.",
                Source: "CGI art. 204 A, 1, 2 et 3"),
            new(
                Terme: "Retenue à la source",
                MotSimple: "Impôt retenu sur la paie ou la pension",
                Explication: "Forme du prélèvement à la source opérée par l'organisme qui verse le revenu (employeur, caisse de retraite) au moment du paiement.",
                Source: "CGI art. 204 A, 2, 1°"),
            new(
                Terme: "Acompte (de prélèvement à la source)",
                MotSimple: "Paiement prélevé sur votre compte",
                Explication: "Forme du prélèvement à la source pour les revenus sans retenue, par exemple les loyers ou les pensions alimentaires reçues. L'administration le prélève sur votre compte bancaire, en principe chaque mois.",
                Source: "CGI art. 204 A, 2, 2° ; art. 204 C ; art. 1663 C, 1"),
            GlossaireCommun.PrelevementsSociaux,
            new(
                Terme: "Abattement",
                MotSimple: "Somme retirée du revenu",
                Explication: "Somme retirée d'un revenu avant le calcul de l'impôt. Une personne qui a dépassé un âge fixé par la loi à la fin de l'année des revenus, ou qui est invalide, peut ainsi déduire une somme de son revenu global net, si ce revenu ne dépasse pas un plafond.",
                Source: "CGI art. 157 bis, 1er al. (déduction pour âge ou invalidité) et 5e al. (« abattements »)"),
            new(
                Terme: "Quotient familial",
                MotSimple: "Revenu par part",
                Explication: "Revenu net imposable divisé par le nombre de parts du foyer. Le barème progressif s'applique à ce quotient, puis le résultat est multiplié par le nombre de parts. La baisse d'impôt due aux parts qui s'ajoutent à la première, ou aux deux premières pour un couple, est limitée par la loi.",
                Source: "Brochure pratique IR 2026, p. 380 et p. 370-371"),
            GlossaireCommun.NombreDeParts,
            new(
                Terme: "Revenu net imposable",
                MotSimple: "Revenu soumis au barème",
                Explication: "Total des revenus du foyer après les déductions propres à chaque catégorie (par exemple la déduction forfaitaire sur les salaires), diminué des charges déductibles (comme les versements d'épargne retraite) et de certains abattements. C'est sur ce revenu que s'applique le barème.",
                Source: "Brochure pratique IR 2026, p. 380 (fiche de calculs, rubrique 3) ; libellé RNICOL du simulateur officiel 2026"),
            new(
                Terme: "Revenu global",
                MotSimple: "Ensemble des revenus du foyer",
                Explication: "Montant total des revenus nets de l'année du foyer, toutes catégories réunies (salaires, pensions, revenus fonciers…). Le déficit d'une catégorie s'en déduit quand la loi le permet ; s'il n'est pas suffisant, l'excédent est reporté sur les années suivantes, pendant une durée fixée par la loi.",
                Source: "CGI art. 156, 1er al. et I, 1re phrase (version en vigueur depuis le 2026-07-01)"),
            new(
                Terme: "Barème progressif",
                MotSimple: "Barème par tranches",
                Explication: "Taux d'imposition par tranches du revenu par part : chaque tranche est imposée à son propre taux, de plus en plus élevé.",
                Source: "Brochure pratique IR 2026, p. 371 (tableau 5)"),
            new(
                Terme: "Droits simples",
                MotSimple: "Impôt selon le barème",
                Explication: "Impôt obtenu en appliquant le barème progressif au quotient familial et en le multipliant par le nombre de parts, après la limite applicable aux parts supplémentaires. La décote, les réductions et les crédits d'impôt viennent ensuite le diminuer.",
                Source: "Brochure pratique IR 2026, p. 381 (« montant des droits simples I1 après plafonnement ») ; libellé IDRS2 du simulateur officiel 2026"),
            new(
                Terme: "Décote",
                MotSimple: "Réduction pour les impôts faibles",
                Explication: "Réduction de l'impôt accordée aux foyers dont l'impôt calculé selon le barème est faible. Elle est d'autant plus forte que l'impôt est bas, disparaît au-delà d'un seuil fixé par la loi et ne peut pas rendre l'impôt négatif.",
                Source: "Brochure pratique IR 2026, p. 371 et p. 381"),
            new(
                Terme: "Réduction d'impôt",
                MotSimple: "Somme retirée de l'impôt",
                Explication: "Somme retirée de l'impôt pour certaines dépenses prévues par la loi, par exemple les dons ou les enfants scolarisés. Elle ne peut pas rendre l'impôt négatif : ce qui dépasse l'impôt n'est pas remboursé.",
                Source: "Brochure pratique IR 2026, p. 237 et p. 382 (« total des lignes a à h limité au montant C »)"),
            GlossaireCommun.CreditDImpot,
            GlossaireCommun.ImpotSurLeRevenuNet,
            GlossaireCommun.SeuilMiseEnRecouvrement,
            new(
                Terme: "Restitution",
                MotSimple: "Remboursement",
                Explication: "Somme remboursée lorsque ce qui a déjà été payé (retenue à la source, acomptes) et les crédits d'impôt dépassent l'impôt sur le revenu et les prélèvements sociaux dus pour l'année.",
                Source: "CGI art. 204 A, 3 ; libellé IREST « Montant qui vous sera remboursé au titre de l'année 2025 » du simulateur officiel 2026"),
            new(
                Terme: "Dividendes",
                MotSimple: "Revenus des actions",
                Explication: "Sommes versées par une société à ses actionnaires ou associés. Hors plan d'épargne en actions, elles se déclarent pour leur montant brut, avant les prélèvements faits par la banque.",
                Source: "CGI art. 108 et 158, 3 ; Brochure pratique IR 2026, p. 125"),
            new(
                Terme: "Produits de placement à revenu fixe",
                MotSimple: "Intérêts",
                Explication: "Intérêts des livrets bancaires imposables, comptes à terme, obligations, prêts entre particuliers et de certains plans d'épargne-logement. Les intérêts du livret A, du livret d'épargne populaire, du livret de développement durable et solidaire et du livret jeune ne se déclarent pas.",
                Source: "Brochure pratique IR 2026, p. 127"),
            new(
                Terme: "Option pour le barème progressif",
                MotSimple: "Imposer les placements comme les salaires",
                Explication: "Option globale : tous les intérêts, dividendes et plus-values de valeurs mobilières de l'année sont imposés selon le barème progressif, au lieu du taux fixe. Exercée l'année précédente, elle est déjà cochée sur la déclaration préremplie ; elle peut être décochée.",
                Source: "Brochure pratique IR 2026, p. 124 ; libellé de la case 2OP du simulateur officiel 2026"),
            new(
                Terme: "Prélèvement forfaitaire unique",
                MotSimple: "Imposition à taux fixe des placements",
                Explication: "Imposition à un taux fixe des intérêts, des dividendes et des plus-values de valeurs mobilières, appliquée sauf option pour le barème progressif. Elle s'ajoute à l'impôt calculé selon le barème ; les prélèvements sociaux sont dus en plus.",
                Source: "Brochure pratique IR 2026, p. 124 et p. 126"),
            new(
                Terme: "Valeurs mobilières",
                MotSimple: "Titres financiers (actions, obligations…)",
                Explication: "Titres négociables émis par des collectivités publiques ou privées, comme les actions des sociétés et les obligations. Les gains nets tirés de leur vente sont soumis à l'impôt sur le revenu.",
                Source: "BOI-RPPM-PVBMI-10-10-10-20250410 § 110 et 120 ; CGI art. 150-0 A, I, 1 (version en vigueur depuis le 2026-02-21)"),
            GlossaireCommun.PlusValue,
            new(
                Terme: "Plan d'épargne en actions (PEA)",
                MotSimple: "Plan d'épargne en actions",
                Explication: "Plan d'épargne composé d'un compte de titres et d'un compte en espèces associés. Les produits et plus-values de ses placements n'entrent pas dans le revenu soumis à l'impôt sur le revenu, sous les réserves prévues par la loi, notamment pour certains titres non cotés.",
                Source: "CGI art. 157, 5° bis (version en vigueur depuis le 2026-02-21) ; BOI-RPPM-RCM-40-50-10-20240730 § 90"),
            new(
                Terme: "Revenus distribués",
                MotSimple: "Sommes versées par une société à ses associés",
                Explication: "Bénéfices d'une société qui ne sont ni mis en réserve ni ajoutés à son capital, et sommes mises à la disposition des associés ou actionnaires sans être prélevées sur les bénéfices.",
                Source: "CGI art. 109, 1, 1° et 2° (version en vigueur depuis le 1979-07-01)"),
            new(
                Terme: "Revenus fonciers",
                MotSimple: "Loyers d'une location vide",
                Explication: "Loyers des logements, locaux ou terrains loués vides, non meublés. Un logement que l'on occupe ou que l'on prête gratuitement n'en produit pas ; les locations meublées suivent d'autres règles.",
                Source: "CGI art. 14 ; Brochure pratique IR 2026, p. 157"),
            new(
                Terme: "Micro-foncier",
                MotSimple: "Régime simplifié des loyers",
                Explication: "Régime applicable de plein droit quand les loyers bruts du foyer ne dépassent pas un plafond fixé par la loi : on déclare les loyers, et un abattement forfaitaire pour frais est appliqué automatiquement. Il ne s'applique pas à certains logements ; une option pour le régime réel est possible.",
                Source: "CGI art. 32 ; Brochure pratique IR 2026, p. 158"),
            new(
                Terme: "Régime réel des revenus fonciers",
                MotSimple: "Calcul avec les charges réelles",
                Explication: "Les revenus fonciers sont calculés sur une déclaration annexe : loyers moins charges réellement payées, comme les intérêts d'emprunt ou les travaux. Il s'applique au-delà du plafond du micro-foncier, pour certains logements, ou sur option irrévocable pendant une durée fixée par la loi ; les résultats sont reportés sur la déclaration de revenus.",
                Source: "Brochure pratique IR 2026, p. 157-158 (déclaration annexe n° 2044)"),
            new(
                Terme: "Recettes brutes (revenus fonciers)",
                MotSimple: "Loyers perçus, sans les charges",
                Explication: "Loyers perçus pour un bien loué vide, sans rien en déduire. Les sommes versées par le locataire pour les charges qui lui incombent n'en font pas partie ; les dépenses du propriétaire mises à la charge du locataire s'y ajoutent.",
                Source: "CGI art. 29, 1er al. (version en vigueur depuis le 2005-01-01)"),
            new(
                Terme: "Déficit foncier",
                MotSimple: "Charges supérieures aux loyers",
                Explication: "Différence entre les charges et les loyers quand les charges sont plus élevées. Une partie limitée, hors intérêts d'emprunt, se déduit du revenu global ; le reste se déduit des revenus fonciers des années suivantes, pendant une durée limitée, les plus anciens d'abord.",
                Source: "CGI art. 156, I, 3° ; Brochure pratique IR 2026, p. 363"),
            GlossaireCommun.HabitationPrincipale,
            GlossaireCommun.LocationMeublee,
            GlossaireCommun.MicroBic,
            GlossaireCommun.RegimeReel,
            GlossaireCommun.DeficitLmnp,
            GlossaireCommun.LoueurNonProfessionnel,
            GlossaireCommun.RevenusSoumisAuxCotisations,
            new(
                Terme: "Plan d'épargne retraite (PER)",
                MotSimple: "Épargne pour la retraite",
                Explication: "Plan individuel, d'entreprise collectif ou obligatoire sur lequel on verse de l'argent pour sa retraite. Les versements volontaires se déduisent du revenu global, dans la limite du plafond de déduction, sauf si l'option pour ne pas les déduire a été exercée lors du versement.",
                Source: "CGI art. 163 quatervicies ; Brochure pratique IR 2026, p. 231"),
            new(
                Terme: "Plafond de déduction de l'épargne retraite",
                MotSimple: "Limite des versements déductibles",
                Explication: "Limite annuelle des versements d'épargne retraite déductibles, calculée pour chaque membre du foyer à partir de ses revenus d'activité de l'année précédente, avec un minimum ; la part non utilisée des années précédentes s'y ajoute pendant une durée limitée. Il est imprimé sur la déclaration préremplie.",
                Source: "Brochure pratique IR 2026, p. 232 et p. 67 ; libellé de la case 6PS du simulateur officiel 2026"),
            new(
                Terme: "Mutualisation des plafonds d'épargne retraite",
                MotSimple: "Mise en commun des plafonds du couple",
                Explication: "À la demande d'un couple marié ou pacsé imposé en commun, les plafonds de déduction de chacun et les versements de chacun sont additionnés : le foyer a un seul plafond et un seul montant de versements déductibles. Les plafonds des deux membres du couple sont alors demandés, même si un seul a fait des versements.",
                Source: "Brochure pratique IR 2026, p. 233 ; formulaire n° 2042, case 6QR ; simulateur officiel 2026 (refus des cas V147F, V147J et V147N, consulté le 2026-12-03)"),
            new(
                Terme: "Dons aux œuvres",
                MotSimple: "Dons à des associations",
                Explication: "Sommes données sans contrepartie à des associations ou organismes d'intérêt général. Elles donnent droit à une réduction d'impôt, à un taux plus élevé pour les organismes d'aide aux personnes en difficulté, dans des limites fixées par la loi. Les reçus ne sont pas joints à la déclaration ; ils peuvent être demandés par l'administration.",
                Source: "CGI art. 200 ; Brochure pratique IR 2026, p. 241"),
            new(
                Terme: "Services à la personne",
                MotSimple: "Services rendus chez vous",
                Explication: "Services rendus à votre domicile (ménage, jardinage, garde d'enfant, aide aux personnes âgées…), par un salarié que vous employez, une association ou une entreprise. Ils donnent droit à un crédit d'impôt sur les dépenses, diminuées des aides reçues, dans des limites fixées par la loi.",
                Source: "CGI art. 199 sexdecies ; Brochure pratique IR 2026, p. 238 et p. 382"),
            new(
                Terme: "Chèque emploi service universel (CESU)",
                MotSimple: "Moyen de payer un emploi à domicile",
                Explication: "Moyen de paiement des dépenses d'emploi à domicile. L'aide qu'un employeur ou un comité d'entreprise verse par ce moyen (chèques préfinancés) est déduite des dépenses retenues pour le crédit d'impôt.",
                Source: "BOI-IR-RICI-150-20-20260812 § 40 et 50"),
            new(
                Terme: "Pajemploi",
                MotSimple: "Centre national Pajemploi",
                Explication: "Centre national qui peut fournir l'attestation annuelle des sommes payées pour un emploi à domicile, comme le centre national du chèque emploi service universel.",
                Source: "BOI-IR-RICI-150-20-20260812 § 360"),
            new(
                Terme: "Allocation personnalisée d'autonomie (APA)",
                MotSimple: "Aide pour financer une aide à domicile",
                Explication: "Allocation attribuée pour aider une personne à financer une aide à domicile. Elle est déduite des dépenses retenues pour le crédit d'impôt des services à la personne.",
                Source: "BOI-IR-RICI-150-20-20260812 § 40"),
            new(
                Terme: "Prestation de compensation du handicap (PCH)",
                MotSimple: "Aide liée au handicap",
                Explication: "Prestation dont la part « aide humaine » est déduite des dépenses retenues pour le crédit d'impôt des services à la personne, quand ces dépenses rémunèrent un salarié à domicile dont l'emploi est lié à cette prestation.",
                Source: "BOI-IR-RICI-150-20-20260812 § 40 (remarque 2)"),
            new(
                Terme: "Avance immédiate du crédit d'impôt",
                MotSimple: "Crédit d'impôt versé au fil des dépenses",
                Explication: "Aide versée au moment des dépenses d'emploi à domicile par le service d'avance immédiate du chèque emploi service universel (CESU). C'est un acompte du crédit d'impôt : elle est retirée du crédit calculé avec l'impôt, et un excédent est régularisé lors du calcul de l'impôt.",
                Source: "BOI-IR-RICI-150-20-20260812 § 340 ; CGI art. 1665 ter, I (cité par le BOFiP)"),
            new(
                Terme: "Frais de garde des jeunes enfants",
                MotSimple: "Garde d'un jeune enfant hors de chez vous",
                Explication: "Sommes versées à une assistante maternelle agréée ou à un établissement (crèche, halte-garderie, garderie scolaire, centre de loisirs sans hébergement) pour garder hors du domicile un enfant à charge qui n'avait pas atteint, au 1er janvier de l'année des revenus, l'âge fixé par la loi. Elles se déclarent après déduction des aides reçues et sans les frais de nourriture. Elles donnent droit à un crédit d'impôt, dans une limite par enfant.",
                Source: "CGI art. 200 quater B ; Brochure pratique IR 2026, p. 247"),
            new(
                Terme: "Réduction d'impôt pour enfants scolarisés",
                MotSimple: "Enfants au collège, au lycée ou étudiants",
                Explication: "Réduction d'impôt d'un montant fixe par enfant à charge qui suit des études secondaires ou supérieures pendant l'année scolaire en cours au 31 décembre de l'année des revenus. Le montant dépend du niveau d'études ; il est réduit de moitié pour un enfant en résidence alternée.",
                Source: "CGI art. 199 quater F ; Brochure pratique IR 2026, p. 246-247"),
            new(
                Terme: "Contribution exceptionnelle sur les hauts revenus (CEHR)",
                MotSimple: "Contribution sur les hauts revenus",
                Explication: "Contribution due en plus de l'impôt sur le revenu par les foyers dont le revenu fiscal de référence dépasse un seuil fixé par la loi.",
                Source: "CGI art. 223 sexies ; brochure pratique IR 2026, p. 326"),
            new(
                Terme: "Contribution différentielle sur les hauts revenus (CDHR)",
                MotSimple: "Contribution minimale sur les hauts revenus",
                Explication: "Contribution due par les foyers dont le revenu dépasse un seuil fixé par la loi, lorsque leur impôt sur le revenu, augmenté de la contribution exceptionnelle sur les hauts revenus, reste inférieur à un taux minimal de ce revenu ; elle comble la différence, avec une atténuation juste au-dessus du seuil.",
                Source: "CGI art. 224 ; loi de finances pour 2025, art. 10 ; brochure pratique IR 2026, p. 326-327"),
            // J30, passe B : terme de la phrase 12 du résultat en phrases ; rédigé à partir du libellé IINET et du rapport du verificateur-fiscal (§ D).
            new(
                Terme: "Montant restant à payer",
                MotSimple: "Somme qu'il reste à payer",
                Explication: "Somme qu'il reste à payer pour l'année, impôt sur le revenu et prélèvements sociaux réunis, après déduction de la retenue à la source et des acomptes déjà payés. Si ce qui a déjà été payé dépasse ce qui est dû, la différence est remboursée (restitution).",
                Source: "Libellés IINET « Montant restant à payer au titre de l'année 2025 » et IREST « Montant qui vous sera remboursé au titre de l'année 2025 » du simulateur officiel 2026 ; composition constatée sur les golden du simulateur (D22)"),
            // J31, étape 0 (V148) : entrées des questions R4d et R4e ; textes du verificateur-fiscal (rapport du 2026-12-03, § B).
            new(
                Terme: "Revenus déjà soumis aux prélèvements sociaux",
                MotSimple: "Revenus sur lesquels les contributions sociales ont déjà été prélevées",
                Explication: "Revenus de placement sur lesquels la banque ou l'organisme qui les verse a déjà prélevé les prélèvements sociaux, au versement ou à l'inscription en compte. Leur montant, prérempli sur la déclaration, est exclu du calcul des prélèvements sociaux dus avec l'impôt.",
                Source: "Brochure pratique IR 2026, p. 132 ; formulaire n° 2042, cases 2CG, 2BH et 2DF"),
            new(
                Terme: "Contribution sociale généralisée déductible (CSG déductible)",
                MotSimple: "Part de la contribution sociale déduite du revenu",
                Explication: "Partie de la contribution sociale généralisée payée sur certains revenus du patrimoine et de placement, déduite du revenu soumis au barème. Pour les intérêts et dividendes déjà soumis aux prélèvements sociaux, elle n'est accordée qu'avec l'option pour le barème progressif et elle est alors calculée automatiquement ; rien n'est déduit pour des revenus imposés à taux fixe.",
                Source: "Brochure pratique IR 2026, p. 225 et p. 132 ; CGI art. 154 quinquies, II (cité par la brochure, p. 225)"),
            new(
                Terme: "Prélèvement forfaitaire non libératoire",
                MotSimple: "Impôt déjà prélevé par la banque sur les placements",
                Explication: "Impôt prélevé à un taux fixe par la banque ou l'organisme payeur au versement des intérêts, des dividendes et de certains produits d'assurance-vie, sauf dispense demandée. C'est une avance sur l'impôt sur le revenu de la même année : il est déduit de l'impôt dû et l'excédent est remboursé (crédit d'impôt). Il ne se confond pas avec l'imposition à taux fixe des placements calculée sur la déclaration (prélèvement forfaitaire unique).",
                Source: "Brochure pratique IR 2026, p. 121, p. 123, p. 125 et p. 134 ; CGI art. 117 quater et 125 A (cités par la brochure, p. 121 et p. 134)"),
            GlossaireCommun.RevenuFiscalDeReference,
        ],
        DateVerification);
}
