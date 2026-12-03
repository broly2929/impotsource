using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Glossaire du parcours IR (D50, J29) : les entrées relues par le verificateur-fiscal le 2026-12-03 (seize de J29, vingt-huit de J30), mot pour mot, chacune avec sa source ; le terme de la déduction forfaitaire est construit avec le taux injecté.</summary>
public class ParcoursIrGlossaireTests
{
    // Terme, mot simple, explication, source (« {taux} » = taux de la déduction forfaitaire mis en forme par Formats).
    private static TheoryData<string, string, string, string> EntreesJ29J31 => new()
    {
        { "Pacte civil de solidarité (Pacs)", "Pacs", "Contrat de vie commune prévu par le code civil. Pour l'impôt, les partenaires de Pacs sont imposés ensemble, comme des époux, dès l'année de la signature, sauf option cette année-là pour des impositions distinctes.", "CGI art. 6, 1 (2e al.) et 6, 5" },
        { "Séparé(e)", "Époux qui ne vivent plus ensemble", "Époux imposés séparément : séparés de biens ne vivant pas sous le même toit ; en instance de divorce ou de séparation de corps, autorisés à résider séparément ; ou après l'abandon du domicile par l'un d'eux, chacun ayant ses propres revenus.", "CGI art. 6, 4 a, b, c" },
        { "Situation de famille", "Votre situation pour l'impôt", "Celle du 1er janvier de l'année des revenus. L'année d'un mariage, d'un Pacs, d'un divorce ou d'une séparation, on retient celle du 31 décembre.", "CGI art. 196 bis, 1er al." },
        { "Enfant à charge", "Enfant dont vous assumez la charge", "Enfant mineur ou handicapé, ou enfant recueilli chez vous, dont vous assumez la charge seul(e), principalement ou à égalité avec l'autre parent. Il ne doit pas avoir de revenus déclarés à part : ses revenus sont déclarés avec ceux du foyer. On retient les enfants présents au 1er janvier et ceux arrivés dans l'année.", "CGI art. 196 (1er al., 1°, 2°) ; art. 196 bis (2e al.)" },
        { "Résidence alternée", "Garde alternée", "L'enfant mineur vit alternativement chez chacun de ses parents. Sauf accord, convention ou décision du juge contraire, sa charge est réputée partagée à égalité entre eux ; un parent peut prouver qu'il en assume la charge principale.", "CGI art. 194, I (alinéa « En cas de résidence alternée… »)" },
        { "Parent isolé (case T)", "Parent qui vit seul avec ses enfants", "Personne célibataire, divorcée ou séparée qui vit seule et assume la charge d'au moins un enfant, y compris en résidence alternée : son nombre de parts de quotient familial est augmenté d'une demi-part, ou d'un quart de part si elle n'a à charge qu'un seul enfant, en résidence alternée. Vivre en couple, même sans mariage ni Pacs, ce n'est pas vivre seul ; vivre avec un ascendant, un descendant ou un collatéral ne l'empêche pas. Ne concerne pas les veufs.", "CGI art. 194, II ; brochure pratique IR 2026, p. 79 (note 4) et p. 369 (note 7) ; libellé de la case T du simulateur officiel 2026" },
        { "Traitements et salaires", "Salaires", "Sommes reçues en rémunération d'un emploi salarié : salaires, primes, indemnités, avantages en nature, indemnités journalières. Elles entrent dans le revenu soumis à l'impôt.", "CGI art. 79 ; libellé de la case 1AJ du simulateur officiel 2026" },
        { "Salaire net imposable", "Montant imposable du salaire", "Salaire brut diminué des cotisations sociales et des autres sommes déductibles prévues par la loi. C'est ce montant qui se déclare.", "CGI art. 83, 1er alinéa, 1° et 2°" },
        { "Frais réels", "Dépenses professionnelles réelles", "Option : à la place de la déduction forfaitaire, on déduit ses dépenses réelles liées à l'emploi, non couvertes par des allocations de l'employeur, dont on peut justifier le montant.", "CGI art. 83, 3°" },
        { "Déduction forfaitaire de {taux}", "Déduction automatique pour frais", "Sans option pour les frais réels, les frais professionnels sont déduits forfaitairement : {taux} du montant déclaré, dans certaines limites fixées chaque année.", "CGI art. 83, 3°" },
        { "Pensions et retraites", "Retraites, pensions et rentes", "Sommes reçues au titre d'une retraite, d'une pension ou d'une rente. Elles entrent dans le revenu soumis à l'impôt. Les pensions d'invalidité, les pensions alimentaires et les versements en capital se déclarent dans d'autres cases.", "CGI art. 79 ; libellés des cases 1AS, 1AZ, 1AO, 1AT, 1AI du simulateur officiel 2026" },
        { "Prélèvement à la source", "Impôt payé au fil de l'année", "L'impôt sur le revenu est payé l'année même où les revenus sont perçus, par une retenue ou par des acomptes. Ces sommes sont déduites de l'impôt dû ; l'excédent est remboursé.", "CGI art. 204 A, 1, 2 et 3" },
        { "Retenue à la source", "Impôt retenu sur la paie ou la pension", "Forme du prélèvement à la source opérée par l'organisme qui verse le revenu (employeur, caisse de retraite) au moment du paiement.", "CGI art. 204 A, 2, 1°" },
        { "Acompte (de prélèvement à la source)", "Paiement prélevé sur votre compte", "Forme du prélèvement à la source pour les revenus sans retenue, par exemple les loyers ou les pensions alimentaires reçues. L'administration le prélève sur votre compte bancaire, en principe chaque mois.", "CGI art. 204 A, 2, 2° ; art. 204 C ; art. 1663 C, 1" },
        // Amendé le 2026-12-03 (J32, rapport du verificateur-fiscal, § D) : une seule définition pour les parcours de l'IR et de la location meublée (entrée commune) ; revenus de location meublée non professionnelle ajoutés.
        { "Prélèvements sociaux", "Contributions sociales sur le patrimoine", "Contributions dues en plus de l'impôt sur le revenu sur les revenus du patrimoine : revenus fonciers, rentes viagères achetées, revenus de capitaux et revenus de location meublée non professionnelle, sauf ceux soumis aux cotisations sociales. Elles regroupent la contribution sociale généralisée, la contribution au remboursement de la dette sociale et le prélèvement de solidarité.", "Code de la sécurité sociale, art. L136-6, I, a, b, c et f ; ordonnance n° 96-50, art. 15 ; CGI art. 235 ter ; brochure pratique IR 2026, p. 174" },
        { "Abattement", "Somme retirée du revenu", "Somme retirée d'un revenu avant le calcul de l'impôt. Une personne qui a dépassé un âge fixé par la loi à la fin de l'année des revenus, ou qui est invalide, peut ainsi déduire une somme de son revenu global net, si ce revenu ne dépasse pas un plafond.", "CGI art. 157 bis, 1er al. (déduction pour âge ou invalidité) et 5e al. (« abattements »)" },
        { "Quotient familial", "Revenu par part", "Revenu net imposable divisé par le nombre de parts du foyer. Le barème progressif s'applique à ce quotient, puis le résultat est multiplié par le nombre de parts. La baisse d'impôt due aux parts qui s'ajoutent à la première, ou aux deux premières pour un couple, est limitée par la loi.", "Brochure pratique IR 2026, p. 380 et p. 370-371" },
        { "Nombre de parts", "Parts du foyer", "Nombre fixé par la loi selon la situation de famille et les personnes à charge ; il sert à calculer le quotient familial. Ce n'est pas le nombre de personnes du foyer.", "CGI art. 194, I ; brochure pratique IR 2026, p. 369" },
        { "Revenu net imposable", "Revenu soumis au barème", "Total des revenus du foyer après les déductions propres à chaque catégorie (par exemple la déduction forfaitaire sur les salaires), diminué des charges déductibles (comme les versements d'épargne retraite) et de certains abattements. C'est sur ce revenu que s'applique le barème.", "Brochure pratique IR 2026, p. 380 (fiche de calculs, rubrique 3) ; libellé RNICOL du simulateur officiel 2026" },
        { "Barème progressif", "Barème par tranches", "Taux d'imposition par tranches du revenu par part : chaque tranche est imposée à son propre taux, de plus en plus élevé.", "Brochure pratique IR 2026, p. 371 (tableau 5)" },
        { "Droits simples", "Impôt selon le barème", "Impôt obtenu en appliquant le barème progressif au quotient familial et en le multipliant par le nombre de parts, après la limite applicable aux parts supplémentaires. La décote, les réductions et les crédits d'impôt viennent ensuite le diminuer.", "Brochure pratique IR 2026, p. 381 (« montant des droits simples I1 après plafonnement ») ; libellé IDRS2 du simulateur officiel 2026" },
        { "Décote", "Réduction pour les impôts faibles", "Réduction de l'impôt accordée aux foyers dont l'impôt calculé selon le barème est faible. Elle est d'autant plus forte que l'impôt est bas, disparaît au-delà d'un seuil fixé par la loi et ne peut pas rendre l'impôt négatif.", "Brochure pratique IR 2026, p. 371 et p. 381" },
        { "Réduction d'impôt", "Somme retirée de l'impôt", "Somme retirée de l'impôt pour certaines dépenses prévues par la loi, par exemple les dons ou les enfants scolarisés. Elle ne peut pas rendre l'impôt négatif : ce qui dépasse l'impôt n'est pas remboursé.", "Brochure pratique IR 2026, p. 237 et p. 382 (« total des lignes a à h limité au montant C »)" },
        { "Impôt sur le revenu net", "Votre impôt de l'année", "Impôt après décote, réductions et crédits d'impôt, y compris l'imposition à taux fixe des revenus de placement et, le cas échéant, les contributions sur les hauts revenus. Il est calculé avant déduction du prélèvement à la source déjà payé ; les prélèvements sociaux n'en font pas partie.", "Libellé IINETIR du simulateur officiel 2026" },
        // J31 : entrée amendée (une seule définition pour les deux parcours ; rapport du verificateur-fiscal du 2026-12-03, § D, point 24 : l'ancien mot simple contenait « réclam »).
        { "Seuil de mise en recouvrement", "Montant trop faible pour être demandé", "Montant fixé par la loi en dessous duquel un impôt n'est pas mis en recouvrement : son paiement n'est pas demandé. Le seuil de l'impôt sur le revenu et celui des impôts directs locaux, comme la taxe foncière, sont différents.", "CGI art. 1657, 1 bis et 2 ; brochure pratique IR 2026, p. 372" },
        { "Restitution", "Remboursement", "Somme remboursée lorsque ce qui a déjà été payé (retenue à la source, acomptes) et les crédits d'impôt dépassent l'impôt sur le revenu et les prélèvements sociaux dus pour l'année.", "CGI art. 204 A, 3 ; libellé IREST « Montant qui vous sera remboursé au titre de l'année 2025 » du simulateur officiel 2026" },
        { "Dividendes", "Revenus des actions", "Sommes versées par une société à ses actionnaires ou associés. Hors plan d'épargne en actions, elles se déclarent pour leur montant brut, avant les prélèvements faits par la banque.", "CGI art. 108 et 158, 3 ; Brochure pratique IR 2026, p. 125" },
        { "Produits de placement à revenu fixe", "Intérêts", "Intérêts des livrets bancaires imposables, comptes à terme, obligations, prêts entre particuliers et de certains plans d'épargne-logement. Les intérêts du livret A, du livret d'épargne populaire, du livret de développement durable et solidaire et du livret jeune ne se déclarent pas.", "Brochure pratique IR 2026, p. 127" },
        { "Option pour le barème progressif", "Imposer les placements comme les salaires", "Option globale : tous les intérêts, dividendes et plus-values de valeurs mobilières de l'année sont imposés selon le barème progressif, au lieu du taux fixe. Exercée l'année précédente, elle est déjà cochée sur la déclaration préremplie ; elle peut être décochée.", "Brochure pratique IR 2026, p. 124 ; libellé de la case 2OP du simulateur officiel 2026" },
        { "Prélèvement forfaitaire unique", "Imposition à taux fixe des placements", "Imposition à un taux fixe des intérêts, des dividendes et des plus-values de valeurs mobilières, appliquée sauf option pour le barème progressif. Elle s'ajoute à l'impôt calculé selon le barème ; les prélèvements sociaux sont dus en plus.", "Brochure pratique IR 2026, p. 124 et p. 126" },
        { "Revenus fonciers", "Loyers d'une location vide", "Loyers des logements, locaux ou terrains loués vides, non meublés. Un logement que l'on occupe ou que l'on prête gratuitement n'en produit pas ; les locations meublées suivent d'autres règles.", "CGI art. 14 ; Brochure pratique IR 2026, p. 157" },
        { "Micro-foncier", "Régime simplifié des loyers", "Régime applicable de plein droit quand les loyers bruts du foyer ne dépassent pas un plafond fixé par la loi : on déclare les loyers, et un abattement forfaitaire pour frais est appliqué automatiquement. Il ne s'applique pas à certains logements ; une option pour le régime réel est possible.", "CGI art. 32 ; Brochure pratique IR 2026, p. 158" },
        { "Régime réel des revenus fonciers", "Calcul avec les charges réelles", "Les revenus fonciers sont calculés sur une déclaration annexe : loyers moins charges réellement payées, comme les intérêts d'emprunt ou les travaux. Il s'applique au-delà du plafond du micro-foncier, pour certains logements, ou sur option irrévocable pendant une durée fixée par la loi ; les résultats sont reportés sur la déclaration de revenus.", "Brochure pratique IR 2026, p. 157-158 (déclaration annexe n° 2044)" },
        { "Déficit foncier", "Charges supérieures aux loyers", "Différence entre les charges et les loyers quand les charges sont plus élevées. Une partie limitée, hors intérêts d'emprunt, se déduit du revenu global ; le reste se déduit des revenus fonciers des années suivantes, pendant une durée limitée, les plus anciens d'abord.", "CGI art. 156, I, 3° ; Brochure pratique IR 2026, p. 363" },
        { "Location meublée", "Logement loué avec ses meubles", "Location d'un logement garni de meubles, y compris de tourisme ou en chambre d'hôtes, même occasionnelle. Ses loyers ne sont pas des revenus fonciers et se déclarent dans d'autres cases.", "CGI art. 35, I, 5° bis ; Brochure pratique IR 2026, p. 157" },
        { "Plan d'épargne retraite (PER)", "Épargne pour la retraite", "Plan individuel, d'entreprise collectif ou obligatoire sur lequel on verse de l'argent pour sa retraite. Les versements volontaires se déduisent du revenu global, dans la limite du plafond de déduction, sauf si l'option pour ne pas les déduire a été exercée lors du versement.", "CGI art. 163 quatervicies ; Brochure pratique IR 2026, p. 231" },
        { "Plafond de déduction de l'épargne retraite", "Limite des versements déductibles", "Limite annuelle des versements d'épargne retraite déductibles, calculée pour chaque membre du foyer à partir de ses revenus d'activité de l'année précédente, avec un minimum ; la part non utilisée des années précédentes s'y ajoute pendant une durée limitée. Il est imprimé sur la déclaration préremplie.", "Brochure pratique IR 2026, p. 232 et p. 67 ; libellé de la case 6PS du simulateur officiel 2026" },
        // J31, D51 : terme de l'aide de C1c et C1d, rédigé par le verificateur-fiscal (rapport du 2026-12-03, § A).
        { "Mutualisation des plafonds d'épargne retraite", "Mise en commun des plafonds du couple", "À la demande d'un couple marié ou pacsé imposé en commun, les plafonds de déduction de chacun et les versements de chacun sont additionnés : le foyer a un seul plafond et un seul montant de versements déductibles. Les plafonds des deux membres du couple sont alors demandés, même si un seul a fait des versements.", "Brochure pratique IR 2026, p. 233 ; formulaire n° 2042, case 6QR ; simulateur officiel 2026 (refus des cas V147F, V147J et V147N, consulté le 2026-12-03)" },
        { "Dons aux œuvres", "Dons à des associations", "Sommes données sans contrepartie à des associations ou organismes d'intérêt général. Elles donnent droit à une réduction d'impôt, à un taux plus élevé pour les organismes d'aide aux personnes en difficulté, dans des limites fixées par la loi. Les reçus ne sont pas joints à la déclaration ; ils peuvent être demandés par l'administration.", "CGI art. 200 ; Brochure pratique IR 2026, p. 241" },
        { "Services à la personne", "Services rendus chez vous", "Services rendus à votre domicile (ménage, jardinage, garde d'enfant, aide aux personnes âgées…), par un salarié que vous employez, une association ou une entreprise. Ils donnent droit à un crédit d'impôt sur les dépenses, diminuées des aides reçues, dans des limites fixées par la loi.", "CGI art. 199 sexdecies ; Brochure pratique IR 2026, p. 238 et p. 382" },
        { "Frais de garde des jeunes enfants", "Garde d'un jeune enfant hors de chez vous", "Sommes versées à une assistante maternelle agréée ou à un établissement (crèche, halte-garderie, garderie scolaire, centre de loisirs sans hébergement) pour garder hors du domicile un enfant à charge qui n'avait pas atteint, au 1er janvier de l'année des revenus, l'âge fixé par la loi. Elles se déclarent après déduction des aides reçues et sans les frais de nourriture. Elles donnent droit à un crédit d'impôt, dans une limite par enfant.", "CGI art. 200 quater B ; Brochure pratique IR 2026, p. 247" },
        { "Réduction d'impôt pour enfants scolarisés", "Enfants au collège, au lycée ou étudiants", "Réduction d'impôt d'un montant fixe par enfant à charge qui suit des études secondaires ou supérieures pendant l'année scolaire en cours au 31 décembre de l'année des revenus. Le montant dépend du niveau d'études ; il est réduit de moitié pour un enfant en résidence alternée.", "CGI art. 199 quater F ; Brochure pratique IR 2026, p. 246-247" },
        { "Contribution exceptionnelle sur les hauts revenus (CEHR)", "Contribution sur les hauts revenus", "Contribution due en plus de l'impôt sur le revenu par les foyers dont le revenu fiscal de référence dépasse un seuil fixé par la loi.", "CGI art. 223 sexies ; brochure pratique IR 2026, p. 326" },
        { "Contribution différentielle sur les hauts revenus (CDHR)", "Contribution minimale sur les hauts revenus", "Contribution due par les foyers dont le revenu dépasse un seuil fixé par la loi, lorsque leur impôt sur le revenu, augmenté de la contribution exceptionnelle sur les hauts revenus, reste inférieur à un taux minimal de ce revenu ; elle comble la différence, avec une atténuation juste au-dessus du seuil.", "CGI art. 224 ; loi de finances pour 2025, art. 10 ; brochure pratique IR 2026, p. 326-327" },
        // J30, passe B : terme de la phrase 12 du résultat en phrases ; rédigé à partir du libellé IINET et du rapport du verificateur-fiscal (§ D) ; à relire par le verificateur-fiscal.
        { "Montant restant à payer", "Somme qu'il reste à payer", "Somme qu'il reste à payer pour l'année, impôt sur le revenu et prélèvements sociaux réunis, après déduction de la retenue à la source et des acomptes déjà payés. Si ce qui a déjà été payé dépasse ce qui est dû, la différence est remboursée (restitution).", "Libellés IINET « Montant restant à payer au titre de l'année 2025 » et IREST « Montant qui vous sera remboursé au titre de l'année 2025 » du simulateur officiel 2026 ; composition constatée sur les golden du simulateur (D22)" },
        // J31, étape 0 (V148) : textes du verificateur-fiscal (rapport du 2026-12-03, § B), mot pour mot.
        { "Revenus déjà soumis aux prélèvements sociaux", "Revenus sur lesquels les contributions sociales ont déjà été prélevées", "Revenus de placement sur lesquels la banque ou l'organisme qui les verse a déjà prélevé les prélèvements sociaux, au versement ou à l'inscription en compte. Leur montant, prérempli sur la déclaration, est exclu du calcul des prélèvements sociaux dus avec l'impôt.", "Brochure pratique IR 2026, p. 132 ; formulaire n° 2042, cases 2CG, 2BH et 2DF" },
        { "Contribution sociale généralisée déductible (CSG déductible)", "Part de la contribution sociale déduite du revenu", "Partie de la contribution sociale généralisée payée sur certains revenus du patrimoine et de placement, déduite du revenu soumis au barème. Pour les intérêts et dividendes déjà soumis aux prélèvements sociaux, elle n'est accordée qu'avec l'option pour le barème progressif et elle est alors calculée automatiquement ; rien n'est déduit pour des revenus imposés à taux fixe.", "Brochure pratique IR 2026, p. 225 et p. 132 ; CGI art. 154 quinquies, II (cité par la brochure, p. 225)" },
        { "Prélèvement forfaitaire non libératoire", "Impôt déjà prélevé par la banque sur les placements", "Impôt prélevé à un taux fixe par la banque ou l'organisme payeur au versement des intérêts, des dividendes et de certains produits d'assurance-vie, sauf dispense demandée. C'est une avance sur l'impôt sur le revenu de la même année : il est déduit de l'impôt dû et l'excédent est remboursé (crédit d'impôt). Il ne se confond pas avec l'imposition à taux fixe des placements calculée sur la déclaration (prélèvement forfaitaire unique).", "Brochure pratique IR 2026, p. 121, p. 123, p. 125 et p. 134 ; CGI art. 117 quater et 125 A (cités par la brochure, p. 121 et p. 134)" },
        // J31 : entrée commune aux deux parcours (rapport du verificateur-fiscal du 2026-12-03, § D, point 16) ; la même définition sert le parcours de la taxe foncière.
        { "Revenu fiscal de référence", "Revenu du foyer retenu pour les conditions de revenu", "Montant net des revenus et plus-values retenus pour l'impôt sur le revenu, majoré de certains revenus exonérés ou soumis à un prélèvement libératoire, de certaines charges déduites et de certaines plus-values, énumérés par la loi. Pour la taxe foncière, c'est celui de l'année qui précède l'imposition ; il sert aux conditions de revenu des exonérations et dégrèvements.", "CGI art. 1417, IV, 1° (version en vigueur au 2026-12-03) ; BOI-IF-TFB-10-55-10-20230627 § 40 (remarque)" },
    };

