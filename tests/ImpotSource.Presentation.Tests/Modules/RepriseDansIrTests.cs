using ImpotSource.Core;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>Bouton « Reprendre dans le module IR » (J19, passe B) : cases calculées dans un contrat neutre, appliquées par la coquille après confirmation si une saisie différente est écrasée. Foyers fictifs.</summary>
public class RepriseDansIrTests
{
    private static readonly string[] CasesReel =
        ["5NA", "5OA", "5PA", "5NM", "5OM", "5PM", "5NY", "5OY", "5PY", "5WE", "5XE", "5YE"];

    private static readonly string[] Deficits = ["5GA", "5GB", "5GC", "5GD", "5GE", "5GF", "5GG", "5GH", "5GI", "5GJ"];

    private static (Coquille Coquille, DialoguesScriptes Dialogues) Nouvelle(bool document = true)
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var dialogues = new DialoguesScriptes();
        if (document)
        {
            coquille.AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), dialogues);
        }

        Outils.Remplir(coquille.Ir, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"));
        return (coquille, dialogues);
    }

    private static ModuleLmnp Lmnp(Coquille c) => (ModuleLmnp)c.Modules[1];

    private static string Texte(Coquille c, string code) => c.Ir.Formulaire[code].Texte;

    [Fact]
    public void Le_contrat_porte_les_22_cases_reel_et_deficits_et_aucune_case_micro()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "12 000");
        OutilsLmnp.Bien(m, "6 000", TitulaireLmnp.Declarant2);
        m.Titulaires[1].RecettesSoumisesCotisations = true;
        m.Deficits[0].Montant.Texte = "1 500";
        m.Deficits[9].Montant.Texte = "40";
        var cases = m.CasesPourIr!.Cases.ToDictionary(c => c.Code, c => c.Valeur);
        Assert.Equal(CasesReel.Concat(Deficits).Order().ToArray(), cases.Keys.Order().ToArray());
        Assert.Equal("11000", cases["5NA"]);
        Assert.Equal("5000", cases["5OM"]);
        Assert.Equal(string.Empty, cases["5OA"]);
        Assert.Equal(string.Empty, cases["5NM"]);
        Assert.Equal("1500", cases["5GA"]);
        Assert.Equal("40", cases["5GJ"]);
        Assert.Equal(string.Empty, cases["5GB"]);
        Assert.DoesNotContain(cases.Keys, k => k is "5NI" or "5NG" or "5NH" or "5OI");
    }

    [Fact]
    public void Un_deficit_du_titulaire_va_en_5NY_ou_5WE_et_un_resultat_nul_vide_la_case()
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "100");
        var c = b.AjouterCharge();
        c.Libelle.Texte = "Travaux";
        c.Montant.Texte = "3000";
        var cases = m.CasesPourIr!.Cases.ToDictionary(x => x.Code, x => x.Valeur);
        Assert.Equal("2900", cases["5NY"]);
        Assert.Equal(string.Empty, cases["5NA"]);
        Assert.Equal(string.Empty, cases["5WE"]);
        c.Montant.Texte = "900";
        Assert.Equal(string.Empty, m.CasesPourIr!.Cases.Single(x => x.Code == "5NA").Valeur);
    }

    [Fact]
    public void La_reprise_est_refusee_tant_que_le_calcul_du_module_est_en_erreur()
    {
        var (coquille, dialogues) = Nouvelle();
        var m = Lmnp(coquille);
        var b = OutilsLmnp.Bien(m, "12 000");
        Assert.True(m.PeutReprendreDansIr);
        b.Loyers.Texte = "abc";
        Assert.False(m.PeutReprendreDansIr);
        Assert.Null(m.CasesPourIr);
        m.ReprendreDansIr();
        Assert.Contains("calcul", m.MessageReprise, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(string.Empty, Texte(coquille, "5NA"));
        b.Loyers.Texte = "12 000";
        b.Immobilisations[0].Nature = NatureImmobilisation.Terrain;
        Assert.True(m.EstRefuse);
        Assert.False(m.PeutReprendreDansIr);
        m.ReprendreDansIr();
        Assert.Equal(string.Empty, Texte(coquille, "5NA"));
        Assert.Empty(dialogues.Journal);
    }

    [Fact]
    public void Sans_recepteur_la_commande_est_inactive()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "12 000");
        Assert.False(m.PeutReprendreDansIr);
        m.ReprendreDansIr();
        Assert.False(string.IsNullOrWhiteSpace(m.MessageReprise));
    }

    [Fact]
    public void La_coquille_remplit_les_cases_vides_sans_confirmation_et_recalcule_l_IR()
    {
        var (coquille, dialogues) = Nouvelle();
        var m = Lmnp(coquille);
        OutilsLmnp.Bien(m, "12 000");
        m.Deficits[0].Montant.Texte = "1 500";
        var notifications = 0;
        coquille.Ir.PropertyChanged += (_, e) => notifications += e.PropertyName == nameof(MainViewModel.Lignes) ? 1 : 0;
        Assert.True(m.PeutReprendreDansIr);
        m.ReprendreDansIr();
        Assert.Empty(dialogues.Journal);
        Assert.Equal("11000", Texte(coquille, "5NA"));
        Assert.Equal("1500", Texte(coquille, "5GA"));
        Assert.Equal(EtatCalcul.Calcule, coquille.Ir.Etat);
        Assert.Equal(1, notifications);
        Assert.NotNull(coquille.Ir.Lmnp);
        Assert.Equal(9500m, coquille.Ir.Lmnp!.Resultat.Valeur); // 11 000 − 1 500 de déficit antérieur 5GA imputé par l'IR
        Assert.Contains("2", m.MessageReprise, StringComparison.Ordinal);
        Assert.True(coquille.Document!.Modifie);
    }

    [Fact]
    public void Une_saisie_differente_demande_confirmation_avec_ancienne_et_nouvelle_valeur_et_le_refus_ne_change_rien()
    {
        var (coquille, dialogues) = Nouvelle();
        var m = Lmnp(coquille);
        OutilsLmnp.Bien(m, "12 000");
        Outils.Remplir(coquille.Ir, ("5NA", "5 000"), ("5NY", "300"));
        List<ChangementCaseIr>? recu = null;
        dialogues.ActionRepriseDansIr = c => recu = [.. c];
        dialogues.ConfirmationsReprise.Enqueue(false);
        var avant = ImpotSource.Presentation.Enregistrement.ContenuFoyer.Serialiser(coquille.Ir.Formulaire);
        m.ReprendreDansIr();
        Assert.Equal(["repriseIr"], dialogues.Journal);
        Assert.NotNull(recu);
        var na = recu!.Single(c => c.Code == "5NA");
        Assert.Equal("5000", na.Ancienne);
        Assert.Equal("11000", na.Nouvelle);
        var ny = recu.Single(c => c.Code == "5NY");
        Assert.Equal("300", ny.Ancienne);
        Assert.Equal(string.Empty, ny.Nouvelle);
        Assert.All(recu, c => Assert.False(string.IsNullOrWhiteSpace(c.Libelle)));
        Assert.Equal(avant, ImpotSource.Presentation.Enregistrement.ContenuFoyer.Serialiser(coquille.Ir.Formulaire));
        Assert.Contains("annulée", m.MessageReprise, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_confirmation_remplace_les_cases_reel_vide_les_cases_sans_objet_et_laisse_le_micro()
    {
        var (coquille, dialogues) = Nouvelle();
        var m = Lmnp(coquille);
        OutilsLmnp.Bien(m, "12 000");
        Outils.Remplir(coquille.Ir, ("5NA", "5000"), ("5NY", "300"), ("5OM", "70"), ("5GC", "9"), ("5NI", "2 000"));
        dialogues.ConfirmationsReprise.Enqueue(true);
        m.ReprendreDansIr();
        Assert.Equal("11000", Texte(coquille, "5NA"));
        Assert.Equal(string.Empty, Texte(coquille, "5NY"));
        Assert.Equal(string.Empty, Texte(coquille, "5OM"));
        Assert.Equal(string.Empty, Texte(coquille, "5GC"));
        Assert.Equal("2 000", Texte(coquille, "5NI"));
        Assert.Equal(EtatCalcul.Calcule, coquille.Ir.Etat);
        Assert.Contains("reprise", m.MessageReprise, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Des_valeurs_deja_identiques_ne_demandent_aucune_confirmation()
    {
        var (coquille, dialogues) = Nouvelle();
        var m = Lmnp(coquille);
        OutilsLmnp.Bien(m, "12 000");
        Outils.Remplir(coquille.Ir, ("5NA", "11 000"));
        m.ReprendreDansIr();
        Assert.Empty(dialogues.Journal);
        Assert.Equal("11 000", Texte(coquille, "5NA"));
        Assert.Contains("déjà", m.MessageReprise, StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_dialogue_attache_un_ecrasement_est_refuse()
    {
        var (coquille, _) = Nouvelle(document: false);
        var m = Lmnp(coquille);
        OutilsLmnp.Bien(m, "12 000");
        Outils.Remplir(coquille.Ir, ("5NA", "5000"));
        m.ReprendreDansIr();
        Assert.Equal("5000", Texte(coquille, "5NA"));
        Assert.False(string.IsNullOrWhiteSpace(m.MessageReprise));
    }

    [Fact]
    public void Une_case_du_declarant_2_hors_couple_est_signalee_par_l_IR_sans_planter()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        Outils.Remplir(coquille.Ir, ("Situation", "C"), ("0DA", "1980"), ("1AJ", "30000"));
        var m = Lmnp(coquille);
        OutilsLmnp.Bien(m, "12 000", TitulaireLmnp.Declarant2);
        m.ReprendreDansIr();
        Assert.Equal("11000", Texte(coquille, "5OA"));
        Assert.NotEqual(EtatCalcul.Calcule, coquille.Ir.Etat);
    }
}
