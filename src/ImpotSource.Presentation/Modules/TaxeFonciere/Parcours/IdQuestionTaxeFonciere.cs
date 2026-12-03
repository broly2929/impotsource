namespace ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;

/// <summary>Identifiants des sections du parcours « Taxe foncière » (D50, J31), dans l'ordre d'affichage.</summary>
public enum IdSectionTaxeFonciere
{
    /// <summary>« Lire votre avis de taxe foncière » : T1 à T11.</summary>
    Avis,

    /// <summary>« Votre situation » : S1 à S7b (facultative).</summary>
    Situation,
}

/// <summary>
/// Identifiants des questions du parcours « Taxe foncière » (rapport du verificateur-fiscal du 2026-12-03, § A et § B), dans l'ordre d'affichage. T6 à T10 (autres lignes) précèdent T11 (frais et totaux) parce que les
/// questions de frais T11b à T11d dépendent des réponses T5, T7, T8 et T10. S6 (maintien) n'est pas une question : il reste dans la vue experte.
/// </summary>
public enum IdQuestionTaxeFonciere
{
    T1,
    T2,
    T3a,
    T3b,
    T3c,
    T4,
    T4a,
    T4b,
    T4c,
    T5,
    T5a,
    T5b,
    T6,
    T7,
    T7a,
    T7b,
    T7c,
    T8,
    T8a,
    T8b,
    T8c,
    T9,
    T9a,
    T9b,
    T9c,
    T10,
    T10a,
    T10b,
    T10c,
    T11,
    T11a,
    T11b,
    T11c,
    T11d,
    T11e,
    T11f,
    S1,
    S2,
    S3,
    S4,
    S5,
    S5a,
    S7a,
    S7b,
}
