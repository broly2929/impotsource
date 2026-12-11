using ImpotSource.Core;
using ImpotSource.Optimiseur;

namespace ImpotSource.Optimiseur.Tests;

/// <summary>
/// Comparaison « rattachement / pension / aucun des deux » pour un même enfant majeur (J51 passe B). Parents R10 du simulateur officiel (couple, 1AJ 40 000, 1BJ 30 000) ;
/// totaux officiels : R10 5 108, R01 3 740, R02 5 461, R11a 3 624, R11b 3 938, R11c 3 624 ; enfant seul R12a, R12b, R12c 0. Un total non couvert par un golden est un
/// calcul du moteur, pas un résultat officiel (indiqué dans chaque test).
/// </summary>
public class ComparaisonRattachementTests
{
    private static Foyer Parents(decimal salaires1 = 40_000m, decimal salaires2 = 30_000m, IReadOnlyList<PensionEnfantMajeur>? pensions = null, int autresPensions = 0)
        => new(
            new SituationFoyer(SituationFamiliale.Marie), new RevenusPersonne(Salaires: salaires1), new RevenusPersonne(Salaires: salaires2),
            charges: new ChargesDeductibles(PensionsEnfantsMajeurs: pensions, AutresPensionsAlimentaires: autresPensions),
            reductionsCredits: new ReductionsCreditsFoyer(Case0DA: 1975, Case0DB: 1977));

    private static EnfantRattache Enfant(decimal salaires = 8_000m, int naissance = 2004)
        => new(SituationRattache.CelibataireSansEnfant, naissance, revenus: new RevenusPersonne(Salaires: salaires));

    private static ResultatComparaisonRattachement Comparer(
        Foyer parents, EnfantRattache enfant, decimal? pension = null, bool seul = false, bool forfait = false)
        => ComparaisonRattachement.Comparer(new EntreeComparaisonRattachement(parents, enfant, pension, seul, forfait), Outils.Params);

    private static OptionRattachement Option(ResultatComparaisonRattachement r, string code) => r.Options.Single(o => o.Code == code);

    private static void TotauxEgaux(OptionRattachement o, decimal parents, decimal enfant)
    {
        Assert.True(o.Calculable, o.Motif);
        Assert.Equal(parents, o.TotalParents);
        Assert.Equal(enfant, o.TotalEnfant);
        Assert.Equal(parents + enfant, o.TotalDesDeuxFoyers);
    }

    [Fact]
    public void Pension_plus_basse__enfant_ne_en_2004_1AJ_8000_pension_6855()
    {
        // Totaux officiels : A = R02 (5 461), B = R11a (3 624) + R12b (0), C = R10 (5 108) + R12a (0).
        var r = Comparer(Parents(), Enfant(), pension: 6_855m);
        TotauxEgaux(Option(r, CodesOptionRattachement.Rattachement), 5_461m, 0m);
        TotauxEgaux(Option(r, CodesOptionRattachement.Pension), 3_624m, 0m);
        TotauxEgaux(Option(r, CodesOptionRattachement.AucunDesDeux), 5_108m, 0m);
        Assert.Equal(353m, Option(r, CodesOptionRattachement.Rattachement).EcartAvecAucunDesDeux);
        Assert.Equal(-1_484m, Option(r, CodesOptionRattachement.Pension).EcartAvecAucunDesDeux);
        Assert.Equal(0m, Option(r, CodesOptionRattachement.AucunDesDeux).EcartAvecAucunDesDeux);
        Assert.Equal(new[] { CodesOptionRattachement.Pension }, r.OptionsAuTotalLePlusBas);
        Assert.Equal(new[] { CodesOptionRattachement.Pension }, r.Options.Where(o => o.TotalLePlusBas).Select(o => o.Code));
    }

    [Fact]
    public void Rattachement_plus_bas__enfant_sans_revenus_et_pension_faible_de_4000()
    {
        // A = R01 officiel (3 740) ; C = R10 officiel (5 108) ; B : parents = R11b officiel (3 938), enfant (1AO 4 000 seule) = calcul du moteur, pas un résultat officiel.
        var r = Comparer(Parents(), Enfant(salaires: 0m), pension: 4_000m);
        TotauxEgaux(Option(r, CodesOptionRattachement.Rattachement), 3_740m, 0m);
        TotauxEgaux(Option(r, CodesOptionRattachement.Pension), 3_938m, 0m);
        TotauxEgaux(Option(r, CodesOptionRattachement.AucunDesDeux), 5_108m, 0m);
        Assert.Equal(new[] { CodesOptionRattachement.Rattachement }, r.OptionsAuTotalLePlusBas);
    }

