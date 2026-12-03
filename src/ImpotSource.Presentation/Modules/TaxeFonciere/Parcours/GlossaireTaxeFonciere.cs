using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;

/// <summary>
/// Glossaire du parcours « Taxe foncière » (D50, J31) : les vingt-quatre entrées du rapport du verificateur-fiscal du 2026-12-03 (§ D), mot pour mot, chacune avec sa source admise (CGI, BOFiP, code de la sécurité
/// sociale, brochure pratique IR) ; « Revenu fiscal de référence », « Nombre de parts » et « Seuil de mise en recouvrement » sont les entrées communes aux deux parcours (<see cref="GlossaireCommun"/>), une seule définition
/// par terme. Le terme « Abattement » est évité dans les textes de la taxe foncière.
/// </summary>
internal static class GlossaireTaxeFonciere
{
    /// <summary>Date de vérification de toutes les entrées (verificateur-fiscal), constante unique.</summary>
    internal const string DateVerification = "2026-12-03";

    internal static Glossaire Construire() => new(
        [
            new(
                Terme: "Propriétés bâties",
                MotSimple: "Constructions",
                Explication: "Constructions situées en France, notamment les installations destinées à abriter des personnes ou des biens, et les sols des bâtiments : la taxe foncière sur les propriétés bâties porte sur elles. Les terrains non construits (propriétés non bâties) relèvent d'une autre taxe foncière, que ImpotSource ne calcule pas.",
                Source: "CGI art. 1380 (version en vigueur depuis le 1979-07-01) ; CGI art. 1381, 1° et 4° ; CGI art. 1393, 1er al."),
            new(
                Terme: "Base nette d'imposition",
                MotSimple: "Montant sur lequel s'applique le taux",
                Explication: "Montant auquel le taux d'une collectivité est appliqué pour calculer sa part de taxe foncière, arrondi à l'euro le plus proche. C'est en principe le revenu net cadastral du bien ; il peut être plus faible pour une collectivité qui applique une réduction spéciale de base.",
                Source: "BOI-IF-TFB-30-20121210 § 1 ; CGI art. 1657, 1 ; BOI-IF-TFB-20-20121210 § 20"),
            new(
                Terme: "Cotisation (taxe foncière)",
                MotSimple: "Montant de taxe d'une ligne de l'avis",
                Explication: "Montant de taxe dû pour une collectivité ou une taxe : sa base nette, arrondie à l'euro, multipliée par son taux. Les frais de gestion perçus par l'État s'y ajoutent.",
                Source: "BOI-IF-TFB-30-20121210 § 1 ; CGI art. 1641 ; BOI-IF-AUT-40-20211220 § 1"),
            new(
                Terme: "Revenu net cadastral (revenu cadastral)",
                MotSimple: "Base de la taxe foncière du bien",
                Explication: "Valeur locative cadastrale du bien, diminuée d'une déduction fixée par la loi pour tenir compte des frais de gestion, d'assurance, d'amortissement, d'entretien et de réparation. Il sert de base à la taxe foncière et à la taxe d'enlèvement des ordures ménagères.",
                Source: "CGI art. 1388 ; BOI-IF-TFB-30-20121210 § 10 ; CGI art. 1522, I ; BOI-IF-TFB-10-55-30-20230627 § 20"),
            new(
                Terme: "Valeur locative cadastrale",
                MotSimple: "Valeur de référence du bien pour les impôts locaux",
                Explication: "Valeur du bien déterminée selon les règles d'évaluation du code général des impôts et mise à jour périodiquement. Elle sert de base commune aux impôts locaux dus pour ce bien, par le propriétaire (taxe foncière) ou par l'occupant.",
                Source: "CGI art. 1388 ; BOI-IF-TFB-20-20121210 § 1 et 10"),
            new(
                Terme: "Taux d'imposition",
                MotSimple: "Pourcentage appliqué à la base",
                Explication: "Pourcentage appliqué à la base nette pour obtenir la part de taxe d'une collectivité. La commune et l'intercommunalité votent leur taux chaque année ; d'autres organismes suivent des règles propres.",
                Source: "BOI-IF-TFB-30-20121210 § 1 ; BOI-IF-COLOC-20-20220421 § 1 ; BOI-IF-AUT-70-20240619"),
            new(
                Terme: "Commune",
                MotSimple: "Votre commune",
                Explication: "Collectivité qui vote chaque année le taux de sa taxe foncière sur les propriétés bâties ; la cotisation est perçue à son profit.",
                Source: "BOI-IF-COLOC-20-20220421 § 1 ; BOI-IF-TFB-10-55-20230627 § 10"),
            new(
                Terme: "Établissement public de coopération intercommunale à fiscalité propre",
                MotSimple: "Intercommunalité",
                Explication: "Regroupement de communes qui vote chaque année son propre taux de taxe foncière ; sa cotisation s'ajoute à celle de la commune.",
                Source: "BOI-IF-COLOC-20-20220421 § 1 ; BOI-IF-COLOC-20210707 § 1 ; BOI-IF-TFB-10-55-20230627 § 10"),
            new(
                Terme: "Syndicat de communes",
                MotSimple: "Groupement de communes sans fiscalité propre",
                Explication: "Établissement public de coopération intercommunale sans fiscalité propre ; une imposition peut être perçue à son profit, en plus de la taxe foncière.",
                Source: "BOI-IF-AUT-40-20211220 § 20 ; BOI-IF-TFB-10-55-20230627 § 10"),
            new(
                Terme: "Taxe d'enlèvement des ordures ménagères (TEOM)",
                MotSimple: "Taxe des ordures ménagères",
                Explication: "Taxe instituée par la commune ou le groupement qui assure la collecte des déchets des ménages, pour financer ce service. Elle est calculée sur le revenu net cadastral et peut comporter une part liée à la quantité de déchets (part incitative). Les exonérations liées à la situation de la personne ne la concernent pas.",
                Source: "BOI-IF-AUT-90-10-20240703 § 1 et 20 ; CGI art. 1522, I ; BOI-IF-TFB-10-55-20230627 § 20"),
            new(
                Terme: "Part incitative",
                MotSimple: "Part liée à la quantité de déchets",
                Explication: "Part variable de la taxe d'enlèvement des ordures ménagères, instituée par la collectivité pour tenir compte de la quantité de déchets produits ; elle fait partie de la taxe.",
                Source: "BOI-IF-AUT-90-10-20240703 § 20"),
            new(
                Terme: "Frais de gestion de la fiscalité directe locale",
                MotSimple: "Frais perçus par l'État",
                Explication: "Pourcentage du montant de certaines taxes, perçu par l'État en contrepartie des frais d'assiette et de recouvrement, et des dégrèvements et sommes non recouvrées (non-valeurs) qu'il prend en charge. Le pourcentage dépend de la taxe.",
                Source: "CGI art. 1641 ; BOI-IF-AUT-40-20211220 § 1, 10 et 20"),
            new(
                Terme: "Taxe spéciale d'équipement",
                MotSimple: "Taxe d'un établissement public foncier",
                Explication: "Taxe perçue en plus des taxes foncières au profit de certains établissements publics, notamment fonciers, pour financer leurs acquisitions et leurs interventions.",
                Source: "BOI-IF-AUT-70-20240619 § 1 et 10 ; CGI art. 1607 bis ; BOI-IF-TFB-10-55-20230627 § 10"),
            new(
                Terme: "Taxe pour la gestion des milieux aquatiques et la prévention des inondations (GEMAPI)",
                MotSimple: "Taxe pour les milieux aquatiques et les inondations",
                Explication: "Taxe que peuvent instituer les communes qui exercent cette compétence, pour la financer. Son produit est réparti entre les redevables des taxes foncières, de la taxe d'habitation sur les résidences secondaires et de la cotisation foncière des entreprises.",
                Source: "CGI art. 1530 bis, I (1er al.) et III ; BOI-IF-TFB-10-55-20230627 § 10"),
            new(
                Terme: "Taxe additionnelle spéciale annuelle d'Île-de-France",
                MotSimple: "Taxe de la région Île-de-France",
                Explication: "Taxe perçue au profit de la région d'Île-de-France pour financer des investissements en faveur des transports en commun ; elle s'ajoute notamment à la taxe foncière sur les propriétés bâties.",
                Source: "CGI art. 1599 quater D ; BOI-IF-TFB-10-55-20230627 § 10"),
            new(
                Terme: "Taxe d'habitation sur les résidences secondaires",
                MotSimple: "Taxe d'habitation des logements secondaires",
                Explication: "Taxe due pour les locaux meublés destinés à l'habitation autre que principale, comme une résidence secondaire. Elle est distincte de la taxe foncière et n'est pas prise en compte par ImpotSource.",
                Source: "CGI art. 1407, I, 1er al. (version en vigueur depuis le 2026-02-21)"),
            new(
                Terme: "Exonération",
                MotSimple: "Taxe non due",
                Explication: "Le fait de ne pas devoir une taxe, en tout ou en partie, parce que la loi le prévoit. Pour la taxe foncière, les exonérations liées à la situation de la personne portent sur les parts de la commune, de l'intercommunalité, des syndicats et des taxes qui s'y ajoutent, frais compris, jamais sur la taxe d'enlèvement des ordures ménagères.",
                Source: "BOI-IF-TFB-10-55-20230627 § 1, 10 et 20"),
            new(
                Terme: "Maintien d'une exonération",
                MotSimple: "Exonération conservée après sa perte",
                Explication: "Après la perte d'une exonération liée à certaines allocations ou à l'âge, l'exonération est conservée les premières années, puis la base de la taxe est réduite de façon dégressive, avant le retour à l'imposition normale. Les durées et les fractions sont fixées par la loi ; cette réduction ne porte pas sur la taxe d'enlèvement des ordures ménagères.",
                Source: "CGI art. 1390, II et 1391, II ; BOI-IF-TFB-10-55-30-20230627 § 1, 20 et 40"),
            new(
                Terme: "Dégrèvement",
                MotSimple: "Réduction de la taxe",
                Explication: "Somme retirée d'une cotisation de taxe foncière par l'administration, d'office ou à la demande du contribuable. Un dégrèvement d'office d'un montant fixe équivaut à une exonération partielle, ou totale si la cotisation est plus faible que ce montant.",
                Source: "BOI-IF-TFB-10-55-20230627 § 1 (remarque 2) ; BOI-IF-TFB-10-55-40-20230627 § 1 et 80 ; BOI-IF-TFB-50-40-20120912 § 1"),
            GlossaireCommun.RevenuFiscalDeReference,
            GlossaireCommun.NombreDeParts,
            GlossaireCommun.HabitationPrincipale,
            GlossaireCommun.Pacs,
            new(
                Terme: "Usufruitier",
                MotSimple: "Titulaire de l'usufruit d'un bien",
                Explication: "Personne qui détient l'usufruit d'un bien, la propriété étant alors partagée (démembrée) avec un nu-propriétaire. Quand un immeuble est grevé d'usufruit, la taxe foncière est établie au nom de l'usufruitier.",
                Source: "CGI art. 1400, I et II (version en vigueur depuis le 2017-03-02) ; BOI-IF-TFB-10-55-40-20230627 § 30 ; BOI-RPPM-PVBMI-10-10-10-20250410 § 190"),
            new(
                Terme: "Indivision",
                MotSimple: "Bien possédé à plusieurs",
                Explication: "Situation d'un immeuble qui appartient à plusieurs copropriétaires indivis. La taxe foncière est établie au nom des indivisaires ; une exonération liée à la situation de l'un d'eux ne lui est accordée que dans la limite de sa part de la taxe (quote-part), s'il dispose lui-même d'un logement dans l'immeuble.",
                Source: "BOI-IF-TFB-10-55-40-20230627 § 50 ; BOI-IF-TFB-10-55-10-20230627 § 130"),
            new(
                Terme: "Quote-part",
                MotSimple: "Votre part d'un bien possédé à plusieurs",
                Explication: "En indivision, part de la taxe qui revient à chacun des propriétaires. Une exonération liée à la situation d'un seul d'entre eux ne lui est accordée que dans la limite de sa quote-part, s'il dispose lui-même d'un logement dans l'immeuble.",
                Source: "BOI-IF-TFB-10-55-10-20230627 § 130 ; BOI-IF-TFB-10-55-30-20230627 § 30"),
            new(
                Terme: "Bien commun (bien de communauté)",
                MotSimple: "Bien du couple ou bien propre d'un époux",
                Explication: "Pour les exonérations et le dégrèvement liés à la situation de la personne, le logement doit être un bien de communauté du couple, ou un bien propre de l'époux ou du partenaire de Pacs qui remplit les conditions. Le bien propre de l'autre n'y ouvre pas droit.",
                Source: "BOI-IF-TFB-10-55-10-20230627 § 50 ; BOI-IF-TFB-10-55-40-20230627 § 30"),
            new(
                Terme: "Allocation de solidarité aux personnes âgées (ASPA)",
                MotSimple: "Minimum vieillesse",
                Explication: "Allocation prévue par le code de la sécurité sociale pour les personnes qui ont atteint un âge minimum et résident de façon stable et régulière en métropole ou dans certaines collectivités d'outre-mer, dans les conditions de ce code. Ses titulaires, comme ceux qui perçoivent encore l'ancienne allocation supplémentaire du minimum vieillesse, sont exonérés de taxe foncière pour leur habitation principale.",
                Source: "Code de la sécurité sociale, art. L. 815-1, 1er al. ; CGI art. 1390, I ; BOI-IF-TFB-10-55-10-20230627 § 30"),
            new(
                Terme: "Allocation supplémentaire d'invalidité (ASI)",
                MotSimple: "Complément d'une pension d'invalidité ou de vieillesse",
                Explication: "Allocation que peut recevoir, quel que soit son âge, une personne titulaire d'une pension ou d'une rente d'invalidité ou de vieillesse d'un régime de sécurité sociale, pour atteindre un niveau minimal de ressources fixé par décret. Ses titulaires sont exonérés de taxe foncière pour leur habitation principale.",
                Source: "Code de la sécurité sociale, art. L. 815-24, 1er al. ; CGI art. 1390, I"),
            new(
                Terme: "Allocation aux adultes handicapés (AAH)",
                MotSimple: "Allocation des adultes handicapés",
                Explication: "Allocation versée, dans les conditions du code de la sécurité sociale, à une personne dont l'incapacité permanente atteint au moins un taux fixé par décret et qui a dépassé l'âge prévu par ce code. D'après la doctrine administrative, ses titulaires sont exonérés de taxe foncière pour leur habitation principale si leur revenu fiscal de référence ne dépasse pas une limite fixée par la loi ; aucune base légale de cette extension n'a été trouvée sur Légifrance.",
                Source: "Code de la sécurité sociale, art. L. 821-1, 1er al. ; BOI-IF-TFB-10-55-10-20230627 § 10 et 40 ; D49"),
            new(
                Terme: "Plafonnement en fonction du revenu",
                MotSimple: "Limite de la taxe selon les revenus",
                Explication: "Dégrèvement de la part de la taxe foncière de l'habitation principale qui dépasse une fraction des revenus fixée par la loi, pour les foyers dont le revenu ne dépasse pas un plafond. Il n'est pas accordé d'office. ImpotSource ne le calcule pas.",
                Source: "CGI art. 1391 B ter ; BOI-IF-TFB-50-40-20120912 § 1 ; BOI-IF-TFB-10-55-20230627 § 1 (remarque 1)"),
            GlossaireCommun.SeuilMiseEnRecouvrement,
            GlossaireCommun.Bofip,
        ],
        DateVerification);
}
