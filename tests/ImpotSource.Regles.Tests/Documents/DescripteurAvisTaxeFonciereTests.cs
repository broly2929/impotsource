using System.Text.RegularExpressions;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>
/// Descripteur « avis-taxe-fonciere-2026 » (J38, étape 1, D57) : contenu déclaré, provenance honnête des libellés (relevé du propriétaire d'un avis réel, hors dépôt : aucune notice officielle lisible), correspondance
/// avec les champs de la taxe foncière (identifiants provisoires, branchés à l'étape 2), absence de toute donnée. Les intitulés ne sont pas des paramètres fiscaux.
/// </summary>
public class DescripteurAvisTaxeFonciereTests
{
    private const string Id = "avis-taxe-fonciere-2026";

    /// <summary>Version 1, figée (J38) : le registre n'expose plus que la version 2 à la lecture (J53), la version 1 reste embarquée et publiée.</summary>
    private static DescripteurDocument Descripteur() => RegistreDescripteurs.ToutesLesVersions().Single(d => d.Id == Id && d.Version == 1);

    private static string[] Colonnes => ["commune", "syndicat", "intercommunalite", "tse", "teom", "gemapi"];

    [Fact]
    public void Le_descripteur_est_embarque_en_version_1_pour_le_module_taxe_fonciere()
    {
        var d = Descripteur();

        Assert.Equal(1, d.Version);
        Assert.Equal(ModuleCible.TaxeFonciere, d.Module);
        Assert.Equal("Avis de taxe foncière 2026 (propriétés bâties)", d.Titre);
        Assert.Equal(2025, d.Millesime.AnneeRevenus);
        Assert.Equal(2026, d.Millesime.AnneeLue);
        Assert.Equal("Taxes foncières", d.Millesime.Libelle);
        Assert.Equal("tableau", d.Millesime.Page);
        Assert.Empty(d.Millesime.Complements ?? []);
    }

    [Fact]
    public void L_identite_est_la_page_du_tableau_et_la_page_du_recapitulatif_est_facultative()
    {
        var d = Descripteur();

        Assert.Empty(d.ReperesIdentite);
        var tableau = Assert.Single(d.Pages, p => p.Id == "tableau");
        Assert.False(tableau.Facultative);
        Assert.Equal(["Taxes foncières", "Propriétés bâties", "Total des cotisations", "Montant de votre impôt"], tableau.ReperesIdentite);
        var recapitulatif = Assert.Single(d.Pages, p => p.Id == "recapitulatif");
        Assert.True(recapitulatif.Facultative);
        Assert.Equal(["Montant à payer"], recapitulatif.ReperesIdentite);
        Assert.Equal(2, d.Pages.Count);
    }

    [Fact]
    public void Le_tableau_a_sept_colonnes_un_bloc_par_bien_et_une_section_qui_s_arrete_aux_proprietes_non_baties()
    {
        var d = Descripteur();

        var section = Assert.Single(d.Sections);
        Assert.Equal(new SectionDePage("bati", "tableau", "Propriétés bâties", "Propriétés non bâties", true), section);
        var t = Assert.Single(d.Tableaux);
        Assert.Equal(("bati", "tableau", "bati", "Taux 2025"), (t.Id, t.Page, t.Section, t.PremiereLigne));
        Assert.Equal([.. Colonnes, "total"], t.Colonnes.Select(c => c.Id).ToArray());
        Assert.Equal("Adresse", t.MarqueurDeBloc);
        Assert.Equal(["Base", "Cotisation"], t.LignesDeBloc);
        Assert.Contains("Taxe d'enlèvement des ordures ménagères", t.Colonnes.Single(c => c.Id == "teom").EnTetes);
        Assert.Contains("Taxe ordures ménagères", t.Colonnes.Single(c => c.Id == "teom").EnTetes);
    }

    [Fact]
    public void Chaque_collectivite_porte_son_taux_sa_base_et_sa_cotisation_vers_le_champ_de_la_taxe_fonciere()
    {
        var d = Descripteur();
        var champs = new Dictionary<string, string>
        {
            ["commune"] = "commune", ["syndicat"] = "syndicat", ["intercommunalite"] = "epciFiscalitePropre", ["tse"] = "tse", ["gemapi"] = "gemapi", ["teom"] = "teom",
        };

        foreach (var colonne in Colonnes)
        {
            var taux = Assert.Single(d.Postes, p => p.Id == colonne + "-taux");
            var @base = Assert.Single(d.Postes, p => p.Id == colonne + "-base");
            var cotisation = Assert.Single(d.Postes, p => p.Id == colonne + "-cotisation");
            Assert.Equal($"tf.{champs[colonne]}.tauxPourcent", taux.ChampCible);
            Assert.Equal(colonne == "teom" ? "tf.teom.baseAvis" : $"tf.{champs[colonne]}.base", @base.ChampCible);
            Assert.Equal(colonne == "teom" ? "tf.teom.cotisationAvis" : $"tf.{champs[colonne]}.cotisationAvis", cotisation.ChampCible);
            Assert.Equal(["Taux 2026"], taux.Synonymes.Select(s => s.Libelle).ToArray());
            Assert.Equal(["Base"], @base.Synonymes.Select(s => s.Libelle).ToArray());
            Assert.Equal(["Cotisation"], cotisation.Synonymes.Select(s => s.Libelle).ToArray());
            foreach (var p in new[] { taux, @base, cotisation })
            {
                Assert.Equal(TypeRegle.CelluleDeTableau, p.Regle.Type);
                Assert.Equal("bati", p.Regle.Tableau);
                Assert.Equal(colonne, p.Regle.Parametre);
                Assert.Equal(("tableau", "bati"), (p.Page, p.Section));
            }
        }
    }