    /// <summary>Entrées de J29 à J31 (« Crédit d'impôt » en est retiré : sa nouvelle explication est celle de J33) puis entrées propres à J33 (étape 2).</summary>
    public static TheoryData<string, string, string, string> Entrees
    {
        get
        {
            var d = EntreesJ29J31;
            foreach (var e in TextesGlossaireJ33.IrNouvelles.Append(TextesGlossaireJ33.PlusValue).Append(TextesGlossaireJ33.CreditDImpot))
            {
                d.Add(e.Terme, e.MotSimple, e.Explication, e.Source);
            }

            return d;
        }
    }

    // Ordre d'affichage attendu (68 entrées) : les entrées communes sont placées comme dans les glossaires existants, par thème.
    private static readonly string[] OrdreAttendu =
    [
        "Pacte civil de solidarité (Pacs)", "Séparé(e)", "Situation de famille", "Enfant à charge", "Résidence alternée", "Parent isolé (case T)",
        "Carte d'invalidité (carte « mobilité inclusion » portant la mention « invalidité »)", "Traitements et salaires", "Salaire net imposable", "Frais réels", "Déduction forfaitaire de {taux}", "Pensions et retraites",
        "Prélèvement à la source", "Retenue à la source", "Acompte (de prélèvement à la source)", "Prélèvements sociaux", "Abattement", "Quotient familial", "Nombre de parts",
        "Revenu net imposable", "Revenu global", "Barème progressif", "Droits simples", "Décote", "Réduction d'impôt", "Crédit d'impôt", "Impôt sur le revenu net", "Seuil de mise en recouvrement", "Restitution",
        "Dividendes", "Produits de placement à revenu fixe", "Option pour le barème progressif", "Prélèvement forfaitaire unique", "Valeurs mobilières", "Plus-value", "Plan d'épargne en actions (PEA)", "Revenus distribués",
        "Revenus fonciers", "Micro-foncier", "Régime réel des revenus fonciers", "Recettes brutes (revenus fonciers)", "Déficit foncier", "Habitation principale",
        "Location meublée", "Micro-BIC (régime des micro-entreprises)", "Régime réel (bénéfice réel)", "Déficit (location meublée non professionnelle)", "Loueur en meublé non professionnel (LMNP)", "Revenus soumis aux cotisations sociales",
        "Plan d'épargne retraite (PER)", "Plafond de déduction de l'épargne retraite", "Mutualisation des plafonds d'épargne retraite", "Dons aux œuvres", "Services à la personne", "Chèque emploi service universel (CESU)", "Pajemploi",
        "Allocation personnalisée d'autonomie (APA)", "Prestation de compensation du handicap (PCH)", "Avance immédiate du crédit d'impôt", "Frais de garde des jeunes enfants", "Réduction d'impôt pour enfants scolarisés",
        "Contribution exceptionnelle sur les hauts revenus (CEHR)", "Contribution différentielle sur les hauts revenus (CDHR)", "Montant restant à payer", "Revenus déjà soumis aux prélèvements sociaux",
        "Contribution sociale généralisée déductible (CSG déductible)", "Prélèvement forfaitaire non libératoire", "Revenu fiscal de référence",
    ];

