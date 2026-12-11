using System.Text.RegularExpressions;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Détail des revenus de l'avis d'impôt sur le revenu du millésime (J54, étape 2a ; D73 partie 2) : aucune source admise ne décrit la mise en page de l'avis, donc aucune ligne n'est « sans ambiguïté ». Les lignes
/// défendables sont proposées <b>non cochées</b> (<see cref="ValeurAvis.MotifNonProposee"/> non nul) avec une phrase fixe ; les autres sont montrées en contrôle seul ou ne sont pas proposées. Foyer fictif, aucun montant réel.
/// </summary>
public class DetailDesRevenusAvisImpotRevenuTests
{
    private static readonly Regex CaseIr = new("^[0-9][A-Z]{2}$", RegexOptions.CultureInvariant);

    private static ResultatAvisImpotRevenu Lire(AvisImpotRevenuFictif avis)
    {
        var r = AvisIr.LireAvecParametres(avis);
        Assert.True(r.EstReconnu, r.Message);
        return r;
    }

    /// <summary>
    /// Valeurs proposées à une case de l'impôt sur le revenu ou à la situation : applicables (hors contrôle seul), avec leur code. J55 : les lignes « non lue » / « non proposée » (identifiant « detail-etat-… », sans valeur) sont montrées en
    /// relecture avec le code de leur case mais ne sont pas des propositions ; elles sont éprouvées par <see cref="Etats"/>.
    /// </summary>
    private static List<ValeurAvis> Propositions(ResultatAvisImpotRevenu r) =>
        [.. r.Valeurs.Where(v => !v.ControleSeul && !v.PosteId.StartsWith("detail-etat-", StringComparison.Ordinal) && (CaseIr.IsMatch(v.Cle) || v.Cle == "Situation"))];

    /// <summary>Lignes « non lue : … » / « non proposée : … » du détail (J55) : sans valeur, jamais cochables, avec la case de leur ligne.</summary>
    private static List<ValeurAvis> Etats(ResultatAvisImpotRevenu r) => [.. r.Valeurs.Where(v => v.PosteId.StartsWith("detail-etat-", StringComparison.Ordinal))];

    private static ValeurAvis Proposee(ResultatAvisImpotRevenu r, string code) => Assert.Single(Propositions(r), v => v.Cle == code);

    private static void AssertAucune(ResultatAvisImpotRevenu r, string code) => Assert.DoesNotContain(Propositions(r), v => v.Cle == code);

    private static AvisImpotRevenuFictif.LigneDetail Ligne(AvisImpotRevenuFictif avis, string libelle) => Assert.Single(avis.Detail!, l => l.Libelle == libelle);

    private static void Remplacer(AvisImpotRevenuFictif avis, string libelle, AvisImpotRevenuFictif.LigneDetail nouvelle) => avis.Detail![avis.Detail.IndexOf(Ligne(avis, libelle))] = nouvelle;

    private static AvisImpotRevenuFictif Foyer() => AvisImpotRevenuFictif.FoyerFictifJ54();

    private const string MotifNatureIllisible = "La nature de cette ligne (abattement ou déficit) n'est pas lisible sur l'avis : aucune case n'est proposée ; saisissez vos locations meublées dans le module Location meublée.";

    /// <summary>Première ligne des locations meublées (libellé sur deux lignes, dernier mot masqué) : abattement ou déficit, on ne sait pas.</summary>
    private static AvisImpotRevenuFictif.LigneDetail LmLigne1(AvisImpotRevenuFictif avis) => Assert.Single(avis.Detail!, l => l.Libelle.StartsWith("Revenus des locations meublées\n", StringComparison.Ordinal) && !l.Libelle.EndsWith("imposables", StringComparison.Ordinal));

