using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Rattachement d'un enfant majeur (J51, D61) : conditions (CGI art. 6-3, brochure IR 2026 « Situation du foyer » p. 82), parts (art. 194, BOFiP
/// BOI-IR-LIQ-10-10-10-20-20140502 § 160 ; SF p. 81, 83), abattement par personne (art. 196 B al. 2 ; BOFiP § 420 ; SF p. 83 ; CI p. 370).
/// Foyers fictifs ; les montants de référence viennent des golden du simulateur officiel (simulateur-j51-*.json).
/// </summary>
public class RattachementTests
{
    private static readonly ParametresFoyer P = FabriqueParametres.Foyer(2025);

    private static EnfantRattache J(int naissance = 2004, bool etudes = false, bool infirme = false, RevenusPersonne? revenus = null)
        => new(SituationRattache.CelibataireSansEnfant, naissance, etudes, infirme, revenus);

    private static EnfantRattache Marie(int naissance = 2004, int naissanceConjoint = 2004, int petits = 0, bool etudes = false, bool infirme = false,
        bool etudesConjoint = false, bool infirmeConjoint = false, RevenusPersonne? revenus = null, RevenusPersonne? revenusConjoint = null, int petitsAlternes = 0)
        => new(SituationRattache.MarieOuPacse, naissance, etudes, infirme, revenus, new PersonneRattachee(naissanceConjoint, etudesConjoint, infirmeConjoint, revenusConjoint), petits, petitsAlternes);

    private static EnfantRattache ChargeDeFamille(int naissance = 2004, int petits = 1, bool infirme = false)
        => new(SituationRattache.CelibataireChargeDeFamille, naissance, false, infirme, null, null, petits);

    private static int NombreJ(IEnumerable<EnfantRattache> r) => r.Count(e => e.Situation == SituationRattache.CelibataireSansEnfant);

    private static Foyer Couple(params EnfantRattache[] rattaches)
        => new(new SituationFoyer(SituationFamiliale.Marie, enfantsMajeursRattaches: NombreJ(rattaches)), new RevenusPersonne(40_000m), new RevenusPersonne(30_000m), enfantsRattaches: rattaches);

    private static ResultatImpotFoyer Calcul(Foyer f) => ImpotFoyer.Calculer(f, P);

    // ---- Âge : CGI art. 6-3, brochure SF p. 82 (revenus 2025 : nés du 1.1.2004 au 31.12.2006 ; étudiants du 1.1.2000 au 31.12.2006).

