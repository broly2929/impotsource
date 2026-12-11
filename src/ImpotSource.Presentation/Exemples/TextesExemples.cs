namespace ImpotSource.Presentation.Exemples;

/// <summary>
/// Textes de la fonction « Ouvrir un exemple » (J33, D50), seuls textes de cette fonction à ne pas figurer dans le catalogue : l'application les lie en <c>x:Static</c>, jamais écrits en dur dans le XAML. Aucun verbe de conseil, aucun
/// sigle seul hors parenthèses, aucun identifiant de code (contrôlé par test).
/// </summary>
public static class TextesExemples
{
    /// <summary>Bouton en haut du parcours de l'impôt sur le revenu.</summary>
    public const string LibelleBouton = "Ouvrir un exemple";

    /// <summary>Entrée du menu Fichier (le soulignement marque la touche d'accès).</summary>
    public const string LibelleMenu = "Ouvrir un _exemple…";

    /// <summary>Titre de la fenêtre qui présente les exemples.</summary>
    public const string TitreFenetre = "Exemples fictifs";

    /// <summary>Introduction de la fenêtre.</summary>
    public const string Introduction = "Chaque exemple est un foyer inventé. L'ouvrir remplace la saisie en cours, après confirmation si elle a été modifiée.";

    /// <summary>Bouton qui ouvre l'exemple sélectionné (« _ » devant le O : touche d'accès, J47 ; le nom accessible est <see cref="NomOuvrir"/>).</summary>
    public const string LibelleOuvrir = "_Ouvrir";

    /// <summary>Nom accessible du bouton « Ouvrir » (annoncé sans le soulignement de la touche d'accès O, J47).</summary>
    public const string NomOuvrir = "Ouvrir";

    /// <summary>Bouton qui ferme la fenêtre sans rien ouvrir.</summary>
    public const string LibelleAnnuler = "Annuler";

    /// <summary>Bandeau permanent de la fenêtre principale tant qu'un exemple est ouvert.</summary>
    public const string Bandeau = "Exemple fictif : foyer inventé, aucune donnée réelle. L'enregistrer demandera un nouveau nom.";

    /// <summary>Début du nom affiché du document tant qu'un exemple est ouvert (suivi du titre de l'exemple).</summary>
    public const string PrefixeNom = "Exemple fictif : ";
}
