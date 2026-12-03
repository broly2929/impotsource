using System.Collections.Specialized;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>Saisie du module « Location meublée » (J19, passe B) : liste de biens, champs texte validés (décimal fr-FR explicite, dates JJ/MM/AAAA), messages par champ, refus du moteur sans exception.</summary>
public class ModuleLmnpSaisieTests
{
    [Fact]
    public void Le_module_est_disponible_et_sa_propre_vue()
    {
        var m = OutilsLmnp.Nouveau();
        Assert.Equal(EtatModule.Disponible, m.Etat);
        Assert.False(m.EstAVenir);
        Assert.Equal("Disponible", m.EtatAffiche);
        Assert.True(string.IsNullOrEmpty(m.Mention));
        Assert.Same(m, m.Vue);
        Assert.Equal("lmnp", m.Identifiant);
    }

    [Fact]
    public void Ajouter_et_supprimer_un_bien_notifie_la_collection_et_la_saisie()
    {
        var m = OutilsLmnp.Nouveau();
        var collection = new List<NotifyCollectionChangedAction>();
        m.Biens.CollectionChanged += (_, e) => collection.Add(e.Action);
        var modifications = 0;
        m.SaisieModifiee += (_, _) => modifications++;
        var bien = m.AjouterBien();
        Assert.Equal(TitulaireLmnp.Declarant1, bien.Titulaire);
        Assert.Single(m.Biens);
        Assert.True(modifications > 0);
        Assert.True(m.SupprimerBien(bien));
        Assert.Empty(m.Biens);
        Assert.False(m.SupprimerBien(bien));
        Assert.Equal([NotifyCollectionChangedAction.Add, NotifyCollectionChangedAction.Remove], collection);
    }

    [Theory]
    [InlineData("1 234,56", "1234.56")]
    [InlineData("1234", "1234")]
    [InlineData("0,5", "0.5")]
    [InlineData("1 000", "1000")]
    public void Un_montant_est_lu_en_decimal_avec_la_virgule_et_les_espaces_de_milliers(string texte, string attendu)
    {
        var b = OutilsLmnp.Bien(OutilsLmnp.Nouveau(), "0");
        b.Loyers.Texte = texte;
        Assert.Null(b.Loyers.Erreur);
        Assert.Equal(decimal.Parse(attendu, System.Globalization.CultureInfo.InvariantCulture), b.Loyers.Montant);
    }

    [Theory]
    [InlineData("1234.56")]
    [InlineData("-5")]
    [InlineData("abc")]
    [InlineData("1,234")]
    [InlineData("1,2,3")]
    [InlineData("1 000 000 000")]
    public void Un_montant_invalide_porte_un_message_et_aucune_valeur(string texte)
    {
        var b = OutilsLmnp.Bien(OutilsLmnp.Nouveau(), "0");
        b.Loyers.Texte = texte;
        Assert.False(string.IsNullOrWhiteSpace(b.Loyers.Erreur));
        Assert.True(b.Loyers.HasErreur);
        Assert.Null(b.Loyers.Montant);
    }

    [Theory]
    [InlineData("31/12/2025", true)]
    [InlineData("1/1/2025", true)]
    [InlineData("2025-12-31", false)]
    [InlineData("31/02/2025", false)]
    [InlineData("12/31/2025", false)]
    [InlineData("31/12/25", false)]
    public void Une_date_est_saisie_JJ_MM_AAAA(string texte, bool valide)
    {
        var b = OutilsLmnp.Bien(OutilsLmnp.Nouveau(), "0");
        b.DateAcquisition.Texte = texte;
        Assert.Equal(valide, b.DateAcquisition.Erreur is null);
        Assert.Equal(valide, b.DateAcquisition.Date is not null);
    }

    [Theory]
    [InlineData("20", true)]
    [InlineData("0", false)]
    [InlineData("-3", false)]
    [InlineData("2,5", false)]
    [InlineData("abc", false)]
    public void Une_duree_est_un_entier_d_au_moins_un_an(string texte, bool valide)
    {
        var b = OutilsLmnp.Bien(OutilsLmnp.Nouveau(), "0");
        var i = b.Immobilisations[0];
        i.DureeAnnees.Texte = texte;
        Assert.Equal(valide, i.DureeAnnees.Erreur is null);
    }