    [Fact]
    public void Egalite__parents_non_imposables_toutes_les_options_a_egalite_sont_citees()
    {
        // Calcul du moteur, pas un résultat officiel : aucun impôt dans aucune des trois options.
        var r = Comparer(Parents(10_000m, 5_000m), Enfant(salaires: 0m), pension: 3_000m);
        foreach (var code in new[] { CodesOptionRattachement.Rattachement, CodesOptionRattachement.Pension, CodesOptionRattachement.AucunDesDeux })
        {
            TotauxEgaux(Option(r, code), 0m, 0m);
        }

        Assert.Equal(
            new[] { CodesOptionRattachement.Rattachement, CodesOptionRattachement.Pension, CodesOptionRattachement.AucunDesDeux }, r.OptionsAuTotalLePlusBas);
        Assert.Contains("égalité", r.Synthese, StringComparison.Ordinal);
        Assert.All(r.Options, o => Assert.Contains(o.Libelle, r.Synthese, StringComparison.Ordinal));
    }

    [Fact]
    public void Une_seule_option_calculable__elle_seule_est_citee_au_total_le_plus_bas()
    {
        // Pension non saisie et enfant non rattachable : seule l'option C est calculée.
        var r = Comparer(Parents(), Enfant(naissance: 2003));
        Assert.Equal(new[] { CodesOptionRattachement.AucunDesDeux }, r.OptionsAuTotalLePlusBas);
        Assert.False(Option(r, CodesOptionRattachement.Rattachement).TotalLePlusBas);
    }

    [Fact]
    public void Pension_au_dessus_du_plafond__8000_saisis_6855_deduits_et_percus_par_l_enfant()
    {
        // Parents = R11c officiel (3 624), enfant = R12b officiel (0) : pension perçue = montant déduit, non le montant saisi.
        var r = Comparer(Parents(), Enfant(), pension: 8_000m);
        var b = Option(r, CodesOptionRattachement.Pension);
        TotauxEgaux(b, 3_624m, 0m);
        Assert.Equal(8_000m, b.PensionSaisie);
        Assert.Equal(6_855m, b.PensionDeduite);
        Assert.Equal(6_855m, b.PensionPercueParEnfant);
        Assert.Equal(6_855m, b.Enfant!.Foyer!.Declarant1.PensionsAlimentairesPercues);
        Assert.Equal(new[] { new PensionEnfantMajeur(8_000m) }, b.Parents!.Foyer!.Charges!.PensionsEnfantsMajeurs);
    }

    [Fact]
    public void Pension_sous_le_plafond__percue_egale_au_montant_saisi()
    {
        var b = Option(Comparer(Parents(), Enfant(), pension: 4_000m), CodesOptionRattachement.Pension);
        Assert.Equal(4_000m, b.PensionDeduite);
        Assert.Equal(4_000m, b.PensionPercueParEnfant);
    }

    [Fact]
    public void Pension_et_autres_pensions_du_foyer__la_deduction_lue_est_celle_de_la_ligne_ajoutee()
    {
        // Le foyer des parents porte déjà une pension 6EL de 5 000 (autre enfant) : elle reste, celle de l'option B s'ajoute (ligne 2 de la trace du moteur).
        var parents = Parents(pensions: [new PensionEnfantMajeur(5_000m)], autresPensions: 1_000);
        var b = Option(Comparer(parents, Enfant(), pension: 8_000m), CodesOptionRattachement.Pension);
        Assert.Equal(6_855m, b.PensionDeduite);
        Assert.Equal(6_855m, b.PensionPercueParEnfant);
        var pensions = b.Parents!.Foyer!.Charges!.PensionsEnfantsMajeurs!;
        Assert.Equal(new[] { new PensionEnfantMajeur(5_000m), new PensionEnfantMajeur(8_000m) }, pensions);
        Assert.Equal(1_000m, b.Parents.Foyer.Charges.AutresPensionsAlimentaires);
        // Les options A et C n'ajoutent aucune pension.
        Assert.Equal(new[] { new PensionEnfantMajeur(5_000m) }, Option(Comparer(parents, Enfant(), pension: 8_000m), CodesOptionRattachement.Rattachement).Parents!.Foyer!.Charges!.PensionsEnfantsMajeurs);
    }

