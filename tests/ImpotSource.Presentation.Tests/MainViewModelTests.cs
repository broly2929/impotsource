using System.ComponentModel;
using ImpotSource.Core;
using ImpotSource.Presentation;

namespace ImpotSource.Presentation.Tests;

/// <summary>ViewModel principal : état, recalcul automatique, résultat détaillé, trace, mention légale.</summary>
public class MainViewModelTests
{
    private static MainViewModel Valide() =>
        Outils.Remplir(new MainViewModel(Outils.Parametres), ("0DA", "1980"), ("1AJ", "40 000"));

    private static decimal Brute(MainViewModel vm, string cle) => vm.Resultat!.Ligne(cle).Valeur;

    [Fact]
    public void Situation_initiale_formulaire_vide_celibataire_saisie_incomplete()
    {
        var vm = new MainViewModel(Outils.Parametres);
        Assert.Equal(EtatCalcul.Incomplet, vm.Etat);
        Assert.True(vm.EstIncomplet);
        Assert.False(vm.EstCalcule);
        Assert.Null(vm.Resultat);
        Assert.Empty(vm.Lignes);
        Assert.Empty(vm.Trace);
        Assert.Empty(vm.Variantes);
        Assert.Empty(vm.EffetsMarginaux);
        Assert.Equal("C", vm.Formulaire["Situation"].Texte);
        Assert.Contains(vm.Erreurs, e => e.Code == "0DA");
        Assert.Contains("incomplète", vm.MessageEtat, StringComparison.Ordinal);
    }

    [Fact]
    public void Lignes_cles_et_traces_separees_pour_les_vues()
    {
        var vide = new MainViewModel(Outils.Parametres);
        Assert.Empty(vide.LignesCles);
        Assert.Empty(vide.TraceImpot);
        Assert.Empty(vide.TracePas);

        var vm = Valide();
        Assert.Equal(
            new[] { ClesResultat.ImpotNet, ClesResultat.PrelevementsSociaux, ClesResultat.Rfr, ClesResultat.TauxPas, ClesResultat.MontantAPayer, ClesResultat.MontantRembourse },
            vm.LignesCles.Select(l => l.Cle));
        Assert.All(vm.LignesCles, l => Assert.Same(vm.Resultat!.Ligne(l.Cle), l));
        Assert.NotEmpty(vm.TraceImpot);
        Assert.NotEmpty(vm.TracePas);
        Assert.All(vm.TraceImpot, l => Assert.Equal(SectionTrace.Impot, l.Section));
        Assert.All(vm.TracePas, l => Assert.Equal(SectionTrace.PrelevementSource, l.Section));
        Assert.Equal(vm.Trace.Count, vm.TraceImpot.Count + vm.TracePas.Count);

        var noms = new List<string?>();
        vm.PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        vm.Formulaire["1AJ"].Texte = "41 000";
        Assert.Contains(nameof(MainViewModel.LignesCles), noms);
        Assert.Contains(nameof(MainViewModel.TraceImpot), noms);
        Assert.Contains(nameof(MainViewModel.TracePas), noms);
    }

    [Fact]
    public void Mention_legale_de_l_optimiseur_exposee()
    {
        var vm = new MainViewModel(Outils.Parametres);
        Assert.Equal(ImpotSource.Optimiseur.Optimiseur.MentionLegale, vm.MentionLegale);
        Assert.Contains("Simulation indicative", vm.MentionLegale, StringComparison.Ordinal);
    }

    [Fact]
    public void Constructeur_par_defaut_utilise_le_millesime_2025()
    {
        var vm = new MainViewModel();
        Assert.Equal(2025, vm.Formulaire.AnneeRevenus);
        Assert.Contains("2025", vm.Millesime, StringComparison.Ordinal);
        Assert.Contains("2026", vm.Millesime, StringComparison.Ordinal);
    }

