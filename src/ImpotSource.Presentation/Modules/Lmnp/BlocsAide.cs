namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>Bloc du guide d'utilisation (D44, J22) : texte nettoyé du markdown, prêt à afficher (sans WPF ni E/S). L'écran choisit un gabarit par type de bloc.</summary>
public abstract record BlocAide;

/// <summary>Titre de niveau 1 à 3.</summary>
public sealed record BlocTitre(int Niveau, string Texte) : BlocAide;

/// <summary>Paragraphe (lignes jointes par une espace).</summary>
public sealed record BlocParagraphe(string Texte) : BlocAide;

/// <summary>Élément de liste : repère (« • » ou « 1. »), texte et retrait (0 ou 1).</summary>
public sealed record ElementListeAide(string Repere, string Texte, int Retrait);

/// <summary>Liste à puces ou numérotée.</summary>
public sealed record BlocListe(ListeAffichee<ElementListeAide> Elements) : BlocAide;

/// <summary>Cellule d'un tableau ; <paramref name="EstEntete"/> vrai pour la ligne d'en-tête.</summary>
public sealed record CelluleAide(string Texte, bool EstEntete);

/// <summary>Ligne d'un tableau.</summary>
public sealed record LigneTableauAide(ListeAffichee<CelluleAide> Cellules);

/// <summary>Tableau : ligne d'en-tête puis lignes (la ligne de séparation du markdown est ignorée).</summary>
public sealed record BlocTableau(ListeAffichee<LigneTableauAide> Lignes) : BlocAide;

/// <summary>Citation : un ou plusieurs paragraphes (les lignes vides de la citation les séparent).</summary>
public sealed record BlocCitation(ListeAffichee<string> Paragraphes) : BlocAide;
