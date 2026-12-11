using System.ComponentModel;
using System.Globalization;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Regles;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// J44, « Tout bouton gris dit pourquoi » : pour chacun des six boutons, une infobulle jamais vide (l'action quand le bouton est actif, la raison quand il est gris) et une raison (vide quand le bouton est actif),
/// notifiées à chaque recalcul. Les textes sont comparés à des constantes publiques. Aucune règle fiscale ; foyers fictifs.
/// </summary>
public class BoutonsGrisTests
{
    private static List<string> Ecouter(INotifyPropertyChanged o)
    {
        var noms = new List<string>();
        o.PropertyChanged += (_, e) => noms.Add(e.PropertyName ?? string.Empty);
        return noms;
    }

    private static string Format(string modele, object argument) => string.Format(CultureInfo.InvariantCulture, modele, argument);

    // ---- Reprendre dans l'impôt sur le revenu (vue experte et parcours : même ViewModel) ----

    private static void RepriseGrise(ModuleLmnp m, string raison)
    {
        Assert.False(m.PeutReprendreDansIr);
        Assert.Equal(raison, m.MessageBlocageReprise);
        Assert.Equal(raison, m.InfobulleReprendreDansIr);
    }

    [Fact]
    public void Reprise_sans_recepteur_dit_que_la_reprise_est_indisponible()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "9 000");
        m.DefinirRecepteurIr(null);
        RepriseGrise(m, TextesBlocageLmnp.RepriseSansRecepteur);
    }

    [Fact]
    public void Reprise_avec_saisie_incomplete_compte_les_champs_signales()
    {
        var m = OutilsLmnp.Nouveau();
        m.DefinirRecepteurIr(_ => new ResultatRepriseIr(true, "ok"));
        OutilsLmnp.Bien(m, "abc");
        Assert.True(m.EstIncomplet);
        RepriseGrise(m, Format(TextesBlocageLmnp.RepriseSaisieIncomplete, m.Erreurs.Count));
        Assert.Contains("(1)", m.MessageBlocageReprise, StringComparison.Ordinal);
    }

    [Fact]
    public void Reprise_sans_logement_demande_d_ajouter_un_logement()
    {
        var m = OutilsLmnp.Nouveau();
        m.DefinirRecepteurIr(_ => new ResultatRepriseIr(true, "ok"));
        RepriseGrise(m, TextesBlocageLmnp.RepriseSansLogement);
    }

    [Fact]
    public void Reprise_avec_calcul_refuse_cite_le_motif()
    {
        var m = OutilsLmnp.Nouveau();
        m.DefinirRecepteurIr(_ => new ResultatRepriseIr(true, "ok"));
        var b = OutilsLmnp.Bien(m, "1000");
        b.Immobilisations[0].Nature = NatureImmobilisation.Terrain;
        Assert.True(m.EstRefuse);
        RepriseGrise(m, Format(TextesBlocageLmnp.RepriseCalculRefuse, m.MessageRefus!));
    }

    [Fact]
    public void Reprise_active_a_une_raison_vide_et_une_infobulle_qui_decrit_l_action()
    {
        var m = OutilsLmnp.Nouveau();
        m.DefinirRecepteurIr(_ => new ResultatRepriseIr(true, "ok"));
        OutilsLmnp.Bien(m, "9 000");
        Assert.True(m.PeutReprendreDansIr);
        Assert.Equal(string.Empty, m.MessageBlocageReprise);
        Assert.Equal(TextesBlocageLmnp.RepriseAction, m.InfobulleReprendreDansIr);
    }

    [Fact]
    public void La_raison_de_la_reprise_est_vide_si_et_seulement_si_le_bouton_est_actif_et_l_infobulle_n_est_jamais_vide()
    {
        var m = OutilsLmnp.Nouveau();
        m.DefinirRecepteurIr(_ => new ResultatRepriseIr(true, "ok"));
        var etapes = new List<Action>
        {
            () => { },
            () => OutilsLmnp.Bien(m, "abc"),
            () => m.Biens[0].Loyers.Texte = "9 000",
            () => m.Biens[0].Immobilisations[0].Nature = NatureImmobilisation.Terrain,
            () => m.Biens[0].Immobilisations[0].Nature = NatureImmobilisation.Construction,
            () => m.DefinirRecepteurIr(null),
        };
        foreach (var etape in etapes)
        {
            etape();
            Assert.Equal(m.PeutReprendreDansIr, m.MessageBlocageReprise.Length == 0);
            Assert.NotEqual(string.Empty, m.InfobulleReprendreDansIr);
        }
    }

    [Fact]
    public void Le_changement_de_la_raison_et_de_l_infobulle_de_reprise_est_notifie_a_chaque_recalcul_et_au_branchement()
    {
        var m = OutilsLmnp.Nouveau();
        var noms = Ecouter(m);
        var b = OutilsLmnp.Bien(m, "9 000");
        Assert.Contains(nameof(ModuleLmnp.MessageBlocageReprise), noms);
        Assert.Contains(nameof(ModuleLmnp.InfobulleReprendreDansIr), noms);
        noms.Clear();
        b.Loyers.Texte = "9 100";
        Assert.Contains(nameof(ModuleLmnp.MessageBlocageReprise), noms);
        Assert.Contains(nameof(ModuleLmnp.InfobulleReprendreDansIr), noms);
        noms.Clear();
        m.DefinirRecepteurIr(_ => new ResultatRepriseIr(true, "ok"));
        Assert.Contains(nameof(ModuleLmnp.MessageBlocageReprise), noms);
        Assert.Contains(nameof(ModuleLmnp.InfobulleReprendreDansIr), noms);
    }

    // ---- Importer une liasse ou un bilan ----

    [Fact]
    public async Task Import_de_la_liasse_sans_foyer_dit_d_ouvrir_un_foyer_puis_decrit_l_action_apres_le_branchement()
    {
        var m = OutilsLmnp.Nouveau();
        var noms = Ecouter(m);
        Assert.False(m.PeutImporterLiasse);
        Assert.Equal(TextesBlocageLmnp.ImporterLiasseAucunFoyer, m.InfobulleImporterLiasse);
        Assert.Equal(TextesBlocageLmnp.ImporterLiasseAucunFoyer, m.MessageBlocageImporterLiasse);
        m.DefinirImporteurLiasse(() => Task.FromResult(true));
        Assert.True(m.PeutImporterLiasse);
        Assert.Equal(TextesBlocageLmnp.ImporterLiasseAction, m.InfobulleImporterLiasse);
        Assert.Equal(string.Empty, m.MessageBlocageImporterLiasse);
        Assert.Contains(nameof(ModuleLmnp.InfobulleImporterLiasse), noms);
        Assert.Contains(nameof(ModuleLmnp.MessageBlocageImporterLiasse), noms);
        Assert.True(await m.ImporterLiasseAsync());
    }

    // ---- Utiliser cette durée ----

    private static ImmobilisationSaisie Immo(string valeur = "100 000") => OutilsLmnp.Bien(OutilsLmnp.Nouveau(), "9 000", valeur: valeur, duree: "20").Immobilisations[0];

    private static void DureeGrise(DeductionDuree d)
    {
        Assert.False(d.PeutUtiliser);
        Assert.NotEqual(string.Empty, d.Message);
        Assert.Equal(d.Message, d.InfobulleUtiliser);
        Assert.Equal(d.Message, d.MessageBlocageUtiliser);
    }

    [Fact]
    public void Utiliser_cette_duree_gris_reprend_le_message_de_la_zone_dans_chacun_des_neuf_refus()
    {
        var cas = new List<(string Nom, Action<ImmobilisationSaisie> Saisie)>
        {
            ("rien", _ => { }),
            ("montant invalide", i => i.DeductionDuree.Dotation.Texte = "abc"),
            ("valeur absente", i => { i.Valeur.Texte = string.Empty; i.DeductionDuree.Dotation.Texte = "2 000"; }),
            ("deux methodes", i => { i.DeductionDuree.Dotation.Texte = "2 000"; i.DeductionDuree.CumulPremiereAnnee.Texte = "3 000"; }),
            ("dotation nulle", i => i.DeductionDuree.Dotation.Texte = "0"),
            ("un seul cumul", i => i.DeductionDuree.CumulPremiereAnnee.Texte = "3 000"),
            ("cumuls decroissants", i => { i.DeductionDuree.CumulPremiereAnnee.Texte = "5 000"; i.DeductionDuree.CumulAnneeSuivante.Texte = "3 000"; }),
            ("cumuls egaux", i => { i.DeductionDuree.CumulPremiereAnnee.Texte = "3 000"; i.DeductionDuree.CumulAnneeSuivante.Texte = "3 000"; }),
            ("hors bornes", i => i.DeductionDuree.Dotation.Texte = "1"),
        };
        var messages = new HashSet<string>();
        foreach (var (nom, saisie) in cas)
        {
            var i = Immo();
            saisie(i);
            DureeGrise(i.DeductionDuree);
            Assert.True(messages.Add(i.DeductionDuree.Message), nom);
        }

        Assert.Equal(9, messages.Count);
    }

    [Fact]
    public void Utiliser_cette_duree_actif_a_une_raison_vide_et_une_infobulle_qui_decrit_l_action()
    {
        var i = Immo();
        i.DeductionDuree.Dotation.Texte = "2 000";
        Assert.True(i.DeductionDuree.PeutUtiliser);
        Assert.Equal(string.Empty, i.DeductionDuree.MessageBlocageUtiliser);
        Assert.Equal(TextesBlocageLmnp.DureeAction, i.DeductionDuree.InfobulleUtiliser);
    }

    [Fact]
    public void Utiliser_cette_duree_pour_un_terrain_garde_une_infobulle_non_vide_et_aucune_raison()
    {
        var i = Immo();
        i.Nature = NatureImmobilisation.Terrain;
        Assert.False(i.DeductionDuree.Applicable);
        Assert.Equal(TextesBlocageLmnp.DureeAction, i.DeductionDuree.InfobulleUtiliser);
        Assert.Equal(string.Empty, i.DeductionDuree.MessageBlocageUtiliser);
    }

    [Fact]
    public void Le_changement_de_la_valeur_d_origine_notifie_l_infobulle_et_la_raison_de_la_duree()
    {
        var i = Immo();
        i.DeductionDuree.Dotation.Texte = "2 000";
        var noms = Ecouter(i.DeductionDuree);
        i.Valeur.Texte = string.Empty;
        Assert.Contains(nameof(DeductionDuree.InfobulleUtiliser), noms);
        Assert.Contains(nameof(DeductionDuree.MessageBlocageUtiliser), noms);
        DureeGrise(i.DeductionDuree);
    }

    // ---- Utiliser cette base (taxe foncière) ----

    [Fact]
    public void Utiliser_cette_base_sans_valeur_locative_demande_de_la_saisir()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.False(m.PeutUtiliserBase);
        Assert.Equal(TextesBlocageTaxeFonciere.BaseSansValeurLocative, m.MessageBlocageUtiliserBase);
        Assert.Equal(TextesBlocageTaxeFonciere.BaseSansValeurLocative, m.InfobulleUtiliserBase);
    }

    [Fact]
    public void Utiliser_cette_base_avec_une_valeur_locative_invalide_demande_de_la_corriger()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.ValeurLocative.Texte = "abc";
        Assert.False(m.PeutUtiliserBase);
        Assert.Equal(TextesBlocageTaxeFonciere.BaseValeurLocativeInvalide, m.MessageBlocageUtiliserBase);
        Assert.Equal(TextesBlocageTaxeFonciere.BaseValeurLocativeInvalide, m.InfobulleUtiliserBase);
    }

    [Fact]
    public void Utiliser_cette_base_avec_une_valeur_locative_valide_decrit_l_action_et_notifie()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        var noms = Ecouter(m);
        m.ValeurLocative.Texte = "7000";
        Assert.True(m.PeutUtiliserBase);
        Assert.Equal(string.Empty, m.MessageBlocageUtiliserBase);
        Assert.Equal(TextesBlocageTaxeFonciere.BaseAction, m.InfobulleUtiliserBase);
        Assert.Contains(nameof(ModuleTaxeFonciere.InfobulleUtiliserBase), noms);
        Assert.Contains(nameof(ModuleTaxeFonciere.MessageBlocageUtiliserBase), noms);
    }

    [Fact]
    public void Apres_le_chargement_d_un_foyer_vide_la_phrase_revient_a_valeur_locative_vide()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.ValeurLocative.Texte = "7000";
        var noms = Ecouter(m);
        m.ChargerSection(null);
        Assert.Equal(TextesBlocageTaxeFonciere.BaseSansValeurLocative, m.MessageBlocageUtiliserBase);
        Assert.Equal(TextesBlocageTaxeFonciere.BaseSansValeurLocative, m.InfobulleUtiliserBase);
        Assert.Contains(nameof(ModuleTaxeFonciere.InfobulleUtiliserBase), noms);
        Assert.Contains(nameof(ModuleTaxeFonciere.MessageBlocageUtiliserBase), noms);
    }
}
