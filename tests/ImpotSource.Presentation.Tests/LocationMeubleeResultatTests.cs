using ImpotSource.Presentation;

namespace ImpotSource.Presentation.Tests;

/// <summary>
/// Affichage du résultat de la location meublée non professionnelle (J15, D42) : résultat et assiette des prélèvements sociaux, reports de déficits restants par année
/// d'origine (R5, affichage ImpotSource, V97), alertes (R2 seuils micro par personne, R7 loueur en meublé professionnel avec le bénéfice comme minorant, V98) en libellés neutres.
/// Foyers fictifs.
/// </summary>
public class LocationMeubleeResultatTests
{
    private static MainViewModel Celibataire(params (string Code, string Texte)[] cases) =>
        Outils.Remplir(new MainViewModel(Outils.Parametres), [("Situation", "C"), ("0DA", "1980"), .. cases]);

    private static readonly string[] MotsDeConseil = ["devez", "doit ", "conseil", "recommand", "meilleur", "avantageux", "optimal"];

    [Fact]
    public void Sans_case_LMNP_rien_n_est_affiche()
    {
        var vm = Celibataire(("1AJ", "30000"));

        Assert.True(vm.EstCalcule);
        Assert.Null(vm.Lmnp);
        Assert.False(vm.AfficheLmnp);
        Assert.DoesNotContain(vm.Lignes, l => l.Cle is ClesResultat.ResultatLmnp or ClesResultat.AssiettePsLmnp);
    }

    [Fact]
    public void Le_resultat_et_l_assiette_des_PS_viennent_du_moteur()
    {
        var vm = Celibataire(("1AJ", "30000"), ("5NI", "10000"));

        Assert.True(vm.AfficheLmnp);
        var lmnp = vm.Lmnp!;
        Assert.Equal(5000m, lmnp.Resultat.Valeur);
        Assert.Equal(5000m, lmnp.AssiettePs.Valeur);
        Assert.Equal(Formats.Euros(5000m), lmnp.Resultat.Affichage);
        Assert.Equal(ClesResultat.ResultatLmnp, lmnp.Resultat.Cle);
        Assert.Equal(ClesResultat.AssiettePsLmnp, lmnp.AssiettePs.Cle);
        Assert.Equal(5000m, vm.Resultat!.Ligne(ClesResultat.ResultatLmnp).Valeur);
        Assert.Equal(5000m, vm.Resultat.Ligne(ClesResultat.AssiettePsLmnp).Valeur);
        Assert.Equal(vm.Resultat.Moteur.RevenuImposable.Lmnp!.Resultat, lmnp.Resultat.Valeur);
        Assert.Empty(lmnp.Alertes);
        Assert.Empty(lmnp.Mentions);
        Assert.Empty(lmnp.Reports);
    }

    [Fact]
    public void Le_resultat_negatif_donne_un_resultat_nul_et_un_report_de_l_annee()
    {
        var vm = Celibataire(("1AJ", "30000"), ("5NY", "3000"));

        var lmnp = vm.Lmnp!;
        Assert.Equal(0m, lmnp.Resultat.Valeur);
        Assert.Equal(0m, lmnp.AssiettePs.Valeur);
        var report = Assert.Single(lmnp.Reports);
        Assert.Equal(2025, report.AnneeOrigine);
        Assert.Equal(3000m, report.Montant.Valeur);
        Assert.Equal(ClesResultat.ReportLmnp + "2025", report.Montant.Cle);
        Assert.Contains("2025", report.Montant.Libelle, StringComparison.Ordinal);
        Assert.Equal(Formats.Euros(3000m), report.Montant.Affichage);
    }