    [Fact]
    public void Enfant_non_rattachable__A_non_calculable_avec_le_motif_du_moteur_B_et_C_calcules()
    {
        var r = Comparer(Parents(), Enfant(naissance: 2003), pension: 6_855m);
        var a = Option(r, CodesOptionRattachement.Rattachement);
        Assert.False(a.Calculable);
        Assert.Contains("né en 2003", a.Motif, StringComparison.Ordinal);
        Assert.Contains("6-3", a.Motif, StringComparison.Ordinal);
        Assert.Null(a.EcartAvecAucunDesDeux);
        Assert.False(a.TotalLePlusBas);
        Assert.True(Option(r, CodesOptionRattachement.Pension).Calculable);
        Assert.True(Option(r, CodesOptionRattachement.AucunDesDeux).Calculable);
        Assert.Equal(new[] { CodesOptionRattachement.Pension }, r.OptionsAuTotalLePlusBas);
    }

    [Fact]
    public void Aucune_pension_saisie__B_non_calculable_et_pas_de_B_prime_sans_hypothese()
    {
        foreach (var pension in new decimal?[] { null, 0m })
        {
            var r = Comparer(Parents(), Enfant(), pension);
            var b = Option(r, CodesOptionRattachement.Pension);
            Assert.False(b.Calculable);
            Assert.Equal("aucune pension saisie", b.Motif);
            Assert.DoesNotContain(r.Options, o => o.Code == CodesOptionRattachement.PensionForfaitHebergement);
            Assert.Equal(3, r.Options.Count);
        }
    }

    [Fact]
    public void Hypothese_forfait_d_hebergement__B_prime_calculee_a_4075_et_nommee_hypothese()
    {
        // Calcul du moteur, pas un résultat officiel : parents avec 6EL 4 075, enfant avec 1AO 4 075.
        var r = Comparer(Parents(), Enfant(), forfait: true);
        var bPrime = Option(r, CodesOptionRattachement.PensionForfaitHebergement);
        Assert.True(bPrime.Calculable, bPrime.Motif);
        Assert.True(bPrime.EstHypothese);
        Assert.Contains("hypothèse : forfait d'hébergement", bPrime.Libelle, StringComparison.Ordinal);
        Assert.Equal(4_075m, bPrime.PensionSaisie);
        Assert.Equal(4_075m, bPrime.PensionDeduite);
        Assert.Equal(4_075m, bPrime.PensionPercueParEnfant);
        var attendu = ImpotSource.Core.ImpotFoyer.Calculer(
            Parents(pensions: [new PensionEnfantMajeur(4_075m)]), Outils.Params).PrelevementSource!.Regularisation;
        Assert.Equal(attendu.ImpotDu + attendu.PrelevementsSociauxDus, bPrime.TotalParents);
        Assert.False(Option(r, CodesOptionRattachement.Pension).Calculable);
        Assert.False(Option(r, CodesOptionRattachement.Rattachement).EstHypothese);
    }

    [Fact]
    public void Hypothese_forfait_d_hebergement_en_plus_d_une_pension_saisie__B_et_B_prime_distinctes()
    {
        var r = Comparer(Parents(), Enfant(), pension: 6_855m, forfait: true);
        Assert.Equal(4, r.Options.Count);
        Assert.Equal(6_855m, Option(r, CodesOptionRattachement.Pension).PensionSaisie);
        Assert.Equal(4_075m, Option(r, CodesOptionRattachement.PensionForfaitHebergement).PensionSaisie);
        Assert.False(Option(r, CodesOptionRattachement.Pension).EstHypothese);
        Assert.Equal(
            new[] { CodesOptionRattachement.Rattachement, CodesOptionRattachement.Pension, CodesOptionRattachement.PensionForfaitHebergement, CodesOptionRattachement.AucunDesDeux },
            r.Options.Select(o => o.Code));
    }

    private static EnfantRattache EnfantMarie(decimal salaires = 8_000m)
        => new(SituationRattache.MarieOuPacse, 2004, revenus: new RevenusPersonne(Salaires: salaires), conjoint: new PersonneRattachee(2003, Revenus: new RevenusPersonne(Salaires: 3_000m)));

