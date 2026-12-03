using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Reprise du revenu fiscal de référence et du nombre de parts depuis le module IR (J27, D49) : au clic seulement, jamais de copie continue ; bouton inactif sans résultat (infobulle dédiée) ; la coquille relaie le
/// changement de résultat de l'IR sans rien copier. Le module Taxe foncière ne connaît que le contrat neutre <see cref="ValeursIrPourTaxeFonciere"/>. Foyers fictifs.
/// </summary>
public class ModuleTaxeFonciereRepriseTests
{
    private const string Aucun = "Aucun résultat dans le module Impôt sur le revenu : rien à reprendre.";

    [Fact]
    public void Sans_fournisseur_ou_sans_resultat_le_bouton_est_inactif_avec_son_infobulle_et_le_clic_ne_change_rien()
    {
        var m = ModuleTaxeFonciereSituationTests.AvisX();
        Assert.False(m.PeutReprendreDeLIr);
        Assert.Equal(Aucun, m.InfobulleReprise);
        m.ReprendreDeLIr();
        Assert.True(m.Situation.EstVide);
        Assert.Equal(string.Empty, m.MentionOrigineReprise);
        m.DefinirFournisseurValeursIr(() => null);
        Assert.False(m.PeutReprendreDeLIr);
        Assert.Equal(Aucun, m.InfobulleReprise);
        m.ReprendreDeLIr();
        Assert.True(m.Situation.EstVide);
    }

    [Fact]
    public void Au_clic_le_RFR_et_les_parts_remplacent_les_valeurs_saisies_avec_la_mention_d_origine()
    {
        var m = ModuleTaxeFonciereSituationTests.AvisX();
        m.Situation.Rfr.Texte = "999";
        m.Situation.Parts.Texte = "3";
        ValeursIrPourTaxeFonciere? v = new(12000m, 2.5m);
        m.DefinirFournisseurValeursIr(() => v);
        var modifiees = 0;
        m.SaisieModifiee += (_, _) => modifiees++;
        Assert.True(m.PeutReprendreDeLIr);
        Assert.DoesNotContain(Aucun, m.InfobulleReprise, StringComparison.Ordinal);
        Assert.Equal("999", m.Situation.Rfr.Texte);
        m.ReprendreDeLIr();
        Assert.Equal("12000", m.Situation.Rfr.Texte);
        Assert.Equal("2,5", m.Situation.Parts.Texte);
        Assert.Equal("repris du module Impôt sur le revenu", m.MentionOrigineReprise);
        Assert.True(modifiees >= 1);
        Assert.True(m.SituationOuverte);
    }

    [Fact]
    public void Aucune_copie_continue_quand_l_IR_change_apres_la_reprise_la_mention_tombe_a_la_modification_suivante()
    {
        var m = ModuleTaxeFonciereSituationTests.AvisX();
        ValeursIrPourTaxeFonciere? v = new(12000m, 1m);
        m.DefinirFournisseurValeursIr(() => v);
        m.ReprendreDeLIr();
        v = new ValeursIrPourTaxeFonciere(50000m, 4m);
        m.ActualiserReprise();
        Assert.Equal("12000", m.Situation.Rfr.Texte);
        Assert.Equal("1", m.Situation.Parts.Texte);
        Assert.Equal("repris du module Impôt sur le revenu", m.MentionOrigineReprise);
        v = null;
        m.ActualiserReprise();
        Assert.False(m.PeutReprendreDeLIr);
        Assert.Equal("12000", m.Situation.Rfr.Texte);
        m.Situation.Rfr.Texte = "11000";
        Assert.Equal(string.Empty, m.MentionOrigineReprise);
        v = new ValeursIrPourTaxeFonciere(1m, 1m);
        m.ActualiserReprise();
        m.ReprendreDeLIr();
        Assert.Equal("repris du module Impôt sur le revenu", m.MentionOrigineReprise);
        m.Situation.Parts.Texte = "2";
        Assert.Equal(string.Empty, m.MentionOrigineReprise);
    }