    [Theory]
    [InlineData(2004, false, true)]
    [InlineData(2005, false, true)]
    [InlineData(2006, false, true)]
    [InlineData(2003, false, false)]
    [InlineData(2000, true, true)]
    [InlineData(1999, true, false)]
    [InlineData(2003, true, true)]
    public void Age_du_rattache_celibataire_borne_a_21_ans_ou_25_ans_avec_etudes(int naissance, bool etudes, bool accepte)
    {
        var foyer = Couple(J(naissance, etudes));
        if (accepte)
        {
            Assert.Equal(2.5m, Calcul(foyer).Impot.QuotientFamilial.NombreParts);
            return;
        }

        var ex = Assert.Throws<ArgumentException>(() => Calcul(foyer));
        Assert.Contains($"né en {naissance}", ex.Message, StringComparison.Ordinal);
        Assert.Contains("21 ans", ex.Message, StringComparison.Ordinal);
        Assert.Contains("25 ans", ex.Message, StringComparison.Ordinal);
        Assert.Contains("2025", ex.Message, StringComparison.Ordinal);
        Assert.Contains("6-3", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(2007)]
    [InlineData(2010)]
    public void Ne_en_A_moins_18_ou_apres_est_mineur_au_1er_janvier_refus_motif_case_F(int naissance)
    {
        var ex = Assert.Throws<ArgumentException>(() => Calcul(Couple(J(naissance))));
        Assert.Contains("mineur", ex.Message, StringComparison.Ordinal);
        Assert.Contains("case F", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Celibataire_infirme_est_a_charge_au_titre_de_l_art_196_refus_en_J()
    {
        var ex = Assert.Throws<ArgumentException>(() => Calcul(Couple(J(2004, infirme: true))));
        Assert.Contains("infirme", ex.Message, StringComparison.Ordinal);
        Assert.Contains("196", ex.Message, StringComparison.Ordinal);
        Assert.Contains("case", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Marie_dont_seul_le_conjoint_remplit_la_condition_d_age_est_accepte()
    {
        var r = Calcul(Couple(Marie(naissance: 1990, naissanceConjoint: 2004)));
        Assert.Equal(2m, r.Impot.QuotientFamilial.NombreParts);
        Assert.Equal(2m * 6_855m, r.RevenuImposable.AbattementRattachement);
    }

    [Fact]
    public void Marie_dont_l_enfant_seul_remplit_la_condition_d_age_est_accepte()
        => Assert.Equal(2m * 6_855m, Calcul(Couple(Marie(naissance: 2004, naissanceConjoint: 1985))).RevenuImposable.AbattementRattachement);

    [Fact]
    public void Marie_dont_aucun_conjoint_ne_remplit_la_condition_est_refuse()
    {
        var ex = Assert.Throws<ArgumentException>(() => Calcul(Couple(Marie(naissance: 1990, naissanceConjoint: 1992))));
        Assert.Contains("né en 1990", ex.Message, StringComparison.Ordinal);
        Assert.Contains("6-3", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Marie_dont_le_conjoint_etudiant_nee_en_2000_est_accepte()
        => Assert.Equal(2m * 6_855m, Calcul(Couple(Marie(naissance: 1990, naissanceConjoint: 2000, etudesConjoint: true))).RevenuImposable.AbattementRattachement);

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Infirmite_de_l_enfant_ou_du_conjoint_ouvre_le_rattachement_quel_que_soit_l_age_pour_un_marie(bool infirmeEnfant, bool infirmeConjoint)
        => Assert.Equal(2m * 6_855m, Calcul(Couple(Marie(naissance: 1980, naissanceConjoint: 1982, infirme: infirmeEnfant, infirmeConjoint: infirmeConjoint))).RevenuImposable.AbattementRattachement);

    [Fact]
    public void Celibataire_charge_de_famille_infirme_est_rattachable_quel_que_soit_l_age()
        => Assert.Equal(2m * 6_855m, Calcul(Couple(ChargeDeFamille(naissance: 1980, petits: 1, infirme: true))).RevenuImposable.AbattementRattachement);

    [Fact]
    public void Celibataire_charge_de_famille_non_infirme_de_plus_de_21_ans_est_refuse()
        => Assert.Throws<ArgumentException>(() => Calcul(Couple(ChargeDeFamille(naissance: 1980, petits: 1))));

    [Fact]
    public void Enfant_marie_mineur_est_refuse_case_F()
    {
        var ex = Assert.Throws<ArgumentException>(() => Calcul(Couple(Marie(naissance: 2007, naissanceConjoint: 2004))));
        Assert.Contains("case F", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Petit_enfant_en_residence_alternee_est_refuse_non_pris_en_charge()
    {
        var ex = Assert.Throws<ArgumentException>(() => Calcul(Couple(Marie(petits: 1, petitsAlternes: 1))));
        Assert.Contains("résidence alternée", ex.Message, StringComparison.Ordinal);
        Assert.Contains("non pris en charge", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parametres_sans_rattachement_refus_explicite()
    {
        var sans = new ParametresFoyer(P.Impot, P.RevenuImposable, P.Cehr, P.Cdhr, P.Categories, P.ReductionsCredits, P.Pas);
        var ex = Assert.Throws<ArgumentException>(() => ImpotFoyer.Calculer(Couple(J()), sans));
        Assert.Contains("rattachement", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Foyer_sans_rattache_se_calcule_avec_ou_sans_parametres_de_rattachement()
    {
        var sans = new ParametresFoyer(P.Impot, P.RevenuImposable, P.Cehr, P.Cdhr, P.Categories, P.ReductionsCredits, P.Pas);
        var f = new Foyer(new SituationFoyer(SituationFamiliale.Marie), new RevenusPersonne(40_000m), new RevenusPersonne(30_000m));
        Assert.Empty(f.EnfantsRattaches);
        Assert.Equal(ImpotFoyer.Calculer(f, P).ImpotNet, ImpotFoyer.Calculer(f, sans).ImpotNet);
    }

    // ---- Parts : un célibataire sans enfant rattaché (J) compte comme un enfant mineur (BOFiP § 160 ; SF p. 81, 83 ; CI p. 369, 380).

    [Fact]
    public void Rang_3_enfant_J_apres_deux_mineurs_a_charge_exclusive_donne_une_part_entiere()
    {
        var parts = Parts.Calculer(new SituationFoyer(SituationFamiliale.Marie, enfantsExclusifs: 2, enfantsMajeursRattaches: 1), P.Impot.QuotientFamilial);
        Assert.Equal(4m, parts.NombreParts);
        var ligne = Assert.Single(parts.Majorations, m => m.Libelle.StartsWith("Enfant majeur rattaché", StringComparison.Ordinal));
        Assert.Equal("Enfant majeur rattaché, rang 3", ligne.Libelle);
        Assert.Equal(1m, ligne.Parts);
        Assert.Equal(NaturePlafond.Generale, ligne.Nature);
        Assert.Contains("196", ligne.Reference, StringComparison.Ordinal);
        Assert.Contains("BOI-IR-LIQ-10-10-10-20-20140502", ligne.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Ordre_J_avant_la_residence_alternee_F1_J1_H1_donne_3_parts_et_demie()
    {
        var parts = Parts.Calculer(new SituationFoyer(SituationFamiliale.Marie, enfantsExclusifs: 1, enfantsResidenceAlternee: 1, enfantsMajeursRattaches: 1), P.Impot.QuotientFamilial);
        Assert.Equal(3.5m, parts.NombreParts);
        Assert.Equal(["Enfant à charge exclusive, rang 1", "Enfant majeur rattaché, rang 2", "Enfant en résidence alternée, rang 3"], parts.Majorations.Select(m => m.Libelle).ToArray());
        Assert.Equal([0.5m, 0.5m, 0.5m], parts.Majorations.Select(m => m.Parts).ToArray());
    }

    [Fact]
    public void Case_T_ouverte_par_un_enfant_J_parent_isole_deux_parts()
    {
        var parts = Parts.Calculer(new SituationFoyer(SituationFamiliale.Celibataire, caseT: true, enfantsMajeursRattaches: 1), P.Impot.QuotientFamilial);
        Assert.Equal(2m, parts.NombreParts);
        Assert.All(parts.Majorations, m => Assert.Equal(NaturePlafond.ParentIsole, m.Nature));
    }

    [Fact]
    public void Celibataire_avec_J_sans_case_T_donne_une_part_et_demie()
        => Assert.Equal(1.5m, Parts.Calculer(new SituationFoyer(SituationFamiliale.Celibataire, enfantsMajeursRattaches: 1), P.Impot.QuotientFamilial).NombreParts);

    [Fact]
    public void Case_T_avec_un_enfant_N_seul_est_refusee_N_n_ouvre_pas_la_case_T()
    {
        var ex = Assert.Throws<ArgumentException>(() => new SituationFoyer(SituationFamiliale.Celibataire, caseT: true));
        Assert.Contains("case T", ex.Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => new Foyer(
            new SituationFoyer(SituationFamiliale.Celibataire, caseT: true), new RevenusPersonne(35_000m), enfantsRattaches: [Marie()]));
    }

    [Fact]
    public void Case_L_incompatible_avec_un_enfant_J()
    {
        var ex = Assert.Throws<ArgumentException>(() => new SituationFoyer(SituationFamiliale.Celibataire, caseL: true, enfantsMajeursRattaches: 1));
        Assert.Contains("case L", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Case_L_incompatible_avec_un_enfant_N()
    {
        var ex = Assert.Throws<ArgumentException>(() => new Foyer(
            new SituationFoyer(SituationFamiliale.Celibataire, caseL: true), new RevenusPersonne(35_000m), enfantsRattaches: [Marie()]));
        Assert.Contains("case L", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Veuf_avec_un_enfant_J_conserve_le_quotient_conjugal_2_parts_et_demie()
    {
        var parts = Parts.Calculer(new SituationFoyer(SituationFamiliale.Veuf, enfantsMajeursRattaches: 1), P.Impot.QuotientFamilial);
        Assert.Equal(2.5m, parts.NombreParts);
        Assert.Contains(parts.Majorations, m => m.Nature == NaturePlafond.Veuf);
    }

    [Fact]
    public void Un_enfant_marie_N_n_ouvre_aucune_part()
        => Assert.Equal(2m, Calcul(Couple(Marie(petits: 2))).Impot.QuotientFamilial.NombreParts);

    [Fact]
    public void Nombre_negatif_d_enfants_J_refuse()
        => Assert.Throws<ArgumentOutOfRangeException>(() => new SituationFoyer(SituationFamiliale.Marie, enfantsMajeursRattaches: -1));

    [Fact]
    public void Plafonnement_des_enfants_1807_euros_par_demi_part_pour_un_enfant_J()
    {
        var r = Calcul(Couple(J(revenus: new RevenusPersonne(8_000m))));
        Assert.True(r.Impot.QuotientFamilial.Plafonne);
        Assert.Equal(1_807m, r.Impot.QuotientFamilial.Plafond);
    }

    [Fact]
    public void Plafonnement_parent_isole_4262_euros_pour_la_premiere_part_supplementaire_avec_J()
    {
        var f = new Foyer(new SituationFoyer(SituationFamiliale.Celibataire, caseT: true, enfantsMajeursRattaches: 1), new RevenusPersonne(100_000m), enfantsRattaches: [J()]);
        var r = Calcul(f);
        Assert.True(r.Impot.QuotientFamilial.Plafonne);
        Assert.Equal(4_262m, r.Impot.QuotientFamilial.Plafond);
    }

    // ---- Cohérence Foyer / SituationFoyer.

    [Fact]
    public void Nombre_d_enfants_J_de_la_situation_doit_correspondre_aux_rattaches_celibataires()
    {
        Assert.Throws<ArgumentException>(() => new Foyer(
            new SituationFoyer(SituationFamiliale.Marie, enfantsMajeursRattaches: 2), new RevenusPersonne(1m), new RevenusPersonne(1m), enfantsRattaches: [J()]));
        Assert.Throws<ArgumentException>(() => new Foyer(
            new SituationFoyer(SituationFamiliale.Marie), new RevenusPersonne(1m), new RevenusPersonne(1m), enfantsRattaches: [J()]));
        Assert.Throws<ArgumentException>(() => new Foyer(
            new SituationFoyer(SituationFamiliale.Marie, enfantsMajeursRattaches: 1), new RevenusPersonne(1m), new RevenusPersonne(1m)));
    }

    [Fact]
    public void Les_rattaches_ne_sont_pas_des_personnes_a_charge_de_la_situation()
    {
        // Une personne à charge avec revenus exige un enfant mineur de la situation : un enfant J ne la justifie pas.
        Assert.Throws<ArgumentException>(() => new Foyer(
            new SituationFoyer(SituationFamiliale.Marie, enfantsMajeursRattaches: 1), new RevenusPersonne(1m), new RevenusPersonne(1m),
            personnesACharge: [new RevenusPersonne(1_000m)], enfantsRattaches: [J()]));
    }

    [Fact]
    public void Rattaches_null_dans_la_liste_refuse()
        => Assert.Throws<ArgumentNullException>(() => new Foyer(
            new SituationFoyer(SituationFamiliale.Marie), new RevenusPersonne(1m), new RevenusPersonne(1m), enfantsRattaches: [null!]));

    [Fact]
    public void Structure_d_un_enfant_rattache()
    {
        Assert.Throws<ArgumentException>(() => new EnfantRattache(SituationRattache.MarieOuPacse, 2004));
        Assert.Throws<ArgumentException>(() => new EnfantRattache(SituationRattache.CelibataireSansEnfant, 2004, conjoint: new PersonneRattachee(2004)));
        Assert.Throws<ArgumentException>(() => new EnfantRattache(SituationRattache.CelibataireSansEnfant, 2004, petitsEnfantsExclusifs: 1));
        Assert.Throws<ArgumentException>(() => new EnfantRattache(SituationRattache.CelibataireChargeDeFamille, 2004, conjoint: new PersonneRattachee(2004)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new EnfantRattache(SituationRattache.CelibataireChargeDeFamille, 2004, petitsEnfantsExclusifs: -1));
        Assert.Throws<ArgumentException>(() => new EnfantRattache(SituationRattache.CelibataireChargeDeFamille, 2004));
        Assert.Throws<ArgumentOutOfRangeException>(() => new EnfantRattache((SituationRattache)9, 2004));
    }

    [Fact]
    public void Nombre_de_personnes_rattachees_enfant_conjoint_et_petits_enfants()
    {
        Assert.Equal(1, Couple(J()).NombrePersonnesRattachees);
        Assert.Equal(2, Couple(Marie()).NombrePersonnesRattachees);
        Assert.Equal(3, Couple(Marie(petits: 1)).NombrePersonnesRattachees);
        Assert.Equal(4, Couple(J(), Marie(petits: 1)).NombrePersonnesRattachees);
        Assert.Equal(2, Couple(ChargeDeFamille(petits: 1)).NombrePersonnesRattachees);
    }

    // ---- Abattement de 6 855 € par personne prise en charge (CGI art. 196 B al. 2 ; BOFiP § 420 ; SF p. 83 ; CI p. 370 note 2).

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 3)]
    [InlineData(2, 4)]
    public void Abattement_par_personne_enfant_conjoint_et_petits_enfants(int petits, int personnes)
    {
        var r = Calcul(Couple(Marie(petits: petits)));
        Assert.Equal(personnes * 6_855m, r.RevenuImposable.AbattementRattachement);
        Assert.Equal(70_000m - 7_000m - personnes * 6_855m, r.RevenuImposable.RevenuImposable);
    }

    [Fact]
    public void Un_enfant_J_n_ouvre_pas_l_abattement_196_B()
        => Assert.Equal(0m, Calcul(Couple(J())).RevenuImposable.AbattementRattachement);

    [Fact]
    public void Abattement_trace_par_personne_avec_reference_196_B()
    {
        var r = Calcul(Couple(Marie(petits: 1)));
        var lignes = r.RevenuImposable.Trace.Where(l => l.Libelle.Contains("Abattement de rattachement", StringComparison.Ordinal) && l.Montant == 6_855m).ToList();
        Assert.Equal(3, lignes.Count);
        Assert.All(lignes, l => Assert.Contains("196 B", l.Reference, StringComparison.Ordinal));
        Assert.Contains(lignes, l => l.Libelle.Contains("conjoint", StringComparison.Ordinal));
        Assert.Contains(lignes, l => l.Libelle.Contains("petit-enfant", StringComparison.Ordinal));
    }

    [Fact]
    public void Abattement_au_dela_du_revenu_ne_cree_jamais_de_revenu_imposable_negatif()
    {
        var f = new Foyer(
            new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(8_000m),
            enfantsRattaches: [Marie(petits: 2)]);
        var r = Calcul(f);
        Assert.Equal(0m, r.RevenuImposable.RevenuImposable);
        Assert.Equal(7_200m, r.RevenuImposable.AbattementRattachement);
        Assert.Contains(r.RevenuImposable.Trace, l => l.Libelle.Contains("ramené", StringComparison.Ordinal));
    }

    [Fact]
    public void Abattement_apres_l_abattement_special_157_bis_apprecie_sur_le_revenu_net_global()
    {
        // 157 bis : seuils appréciés sur le revenu net global AVANT l'abattement 196 B (CI p. 370 note 2).
        var f = new Foyer(
            new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(0m, null, 20_000m, PlusDe65Ans: true),
            enfantsRattaches: [Marie()]);
        var r = Calcul(f);
        // pensions 20 000 − 10 % = 18 000 : au-dessus de 17 670, en dessous de 28 430 : abattement 1 411 ; puis 13 710.
        Assert.Equal(1_411m, r.RevenuImposable.AbattementSpecial);
        Assert.Equal(13_710m, r.RevenuImposable.AbattementRattachement);
        Assert.Equal(18_000m - 1_411m - 13_710m, r.RevenuImposable.RevenuImposable);
    }

    // ---- Revenus des rattachés : colonne « personnes à charge », année entière, déduction de 10 % propre à chacun.

    [Fact]
    public void Revenus_du_rattache_ajoutes_au_foyer_avec_leur_propre_deduction()
    {
        var sans = Calcul(Couple(J()));
        var avec = Calcul(Couple(J(revenus: new RevenusPersonne(8_000m))));
        Assert.Equal(sans.RevenuImposable.RevenuBrutGlobal + 7_200m, avec.RevenuImposable.RevenuBrutGlobal);
        Assert.Contains(avec.RevenuImposable.Trace, l => l.Libelle.StartsWith("Enfant rattaché 1 — Salaires bruts", StringComparison.Ordinal) && l.Montant == 8_000m);
    }

    [Fact]
    public void Revenus_de_l_enfant_marie_et_de_son_conjoint_sont_ajoutes_avec_deduction_minimale_509()
    {
        var r = Calcul(Couple(Marie(revenus: new RevenusPersonne(6_000m), revenusConjoint: new RevenusPersonne(3_000m))));
        // 6 000 − 600 + 3 000 − 509 = 7 891 (golden R03) ; 70 000 − 7 000 + 7 891 = 70 891.
        Assert.Equal(70_891m, r.RevenuImposable.RevenuBrutGlobal);
        Assert.Contains(r.RevenuImposable.Trace, l => l.Libelle.StartsWith("Conjoint de l'enfant rattaché 1 — Salaires bruts", StringComparison.Ordinal));
    }

    [Fact]
    public void Pensions_du_rattache_beneficient_de_l_abattement_de_10_pour_cent_des_pensions()
    {
        var r = Calcul(Couple(J(revenus: new RevenusPersonne(0m, null, 6_855m))));
        Assert.Equal(70_000m - 7_000m + 6_855m - 686m, r.RevenuImposable.RevenuBrutGlobal);
    }

    [Fact]
    public void Frais_reels_du_rattache_remplacent_le_forfait_s_ils_le_depassent()
    {
        var r = Calcul(Couple(J(revenus: new RevenusPersonne(8_000m, 2_000m))));
        Assert.Equal(63_000m + 6_000m, r.RevenuImposable.RevenuBrutGlobal);
    }

    [Fact]
    public void Les_revenus_du_rattache_entrent_dans_le_denominateur_du_taux_de_prelevement_a_la_source()
    {
        var r = Calcul(Couple(J(revenus: new RevenusPersonne(8_000m))));
        Assert.Equal(78_000m, r.PrelevementSource!.TauxFoyer.DenominateurF);
    }

    // ---- Ancien combattant (195-1 f) : la demi-part est exclue avec un enfant à charge ou rattaché (J), le foyer reste accepté (brochure IR 2026, SF p. 79 ;
    // simulateur officiel, cas W1b, W2b, W3b, W4b ; fiche R10, V221 et V225, J52).

    private static SituationFoyer AncienCombattant(int exclusifs = 0, int alternes = 0, int j = 0)
        => new(SituationFamiliale.Celibataire, exclusifs, alternes, conditionDeclarant: ConditionPersonnelle.AncienCombattant, enfantsMajeursRattaches: j);

    private static readonly RevenusPersonne Pension60000 = new(0m, null, 60_000m, true);

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(0, 1, 0)]
    [InlineData(0, 0, 1)]
    public void Ancien_combattant_celibataire_avec_un_enfant_F_H_ou_J_est_accepte_sans_demi_part_ni_reduction(int exclusifs, int alternes, int j)
    {
        var enfantsJ = j == 1 ? new[] { J(revenus: new RevenusPersonne(0m)) } : [];
        var foyer = new Foyer(AncienCombattant(exclusifs, alternes, j), Pension60000, enfantsRattaches: enfantsJ);
        var temoin = new Foyer(
            new SituationFoyer(SituationFamiliale.Celibataire, exclusifs, alternes, enfantsMajeursRattaches: j), Pension60000, enfantsRattaches: enfantsJ);
        var r = Calcul(foyer);
        var rt = Calcul(temoin);
        Assert.Equal(rt.Impot.QuotientFamilial.NombreParts, r.Impot.QuotientFamilial.NombreParts);
        Assert.Equal(0m, r.Impot.QuotientFamilial.ReductionComplementaire);
        Assert.Equal(rt.ImpotNet, r.ImpotNet);
        Assert.DoesNotContain(r.Impot.QuotientFamilial.Parts.Majorations, m => m.Nature == NaturePlafond.InvaliditeAncienCombattant);
        var ligne = Assert.Single(r.Impot.QuotientFamilial.Parts.Trace, l => l.Libelle.StartsWith("Ancien combattant (art. 195-1 f) : demi-part non applicable", StringComparison.Ordinal));
        Assert.Equal(0m, ligne.Montant);
        Assert.Contains("brochure pratique IR 2026", ligne.Reference, StringComparison.Ordinal);
        Assert.Contains("V221", ligne.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Ancien_combattant_celibataire_avec_un_enfant_marie_N_seul_a_la_demi_part_et_la_reduction_complementaire()
    {
        // Alignement sur le simulateur (cas W3b : 1,5 part, RECOMP 1 162, impôt 2 690) ; le BOFiP § 420 donnerait W sans effet (V225, D61).
        var r = Calcul(new Foyer(AncienCombattant(), Pension60000, enfantsRattaches: [Marie()]));
        Assert.Equal(1.5m, r.Impot.QuotientFamilial.NombreParts);
        Assert.Equal(1_162m, decimal.Floor(r.Impot.QuotientFamilial.ReductionComplementaire));
        Assert.Equal(2_690m, r.ImpotNet);
        Assert.DoesNotContain(r.Impot.QuotientFamilial.Parts.Trace, l => l.Libelle.Contains("non applicable", StringComparison.Ordinal));
    }

    [Fact]
    public void Ancien_combattant_sans_enfant_ni_rattache_reste_accepte()
        => Assert.Equal(ConditionPersonnelle.AncienCombattant, new Foyer(
            new SituationFoyer(SituationFamiliale.Celibataire, conditionDeclarant: ConditionPersonnelle.AncienCombattant), new RevenusPersonne(35_000m))
            .Situation.ConditionDeclarant);

    [Fact]
    public void Veuf_avec_un_seul_enfant_N_n_a_pas_de_quotient_conjugal_une_part()
    {
        var f = new Foyer(new SituationFoyer(SituationFamiliale.Veuf), new RevenusPersonne(35_000m), enfantsRattaches: [Marie()]);
        var r = Calcul(f);
        Assert.Equal(1m, r.Impot.QuotientFamilial.NombreParts);
        Assert.DoesNotContain(r.Impot.QuotientFamilial.Parts.Majorations, m => m.Nature == NaturePlafond.Veuf);
    }
}