    [Fact]
    public void Les_reports_restants_sont_listes_par_annee_d_origine_avec_la_mention_V97()
    {
        // Résultat 2 000 (5NI 4 000, abattement de 50 %) : imputé sur 5GA (1 000) puis 5GH (1 000 sur 2 000) ; restent 1 000 (2022) et 500 (2024).
        var vm = Celibataire(("1AJ", "30000"), ("5NI", "4000"), ("5GA", "1000"), ("5GH", "2000"), ("5GJ", "500"));

        var lmnp = vm.Lmnp!;
        Assert.Equal(0m, lmnp.Resultat.Valeur);
        Assert.Equal(new[] { (2022, 1000m), (2024, 500m) }, lmnp.Reports.Select(r => (r.AnneeOrigine, r.Montant.Valeur)).ToArray());
        Assert.Contains("5GH", lmnp.Reports[0].Montant.Libelle, StringComparison.Ordinal);
        Assert.Contains("2022", lmnp.Reports[0].Montant.Libelle, StringComparison.Ordinal);
        Assert.Null(lmnp.SoldePerdu);
        Assert.Contains("affichage ImpotSource", lmnp.MentionReports, StringComparison.Ordinal);
        Assert.Contains("non calculé par le simulateur", lmnp.MentionReports, StringComparison.Ordinal);
        Assert.Contains("V97", lmnp.MentionReports, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_solde_perdu_de_la_plus_ancienne_annee_est_affiche()
    {
        // Résultat 500 (5NI 1 000) : 500 imputés sur 5GA (1 000) ; les 500 restants de 2015 sont perdus (dix ans).
        var vm = Celibataire(("1AJ", "30000"), ("5NI", "1000"), ("5GA", "1000"));

        var lmnp = vm.Lmnp!;
        Assert.Empty(lmnp.Reports);
        Assert.NotNull(lmnp.SoldePerdu);
        Assert.Equal(500m, lmnp.SoldePerdu!.Valeur);
        Assert.Contains("2015", lmnp.SoldePerdu.Libelle, StringComparison.Ordinal);
        Assert.Contains("V97", lmnp.MentionReports, StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_report_la_mention_V97_est_vide()
    {
        var vm = Celibataire(("1AJ", "30000"), ("5NI", "10000"));

        Assert.Equal(string.Empty, vm.Lmnp!.MentionReports);
    }

    [Fact]
    public void Les_seuils_du_micro_sont_signales_par_personne_sans_effet_sur_le_calcul()
    {
        var vm = Celibataire(("1AJ", "30000"), ("5NI", "80000"));

        var lmnp = vm.Lmnp!;
        var alerte = Assert.Single(lmnp.Alertes, a => a.Contains(Formats.Euros(77_700m), StringComparison.Ordinal));
        Assert.Contains("Déclarant 1", alerte, StringComparison.Ordinal);
        Assert.StartsWith("Alerte", alerte, StringComparison.Ordinal);
        Assert.Contains("aucun effet", alerte, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(40_000m, lmnp.Resultat.Valeur);
    }

    [Fact]
    public void Le_seuil_du_tourisme_non_classe_est_signale()
    {
        var vm = Celibataire(("1AJ", "30000"), ("5NH", "9000"), ("5NK", "7000"));

        var alerte = Assert.Single(vm.Lmnp!.Alertes, a => a.Contains(Formats.Euros(15_000m), StringComparison.Ordinal));
        Assert.Contains("5NH + 5NK", alerte, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_seuils_sont_apprecies_par_personne_et_non_par_foyer()
    {
        var vm = Outils.Remplir(
            new MainViewModel(Outils.Parametres),
            ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"), ("5NI", "50000"), ("5OI", "50000"));

        Assert.DoesNotContain(vm.Lmnp!.Alertes, a => a.Contains(Formats.Euros(77_700m), StringComparison.Ordinal));
    }

    [Fact]
    public void L_alerte_LMP_est_neutre_et_mentionne_les_recettes_et_les_revenus_d_activite()
    {
        // Recettes 30 000 > 23 000 et > salaires nets (1AJ 10 000 après abattement de 10 %).
        var vm = Celibataire(("1AJ", "10000"), ("5NI", "30000"));

        var lmnp = vm.Lmnp!;
        var alerte = Assert.Single(lmnp.Alertes, a => a.Contains("loueur en meublé professionnel", StringComparison.Ordinal));
        Assert.StartsWith("Alerte", alerte, StringComparison.Ordinal);
        Assert.Contains(Formats.Euros(23_000m), alerte, StringComparison.Ordinal);
        Assert.Contains("155", alerte, StringComparison.Ordinal);
        Assert.Contains("hors du calcul", alerte, StringComparison.Ordinal);
        Assert.DoesNotContain("minorant", alerte, StringComparison.Ordinal);
        Assert.Empty(lmnp.Mentions);
    }

    [Fact]
    public void L_alerte_LMP_avec_du_reel_precise_que_le_benefice_est_un_minorant_des_recettes()
    {
        var vm = Celibataire(("1AJ", "5000"), ("5NA", "25000"));

        var lmnp = vm.Lmnp!;
        var alerte = Assert.Single(lmnp.Alertes, a => a.Contains("loueur en meublé professionnel", StringComparison.Ordinal));
        Assert.Contains("bénéfice", alerte, StringComparison.Ordinal);
        Assert.Contains("minorant", alerte, StringComparison.Ordinal);
        Assert.Contains("5NA + 5NM", alerte, StringComparison.Ordinal);
        Assert.Empty(lmnp.Mentions);
    }

    [Fact]
    public void Du_reel_sans_alerte_LMP_donne_la_mention_du_controle_sur_le_benefice()
    {
        var vm = Celibataire(("1AJ", "30000"), ("5NA", "5000"));

        var lmnp = vm.Lmnp!;
        Assert.Empty(lmnp.Alertes);
        var mention = Assert.Single(lmnp.Mentions);
        Assert.Contains("bénéfice", mention, StringComparison.Ordinal);
        Assert.Contains("5NA + 5NM", mention, StringComparison.Ordinal);
        Assert.Contains("faute de recettes", mention, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_libelles_d_alerte_sont_neutres_sans_conseil()
    {
        var vm = Celibataire(("1AJ", "5000"), ("5NI", "90000"), ("5NH", "20000"), ("5NA", "25000"));

        var textes = vm.Lmnp!.Alertes.Concat(vm.Lmnp.Mentions).Append(vm.Lmnp.MentionReports).ToList();
        Assert.True(vm.Lmnp.Alertes.Count >= 3);
        Assert.All(vm.Lmnp.Alertes, a => Assert.StartsWith("Alerte", a, StringComparison.Ordinal));
        foreach (var texte in textes)
        {
            foreach (var mot in MotsDeConseil)
            {
                Assert.DoesNotContain(mot, texte, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void Le_resultat_LMNP_n_est_pas_affiche_quand_la_saisie_est_incomplete_ou_refusee()
    {
        var vm = Celibataire(("1AJ", "30000"), ("5NI", "10000"));
        Assert.True(vm.AfficheLmnp);

        vm.Formulaire["0DA"].Texte = string.Empty;
        Assert.Equal(EtatCalcul.Incomplet, vm.Etat);
        Assert.Null(vm.Lmnp);
        Assert.False(vm.AfficheLmnp);
    }

    [Fact]
    public void Les_proprietes_du_resultat_LMNP_sont_notifiees()
    {
        var vm = Celibataire(("1AJ", "30000"));
        var notifiees = new List<string>();
        vm.PropertyChanged += (_, e) => notifiees.Add(e.PropertyName!);

        vm.Formulaire["5NI"].Texte = "10000";

        Assert.Contains(nameof(MainViewModel.Lmnp), notifiees);
        Assert.Contains(nameof(MainViewModel.AfficheLmnp), notifiees);
    }
}
