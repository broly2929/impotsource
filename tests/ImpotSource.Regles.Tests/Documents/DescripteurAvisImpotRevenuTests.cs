using System.Text.RegularExpressions;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>
/// Descripteur « avis-impot-revenu-2026 » (J39, étape 1, passe A ; D58) : avis d'impôt sur le revenu des revenus 2025, module IR. Contenu déclaré (repères d'identité, pages, sections, tableau du plafond), provenance
/// honnête des libellés (relevé sur l'empreinte d'un avis réel, hors dépôt : jamais « Officiel »), absence de toute donnée. Les déficits, les plafonds et les taux se lisent par l'adaptateur (lignes variables, libellés
/// à mot masqué) : le descripteur ne porte que l'identité, les sections, le tableau et le revenu fiscal de référence.
/// </summary>
public class DescripteurAvisImpotRevenuTests
{
    private const string Id = "avis-impot-revenu-2026";

    /// <summary>Version 1, figée (la version 2 de J39b est testée dans <see cref="DescripteurAvisImpotRevenuVersion2Tests"/>).</summary>
    private static DescripteurDocument Descripteur() => RegistreDescripteurs.ToutesLesVersions().Single(d => d.Id == Id && d.Version == 1);

    [Fact]
    public void Le_descripteur_est_embarque_en_version_1_pour_le_module_IR_et_le_millesime_revenus_2025()
    {
        var d = Descripteur();

        Assert.Equal(1, d.Version);
        Assert.Equal(ModuleCible.Ir, d.Module);
        Assert.Equal("Avis d'impôt sur le revenu 2026 (revenus 2025)", d.Titre);
        Assert.Equal(2025, d.Millesime.AnneeRevenus);
        Assert.Equal(2025, d.Millesime.AnneeLue);
        Assert.Equal("Impôt sur les revenus de", d.Millesime.Libelle);
        Assert.Equal("detail", d.Millesime.Page);
        Assert.Equal(FormeAnnee.Annee, d.Millesime.Forme);
        Assert.Equal(EmplacementAnnee.MemeLigne, d.Millesime.Emplacement);
        Assert.Empty(d.Millesime.Complements ?? []);
    }

    [Fact]
    public void L_identite_tient_au_titre_du_document_a_la_page_du_detail_des_revenus_et_a_la_page_du_revenu_fiscal_de_reference_et_du_plafond()
    {
        var d = Descripteur();

        Assert.Equal(["Impôt sur les revenus de"], d.ReperesIdentite);
        var detail = Assert.Single(d.Pages, p => p.Id == "detail");
        Assert.False(detail.Facultative);
        Assert.Equal(["Détail des revenus"], detail.ReperesIdentite);
        var synthese = Assert.Single(d.Pages, p => p.Id == "synthese");
        Assert.False(synthese.Facultative);
        Assert.Equal(["Revenu fiscal de référence", "PLAFOND EPARGNE RETRAITE"], synthese.ReperesIdentite);
        Assert.Equal(2, d.Pages.Count);
    }

    [Fact]
    public void Trois_sections_de_la_page_de_synthese_bornent_les_deficits_le_plafond_et_les_taux()
    {
        var d = Descripteur();

        Assert.Equal(
            [
                new SectionDePage("deficits", "synthese", "Déficits des locations meublées", "PLAFOND EPARGNE RETRAITE"),
                new SectionDePage("plafond", "synthese", "PLAFOND EPARGNE RETRAITE", "PRELEVEMENT A LA", true),
                new SectionDePage("autres", "synthese", "AUTRES"),
            ],
            d.Sections);
    }