    private static string Injecter(string t) => t.Replace("{taux}", Formats.Pourcentage(OutilsParcours.TauxPourcent), StringComparison.Ordinal);

    [Fact]
    public void Le_glossaire_compte_soixante_huit_entrees_dans_l_ordre_de_la_specification()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Equal(OrdreAttendu.Select(Injecter).ToArray(), p.Glossaire.Entrees.Select(e => e.Terme).ToArray());
        Assert.Equal(68, p.Glossaire.Entrees.Count);
    }

    [Theory]
    [MemberData(nameof(Entrees))]
    public void Chaque_entree_reprend_mot_pour_mot_la_specification(string terme, string motSimple, string explication, string source)
    {
        var (_, p) = OutilsParcours.Nouveau();
        var entree = Assert.Single(p.Glossaire.Entrees, e => e.Terme == Injecter(terme));
        Assert.Equal(Injecter(motSimple), entree.MotSimple);
        Assert.Equal(Injecter(explication), entree.Explication);
        Assert.Equal(source, entree.Source);
    }

    [Fact]
    public void Chaque_entree_a_terme_mot_simple_explication_et_source_non_vides_et_la_verification_est_datee()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.All(p.Glossaire.Entrees, e =>
        {
            Assert.False(string.IsNullOrWhiteSpace(e.Terme));
            Assert.False(string.IsNullOrWhiteSpace(e.MotSimple));
            Assert.False(string.IsNullOrWhiteSpace(e.Explication));
            Assert.False(string.IsNullOrWhiteSpace(e.Source), e.Terme);
        });
        Assert.Equal("2026-12-03", p.Glossaire.DateVerification);
    }

    [Fact]
    public void Le_terme_de_la_deduction_forfaitaire_porte_le_taux_injecte_jamais_dix_pour_cent_en_dur()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var p = new ImpotSource.Presentation.Modules.Ir.Parcours.ParcoursIr(vm.Formulaire, 2031, 7.5m);
        var entree = Assert.Single(p.Glossaire.Entrees, e => e.Terme.StartsWith("Déduction forfaitaire", StringComparison.Ordinal));
        Assert.Equal("Déduction forfaitaire de " + Formats.Pourcentage(7.5m), entree.Terme);
        Assert.Contains(Formats.Pourcentage(7.5m), entree.Explication, StringComparison.Ordinal);
        Assert.DoesNotContain("10", entree.Terme + entree.Explication, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_entrees_deplacees_vers_le_glossaire_commun_sont_les_memes_objets_que_dans_les_autres_parcours()
    {
        var (_, p) = OutilsParcours.Nouveau();
        var (_, tf) = OutilsParcoursTf.Nouveau();
        var lmnp = OutilsParcoursLmnp.Nouveau().Parcours.Glossaire;
        // Habitation principale : texte inchangé de la taxe foncière ; les cinq entrées de la location meublée : texte inchangé du rapport.
        var habitation = Assert.Single(p.Glossaire.Entrees, e => e.Terme == "Habitation principale");
        Assert.Equal("Logement où vous vivez", habitation.MotSimple);
        Assert.Equal("BOI-IF-TFB-10-55-10-20230627 § 70 et 80", habitation.Source);
        Assert.Same(habitation, Assert.Single(tf.Glossaire.Entrees, e => e.Terme == "Habitation principale"));
        Assert.Same(habitation, Assert.Single(lmnp.Entrees, e => e.Terme == "Habitation principale"));
        foreach (var terme in new[] { "Micro-BIC (régime des micro-entreprises)", "Régime réel (bénéfice réel)", "Déficit (location meublée non professionnelle)", "Loueur en meublé non professionnel (LMNP)", "Revenus soumis aux cotisations sociales" })
        {
            var attendu = TextesRapportLmnp.GlossaireRapport.Single(e => e.Terme == terme);
            var dansIr = Assert.Single(p.Glossaire.Entrees, e => e.Terme == terme);
            Assert.Equal(attendu.MotSimple, dansIr.MotSimple);
            Assert.Equal(attendu.Explication, dansIr.Explication);
            Assert.Equal(attendu.Source, dansIr.Source);
            Assert.Same(dansIr, Assert.Single(lmnp.Entrees, e => e.Terme == terme));
        }

        foreach (var terme in new[] { "Pacte civil de solidarité (Pacs)", "Plus-value", "Crédit d'impôt" })
        {
            Assert.Same(Assert.Single(p.Glossaire.Entrees, e => e.Terme == terme), Assert.Single(lmnp.Entrees, e => e.Terme == terme));
        }

        Assert.Same(Assert.Single(p.Glossaire.Entrees, e => e.Terme == "Pacte civil de solidarité (Pacs)"), Assert.Single(tf.Glossaire.Entrees, e => e.Terme == "Pacte civil de solidarité (Pacs)"));
    }

    [Fact]
    public void Trouver_cherche_dans_le_terme_et_le_mot_simple_sans_tenir_compte_de_la_casse()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Equal("Retenue à la source", p.Glossaire.Trouver("RETENUE À LA SOURCE")?.Terme);
        Assert.Equal("Pacte civil de solidarité (Pacs)", p.Glossaire.Trouver("pacs")?.Terme);
        Assert.Equal("Décote", p.Glossaire.Trouver("décote")?.Terme);
        Assert.Equal("Revenu fiscal de référence", p.Glossaire.Trouver("revenu fiscal de référence")?.Terme);
    }
}
