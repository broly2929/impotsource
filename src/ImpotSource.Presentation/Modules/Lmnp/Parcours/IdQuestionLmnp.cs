namespace ImpotSource.Presentation.Modules.Lmnp.Parcours;

/// <summary>Identifiants des sections du parcours « Location meublée » (D50, J32), dans l'ordre d'affichage.</summary>
public enum IdSectionLmnp
{
    /// <summary>« Vos locations meublées » : régime de chaque personne, cotisations sociales.</summary>
    Regimes,

    /// <summary>« Vos loyers au régime simplifié ».</summary>
    Micro,

    /// <summary>« Votre résultat déjà calculé ».</summary>
    ReelCalcule,

    /// <summary>« Votre location » (logement affiché).</summary>
    Location,

    /// <summary>« Ce que vous avez payé pour ce logement ».</summary>
    Charges,

    /// <summary>« Votre bien et ses achats ».</summary>
    Bien,

    /// <summary>« Vos frais sans lien avec un logement ».</summary>
    Frais,

    /// <summary>« Cas particuliers ».</summary>
    CasParticuliers,
}

/// <summary>
/// Identifiants des questions du parcours « Location meublée » (rapport du verificateur-fiscal du 2026-12-03, § A), dans l'ordre d'affichage. Les questions du bilan (I20 à I25) précèdent I7 à I13 pour que les conditions ne référencent que
/// des questions précédentes (I7 dépend de I25). A2x est la porte des cotisations du régime simplifié, A2xc celle du résultat déjà calculé (même texte).
/// </summary>
public enum IdQuestionLmnp
{
    A1N,
    A2N,
    A2Nc,
    A3N,
    A1O,
    A2O,
    A2Oc,
    A3O,
    A1P,
    A2P,
    A2Pc,
    A3P,
    M1N,
    M2N,
    M3N,
    M4N,
    M5N,
    M6N,
    M1O,
    M2O,
    M3O,
    M4O,
    M5O,
    M6O,
    M1P,
    M2P,
    M3P,
    M4P,
    M5P,
    M6P,
    R1N,
    R2N,
    R3N,
    R4N,
    R1O,
    R2O,
    R3O,
    R4O,
    R1P,
    R2P,
    R3P,
    R4P,
    B1,
    B2,
    B3,
    B4,
    B5,
    C1,
    C2,
    C3,
    C4,
    C5,
    C6,
    A4,
    I1,
    I2,
    I3,
    I4,
    I5,
    I6,
    I20,
    I21,
    I22,
    I23,
    I24,
    I25,
    I7,
    I8,
    I9,
    I10,
    I11,
    I12,
    I13,
    I13a,
    I13b,
    I13c,
    A5N,
    A5Na,
    A5O,
    A5Oa,
    A5P,
    A5Pa,
    P0,
    P1,
    P1a,
    P2,
    P3,
    P3a,
    P3b,
    P3c,
    P3d,
    P3e,
    P3f,
    P3g,
    P3h,
    P3i,
    P3j,
}

/// <summary>Identifiants des questions des groupes répétables : autres charges d'un logement (C6a à C6c), amortissements différés (P2a, P2b), frais de l'activité de chaque personne (A5xb à A5xd).</summary>
public enum IdQuestionGroupeLmnp
{
    C6a,
    C6b,
    C6c,
    P2a,
    P2b,
    A5Nb,
    A5Nc,
    A5Nd,
    A5Ob,
    A5Oc,
    A5Od,
    A5Pb,
    A5Pc,
    A5Pd,
}
