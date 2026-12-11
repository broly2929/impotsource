using System.ComponentModel;
using ImpotSource.Presentation.Modules.Ir.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Saisies faites dans la vue experte (D50) : toute case non couverte et remplie s'affiche en lecture seule, jamais effacée ni réinterprétée ; liste nommée de ce que le parcours ne demande pas
/// encore, avec l'onglet de la vue experte ; chaque case du catalogue et des alternatives est couverte ou renvoyée, jamais les deux, jamais aucune.
/// </summary>
public class ParcoursIrLectureSeuleTests
{
    private const string Prefixe = "Renseigné dans la vue experte : ";

    [Fact]
    public void Sans_saisie_hors_parcours_la_lecture_seule_est_vide()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Assert.Empty(p.ElementsLectureSeule);
        Outils.Remplir(vm, ("0DA", "1985"), ("1AJ", "30000"), ("8HW", "10"));
        Assert.Empty(p.ElementsLectureSeule);
    }

    [Fact]
    public void Une_case_non_couverte_remplie_s_affiche_avec_son_libelle_son_code_et_son_texte_tel_que_saisi()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Outils.Remplir(vm, ("2CG", "10"), ("3VG", "1200"), ("5NG", "500"));
        Assert.Equal(
            [
                Prefixe + "Revenus déjà soumis aux prélèvements sociaux, sans CSG déductible (case 2CG) : 10",
                Prefixe + "Plus-values nettes imposables (case 3VG) : 1200",
                Prefixe + "Meublés de tourisme classés, chambres d'hôtes : recettes (micro-BIC) — déclarant 1 (case 5NG) : 500",
            ],
            p.ElementsLectureSeule.Select(e => e.Texte).ToArray());
        Assert.Equal(["2CG", "3VG", "5NG"], p.ElementsLectureSeule.Select(e => e.Code).ToArray());
        Assert.Equal(["10", "1200", "500"], p.ElementsLectureSeule.Select(e => e.Valeur).ToArray());
    }

    [Fact]
    public void Les_champs_d_alternatives_remplis_sont_aussi_affiches()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        vm.Formulaire["AltFraisReels1"].Texte = "6000";
        var e = Assert.Single(p.ElementsLectureSeule);
        Assert.Equal("AltFraisReels1", e.Code);
        Assert.Equal("6000", e.Valeur);
    }

    [Fact]
    public void La_lecture_seule_est_mise_a_jour_a_chaque_modification_et_notifiee()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var notifications = 0;
        ((INotifyPropertyChanged)p).PropertyChanged += (_, e) => notifications += e.PropertyName == nameof(p.ElementsLectureSeule) ? 1 : 0;
        vm.Formulaire["3VG"].Texte = "1200";
        Assert.Equal(1, notifications);
        vm.Formulaire["3VG"].Texte = "1300";
        Assert.Equal("1300", Assert.Single(p.ElementsLectureSeule).Valeur);
        Assert.Equal(2, notifications);
        vm.Formulaire["3VG"].Texte = string.Empty;
        Assert.Empty(p.ElementsLectureSeule);
        Assert.Equal(3, notifications);
    }

    [Fact]
    public void La_lecture_seule_ne_modifie_aucune_case_jamais_reinterpretee()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Outils.Remplir(vm, ("3VG", "1 200"), ("2CA", "12"));
        var avant = OutilsParcours.Textes(vm.Formulaire);
        p.Actualiser();
        Assert.Equal(avant, OutilsParcours.Textes(vm.Formulaire));
    }

    [Fact]
    public void Chaque_case_du_catalogue_et_des_alternatives_est_couverte_ou_renvoyee_jamais_les_deux_jamais_aucune()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var couvertes = p.Questions.SelectMany(q => q.Codes).ToHashSet(StringComparer.Ordinal);
        var renvoyees = p.Renvois.SelectMany(r => r.Codes).ToList();
        Assert.Equal(renvoyees.Count, renvoyees.Distinct(StringComparer.Ordinal).Count());
        var tous = vm.Formulaire.Champs.Concat(vm.Formulaire.ChampsVariantes).Select(c => c.Code).ToList();
        foreach (var code in tous)
        {
            var estCouverte = couvertes.Contains(code);
            var estRenvoyee = renvoyees.Contains(code);
            Assert.True(estCouverte ^ estRenvoyee, $"{code} : couverte = {estCouverte}, renvoyée = {estRenvoyee}");
        }

        Assert.Empty(renvoyees.Except(tous));
        Assert.Empty(couvertes.Except(tous));
    }

    [Fact]
    public void Chaque_renvoi_indique_l_onglet_de_la_vue_experte_ou_se_saisit_la_case()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var onglets = new Dictionary<SectionSaisie, string>
        {
            [SectionSaisie.Foyer] = "Foyer",
            [SectionSaisie.Revenus] = "Revenus",
            [SectionSaisie.LocationMeublee] = "Location meublée",
            [SectionSaisie.Charges] = "Charges",
            [SectionSaisie.ReductionsCredits] = "Réductions et crédits",
            [SectionSaisie.Pas] = "Prélèvement à la source",
            [SectionSaisie.Variantes] = "Variantes",
        };
        var sections = vm.Formulaire.Champs.Concat(vm.Formulaire.ChampsVariantes).ToDictionary(c => c.Code, c => c.Section, StringComparer.Ordinal);
        Assert.All(p.Renvois, r =>
        {
            Assert.NotEmpty(r.Codes);
            Assert.All(r.Codes, code => Assert.Equal(r.Onglet, onglets[sections[code]]));
        });
    }

    [Fact]
    public void Le_texte_d_un_renvoi_nomme_le_theme_les_cases_et_l_onglet()
    {
        var (_, p) = OutilsParcours.Nouveau();
        var r = p.Renvois.Single(x => x.Theme == "Plus-values de cession de valeurs mobilières");
        Assert.Equal("Plus-values de cession de valeurs mobilières (cases 3VG, 3SG, 3VH) : à saisir dans la vue experte, onglet Revenus.", r.Texte);
        Assert.Equal("Personne seule ayant élevé un enfant (case 0AL) : à saisir dans la vue experte, onglet Foyer.", p.Renvois.Single(x => x.Codes.Contains("0AL")).Texte);
    }

    [Fact]
    public void Les_titres_des_sections_de_fin_sont_ceux_de_la_specification()
    {
        Assert.Equal("Ce que ce parcours ne demande pas encore", ParcoursIr.TitreRenvois);
        Assert.Equal("Saisies faites dans la vue experte", ParcoursIr.TitreLectureSeule);
        Assert.Equal("Glossaire", ParcoursIr.TitreGlossaire);
        Assert.Equal("Acomptes", ParcoursIr.TitreZoneAcomptes);
    }

    [Fact]
    public void La_zone_des_acomptes_est_repliee_et_se_deplie_d_elle_meme_si_une_case_est_remplie()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Assert.False(p.ZoneAcomptesDepliee);
        var notifications = 0;
        ((INotifyPropertyChanged)p).PropertyChanged += (_, e) => notifications += e.PropertyName == nameof(p.ZoneAcomptesDepliee) ? 1 : 0;
        vm.Formulaire["8IX"].Texte = "5";
        Assert.True(p.ZoneAcomptesDepliee);
        Assert.True(notifications > 0);
        vm.Formulaire["8IX"].Texte = string.Empty;
        Assert.False(p.ZoneAcomptesDepliee);
        p.ZoneAcomptesDepliee = true;
        Assert.True(p.ZoneAcomptesDepliee);
    }

    [Fact]
    public void Les_libelles_des_renvois_relus_par_le_verificateur_fiscal_sont_ceux_de_la_specification()
    {
        var (_, p) = OutilsParcours.Nouveau();
        string Theme(string code) => p.Renvois.Single(r => r.Codes.Contains(code)).Theme;
        Assert.Equal("Services à la personne : première embauche directe d'un salarié à domicile, carte d'invalidité, ascendants percevant l'allocation personnalisée d'autonomie", Theme("7DQ"));
        Assert.Equal("Pertes de location meublée des années précédentes, non encore déduites", Theme("5GA"));
        Assert.Equal("Dons des années précédentes dépassant la limite annuelle, reportés", Theme("7XS"));
        Assert.Equal("Contribution sociale généralisée déductible sur les revenus du patrimoine et de placement", Theme("6DE"));
        Assert.Equal("Dividendes imposables de titres non cotés détenus dans un plan d'épargne en actions (PEA), autres revenus distribués et assimilés", Theme("2TS"));
        Assert.Equal("Autres revenus de placement déjà soumis aux prélèvements sociaux (notamment contrats d'assurance-vie, revenus d'associés), frais et charges déductibles", Theme("2CG"));
        Assert.Equal("Épargne retraite : mise en commun des plafonds de déduction du couple", Theme("6QR"));
        Assert.Equal("Locations meublées dont les revenus ouvrent droit à un crédit d'impôt égal à l'impôt français (non pris en charge par ImpotSource)", Theme("5EY"));
    }
}