    private static AvisImpotRevenuFictif.LigneDetail LmImposables(AvisImpotRevenuFictif avis) => Assert.Single(avis.Detail!, l => l.Libelle.StartsWith("Revenus des locations meublées\n", StringComparison.Ordinal) && l.Libelle.EndsWith("imposables", StringComparison.Ordinal));

    private static void PoserLm(AvisImpotRevenuFictif avis, string d1Ligne1, string d2Ligne1, string d1Imposable, string d2Imposable)
    {
        var l1 = LmLigne1(avis);
        avis.Detail![avis.Detail.IndexOf(l1)] = l1 with { D1 = d1Ligne1, D2 = d2Ligne1 };
        var li = LmImposables(avis);
        avis.Detail[avis.Detail.IndexOf(li)] = li with { D1 = d1Imposable, D2 = d2Imposable };
    }

    // --- Le rejeu du foyer fictif --------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Le_foyer_fictif_propose_exactement_ces_cases_toutes_non_cochees_avec_leur_motif()
    {
        var r = Lire(Foyer());

        var attendu = new Dictionary<string, decimal> { ["1AJ"] = 45000m, ["1BJ"] = 30000m, ["1BK"] = 4000m, ["5NI"] = 5000m, ["7EA"] = 1m, ["7EC"] = 1m, ["0CF"] = 2m };
        var proposees = Propositions(r).Where(v => v.Cle != "Situation").ToDictionary(v => v.Cle, v => v.Valeur!.Value);
        Assert.Equal(attendu.OrderBy(x => x.Key), proposees.OrderBy(x => x.Key));
        Assert.All(Propositions(r), v =>
        {
            Assert.NotNull(v.MotifNonProposee);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.False(v.ControleSeul);
            Assert.True(v.Page > 0);
        });
        Assert.Equal("M", Proposee(r, "Situation").TexteProposee);
    }

    [Fact]
    public void Toute_ligne_d_etat_est_sans_valeur_hors_controle_et_son_motif_est_une_phrase_fixe_sans_montant()
    {
        var etats = new[] { Foyer(), new AvisImpotRevenuFictif(), new AvisImpotRevenuFictif { DeuxDeclarants = false } }.SelectMany(a => Etats(Lire(a))).ToList();

        Assert.Contains(etats, v => v.Cle == "1AK" && v.Motif == "non proposée : déduction égale au forfait de 10 %, aucune case à saisir");
        Assert.All(etats, v =>
        {
            Assert.Null(v.Valeur);
            Assert.False(v.ControleSeul);
            Assert.Matches("^non (lue|proposée) : ", v.Motif);
            Assert.DoesNotContain(v.Motif!.Replace("10 %", string.Empty, StringComparison.Ordinal), char.IsAsciiDigit);
        });
    }

    [Fact]
    public void Les_phrases_de_motif_sont_fixes_et_sans_montant()
    {
        var r = Lire(Foyer());

        Assert.Equal("Ce montant peut regrouper plusieurs cases de salaires (1AJ, 1AP, 1AA, 1GB, 1GF, 1AG, 1AF) ; vérifiez la case 1AJ sur votre déclaration.", Proposee(r, "1AJ").MotifNonProposee);
        Assert.Equal("Ce montant peut regrouper plusieurs cases de salaires du déclarant 2 ; vérifiez la case 1BJ sur votre déclaration.", Proposee(r, "1BJ").MotifNonProposee);
        Assert.Equal("La déduction diffère du forfait de 10 % calculé sur les salaires lus : des frais réels ont été déclarés ; vérifiez la case 1BK sur votre déclaration.", Proposee(r, "1BK").MotifNonProposee);
        Assert.Equal("La catégorie (meublé de tourisme classé, non classé, autres, soumis aux contributions sociales) n'apparaît pas sur l'avis ; vérifiez la case 5NI sur votre déclaration.", Proposee(r, "5NI").MotifNonProposee);
        Assert.Equal("Le niveau d'études se déduit du montant de la réduction ; vérifiez les cases 7EA, 7EC et 7EF sur votre déclaration.", Proposee(r, "7EA").MotifNonProposee);
        Assert.Equal(Proposee(r, "7EA").MotifNonProposee, Proposee(r, "7EC").MotifNonProposee);
        Assert.All(Propositions(r), v => Assert.Equal(v.MotifNonProposee, v.Motif));
        Assert.Contains("Les années de naissance ne figurent pas sur l'avis : saisissez-les dans l'onglet Foyer.", r.Rappels);
    }