    [Fact]
    public void Le_total_des_cotisations_les_frais_et_les_degrevements_sont_des_postes_de_controle_seul_et_le_total_de_l_impot_et_le_montant_a_payer_des_cibles()
    {
        var d = Descripteur();

        Assert.Equal(25, d.Postes.Count);
        Assert.Equal(
            ["degrevement-ecf", "degrevement-ja-collectivite", "degrevement-ja-etat", "frais-de-gestion", "total-cotisations"],
            d.Postes.Where(p => p.ChampCible is null).Select(p => p.Id).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(20, d.Postes.Count(p => p.ChampCible is not null));
        Assert.Equal(["tf.montantAPayerAvis", "tf.totalAvis"], d.Postes.Where(p => p.ChampCible is not null && !p.Id.Contains("-taux", StringComparison.Ordinal) && !p.Id.Contains("-base", StringComparison.Ordinal) && !p.Id.Contains("-cotisation", StringComparison.Ordinal)).Select(p => p.ChampCible!).Order(StringComparer.Ordinal).ToArray());

        var total = d.Postes.Single(p => p.Id == "total-cotisations");
        Assert.Equal(new RegleAssociation(TypeRegle.CelluleDeTableau, "total", null, false, null, "bati", false), total.Regle);
        Assert.Equal(["Cotisation"], total.Synonymes.Select(s => s.Libelle).ToArray());
        var montant = d.Postes.Single(p => p.ChampCible == "tf.totalAvis");
        Assert.Equal(TypeRegle.MemeLigne, montant.Regle.Type);
        Assert.Equal(["Montant de votre impôt"], montant.Synonymes.Select(s => s.Libelle).ToArray());
        Assert.Equal("tableau", montant.Page);
        var aPayer = d.Postes.Single(p => p.ChampCible == "tf.montantAPayerAvis");
        Assert.Equal(TypeRegle.SousLeLibelle, aPayer.Regle.Type);
        Assert.Equal("recapitulatif", aPayer.Page);
        Assert.Equal(["Montant à payer"], aPayer.Synonymes.Select(s => s.Libelle).ToArray());
    }

    [Fact]
    public void Les_lignes_de_frais_et_de_degrevement_admettent_l_absence_de_montant()
    {
        var d = Descripteur();

        string[] ids = ["frais-de-gestion", "degrevement-ecf", "degrevement-ja-etat", "degrevement-ja-collectivite"];
        Assert.Equal(
            ["Frais de gestion de la fiscalité directe locale", "Dégrèvement ECF", "Dégrèvement JA État", "Dégrèvement JA Collectivité"],
            ids.Select(id => d.Postes.Single(p => p.Id == id).Synonymes.Single().Libelle).ToArray());
        foreach (var id in ids)
        {
            var p = d.Postes.Single(x => x.Id == id);
            Assert.Equal(new RegleAssociation(TypeRegle.MemeLigne, null, null, false, null, null, true), p.Regle);
            Assert.Equal("tableau", p.Page);
            Assert.Null(p.Section);
        }
    }

    [Fact]
    public void Le_controle_de_la_somme_des_cotisations_est_strict_et_compte_une_colonne_vide_pour_zero()
    {
        var d = Descripteur();

        var c = Assert.Single(d.Controles);
        Assert.Equal("somme-des-cotisations", c.Id);
        Assert.Equal("total-cotisations", c.Total);
        Assert.Equal(Colonnes.Select(k => k + "-cotisation").ToArray(), c.Termes);
        Assert.Empty(c.TermesSoustraits);
        Assert.True(c.VidesVautZero);
        Assert.False(c.ToleranceArrondi);
        Assert.False(c.Informatif);
    }

    [Fact]
    public void La_provenance_de_chaque_libelle_est_le_releve_hors_depot_date_du_2026_12_08_jamais_une_source_officielle()
    {
        var d = Descripteur();

        var synonymes = d.Postes.SelectMany(p => p.Synonymes).ToList();
        Assert.NotEmpty(synonymes);
        Assert.All(synonymes, s =>
        {
            Assert.Equal(OrigineSynonyme.ReleveSurAvisReel, s.Origine);
            Assert.Equal("2026-12-08", s.Date);
            Assert.Contains("hors dépôt", s.Reference, StringComparison.Ordinal);
            Assert.Contains("aucune notice officielle", s.Reference, StringComparison.Ordinal);
            Assert.Contains("D57", s.Reference, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Le_descripteur_ne_porte_ni_montant_ni_taux_ni_adresse()
    {
        var json = RegistreDescripteursTexte();

        // Seuls des nombres d'au plus quatre chiffres (années, version, numéro de décision) et les dates AAAA-MM-JJ figurent dans le JSON ; aucun signe « € », aucune virgule décimale entre chiffres.
        Assert.DoesNotMatch(new Regex(@"\d{5,}", RegexOptions.CultureInvariant), json);
        Assert.DoesNotMatch(new Regex(@"\d,\d", RegexOptions.CultureInvariant), json);
        Assert.DoesNotContain("€", json, StringComparison.Ordinal);
        Assert.All(Regex.Matches(json, @"\d+").Select(m => m.Value), n => Assert.True(n.Length <= 4, n));
    }

    private static string RegistreDescripteursTexte()
    {
        var assembly = typeof(RegistreDescripteurs).Assembly;
        var nom = assembly.GetManifestResourceNames().Single(n => n.EndsWith(Id + ".json", StringComparison.Ordinal));
        using var lecteur = new StreamReader(assembly.GetManifestResourceStream(nom)!);
        return lecteur.ReadToEnd();
    }
}
