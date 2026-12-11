namespace ImpotSource.Presentation;

/// <summary>Libellés fixes de l'interface, neutres : « variante », « écart », aucun verbe ni adjectif de conseil (SPEC § 1).</summary>
public static class Libelles
{
    public const string Variante = "Variante";
    public const string Ecart = "Écart";
    public const string SituationSaisie = "situation saisie";
    public const string TotalPaye = "Total payé";
    public const string ImpotNet = "Impôt net";
    public const string PrelevementsSociaux = "Prélèvements sociaux dus";
    public const string Rfr = "Revenu fiscal de référence";
    public const string TauxPas = "Taux de prélèvement à la source";
    public const string VariantesTitre = "Variantes de la situation saisie";
    public const string EffetsMarginauxTitre = "Effet d'un montant supplémentaire";
    public const string EffetMarginalPrecision = "Montants supplémentaires simulés à part, hors classement des variantes.";
    public const string SaisieIncomplete = "Saisie incomplète";
    public const string CalculAJour = "Calcul à jour.";
    public const string NonCalculable = "non calculable : ";
    public const string Indisponible = "—";

    // Bloc « chiffres clés » en tête de la colonne de droite (J45) : les vues les lisent par x:Static.
    public const string ChiffresClesIrImpotNet = "Impôt net";
    public const string ChiffresClesIrTauxPrelevement = "Taux de prélèvement";
    public const string ChiffresClesIrRemboursement = "Remboursement";
    public const string ChiffresClesIrResteAPayer = "Reste à payer";
    public const string ChiffresClesTitre = "Chiffres clés";
    public const string ChiffresClesLmnpACompleter = "À compléter : renseignez une activité de location meublée pour voir le résultat ici.";
    public const string ChiffresClesLmnpRegimeReel = "réel";
    public const string ChiffresClesLmnpRegimeSimplifie = "simplifié (micro-BIC)";
    public const string ChiffresClesTaxeFonciereACompleter = "À compléter : importez ou saisissez l'avis de taxe foncière pour voir le total ici.";
    public const string ChiffresClesTaxeFonciereTotal = "Total de la taxe foncière";
    public const string ChiffresClesTaxeFonciereMontantAPayer = "Montant à payer";
}
