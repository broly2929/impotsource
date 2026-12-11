namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>
/// Aides des champs de saisie du module « Location meublée » (J23c, D45), centralisées ici : aucun texte d'aide n'est écrit dans le XAML. Chaque aide dit à quoi sert le champ, s'il est obligatoire ou facultatif,
/// son effet s'il reste vide et où trouver le chiffre dans les documents d'un comptable. Les textes décrivent le comportement du code actuel (aucune affirmation fiscale nouvelle) ; ils sont publics
/// (constantes) pour que la vue les lie en <c>x:Static</c> (listes et cases, qui ne sont pas des <see cref="ChampLmnp"/>) ; les champs texte les reçoivent à leur création (<see cref="ChampLmnp.Aide"/>).
/// </summary>
public static class AideChampsLmnp
{
    // Option, listes et cases (liées en x:Static).

    /// <summary>Option de traitement des frais d'acquisition, commune à tous les biens.</summary>
    public const string ListeOptionFrais =
        "Choix du traitement des frais d'acquisition (notaire, agence), commun à tous les logements. Il est sans effet si aucun frais n'est saisi. Avec « déduits en charges » et des frais saisis, la date d'acquisition du logement est nécessaire. " +
        "Prenez celui de votre comptable : frais incorporés à la valeur brute des immobilisations, ou déduits en charges l'année de l'achat.";

    /// <summary>Titulaire d'un bien.</summary>
    public const string ListeTitulaire =
        "Déclarant qui perçoit les loyers de ce logement (déclarant 1, déclarant 2 ou personnes à charge). Toujours renseigné (déclarant 1 par défaut). " +
        "Il détermine le titulaire dont la limite de l'article 39 C et la case de la déclaration sont calculées.";

    /// <summary>Nature d'une immobilisation.</summary>
    public const string ListeNatureImmobilisation =
        "Nature de l'élément : terrain, construction, agencements, installations et travaux, ou mobilier et autres immobilisations. Toujours renseignée (construction par défaut). " +
        "Un terrain n'est pas amorti : sa durée devient facultative. Cherchez la nature dans le tableau des immobilisations de votre comptable.";

    /// <summary>Nature d'une charge du bien.</summary>
    public const string ListeNatureCharge =
        "Ligne de la liasse 2033-B où la charge est classée : autres charges externes, impôts et taxes, ou charges financières. Toujours renseignée (autres charges externes par défaut). " +
        "Votre comptable la classe dans son compte de résultat ; à défaut, intérêts d'emprunt en charges financières et taxe foncière en impôts et taxes.";

    /// <summary>Case « comptabilité super simplifiée ».</summary>
    public const string CaseSuperSimplifiee =
        "À cocher si votre comptabilité est tenue en comptabilité super simplifiée (totaux annuels saisis). Facultatif, décoché par défaut. " +
        "Cette case est sans effet sur le calcul (V107) : elle est seulement enregistrée avec la saisie.";

    /// <summary>Case « non loué sur tout l'exercice ».</summary>
    public const string CaseNonLoue =
        "À cocher si le logement n'a été loué aucun jour de l'exercice (location arrêtée avant le 01/01 de l'exercice). Facultatif, décoché par défaut. " +
        "Coché, le logement compte zéro jour loué et sa dotation n'est pas soumise à la limite de l'article 39 C.";

    /// <summary>Case « recettes soumises aux cotisations sociales ».</summary>
    public const string CaseCotisations =
        "À cocher si les recettes de ce titulaire sont soumises aux cotisations sociales (V124). C'est un choix de votre part : aucun critère n'est appliqué automatiquement. Facultatif, décoché par défaut. " +
        "Il détermine les cases de la déclaration où le résultat est reporté (5NM ou 5WE et équivalents, au lieu de 5NA ou 5NY). Voyez avec votre comptable.";

    // Bien.

    /// <summary>Libellé du bien.</summary>
    public const string LibelleBien =
        "Nom de votre choix pour reconnaître le logement (par exemple « Studio rue des Lilas »). Obligatoire. " +
        "Il n'a aucun effet sur le calcul ; il apparaît dans les résultats et dans la trace.";

    /// <summary>Date d'acquisition du bien.</summary>
    public const string DateAcquisition =
        "Date de l'acte d'achat (JJ/MM/AAAA). Facultative : elle n'est pas obligatoire. Elle ne sert que si l'option est « frais déduits en charges » et que des frais d'acquisition sont saisis : " +
        "date dans l'exercice, les frais sont déduits de l'exercice ; date d'une année antérieure, ils ne sont pas déduits ; date vide, le calcul est refusé jusqu'à sa saisie. Dans les autres cas, elle n'a aucun effet.";