    [Fact]
    public void Sections_dans_l_ordre_de_l_interface()
    {
        var vm = new MainViewModel(Outils.Parametres);
        Assert.Equal(
            new[] { SectionSaisie.Foyer, SectionSaisie.Revenus, SectionSaisie.LocationMeublee, SectionSaisie.Charges, SectionSaisie.ReductionsCredits, SectionSaisie.Pas },
            vm.Sections.Select(s => s.Section));
        Assert.All(vm.Sections, s =>
        {
            Assert.False(string.IsNullOrWhiteSpace(s.Titre));
            Assert.NotEmpty(s.Champs);
            Assert.All(s.Champs, c => Assert.Equal(s.Section, c.Section));
        });
        Assert.Equal(vm.Formulaire.Champs.Count, vm.Sections.Sum(s => s.Champs.Count));
        Assert.Equal(SectionSaisie.Variantes, vm.SectionVariantes.Section);
        Assert.Equal(7, vm.SectionVariantes.Champs.Count);
    }

    [Fact]
    public void Sections_nommees_portent_la_bonne_section()
    {
        var vm = new MainViewModel(Outils.Parametres);
        Assert.Equal(SectionSaisie.Foyer, vm.SectionFoyer.Section);
        Assert.Equal(SectionSaisie.Revenus, vm.SectionRevenus.Section);
        Assert.Equal(SectionSaisie.LocationMeublee, vm.SectionLocationMeublee.Section);
        Assert.Equal(SectionSaisie.Charges, vm.SectionCharges.Section);
        Assert.Equal(SectionSaisie.ReductionsCredits, vm.SectionReductionsCredits.Section);
        Assert.Equal(SectionSaisie.Pas, vm.SectionPas.Section);
        Assert.Same(vm.Sections[0], vm.SectionFoyer);
        Assert.Same(vm.Sections[1], vm.SectionRevenus);
        Assert.Same(vm.Sections[2], vm.SectionLocationMeublee);
        Assert.Same(vm.Sections[3], vm.SectionCharges);
        Assert.Same(vm.Sections[4], vm.SectionReductionsCredits);
        Assert.Same(vm.Sections[5], vm.SectionPas);
    }

    [Fact]
    public void Titre_de_fenetre_construit_a_partir_du_millesime()
    {
        var vm = new MainViewModel(Outils.Parametres);
        Assert.Equal("ImpotSource " + InformationsApplication.Version + " \u2014 " + vm.Millesime, vm.TitreFenetre);
        Assert.Contains("2025", vm.TitreFenetre, StringComparison.Ordinal);
    }

    private static ImpotSource.Optimiseur.ResultatOptimisation OptimiseurRefuse(ImpotSource.Optimiseur.EntreeOptimisation e, ParametresFoyer p) =>
        throw new ArgumentException("Alternative refusée (test).");

    [Fact]
    public void Un_refus_de_l_optimiseur_conserve_le_resultat_principal_et_vide_les_variantes()
    {
        // Après le calcul du moteur, l'optimiseur ne refuse pas une saisie valide avec ses données réelles : le refus est simulé par un optimiseur injecté.
        var vm = new MainViewModel(Outils.Parametres, OptimiseurRefuse);
        var noms = new List<string?>();
        vm.PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        Outils.Remplir(vm, ("0DA", "1980"), ("1AJ", "40 000"));
        Assert.Equal(EtatCalcul.Calcule, vm.Etat);
        Assert.NotNull(vm.Resultat);
        Assert.NotEmpty(vm.Lignes);
        Assert.Empty(vm.Variantes);
        Assert.Empty(vm.EffetsMarginaux);
        Assert.Contains("Alternative refusée (test).", vm.MessageVariantes, StringComparison.Ordinal);
        Assert.Contains(nameof(MainViewModel.MessageVariantes), noms);
        Assert.Null(vm.MessageRefus);
    }

    [Fact]
    public void Le_message_des_variantes_disparait_quand_l_optimiseur_reussit()
    {
        var vm = Valide();
        Assert.Equal(string.Empty, vm.MessageVariantes);
        Assert.NotEmpty(vm.Variantes);
    }

