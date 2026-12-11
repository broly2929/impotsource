using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>
/// Descripteur « avis-taxe-fonciere-2026 », version 2 (J53, étape 1 ; D57 : ajout du 2026-12-09) : l'avis officiel réel n'imprime aucun intitulé de ligne ni de colonne dans sa couche texte (empreinte anonymisée du 2026-12-09) ;
/// la version 1 (intitulés en texte) est figée et reste embarquée ; la version 2 lit la grille de la page 2 par positions et ancre l'identité sur le texte réellement présent de la page 1. Les positions sont des faits de mise en page,
/// pas des paramètres fiscaux.
/// </summary>
public class DescripteurAvisTaxeFonciereVersion2Tests
{
    private const string Id = "avis-taxe-fonciere-2026";

    private static DescripteurDocument V(int version) => RegistreDescripteurs.ToutesLesVersions().Single(d => d.Id == Id && d.Version == version);

    [Fact]
    public void La_version_2_est_embarquee_a_cote_de_la_version_1_et_seule_exposee_a_la_lecture()
    {
        Assert.Equal([1, 2], RegistreDescripteurs.ToutesLesVersions().Where(d => d.Id == Id).Select(d => d.Version).ToArray());
        Assert.Equal(2, RegistreDescripteurs.Tous().Single(d => d.Id == Id).Version);
        Assert.Equal(ModuleCible.TaxeFonciere, V(2).Module);
        Assert.Equal((2025, 2026), (V(2).Millesime.AnneeRevenus, V(2).Millesime.AnneeLue));
    }

    [Fact]
    public void L_identite_s_ancre_sur_le_texte_de_la_page_1_et_sur_la_structure_de_la_grille_de_la_page_2()
    {
        var d = V(2);

        Assert.Empty(d.ReperesIdentite);
        var avis = Assert.Single(d.Pages, p => p.Id == "avis");
        Assert.Equal(["taxes foncières", "à payer", "montant de votre impôt"], avis.ReperesIdentite);
        Assert.True(avis.TolereGlyphesHorsLignesLues);
        var grille = Assert.Single(d.Pages, p => p.Id == "grille");
        Assert.Empty(grille.ReperesIdentite);
        Assert.Equal("grille-bati", grille.Grille);
        Assert.False(grille.TolereGlyphesHorsLignesLues);
        Assert.All(d.Pages, p => Assert.False(p.Facultative));
    }

    [Fact]
    public void Le_millesime_est_lu_dans_la_date_de_la_page_1()
    {
        var m = V(2).Millesime;

        Assert.Equal("Date", m.Libelle);
        Assert.Equal("avis", m.Page);
        Assert.Equal(FormeAnnee.DateJjMmAaaa, m.Forme);
        Assert.Equal(EmplacementAnnee.MemeLigne, m.Emplacement);
    }

    [Fact]
    public void La_grille_declare_sept_colonnes_contigues_en_decimal_avec_le_total_en_dernier_et_une_marge_de_3_points()
    {
        var g = Assert.Single(V(2).Grilles);

        Assert.Equal(("grille-bati", "grille", "total", 3m), (g.Id, g.Page, g.ColonneTotal, g.MargeAmbiguite));
        Assert.Equal(["commune", "syndicat", "intercommunalite", "tse", "teom", "gemapi", "total"], g.Colonnes.Select(c => c.Id).ToArray());
        // Pas régulier d'environ 67 points relevé sur l'empreinte (début des nombres vers 115, 182, 249, 316, 383, 450 et 517) : frontières à mi-chemin.
        Assert.Equal([84m, 150m, 217m, 284m, 351m, 418m, 485m], g.Colonnes.Select(c => c.De).ToArray());
        Assert.Equal([150m, 217m, 284m, 351m, 418m, 485m, 552m], g.Colonnes.Select(c => c.A).ToArray());
    }