    [Fact]
    public void Ce_que_l_avis_ne_donne_jamais_n_est_propose_a_aucune_case()
    {
        var r = Lire(Foyer());
        Assert.Equal(45000m, Proposee(r, "1AJ").Valeur); // témoin : la lecture propose bien des cases

        foreach (var code in new[] { "1AK", "1AS", "1BS", "5GA", "5GJ", "8HV", "8IV", "0DA", "0DB", "5OI", "5NH", "5OH", "8EA", "7EF" })
        {
            AssertAucune(r, code);
        }
    }

    // --- Salaires et déduction -----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Une_deduction_egale_au_forfait_de_10_pour_cent_des_salaires_lus_est_un_controle_seul_sans_case_1AK()
    {
        var r = Lire(Foyer());

        var v = AvisIr.V(r, "detail-deduction-declarant-1");
        Assert.True(v.ControleSeul);
        Assert.Equal(4500m, v.Valeur);
        Assert.Contains("forfait de 10 %", v.Motif, StringComparison.Ordinal);
        AssertAucune(r, "1AK");
    }

    [Fact]
    public void Une_deduction_superieure_au_forfait_propose_1AK_en_valeur_absolue()
    {
        var avis = Foyer();
        Remplacer(avis, "Déduction 10 % ou frais réels", new("Déduction 10 % ou frais réels", "-6 000", "-4 000", "-10 000"));

        var r = Lire(avis);

        Assert.Equal(6000m, Proposee(r, "1AK").Valeur);
        Assert.Equal("La déduction diffère du forfait de 10 % calculé sur les salaires lus : des frais réels ont été déclarés ; vérifiez la case 1AK sur votre déclaration.", Proposee(r, "1AK").MotifNonProposee);
    }

    [Fact]
    public void Le_minimum_et_le_plafond_du_forfait_viennent_des_parametres_du_millesime()
    {
        // Salaires de 1 000 : le forfait est le minimum (limité aux salaires) ; salaires de 200 000 : le forfait est plafonné. Une déduction égale à ce forfait n'est jamais une case.
        var avis = Foyer();
        Remplacer(avis, "Salaires", new("Salaires", "1 000", "200 000", "201 000"));
        var parametres = AvisIr.Parametres;
        var minimum = ImpotSource.Core.DeductionSalaires.Calculer("x", new ImpotSource.Core.RevenusPersonne(1000m, null, 0m, false), parametres.RevenuImposable).Deduction;
        var plafond = ImpotSource.Core.DeductionSalaires.Calculer("x", new ImpotSource.Core.RevenusPersonne(200000m, null, 0m, false), parametres.RevenuImposable).Deduction;
        Remplacer(avis, "Déduction 10 % ou frais réels", new("Déduction 10 % ou frais réels", "-" + minimum.ToString("0", System.Globalization.CultureInfo.InvariantCulture), "-" + plafond.ToString("0", System.Globalization.CultureInfo.InvariantCulture), string.Empty));

        var r = Lire(avis);

        AssertAucune(r, "1AK");
        AssertAucune(r, "1BK");
        Assert.True(AvisIr.V(r, "detail-deduction-declarant-1").ControleSeul);
        Assert.True(AvisIr.V(r, "detail-deduction-declarant-2").ControleSeul);
    }

