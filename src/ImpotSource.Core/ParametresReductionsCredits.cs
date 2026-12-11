using System;

namespace ImpotSource.Core;

/// <summary>
/// Paramètres des réductions et crédits d'impôt du jalon J6 : dons (CGI art. 200), salarié à domicile (199 sexdecies), garde des enfants
/// (200 quater B), frais de scolarité (199 quater F), cotisations syndicales (199 quater C), plafonnement global (200-0 A) et seuil de
/// mise en recouvrement (1657, 1 bis). Chaque valeur porte sa source ; l'arrondi est celui de l'impôt (art. 1657, 1).
/// </summary>
public sealed record ParametresReductionsCredits
{
    public ParametresReductionsCredits(
        ParametreFiscal donsTauxDroitCommun, ParametreFiscal donsLimiteRevenuImposable, ParametreFiscal donsTauxAidePersonnes,
        ParametreFiscal donsPlafond7Ud, ParametreFiscal donsPlafond7Uq, ParametreFiscal donsDureeReport,
        ParametreFiscal salarieDomicileTaux, ParametreFiscal salarieDomicilePlafondBase, ParametreFiscal salarieDomicileMajorationParPersonne,
        ParametreFiscal salarieDomicileMajorationResidenceAlternee, ParametreFiscal salarieDomicilePlafondMajoreMaximal,
        ParametreFiscal salarieDomicilePlafondPremiereAnnee, ParametreFiscal salarieDomicilePlafondMajoreMaximalPremiereAnnee,
        ParametreFiscal salarieDomicilePlafondInvalidite, ParametreFiscal salarieDomicileAgeMajoration,
        ParametreFiscal gardeTaux, ParametreFiscal gardePlafondEnfant, ParametreFiscal gardePlafondResidenceAlternee,
        ParametreFiscal scolariteCollege, ParametreFiscal scolariteLycee, ParametreFiscal scolariteSuperieur,
        ParametreFiscal scolariteCoefficientResidenceAlternee, ParametreFiscal syndicatsTaux, ParametreFiscal syndicatsLimite,
        ParametreFiscal plafondAvantagesFiscaux, ParametreFiscal seuilRecouvrement, ParametreArrondi arrondi, int anneeRevenus, bool case7UqExiste = true)
    {
        DonsTauxDroitCommun = ValidationParametres.TauxOuvert(donsTauxDroitCommun, nameof(donsTauxDroitCommun));
        DonsLimiteRevenuImposable = ValidationParametres.TauxOuvert(donsLimiteRevenuImposable, nameof(donsLimiteRevenuImposable));
        DonsTauxAidePersonnes = ValidationParametres.TauxOuvert(donsTauxAidePersonnes, nameof(donsTauxAidePersonnes));
        if (donsTauxAidePersonnes.Valeur <= donsTauxDroitCommun.Valeur)
        {
            throw new ArgumentException("Le taux majoré des dons aux personnes en difficulté doit dépasser le taux de droit commun.", nameof(donsTauxAidePersonnes));
        }

        DonsPlafond7Ud = ValidationParametres.StrictementPositif(donsPlafond7Ud, nameof(donsPlafond7Ud));
        DonsPlafond7Uq = ValidationParametres.StrictementPositif(donsPlafond7Uq, nameof(donsPlafond7Uq));
        if (donsPlafond7Uq.Valeur < donsPlafond7Ud.Valeur)
        {
            throw new ArgumentException("Le plafond cumulé 7UD + 7UQ ne peut pas être inférieur au plafond de 7UD.", nameof(donsPlafond7Uq));
        }

        DonsDureeReport = EntierPositif(donsDureeReport, nameof(donsDureeReport));
        SalarieDomicileTaux = ValidationParametres.TauxOuvert(salarieDomicileTaux, nameof(salarieDomicileTaux));
        SalarieDomicilePlafondBase = ValidationParametres.StrictementPositif(salarieDomicilePlafondBase, nameof(salarieDomicilePlafondBase));
        SalarieDomicileMajorationParPersonne = ValidationParametres.StrictementPositif(salarieDomicileMajorationParPersonne, nameof(salarieDomicileMajorationParPersonne));
        SalarieDomicileMajorationResidenceAlternee = ValidationParametres.StrictementPositif(salarieDomicileMajorationResidenceAlternee, nameof(salarieDomicileMajorationResidenceAlternee));
        if (salarieDomicileMajorationResidenceAlternee.Valeur >= salarieDomicileMajorationParPersonne.Valeur)
        {
            throw new ArgumentException("La majoration en résidence alternée doit être inférieure à la majoration par personne.", nameof(salarieDomicileMajorationResidenceAlternee));
        }

        SalarieDomicilePlafondMajoreMaximal = ValidationParametres.StrictementPositif(salarieDomicilePlafondMajoreMaximal, nameof(salarieDomicilePlafondMajoreMaximal));
        SalarieDomicilePlafondPremiereAnnee = ValidationParametres.StrictementPositif(salarieDomicilePlafondPremiereAnnee, nameof(salarieDomicilePlafondPremiereAnnee));
        SalarieDomicilePlafondMajoreMaximalPremiereAnnee = ValidationParametres.StrictementPositif(
            salarieDomicilePlafondMajoreMaximalPremiereAnnee, nameof(salarieDomicilePlafondMajoreMaximalPremiereAnnee));
        if (salarieDomicilePlafondMajoreMaximal.Valeur < salarieDomicilePlafondBase.Valeur
            || salarieDomicilePlafondPremiereAnnee.Valeur < salarieDomicilePlafondBase.Valeur
            || salarieDomicilePlafondMajoreMaximalPremiereAnnee.Valeur < salarieDomicilePlafondPremiereAnnee.Valeur
            || salarieDomicilePlafondMajoreMaximalPremiereAnnee.Valeur < salarieDomicilePlafondMajoreMaximal.Valeur)
        {
            throw new ArgumentException("Les plafonds du salarié à domicile doivent être croissants : base, majoré maximal, première année, majoré maximal de première année.", nameof(salarieDomicilePlafondMajoreMaximal));
        }

        SalarieDomicilePlafondInvalidite = ValidationParametres.StrictementPositif(salarieDomicilePlafondInvalidite, nameof(salarieDomicilePlafondInvalidite));
        SalarieDomicileAgeMajoration = EntierPositif(salarieDomicileAgeMajoration, nameof(salarieDomicileAgeMajoration));
        GardeTaux = ValidationParametres.TauxOuvert(gardeTaux, nameof(gardeTaux));
        GardePlafondEnfant = ValidationParametres.StrictementPositif(gardePlafondEnfant, nameof(gardePlafondEnfant));
        GardePlafondResidenceAlternee = ValidationParametres.StrictementPositif(gardePlafondResidenceAlternee, nameof(gardePlafondResidenceAlternee));
        if (gardePlafondResidenceAlternee.Valeur > gardePlafondEnfant.Valeur)
        {
            throw new ArgumentException("Le plafond de garde en résidence alternée ne peut pas dépasser le plafond par enfant.", nameof(gardePlafondResidenceAlternee));
        }

        ScolariteCollege = ValidationParametres.StrictementPositif(scolariteCollege, nameof(scolariteCollege));
        ScolariteLycee = ValidationParametres.StrictementPositif(scolariteLycee, nameof(scolariteLycee));
        ScolariteSuperieur = ValidationParametres.StrictementPositif(scolariteSuperieur, nameof(scolariteSuperieur));
        if (scolariteLycee.Valeur < scolariteCollege.Valeur || scolariteSuperieur.Valeur < scolariteLycee.Valeur)
        {
            throw new ArgumentException("Les réductions de scolarité doivent être croissantes : collège, lycée, supérieur.", nameof(scolariteLycee));
        }

        ScolariteCoefficientResidenceAlternee = ValidationParametres.TauxOuvert(scolariteCoefficientResidenceAlternee, nameof(scolariteCoefficientResidenceAlternee));
        SyndicatsTaux = ValidationParametres.TauxOuvert(syndicatsTaux, nameof(syndicatsTaux));
        SyndicatsLimite = ValidationParametres.TauxOuvert(syndicatsLimite, nameof(syndicatsLimite));
        PlafondAvantagesFiscaux = ValidationParametres.StrictementPositif(plafondAvantagesFiscaux, nameof(plafondAvantagesFiscaux));
        SeuilRecouvrement = ValidationParametres.StrictementPositif(seuilRecouvrement, nameof(seuilRecouvrement));
        ArgumentNullException.ThrowIfNull(arrondi);
        Arrondi = arrondi;
        if (anneeRevenus < 2000 || anneeRevenus > 2100)
        {
            throw new ArgumentOutOfRangeException(nameof(anneeRevenus), anneeRevenus, "Année des revenus invraisemblable.");
        }

        AnneeRevenus = anneeRevenus;
        Case7UqExiste = case7UqExiste;
    }