    [Fact]
    public void Un_champ_obligatoire_vide_rend_la_saisie_incomplete_sans_resultat()
    {
        var m = OutilsLmnp.Nouveau();
        m.AjouterBien();
        Assert.True(m.EstIncomplet);
        Assert.Equal(EtatCalcul.Incomplet, m.EtatCalcul);
        Assert.Contains("Saisie incomplète", m.MessageEtat, StringComparison.Ordinal);
        Assert.NotEmpty(m.Erreurs);
        Assert.Contains(m.Erreurs, e => e.Message.Contains("obligatoire", StringComparison.Ordinal));
        Assert.Empty(m.ResultatsBiens);
        Assert.Null(m.Reprise);
        Assert.False(m.PeutReprendreDansIr);
    }

    [Fact]
    public void Chaque_erreur_de_saisie_nomme_le_bien_et_le_champ()
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "abc");
        Assert.Contains(m.Erreurs, e => e.Contexte.Contains("Studio", StringComparison.Ordinal) && e.Contexte.Contains("Loyers de l'année", StringComparison.Ordinal));
        b.Loyers.Texte = "100";
        Assert.Empty(m.Erreurs);
    }

    [Fact]
    public void Un_terrain_avec_une_duree_est_refuse_par_le_moteur_avec_un_message_sans_exception()
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "1000");
        b.Immobilisations[0].Nature = NatureImmobilisation.Terrain;
        Assert.True(m.EstRefuse);
        Assert.Contains("terrain", m.MessageRefus, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith("Calcul refusé : ", m.MessageEtat, StringComparison.Ordinal);
        Assert.Empty(m.ResultatsBiens);
        Assert.False(m.PeutReprendreDansIr);
        b.Immobilisations[0].DureeAnnees.Texte = string.Empty;
        Assert.True(m.EstCalcule);
    }

    [Fact]
    public void Un_cumul_admis_negatif_est_refuse_avec_un_message_explicite()
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "1000");
        var d = b.AjouterDiffere();
        d.AnneeOrigine.Texte = "2024";
        d.Montant.Texte = "5000";
        Assert.True(m.EstRefuse);
        Assert.Contains("cumul", m.MessageRefus, StringComparison.OrdinalIgnoreCase);
        Assert.Null(m.Reprise);
    }

    [Fact]
    public void Un_titulaire_sans_bien_qui_porte_des_charges_non_afferentes_est_refuse_par_le_moteur()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "1000");
        var t = m.Titulaires.Single(x => x.Titulaire == TitulaireLmnp.Declarant2);
        var c = t.AjouterCharge();
        c.Libelle.Texte = "Comptabilité";
        c.Montant.Texte = "600";
        Assert.True(m.EstRefuse);
        Assert.Contains("aucun bien", m.MessageRefus, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_trois_titulaires_et_les_dix_deficits_sont_presents_avec_leur_annee_d_origine()
    {
        var m = OutilsLmnp.Nouveau();
        Assert.Equal([TitulaireLmnp.Declarant1, TitulaireLmnp.Declarant2, TitulaireLmnp.PersonnesACharge], m.Titulaires.Select(t => t.Titulaire).ToArray());
        Assert.Equal(10, m.Deficits.Count);
        Assert.Equal("5GA", m.Deficits[0].Code);
        Assert.Equal(2015, m.Deficits[0].AnneeOrigine);
        Assert.Equal("5GJ", m.Deficits[9].Code);
        Assert.Equal(2024, m.Deficits[9].AnneeOrigine);
        m.Deficits[0].Montant.Texte = "12,5";
        Assert.NotNull(m.Deficits[0].Montant.Erreur);
    }

    [Fact]
    public void Un_module_vide_n_a_ni_resultat_ni_erreur()
    {
        var m = OutilsLmnp.Nouveau();
        Assert.True(m.EstVide);
        Assert.Empty(m.Erreurs);
        Assert.Empty(m.ResultatsBiens);
        Assert.False(m.PeutReprendreDansIr);
    }
}