    [Fact]
    public void Une_deduction_imprimee_positive_ou_sans_salaires_lus_n_est_jamais_une_case()
    {
        Assert.Equal(4000m, Proposee(Lire(Foyer()), "1BK").Valeur); // témoin
        var positive = Foyer();
        Remplacer(positive, "Déduction 10 % ou frais réels", new("Déduction 10 % ou frais réels", "6 000", "4 000", string.Empty));
        Assert.DoesNotContain(Propositions(Lire(positive)), v => v.Cle is "1AK" or "1BK");

        var sansSalaires = Foyer();
        sansSalaires.Detail!.RemoveAll(l => l.Libelle == "Salaires");
        var r = Lire(sansSalaires);
        Assert.DoesNotContain(Propositions(r), v => v.Cle is "1AJ" or "1BJ" or "1AK" or "1BK");
    }

    [Fact]
    public void Un_libelle_de_salaires_en_double_est_ambigu_et_ne_propose_rien()
    {
        var avis = Foyer();
        avis.Detail!.Insert(1, new("Salaires", "11 111", "22 222", string.Empty));

        var r = Lire(avis);

        Assert.DoesNotContain(Propositions(r), v => v.Cle is "1AJ" or "1BJ" or "1AK" or "1BK");
        var ambigu = Assert.Single(r.Valeurs, v => v.PosteId == "detail-salaires-ambigu");
        Assert.True(ambigu.ControleSeul);
        Assert.Equal(NiveauValeurAvis.Ambigu, ambigu.Niveau);
    }

    [Fact]
    public void Une_colonne_declarant_2_absente_ne_propose_rien_pour_le_declarant_2()
    {
        var avis = Foyer();
        Remplacer(avis, "Salaires", new("Salaires", "45 000", string.Empty, "45 000"));
        Remplacer(avis, "Déduction 10 % ou frais réels", new("Déduction 10 % ou frais réels", "-4 500", string.Empty, "-4 500"));

        var r = Lire(avis);

        Assert.Equal(45000m, Proposee(r, "1AJ").Valeur);
        Assert.DoesNotContain(Propositions(r), v => v.Cle is "1BJ" or "1BK");
    }

    // --- Salaires, pensions, rentes nettes : contrôle seul ---------------------------------------------------------------------------------------

    [Fact]
    public void Les_salaires_nets_sont_un_controle_seul_dont_le_controle_est_salaires_moins_deduction()
    {
        var r = Lire(Foyer());

        foreach (var (poste, valeur) in new[] { ("detail-nets-declarant-1", 40500m), ("detail-nets-declarant-2", 26000m), ("detail-nets-total", 66500m) })
        {
            var v = AvisIr.V(r, poste);
            Assert.True(v.ControleSeul);
            Assert.Equal(valeur, v.Valeur);
            Assert.Equal("Contrôle : salaires moins déduction. Un écart signale d'autres revenus (pensions, abattement) à saisir vous-même.", v.Motif);
        }

        Assert.True(AvisIr.C(r, "salaires-nets-declarant-1").Reussi);
        Assert.True(AvisIr.C(r, "salaires-nets-declarant-2").Reussi);
    }

    [Fact]
    public void Un_ecart_sur_les_salaires_nets_met_le_controle_en_echec_sans_rien_proposer_de_plus()
    {
        var avis = Foyer();
        Remplacer(avis, "Salaires, pensions, rentes nettes", new("Salaires, pensions, rentes nettes", "41 000", "26 000", "67 000"));

        var r = Lire(avis);

        var c = AvisIr.C(r, "salaires-nets-declarant-1");
        Assert.True(c.Evaluable);
        Assert.False(c.Reussi);
        Assert.True(AvisIr.C(r, "salaires-nets-declarant-2").Reussi);
        Assert.Equal(8, Propositions(r).Count);
    }