    [Fact]
    public void Le_tableau_du_plafond_a_deux_colonnes_reperees_par_leur_numero_de_declarant_et_un_tableau_de_repli_a_une_colonne()
    {
        var d = Descripteur();

        Assert.Equal(["plafond", "plafond-seul"], d.Tableaux.Select(t => t.Id).ToArray());
        var t = d.Tableaux[0];
        Assert.Equal(("plafond", "synthese", "plafond", "Plafond total de"), (t.Id, t.Page, t.Section, t.PremiereLigne));
        Assert.Equal(["declarant1", "declarant2"], t.Colonnes.Select(c => c.Id).ToArray());
        Assert.Equal(["1"], t.Colonnes[0].EnTetes);
        Assert.Equal(["2"], t.Colonnes[1].EnTetes);
        Assert.Null(t.MarqueurDeBloc);

        // Repli d'un foyer d'un seul déclarant dont l'avis n'imprime pas l'en-tête de la seconde colonne : même tableau, une seule colonne (V181).
        var seul = d.Tableaux[1];
        Assert.Equal(("plafond-seul", "synthese", "plafond", "Plafond total de"), (seul.Id, seul.Page, seul.Section, seul.PremiereLigne));
        Assert.Equal(["declarant1"], seul.Colonnes.Select(c => c.Id).ToArray());
        Assert.Equal(["1"], seul.Colonnes[0].EnTetes);
    }

    [Fact]
    public void Le_revenu_fiscal_de_reference_est_lu_sur_la_meme_ligne_de_la_page_de_synthese_et_n_a_pas_de_champ_cible_dans_cette_version()
    {
        var d = Descripteur();

        var rfr = Assert.Single(d.Postes);
        Assert.Equal("rfr", rfr.Id);
        Assert.Null(rfr.ChampCible);
        Assert.Equal(new RegleAssociation(TypeRegle.MemeLigne), rfr.Regle);
        Assert.Equal(("synthese", null), (rfr.Page, rfr.Section));
        Assert.Equal(["Revenu fiscal de référence"], rfr.Synonymes.Select(s => s.Libelle).ToArray());
        Assert.Empty(d.Controles);
    }

    [Fact]
    public void La_provenance_de_chaque_libelle_est_l_empreinte_d_un_avis_reel_hors_depot_jamais_une_source_officielle()
    {
        var d = Descripteur();

        var synonymes = d.Postes.SelectMany(p => p.Synonymes).ToList();
        Assert.NotEmpty(synonymes);
        Assert.All(synonymes, s =>
        {
            Assert.Equal(OrigineSynonyme.ReleveSurAvisReel, s.Origine);
            Assert.NotEqual(OrigineSynonyme.Officiel, s.Origine);
            Assert.Equal("2026-12-08", s.Date);
            Assert.Contains("empreinte de l'avis IR revenus 2025, relevé du 2026-12-08", s.Reference, StringComparison.Ordinal);
            Assert.Contains("hors dépôt", s.Reference, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Aucun_repere_d_identite_n_est_partage_avec_les_autres_descripteurs_publies()
    {
        var d = Descripteur();
        var autres = RegistreDescripteurs.Tous().Where(x => x.Id != Id).ToList();
        var mesReperes = d.ReperesIdentite.Concat(d.Pages.SelectMany(p => p.ReperesIdentite)).Select(Normalisation.Libelle).ToHashSet(StringComparer.Ordinal);

        var reperesDesAutres = autres.SelectMany(x => x.ReperesIdentite.Concat(x.Pages.Where(p => !p.Facultative).SelectMany(p => p.ReperesIdentite))).Select(Normalisation.Libelle);

        Assert.All(reperesDesAutres, r => Assert.DoesNotContain(r, mesReperes));
    }

    [Fact]
    public void Le_descripteur_ne_porte_ni_montant_ni_taux_ni_adresse()
    {
        var json = Texte();

        Assert.DoesNotMatch(new Regex(@"\d{5,}", RegexOptions.CultureInvariant), json);
        Assert.DoesNotMatch(new Regex(@"\d,\d", RegexOptions.CultureInvariant), json);
        Assert.DoesNotContain("€", json, StringComparison.Ordinal);
        Assert.All(Regex.Matches(json, @"\d+").Select(m => m.Value), n => Assert.True(n.Length <= 4, n));
    }

    private static string Texte()
    {
        var assembly = typeof(RegistreDescripteurs).Assembly;
        var nom = assembly.GetManifestResourceNames().Single(n => n.EndsWith("." + Id + ".json", StringComparison.Ordinal));
        using var lecteur = new StreamReader(assembly.GetManifestResourceStream(nom)!);
        return lecteur.ReadToEnd();
    }
}