    /// <summary>Frais d'acquisition du bien.</summary>
    public const string FraisAcquisition =
        "Frais d'acquisition du logement (notaire, agence), en euros. Facultatif. Pour un achat d'une année antérieure repris d'un comptable, laisser vide : " +
        "s'ils ont été incorporés, ils sont déjà dans la valeur brute des immobilisations ; sinon, ils ont été déduits l'année de l'achat. Leur traitement dépend de l'option choisie en haut de l'onglet ; avec l'option « déduits en charges », la date d'acquisition du logement est alors nécessaire.";

    /// <summary>Début de la période de location.</summary>
    public const string DebutLocation =
        "Premier jour de location du logement dans l'exercice (JJ/MM/AAAA). Facultatif : vide, le logement est considéré comme loué dès le 01/01 de l'exercice. " +
        "À remplir pour un logement mis en location en cours d'année. La date figure sur le premier bail ou la première quittance.";

    /// <summary>Fin de la période de location.</summary>
    public const string FinLocation =
        "Dernier jour de location du logement dans l'exercice (JJ/MM/AAAA). Facultative : vide, le logement est considéré comme loué jusqu'au 31/12. " +
        "À remplir seulement si la location s'arrête définitivement ; la vacance entre deux locataires compte comme louée (V122).";

    /// <summary>Date de cession du bien.</summary>
    public const string DateCession =
        "Date de la vente du logement (JJ/MM/AAAA), si le logement a été cédé dans l'exercice. Facultative : vide, le logement n'est pas cédé. " +
        "Renseignée, la dotation de l'exercice s'arrête la veille de la cession (V128) ; le résultat de cession n'est pas calculé. La date figure sur l'acte de vente.";

    /// <summary>Loyers acquis de l'exercice.</summary>
    public const string Loyers =
        "Loyers acquis de l'exercice pour ce logement, en euros. Facultatif : vide, il compte pour zéro. " +
        "Il figure dans le compte de résultat ou la liasse de votre comptable.";

    /// <summary>Valeur locative de l'occupation privée.</summary>
    public const string ValeurLocative =
        "Valeur locative des périodes où vous occupez vous-même le logement, en euros (V117). Facultative : vide, elle compte pour zéro. " +
        "Elle s'ajoute aux recettes mais n'entre pas dans les loyers acquis de la limite de l'article 39 C. Demandez-la à votre comptable si elle a été retenue.";

    /// <summary>Cumul des amortissements du comptable (contrôle).</summary>
    public const string CumulComptable =
        "Cumul des amortissements pratiqués par votre comptable à la fin de l'exercice précédent, en euros. Facultatif et sans effet sur le calcul : il sert seulement de contrôle, l'écart avec le cumul calculé est affiché dans l'onglet Cumul des amortissements et 2033-C. " +
        "Il figure dans le tableau des immobilisations et amortissements (2033-C) de l'an dernier.";

    // Immobilisation.

    /// <summary>Libellé d'une immobilisation.</summary>
    public const string LibelleImmobilisation =
        "Nom de votre choix pour reconnaître l'immobilisation (par exemple « Gros œuvre » ou « Mobilier »). Obligatoire. " +
        "Il n'a aucun effet sur le calcul ; il apparaît dans les résultats et la trace, et sert de repère dans les cas particuliers.";

    /// <summary>Valeur d'origine d'une immobilisation.</summary>
    public const string ValeurOrigine =
        "Valeur brute de l'immobilisation, en euros : celle du tableau des immobilisations ou du bilan de votre comptable, et non la valeur nette (valeur restante après amortissements). Obligatoire. " +
        "Pour un logement possédé avant sa mise en location, saisir la valeur d'inscription à l'actif (V131).";

    /// <summary>Durée d'amortissement.</summary>
    public const string DureeAmortissement =
        "Durée d'amortissement en années entières. Obligatoire, sauf pour un terrain (non amorti : durée sans objet). Elle figure dans le tableau des immobilisations de votre comptable, en durée ou en taux (durée = 100 ÷ taux). " +
        "À défaut, ouvrez « Je n'ai pas la durée » sous la ligne : l'application la déduit de la valeur brute et d'une dotation annuelle, sans jamais la remplir seule. Aucune valeur par défaut n'est proposée (D43) : le choix de la durée reste le vôtre.";

    /// <summary>Zone « Je n'ai pas la durée » : dotation d'une année pleine (méthode a).</summary>
    public const string DureeDotationAnneePleine =
        "Dotation d'amortissement d'une année pleine de cette immobilisation, en euros. Facultative : elle ne sert qu'à proposer une durée (valeur d'origine ÷ dotation), jamais enregistrée. " +
        "Elle vaut quand une seule immobilisation est amortie sur la ligne des dotations du compte de résultat d'une année entière de location. Ne la combinez pas avec les deux cumuls.";

    /// <summary>Zone « Je n'ai pas la durée » : cumul à la fin de la première des deux années pleines (méthode b).</summary>
    public const string DureeCumulPremiereAnnee =
        "Cumul des amortissements pratiqués à la fin d'une première année pleine, en euros, tel que la ligne d'amortissement du bilan (dotations différées de l'article 39 C comprises). " +
        "Facultatif, jamais enregistré. La toute première année de l'immobilisation est presque toujours partielle : ne la prenez pas.";