    // --- Locations meublées ----------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_abattement_de_30_pour_cent_propose_5NH_et_le_declarant_2_5OI_ou_5OH()
    {
        var avis = Foyer();
        PoserLm(avis, "-1 500", "-2 000", "3 500", "2 000");

        var r = Lire(avis);

        Assert.Equal(5000m, Proposee(r, "5NH").Valeur);
        Assert.Equal(4000m, Proposee(r, "5OI").Valeur);
        Assert.Equal("La catégorie (meublé de tourisme classé, non classé, autres, soumis aux contributions sociales) n'apparaît pas sur l'avis ; vérifiez la case 5NH sur votre déclaration.", Proposee(r, "5NH").MotifNonProposee);
        AssertAucune(r, "5NI");
    }

    [Fact]
    public void Le_taux_mixte_le_minimum_ou_l_absence_de_ligne_ne_proposent_aucune_case_de_location_meublee()
    {
        foreach (var (ligne1, imposable) in new[] { ("-2 000", "3 000"), ("-305", "100"), ("-300", "200") })
        {
            var avis = Foyer();
            PoserLm(avis, ligne1, string.Empty, imposable, string.Empty);
            var r = Lire(avis);
            Assert.DoesNotContain(Propositions(r), v => v.Cle is "5NI" or "5NH" or "5OI" or "5OH");
            var recettes = AvisIr.V(r, "detail-lm-declarant-1");
            Assert.True(recettes.ControleSeul);
            Assert.Equal(MotifNatureIllisible, recettes.Motif);
        }

        var sans = Foyer();
        sans.Detail!.Remove(LmLigne1(sans));
        sans.Detail.Remove(LmImposables(sans));
        Assert.DoesNotContain(Propositions(Lire(sans)), v => v.Cle is "5NI" or "5NH" or "5OI" or "5OH");
    }

    [Fact]
    public void Une_premiere_ligne_negative_avec_un_imposable_negatif_est_un_deficit_probable_et_ne_propose_rien()
    {
        Assert.Equal(5000m, Proposee(Lire(Foyer()), "5NI").Valeur); // témoin
        var avis = Foyer();
        PoserLm(avis, "-2 500", string.Empty, "-2 500", string.Empty);

        var r = Lire(avis);

        Assert.DoesNotContain(Propositions(r), v => v.Cle is "5NI" or "5NH" or "5OI" or "5OH");
        Assert.Equal(MotifNatureIllisible, AvisIr.V(r, "detail-lm-declarant-1").Motif);
    }

    [Fact]
    public void La_lecture_des_locations_meublees_ne_depend_pas_du_mot_masque()
    {
        var r = Lire(AvisImpotRevenuFictif.FoyerFictifJ54("quux"));

        Assert.Equal(5000m, Proposee(r, "5NI").Valeur);
        Assert.Equal(1000m, AvisIr.V(r, "detail-lm-deficits-anterieurs").Valeur);
        Assert.Equal(1000m, AvisIr.V(r, "detail-lm-deficits-imputes").Valeur);
    }

    [Fact]
    public void Un_libelle_sur_deux_lignes_n_est_rattache_que_si_la_premiere_ligne_est_sans_montant()
    {
        // Le libellé de la seconde ligne, seul, n'identifie rien : « non professionnelles … » sans « locations meublées ».
        Assert.Equal(5000m, Proposee(Lire(Foyer()), "5NI").Valeur); // témoin
        var avis = Foyer();
        var l1 = LmLigne1(avis);
        avis.Detail![avis.Detail.IndexOf(l1)] = l1 with { Libelle = "Revenus divers\nnon professionnelles zorg" };

        Assert.DoesNotContain(Propositions(Lire(avis)), v => v.Cle is "5NI" or "5NH");
    }