    [Fact]
    public void Une_exception_de_l_optimiseur_autre_qu_un_refus_n_est_pas_avalee()
    {
        var vm = new MainViewModel(Outils.Parametres, (_, _) => throw new InvalidOperationException("défaut"));
        Assert.Throws<InvalidOperationException>(() => Outils.Remplir(vm, ("0DA", "1980"), ("1AJ", "40 000")));
    }

    [Fact]
    public void Un_refus_du_moteur_n_appelle_pas_l_optimiseur()
    {
        var appels = 0;
        var vm = new MainViewModel(Outils.Parametres, (e, p) => { appels++; return ImpotSource.Optimiseur.Optimiseur.Optimiser(e, p); });
        Outils.Remplir(vm, ("0DA", "1980"), ("1AJ", "40 000"), ("0BT", "oui"));
        Assert.Equal(EtatCalcul.Refuse, vm.Etat);
        Assert.Equal(0, appels);
        Assert.Equal(string.Empty, vm.MessageVariantes);
    }

    [Fact]
    public void Un_calcul_apparait_des_que_la_saisie_est_valide()
    {
        var vm = new MainViewModel(Outils.Parametres);
        vm.Formulaire["0DA"].Texte = "1980";
        Assert.Equal(EtatCalcul.Calcule, vm.Etat);
        Assert.NotNull(vm.Resultat);
        vm.Formulaire["1AJ"].Texte = "40 000";
        var impotAvant = Brute(vm, ClesResultat.ImpotNet);
        vm.Formulaire["1AJ"].Texte = "60000";
        Assert.True(Brute(vm, ClesResultat.ImpotNet) > impotAvant);
    }

    [Fact]
    public void La_saisie_invalide_efface_le_resultat_et_liste_les_erreurs()
    {
        var vm = Valide();
        Assert.True(vm.EstCalcule);
        vm.Formulaire["1AJ"].Texte = "12,5";
        Assert.Equal(EtatCalcul.Incomplet, vm.Etat);
        Assert.Null(vm.Resultat);
        Assert.Empty(vm.Lignes);
        Assert.Empty(vm.Trace);
        Assert.Empty(vm.Variantes);
        Assert.Empty(vm.EffetsMarginaux);
        var erreur = Assert.Single(vm.Erreurs);
        Assert.Equal("1AJ", erreur.Code);
        Assert.Contains("incomplète", vm.MessageEtat, StringComparison.Ordinal);
        vm.Formulaire["1AJ"].Texte = "40000";
        Assert.True(vm.EstCalcule);
        Assert.Empty(vm.Erreurs);
    }

    [Fact]
    public void Un_refus_du_moteur_est_affiche_avec_son_message()
    {
        var vm = Valide();
        // Case T (parent isolé) sans enfant à charge : refusée par le moteur.
        vm.Formulaire["0BT"].Coche = true;
        Assert.Equal(EtatCalcul.Refuse, vm.Etat);
        Assert.True(vm.EstRefuse);
        Assert.Null(vm.Resultat);
        Assert.Contains("case T", vm.MessageRefus, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(vm.MessageRefus!, vm.MessageEtat, StringComparison.Ordinal);
        Assert.Empty(vm.Erreurs);
        vm.Formulaire["0CF"].Texte = "1";
        Assert.True(vm.EstCalcule);
        Assert.Null(vm.MessageRefus);
    }

    [Fact]
    public void Le_recalcul_notifie_PropertyChanged()
    {
        var vm = Valide();
        var noms = new List<string?>();
        vm.PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        vm.Formulaire["1AJ"].Texte = "50000";
        foreach (var attendu in new[] { nameof(MainViewModel.Resultat), nameof(MainViewModel.Lignes), nameof(MainViewModel.Trace), nameof(MainViewModel.Variantes), nameof(MainViewModel.Etat) })
        {
            Assert.Contains(attendu, noms);
        }

        noms.Clear();
        vm.Formulaire["1AJ"].Texte = "x";
        Assert.Contains(nameof(MainViewModel.Etat), noms);
        Assert.Contains(nameof(MainViewModel.EstIncomplet), noms);
        Assert.Contains(nameof(MainViewModel.Erreurs), noms);
        Assert.Contains(nameof(MainViewModel.MessageEtat), noms);
    }

    [Fact]
    public void Les_modifications_groupees_ne_recalculent_qu_une_fois()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var recalculs = 0;
        vm.PropertyChanged += (_, e) => recalculs += e.PropertyName == nameof(MainViewModel.Resultat) ? 1 : 0;
        Outils.Remplir(vm, ("0DA", "1980"), ("1AJ", "30000"), ("2DC", "500"), ("8HV", "300"));
        Assert.Equal(1, recalculs);
        Assert.True(vm.EstCalcule);
    }