    [Fact]
    public void Le_changement_d_etat_du_bouton_est_notifie()
    {
        var m = ModuleTaxeFonciereSituationTests.AvisX();
        ValeursIrPourTaxeFonciere? v = null;
        m.DefinirFournisseurValeursIr(() => v);
        var notifies = new List<string?>();
        m.PropertyChanged += (_, e) => notifies.Add(e.PropertyName);
        v = new ValeursIrPourTaxeFonciere(1m, 1m);
        m.ActualiserReprise();
        Assert.Contains(nameof(ModuleTaxeFonciere.PeutReprendreDeLIr), notifies);
        Assert.Contains(nameof(ModuleTaxeFonciere.InfobulleReprise), notifies);
        Assert.True(m.Situation.EstVide);
    }

    [Fact]
    public void La_reprise_alimente_le_calcul_des_dispositifs_apres_le_clic_seulement()
    {
        var m = ModuleTaxeFonciereSituationTests.AvisX();
        m.Situation.DateNaissance.Texte = "10/05/1949";
        m.Situation.Occupation.Valeur = "habitationPrincipale";
        ValeursIrPourTaxeFonciere? v = new(12000m, 1m);
        m.DefinirFournisseurValeursIr(() => v);
        Assert.Equal(Formats.Euros(1143m), m.TotalAffiche);
        m.ReprendreDeLIr();
        Assert.Equal(Formats.Euros(216m), m.TotalAffiche);
    }

    [Fact]
    public void La_coquille_fournit_les_valeurs_calculees_de_l_IR_au_clic_et_relaie_le_changement_de_resultat_sans_rien_copier()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var tf = coquille.Modules.OfType<ModuleTaxeFonciere>().Single();
        Assert.Null(coquille.Ir.Resultat);
        Assert.False(tf.PeutReprendreDeLIr);
        var notifies = new List<string?>();
        tf.PropertyChanged += (_, e) => notifies.Add(e.PropertyName);

        Outils.Remplir(coquille.Ir, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"));
        Assert.NotNull(coquille.Ir.Resultat);
        Assert.True(tf.PeutReprendreDeLIr);
        Assert.Contains(nameof(ModuleTaxeFonciere.PeutReprendreDeLIr), notifies);
        Assert.True(tf.Situation.EstVide);

        tf.ReprendreDeLIr();
        var rfr = coquille.Ir.Resultat!.Ligne(ClesResultat.Rfr).Valeur;
        var parts = coquille.Ir.Resultat.Ligne(ClesResultat.NombreParts).Valeur;
        Assert.Equal(rfr, tf.Situation.Rfr.Valeur);
        Assert.Equal(parts, tf.Situation.Parts.Valeur);
        var texteRfr = tf.Situation.Rfr.Texte;
        var texteParts = tf.Situation.Parts.Texte;

        Outils.Remplir(coquille.Ir, ("1AJ", "50000"));
        Assert.NotEqual(rfr, coquille.Ir.Resultat!.Ligne(ClesResultat.Rfr).Valeur);
        Assert.Equal(texteRfr, tf.Situation.Rfr.Texte);
        Assert.Equal(texteParts, tf.Situation.Parts.Texte);
        Assert.Equal("repris du module Impôt sur le revenu", tf.MentionOrigineReprise);

        tf.ReprendreDeLIr();
        Assert.Equal(coquille.Ir.Resultat.Ligne(ClesResultat.Rfr).Valeur, tf.Situation.Rfr.Valeur);
    }

    [Fact]
    public void Le_bouton_redevient_inactif_quand_l_IR_n_a_plus_de_resultat()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var tf = coquille.Modules.OfType<ModuleTaxeFonciere>().Single();
        Outils.Remplir(coquille.Ir, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"));
        Assert.True(tf.PeutReprendreDeLIr);
        Outils.Remplir(coquille.Ir, ("Situation", string.Empty));
        Assert.Null(coquille.Ir.Resultat);
        Assert.False(tf.PeutReprendreDeLIr);
        Assert.Equal(Aucun, tf.InfobulleReprise);
    }
}
