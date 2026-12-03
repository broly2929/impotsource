namespace ImpotSource.Presentation.Parcours;

/// <summary>Type d'une question du parcours (J29, D50) : la vue choisit un contrôle par type.</summary>
public enum TypeQuestion
{
    /// <summary>Choix parmi des valeurs proposées (situation de famille).</summary>
    Choix,

    /// <summary>Réponse « oui » ou « non » (question « porte » ou case cochée).</summary>
    OuiNon,

    /// <summary>Montant en euros.</summary>
    Montant,

    /// <summary>Année (de naissance).</summary>
    Annee,

    /// <summary>Nombre entier (enfants).</summary>
    Entier,

    /// <summary>Date complète « jj/mm/aaaa » (J31) : le texte est recopié, le champ du module est seul juge de sa validité.</summary>
    Date,

    /// <summary>Taux en pourcentage avec sa virgule et toutes ses décimales (J31).</summary>
    Taux,

    /// <summary>Nombre de parts, avec sa virgule si besoin (J31).</summary>
    Parts,

    /// <summary>Pourcentage d'une part, avec sa virgule si besoin (J31).</summary>
    Pourcentage,

    /// <summary>Texte libre, par exemple le nom d'un logement ou d'une charge (J32) : le texte est recopié, le champ du module est seul juge de sa validité.</summary>
    Texte,
}

/// <summary>
/// Transformation admise entre la réponse et la ou les cases (D50) : aucune transformation arithmétique ; la correspondance est une table déclarative, lisible en revue.
/// </summary>
public enum TransformationReponse
{
    /// <summary>Le texte de la réponse est recopié tel quel dans la case.</summary>
    Recopie,

    /// <summary>Choix d'une valeur parmi des codes (« C », « M »…) : le code est écrit dans la case.</summary>
    ChoixParmiCodes,

    /// <summary>Case cochée : « oui » écrit « oui », « non » vide la case.</summary>
    CaseCochee,

    /// <summary>Question « porte » : état déduit des cases (oui si l'une est remplie) ; « oui » sans case est un état de session, jamais enregistré.</summary>
    Porte,

    /// <summary>
    /// Question sans case écrite (J30) : l'état « oui » est déduit de cases lues seulement (n'importe laquelle remplie), « non » ou « oui » sans case est un état de session ; elle n'écrit ni n'efface
    /// jamais rien, et les cases lues restent affichées en lecture seule.
    /// </summary>
    EtatDeduit,
}
