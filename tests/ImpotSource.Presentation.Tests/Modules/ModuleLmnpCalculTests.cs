using ImpotSource.Core;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>Résultats du module « Location meublée » (J19, passe B) : recalcul à chaque modification, par bien et par titulaire, 2033-C, cumuls, suivi des différés, reprise N+1, trace, mentions. Foyers fictifs ou exemple officiel transposé (E3).</summary>
public class ModuleLmnpCalculTests
{
    private static string E(decimal v) => Formats.Euros(v);

    [Fact]
    public void L_exemple_officiel_E3_donne_1500_deduits_et_1550_differes()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.BienE3(m);
        Assert.True(m.EstCalcule, m.MessageEtat);
        var b = Assert.Single(m.ResultatsBiens);
        Assert.Equal("Meublé E3", b.Libelle);
        Assert.Equal(E(2500m), b.Recettes);
        Assert.Equal(E(1000m), b.Charges);
        Assert.Equal(E(3050m), b.Dotation);
        Assert.Equal(E(1500m), b.Plafond);
        Assert.Equal(E(1500m), b.DotationDeduite);
        Assert.Equal(E(1550m), b.DiffereExercice);
        Assert.Equal(E(0m), b.TotalDifferesImputes);
        Assert.Equal(E(0m), b.ResultatFiscal);
        Assert.Equal(E(-1550m), b.ResultatComptable);
        var t = Assert.Single(m.ResultatsTitulaires);
        Assert.Equal(TitulaireLmnp.Declarant1, t.Titulaire);
        Assert.Equal(E(1500m), t.Limite);
        Assert.Equal(E(1550m), t.Differe);
        Assert.Equal(E(0m), t.ResultatFiscal);
        Assert.Equal("5NA", t.CaseAffectation);
    }

    [Fact]
    public void Un_benefice_est_affecte_a_5NA_ou_5NM_selon_le_choix_de_chaque_titulaire()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "12 000");
        var t = Assert.Single(m.ResultatsTitulaires);
        Assert.Equal("5NA", t.CaseAffectation);
        Assert.Equal(E(11000m), t.MontantAffecte);
        Assert.Equal(E(11000m), t.ResultatFiscal);
        Assert.Equal(E(12000m), t.Recettes);
        Assert.Equal(E(1000m), t.Dotation);
        m.Titulaires[0].RecettesSoumisesCotisations = true;
        Assert.Equal("5NM", Assert.Single(m.ResultatsTitulaires).CaseAffectation);
    }

    [Fact]
    public void Un_deficit_est_affecte_a_5NY_ou_5WE()
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "100");
        var c = b.AjouterCharge();
        c.Libelle.Texte = "Travaux";
        c.Montant.Texte = "3000";
        Assert.Equal("5NY", Assert.Single(m.ResultatsTitulaires).CaseAffectation);
        m.Titulaires[0].RecettesSoumisesCotisations = true;
        Assert.Equal("5WE", Assert.Single(m.ResultatsTitulaires).CaseAffectation);
    }

    [Fact]
    public void Le_resultat_est_recalcule_a_chaque_modification_et_notifie()
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "12 000");
        var notifies = new List<string?>();
        m.PropertyChanged += (_, e) => notifies.Add(e.PropertyName);
        b.Loyers.Texte = "15 000";
        Assert.Equal(E(14000m), m.ResultatsTitulaires[0].ResultatFiscal);
        Assert.Contains(nameof(ModuleLmnp.ResultatsBiens), notifies);
        Assert.Contains(nameof(ModuleLmnp.ResultatsTitulaires), notifies);
        Assert.Contains(nameof(ModuleLmnp.EtatCalcul), notifies);
        b.Loyers.Texte = "x";
        Assert.True(m.EstIncomplet);
        Assert.Empty(m.ResultatsTitulaires);
    }

    [Fact]
    public void Les_biens_de_deux_titulaires_ont_chacun_leur_liasse_et_leur_case()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "12 000");
        OutilsLmnp.Bien(m, "6 000", TitulaireLmnp.Declarant2);
        Assert.Equal(["5NA", "5OA"], m.ResultatsTitulaires.Select(t => t.CaseAffectation).ToArray());
        Assert.Equal(2, m.ResultatsBiens.Count);
    }

    [Fact]
    public void Les_charges_non_afferentes_sont_hors_limite_et_le_tableau_2033C_est_affiche()
    {
        var m = OutilsLmnp.Nouveau();
        var bien = OutilsLmnp.Bien(m, "12 000", valeur: "200 000", duree: "20");
        var afferente = bien.AjouterCharge();
        afferente.Libelle.Texte = "Entretien";
        afferente.Montant.Texte = "2400";
        var c = m.Titulaires[0].AjouterCharge();
        c.Libelle.Texte = "Comptabilité";
        c.Montant.Texte = "600";
        var t = m.ResultatsTitulaires[0];
        Assert.Equal(E(12000m), t.Recettes);
        Assert.Equal(E(9600m), t.Limite);
        Assert.Equal(E(400m), t.Differe);
        Assert.Equal(E(-600m), t.ResultatFiscal);
        Assert.Equal(["Terrains", "Constructions", "Agencements, installations, travaux", "Autres immobilisations corporelles", "Total"], m.Immobilisations2033C.Select(l => l.Libelle).ToArray());
        var constructions = m.Immobilisations2033C[1];
        Assert.Equal(E(200000m), constructions.BrutFin);
        Assert.Equal(E(10000m), constructions.Dotations);
        Assert.Equal(E(10000m), m.Immobilisations2033C[4].AmortFin);
    }

    [Fact]
    public void Les_cumuls_pratique_et_admis_sont_affiches_par_bien_et_au_total()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "12 000", TitulaireLmnp.Declarant2, mes: "01/01/2024");
        var b = m.ResultatsBiens[0];
        Assert.Equal(E(2000m), b.CumulPratique);
        Assert.Equal(E(2000m), b.CumulAdmis);
        Assert.Equal(E(2000m), m.CumulPratiqueTotal);
        Assert.Equal(E(2000m), m.CumulAdmisTotal);
        OutilsLmnp.BienE3(m);
        Assert.Equal(E(2000m + 3050m), m.CumulPratiqueTotal);
        Assert.Equal(E(2000m + 1500m), m.CumulAdmisTotal);
    }

    [Fact]
    public void Le_suivi_des_differes_par_bien_donne_stock_de_debut_differe_impute_et_stock_de_fin()
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "9 000", mes: "01/01/2024");
        b.Immobilisations[0].Valeur.Texte = "100 000";
        var d = b.AjouterDiffere();
        d.AnneeOrigine.Texte = "2024";
        d.Montant.Texte = "1 000";
        Assert.True(m.EstCalcule, m.MessageEtat);
        var s = m.ResultatsBiens[0].Suivi;
        Assert.Equal(E(1000m), s.StockDebut);
        Assert.Equal(E(0m), s.Differe);
        Assert.Equal(E(1000m), s.Imputes);
        Assert.Equal(E(0m), s.Eteint);
        Assert.Equal(E(0m), s.StockFin);
        Assert.Equal([(2024, E(1000m))], s.OriginesDebut.Select(o => (o.Annee, o.Montant)).ToArray());
        Assert.Empty(s.OriginesFin);
        Assert.Equal(E(3000m), m.ResultatsTitulaires[0].ResultatFiscal);
        b.Loyers.Texte = "2 000";
        s = m.ResultatsBiens[0].Suivi;
        Assert.Equal(E(3000m), s.Differe);
        Assert.Equal([(2024, E(1000m)), (2025, E(3000m))], s.OriginesFin.Select(o => (o.Annee, o.Montant)).ToArray());
    }

    [Fact]
    public void La_reprise_N_plus_1_porte_les_differes_par_bien_et_les_deficits_decales()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.BienE3(m);
        m.Deficits[1].Montant.Texte = "200";
        var r = m.Reprise;
        Assert.NotNull(r);
        Assert.Equal(2026, r.Exercice);
        var stock = Assert.Single(r.Stocks);
        Assert.Equal("Meublé E3", stock.Libelle);
        Assert.Equal([(2025, E(1550m))], stock.Origines.Select(o => (o.Annee, o.Montant)).ToArray());
        Assert.Equal(10, r.Deficits.Count);
        Assert.Equal(2016, r.Deficits[0].AnneeOrigine);
        Assert.Equal("5GA", r.Deficits[0].Code);
    }

    [Fact]
    public void Les_deficits_anterieurs_sont_imputes_sur_le_resultat_de_la_reprise()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "12 000");
        m.Deficits[1].Montant.Texte = "200";
        var r = m.Reprise!;
        Assert.Equal(E(200m), r.DeficitsImputes);
        Assert.Equal(E(11000m), r.ResultatFoyer);
        Assert.All(r.Deficits, d => Assert.Equal(E(0m), d.Montant));
    }

    [Fact]
    public void La_trace_est_complete_avec_libelle_montant_et_reference()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.BienE3(m);
        Assert.NotEmpty(m.Trace);
        Assert.All(m.Trace, l =>
        {
            Assert.False(string.IsNullOrWhiteSpace(l.Libelle));
            Assert.False(string.IsNullOrWhiteSpace(l.Reference));
            Assert.False(string.IsNullOrWhiteSpace(l.Montant));
        });
        Assert.Contains(m.Trace, l => l.Code == CodesTrace.LmnpResAffectation);
        Assert.Contains(m.Trace, l => l.Code == CodesTrace.LmnpResPlafond);
        Assert.Contains(m.Trace, l => l.Code == CodesTrace.LmnpResReprise);
        Assert.All(m.Trace, l => Assert.Equal(SectionTrace.LocationMeublee, l.Section));
    }

    [Theory]
    [InlineData("23 000", false)]
    [InlineData("23 000,01", true)]
    [InlineData("30 000", true)]
    public void Une_alerte_d_information_est_affichee_au_dela_de_23_000_euros_de_recettes_du_titulaire(string loyers, bool alerte)
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, loyers);
        Assert.Equal(alerte ? 1 : 0, m.AlertesCotisations.Count);
        if (alerte)
        {
            var texte = m.AlertesCotisations[0];
            Assert.Contains("L. 611-1", texte, StringComparison.Ordinal);
            Assert.Contains(Formats.Euros(23000m), texte, StringComparison.Ordinal);
            Assert.Contains("Information", texte, StringComparison.Ordinal);
            Assert.Contains("choix saisi", texte, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Les_mentions_legales_sont_neutres_et_portent_la_mention_de_la_specification()
    {
        var m = OutilsLmnp.Nouveau();
        Assert.Contains("ImpotSource simule, il ne conseille pas", m.MentionNeConseillePas, StringComparison.Ordinal);
        Assert.Equal(ImpotSource.Optimiseur.Optimiseur.MentionLegale, m.MentionLegale);
        Assert.Contains("199 sexvicies", m.MentionHorsPerimetre, StringComparison.Ordinal);
        Assert.Contains("500", m.MentionFaibleValeur, StringComparison.Ordinal);
        foreach (var t in new[] { m.MentionNeConseillePas, m.MentionLegale, m.MentionHorsPerimetre, m.MentionFaibleValeur })
        {
            foreach (var mot in new[] { "devez", "recommand", "conseillons", "avantageu", "optimis" })
            {
                Assert.DoesNotContain(mot, t, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void Les_champs_de_periode_cessation_et_cession_sont_pris_en_compte()
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "3 000");
        b.Libelle.Texte = "Partiel";
        b.Immobilisations[0].Valeur.Texte = "100 000";
        var c = b.AjouterCharge();
        c.Libelle.Texte = "Taxe foncière";
        c.Nature = NatureChargeLmnp.ImpotsTaxes;
        c.Montant.Texte = "2000";
        b.DebutLocation.Texte = "01/07/2025";
        Assert.True(m.EstCalcule, m.MessageEtat);
        Assert.Equal(184, m.ResultatsBiens[0].JoursLoues);
        b.DebutLocation.Texte = "01/07/2024";
        Assert.True(m.EstRefuse);
        b.DebutLocation.Texte = string.Empty;
        b.NonLoueSurExercice = true;
        b.Loyers.Texte = "0";
        Assert.True(m.EstCalcule, m.MessageEtat);
        Assert.True(m.ResultatsBiens[0].EnCessationLocation);
    }

    [Fact]
    public void Une_fin_de_location_anterieure_au_debut_est_refusee_avec_un_message_explicite_et_aucun_resultat()
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "3 000");
        b.Libelle.Texte = "Studio";
        b.Immobilisations[0].Valeur.Texte = "100 000";
        b.DebutLocation.Texte = "01/06/2025";
        b.FinLocation.Texte = "01/06/2025";
        Assert.True(m.EstCalcule, m.MessageEtat);
        Assert.Equal(1, m.ResultatsBiens[0].JoursLoues);
        b.FinLocation.Texte = "31/05/2025";
        Assert.True(m.EstRefuse);
        Assert.Contains("La fin de la période de location du bien « Studio » (2025-05-31) est antérieure à son début (2025-06-01).", m.MessageRefus, StringComparison.Ordinal);
        Assert.Empty(m.ResultatsBiens);
    }

    [Fact]
    public void Un_debut_de_location_a_partir_de_la_cession_est_refuse_avec_un_message_explicite_et_aucun_resultat()
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "3 000");
        b.Libelle.Texte = "Studio";
        b.DateCession.Texte = "15/03/2025";
        b.DebutLocation.Texte = "14/03/2025";
        Assert.True(m.EstCalcule, m.MessageEtat);
        Assert.Equal(1, m.ResultatsBiens[0].JoursLoues);
        b.DebutLocation.Texte = "15/03/2025";
        Assert.True(m.EstRefuse);
        Assert.Contains("Le début de la période de location du bien « Studio » (2025-03-15) n'est pas antérieur à sa date de cession (2025-03-15).", m.MessageRefus, StringComparison.Ordinal);
        Assert.Empty(m.ResultatsBiens);
    }
}
