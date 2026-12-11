namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Libellés des boutons « guide » de la barre de chaque module (J49, C12d) : le texte du bouton porte la touche d'accès (Alt+G, « _ » devant la lettre), le nom accessible (lecteur d'écran) est le même sans « _ ».
/// Le glossaire de l'impôt sur le revenu est ouvert par le même geste. Aucun texte fiscal.
/// </summary>
public static class TextesGuide
{
    /// <summary>Bouton du guide (location meublée, taxe foncière), touche d'accès G.</summary>
    public const string LibelleGuide = "Ouvrir le _guide";

    /// <summary>Nom accessible du bouton du guide.</summary>
    public const string NomGuide = "Ouvrir le guide";

    /// <summary>Bouton du glossaire (impôt sur le revenu), touche d'accès G.</summary>
    public const string LibelleGlossaire = "Ouvrir le _glossaire";

    /// <summary>Nom accessible du bouton du glossaire.</summary>
    public const string NomGlossaire = "Ouvrir le glossaire";
}
