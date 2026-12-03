using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Lmnp.Parcours;

/// <summary>
/// Glossaire du parcours « Location meublée » (D50, J32 et J33) : quarante-sept entrées, mot pour mot, vérifiées le 2026-12-03 par le verificateur-fiscal (rapports de J32 et de J33). Les entrées partagées avec les parcours
/// de l'IR et de la taxe foncière sont communes (<see cref="GlossaireCommun"/>) : une seule définition par terme. Chaque entrée porte sa source admise.
/// </summary>
internal static class GlossaireLmnp
{
    /// <summary>Date de vérification de toutes les entrées (verificateur-fiscal), constante unique.</summary>
    internal const string DateVerification = "2026-12-03";

    internal static Glossaire Construire() => new(
        [
            GlossaireCommun.LocationMeublee,
            new(
                Terme: "Recettes",
                MotSimple: "Loyers, charges comprises",
                Explication: "Sommes reçues pour la location, y compris les charges payées par le locataire. Au régime simplifié, on déclare les sommes encaissées dans l'année ; au régime réel, on retient les loyers dus pour l'année, même payés plus tard.",
                Source: "Brochure pratique IR 2026, p. 173 et 174 ; CGI art. 38, 2 bis ; BOI-BIC-AMT-20-40-10-20-20170301 § 50"),
            GlossaireCommun.MicroBic,
            new(
                Terme: "Abattement forfaitaire (micro-BIC)",
                MotSimple: "Somme retirée pour les charges",
                Explication: "Part des recettes retirée automatiquement au régime simplifié pour tenir compte des charges, à un taux fixé par la loi selon le type de location, avec un minimum. Les charges réelles ne sont pas déduites en plus.",
                Source: "CGI art. 50-0, 1 (6e al. pour le minimum) ; brochure pratique IR 2026, p. 174"),
            GlossaireCommun.RegimeReel,
            new(
                Terme: "Meublé de tourisme classé",
                MotSimple: "Location de vacances classée",
                Explication: "Logement meublé à l'usage exclusif du locataire, loué à une clientèle de passage qui n'y élit pas domicile, pour un séjour à la journée, à la semaine ou au mois, et qui a obtenu un classement officiel.",
                Source: "BOI-BIC-CHAMP-40-20-20260819 § 55 ; brochure pratique IR 2026, p. 174"),
            new(
                Terme: "Meublé de tourisme non classé",
                MotSimple: "Location de vacances sans classement",
                Explication: "Meublé de tourisme qui n'a pas obtenu de classement officiel. Il suit ses propres plafond et abattement au régime simplifié.",
                Source: "BOI-BIC-CHAMP-40-20-20260819 § 55 ; brochure pratique IR 2026, p. 174"),
            new(
                Terme: "Chambre d'hôtes",
                MotSimple: "Chambre louée chez l'habitant",
                Explication: "Chambre meublée chez l'habitant, louée à des touristes pour une ou plusieurs nuits, avec des prestations. Des recettes faibles, sous une limite fixée par la loi, ne se déclarent pas.",
                Source: "BOI-BIC-CHAMP-40-20-20260819 § 55 et 170 ; brochure pratique IR 2026, p. 173"),
            new(
                Terme: "Autres locations meublées",
                MotSimple: "Location meublée de longue durée",
                Explication: "Locations meublées qui ne sont ni des meublés de tourisme ni des chambres d'hôtes, notamment les locations de longue durée.",
                Source: "BOI-BIC-CHAMP-40-20-20260819 § 55 ; brochure pratique IR 2026, p. 174"),
            GlossaireCommun.RevenusSoumisAuxCotisations,
            new(
                Terme: "Bénéfice",
                MotSimple: "Résultat positif",
                Explication: "Résultat de l'année quand les loyers dépassent les charges et l'amortissement déduits. Il entre dans le revenu du foyer soumis à l'impôt sur le revenu.",
                Source: "CGI art. 38, 1 ; brochure pratique IR 2026, p. 175 (cases 5NA, 5OA, 5PA)"),
            GlossaireCommun.DeficitLmnp,
            new(
                Terme: "Déficits des années antérieures non encore déduits",
                MotSimple: "Déficits passés pas encore utilisés",
                Explication: "Déficits de location meublée non professionnelle des années précédentes, déclarés année par année dans des cases distinctes. Ils se déduisent des bénéfices de même nature ; ImpotSource les utilise des plus anciens aux plus récents, ordre que le texte ne fixe pas. Au-delà de la durée fixée par la loi, le solde est perdu.",
                Source: "CGI art. 156, I, 1° ter ; brochure pratique IR 2026, p. 174 et 175"),
            new(
                Terme: "Amortissement",
                MotSimple: "Part du prix déduite chaque année",
                Explication: "Façon de déduire le coût d'un bien durable petit à petit, sur sa durée d'utilisation : la part d'une année s'obtient en divisant le prix de revient par la durée. La première année, elle est réduite au nombre de jours écoulés depuis la mise en service.",
                Source: "CGI art. 39, 1, 2° ; BOI-BIC-AMT-20-10-20120912 § 190 et 240"),
            new(
                Terme: "Dotation aux amortissements",
                MotSimple: "Amortissement de l'année",
                Explication: "Montant de l'amortissement calculé pour l'année, tous éléments réunis, avant la limite de déduction.",
                Source: "BOI-BIC-AMT-20-10-20120912 § 190"),
            new(
                Terme: "Durée d'amortissement",
                MotSimple: "Nombre d'années de déduction",
                Explication: "En principe, durée réelle d'utilisation de l'élément amorti ; au plan fiscal, l'amortissement déduit est limité à celui qu'admettent les usages. Le code général des impôts ne fixe aucune durée chiffrée pour un logement ou des meubles ; ImpotSource n'en propose aucune.",
                Source: "BOI-BIC-AMT-10-40-20170104 § 1"),
            new(
                Terme: "Composant",
                MotSimple: "Partie du logement amortie à part",
                Explication: "Élément principal d'un bien dont la durée réelle d'utilisation diffère de celle du bien et qui doit être remplacé pendant cette durée : il est inscrit séparément au bilan et a son propre plan d'amortissement ; le reste du bien (la structure) est amorti à part.",
                Source: "CGI ann. II art. 15 bis, I et II (version en vigueur depuis le 2005-11-25) ; BOI-BIC-AMT-10-30-20-20130923 § 70"),
            new(
                Terme: "Immobilisation",
                MotSimple: "Bien durable inscrit au bilan",
                Explication: "Bien utilisé pendant un an ou plus, comme le logement, les meubles ou des travaux qui prolongent sa durée d'utilisation ou augmentent sa valeur : son coût ne se déduit pas en une fois, il s'amortit. Le terrain ne s'amortit pas.",
                Source: "BOI-BIC-CHG-20-10-10-20141013 § 60 ; BOI-BIC-CHG-20-20-20-20120912 § 10, 60 et 140 ; BOI-BIC-CHAMP-40-20-20260819 § 58"),
            new(
                Terme: "Valeur d'origine (valeur brute)",
                MotSimple: "Prix de revient",
                Explication: "Valeur d'inscription d'une immobilisation au bilan : pour un bien acheté, son coût d'acquisition, frais d'achat compris s'ils sont ajoutés au prix ; c'est le montant avant amortissements. Pour un bien possédé avant sa location, c'est sa valeur réelle à la date de son inscription au bilan.",
                Source: "CGI ann. III art. 38 quinquies, 1, a ; BOI-BIC-AMT-10-30-30-10-20140908 § 50, 180 et 500"),
            new(
                Terme: "Valeur nette comptable",
                MotSimple: "Valeur après amortissements",
                Explication: "Valeur d'un élément au bilan après déduction des amortissements déjà pratiqués : sa valeur brute moins ces amortissements. ImpotSource demande la valeur brute, jamais la valeur nette.",
                Source: "BOI-BIC-CHG-20-20-20-20120912 § 150"),
            new(
                Terme: "Terrain",
                MotSimple: "Sol, jamais amorti",
                Explication: "Partie de la valeur du bien qui correspond au sol. Elle ne se déprécie pas et n'est pas amortie ; le loueur la sépare lui-même de la construction, sous sa responsabilité.",
                Source: "BOI-BIC-CHAMP-40-20-20260819 § 58"),
            new(
                Terme: "Mise en service",
                MotSimple: "Date où le bien est prêt à servir",
                Explication: "Point de départ de l'amortissement d'un élément : le jour de sa mise en service effective, qui n'est pas forcément la date d'achat.",
                Source: "BOI-BIC-AMT-20-10-20120912 § 120"),
            new(
                Terme: "Amortissement différé",
                MotSimple: "Amortissement mis de côté (reporté)",
                Explication: "Part de l'amortissement de l'année qui dépasse la limite de déduction : elle n'est pas perdue et se déduit les années suivantes dans la même limite, sans délai fixé par le texte. Elle ne devient jamais un déficit.",
                Source: "CGI art. 39 C, II ; BOI-BIC-AMT-20-40-10-20-20170301 § 50 et 60 ; BOI-BIC-AMT-20-40-10-30-20120912 § 1 et 10"),
            new(
                Terme: "Limite de déduction de l'amortissement",
                MotSimple: "Plafond de l'amortissement déduit",
                Explication: "Pour un logement loué meublé par un particulier, l'amortissement déduit dans l'année ne peut pas dépasser les loyers diminués des autres charges des logements. Les charges sans lien avec un logement n'entrent pas dans ce calcul ; pour plusieurs logements d'une même personne, la limite est globale.",
                Source: "CGI art. 39 C, II ; BOI-BIC-CHAMP-40-20-20260819 § 57 ; BOI-BIC-AMT-20-40-10-20-20170301 § 50, 60, 70 et 100"),
            new(
                Terme: "Charges afférentes au logement",
                MotSimple: "Dépenses du logement",
                Explication: "Dépenses supportées pour louer ou conserver le logement : gestion, entretien, réparation, assurance, charges des emprunts, taxes foncières. Elles se déduisent des loyers et réduisent la limite de l'amortissement.",
                Source: "BOI-BIC-AMT-20-40-10-20-20170301 § 60 ; CGI art. 39, 1"),
            new(
                Terme: "Charges non afférentes",
                MotSimple: "Frais de l'activité sans lien avec un logement",
                Explication: "Dépenses liées à l'activité de location, mais pas à un logement précis : comptabilité, honoraires juridiques, domiciliation. Elles réduisent le résultat, mais pas la limite de l'amortissement.",
                Source: "BOI-BIC-AMT-20-40-10-20-20170301 § 70"),
            new(
                Terme: "Charges financières",
                MotSimple: "Frais d'emprunt",
                Explication: "Charges liées aux sommes empruntées, principalement les intérêts. Elles se déduisent des loyers comme les autres charges du logement.",
                Source: "BOI-BIC-CHG-50-20160106 § 1 ; BOI-BIC-AMT-20-40-10-20-20170301 § 60"),
            new(
                Terme: "Dépenses d'entretien et de réparation",
                MotSimple: "Travaux déductibles",
                Explication: "Dépenses qui ont pour seul objet de maintenir un bien en état : elles se déduisent l'année où elles sont faites. Celles qui prolongent sa durée d'utilisation ou augmentent sa valeur s'amortissent.",
                Source: "BOI-BIC-CHG-20-20-20-20120912 § 60 et 140"),
            new(
                Terme: "Frais d'acquisition",
                MotSimple: "Frais d'achat",
                Explication: "Droits de mutation, honoraires ou commissions et frais d'acte liés à l'achat. Au choix, fait une fois pour tous les biens et irrévocable, ils s'ajoutent au prix et s'amortissent avec lui, ou se déduisent en une fois.",
                Source: "CGI ann. III art. 38 quinquies, 1, a ; BOI-BIC-AMT-10-30-30-10-20140908 § 50"),
            new(
                Terme: "Bilan",
                MotSimple: "Tableau de ce que possède l'activité",
                Explication: "Document comptable du régime réel, à l'actif duquel sont inscrits les biens loués, avec leur valeur brute et les amortissements pratiqués.",
                Source: "BOI-BIC-CHAMP-40-20-20260819 § 56"),
            new(
                Terme: "Compte de résultat",
                MotSimple: "Tableau des loyers et des charges de l'année",
                Explication: "Document comptable du régime réel qui réunit les produits et les charges de l'année ; leur différence donne le bénéfice ou le déficit. Dans ImpotSource, la ligne où une charge est rangée ne change pas le calcul.",
                Source: "BOI-BIC-CHAMP-40-20-20260819 § 56"),
            new(
                Terme: "Cumul des amortissements",
                MotSimple: "Total déjà amorti",
                Explication: "Total des amortissements pratiqués depuis la mise en service, à une date donnée. ImpotSource le recalcule ; celui du comptable sert de contrôle.",
                Source: "CGI art. 39 B (version en vigueur depuis le 2003-12-31, vérifiée le 2026-12-03) ; BOI-BIC-AMT-20-10-20120912 § 190"),
            new(
                Terme: "Cession",
                MotSimple: "Vente du logement",
                Explication: "Vente d'un bien. Pour un loueur en meublé non professionnel, la plus-value de vente du logement suit le régime des particuliers et celle des autres éléments, comme les meubles, le régime des entreprises ; ImpotSource ne calcule ni l'une ni l'autre. ImpotSource calcule l'amortissement de l'année jusqu'à la date de vente.",
                Source: "BOI-BIC-CHAMP-40-20-20260819 § 270 et 280 ; brochure pratique IR 2026, p. 174 ; BOI-BIC-AMT-20-10-20120912 § 250"),
            GlossaireCommun.PlusValue,
            new(
                Terme: "Résultat fiscal",
                MotSimple: "Résultat déclaré",
                Explication: "Résultat de l'année après les corrections fiscales, notamment l'ajout de l'amortissement mis de côté, arrondi à l'euro : c'est le montant reporté sur la déclaration.",
                Source: "CGI art. 39 C, II ; brochure pratique IR 2026, p. 175"),
            new(
                Terme: "Titulaire",
                MotSimple: "Personne qui déclare les loyers",
                Explication: "Personne du foyer dans les cases de laquelle le résultat est déclaré : déclarant 1, déclarant 2 ou personne à charge.",
                Source: "Brochure pratique IR 2026, p. 175 (colonnes de la figure 8)"),
            new(
                Terme: "Occupation privée",
                MotSimple: "Périodes où vous occupez vous-même le logement",
                Explication: "Quand le loueur utilise lui-même le logement, la valeur locative réelle de ces périodes entre dans les produits du résultat.",
                Source: "BOI-BIC-CHAMP-40-20-20260819 § 59"),
            new(
                Terme: "Comptabilité super simplifiée",
                MotSimple: "Comptes simplifiés tenus au fil des encaissements et des paiements",
                Explication: "Comptabilité qui n'enregistre au jour le jour que les encaissements et les paiements, les créances et les dettes étant constatées à la clôture de l'exercice. Elle est ouverte aux exploitants individuels du régime simplifié ; dans ImpotSource, elle est sans effet sur le calcul.",
                Source: "CGI art. 302 septies A ter A, 1 (version en vigueur depuis le 2012-05-07, vérifiée le 2026-12-03)"),
            GlossaireCommun.LoueurNonProfessionnel,
            new(
                Terme: "Loueur en meublé professionnel",
                MotSimple: "Loueur dont la location est professionnelle",
                Explication: "Loueur qui remplit ces deux conditions ; ce régime n'est pas pris en charge par ImpotSource.",
                Source: "CGI art. 155, IV, 2 ; brochure pratique IR 2026, p. 173"),
            GlossaireCommun.Pacs,
            GlossaireCommun.HabitationPrincipale,
            GlossaireCommun.Bofip,
            GlossaireCommun.CreditDImpot,
            new(
                Terme: "Assiette (des prélèvements sociaux)",
                MotSimple: "Montant sur lequel les contributions sont calculées",
                Explication: "Montant auquel s'appliquent les taux d'une contribution. Pour les prélèvements sociaux sur les revenus du patrimoine, c'est en principe le montant net retenu pour l'impôt sur le revenu.",
                Source: "Code de la sécurité sociale, art. L136-6, I, 1er al. (version en vigueur depuis le 2025-02-16)"),
            GlossaireCommun.ImpotSurLeRevenuNet,
            GlossaireCommun.PrelevementsSociaux,
        ],
        DateVerification);
}