    [Fact]
    public void Le_resultat_detaille_a_les_lignes_attendues_dans_l_ordre()
    {
        var vm = Valide();
        var attendu = new[]
        {
            ClesResultat.RevenuBrutGlobal, ClesResultat.RevenuNetImposable, ClesResultat.NombreParts, ClesResultat.DroitsSimples, ClesResultat.Decote,
            ClesResultat.Reductions, ClesResultat.Credits, ClesResultat.Pfu, ClesResultat.Cehr, ClesResultat.Cdhr, ClesResultat.PrelevementsSociaux,
            ClesResultat.ImpotNet, ClesResultat.Rfr, ClesResultat.TauxPas, ClesResultat.MontantMisEnRecouvrement, ClesResultat.Restitution,
            ClesResultat.PasPreleve, ClesResultat.AcomptesVerses, ClesResultat.SoldeImpot, ClesResultat.MontantAPayer, ClesResultat.MontantRembourse,
        };
        Assert.Equal(attendu, vm.Lignes.Select(l => l.Cle));
        Assert.Same(vm.Lignes, vm.Resultat!.Lignes);
        Assert.All(vm.Lignes, l =>
        {
            Assert.False(string.IsNullOrWhiteSpace(l.Libelle));
            Assert.False(string.IsNullOrWhiteSpace(l.Affichage));
        });
    }

    [Fact]
    public void Les_valeurs_brutes_sont_celles_du_moteur_sans_recalcul()
    {
        var vm = Outils.Remplir(
            new MainViewModel(Outils.Parametres), ("0DA", "1980"), ("0DB", "1982"), ("Situation", "M"), ("0CF", "2"), ("1AJ", "55000"), ("1BJ", "20000"), ("2DC", "3000"),
            ("7UF", "400"), ("7GA", "1200"), ("8HV", "2500"), ("8IV", "300"), ("8HW", "100"));
        var foyer = CorrespondanceFoyer.Construire(vm.Formulaire, Outils.Parametres);
        var r = ImpotFoyer.Calculer(foyer, Outils.Parametres);
        var pas = r.PrelevementSource!;
        Assert.Equal(r.RevenuImposable.RevenuBrutGlobal, Brute(vm, ClesResultat.RevenuBrutGlobal));
        Assert.Equal(r.RevenuImposable.RevenuImposable, Brute(vm, ClesResultat.RevenuNetImposable));
        Assert.Equal(r.Impot.QuotientFamilial.NombreParts, Brute(vm, ClesResultat.NombreParts));
        Assert.Equal(r.Impot.ImpotAvantDecote, Brute(vm, ClesResultat.DroitsSimples));
        Assert.Equal(r.Impot.Decote.Decote, Brute(vm, ClesResultat.Decote));
        Assert.Equal(r.Reductions, Brute(vm, ClesResultat.Reductions));
        Assert.Equal(r.Pfu.Montant, Brute(vm, ClesResultat.Pfu));
        Assert.Equal(r.Cehr.Contribution, Brute(vm, ClesResultat.Cehr));
        Assert.Equal(r.Cdhr.Contribution, Brute(vm, ClesResultat.Cdhr));
        Assert.Equal(r.PrelevementsSociaux.Total, Brute(vm, ClesResultat.PrelevementsSociaux));
        Assert.Equal(r.ImpotNet, Brute(vm, ClesResultat.ImpotNet));
        Assert.Equal(r.RfrRetenu, Brute(vm, ClesResultat.Rfr));
        Assert.Equal(pas.TauxFoyer.Taux, Brute(vm, ClesResultat.TauxPas));
        Assert.Equal(r.MontantMisEnRecouvrement, Brute(vm, ClesResultat.MontantMisEnRecouvrement));
        Assert.Equal(r.Restitution, Brute(vm, ClesResultat.Restitution));
        Assert.Equal(pas.Regularisation.PasPreleve, Brute(vm, ClesResultat.PasPreleve));
        Assert.Equal(pas.Regularisation.AcomptesVerses, Brute(vm, ClesResultat.AcomptesVerses));
        Assert.Equal(pas.Regularisation.Solde, Brute(vm, ClesResultat.SoldeImpot));
        Assert.Equal(pas.Regularisation.MontantAPayer, Brute(vm, ClesResultat.MontantAPayer));
        Assert.Equal(pas.Regularisation.MontantRembourse, Brute(vm, ClesResultat.MontantRembourse));
        Assert.Equal(r.ImpotNet, Assert.IsType<ResultatImpotFoyer>(vm.Resultat!.Moteur).ImpotNet);
        // Les crédits : impôt avant crédits - crédits = impôt net (aucun autre calcul dans la présentation).
        Assert.Equal(r.ImpotAvantCredits - Brute(vm, ClesResultat.Credits), r.ImpotNet);
    }