    private static ParametreFiscal EntierPositif(ParametreFiscal p, string nom)
    {
        ValidationParametres.StrictementPositif(p, nom);
        if (p.Valeur != decimal.Truncate(p.Valeur))
        {
            throw new ArgumentOutOfRangeException(nom, p.Valeur, "La valeur doit être un nombre entier.");
        }

        return p;
    }

    /// <summary>Dons de droit commun (7UF) : taux de 66 %.</summary>
    public ParametreFiscal DonsTauxDroitCommun { get; }

    /// <summary>Limite des dons de droit commun : 20 % du revenu imposable.</summary>
    public ParametreFiscal DonsLimiteRevenuImposable { get; }

    /// <summary>Dons aux organismes d'aide aux personnes en difficulté : 75 %.</summary>
    public ParametreFiscal DonsTauxAidePersonnes { get; }

    /// <summary>Plafond de 7UD (dons versés du 1er janvier au 13 octobre 2025) : 1 000 €.</summary>
    public ParametreFiscal DonsPlafond7Ud { get; }

    /// <summary>
    /// Plafond de 7UD et 7UQ cumulés (7UQ : 14 octobre au 31 décembre 2025) : 2 000 €. Si <see cref="Case7UqExiste"/> est faux (revenus 2024), égal au plafond de 7UD : 7UD est plafonné seul.
    /// </summary>
    public ParametreFiscal DonsPlafond7Uq { get; }

