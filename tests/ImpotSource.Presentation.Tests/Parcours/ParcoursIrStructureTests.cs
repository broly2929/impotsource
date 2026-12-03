using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Structure du parcours IR (D50, J29) : sections, ordre, textes définitifs relus par le verificateur-fiscal (mot pour mot), types, cases.</summary>
public class ParcoursIrStructureTests
{
    private static readonly string[] IdsDansLOrdre =
    [
        "F1", "F2", "F3", "F4", "F4a", "F4b", "F5",
        "R1", "R1a", "R1b", "R2v", "R2c", "R2a", "R2b", "R3", "R3a", "R3b",
        "R4", "R4a", "R4b", "R4c", "R4d", "R4e",
        "L1", "L1a", "L1b", "L1c", "L1d", "L1e", "L1f",
        "M1",
        "C1", "C1a", "C1b", "C1c", "C1d",
        "D1", "D1a", "D1b", "D1c", "D2", "D2a", "D2b", "D3", "D3a", "D3b", "D3c", "D3d", "D3e", "D3f", "D4", "D4a", "D4b", "D4c", "D4d", "D4e", "D4f",
        "P1a", "P1b", "P2", "P2a", "P2b", "P2c", "P2d",
    ];

    // Texte (seul), aide : « {N} » = année des revenus, « {taux} » = taux de la déduction forfaitaire mis en forme par Formats.
    public static TheoryData<string, string, string> Textes => new()
    {
        { "F1", "Quelle est votre situation de famille ?", "Indiquez votre situation au 1er janvier {N}. Si vous vous êtes marié(e), pacsé(e), séparé(e) ou avez divorcé en {N}, indiquez celle du 31 décembre {N}. Le décès du conjoint ou partenaire en {N}, et l'option pour deux impositions séparées l'année du mariage ou du Pacs, ne sont pas pris en charge par ImpotSource." },
        { "F2", "En quelle année êtes-vous né(e) ?", "Obligatoire. Elle sert à connaître votre âge à la fin de {N}, dont dépend un abattement accordé à certaines personnes âgées." },
        { "F3", "En quelle année votre conjoint ou partenaire de Pacs est-il né ?", "Obligatoire pour un couple marié ou pacsé." },
        { "F4", "Avez-vous des enfants à charge ?", "Enfants non mariés, mineurs au 1er janvier {N} ou nés en {N}, ou handicapés quel que soit leur âge, y compris ceux que vous avez recueillis chez vous. Un enfant majeur qui demande à être rattaché à votre foyer n'est pas pris en charge par ImpotSource." },
        { "F4a", "Combien de ces enfants sont à votre charge seulement ou principalement (charge exclusive ou principale) ?", "Comptez les enfants qui ne sont pas en résidence alternée, et ceux en résidence alternée dont vous assumez la charge principale. Enfant titulaire d'une carte d'invalidité : précisez-le dans la vue experte (case 0CG)." },
        { "F4b", "Combien de ces enfants vivent alternativement chez vous et chez leur autre parent (résidence alternée) ?", "Sauf accord, convention ou décision du juge contraire, leur charge est réputée partagée à égalité entre les deux parents. Si un parent assume la charge principale, il compte l'enfant à la question précédente. Carte d'invalidité : vue experte (case 0CI)." },
        { "F5", "Viviez-vous seul(e) avec vos enfants (parent isolé, case T) ?", "Répondez pour le 1er janvier {N}. Vivre en couple, même sans être marié(e) ni pacsé(e), ce n'est pas vivre seul(e) ; vivre avec un parent, un grand-parent, un enfant, un frère, une sœur ou un autre parent par le sang (ascendant, descendant, collatéral) ne l'empêche pas. Si vous avez divorcé ou vous êtes séparé(e) en {N}, répondez pour le 31 décembre {N}. La question vaut aussi pour des enfants en résidence alternée." },
        { "R1", "Avez-vous reçu des salaires en {N} ?", "Salaires, primes, avantages en nature, indemnités journalières. Les allocations de chômage, les préretraites et les salaires versés par un particulier employeur se déclarent ailleurs et ne sont pas pris en charge par ImpotSource." },
        { "R1a", "Montant imposable de vos salaires en {N} (salaire net imposable)", "Montant net imposable de l'année, après déduction des cotisations sociales. Il figure sur votre déclaration préremplie." },
        { "R1b", "Montant imposable des salaires de votre conjoint ou partenaire en {N} (salaire net imposable)", "Montant net imposable de l'année, après déduction des cotisations sociales. Il figure sur votre déclaration préremplie." },
        { "R2v", "Avez-vous choisi de déduire vos dépenses professionnelles réelles (frais réels) ?", "Sinon, une déduction forfaitaire de {taux} est appliquée d'office, dans certaines limites. Les frais réels doivent pouvoir être justifiés." },
        { "R2c", "Votre conjoint ou partenaire a-t-il choisi de déduire ses dépenses professionnelles réelles (frais réels) ?", "Sinon, une déduction forfaitaire de {taux} est appliquée d'office, dans certaines limites. Les frais réels doivent pouvoir être justifiés." },
        { "R2a", "Montant de vos frais réels en {N}", "Dépenses liées à votre emploi, non couvertes par des allocations de votre employeur, dont vous pouvez justifier le montant (trajets, repas…)." },
        { "R2b", "Montant des frais réels de votre conjoint ou partenaire en {N}", "Dépenses liées à votre emploi, non couvertes par des allocations de votre employeur, dont vous pouvez justifier le montant (trajets, repas…)." },
        { "R3", "Avez-vous reçu des retraites ou des pensions en {N} ?", "Retraites, pensions et rentes. Ne sont pas pris en charge par ImpotSource : pensions d'invalidité, pensions alimentaires reçues, préretraites, retraites versées en capital." },
        { "R3a", "Montant de vos retraites, pensions et rentes en {N}", "Montant imposable de l'année. Il figure sur votre déclaration préremplie." },
        { "R3b", "Montant des retraites, pensions et rentes de votre conjoint ou partenaire en {N}", "Montant imposable de l'année. Il figure sur votre déclaration préremplie." },
        { "R4", "Avez-vous reçu des intérêts ou des dividendes en {N} ?", "Intérêts de livrets imposables, de comptes à terme ou d'obligations ; dividendes d'actions. Les intérêts du livret A, du livret d'épargne populaire, du livret de développement durable et solidaire et du livret jeune ne se déclarent pas." },
        { "R4a", "Montant des dividendes reçus par votre foyer en {N} (revenus des actions et parts)", "Montant brut, avant les prélèvements faits par votre banque. Ne comptez pas les dividendes reçus dans un plan d'épargne en actions. Ce montant figure sur votre déclaration préremplie et sur le relevé fiscal annuel de votre banque." },
        { "R4b", "Montant des intérêts reçus par votre foyer en {N} (intérêts et produits de placement à revenu fixe)", "Intérêts des livrets bancaires imposables, des comptes à terme, des obligations, des prêts entre particuliers et de certains plans d'épargne-logement. Ce montant figure sur votre déclaration préremplie et sur le relevé fiscal annuel de votre banque." },
        { "R4c", "Avez-vous choisi d'imposer ces revenus au barème progressif (option pour le barème) ?", "Sans cette option, ces revenus sont imposés à un taux fixe (prélèvement forfaitaire unique). L'option vaut pour l'ensemble de vos revenus de placement et de vos plus-values de valeurs mobilières de l'année. Si elle était exercée l'année précédente, la case est déjà cochée sur votre déclaration préremplie." },
        { "R4d", "Montant de ces revenus déjà soumis aux contributions sociales lors de leur versement (revenus déjà soumis aux prélèvements sociaux)", "La plupart des intérêts et dividendes imposables ont déjà supporté ces contributions, prélevées par votre banque ou l'organisme qui vous les a versés. Ce montant n'est pas soumis une seconde fois aux prélèvements sociaux. Il figure sur votre déclaration préremplie. Si vous avez retenu l'option pour le barème, une partie de la contribution sociale généralisée (CSG déductible) payée sur ces revenus est en outre déduite automatiquement de votre revenu soumis au barème ; sans cette option, rien n'est déduit." },
        { "R4e", "Montant de l'impôt prélevé en {N} par votre banque sur ces revenus (prélèvement forfaitaire non libératoire déjà versé)", "Impôt retenu à un taux fixe au versement des intérêts et des dividendes, sauf si vous avez demandé à en être dispensé. C'est une avance : il est retiré de votre impôt, et ce qui dépasse l'impôt est remboursé (crédit d'impôt). Ce montant figure en principe sur votre déclaration préremplie et sur le relevé fiscal annuel de votre banque." },
        { "L1", "Avez-vous perçu en {N} des loyers d'un logement vide, non meublé (revenus fonciers) ?", "Loyers de logements, de locaux ou de terrains loués vides. Un logement que vous occupez ou que vous prêtez gratuitement ne donne pas de loyers à déclarer. Les locations meublées font l'objet de la question suivante." },
        { "L1a", "Avez-vous rempli la déclaration annexe des revenus fonciers (régime réel) ?", "Elle est obligatoire si les loyers de votre foyer dépassent le plafond du régime simplifié (micro-foncier) ou pour certains logements ; elle peut aussi résulter d'une option. Sinon, seuls les loyers encaissés sont demandés." },
        { "L1b", "Montant des loyers encaissés en {N}, charges non comprises (recettes brutes)", "Total des loyers bruts de votre foyer, sans déduire de frais : un abattement forfaitaire est appliqué automatiquement (micro-foncier)." },
        { "L1c", "Montant des revenus fonciers imposables indiqué par votre déclaration annexe", "Reprenez les montants que la dernière page de votre déclaration annexe indique « à reporter » dans ces cases de la déclaration de revenus. Laissez vide une case sans montant." },
        { "L1d", "Montant du déficit à déduire des seuls revenus fonciers (déficit imputable sur les revenus fonciers)", "Reprenez les montants que la dernière page de votre déclaration annexe indique « à reporter » dans ces cases de la déclaration de revenus. Laissez vide une case sans montant." },
        { "L1e", "Montant du déficit à déduire de l'ensemble de vos revenus (déficit imputable sur le revenu global)", "Reprenez les montants que la dernière page de votre déclaration annexe indique « à reporter » dans ces cases de la déclaration de revenus. Laissez vide une case sans montant." },
        { "L1f", "Déficits fonciers des années précédentes non encore déduits (déficits antérieurs non encore imputés)", "Avec une déclaration annexe, reprenez le montant qu'elle indique « à reporter » pour cette case. Au régime simplifié (micro-foncier), seuls comptent les déficits restant au 1er janvier de la première année de ce régime." },
        { "M1", "Avez-vous perçu en {N} des loyers d'un logement meublé (location meublée) ?", "Logement loué garni de meubles, y compris un meublé de tourisme ou une chambre d'hôtes, même de façon occasionnelle. Ces loyers ne sont pas des revenus fonciers. Ils se saisissent dans le module Location meublée ou dans la vue experte, onglet « Location meublée (LMNP) »." },
        { "C1", "Avez-vous versé en {N} des sommes sur un plan d'épargne retraite (PER) ?", "Versements volontaires sur un plan d'épargne retraite individuel, d'entreprise collectif ou obligatoire. Ne comptez pas les versements pour lesquels l'option pour ne pas les déduire a été exercée. Les anciens contrats d'épargne retraite (épargne retraite populaire, Préfon…) ne sont pas pris en charge par ImpotSource." },
        { "C1a", "Montant de vos versements en {N} sur un plan d'épargne retraite (cotisations déductibles)", "Montant indiqué sur le relevé fiscal annuel que vous a adressé l'organisme qui gère votre plan." },
        { "C1b", "Montant des versements de votre conjoint ou partenaire en {N} sur un plan d'épargne retraite (cotisations déductibles)", "Montant indiqué sur le relevé fiscal annuel que vous a adressé l'organisme qui gère votre plan." },
        { "C1c", "Limite de déduction de vos versements d'épargne retraite (plafond de déduction)", "Montant total du plafond auquel vous avez droit, imprimé sur votre déclaration préremplie dans la rubrique épargne retraite. Sans ce montant, le calcul n'est pas fait si vous avez saisi des versements, ou si la mise en commun des plafonds du couple est demandée (vue experte)." },
        { "C1d", "Limite de déduction des versements d'épargne retraite de votre conjoint ou partenaire (plafond de déduction)", "Montant total du plafond auquel votre conjoint ou partenaire a droit, imprimé sur votre déclaration préremplie dans la rubrique épargne retraite. Sans ce montant, le calcul n'est pas fait si vous avez saisi des versements de votre conjoint ou partenaire, ou si la mise en commun des plafonds du couple est demandée (vue experte)." },
        { "D1", "Avez-vous donné de l'argent en {N} à des associations ou organismes d'intérêt général (dons) ?", "Dons sans contrepartie, pour lesquels l'organisme vous a remis un reçu. Les dons aux partis politiques et aux organismes établis hors de France ne sont pas pris en charge par ImpotSource ; les dons des années précédentes reportés se saisissent dans la vue experte." },
        { "D1a", "Montant de vos dons aux organismes d'aide aux personnes en difficulté — avant le 14 octobre", "Organismes qui fournissent gratuitement des repas, des soins ou une aide au logement à des personnes en difficulté, ou qui accompagnent les victimes de violences domestiques. La date à retenir est celle du versement." },
        { "D1b", "Montant de vos dons aux organismes d'aide aux personnes en difficulté — à partir du 14 octobre", "Organismes qui fournissent gratuitement des repas, des soins ou une aide au logement à des personnes en difficulté, ou qui accompagnent les victimes de violences domestiques. La date à retenir est celle du versement." },
        { "D1c", "Montant de vos dons aux autres associations et organismes d'intérêt général (dons aux œuvres)", "Associations et fondations d'intérêt général ou reconnues d'utilité publique. La part des dons aux organismes d'aide aux personnes en difficulté qui dépasse leur limite propre est ajoutée automatiquement à ces dons." },
        { "D2", "Avez-vous payé en {N} des services rendus à votre domicile (services à la personne) ?", "Ménage, jardinage, petit bricolage, garde d'enfant à domicile, aide à une personne âgée ou handicapée…, par un salarié que vous employez, une association ou une entreprise. L'avance immédiate du crédit d'impôt n'est pas prise en charge par ImpotSource. Première embauche directe, invalidité ou aide à un ascendant : vue experte." },
        { "D2a", "Montant total payé en {N} pour ces services (dépenses de services à la personne)", "Montant total des dépenses, avant déduction des aides reçues, qui sont demandées à la question suivante. Les sommes payées par chèque emploi service universel (CESU) ou par le service (PAJEmploi) figurent sur votre déclaration préremplie." },
        { "D2b", "Montant des aides reçues en {N} pour ces services (aides perçues pour l'emploi à domicile)", "Par exemple l'allocation personnalisée d'autonomie (APA), la prestation de compensation du handicap (PCH) ou les chèques emploi service préfinancés (CESU). Elles sont déduites des dépenses. Le montant connu de l'administration figure sur votre déclaration préremplie ; sans tiers payant, l'aide n'y figure pas." },
        { "D3", "Avez-vous payé en {N} la garde d'un jeune enfant hors de chez vous (frais de garde) ?", "Assistante maternelle agréée, crèche, halte-garderie, garderie scolaire, centre de loisirs sans hébergement. Seuls comptent les enfants à votre charge qui n'avaient pas atteint, au 1er janvier {N}, l'âge fixé par la loi. La garde à votre domicile relève des services à la personne." },
        { "D3a", "Frais de garde payés en {N} pour le premier enfant à votre charge exclusive ou principale", "Sommes versées à l'assistante maternelle (salaire net et cotisations payées) ou à l'établissement, après déduction des aides reçues (complément de libre choix du mode de garde, aide de l'employeur), sans les frais de nourriture." },
        { "D3b", "Frais de garde payés en {N} pour le deuxième enfant à votre charge exclusive ou principale", "Sommes versées à l'assistante maternelle (salaire net et cotisations payées) ou à l'établissement, après déduction des aides reçues (complément de libre choix du mode de garde, aide de l'employeur), sans les frais de nourriture." },
        { "D3c", "Frais de garde payés en {N} pour le troisième enfant à votre charge exclusive ou principale", "Sommes versées à l'assistante maternelle (salaire net et cotisations payées) ou à l'établissement, après déduction des aides reçues (complément de libre choix du mode de garde, aide de l'employeur), sans les frais de nourriture." },
        { "D3d", "Frais de garde payés en {N} pour le premier enfant en résidence alternée", "Sommes versées à l'assistante maternelle (salaire net et cotisations payées) ou à l'établissement, après déduction des aides reçues (complément de libre choix du mode de garde, aide de l'employeur), sans les frais de nourriture." },
        { "D3e", "Frais de garde payés en {N} pour le deuxième enfant en résidence alternée", "Sommes versées à l'assistante maternelle (salaire net et cotisations payées) ou à l'établissement, après déduction des aides reçues (complément de libre choix du mode de garde, aide de l'employeur), sans les frais de nourriture." },
        { "D3f", "Frais de garde payés en {N} pour le troisième enfant en résidence alternée", "Sommes versées à l'assistante maternelle (salaire net et cotisations payées) ou à l'établissement, après déduction des aides reçues (complément de libre choix du mode de garde, aide de l'employeur), sans les frais de nourriture." },
        { "D4", "À la fin de {N}, des enfants à votre charge étaient-ils au collège, au lycée ou étudiants (enfants scolarisés) ?", "Études à plein temps menant à un diplôme, dans un établissement public ou privé ; l'élève ne doit pas être rémunéré pour sa formation, sauf stage obligatoire. Les enfants majeurs rattachés ne sont pas pris en charge par ImpotSource." },
        { "D4a", "Combien de ces enfants, à votre charge exclusive ou principale, étaient au collège ?", "Études à plein temps menant à un diplôme, dans un établissement public ou privé ; l'élève ne doit pas être rémunéré pour sa formation, sauf stage obligatoire." },
        { "D4b", "Combien de ces enfants, à votre charge exclusive ou principale, étaient au lycée ?", "Études à plein temps menant à un diplôme, dans un établissement public ou privé ; l'élève ne doit pas être rémunéré pour sa formation, sauf stage obligatoire." },
        { "D4c", "Combien de ces enfants, à votre charge exclusive ou principale, étaient dans l'enseignement supérieur ?", "Études à plein temps menant à un diplôme, dans un établissement public ou privé ; l'élève ne doit pas être rémunéré pour sa formation, sauf stage obligatoire." },
        { "D4d", "Combien de ces enfants en résidence alternée étaient au collège ?", "Études à plein temps menant à un diplôme, dans un établissement public ou privé ; l'élève ne doit pas être rémunéré pour sa formation, sauf stage obligatoire." },
        { "D4e", "Combien de ces enfants en résidence alternée étaient au lycée ?", "Études à plein temps menant à un diplôme, dans un établissement public ou privé ; l'élève ne doit pas être rémunéré pour sa formation, sauf stage obligatoire." },
        { "D4f", "Combien de ces enfants en résidence alternée étaient dans l'enseignement supérieur ?", "Études à plein temps menant à un diplôme, dans un établissement public ou privé ; l'élève ne doit pas être rémunéré pour sa formation, sauf stage obligatoire." },
        { "P1a", "Quel impôt a été retenu sur vos salaires et pensions en {N} (retenue à la source) ?", "Impôt prélevé par votre employeur ou votre caisse de retraite à chaque paiement. Ce montant figure sur votre déclaration préremplie." },
        { "P1b", "Quel impôt a été retenu sur les salaires et pensions de votre conjoint ou partenaire en {N} ?", "Impôt prélevé par votre employeur ou votre caisse de retraite à chaque paiement. Ce montant figure sur votre déclaration préremplie." },
        { "P2", "Des acomptes d'impôt ou de prélèvements sociaux ont-ils été prélevés sur votre compte en {N} ?", "L'administration prélève ces acomptes sur votre compte bancaire, pour des revenus que ne retient ni un employeur ni une caisse de retraite, par exemple des loyers." },
        { "P2a", "Montant des acomptes d'impôt sur le revenu prélevés en {N}", "Montant de l'année. Il figure sur votre déclaration préremplie." },
        { "P2b", "Montant des acomptes d'impôt sur le revenu de votre conjoint ou partenaire prélevés en {N}", "Montant de l'année. Il figure sur votre déclaration préremplie." },
        { "P2c", "Montant des acomptes de prélèvements sociaux prélevés en {N}", "Montant de l'année. Il figure sur votre déclaration préremplie." },
        { "P2d", "Montant des acomptes de prélèvements sociaux de votre conjoint ou partenaire prélevés en {N}", "Montant de l'année. Il figure sur votre déclaration préremplie." },
    };

