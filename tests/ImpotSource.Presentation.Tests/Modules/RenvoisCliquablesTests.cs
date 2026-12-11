using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Parcours;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// J50 : renvois cliquables entre écrans. Un renvoi mène, par la commande unique <see cref="Coquille.Naviguer"/>, au bon module, à la bonne vue et au bon onglet, en partant d'un autre état ;
/// les segments d'un renvoi remis bout à bout redonnent le texte d'origine ; la navigation ne touche ni la saisie, ni le résultat, ni le document. Foyers fictifs.
/// </summary>
public class RenvoisCliquablesTests
{
    private static Coquille Nouvelle(bool document = true)
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        if (document)
        {
            coquille.AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), new DialoguesScriptes());
        }

        return coquille;
    }

    private static ModuleIr Ir(Coquille c) => (ModuleIr)c.Modules[0];

    private static ModuleLmnp Lmnp(Coquille c) => (ModuleLmnp)c.Modules[1];

    private static ModuleTaxeFonciere Tf(Coquille c) => (ModuleTaxeFonciere)c.Modules[2];

    private static IReadOnlyList<RenvoiVueExperte> RenvoisIr() => RenvoisParcoursIr.Liste;

    [Fact]
    public void Chaque_renvoi_du_parcours_IR_mene_a_la_vue_experte_de_l_IR_sur_son_onglet_en_partant_d_un_autre_module_et_d_un_autre_onglet()
    {
        Assert.Equal(20, RenvoisIr().Count);
        foreach (var renvoi in RenvoisIr())
        {
            var coquille = Nouvelle();
            Ir(coquille).BasculerVersParcours();
            coquille.Ir.OngletActif = "Récapitulatif";
            coquille.ModuleActif = Tf(coquille);

            coquille.Naviguer(renvoi.Destination);

            Assert.Same(Ir(coquille), coquille.ModuleActif);
            Assert.True(Ir(coquille).VueExperteActive, renvoi.Theme);
            Assert.Equal(renvoi.Onglet, coquille.Ir.OngletActif);
        }
    }

    [Fact]
    public void Les_segments_de_chaque_renvoi_IR_remis_bout_a_bout_redonnent_le_texte_et_le_lien_est_la_vue_experte_avec_son_onglet()
    {
        foreach (var renvoi in RenvoisIr())
        {
            Assert.Equal(3, renvoi.Segments.Segments.Count);
            Assert.Equal(renvoi.Texte, string.Concat(renvoi.Segments.Segments));
            Assert.Equal("la vue experte, onglet " + renvoi.Onglet, renvoi.Segments.Segments[1]);
            Assert.Equal(".", renvoi.Segments.Segments[2]);
        }
    }

    [Fact]
    public void La_destination_de_chaque_renvoi_IR_nomme_le_module_IR_la_vue_experte_et_un_onglet_de_l_IR()
    {
        foreach (var renvoi in RenvoisIr())
        {
            Assert.Equal(new DestinationRenvoi(ModuleIr.IdentifiantIr, VueRenvoi.Experte, renvoi.Onglet), renvoi.Destination);
            Assert.Contains(renvoi.Onglet, MainViewModel.OngletsExperts);
        }
    }

    [Fact]
    public void Le_renvoi_de_la_location_meublee_a_deux_liens_vers_le_module_et_vers_l_onglet_de_l_IR()
    {
        var parcours = Ir(Nouvelle()).Parcours;
        parcours["M1"].Reponse = "oui";
        var s = parcours.SegmentsRenvoiLocationMeublee.Segments;
        Assert.Equal(5, s.Count);
        Assert.Equal(parcours.RenvoiLocationMeublee, string.Concat(s));
        Assert.Equal("le module Location meublée", s[1]);
        Assert.Equal("la vue experte, onglet « Location meublée »", s[3]);
        Assert.Equal(new DestinationRenvoi(ModuleLmnp.IdentifiantLmnp, VueRenvoi.Parcours), parcours.DestinationModuleLocationMeublee);
        Assert.Equal(new DestinationRenvoi(ModuleIr.IdentifiantIr, VueRenvoi.Experte, "Location meublée"), parcours.DestinationOngletLocationMeublee);
    }

    [Fact]
    public void Le_lien_vers_le_module_Location_meublee_ouvre_son_parcours_et_le_lien_vers_l_onglet_ouvre_la_vue_experte_de_l_IR()
    {
        var coquille = Nouvelle();
        var parcours = Ir(coquille).Parcours;
        Lmnp(coquille).BasculerVersVueExperte();
        coquille.ModuleActif = Ir(coquille);

        parcours.Naviguer(parcours.DestinationModuleLocationMeublee);
        Assert.Same(Lmnp(coquille), coquille.ModuleActif);
        Assert.True(Lmnp(coquille).VueParcoursActive);

        Ir(coquille).BasculerVersParcours();
        coquille.Ir.OngletActif = "Charges";
        parcours.Naviguer(parcours.DestinationOngletLocationMeublee);
        Assert.Same(Ir(coquille), coquille.ModuleActif);
        Assert.True(Ir(coquille).VueExperteActive);
        Assert.Equal("Location meublée", coquille.Ir.OngletActif);
    }

    [Fact]
    public void Le_renvoi_de_la_location_meublee_mene_a_l_onglet_Logements_meme_apres_une_visite_de_l_onglet_Trace()
    {
        var coquille = Nouvelle();
        var m = Lmnp(coquille);
        Assert.Equal("Logements", m.OngletActif);
        m.OngletActif = "Trace";
        m.BasculerVersParcours();
        coquille.ModuleActif = Tf(coquille);

        Assert.Equal(string.Concat(m.Parcours.SegmentsRenvoi.Segments), m.Parcours.Renvoi);
        Assert.Equal(3, m.Parcours.SegmentsRenvoi.Segments.Count);
        Assert.Equal("la vue experte", m.Parcours.SegmentsRenvoi.Segments[1]);
        m.Parcours.Naviguer(m.Parcours.DestinationVueExperte);

        Assert.Same(m, coquille.ModuleActif);
        Assert.True(m.VueExperteActive);
        Assert.Equal("Logements", m.OngletActif);
    }

    [Fact]
    public void Le_renvoi_de_la_taxe_fonciere_ouvre_la_vue_experte_sans_toucher_aux_zones_depliees()
    {
        var coquille = Nouvelle();
        var tf = Tf(coquille);
        tf.BasculerVersParcours();
        tf.TeomOuverte = true;
        tf.SituationOuverte = false;
        var valeurLocative = tf.ValeurLocativeOuverte;
        coquille.ModuleActif = Lmnp(coquille);

        Assert.Equal(string.Concat(tf.Parcours.SegmentsRenvoi.Segments), tf.Parcours.Renvoi);
        Assert.Equal("la vue experte", tf.Parcours.SegmentsRenvoi.Segments[1]);
        tf.Parcours.Naviguer(tf.Parcours.DestinationVueExperte);

        Assert.Same(tf, coquille.ModuleActif);
        Assert.True(tf.VueExperteActive);
        Assert.True(tf.TeomOuverte);
        Assert.False(tf.SituationOuverte);
        Assert.Equal(valeurLocative, tf.ValeurLocativeOuverte);
    }

    [Fact]
    public void Le_lien_de_reprise_n_existe_qu_apres_une_reprise_reussie_et_mene_au_module_IR_sans_changer_sa_vue()
    {
        var coquille = Nouvelle();
        Outils.Remplir(coquille.Ir, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"));
        var m = Lmnp(coquille);
        Assert.False(m.LienRepriseActif);
        Assert.Equal(["", "", ""], m.SegmentsMessageReprise.Segments);

        OutilsLmnp.Bien(m, "12 000");
        m.ReprendreDansIr();
        Assert.True(m.LienRepriseActif);
        var s = m.SegmentsMessageReprise.Segments;
        Assert.Equal(3, s.Count);
        Assert.Equal(m.MessageReprise, string.Concat(s));
        Assert.Equal("module Impôt sur le revenu", s[1]);

        Ir(coquille).BasculerVersVueExperte();
        coquille.ModuleActif = m;
        m.AllerAuModuleIr();
        Assert.Same(Ir(coquille), coquille.ModuleActif);
        Assert.True(Ir(coquille).VueExperteActive);

        Ir(coquille).BasculerVersParcours();
        coquille.ModuleActif = m;
        m.AllerAuModuleIr();
        Assert.True(Ir(coquille).VueParcoursActive);
    }

    [Fact]
    public void Une_reprise_refusee_ou_annulee_n_a_pas_de_lien_meme_si_le_message_cite_le_module()
    {
        var coquille = Nouvelle(document: false);
        Outils.Remplir(coquille.Ir, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"), ("5NA", "500"));
        var m = Lmnp(coquille);
        OutilsLmnp.Bien(m, "12 000");
        m.ReprendreDansIr();
        Assert.NotEqual(string.Empty, m.MessageReprise);
        Assert.False(m.LienRepriseActif);
        Assert.Equal(m.MessageReprise, m.SegmentsMessageReprise.Segments[0]);

        // Annulée par l'utilisateur : le message cite « module Impôt sur le revenu », mais rien n'a été appliqué, donc aucun lien.
        var avecDocument = new Coquille(new MainViewModel(Outils.Parametres));
        var dialoguesRefus = new DialoguesScriptes();
        avecDocument.AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), dialoguesRefus);
        Outils.Remplir(avecDocument.Ir, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"), ("5NA", "500"));
        dialoguesRefus.ConfirmationsReprise.Enqueue(false);
        var annulee = Lmnp(avecDocument);
        OutilsLmnp.Bien(annulee, "12 000");
        annulee.ReprendreDansIr();
        Assert.Contains(ModuleLmnp.LienModuleIr, annulee.MessageReprise, StringComparison.Ordinal);
        Assert.False(annulee.LienRepriseActif);
        Assert.Equal(annulee.MessageReprise, annulee.SegmentsMessageReprise.Segments[0]);
    }

    [Fact]
    public void Une_destination_inconnue_leve_ArgumentException_et_ne_change_rien()
    {
        var coquille = Nouvelle();
        Ir(coquille).BasculerVersParcours();
        coquille.ModuleActif = Tf(coquille);
        Lmnp(coquille).OngletActif = "Trace";
        var ongletIr = coquille.Ir.OngletActif;
        DestinationRenvoi[] inconnues =
        [
            new("inconnu", VueRenvoi.Experte, null),
            new(ModuleIr.IdentifiantIr, VueRenvoi.Experte, "Onglet inexistant"),
            new(ModuleLmnp.IdentifiantLmnp, VueRenvoi.Experte, "Onglet inexistant"),
            new(ModuleLmnp.IdentifiantLmnp, VueRenvoi.Experte, "Saisie"),
            new(ModuleTaxeFonciere.IdentifiantTaxeFonciere, VueRenvoi.Experte, "Foyer"),
            new(ModuleIr.IdentifiantIr, VueRenvoi.Parcours, "Foyer"),
        ];
        foreach (var d in inconnues)
        {
            Assert.Throws<ArgumentException>(() => coquille.Naviguer(d));
            Assert.Same(Tf(coquille), coquille.ModuleActif);
            Assert.True(Ir(coquille).VueParcoursActive);
            Assert.Equal(ongletIr, coquille.Ir.OngletActif);
            Assert.Equal("Trace", Lmnp(coquille).OngletActif);
        }

        Assert.Throws<ArgumentNullException>(() => coquille.Naviguer(null!));
    }

    [Fact]
    public void La_navigation_ne_modifie_ni_la_saisie_ni_le_resultat_ni_le_document_et_ne_recalcule_rien()
    {
        var coquille = Nouvelle();
        Outils.Remplir(coquille.Ir, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"));
        var avant = coquille.Ir.Formulaire.Champs.Select(c => c.Texte).ToList();
        var resultat = coquille.Ir.Resultat;
        var modifie = coquille.Document!.Modifie;
        var recalculs = new List<string>();
        coquille.Ir.PropertyChanged += (_, e) => recalculs.Add(e.PropertyName ?? string.Empty);

        foreach (var renvoi in RenvoisIr())
        {
            coquille.Naviguer(renvoi.Destination);
        }

        coquille.Naviguer(new DestinationRenvoi(ModuleLmnp.IdentifiantLmnp, VueRenvoi.Experte, "Logements"));
        coquille.Naviguer(new DestinationRenvoi(ModuleTaxeFonciere.IdentifiantTaxeFonciere, VueRenvoi.Experte));

        Assert.Equal(avant, coquille.Ir.Formulaire.Champs.Select(c => c.Texte).ToList());
        Assert.Same(resultat, coquille.Ir.Resultat);
        Assert.Equal(modifie, coquille.Document.Modifie);
        Assert.DoesNotContain(nameof(MainViewModel.Resultat), recalculs);
        Assert.DoesNotContain(nameof(MainViewModel.Lignes), recalculs);
        Assert.DoesNotContain(nameof(MainViewModel.Etat), recalculs);
    }

    [Fact]
    public void Sans_coquille_un_renvoi_n_a_aucun_effet()
    {
        var parcours = new ModuleIr(new MainViewModel(Outils.Parametres)).Parcours;
        parcours.Naviguer(RenvoisIr()[0].Destination);
    }

    [Fact]
    public void L_onglet_actif_du_module_Location_meublee_est_Logements_par_defaut_notifie_et_ignore_null()
    {
        var m = Lmnp(Nouvelle());
        Assert.Equal("Logements", m.OngletActif);
        var notifies = new List<string>();
        m.PropertyChanged += (_, e) => notifies.Add(e.PropertyName ?? string.Empty);
        m.OngletActif = "Trace";
        Assert.Equal("Trace", m.OngletActif);
        Assert.Contains(nameof(ModuleLmnp.OngletActif), notifies);
        m.OngletActif = null!;
        Assert.Equal("Trace", m.OngletActif);
    }
}
