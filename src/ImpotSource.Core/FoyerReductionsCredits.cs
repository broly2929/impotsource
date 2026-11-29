using System;

namespace ImpotSource.Core;

/// <summary>
/// Cases de la déclaration 2042 des réductions et crédits d'impôt du jalon J6 (D20) et années de naissance des déclarants (0DA, 0DB).
/// Montants entiers en euros, positifs ou nuls ; nombres (enfants, ascendants) entiers positifs ou nuls ; rôles établis par le simulateur officiel.
/// Les cohérences avec la situation du foyer (nombre de cases de garde et de scolarité, conjoint) sont contrôlées par <see cref="Foyer"/>.
/// </summary>
/// <param name="Case7UD">7UD : dons aux organismes d'aide aux personnes en difficulté versés du 1er janvier au 13 octobre 2025 (taux 75 %, plafond 1 000 €).</param>
/// <param name="Case7UQ">7UQ : mêmes dons versés du 14 octobre au 31 décembre 2025 (plafond de 2 000 € avec 7UD).</param>
/// <param name="Case7UF">7UF : dons aux autres organismes d'intérêt général (taux 66 %, limite de 20 % du revenu imposable).</param>
/// <param name="Case7XS">7XS : report de dons de l'année N-5 (le plus ancien, perdu s'il n'est pas utilisé).</param>
/// <param name="Case7XT">7XT : report de dons de l'année N-4.</param>
/// <param name="Case7XU">7XU : report de dons de l'année N-3.</param>
/// <param name="Case7XW">7XW : report de dons de l'année N-2.</param>
/// <param name="Case7XY">7XY : report de dons de l'année N-1.</param>
/// <param name="Case7DB">7DB : dépenses de salarié à domicile (services à la personne).</param>
/// <param name="Case7DR">7DR : aides et allocations perçues, déduites des dépenses avant le plafond.</param>
/// <param name="Case7DQ">7DQ : première année d'emploi direct d'un salarié à domicile (plafond de 15 000 €).</param>
/// <param name="Case7DG">7DG : contribuable ou enfant à charge invalide (plafond de 20 000 €, sans majoration).</param>
/// <param name="Case7DL">7DL : nombre d'ascendants bénéficiaires de l'APA (majoration de 1 500 € chacun).</param>
/// <param name="Case7GA">7GA : garde du 1er enfant à charge exclusive.</param>
/// <param name="Case7GB">7GB : garde du 2e enfant à charge exclusive.</param>
/// <param name="Case7GC">7GC : garde du 3e enfant à charge exclusive.</param>
/// <param name="Case7GE">7GE : garde du 1er enfant en résidence alternée.</param>
/// <param name="Case7GF">7GF : garde du 2e enfant en résidence alternée.</param>
/// <param name="Case7GG">7GG : garde du 3e enfant en résidence alternée.</param>
/// <param name="Case7EA">7EA : enfants à charge exclusive au collège.</param>
/// <param name="Case7EB">7EB : enfants en résidence alternée au collège.</param>
/// <param name="Case7EC">7EC : enfants à charge exclusive au lycée.</param>
/// <param name="Case7ED">7ED : enfants en résidence alternée au lycée.</param>
/// <param name="Case7EF">7EF : enfants à charge exclusive dans l'enseignement supérieur.</param>
/// <param name="Case7EG">7EG : enfants en résidence alternée dans l'enseignement supérieur.</param>
/// <param name="Case7AC">7AC : cotisations syndicales du déclarant 1.</param>
/// <param name="Case7AE">7AE : cotisations syndicales du déclarant 2 (couple seulement).</param>
/// <param name="Case8EA">8EA : avance de janvier de réductions et crédits d'impôt reçue (art. 1665 bis), à restituer au solde.</param>
/// <param name="Case0DA">0DA : année de naissance du déclarant 1 (null = moins de 65 ans ; le simulateur officiel compte au contraire un déclarant sans année de naissance comme âgé de plus de 65 ans, V74).</param>
/// <param name="Case0DB">0DB : année de naissance du déclarant 2 (couple seulement).</param>
public sealed record ReductionsCreditsFoyer(
    decimal Case7UD = 0m,
    decimal Case7UQ = 0m,
    decimal Case7UF = 0m,
    decimal Case7XS = 0m,
    decimal Case7XT = 0m,
    decimal Case7XU = 0m,
    decimal Case7XW = 0m,
    decimal Case7XY = 0m,
    decimal Case7DB = 0m,
    decimal Case7DR = 0m,
    bool Case7DQ = false,
    bool Case7DG = false,
    int Case7DL = 0,
    decimal Case7GA = 0m,
    decimal Case7GB = 0m,
    decimal Case7GC = 0m,
    decimal Case7GE = 0m,
    decimal Case7GF = 0m,
    decimal Case7GG = 0m,
    int Case7EA = 0,
    int Case7EB = 0,
    int Case7EC = 0,
    int Case7ED = 0,
    int Case7EF = 0,
    int Case7EG = 0,
    decimal Case7AC = 0m,
    decimal Case7AE = 0m,
    decimal Case8EA = 0m,
    int? Case0DA = null,
    int? Case0DB = null)
{
    public decimal Case7UD { get; init => field = Montants.Entier(value, nameof(Case7UD)); } = Montants.Entier(Case7UD, nameof(Case7UD));

    public decimal Case7UQ { get; init => field = Montants.Entier(value, nameof(Case7UQ)); } = Montants.Entier(Case7UQ, nameof(Case7UQ));

    public decimal Case7UF { get; init => field = Montants.Entier(value, nameof(Case7UF)); } = Montants.Entier(Case7UF, nameof(Case7UF));

    public decimal Case7XS { get; init => field = Montants.Entier(value, nameof(Case7XS)); } = Montants.Entier(Case7XS, nameof(Case7XS));

    public decimal Case7XT { get; init => field = Montants.Entier(value, nameof(Case7XT)); } = Montants.Entier(Case7XT, nameof(Case7XT));

    public decimal Case7XU { get; init => field = Montants.Entier(value, nameof(Case7XU)); } = Montants.Entier(Case7XU, nameof(Case7XU));

    public decimal Case7XW { get; init => field = Montants.Entier(value, nameof(Case7XW)); } = Montants.Entier(Case7XW, nameof(Case7XW));

    public decimal Case7XY { get; init => field = Montants.Entier(value, nameof(Case7XY)); } = Montants.Entier(Case7XY, nameof(Case7XY));

    public decimal Case7DB { get; init => field = Montants.Entier(value, nameof(Case7DB)); } = Montants.Entier(Case7DB, nameof(Case7DB));

    public decimal Case7DR { get; init => field = Montants.Entier(value, nameof(Case7DR)); } = Montants.Entier(Case7DR, nameof(Case7DR));

    public decimal Case7GA { get; init => field = Montants.Entier(value, nameof(Case7GA)); } = Montants.Entier(Case7GA, nameof(Case7GA));

    public decimal Case7GB { get; init => field = Montants.Entier(value, nameof(Case7GB)); } = Montants.Entier(Case7GB, nameof(Case7GB));

    public decimal Case7GC { get; init => field = Montants.Entier(value, nameof(Case7GC)); } = Montants.Entier(Case7GC, nameof(Case7GC));

    public decimal Case7GE { get; init => field = Montants.Entier(value, nameof(Case7GE)); } = Montants.Entier(Case7GE, nameof(Case7GE));

    public decimal Case7GF { get; init => field = Montants.Entier(value, nameof(Case7GF)); } = Montants.Entier(Case7GF, nameof(Case7GF));

    public decimal Case7GG { get; init => field = Montants.Entier(value, nameof(Case7GG)); } = Montants.Entier(Case7GG, nameof(Case7GG));

    public decimal Case7AC { get; init => field = Montants.Entier(value, nameof(Case7AC)); } = Montants.Entier(Case7AC, nameof(Case7AC));

    public decimal Case7AE { get; init => field = Montants.Entier(value, nameof(Case7AE)); } = Montants.Entier(Case7AE, nameof(Case7AE));

    public decimal Case8EA { get; init => field = Montants.Entier(value, nameof(Case8EA)); } = Montants.Entier(Case8EA, nameof(Case8EA));

    public int Case7DL { get; init => field = Positif(value, nameof(Case7DL)); } = Positif(Case7DL, nameof(Case7DL));

    public int Case7EA { get; init => field = Positif(value, nameof(Case7EA)); } = Positif(Case7EA, nameof(Case7EA));

    public int Case7EB { get; init => field = Positif(value, nameof(Case7EB)); } = Positif(Case7EB, nameof(Case7EB));

    public int Case7EC { get; init => field = Positif(value, nameof(Case7EC)); } = Positif(Case7EC, nameof(Case7EC));

    public int Case7ED { get; init => field = Positif(value, nameof(Case7ED)); } = Positif(Case7ED, nameof(Case7ED));

    public int Case7EF { get; init => field = Positif(value, nameof(Case7EF)); } = Positif(Case7EF, nameof(Case7EF));

    public int Case7EG { get; init => field = Positif(value, nameof(Case7EG)); } = Positif(Case7EG, nameof(Case7EG));

    public int? Case0DA { get; init => field = Annee(value, nameof(Case0DA)); } = Annee(Case0DA, nameof(Case0DA));

    public int? Case0DB { get; init => field = Annee(value, nameof(Case0DB)); } = Annee(Case0DB, nameof(Case0DB));

    /// <summary>Nombre de cases de garde renseignées pour des enfants à charge exclusive (7GA, 7GB, 7GC non nulles).</summary>
    internal int NombreGardesExclusives => (Case7GA > 0m ? 1 : 0) + (Case7GB > 0m ? 1 : 0) + (Case7GC > 0m ? 1 : 0);

    /// <summary>Nombre de cases de garde renseignées pour des enfants en résidence alternée (7GE, 7GF, 7GG non nulles).</summary>
    internal int NombreGardesAlternees => (Case7GE > 0m ? 1 : 0) + (Case7GF > 0m ? 1 : 0) + (Case7GG > 0m ? 1 : 0);

    /// <summary>Nombre d'enfants à charge exclusive en scolarité (7EA + 7EC + 7EF).</summary>
    internal int NombreScolarisesExclusifs => Case7EA + Case7EC + Case7EF;

    /// <summary>Nombre d'enfants en résidence alternée en scolarité (7EB + 7ED + 7EG).</summary>
    internal int NombreScolarisesAlternes => Case7EB + Case7ED + Case7EG;

    /// <summary>Contrôle de cohérence avec la situation du foyer ; appelé par <see cref="Foyer"/> (une copie <c>with</c> ne revalide que la case modifiée).</summary>
    internal ReductionsCreditsFoyer Valider(SituationFoyer situation)
    {
        ArgumentNullException.ThrowIfNull(situation);
        if (NombreGardesExclusives > situation.EnfantsExclusifs)
        {
            throw new ArgumentException("Plus de cases de garde 7GA à 7GC renseignées que d'enfants à charge exclusive.", nameof(situation));
        }

        if (NombreGardesAlternees > situation.EnfantsResidenceAlternee)
        {
            throw new ArgumentException("Plus de cases de garde 7GE à 7GG renseignées que d'enfants en résidence alternée.", nameof(situation));
        }

        if (NombreScolarisesExclusifs > situation.EnfantsExclusifs)
        {
            throw new ArgumentException("Plus d'enfants scolarisés (7EA, 7EC, 7EF) que d'enfants à charge exclusive.", nameof(situation));
        }

        if (NombreScolarisesAlternes > situation.EnfantsResidenceAlternee)
        {
            throw new ArgumentException("Plus d'enfants scolarisés (7EB, 7ED, 7EG) que d'enfants en résidence alternée.", nameof(situation));
        }

        if (situation.Situation != SituationFamiliale.Marie && (Case7AE > 0m || Case0DB is not null))
        {
            throw new ArgumentException("Les cases 7AE et 0DB sont réservées aux couples mariés ou pacsés.", nameof(situation));
        }

        return this;
    }

    private static int Positif(int valeur, string nom)
    {
        if (valeur < 0)
        {
            throw new ArgumentOutOfRangeException(nom, valeur, "Le nombre ne peut pas être négatif.");
        }

        return valeur;
    }

    private static int? Annee(int? valeur, string nom)
    {
        if (valeur is < 1900 or > 2100)
        {
            throw new ArgumentOutOfRangeException(nom, valeur, "Année de naissance invraisemblable.");
        }

        return valeur;
    }
}