    [Fact]
    public void Les_lignes_sont_formatees_en_fr()
    {
        var vm = Valide();
        var net = vm.Resultat!.Ligne(ClesResultat.ImpotNet);
        Assert.Equal(Formats.Euros(net.Valeur), net.Affichage);
        Assert.Equal(Formats.Parts(vm.Resultat.Ligne(ClesResultat.NombreParts).Valeur), vm.Resultat.Ligne(ClesResultat.NombreParts).Affichage);
        Assert.Equal(Formats.Pourcentage(vm.Resultat.Ligne(ClesResultat.TauxPas).Valeur), vm.Resultat.Ligne(ClesResultat.TauxPas).Affichage);
        Assert.Contains("\u00A0€", net.Affichage, StringComparison.Ordinal);
    }

    [Fact]
    public void La_trace_est_celle_du_moteur_impot_puis_pas_formatee()
    {
        var vm = Outils.Remplir(new MainViewModel(Outils.Parametres), ("0DA", "1980"), ("1AJ", "40000"), ("8HV", "500"));
        var r = ImpotFoyer.Calculer(CorrespondanceFoyer.Construire(vm.Formulaire, Outils.Parametres), Outils.Parametres);
        var attendue = r.Trace.Concat(r.PrelevementSource!.Trace).ToList();
        Assert.Equal(attendue.Count, vm.Trace.Count);
        Assert.Equal(attendue.Select(l => l.Libelle), vm.Trace.Select(l => l.Libelle));
        Assert.Equal(attendue.Select(l => l.Montant), vm.Trace.Select(l => l.MontantBrut));
        Assert.Equal(attendue.Select(l => l.Code), vm.Trace.Select(l => l.Code));
        Assert.Equal(attendue.Select(l => l.Reference), vm.Trace.Select(l => l.Reference));
        Assert.Equal(r.Trace.Count, vm.Trace.Count(l => l.Section == SectionTrace.Impot));
        Assert.Equal(r.PrelevementSource.Trace.Count, vm.Trace.Count(l => l.Section == SectionTrace.PrelevementSource));
        Assert.True(vm.Trace.Take(r.Trace.Count).All(l => l.Section == SectionTrace.Impot));
        Assert.All(vm.Trace, l =>
        {
            Assert.False(string.IsNullOrEmpty(l.Montant));
            Assert.False(string.IsNullOrEmpty(l.Base));
            Assert.False(string.IsNullOrEmpty(l.Reference));
        });
        var tranche = vm.Trace.First(l => l.TauxBrut > 0m);
        Assert.Equal(Formats.Pourcentage(tranche.TauxBrut * 100m), tranche.Taux);
        Assert.Equal(Formats.Euros(tranche.MontantBrut), tranche.Montant);
        Assert.Equal(string.Empty, vm.Trace.First(l => l.TauxBrut == 0m).Taux);
    }
}
