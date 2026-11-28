using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Validation du modèle de foyer minimal : montants entiers positifs ou nuls, cohérence couple / enfants.</summary>
public class FoyerTests
{
    private static SituationFoyer Seul(int enfants = 0) => new(SituationFamiliale.Celibataire, enfants);

    private static SituationFoyer Couple(int enfants = 0) => new(SituationFamiliale.Marie, enfants);

    [Fact]
    public void Montants_valides_acceptes()
    {
        var r = new RevenusPersonne(111_111m, 500m, 2_000m, true);
        Assert.Equal(111_111m, r.Salaires);
        Assert.Equal(500m, r.FraisReels);
        Assert.Null(new RevenusPersonne().FraisReels);
        Assert.Equal(1_500m, new VersementsPer(1_500m, 1_637m, 1_200m).Cotisations);
        Assert.Equal(13_710m, new PensionEnfantMajeur(13_710m, true).Montant);
    }

    [Fact]
    public void Revenus_negatifs_ou_non_entiers_rejetes()
    {
        Assert.ThrowsAny<ArgumentException>(() => new RevenusPersonne(Salaires: -1m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusPersonne(Salaires: 10.5m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusPersonne(FraisReels: -1m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusPersonne(FraisReels: 0.5m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusPersonne(Pensions: -1m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusPersonne(Pensions: 1.25m));
    }

    [Fact]
    public void Versements_per_negatifs_ou_non_entiers_rejetes()
    {
        Assert.ThrowsAny<ArgumentException>(() => new VersementsPer(-1m, 0m));
        Assert.ThrowsAny<ArgumentException>(() => new VersementsPer(0m, -1m));
        Assert.ThrowsAny<ArgumentException>(() => new VersementsPer(0m, 0m, NonUtilisesN1: -1m));
        Assert.ThrowsAny<ArgumentException>(() => new VersementsPer(0m, 0m, NonUtilisesN2: 1.5m));
        Assert.ThrowsAny<ArgumentException>(() => new VersementsPer(0m, 0m, NonUtilisesN3: -5m));
        Assert.ThrowsAny<ArgumentException>(() => new VersementsPer(0.5m, 0m));
    }

    [Fact]
    public void Pension_enfant_majeur_et_charges_invalides_rejetees()
    {
        Assert.ThrowsAny<ArgumentException>(() => new PensionEnfantMajeur(-1m));
        Assert.ThrowsAny<ArgumentException>(() => new PensionEnfantMajeur(1.5m));
        Assert.ThrowsAny<ArgumentException>(() => new ChargesDeductibles(CsgDeductible: -1m));
        Assert.ThrowsAny<ArgumentException>(() => new ChargesDeductibles(AutresPensionsAlimentaires: 2.5m));
        Assert.Throws<ArgumentNullException>(() => new ChargesDeductibles(PensionsEnfantsMajeurs: new PensionEnfantMajeur[] { null! }));
    }

    [Fact]
    public void Declarant2_obligatoire_si_et_seulement_si_couple()
    {
        Assert.ThrowsAny<ArgumentException>(() => new Foyer(Couple(), new RevenusPersonne()));
        Assert.ThrowsAny<ArgumentException>(() => new Foyer(Seul(), new RevenusPersonne(), new RevenusPersonne()));
        Assert.NotNull(new Foyer(Couple(), new RevenusPersonne(), new RevenusPersonne()).Declarant2);
        Assert.Null(new Foyer(Seul(), new RevenusPersonne()).Declarant2);
        Assert.Throws<ArgumentNullException>(() => new Foyer(Seul(), null!));
        Assert.Throws<ArgumentNullException>(() => new Foyer(null!, new RevenusPersonne()));
    }

    [Fact]
    public void Personnes_a_charge_limitees_au_nombre_d_enfants()
    {
        var charge = new RevenusPersonne(1_000m);
        Assert.ThrowsAny<ArgumentException>(() => new Foyer(Seul(0), new RevenusPersonne(), personnesACharge: new[] { charge }));
        Assert.ThrowsAny<ArgumentException>(() => new Foyer(Seul(1), new RevenusPersonne(), personnesACharge: new[] { charge, charge }));
        Assert.Single(new Foyer(Seul(1), new RevenusPersonne(), personnesACharge: new[] { charge }).PersonnesACharge!);
        var alternee = new SituationFoyer(SituationFamiliale.Celibataire, enfantsExclusifs: 1, enfantsResidenceAlternee: 1);
        Assert.Equal(2, new Foyer(alternee, new RevenusPersonne(), personnesACharge: new[] { charge, charge }).PersonnesACharge!.Count);
        Assert.Throws<ArgumentNullException>(() => new Foyer(Seul(1), new RevenusPersonne(), personnesACharge: new RevenusPersonne[] { null! }));
    }

    [Fact]
    public void Per_declarant_2_et_mutualisation_interdits_hors_couple()
    {
        var per = new VersementsPer(100m, 1_000m);
        Assert.ThrowsAny<ArgumentException>(() => new Foyer(Seul(), new RevenusPersonne(), charges: new ChargesDeductibles(PerDeclarant2: per)));
        Assert.ThrowsAny<ArgumentException>(() => new Foyer(Seul(), new RevenusPersonne(), charges: new ChargesDeductibles(Mutualisation: true)));
        var couple = new Foyer(Couple(), new RevenusPersonne(), new RevenusPersonne(), charges: new ChargesDeductibles(PerDeclarant2: per, Mutualisation: true));
        Assert.True(couple.Charges!.Mutualisation);
        Assert.NotNull(new Foyer(Seul(), new RevenusPersonne(), charges: new ChargesDeductibles(PerDeclarant1: per)).Charges!.PerDeclarant1);
    }

    [Fact]
    public void Validation_non_contournee_par_with()
    {
        Assert.ThrowsAny<ArgumentException>(() => new RevenusPersonne() with { Salaires = -5m });
        Assert.ThrowsAny<ArgumentException>(() => new RevenusPersonne() with { Salaires = 5.5m });
        Assert.ThrowsAny<ArgumentException>(() => new RevenusPersonne() with { FraisReels = -5m });
        Assert.ThrowsAny<ArgumentException>(() => new RevenusPersonne() with { FraisReels = 5.5m });
        Assert.ThrowsAny<ArgumentException>(() => new RevenusPersonne() with { Pensions = -5m });
        Assert.ThrowsAny<ArgumentException>(() => new RevenusPersonne() with { Pensions = 5.5m });
        Assert.Null((new RevenusPersonne(FraisReels: 3m) with { FraisReels = null }).FraisReels);

        var per = new VersementsPer(0m, 0m);
        Assert.ThrowsAny<ArgumentException>(() => per with { Cotisations = -5m });
        Assert.ThrowsAny<ArgumentException>(() => per with { PlafondAnnee = 5.5m });
        Assert.ThrowsAny<ArgumentException>(() => per with { NonUtilisesN1 = -5m });
        Assert.ThrowsAny<ArgumentException>(() => per with { NonUtilisesN2 = 5.5m });
        Assert.ThrowsAny<ArgumentException>(() => per with { NonUtilisesN3 = -5m });

        Assert.ThrowsAny<ArgumentException>(() => new PensionEnfantMajeur(0m) with { Montant = -5m });
        Assert.ThrowsAny<ArgumentException>(() => new PensionEnfantMajeur(0m) with { Montant = 5.5m });

        var charges = new ChargesDeductibles();
        Assert.ThrowsAny<ArgumentException>(() => charges with { CsgDeductible = -5m });
        Assert.ThrowsAny<ArgumentException>(() => charges with { CsgDeductible = 5.5m });
        Assert.ThrowsAny<ArgumentException>(() => charges with { AutresPensionsAlimentaires = -5m });
        Assert.ThrowsAny<ArgumentException>(() => charges with { AutresPensionsAlimentaires = 5.5m });
        Assert.Throws<ArgumentNullException>(() => charges with { PensionsEnfantsMajeurs = new PensionEnfantMajeur[] { null! } });
    }

    [Fact]
    public void Listes_exposees_en_lecture_seule()
    {
        var charge = new RevenusPersonne(1_000m);
        var foyer = new Foyer(Seul(1), new RevenusPersonne(), personnesACharge: new[] { charge });
        var liste = Assert.IsAssignableFrom<IList<RevenusPersonne>>(foyer.PersonnesACharge);
        Assert.Throws<NotSupportedException>(() => liste[0] = new RevenusPersonne(9m));

        var vide = new Foyer(Seul(), new RevenusPersonne());
        Assert.False(vide.PersonnesACharge is RevenusPersonne[]);

        var pensions = new ChargesDeductibles(PensionsEnfantsMajeurs: new[] { new PensionEnfantMajeur(1m) }).PensionsEnfantsMajeurs;
        var listePensions = Assert.IsAssignableFrom<IList<PensionEnfantMajeur>>(pensions);
        Assert.Throws<NotSupportedException>(() => listePensions[0] = new PensionEnfantMajeur(9m));
        Assert.False(new ChargesDeductibles().PensionsEnfantsMajeurs is PensionEnfantMajeur[]);
    }
}
