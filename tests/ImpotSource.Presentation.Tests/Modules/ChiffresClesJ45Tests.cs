using ImpotSource.Presentation.Exemples;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Exemples;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>J45 — les chiffres clés en tête de la colonne de droite : propriétés de lecture seule, aucune valeur recalculée (exemples fictifs du catalogue).</summary>
public class ChiffresClesJ45Tests
{
    private static BancExemples Ouvrir(string identifiant)
    {
        var banc = new BancExemples();
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(identifiant)), banc.Document.DerniereErreur?.Message);
        return banc;
    }

    private static ModuleLmnp Lmnp(BancExemples b) => b.Coquille.Modules.OfType<ModuleLmnp>().Single();

    private static ModuleTaxeFonciere Tf(BancExemples b) => b.Coquille.Modules.OfType<ModuleTaxeFonciere>().Single();

    // --- IR ----------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void LignesEnTete_est_vide_sans_resultat()
    {
        var ir = new BancExemples().Coquille.Ir;
        Assert.False(ir.EstCalcule);
        Assert.Empty(ir.LignesEnTete);
    }

    [Theory]
    [InlineData("couple-salarie-deux-enfants")]
    [InlineData("couple-emploi-domicile-dons")]
    [InlineData("salarie-location-meublee-micro")]
    public void LignesEnTete_reprend_impot_net_taux_puis_le_montant_du_sens_du_solde_sans_rien_recalculer(string exemple)
    {
        var ir = Ouvrir(exemple).Coquille.Ir;
        Assert.True(ir.EstCalcule);
        var cles = ir.LignesCles.ToDictionary(l => l.Cle);
        var attenduTroisieme = cles[ClesResultat.MontantRembourse].Valeur != 0m ? ClesResultat.MontantRembourse : ClesResultat.MontantAPayer;

        Assert.Equal([ClesResultat.ImpotNet, ClesResultat.TauxPas, attenduTroisieme], ir.LignesEnTete.Select(l => l.Cle));
        foreach (var l in ir.LignesEnTete)
        {
            Assert.Equal(cles[l.Cle].Affichage, l.Affichage);
            Assert.Equal(cles[l.Cle].Valeur, l.Valeur);
        }
    }

    [Theory]
    [InlineData("couple-salarie-deux-enfants")]
    [InlineData("couple-emploi-domicile-dons")]
    [InlineData("salarie-location-meublee-micro")]
    public void LignesEnTete_porte_des_libelles_courts_et_LignesCles_garde_les_siens(string exemple)
    {
        var ir = Ouvrir(exemple).Coquille.Ir;
        var cles = ir.LignesCles.ToDictionary(l => l.Cle);
        var enTete = ir.LignesEnTete;
        Assert.Equal(Libelles.ChiffresClesIrImpotNet, enTete[0].Libelle);
        Assert.Equal(Libelles.ChiffresClesIrTauxPrelevement, enTete[1].Libelle);
        Assert.Equal(enTete[2].Cle == ClesResultat.MontantRembourse ? Libelles.ChiffresClesIrRemboursement : Libelles.ChiffresClesIrResteAPayer, enTete[2].Libelle);
        Assert.Equal("Impôt net (négatif : restitution)", cles[ClesResultat.ImpotNet].Libelle);
        Assert.Equal("Taux de prélèvement à la source du foyer", cles[ClesResultat.TauxPas].Libelle);
        Assert.Equal("Montant à payer", cles[ClesResultat.MontantAPayer].Libelle);
        Assert.Equal("Montant remboursé", cles[ClesResultat.MontantRembourse].Libelle);
    }

    [Fact]
    public void LignesEnTete_est_notifiee_avec_LignesCles()
    {
        var banc = new BancExemples();
        var noms = new List<string?>();
        banc.Coquille.Ir.PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple("couple-salarie-deux-enfants")));
        Assert.Contains(nameof(MainViewModel.LignesCles), noms);
        Assert.Contains(nameof(MainViewModel.LignesEnTete), noms);
    }

    // --- Location meublée -------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Lmnp_sans_resultat_ChiffresCles_est_vide_et_le_message_dit_quoi_faire()
    {
        var module = Lmnp(new BancExemples());
        Assert.Empty(module.ChiffresCles);
        Assert.False(string.IsNullOrWhiteSpace(module.MessageChiffresCles));
        Assert.StartsWith("À compléter", module.MessageChiffresCles, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("studio-meuble-premiere-annee")]
    [InlineData("bilan-comptable-seul")]
    public void Lmnp_reel_la_ligne_est_le_resultat_fiscal_deja_affiche(string exemple)
    {
        var module = Lmnp(Ouvrir(exemple));
        Assert.True(module.EstCalcule);
        Assert.NotEmpty(module.ResultatsTitulaires);
        Assert.InRange(module.ChiffresCles.Count, 1, 3);
        Assert.Equal(string.Empty, module.MessageChiffresCles);
        foreach (var t in module.ResultatsTitulaires)
        {
            Assert.Contains(module.ChiffresCles, l => l.Affichage == t.ResultatFiscal && l.Libelle.Contains(t.Nom, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Lmnp_les_libelles_du_bloc_sont_courts_nom_tiret_regime()
    {
        var reel = Lmnp(Ouvrir("studio-meuble-premiere-annee"));
        Assert.All(reel.ChiffresCles, l => Assert.EndsWith(" — réel", l.Libelle, StringComparison.Ordinal));
        var micro = Lmnp(Ouvrir("salarie-location-meublee-micro"));
        Assert.All(micro.ChiffresCles, l => Assert.EndsWith(" — simplifié (micro-BIC)", l.Libelle, StringComparison.Ordinal));
    }

    [Fact]
    public void Lmnp_saisie_commencee_mais_incomplete_le_bloc_affiche_le_message_d_etat()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "12 000").Loyers.Texte = "x";
        Assert.True(m.EstIncomplet);
        Assert.Empty(m.ChiffresCles);
        Assert.Equal(m.MessageEtat, m.MessageChiffresCles);
        Assert.StartsWith(Libelles.SaisieIncomplete, m.MessageChiffresCles, StringComparison.Ordinal);
    }

    [Fact]
    public void Lmnp_rien_de_saisi_le_bloc_garde_la_phrase_a_completer()
    {
        Assert.Equal(Libelles.ChiffresClesLmnpACompleter, Lmnp(new BancExemples()).MessageChiffresCles);
    }

    [Fact]
    public void Lmnp_micro_la_ligne_est_le_net_micro_de_la_phrase()
    {
        var module = Lmnp(Ouvrir("salarie-location-meublee-micro"));
        var net = module.ResultatIr!.Resultat!.Moteur.RevenuImposable.Lmnp!.Personnes[0].MicroNet;
        Assert.Contains(module.ChiffresCles, l => l.Affichage == Formats.Euros(net));
        Assert.InRange(module.ChiffresCles.Count, 1, 3);
        Assert.Contains(module.Phrases!.Phrases, p => p.Texte.Contains(Formats.Euros(net), StringComparison.Ordinal));
    }

    [Fact]
    public void Lmnp_deux_titulaires_dont_le_second_seul_en_micro_la_ligne_porte_le_nom_et_le_net_du_second()
    {
        var ir = Outils.Remplir(new MainViewModel(Outils.Parametres), ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"), ("5OI", "10000"));
        var module = new Coquille(ir).Modules.OfType<ModuleLmnp>().Single();
        var personnes = module.ResultatIr!.Resultat!.Moteur.RevenuImposable.Lmnp!.Personnes;
        Assert.Equal(decimal.Zero, personnes[0].RecettesMicro);
        Assert.True(personnes[1].RecettesMicro > decimal.Zero);

        var ligne = Assert.Single(module.ChiffresCles);
        Assert.Equal(ChoixModuleLmnp.Libelle(TitulaireLmnp.Declarant2) + " — " + Libelles.ChiffresClesLmnpRegimeSimplifie, ligne.Libelle);
        Assert.Equal(Formats.Euros(personnes[1].MicroNet), ligne.Affichage);
    }

    [Fact]
    public void Lmnp_calcule_sans_aucune_activite_le_bloc_n_a_pas_de_ligne_et_dit_quoi_faire()
    {
        var module = new Coquille(Outils.Remplir(new MainViewModel(Outils.Parametres), ("0DA", "1980"), ("1AJ", "30000"))).Modules.OfType<ModuleLmnp>().Single();
        Assert.Empty(module.ChiffresCles);
        Assert.Equal(Libelles.ChiffresClesLmnpACompleter, module.MessageChiffresCles);
    }

    [Fact]
    public void Lmnp_ChiffresCles_est_notifie_avec_le_calcul()
    {
        var banc = new BancExemples();
        var module = Lmnp(banc);
        var noms = new List<string?>();
        module.PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple("studio-meuble-premiere-annee")));
        Assert.Contains(nameof(ModuleLmnp.ChiffresCles), noms);
        Assert.Contains(nameof(ModuleLmnp.MessageChiffresCles), noms);
    }

    // --- Taxe foncière ----------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Tf_foyer_vide_le_message_dit_quoi_faire_et_le_total_est_vide()
    {
        var module = Tf(new BancExemples());
        Assert.Equal(string.Empty, module.TotalAffiche);
        Assert.False(string.IsNullOrWhiteSpace(module.MessageChiffresCles));
    }

    [Fact]
    public void Tf_saisie_commencee_mais_incomplete_le_bloc_affiche_le_message_d_etat()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.RevenuNet.Texte = "4000";
        Assert.True(m.EstIncomplet);
        Assert.False(m.EstVide);
        Assert.Equal(m.MessageEtat, m.MessageChiffresCles);
        Assert.StartsWith(Libelles.SaisieIncomplete, m.MessageChiffresCles, StringComparison.Ordinal);
    }

    [Fact]
    public void Tf_refus_du_moteur_le_bloc_affiche_le_message_d_etat_et_non_la_phrase_a_completer()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.Commune.Base.Texte = "4001";
        Assert.True(m.EstRefuse);
        Assert.Equal(m.MessageEtat, m.MessageChiffresCles);
        Assert.StartsWith("Calcul refusé", m.MessageChiffresCles, StringComparison.Ordinal);
    }

    [Fact]
    public void Tf_rien_de_saisi_le_bloc_garde_la_phrase_a_completer()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.True(m.EstVide);
        Assert.Equal(Libelles.ChiffresClesTaxeFonciereACompleter, m.MessageChiffresCles);
    }

    [Fact]
    public void Tf_exemple_calcule_le_message_est_vide_et_le_total_est_affiche()
    {
        var module = Tf(Ouvrir("proprietaire-plus-de-75-ans"));
        Assert.True(module.EstCalcule);
        Assert.Equal(string.Empty, module.MessageChiffresCles);
        Assert.NotEqual(string.Empty, module.TotalAffiche);
        Assert.NotEqual(string.Empty, module.MontantAPayerAffiche);
    }

    [Fact]
    public void Tf_MessageChiffresCles_est_notifie_avec_le_calcul()
    {
        var banc = new BancExemples();
        var module = Tf(banc);
        var noms = new List<string?>();
        module.PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple("proprietaire-plus-de-75-ans")));
        Assert.Contains(nameof(ModuleTaxeFonciere.MessageChiffresCles), noms);
    }
}