    /// <summary>Vrai si la case 7UQ existe pour le millésime (revenus 2025 : loi n° 2026-103 art. 28) ; faux en 2024, où un montant en 7UQ est refusé.</summary>
    public bool Case7UqExiste { get; }

    /// <summary>Durée du report de l'excédent de dons : 5 ans.</summary>
    public ParametreFiscal DonsDureeReport { get; }

    /// <summary>Salarié à domicile : taux du crédit, 50 %.</summary>
    public ParametreFiscal SalarieDomicileTaux { get; }

    /// <summary>Salarié à domicile : plafond de base des dépenses, 12 000 €.</summary>
    public ParametreFiscal SalarieDomicilePlafondBase { get; }

    /// <summary>Salarié à domicile : majoration par enfant à charge exclusive, membre du foyer de plus de 65 ans ou ascendant APA : 1 500 €.</summary>
    public ParametreFiscal SalarieDomicileMajorationParPersonne { get; }

    /// <summary>Salarié à domicile : majoration par enfant en résidence alternée : 750 €.</summary>
    public ParametreFiscal SalarieDomicileMajorationResidenceAlternee { get; }

    /// <summary>Salarié à domicile : plafond majoré maximal, 15 000 €.</summary>
    public ParametreFiscal SalarieDomicilePlafondMajoreMaximal { get; }

    /// <summary>Salarié à domicile : plafond de la première année (7DQ), 15 000 €.</summary>
    public ParametreFiscal SalarieDomicilePlafondPremiereAnnee { get; }

    /// <summary>Salarié à domicile : plafond majoré maximal de la première année, 18 000 €.</summary>
    public ParametreFiscal SalarieDomicilePlafondMajoreMaximalPremiereAnnee { get; }

    /// <summary>Salarié à domicile : plafond en cas d'invalidité (7DG), 20 000 €, sans majoration.</summary>
    public ParametreFiscal SalarieDomicilePlafondInvalidite { get; }

    /// <summary>Salarié à domicile : âge de la majoration (65 ans au 31 décembre de l'année des revenus).</summary>
    public ParametreFiscal SalarieDomicileAgeMajoration { get; }

    /// <summary>Garde des enfants de moins de 6 ans : taux, 50 %.</summary>
    public ParametreFiscal GardeTaux { get; }

    /// <summary>Garde : plafond par enfant à charge exclusive, 3 500 €.</summary>
    public ParametreFiscal GardePlafondEnfant { get; }

    /// <summary>Garde : plafond par enfant en résidence alternée, 1 750 €.</summary>
    public ParametreFiscal GardePlafondResidenceAlternee { get; }

    /// <summary>Scolarité : collège, 61 € par enfant.</summary>
    public ParametreFiscal ScolariteCollege { get; }

    /// <summary>Scolarité : lycée, 153 € par enfant.</summary>
    public ParametreFiscal ScolariteLycee { get; }

    /// <summary>Scolarité : enseignement supérieur, 183 € par enfant.</summary>
    public ParametreFiscal ScolariteSuperieur { get; }

    /// <summary>Scolarité : coefficient de la résidence alternée, 0,5.</summary>
    public ParametreFiscal ScolariteCoefficientResidenceAlternee { get; }

    /// <summary>Cotisations syndicales : taux du crédit, 66 %.</summary>
    public ParametreFiscal SyndicatsTaux { get; }

    /// <summary>Cotisations syndicales : limite en part des salaires et pensions de l'adhérent, 1 %.</summary>
    public ParametreFiscal SyndicatsLimite { get; }

    /// <summary>Plafonnement global des avantages fiscaux : 10 000 €.</summary>
    public ParametreFiscal PlafondAvantagesFiscaux { get; }

    /// <summary>Seuil de mise en recouvrement : 61 €.</summary>
    public ParametreFiscal SeuilRecouvrement { get; }

    /// <summary>Arrondi à l'euro (CGI art. 1657, 1), un par dispositif.</summary>
    public ParametreArrondi Arrondi { get; }

    /// <summary>Année des revenus du millésime (2025) : sert à l'âge de la majoration du salarié à domicile.</summary>
    public int AnneeRevenus { get; }
}