    [Fact]
    public void Enfant_marie__foyer_propre_en_couple_pension_percue_portee_par_le_declarant_1_et_plafond_double_si_le_parent_participe_seul()
    {
        var sansIndicateur = Option(Comparer(Parents(), EnfantMarie(), pension: 13_710m), CodesOptionRattachement.Pension);
        Assert.Equal(6_855m, sansIndicateur.PensionDeduite);
        var avec = Option(Comparer(Parents(), EnfantMarie(), pension: 13_710m, seul: true), CodesOptionRattachement.Pension);
        Assert.True(avec.Calculable, avec.Motif);
        Assert.Equal(13_710m, avec.PensionDeduite);
        Assert.Equal(13_710m, avec.PensionPercueParEnfant);
        Assert.Equal(new[] { new PensionEnfantMajeur(13_710m, PlafondDouble: true) }, avec.Parents!.Foyer!.Charges!.PensionsEnfantsMajeurs);
        var foyerEnfant = avec.Enfant!.Foyer!;
        Assert.Equal(SituationFamiliale.Marie, foyerEnfant.Situation.Situation);
        Assert.Equal(13_710m, foyerEnfant.Declarant1.PensionsAlimentairesPercues);
        Assert.Equal(8_000m, foyerEnfant.Declarant1.Salaires);
        Assert.Equal(0m, foyerEnfant.Declarant2!.PensionsAlimentairesPercues);
        Assert.Equal(3_000m, foyerEnfant.Declarant2.Salaires);
        Assert.Equal(2004, foyerEnfant.ReductionsCredits.Case0DA);
        Assert.Equal(2003, foyerEnfant.ReductionsCredits.Case0DB);
    }

    [Fact]
    public void Enfant_celibataire_sans_enfant__l_indicateur_n_ouvre_pas_de_plafond_double()
    {
        var b = Option(Comparer(Parents(), Enfant(), pension: 13_710m, seul: true), CodesOptionRattachement.Pension);
        Assert.Equal(6_855m, b.PensionDeduite);
        Assert.Equal(new[] { new PensionEnfantMajeur(13_710m, PlafondDouble: false) }, b.Parents!.Foyer!.Charges!.PensionsEnfantsMajeurs);
    }

    [Fact]
    public void Enfant_charge_de_famille__foyer_propre_celibataire_case_T_avec_ses_enfants_a_charge_et_plafond_double()
    {
        var enfant = new EnfantRattache(SituationRattache.CelibataireChargeDeFamille, 2004, revenus: new RevenusPersonne(Salaires: 8_000m), petitsEnfantsExclusifs: 2);
        var r = Comparer(Parents(), enfant, pension: 13_710m, seul: true);
        var b = Option(r, CodesOptionRattachement.Pension);
        Assert.True(b.Calculable, b.Motif);
        Assert.Equal(13_710m, b.PensionDeduite);
        var foyer = b.Enfant!.Foyer!;
        Assert.Equal(SituationFamiliale.Celibataire, foyer.Situation.Situation);
        Assert.True(foyer.Situation.CaseT);
        Assert.Equal(2, foyer.Situation.EnfantsExclusifs);
        Assert.Equal(13_710m, foyer.Declarant1.PensionsAlimentairesPercues);
        Assert.Equal(2004, foyer.ReductionsCredits.Case0DA);
        // Option A : rattachement en case N, l'enfant n'a pas de foyer propre.
        var a = Option(r, CodesOptionRattachement.Rattachement);
        Assert.True(a.Calculable, a.Motif);
        Assert.Null(a.Enfant);
        Assert.Single(a.Parents!.Foyer!.EnfantsRattaches);
        // Option C : le même foyer propre sans pension.
        Assert.Equal(0m, Option(r, CodesOptionRattachement.AucunDesDeux).Enfant!.Foyer!.Declarant1.PensionsAlimentairesPercues);
    }

    [Fact]
    public void Option_A__l_enfant_est_rattache_et_n_a_pas_de_foyer_propre()
    {
        var a = Option(Comparer(Parents(), Enfant(), pension: 6_855m), CodesOptionRattachement.Rattachement);
        Assert.Null(a.Enfant);
        Assert.Equal(0m, a.TotalEnfant);
        Assert.Equal(1, a.Parents!.Foyer!.Situation.EnfantsMajeursRattaches);
        Assert.Equal(new[] { Enfant() }, a.Parents.Foyer.EnfantsRattaches);
        Assert.Empty(a.Parents.Foyer.Charges!.PensionsEnfantsMajeurs!);
        Assert.Equal(0m, a.PensionDeduite);
        Assert.Equal(0m, a.PensionPercueParEnfant);
    }