    [Fact]
    public void Les_postes_gardent_les_champs_cibles_de_la_version_1_et_se_lisent_par_position_sans_synonyme()
    {
        var v1 = V(1);
        var v2 = V(2);

        foreach (var id in new[] { "commune", "syndicat", "intercommunalite", "tse", "teom", "gemapi" }.SelectMany(c => new[] { c + "-taux", c + "-base", c + "-cotisation" }))
        {
            var p2 = Assert.Single(v2.Postes, p => p.Id == id);
            Assert.Equal(Assert.Single(v1.Postes, p => p.Id == id).ChampCible, p2.ChampCible);
            Assert.Equal(TypeRegle.CelluleDeGrille, p2.Regle.Type);
            Assert.Empty(p2.Synonymes);
            Assert.Equal("grille", p2.Page);
        }

        Assert.Equal("tf.totalAvis", Assert.Single(v2.Postes, p => p.Id == "montant-impot").ChampCible);
        Assert.Equal("tf.montantAPayerAvis", Assert.Single(v2.Postes, p => p.Id == "montant-a-payer").ChampCible);
        Assert.Null(Assert.Single(v2.Postes, p => p.Id == "total-cotisations").ChampCible);
        Assert.Null(Assert.Single(v2.Postes, p => p.Id == "frais-de-gestion").ChampCible);
        Assert.Equal(RangeeDeGrille.Frais, Assert.Single(v2.Postes, p => p.Id == "frais-de-gestion").Regle.Rangee);
        Assert.Equal(RangeeDeGrille.MontantImpot, Assert.Single(v2.Postes, p => p.Id == "montant-impot").Regle.Rangee);
        // Les lignes de dégrèvement n'ont pas d'intitulé dans le PDF : elles ne sont pas lues.
        Assert.DoesNotContain(v2.Postes, p => p.Id.StartsWith("degrevement", StringComparison.Ordinal));
    }

    [Fact]
    public void Le_montant_a_payer_est_lu_sous_la_partie_lisible_de_son_libelle_constatee_sur_l_empreinte()
    {
        var p = Assert.Single(V(2).Postes, x => x.Id == "montant-a-payer");

        Assert.Equal("avis", p.Page);
        Assert.Equal(TypeRegle.SousLeLibelle, p.Regle.Type);
        var s = Assert.Single(p.Synonymes);
        Assert.Equal(("à payer", OrigineSynonyme.ConstateSurEmpreinte, "2026-12-09"), (s.Libelle, s.Origine, s.Date));
    }

    [Fact]
    public void Le_controle_de_la_somme_des_cotisations_est_celui_de_la_version_1()
    {
        var c = Assert.Single(V(2).Controles);

        Assert.Equal("somme-des-cotisations", c.Id);
        Assert.Equal("total-cotisations", c.Total);
        Assert.True(c.VidesVautZero);
        Assert.Equal(6, c.Termes.Count);
    }

    [Fact]
    public void La_version_1_est_intacte_et_n_a_ni_grille_ni_page_a_glyphes_toleres()
    {
        var v1 = V(1);

        Assert.Empty(v1.Grilles);
        Assert.All(v1.Pages, p => { Assert.Null(p.Grille); Assert.False(p.TolereGlyphesHorsLignesLues); });
        Assert.Equal(25, v1.Postes.Count);
    }

    [Fact]
    public void Le_millesime_de_la_version_2_est_lu_sur_la_ligne_date_situee_sous_le_libelle_a_payer()
    {
        Assert.Equal("à payer", V(2).Millesime.Apres);
        Assert.Null(V(1).Millesime.Apres);
    }

    [Fact]
    public void Le_synonyme_a_payer_dit_que_le_mot_precedent_est_masque_par_l_empreinte_et_non_illisible()
    {
        var reference = V(2).Postes.Single(p => p.Id == "montant-a-payer").Synonymes.Single().Reference ?? string.Empty;

        Assert.Contains("masqué par l'empreinte", reference, StringComparison.Ordinal);
        Assert.DoesNotContain("illisible", reference, StringComparison.Ordinal);
    }
}