    /// <summary>Zone « Je n'ai pas la durée » : cumul à la fin de l'année pleine suivante (méthode b).</summary>
    public const string DureeCumulAnneeSuivante =
        "Cumul des amortissements pratiqués à la fin de l'année pleine suivante, en euros, de la même ligne du bilan. Facultatif, jamais enregistré. " +
        "Cette seconde année doit être une année pleine et non la dernière du plan ; la dotation retenue est ce cumul moins le précédent.";

    /// <summary>Date de mise en service.</summary>
    public const string MiseEnService =
        "Date de mise en service de l'immobilisation (JJ/MM/AAAA). Obligatoire. Saisir la date d'origine, et non le 01/01 de l'exercice : l'application recalcule les amortissements déjà pratiqués. " +
        "C'est la date de mise en service du logement, point de départ de l'amortissement ; elle peut différer de la date d'achat. Demandez-la à votre comptable : l'application ne la devine jamais (BOI-BIC-AMT-20-10 § 120 et 140). " +
        "Elle doit précéder la date de cession du logement (V130).";

    /// <summary>Message du champ « Date de mise en service » laissé vide (J55, D74 partie 2) : dit d'où vient la date, au lieu de « Champ obligatoire. » seul.</summary>
    public const string MessageDateMiseEnServiceObligatoire =
        "Champ obligatoire : date de mise en service du logement, point de départ de l'amortissement ; elle peut différer de la date d'achat. Demandez-la à votre comptable.";

    /// <summary>Date de sortie d'une immobilisation.</summary>
    public const string DateSortie =
        "Date à laquelle l'immobilisation quitte l'actif (mise au rebut, vente d'un meuble, fin d'usage) (JJ/MM/AAAA). Facultative : vide, l'immobilisation est encore à l'actif. " +
        "Renseignée, la dotation s'arrête la veille de la sortie. Elle figure dans le tableau des immobilisations ou dans le registre des sorties de votre comptable.";

    // Charges d'un bien.

    /// <summary>Libellé d'une charge du bien.</summary>
    public const string LibelleCharge =
        "Nom de votre choix pour reconnaître la charge afférente au logement (intérêts d'emprunt, taxe foncière, copropriété…). Obligatoire. " +
        "Il n'a aucun effet sur le calcul ; il apparaît dans la trace. Les charges figurent dans le compte de résultat de votre comptable.";

    /// <summary>Montant d'une charge du bien.</summary>
    public const string MontantCharge =
        "Montant de la charge de l'exercice, en euros. Obligatoire. Les charges du logement réduisent le résultat comptable et fixent, avec les loyers, la limite de déduction des amortissements (article 39 C). " +
        "Le montant figure dans le compte de résultat ou la liasse de votre comptable.";

    // Charges non afférentes d'un titulaire.

    /// <summary>Libellé d'une charge non afférente aux biens.</summary>
    public const string LibelleChargeNonAfferente =
        "Nom de votre choix pour reconnaître la charge de l'activité qui n'est pas rattachée à un logement (comptabilité, honoraires, domiciliation). Obligatoire. " +
        "Il n'a aucun effet sur le calcul ; il apparaît dans la trace.";

    /// <summary>Montant d'une charge non afférente aux biens.</summary>
    public const string MontantChargeNonAfferente =
        "Montant de la charge non afférente aux logements, en euros. Obligatoire. Cette charge est déductible hors de la limite de l'article 39 C. " +
        "Le montant figure dans le compte de résultat ou la liasse de votre comptable (honoraires, frais de comptabilité).";

    // Différés repris.

    /// <summary>Année d'origine d'un stock différé.</summary>
    public const string AnneeOrigineDiffere =
        "Année où l'amortissement a été différé (quatre chiffres, avant l'exercice). Obligatoire. Elle figure dans l'état de suivi des amortissements différés (article 39 C) de votre comptable ; " +
        "elle sert à suivre le stock année par année.";

    /// <summary>Montant d'un stock différé.</summary>
    public const string MontantDiffere =
        "Montant d'amortissement différé encore disponible pour cette année d'origine, en euros. Obligatoire. Reprenez le stock de votre comptable tel quel, année par année : " +
        "il figure dans l'état de suivi des amortissements différés (article 39 C). Le stock repris d'un logement ne peut pas dépasser son cumul d'amortissements au début de l'exercice.";

    // Déficits.

    /// <summary>Déficit antérieur 5GA à 5GJ.</summary>
    public const string Deficit =
        "Déficit des années passées restant à imputer (cases 5GA à 5GJ de la déclaration), en euros entiers. Facultatif : vide, aucun déficit n'est repris pour cette année d'origine. " +
        "Les montants figurent dans votre dernière déclaration ou l'avis de votre comptable.";
}
