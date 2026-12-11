using System.ComponentModel;
using ImpotSource.Core;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Écran de relecture : pourquoi « Appliquer » est inactif (J37b, D56). Une phrase unique, dans l'ordre aucun bien, aucun logement choisi, case de confirmation non cochée, aucune ligne applicable,
/// aucune ligne cochée ; nulle dès que « Appliquer » est actif. PDF fictifs en mémoire, aucun document réel.
/// </summary>
public class BlocageRelectureTests
{
    private const string PhraseAucunLogement = "Aucun logement choisi : choisissez le logement concerné dans la liste ci-dessus.";

    private const string PhraseNonConfirme = "Case « Cette liasse ne concerne que ce logement » non cochée : cochez-la pour pouvoir importer.";

    private const string PhraseAucuneCochee = "Aucune ligne cochée : cochez au moins une ligne à reprendre.";

    private static ModuleLmnp NouveauModule() => new Coquille(new MainViewModel(Outils.Parametres)).Modules.OfType<ModuleLmnp>().Single();

    private static BienSaisie BienComplet(ModuleLmnp m, string nom)
    {
        var b = m.AjouterBien();
        b.Libelle.Texte = nom;
        var t = b.AjouterImmobilisation();
        t.Libelle.Texte = "Terrain";
        t.Nature = NatureImmobilisation.Terrain;
        t.MiseEnService.Texte = "01/04/2022";
        var c = b.AjouterImmobilisation();
        c.Libelle.Texte = "Constructions";
        c.Nature = NatureImmobilisation.Construction;
        c.MiseEnService.Texte = "01/04/2022";
        return b;
    }

    private static RelectureImport Relecture(ModuleLmnp m, LiasseFictive? liasse = null)
    {
        var resultat = LiasseFictive.Lire(liasse ?? new LiasseFictive());
        Assert.True(resultat.EstReconnu, resultat.Message);
        return new RelectureImport(resultat.Document!, new CibleImportLmnp(m));
    }

    [Fact]
    public void Sans_aucun_bien_la_phrase_demande_le_nom_du_nouveau_logement()
    {
        var r = Relecture(NouveauModule());

        Assert.False(r.PeutAppliquer);
        Assert.True(r.APhraseBlocage);
        Assert.Equal("Saisissez le nom du nouveau logement.", r.PhraseBlocage);
    }

    [Fact]
    public void Avec_plusieurs_biens_et_aucun_choisi_la_phrase_demande_de_choisir_le_logement_et_differe_du_cas_sans_bien()
    {
        var m = NouveauModule();
        BienComplet(m, "Studio A");
        BienComplet(m, "Studio B");

        var r = Relecture(m);
        // Le module présélectionne le logement affiché ; sans logement affiché la sélection est vide (cas simulé ici).
        r.Choix!.Selection = null;

        Assert.Null(r.Choix.Selection);
        Assert.Equal(PhraseAucunLogement, r.PhraseBlocage);
    }

    [Fact]
    public void Avec_un_logement_choisi_mais_non_confirme_la_phrase_nomme_la_case_a_cocher()
    {
        var m = NouveauModule();
        BienComplet(m, "Studio A");

        var r = Relecture(m);

        Assert.NotNull(r.Choix!.Selection);
        Assert.False(r.Choix.Confirme);
        Assert.Equal(PhraseNonConfirme, r.PhraseBlocage);
    }

    [Fact]
    public void Le_blocage_se_leve_dans_l_ordre_choisir_le_logement_puis_cocher_la_case()
    {
        var m = NouveauModule();
        BienComplet(m, "Studio A");
        BienComplet(m, "Studio B");
        var r = Relecture(m);
        r.Choix!.Selection = null;
        var notifications = new List<string?>();
        ((INotifyPropertyChanged)r).PropertyChanged += (_, e) => notifications.Add(e.PropertyName);

        Assert.Equal(PhraseAucunLogement, r.PhraseBlocage);
        Assert.False(r.PeutAppliquer);

        r.Choix.Selection = r.Choix.Options[0];
        Assert.Equal(PhraseNonConfirme, r.PhraseBlocage);
        Assert.False(r.PeutAppliquer);
        Assert.Contains(nameof(RelectureImport.PhraseBlocage), notifications);

        notifications.Clear();
        r.Choix.Confirme = true;
        Assert.True(r.PeutAppliquer);
        Assert.Null(r.PhraseBlocage);
        Assert.False(r.APhraseBlocage);
        Assert.Contains(nameof(RelectureImport.PhraseBlocage), notifications);
        Assert.Contains(nameof(RelectureImport.APhraseBlocage), notifications);
        Assert.Contains(nameof(RelectureImport.PeutAppliquer), notifications);

        // Un autre logement retire la confirmation : le blocage revient.
        r.Choix.Selection = r.Choix.Options[1];
        Assert.False(r.Choix.Confirme);
        Assert.Equal(PhraseNonConfirme, r.PhraseBlocage);
    }