    [Fact]
    public void Les_deficits_de_location_meublee_sont_un_controle_seul_et_ne_visent_jamais_5GA_a_5GJ()
    {
        var r = Lire(Foyer());

        foreach (var poste in new[] { "detail-lm-deficits-anterieurs", "detail-lm-deficits-imputes" })
        {
            var v = AvisIr.V(r, poste);
            Assert.True(v.ControleSeul);
            Assert.Equal(1000m, v.Valeur);
            Assert.Equal("L'avis donne le total des déficits antérieurs, pas leur année d'origine ; les cases 5GA à 5GJ se remplissent depuis l'avis de l'année précédente ou la déclaration.", v.Motif);
        }

        Assert.DoesNotContain(r.Valeurs, v => !v.ControleSeul && v.Cle.StartsWith("5G", StringComparison.Ordinal));
    }

    // --- Forfait de scolarité --------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Le_forfait_de_scolarite_se_decompose_par_les_montants_du_millesime()
    {
        var avis = Foyer();
        Remplacer(avis, "Forfait scolarité : Nombre d'enfants", new("Forfait scolarité : Nombre d'enfants", "2", "1", string.Empty));
        Remplacer(avis, "Montant de la réduction d'impôt", new("Montant de la réduction d'impôt", string.Empty, string.Empty, string.Empty, "305"));
        Remplacer(avis, "Total des réductions d'impôt", new("Total des réductions d'impôt", string.Empty, string.Empty, "-305"));

        var r = Lire(avis);

        // 61 × 2 + 183 × 1 = 305 et 3 enfants : (2 ; 0 ; 1).
        Assert.Equal(2m, Proposee(r, "7EA").Valeur);
        Assert.Equal(1m, Proposee(r, "7EF").Valeur);
        AssertAucune(r, "7EC");
    }

    [Fact]
    public void Un_montant_sans_decomposition_ou_une_reduction_plafonnee_par_l_impot_ne_propose_aucune_case_de_scolarite()
    {
        Assert.Equal(1m, Proposee(Lire(Foyer()), "7EA").Valeur); // témoin
        var sansDecomposition = Foyer();
        Remplacer(sansDecomposition, "Montant de la réduction d'impôt", new("Montant de la réduction d'impôt", string.Empty, string.Empty, string.Empty, "215"));
        Assert.DoesNotContain(Propositions(Lire(sansDecomposition)), v => v.Cle is "7EA" or "7EC" or "7EF");

        var plafonnee = Foyer();
        Remplacer(plafonnee, "Total des réductions d'impôt", new("Total des réductions d'impôt", string.Empty, string.Empty, "-3 652"));
        Assert.DoesNotContain(Propositions(Lire(plafonnee)), v => v.Cle is "7EA" or "7EC" or "7EF");

        var sansImpot = Foyer();
        sansImpot.Detail!.RemoveAll(l => l.Libelle == "Impôt avant réductions d'impôt");
        Assert.DoesNotContain(Propositions(Lire(sansImpot)), v => v.Cle is "7EA" or "7EC" or "7EF");
    }

    private static AvisImpotRevenuFictif ScolariteDe(string nombre, decimal montant)
    {
        var avis = Foyer();
        var texte = montant.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
        Remplacer(avis, "Forfait scolarité : Nombre d'enfants", new("Forfait scolarité : Nombre d'enfants", nombre, string.Empty, string.Empty));
        Remplacer(avis, "Montant de la réduction d'impôt", new("Montant de la réduction d'impôt", string.Empty, string.Empty, string.Empty, texte));
        Remplacer(avis, "Total des réductions d'impôt", new("Total des réductions d'impôt", string.Empty, string.Empty, "-" + texte));
        Remplacer(avis, "Impôt avant réductions d'impôt", new("Impôt avant réductions d'impôt", string.Empty, string.Empty, "99 999"));
        return avis;
    }

    [Fact]
    public void Un_nombre_eleve_a_decomposition_unique_est_propose_sans_borne_ecrite_en_dur()
    {
        var p = AvisIr.Parametres.ReductionsCredits;

        var r = Lire(ScolariteDe("70", 70 * p.ScolariteCollege.Valeur));

        Assert.Equal(70m, Proposee(r, "7EA").Valeur);
        AssertAucune(r, "7EC");
        AssertAucune(r, "7EF");
    }

