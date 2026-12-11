using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>
/// Descripteur « bilan-cabinet-2026 » (J40, étape 1, D59) : pages du bilan et du compte de résultat d'un cabinet comptable, mise en page constatée sur l'empreinte d'un seul document (formes seulement), libellés d'origine
/// « constaté sur empreinte » ou officiels (cerfa 2050 à 2053), réserve générale, trois champs cibles provisoires, colonnes lues par position, aucun montant ni aucune donnée.
/// </summary>
public class DescripteurBilanCabinetTests
{
    private const string Id = "bilan-cabinet-2026";

    private static DescripteurDocument Descripteur() => RegistreDescripteurs.Tous().Single(d => d.Id == Id);

    [Fact]
    public void Le_descripteur_est_embarque_en_version_1_pour_le_module_location_meublee_avec_son_titre()
    {
        var d = Descripteur();

        Assert.Equal(1, d.Version);
        Assert.Equal(ModuleCible.LocationMeublee, d.Module);
        Assert.Equal("Bilan et compte de résultat du cabinet comptable, exercice clos en 2025", d.Titre);
        Assert.Equal(13, d.Postes.Count);
        Assert.Single(d.Controles);
    }

    [Fact]
    public void Les_pages_logiques_et_leurs_reperes_sont_ceux_de_la_mise_en_page_constatee()
    {
        var d = Descripteur();

        Assert.Empty(d.ReperesIdentite);
        Assert.Equal(["garde", "bilan-actif", "compte-resultat", "compte-resultat-suite"], d.Pages.Select(p => p.Id).ToArray());
        var garde = d.Pages[0];
        Assert.True(garde.Facultative);
        Assert.Equal(["Exercice du"], garde.ReperesIdentite);
        var actif = d.Pages[1];
        Assert.False(actif.Facultative);
        Assert.Equal(["Bilan actif"], actif.ReperesLigneEntiere);
        Assert.Equal(["Terrains", "Constructions", "Brut"], actif.ReperesIdentite);
        var compte = d.Pages[2];
        Assert.False(compte.Facultative);
        Assert.Equal(["Compte de résultat"], compte.ReperesLigneEntiere);
        Assert.Equal(["Production vendue de services"], compte.ReperesIdentite);
        var suite = d.Pages[3];
        Assert.True(suite.Facultative);
        Assert.Equal("compte-resultat", suite.SuitDe);
        Assert.Equal(["Charges exceptionnelles", "Impôts sur les bénéfices"], suite.ReperesIdentite);
        Assert.Empty(suite.ReperesLigneEntiere);
        Assert.All(d.Pages.Where(p => p.Id is "garde" or "bilan-actif" or "compte-resultat"), p => Assert.Null(p.SuitDe));
    }

    [Fact]
    public void Le_millesime_est_la_date_de_cloture_lue_sous_le_premier_Net_du_bilan_actif_et_seule_l_annee_2025_est_acceptee()
    {
        var m = Descripteur().Millesime;

        Assert.Equal(2025, m.AnneeRevenus);
        Assert.Equal(2025, m.AnneeLue);
        Assert.Equal("Net", m.Libelle);
        Assert.Equal("bilan-actif", m.Page);
        Assert.Equal(FormeAnnee.DateJjMmAaaa, m.Forme);
        Assert.Equal(EmplacementAnnee.SousLeLibelle, m.Emplacement);
        Assert.Equal(16m, m.HauteurMax);
        Assert.Empty(m.Complements ?? []);
    }

    [Fact]
    public void Le_tableau_du_bilan_actif_a_quatre_colonnes_dont_l_exercice_precedent_n_est_jamais_lu()
    {
        var d = Descripteur();

        var t = Assert.Single(d.Tableaux);
        Assert.Equal(("bilan-actif", "bilan-actif", "actif", "Terrains"), (t.Id, t.Page, t.Section, t.PremiereLigne));
        Assert.Equal(["brut", "amortissements", "net-n", "net-n-1"], t.Colonnes.Select(c => c.Id).ToArray());
        Assert.Equal(["Brut"], t.Colonnes[0].EnTetes);
        Assert.Equal(["&"], t.Colonnes[1].EnTetes);
        Assert.Equal(["31/12/2025"], t.Colonnes[2].EnTetes);
        Assert.Equal(["31/12/2024"], t.Colonnes[3].EnTetes);
        Assert.Equal(new SectionDePage("actif", "bilan-actif", "Bilan actif"), Assert.Single(d.Sections));
        Assert.DoesNotContain(d.Postes, p => p.Regle.Parametre is "net-n-1" or "2024");
        Assert.All(d.Postes.Where(p => p.Regle.Type == TypeRegle.CelluleDeTableau), p => Assert.Equal("bilan-actif", p.Regle.Tableau));
    }