    [Fact]
    public void Option_C__parents_inchanges_et_enfant_imposé_seul_sans_pension_ni_rattachement()
    {
        var parents = Parents();
        var c = Option(Comparer(parents, Enfant(), pension: 6_855m), CodesOptionRattachement.AucunDesDeux);
        Assert.Equal(parents, c.Parents!.Foyer);
        var f = c.Enfant!.Foyer!;
        Assert.Equal(SituationFamiliale.Celibataire, f.Situation.Situation);
        Assert.Equal(8_000m, f.Declarant1.Salaires);
        Assert.Equal(0m, f.Declarant1.PensionsAlimentairesPercues);
        Assert.Equal(2004, f.ReductionsCredits.Case0DA);
        Assert.Empty(f.EnfantsRattaches);
    }

    [Fact]
    public void La_trace_du_moteur_de_chaque_foyer_est_conservee()
    {
        var r = Comparer(Parents(), Enfant(), pension: 6_855m);
        foreach (var o in r.Options)
        {
            Assert.NotEmpty(o.Parents!.Trace);
            Assert.Equal(Outils.TraceMoteur(ImpotSource.Core.ImpotFoyer.Calculer(o.Parents.Foyer!, Outils.Params)), o.Parents.Trace);
            if (o.Enfant is { } e)
            {
                Assert.Equal(Outils.TraceMoteur(ImpotSource.Core.ImpotFoyer.Calculer(e.Foyer!, Outils.Params)), e.Trace);
            }
        }
    }

    [Fact]
    public void Foyer_d_enfant_refuse_par_le_moteur__option_non_calculable_avec_son_motif()
    {
        // Enfant marié dont les deux membres perçoivent des pensions : avec la pension alimentaire perçue (1AO), le plafond de l'abattement de 10 % est atteint, cas V219 refusé
        // par le moteur (motif conservé) ; sans pension perçue (option C) et en rattachement (option A) le foyer est calculé.
        var enfant = new EnfantRattache(
            SituationRattache.MarieOuPacse, 2004, revenus: new RevenusPersonne(Pensions: 20_000m), conjoint: new PersonneRattachee(2004, Revenus: new RevenusPersonne(Pensions: 20_000m)));
        var r = Comparer(Parents(), enfant, pension: 6_855m);
        var b = Option(r, CodesOptionRattachement.Pension);
        Assert.False(b.Calculable);
        Assert.StartsWith("Foyer de l'enfant : ", b.Motif, StringComparison.Ordinal);
        Assert.Contains("V219", b.Motif, StringComparison.Ordinal);
        Assert.Null(b.EcartAvecAucunDesDeux);
        Assert.DoesNotContain(CodesOptionRattachement.Pension, r.OptionsAuTotalLePlusBas);
        Assert.True(Option(r, CodesOptionRattachement.Rattachement).Calculable);
        Assert.True(Option(r, CodesOptionRattachement.AucunDesDeux).Calculable);
    }

    [Fact]
    public void Les_options_non_calculables_ne_figurent_ni_dans_le_total_le_plus_bas_ni_dans_les_ecarts()
    {
        var r = Comparer(Parents(), Enfant(naissance: 2003));
        var a = Option(r, CodesOptionRattachement.Rattachement);
        Assert.Equal(0m, a.TotalDesDeuxFoyers);
        Assert.False(a.TotalLePlusBas);
        Assert.Null(a.EcartAvecAucunDesDeux);
    }

    [Fact]
    public void La_liste_de_ce_qui_n_est_pas_pris_en_compte_est_fixe_et_mot_pour_mot()
    {
        string[] attendu =
        {
            "Aides sociales et bourses de l'enfant (bourses sur critères sociaux, aides au logement) : non prises en compte.",
            "Coût réel de la pension versée : seul l'impôt est comparé.",
            "Condition d'état de besoin de l'enfant et réalité des versements : non contrôlées.",
            "Effets hors impôt sur le revenu (taxe foncière, prestations) : non pris en compte.",
            "Non-cumul du rattachement et de la pension pour le même enfant la même année : les options s'excluent l'une l'autre.",
            "Réductions et crédits d'impôt liés aux enfants (frais de scolarité, emploi à domicile) : non recalculés.",
        };
        Assert.Equal(attendu, Comparer(Parents(), Enfant(), pension: 6_855m).NonPrisEnCompte);
        Assert.Equal(attendu, Comparer(Parents(), Enfant(naissance: 2003)).NonPrisEnCompte);
        Assert.Equal(attendu, ComparaisonRattachement.NonPrisEnCompte);
    }