    [Fact]
    public void Un_nombre_eleve_a_deux_decompositions_ne_propose_aucune_case_de_scolarite()
    {
        // 15 collégiens + 46 étudiants et 61 lycéens coûtent le même montant avec les montants du millésime : 15 × collège + 46 × supérieur = 61 × lycée.
        var p = AvisIr.Parametres.ReductionsCredits;
        Assert.Equal(15 * p.ScolariteCollege.Valeur + (46 * p.ScolariteSuperieur.Valeur), 61 * p.ScolariteLycee.Valeur);
        var montant = 61 * p.ScolariteLycee.Valeur;
        Assert.Equal(70m, Proposee(Lire(ScolariteDe("70", 70 * p.ScolariteCollege.Valeur)), "7EA").Valeur); // témoin

        var r = Lire(ScolariteDe("61", montant));

        Assert.DoesNotContain(Propositions(r), v => v.Cle is "7EA" or "7EC" or "7EF");
    }

    [Fact]
    public void Un_montant_prefixe_d_une_etoile_est_lu_et_le_montant_de_scolarite_est_dans_la_colonne_intermediaire()
    {
        var avis = Foyer();
        Remplacer(avis, "Impôt avant réductions d'impôt", new("Impôt avant réductions d'impôt", string.Empty, string.Empty, "*3 652"));

        var r = Lire(avis);

        Assert.Equal(1m, Proposee(r, "7EA").Valeur);
        Assert.Equal(1m, Proposee(r, "7EC").Valeur);
    }

    [Fact]
    public void Sans_les_en_tetes_du_tableau_des_reductions_la_colonne_intermediaire_est_l_intervalle_entre_decl_2_et_total()
    {
        // Sans l'en-tête « réduction », la colonne intermédiaire est l'intervalle entre « Décl. 2 » et « Total ».
        var avis = Foyer();
        avis.Detail!.RemoveAll(l => l.Libelle.Length == 0);

        var r = Lire(avis);

        Assert.Equal(1m, Proposee(r, "7EA").Valeur);
    }

    [Fact]
    public void Le_forfait_de_scolarite_n_est_propose_que_si_le_montant_suit_immediatement_le_nombre()
    {
        Assert.Equal(1m, Proposee(Lire(Foyer()), "7EC").Valeur); // témoin
        var avis = Foyer();
        var i = avis.Detail!.FindIndex(l => l.Libelle == "Montant de la réduction d'impôt");
        var ligne = avis.Detail[i];
        avis.Detail.RemoveAt(i);
        avis.Detail.Add(ligne);

        Assert.DoesNotContain(Propositions(Lire(avis)), v => v.Cle is "7EA" or "7EC" or "7EF");
    }

    // --- Retenue à la source et avance ----------------------------------------------------------------------------------------------------------

    [Fact]
    public void La_retenue_a_la_source_du_foyer_est_un_controle_seul_jamais_8HV_ni_8IV()
    {
        var r = Lire(Foyer());

        var v = AvisIr.V(r, "detail-retenue-source");
        Assert.True(v.ControleSeul);
        Assert.Equal(3000m, v.Valeur);
        Assert.Equal("Montant du foyer, sans répartition par déclarant ; les cases 8HV et 8IV se remplissent depuis la déclaration.", v.Motif);
    }

    [Fact]
    public void L_avance_sur_reductions_et_credits_propose_8EA_non_cochee()
    {
        var avis = Foyer();
        avis.Detail!.Add(new("Avance sur réductions et crédits d'impôt", string.Empty, string.Empty, "-300"));

        var r = Lire(avis);

        Assert.Equal(300m, Proposee(r, "8EA").Valeur);
        Assert.Equal("Avance de janvier déduite par l'avis ; vérifiez la case 8EA sur votre déclaration.", Proposee(r, "8EA").MotifNonProposee);
    }

