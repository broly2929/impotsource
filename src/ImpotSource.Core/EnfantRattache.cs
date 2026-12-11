using System;

namespace ImpotSource.Core;

/// <summary>Situation d'un enfant majeur rattaché au foyer (CGI art. 6-3, 196 B ; brochure IR 2026, « Situation du foyer » p. 82-83).</summary>
public enum SituationRattache
{
    /// <summary>Célibataire sans enfant (case J) : compte comme un enfant à charge pour le quotient familial.</summary>
    CelibataireSansEnfant,

    /// <summary>Marié ou pacsé (case N) : aucune part, abattement par personne prise en charge (enfant, conjoint, enfants).</summary>
    MarieOuPacse,

    /// <summary>Célibataire, divorcé ou veuf chargé de famille (case N) : aucune part, abattement par personne prise en charge.</summary>
    CelibataireChargeDeFamille,
}

/// <summary>Conjoint d'un enfant marié ou pacsé rattaché (case N).</summary>
/// <param name="AnneeNaissance">Année de naissance.</param>
/// <param name="PoursuitEtudes">Poursuit des études (limite d'âge de 25 ans).</param>
/// <param name="Infirme">Infirme (rattachement ouvert quel que soit l'âge).</param>
/// <param name="Revenus">Revenus de l'année entière (colonne « personnes à charge » : 1DJ, 1DK, 1DS…).</param>
public sealed record PersonneRattachee(int AnneeNaissance, bool PoursuitEtudes = false, bool Infirme = false, RevenusPersonne? Revenus = null)
{
    public RevenusPersonne Revenus { get; init => field = value ?? new RevenusPersonne(); } = Revenus ?? new RevenusPersonne();
}

/// <summary>
/// Enfant majeur rattaché au foyer (J51, D61) : célibataire sans enfant (case J, une part comme un enfant à charge), ou marié, pacsé ou chargé de famille
/// (case N, aucune part mais un abattement de 196 B par personne prise en charge : l'enfant, son conjoint, leurs enfants à charge exclusive).
/// Les conditions d'âge s'apprécient au calcul, avec l'année des revenus (<see cref="ControleRattachement"/>).
/// </summary>
public sealed record EnfantRattache
{
    public EnfantRattache(
        SituationRattache situation, int anneeNaissance, bool poursuitEtudes = false, bool infirme = false, RevenusPersonne? revenus = null,
        PersonneRattachee? conjoint = null, int petitsEnfantsExclusifs = 0, int petitsEnfantsResidenceAlternee = 0)
    {
        if (!Enum.IsDefined(situation))
        {
            throw new ArgumentOutOfRangeException(nameof(situation), situation, "Situation de l'enfant rattaché inconnue.");
        }

        if (petitsEnfantsExclusifs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(petitsEnfantsExclusifs), petitsEnfantsExclusifs, "Le nombre de petits-enfants ne peut pas être négatif.");
        }

        if (petitsEnfantsResidenceAlternee < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(petitsEnfantsResidenceAlternee), petitsEnfantsResidenceAlternee, "Le nombre de petits-enfants ne peut pas être négatif.");
        }

        var petits = petitsEnfantsExclusifs + petitsEnfantsResidenceAlternee;
        switch (situation)
        {
            case SituationRattache.MarieOuPacse when conjoint is null:
                throw new ArgumentException("Un enfant marié ou pacsé rattaché a un conjoint (case N).", nameof(conjoint));
            case SituationRattache.MarieOuPacse:
                break;
            case SituationRattache.CelibataireChargeDeFamille when conjoint is not null:
                throw new ArgumentException("Un enfant célibataire chargé de famille n'a pas de conjoint.", nameof(conjoint));
            case SituationRattache.CelibataireChargeDeFamille when petits == 0:
                throw new ArgumentException("Un enfant célibataire chargé de famille a au moins un enfant à charge (case N).", nameof(petitsEnfantsExclusifs));
            case SituationRattache.CelibataireSansEnfant when conjoint is not null || petits > 0:
                throw new ArgumentException("Un enfant célibataire sans enfant (case J) n'a ni conjoint ni enfant.", nameof(situation));
        }

        Situation = situation;
        AnneeNaissance = anneeNaissance;
        PoursuitEtudes = poursuitEtudes;
        Infirme = infirme;
        Revenus = revenus ?? new RevenusPersonne();
        Conjoint = conjoint;
        PetitsEnfantsExclusifs = petitsEnfantsExclusifs;
        PetitsEnfantsResidenceAlternee = petitsEnfantsResidenceAlternee;
    }

    public SituationRattache Situation { get; }

    /// <summary>Année de naissance (les âges se lisent au 1er janvier de l'année des revenus, à l'année près : brochure SF p. 82).</summary>
    public int AnneeNaissance { get; }

    public bool PoursuitEtudes { get; }

    public bool Infirme { get; }

    /// <summary>Revenus de l'année entière de l'enfant (colonne « personnes à charge »).</summary>
    public RevenusPersonne Revenus { get; }

    /// <summary>Conjoint (enfant marié ou pacsé seulement).</summary>
    public PersonneRattachee? Conjoint { get; }

    /// <summary>Enfants de l'enfant rattaché à charge exclusive, pris en charge par le contribuable (abattement par personne).</summary>
    public int PetitsEnfantsExclusifs { get; }

    /// <summary>Enfants de l'enfant rattaché en résidence alternée : demi-abattement non établi, refusés (hors périmètre).</summary>
    public int PetitsEnfantsResidenceAlternee { get; }

    /// <summary>Personnes prises en charge au titre de cet enfant : lui-même, son conjoint, ses enfants à charge exclusive.</summary>
    public int NombrePersonnes => 1 + (Conjoint is null ? 0 : 1) + PetitsEnfantsExclusifs;

    /// <summary>Vrai pour un enfant en case N (marié, pacsé ou chargé de famille), qui ouvre l'abattement de 196 B et aucune part.</summary>
    public bool EstN => Situation != SituationRattache.CelibataireSansEnfant;
}