    [Fact]
    public void La_mention_legale_est_celle_de_l_optimiseur()
        => Assert.Equal(Optimiseur.MentionLegale, Comparer(Parents(), Enfant(), pension: 6_855m).MentionLegale);

    [Fact]
    public void La_comparaison_est_deterministe()
    {
        static object Projection(ResultatComparaisonRattachement r) => new
        {
            Options = r.Options.Select(o => (o.Code, o.Libelle, o.Calculable, o.Motif, o.TotalParents, o.TotalEnfant, o.TotalDesDeuxFoyers, o.EcartAvecAucunDesDeux, o.PensionDeduite, o.TotalLePlusBas)).ToList(),
            r.Synthese,
            Bas = r.OptionsAuTotalLePlusBas.ToList(),
            Trace = r.Options.SelectMany(o => (o.Parents?.Trace ?? []).Concat(o.Enfant?.Trace ?? [])).ToList(),
        };

        var un = Projection(Comparer(Parents(), Enfant(), pension: 6_855m, forfait: true));
        var deux = Projection(Comparer(Parents(), Enfant(), pension: 6_855m, forfait: true));
        Assert.Equal(un.ToString(), deux.ToString());
        Assert.Equal(
            Comparer(Parents(), Enfant(), pension: 6_855m).Options.Select(o => o.TotalDesDeuxFoyers),
            Comparer(Parents(), Enfant(), pension: 6_855m).Options.Select(o => o.TotalDesDeuxFoyers));
    }

    [Fact]
    public void Le_foyer_des_parents_saisi_n_est_pas_modifie()
    {
        var parents = Parents();
        var copie = parents with { };
        Comparer(parents, Enfant(), pension: 6_855m, forfait: true);
        Assert.Equal(copie, parents);
        Assert.Empty(parents.EnfantsRattaches);
    }

    [Fact]
    public void Sans_pas_ou_sans_parametres_de_rattachement_la_comparaison_est_refusee()
    {
        var entree = new EntreeComparaisonRattachement(Parents(), Enfant(), 6_855m);
        Assert.Throws<ArgumentException>(() => ComparaisonRattachement.Comparer(entree, Outils.ParamsSansPas));
        var p = Outils.Params;
        var sansRattachement = new ParametresFoyer(p.Impot, p.RevenuImposable, p.Cehr, p.Cdhr, p.Categories, p.ReductionsCredits, p.Pas, null);
        Assert.Throws<ArgumentException>(() => ComparaisonRattachement.Comparer(entree, sansRattachement));
        Assert.Throws<ArgumentNullException>(() => ComparaisonRattachement.Comparer(null!, Outils.Params));
    }

    [Fact]
    public void Une_pension_saisie_negative_ou_non_entiere_est_refusee_a_l_entree()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new EntreeComparaisonRattachement(Parents(), Enfant(), -1m));
        Assert.Throws<ArgumentException>(() => new EntreeComparaisonRattachement(Parents(), Enfant(), 100.5m));
    }

    [Fact]
    public void Le_forfait_est_double_pour_un_enfant_marie_ou_pacse_et_borne_par_le_plafond_du_moteur()
    {
        // Forfait 4 075 × 2 = 8 150 ; sans l'indicateur de participation seule, le plafond du moteur (6 855) borne la déduction ; avec l'indicateur il la laisse entière.
        var sans = Option(Comparer(Parents(), EnfantMarie(), forfait: true), CodesOptionRattachement.PensionForfaitHebergement);
        Assert.Equal(8_150m, sans.PensionSaisie);
        Assert.Equal(6_855m, sans.PensionDeduite);
        var avec = Option(Comparer(Parents(), EnfantMarie(), seul: true, forfait: true), CodesOptionRattachement.PensionForfaitHebergement);
        Assert.Equal(8_150m, avec.PensionSaisie);
        Assert.Equal(8_150m, avec.PensionDeduite);
        Assert.Equal(8_150m, avec.PensionPercueParEnfant);
    }
}
