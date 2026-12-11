namespace ImpotSource.Presentation;

/// <summary>Ligne d'un bloc de chiffres clés (J45) : libellé et montant déjà mis en forme (lecture seule, rien n'est recalculé).</summary>
public sealed record LigneChiffreCle(string Libelle, string Affichage);