    [Fact]
    public void Les_colonnes_du_compte_de_resultat_sont_celles_de_l_annee_2025_jamais_2024()
    {
        var d = Descripteur();

        var colonnes = d.Postes.Where(p => p.Regle.Type == TypeRegle.Colonne).ToList();
        Assert.Equal(8, colonnes.Count);
        Assert.All(colonnes, p => Assert.Equal("2025", p.Regle.Parametre));
        Assert.Equal(["compte-resultat", "compte-resultat-suite"], colonnes.Select(p => p.Page!).Distinct().Order().ToArray());
        Assert.Equal("compte-resultat-suite", Assert.Single(colonnes, p => p.Id == "resultat-exercice").Page);
    }

    [Fact]
    public void Trois_postes_ont_un_champ_cible_provisoire_les_dix_autres_sont_de_controle_seul()
    {
        var d = Descripteur();

        var cibles = d.Postes.Where(p => p.ChampCible is not null).ToDictionary(p => p.Id, p => p.ChampCible!);
        Assert.Equal(
            new Dictionary<string, string>
            {
                ["terrains-brut"] = "lmnp.cabinet.terrainBrut",
                ["constructions-brut"] = "lmnp.cabinet.constructionsBrut",
                ["dotations-amortissements"] = "lmnp.cabinet.dotationAmortissements",
            },
            cibles);
        Assert.Equal(10, d.Postes.Count(p => p.ChampCible is null));
    }

    [Fact]
    public void La_reserve_dit_que_la_mise_en_page_est_celle_d_un_seul_cabinet_et_nomme_les_deux_reperes_partiels()
    {
        var d = Descripteur();

        Assert.NotNull(d.Reserve);
        Assert.Contains("d'un seul cabinet, non sourcée", d.Reserve, StringComparison.Ordinal);
        Assert.Contains("partie lisible", d.Reserve, StringComparison.Ordinal);
        Assert.Contains("« & »", d.Reserve, StringComparison.Ordinal);
    }

    [Fact]
    public void Chaque_synonyme_a_sa_date_son_origine_et_les_officiels_leur_reference_aux_formulaires_2050_a_2053()
    {
        var d = Descripteur();

        var synonymes = d.Postes.SelectMany(p => p.Synonymes).ToList();
        Assert.All(synonymes, s => Assert.Equal("2026-12-09", s.Date));
        Assert.All(synonymes, s => Assert.True(s.Origine is OrigineSynonyme.ConstateSurEmpreinte or OrigineSynonyme.Officiel));
        var officiels = synonymes.Where(s => s.Origine == OrigineSynonyme.Officiel).ToList();
        Assert.Equal(["Impôts, taxes et versements assimilés", "Sur immobilisations : dotations aux amortissements"], officiels.Select(s => s.Libelle).Order().ToArray());
        Assert.All(officiels, s => Assert.Contains("cerfa 15949*08", s.Reference, StringComparison.Ordinal));
        Assert.All(synonymes.Where(s => s.Origine == OrigineSynonyme.ConstateSurEmpreinte), s => Assert.Null(s.Reference));
    }

    [Fact]
    public void Les_libelles_a_mot_masque_sont_reperes_par_leur_partie_lisible_et_les_impots_ont_les_deux_formes()
    {
        var d = Descripteur();

        string[] Libelles(string poste) => [.. d.Postes.Single(p => p.Id == poste).Synonymes.Select(s => s.Libelle)];
        Assert.Equal(["Total des produits"], Libelles("total-produits-exploitation"));
        Assert.Equal(["Total des charges"], Libelles("total-charges-exploitation"));
        Assert.Equal(["Résultat de"], Libelles("resultat-exercice"));
        Assert.Equal(["Impôts, taxes, et versements assimilés", "Impôts, taxes et versements assimilés"], Libelles("impots-taxes"));
        Assert.Equal(["Sur immobilisations : dotations aux amortissements"], Libelles("dotations-amortissements"));
    }

    [Fact]
    public void Le_controle_informatif_du_bilan_est_brut_moins_amortissements_egale_net_sans_tolerance()
    {
        var c = Assert.Single(Descripteur().Controles);

        Assert.Equal("constructions-net", c.Total);
        Assert.Equal(["constructions-brut"], c.Termes);
        Assert.Equal(["constructions-amortissements"], c.TermesSoustraits);
        Assert.True(c.Informatif);
        Assert.False(c.ToleranceArrondi);
    }

    [Fact]
    public void Aucun_montant_n_est_dans_le_descripteur()
    {
        var texte = new System.IO.StreamReader(typeof(RegistreDescripteurs).Assembly.GetManifestResourceStream("ImpotSource.Regles.Documents.bilan-cabinet-2026.json")!).ReadToEnd();

        Assert.DoesNotMatch(@"\d{4,}[ ,.]\d", texte.Replace("2026-12-09", string.Empty, StringComparison.Ordinal).Replace("2050-SD à 2053-SD", string.Empty, StringComparison.Ordinal));
    }
}