    private static string Injecter(string texte) => texte.Replace("{N}", "2025", StringComparison.Ordinal).Replace("{taux}", Formats.Pourcentage(OutilsParcours.TauxPourcent), StringComparison.Ordinal);

    [Fact]
    public void Les_questions_sont_dans_l_ordre_de_la_specification()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Equal(IdsDansLOrdre, p.Questions.Select(q => q.Id).ToArray());
    }

    [Fact]
    public void Les_huit_sections_sont_titrees_et_ordonnees()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Equal(
            [
                "Votre famille", "Vos revenus : salaires, pensions et retraites", "Vos placements : intérêts et dividendes", "Location d'un logement vide", "Location d'un logement meublé",
                "Épargne retraite", "Vos dons et dépenses", "Prélèvement à la source",
            ],
            p.Sections.Select(s => s.Titre).ToArray());
        Assert.Equal(["Famille", "Revenus", "Placements", "LocationVide", "LocationMeublee", "EpargneRetraite", "DonsDepenses", "Pas"], p.Sections.Select(s => s.Id).ToArray());
        Assert.Equal(["F1", "F2", "F3", "F4", "F4a", "F4b", "F5"], p.Sections[0].Questions.Select(q => q.Id).ToArray());
        Assert.Equal(["R1", "R1a", "R1b", "R2v", "R2c", "R2a", "R2b", "R3", "R3a", "R3b"], p.Sections[1].Questions.Select(q => q.Id).ToArray());
        Assert.Equal(["R4", "R4a", "R4b", "R4c", "R4d", "R4e"], p.SectionPlacements.Questions.Select(q => q.Id).ToArray());
        Assert.Equal(["L1", "L1a", "L1b", "L1c", "L1d", "L1e", "L1f"], p.SectionLocationVide.Questions.Select(q => q.Id).ToArray());
        Assert.Equal(["M1"], p.SectionLocationMeublee.Questions.Select(q => q.Id).ToArray());
        Assert.Equal(["C1", "C1a", "C1b", "C1c", "C1d"], p.SectionEpargneRetraite.Questions.Select(q => q.Id).ToArray());
        Assert.Equal(
            ["D1", "D1a", "D1b", "D1c", "D2", "D2a", "D2b", "D3", "D3a", "D3b", "D3c", "D3d", "D3e", "D3f", "D4", "D4a", "D4b", "D4c", "D4d", "D4e", "D4f"],
            p.SectionDonsDepenses.Questions.Select(q => q.Id).ToArray());
        Assert.Equal(["P1a", "P1b", "P2", "P2a", "P2b", "P2c", "P2d"], p.Sections[7].Questions.Select(q => q.Id).ToArray());
    }

    [Theory]
    [MemberData(nameof(Textes))]
    public void Le_texte_et_l_aide_de_chaque_question_sont_ceux_de_la_specification(string id, string texte, string aide)
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Equal(Injecter(texte), p.Q(id).Texte);
        Assert.Equal(Injecter(aide), p.Q(id).Aide);
        Assert.Equal(p.Q(id).Texte, p.Q(id).NomAccessible);
        Assert.Equal("Aide : " + p.Q(id).Texte, p.Q(id).NomAccessibleAide);
    }

    [Fact]
    public void L_annee_et_le_taux_sont_injectes_jamais_ecrits_en_dur()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var p = new ImpotSource.Presentation.Modules.Ir.Parcours.ParcoursIr(vm.Formulaire, 2031, 7.5m);
        Assert.Contains("1er janvier 2031", p.Q("F1").Aide, StringComparison.Ordinal);
        Assert.DoesNotContain("2025", p.Q("F1").Aide, StringComparison.Ordinal);
        Assert.Contains(Formats.Pourcentage(7.5m), p.Q("R2v").Aide, StringComparison.Ordinal);
        Assert.DoesNotContain("10", p.Q("R2v").Aide, StringComparison.Ordinal);
        Assert.Equal("Avez-vous reçu des salaires en 2031 ?", p.Q("R1").Texte);
    }

    [Fact]
    public void En_couple_les_questions_portes_R1_et_R3_se_posent_au_foyer()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Assert.Equal("Avez-vous reçu des salaires en 2025 ?", p.Q("R1").Texte);
        Assert.Equal("Avez-vous reçu des retraites ou des pensions en 2025 ?", p.Q("R3").Texte);
        vm.Formulaire["Situation"].Texte = "O";
        Assert.Equal("Vous ou votre conjoint ou partenaire avez-vous reçu des salaires en 2025 ?", p.Q("R1").Texte);
        Assert.Equal("Vous ou votre conjoint ou partenaire avez-vous reçu des retraites ou des pensions en 2025 ?", p.Q("R3").Texte);
        vm.Formulaire["Situation"].Texte = "D";
        Assert.Equal("Avez-vous reçu des salaires en 2025 ?", p.Q("R1").Texte);
    }

    [Fact]
    public void Les_types_les_cases_et_les_portes_sont_ceux_de_la_specification()
    {
        var (_, p) = OutilsParcours.Nouveau();
        var attendu = new Dictionary<string, (TypeQuestion Type, string[] Codes, bool Porte)>
        {
            ["F1"] = (TypeQuestion.Choix, ["Situation"], false),
            ["F2"] = (TypeQuestion.Annee, ["0DA"], false),
            ["F3"] = (TypeQuestion.Annee, ["0DB"], false),
            ["F4"] = (TypeQuestion.OuiNon, ["0CF", "0CH"], true),
            ["F4a"] = (TypeQuestion.Entier, ["0CF"], false),
            ["F4b"] = (TypeQuestion.Entier, ["0CH"], false),
            ["F5"] = (TypeQuestion.OuiNon, ["0BT"], false),
            ["R1"] = (TypeQuestion.OuiNon, ["1AJ", "1BJ", "1AK", "1BK"], true),
            ["R1a"] = (TypeQuestion.Montant, ["1AJ"], false),
            ["R1b"] = (TypeQuestion.Montant, ["1BJ"], false),
            ["R2v"] = (TypeQuestion.OuiNon, ["1AK"], true),
            ["R2c"] = (TypeQuestion.OuiNon, ["1BK"], true),
            ["R2a"] = (TypeQuestion.Montant, ["1AK"], false),
            ["R2b"] = (TypeQuestion.Montant, ["1BK"], false),
            ["R3"] = (TypeQuestion.OuiNon, ["1AS", "1BS"], true),
            ["R3a"] = (TypeQuestion.Montant, ["1AS"], false),
            ["R3b"] = (TypeQuestion.Montant, ["1BS"], false),
            ["R4"] = (TypeQuestion.OuiNon, ["2DC", "2TR", "2OP", "2BH", "2CK"], true),
            ["R4a"] = (TypeQuestion.Montant, ["2DC"], false),
            ["R4b"] = (TypeQuestion.Montant, ["2TR"], false),
            ["R4c"] = (TypeQuestion.OuiNon, ["2OP"], false),
            ["R4d"] = (TypeQuestion.Montant, ["2BH"], false),
            ["R4e"] = (TypeQuestion.Montant, ["2CK"], false),
            ["L1"] = (TypeQuestion.OuiNon, ["4BE", "4BA", "4BB", "4BC", "4BD"], true),
            ["L1a"] = (TypeQuestion.OuiNon, ["4BA", "4BB", "4BC"], true),
            ["L1b"] = (TypeQuestion.Montant, ["4BE"], false),
            ["L1c"] = (TypeQuestion.Montant, ["4BA"], false),
            ["L1d"] = (TypeQuestion.Montant, ["4BB"], false),
            ["L1e"] = (TypeQuestion.Montant, ["4BC"], false),
            ["L1f"] = (TypeQuestion.Montant, ["4BD"], false),
            ["M1"] = (TypeQuestion.OuiNon, [], false),
            ["C1"] = (TypeQuestion.OuiNon, ["6NS", "6NT", "6PS", "6PT"], true),
            ["C1a"] = (TypeQuestion.Montant, ["6NS"], false),
            ["C1b"] = (TypeQuestion.Montant, ["6NT"], false),
            ["C1c"] = (TypeQuestion.Montant, ["6PS"], false),
            ["C1d"] = (TypeQuestion.Montant, ["6PT"], false),
            ["D1"] = (TypeQuestion.OuiNon, ["7UD", "7UQ", "7UF"], true),
            ["D1a"] = (TypeQuestion.Montant, ["7UD"], false),
            ["D1b"] = (TypeQuestion.Montant, ["7UQ"], false),
            ["D1c"] = (TypeQuestion.Montant, ["7UF"], false),
            ["D2"] = (TypeQuestion.OuiNon, ["7DB", "7DR"], true),
            ["D2a"] = (TypeQuestion.Montant, ["7DB"], false),
            ["D2b"] = (TypeQuestion.Montant, ["7DR"], false),
            ["D3"] = (TypeQuestion.OuiNon, ["7GA", "7GB", "7GC", "7GE", "7GF", "7GG"], true),
            ["D3a"] = (TypeQuestion.Montant, ["7GA"], false),
            ["D3b"] = (TypeQuestion.Montant, ["7GB"], false),
            ["D3c"] = (TypeQuestion.Montant, ["7GC"], false),
            ["D3d"] = (TypeQuestion.Montant, ["7GE"], false),
            ["D3e"] = (TypeQuestion.Montant, ["7GF"], false),
            ["D3f"] = (TypeQuestion.Montant, ["7GG"], false),
            ["D4"] = (TypeQuestion.OuiNon, ["7EA", "7EC", "7EF", "7EB", "7ED", "7EG"], true),
            ["D4a"] = (TypeQuestion.Entier, ["7EA"], false),
            ["D4b"] = (TypeQuestion.Entier, ["7EC"], false),
            ["D4c"] = (TypeQuestion.Entier, ["7EF"], false),
            ["D4d"] = (TypeQuestion.Entier, ["7EB"], false),
            ["D4e"] = (TypeQuestion.Entier, ["7ED"], false),
            ["D4f"] = (TypeQuestion.Entier, ["7EG"], false),
            ["P1a"] = (TypeQuestion.Montant, ["8HV"], false),
            ["P1b"] = (TypeQuestion.Montant, ["8IV"], false),
            ["P2"] = (TypeQuestion.OuiNon, ["8HW", "8IW", "8HX", "8IX"], true),
            ["P2a"] = (TypeQuestion.Montant, ["8HW"], false),
            ["P2b"] = (TypeQuestion.Montant, ["8IW"], false),
            ["P2c"] = (TypeQuestion.Montant, ["8HX"], false),
            ["P2d"] = (TypeQuestion.Montant, ["8IX"], false),
        };
        Assert.Equal(IdsDansLOrdre.Length, attendu.Count);
        foreach (var (id, (type, codes, porte)) in attendu)
        {
            Assert.Equal(type, p.Q(id).Type);
            Assert.Equal(codes, p.Q(id).Codes.ToArray());
            Assert.Equal(porte, p.Q(id).EstPorte);
        }
    }

    [Fact]
    public void Le_code_de_case_s_affiche_en_petit_entre_parentheses()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Equal("(case 1AJ)", p.Q("R1a").CodesAffiches);
        Assert.Equal("(cases 0CF, 0CH)", p.Q("F4").CodesAffiches);
        Assert.Equal("(case 0DA)", p.Q("F2").CodesAffiches);
        Assert.Equal(string.Empty, p.Q("F1").CodesAffiches);
    }

    [Fact]
    public void Le_choix_de_situation_porte_les_libelles_propres_au_parcours_et_la_vue_experte_garde_les_siens()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Assert.Equal(
            [("C", "Célibataire (y compris en union libre)"), ("M", "Marié(e)"), ("O", "Pacsé(e) (pacte civil de solidarité)"), ("D", "Divorcé(e) ou séparé(e)"), ("V", "Veuf ou veuve")],
            p.Q("F1").Choix.Select(c => (c.Valeur, c.Libelle)).ToArray());
        Assert.Equal(["Célibataire", "Marié(e)", "Pacsé(e)", "Divorcé(e)", "Veuf(ve)"], vm.Formulaire["Situation"].Choix.Select(c => c.Libelle).ToArray());
        Assert.Empty(p.Q("F2").Choix);
    }

    [Fact]
    public void Les_cases_couvertes_sont_celles_de_J29_les_vingt_neuf_cases_de_J30_et_2BH_2CK_de_J31()
    {
        var (_, p) = OutilsParcours.Nouveau();
        var couvertes = p.Questions.SelectMany(q => q.Codes).Distinct(StringComparer.Ordinal).OrderBy(c => c, StringComparer.Ordinal).ToArray();
        string[] j29 = ["Situation", "0DA", "0DB", "0CF", "0CH", "0BT", "1AJ", "1BJ", "1AK", "1BK", "1AS", "1BS", "8HV", "8IV", "8HW", "8IW", "8HX", "8IX"];
        string[] j30 =
        [
            "2DC", "2TR", "2OP", "4BE", "4BA", "4BB", "4BC", "4BD", "6NS", "6NT", "6PS", "6PT", "7UD", "7UQ", "7UF", "7DB", "7DR", "7GA", "7GB", "7GC", "7GE", "7GF", "7GG",
            "7EA", "7EC", "7EF", "7EB", "7ED", "7EG",
        ];
        Assert.Equal(29, j30.Length);
        string[] j31 = ["2BH", "2CK"];
        Assert.Equal(j29.Concat(j30).Concat(j31).OrderBy(c => c, StringComparer.Ordinal).ToArray(), couvertes);
    }

    [Fact]
    public void Les_cases_2BH_et_2CK_sont_couvertes_par_R4d_et_R4e_et_le_renvoi_se_limite_a_2CG_2DF_2CA()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Equal(["2BH"], p.Q("R4d").Codes.ToArray());
        Assert.Equal(["2CK"], p.Q("R4e").Codes.ToArray());
        Assert.DoesNotContain(p.Renvois, r => r.Codes.Contains("2BH") || r.Codes.Contains("2CK"));
        var renvoi = p.Renvois.Single(r => r.Codes.Contains("2CG"));
        Assert.Equal(["2CG", "2DF", "2CA"], renvoi.Codes.ToArray());
        Assert.Equal("Autres revenus de placement déjà soumis aux prélèvements sociaux (notamment contrats d'assurance-vie, revenus d'associés), frais et charges déductibles", renvoi.Theme);
    }

    [Fact]
    public void Chaque_question_porte_son_aide_en_infobulle_et_un_nom_accessible()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.All(p.Questions, q =>
        {
            Assert.False(string.IsNullOrWhiteSpace(q.Texte));
            Assert.False(string.IsNullOrWhiteSpace(q.Aide));
            Assert.Equal(q.Aide, q.Infobulle);
        });
    }
}