    [Fact]
    public void Un_logement_confirme_sans_aucune_immobilisation_dit_pourquoi_aucune_ligne_n_est_applicable_avec_les_natures_de_l_onglet_Biens()
    {
        var m = NouveauModule();
        m.AjouterBien().Libelle.Texte = "Studio vide";
        var liasse = new LiasseFictive();
        liasse.CodesRemplaces[570] = "5l0";
        var r = Relecture(m, liasse);

        r.Choix!.Confirme = true;

        Assert.Equal(0, r.NombreRetenues);
        Assert.Equal(
            "Aucune ligne n'est applicable à ce logement : "
            + "Aucune immobilisation de nature « Terrain (non amorti) » dans ce logement : ajoutez-la dans l'onglet Logements, ou saisissez la valeur à la main. Vous pouvez aussi cocher « Créer le terrain » pour la créer avec cette valeur."
            + " ; Aucune immobilisation de nature « Construction » dans ce logement : ajoutez-la dans l'onglet Logements, ou saisissez la valeur à la main. Vous pouvez aussi cocher « Créer la construction » pour la créer avec cette valeur.",
            r.PhraseBlocage);
    }

    [Fact]
    public void Plusieurs_constructions_donnent_le_motif_pluriel_avec_la_nature_telle_qu_ecrite_dans_la_liste()
    {
        var m = NouveauModule();
        var b = BienComplet(m, "Studio A");
        var c2 = b.AjouterImmobilisation();
        c2.Nature = NatureImmobilisation.Construction;
        var terrain = b.Immobilisations.First(i => i.Nature == NatureImmobilisation.Terrain);
        b.Immobilisations.Remove(terrain);
        var liasse = new LiasseFictive();
        liasse.CodesRemplaces[570] = "5l0";
        var r = Relecture(m, liasse);

        r.Choix!.Confirme = true;

        Assert.Contains("Plusieurs immobilisations de nature « Construction » dans ce logement : ", r.PhraseBlocage, StringComparison.Ordinal);
        Assert.Contains("Aucune immobilisation de nature « Terrain (non amorti) » dans ce logement : ", r.PhraseBlocage, StringComparison.Ordinal);
    }

    [Fact]
    public void Toutes_les_lignes_decochees_la_phrase_demande_d_en_cocher_une()
    {
        var m = NouveauModule();
        BienComplet(m, "Studio A");
        var r = Relecture(m);
        r.Choix!.Confirme = true;
        Assert.True(r.PeutAppliquer);

        foreach (var ligne in r.Lignes.Where(l => l.Retenir))
        {
            ligne.Retenir = false;
        }

        Assert.False(r.PeutAppliquer);
        Assert.Equal(PhraseAucuneCochee, r.PhraseBlocage);
    }

    [Fact]
    public void Le_module_sans_choix_n_a_que_le_cas_aucune_ligne_cochee()
    {
        var resultat = LiasseFictive.Lire(new LiasseFictive());
        var r = new RelectureImport(resultat.Document!, new ModuleIr(new MainViewModel(Outils.Parametres)));

        foreach (var ligne in r.Lignes.Where(l => l.Retenir))
        {
            ligne.Retenir = false;
        }

        Assert.Null(r.Choix);
        Assert.Equal(PhraseAucuneCochee, r.PhraseBlocage);
    }

    [Fact]
    public void Quand_Appliquer_est_actif_la_phrase_est_nulle()
    {
        var m = NouveauModule();
        BienComplet(m, "Studio A");
        var r = Relecture(m);
        r.Choix!.Confirme = true;

        Assert.True(r.PeutAppliquer);
        Assert.Null(r.PhraseBlocage);
        Assert.False(r.APhraseBlocage);
    }
}