    // --- Situation et enfants ---------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_enfants_ne_sont_proposes_que_si_les_parts_recalculees_egalent_les_parts_lues()
    {
        var avis = Foyer();
        avis.Parts = "2,50";

        var r = Lire(avis);

        AssertAucune(r, "0CF");
        var v = AvisIr.V(r, "enfants-residence-exclusive");
        Assert.True(v.ControleSeul);
        Assert.Contains("ne retrouve pas", v.Motif, StringComparison.Ordinal);
        Assert.Equal("M", Proposee(r, "Situation").TexteProposee);
    }

    [Fact]
    public void Sans_parts_lues_ou_avec_d_autres_parts_aucune_case_0CF_n_est_proposee()
    {
        Assert.Equal(2m, Proposee(Lire(Foyer()), "0CF").Valeur); // témoin
        var sansParts = Foyer();
        sansParts.Parts = null;
        Assert.DoesNotContain(Propositions(Lire(sansParts)), v => v.Cle == "0CF");

        var celibataire = Foyer();
        celibataire.Parts = "2,00";
        var r = Lire(celibataire);
        AssertAucune(r, "0CF");
    }

    [Fact]
    public void Un_celibataire_avec_deux_enfants_et_les_parts_correspondantes_propose_0CF_et_la_situation_C()
    {
        var avis = Foyer();
        avis.SituationLue = "C";
        avis.Parts = "2,00";

        var r = Lire(avis);

        Assert.Equal("C", Proposee(r, "Situation").TexteProposee);
        Assert.Equal(2m, Proposee(r, "0CF").Valeur);
    }

    // --- Le contexte de lecture ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Le_revenu_imposable_et_l_impot_avant_reductions_sont_lus_pour_le_controle_de_bouclage_sans_jamais_etre_saisis()
    {
        var r = Lire(Foyer());

        var revenu = AvisIr.V(r, "detail-revenu-imposable");
        var impot = AvisIr.V(r, "detail-impot-avant-reductions");
        Assert.True(revenu.ControleSeul);
        Assert.True(impot.ControleSeul);
        Assert.Equal(68000m, revenu.Valeur);
        Assert.Equal(3652m, impot.Valeur);
    }

    [Fact]
    public void Sans_parametres_du_millesime_rien_du_detail_n_est_propose()
    {
        Assert.Equal(45000m, Proposee(Lire(Foyer()), "1AJ").Valeur); // témoin : avec les paramètres, la case est proposée
        var r = AvisIr.Lire(Foyer());

        Assert.True(r.EstReconnu);
        Assert.Empty(Propositions(r));
    }

    [Fact]
    public void Un_avis_2024_ne_propose_aucune_de_ces_cases()
    {
        Assert.Equal(45000m, Proposee(Lire(Foyer()), "1AJ").Valeur); // témoin : l'avis 2025 propose
        var avis = Foyer();
        avis.Annee = 2024;
        var r = Lire(avis);

        Assert.DoesNotContain(r.Valeurs, v => !v.ControleSeul && (v.Cle is "1AJ" or "1BJ" or "1AK" or "1BK" or "5NI" or "5NH" or "5OI" or "5OH" or "7EA" or "7EC" or "7EF" or "8EA" or "0CF" or "Situation"));
        Assert.DoesNotContain(r.Valeurs, v => v.PosteId.StartsWith("detail-", StringComparison.Ordinal));
    }

    [Fact]
    public void Les_avis_a_detail_par_defaut_de_la_passe_A_restent_lus_sans_erreur()
    {
        var r = Lire(new AvisImpotRevenuFictif());

        Assert.True(r.EstReconnu);
        Assert.Equal(30000m, Proposee(r, "1AJ").Valeur);
        Assert.All(Propositions(r), v => Assert.NotNull(v.MotifNonProposee));
    }
}
