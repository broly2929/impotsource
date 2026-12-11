using System.Text.RegularExpressions;
using ImpotSource.Presentation.Captures;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Captures;

/// <summary>Plan des captures d'écran (J42, étape 3) : liste figée, noms stables, deux tailles par écran, foyers du catalogue d'exemples fictifs.</summary>
public class PlanCapturesTests
{
    private static readonly string[] NomsFiges =
    [
        "01-ir-parcours-vide",
        "02-ir-parcours",
        "03-ir-experte-foyer",
        "04-ir-experte-revenus",
        "05-ir-experte-location-meublee",
        "06-ir-experte-charges",
        "07-ir-experte-reductions-credits",
        "08-ir-experte-prelevement",
        "09-ir-experte-recapitulatif",
        "10-ir-experte-trace-impot",
        "11-ir-experte-trace-prelevement",
        "12-ir-experte-variantes",
        "13-lmnp-parcours-vide",
        "14-lmnp-parcours",
        "15-lmnp-parcours-micro",
        "16-lmnp-experte-biens",
        "17-lmnp-experte-titulaires",
        "18-lmnp-experte-reprise-annee-precedente",
        "19-lmnp-experte-resultat",
        "20-lmnp-experte-cumul-2033c",
        "21-lmnp-experte-differes",
        "22-lmnp-experte-reprise-annee-suivante",
        "23-lmnp-experte-trace",
        "24-lmnp-experte-aide",
        "25-lmnp-experte-biens-vide",
        "26-tf-parcours-vide",
        "27-tf-parcours",
        "28-tf-experte",
        "29-relecture-avis-tf",
        "30-relecture-avis-ir",
        "31-relecture-liasse-nouveau-logement",
        "32-relecture-bilan",
        "33-revue-declaration",
        "34-exemples",
        "35-aide-lmnp",
        "36-aide-tf",
        "37-a-propos",
        "38-empreinte",
        "39-mot-de-passe",
        "40-protection",
        "41-lmnp-experte-mentions",
        "42-accueil-vide",
        "43-accueil-exemple",
        "44-glossaire-ir",
        "45-renvois-ir",
        "46-renvoi-ir-onglet-variantes",
    ];

    [Fact]
    public void La_liste_des_noms_est_figee()
    {
        Assert.Equal(NomsFiges, PlanCaptures.Ecrans.Select(e => e.Nom).ToArray());
    }

    [Fact]
    public void Les_numeros_et_les_noms_sont_uniques_et_le_numero_prefixe_le_nom()
    {
        Assert.Equal(PlanCaptures.Ecrans.Count, PlanCaptures.Ecrans.Select(e => e.Numero).Distinct().Count());
        Assert.Equal(PlanCaptures.Ecrans.Count, PlanCaptures.Ecrans.Select(e => e.Nom).Distinct(StringComparer.Ordinal).Count());
        foreach (var e in PlanCaptures.Ecrans)
        {
            Assert.StartsWith(e.Numero.ToString("00", System.Globalization.CultureInfo.InvariantCulture) + "-", e.Nom, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Chaque_nom_de_fichier_respecte_le_motif_et_est_unique()
    {
        var motif = new Regex(@"^\d{2}-[a-z0-9-]+-(1000x600|1920x1080)\.png$", RegexOptions.CultureInvariant);
        var fichiers = PlanCaptures.Fichiers().Select(f => f.NomFichier).ToList();
        Assert.All(fichiers, f => Assert.Matches(motif, f));
        Assert.Equal(fichiers.Count, fichiers.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Chaque_ecran_capturable_a_deux_tailles_1000x600_et_1920x1080()
    {
        var capturables = PlanCaptures.Ecrans.Where(e => e.RaisonNonCapturee is null).ToList();
        var fichiers = PlanCaptures.Fichiers();
        Assert.Equal(2 * capturables.Count, fichiers.Count);
        foreach (var e in capturables)
        {
            var tailles = fichiers.Where(f => f.Ecran == e).Select(f => (f.Largeur, f.Hauteur)).ToList();
            Assert.Equal([(1000, 600), (1920, 1080)], tailles);
        }
    }

    [Fact]
    public void La_fenetre_principale_est_dimensionnee_a_la_zone_de_travail_de_l_ecran_simule()
    {
        // 1920 x 1080 : la barre des tâches (40) est retranchée, le nom garde 1080 (recommandation de l'ergonome) ; 1000 x 600 : taille minimale de la fenêtre, inchangée.
        Assert.Equal(600, PlanCaptures.HauteurDeFenetre(1000, 600));
        Assert.Equal(1040, PlanCaptures.HauteurDeFenetre(1920, 1080));
    }

    [Fact]
    public void Le_nom_de_fichier_porte_la_taille_simulee()
    {
        var e = PlanCaptures.Ecrans.Single(x => x.Numero == 2);
        Assert.Equal("02-ir-parcours-1000x600.png", PlanCaptures.NomFichier(e, 1000, 600));
        Assert.Equal("02-ir-parcours-1920x1080.png", PlanCaptures.NomFichier(e, 1920, 1080));
    }

    [Fact]
    public void Chaque_identifiant_d_exemple_existe_dans_le_catalogue()
    {
        var identifiants = CatalogueExemples.Exemples.Select(x => x.Identifiant).ToHashSet(StringComparer.Ordinal);
        foreach (var e in PlanCaptures.Ecrans.Where(x => x.IdentifiantExemple.Length > 0))
        {
            Assert.Contains(e.IdentifiantExemple, identifiants);
        }
    }

    [Fact]
    public void Le_module_de_chaque_ecran_est_connu_et_correspond_a_son_exemple()
    {
        var modules = CatalogueExemples.Exemples.ToDictionary(x => x.Identifiant, x => x.IdentifiantModule, StringComparer.Ordinal);
        foreach (var e in PlanCaptures.Ecrans.Where(x => x.Type == TypeEcranCapture.FenetrePrincipale))
        {
            Assert.Contains(e.Module, new[] { "accueil", "ir", "lmnp", "taxe-fonciere" });
            Assert.Contains(e.Vue, new[] { "accueil", "parcours", "experte" });
            // J47 : l'accueil n'est le module d'aucun exemple (l'exemple 43 sert à montrer l'état des étapes).
            if (e.IdentifiantExemple.Length > 0 && e.Module != "accueil")
            {
                Assert.Equal(e.Module, modules[e.IdentifiantExemple]);
            }
        }
    }

    [Fact]
    public void Les_deux_captures_de_l_accueil_sont_ajoutees_en_fin_de_liste_sans_decaler_les_numeros()
    {
        var accueil = PlanCaptures.Ecrans.Where(e => e.Module == "accueil").ToList();
        Assert.Equal([42, 43], accueil.Select(e => e.Numero).ToArray());
        Assert.Equal(["accueil", "accueil"], accueil.Select(e => e.Vue).ToArray());
        Assert.Equal(["", "couple-salarie-deux-enfants"], accueil.Select(e => e.IdentifiantExemple).ToArray());
        Assert.All(accueil, e => Assert.Equal(TypeEcranCapture.FenetrePrincipale, e.Type));
        Assert.All(accueil, e => Assert.Null(e.RaisonNonCapturee));
        Assert.Equal(43, accueil[^1].Numero);
    }

    [Fact]
    public void La_capture_du_glossaire_de_l_IR_est_ajoutee_en_fin_de_liste_sans_decaler_les_numeros()
    {
        var dernier = PlanCaptures.Ecrans.Single(e => e.Numero == 44);
        Assert.Equal(44, dernier.Numero);
        Assert.Equal("44-glossaire-ir", dernier.Nom);
        Assert.Equal("glossaire-ir", dernier.Vue);
        Assert.Equal(TypeEcranCapture.FenetreSecondaire, dernier.Type);
        Assert.Null(dernier.RaisonNonCapturee);
    }

    [Fact]
    public void Les_deux_captures_des_renvois_sont_ajoutees_en_fin_de_liste_sans_decaler_les_numeros()
    {
        Assert.Equal([45, 46], PlanCaptures.Ecrans.TakeLast(2).Select(e => e.Numero).ToArray());
        var renvois = PlanCaptures.Ecrans[^2];
        Assert.Equal("45-renvois-ir", renvois.Nom);
        Assert.Equal(("ir", "parcours"), (renvois.Module, renvois.Vue));
        Assert.True(renvois.DefilerVersRenvois);
        Assert.False(renvois.ViaRenvoi);
        var onglet = PlanCaptures.Ecrans[^1];
        Assert.Equal("46-renvoi-ir-onglet-variantes", onglet.Nom);
        Assert.Equal(("ir", "experte", "Variantes"), (onglet.Module, onglet.Vue, onglet.Onglet));
        Assert.True(onglet.ViaRenvoi);
        Assert.False(onglet.DefilerVersRenvois);
        Assert.All(new[] { renvois, onglet }, e => Assert.Null(e.RaisonNonCapturee));
        Assert.All(new[] { renvois, onglet }, e => Assert.Equal(string.Empty, e.IdentifiantExemple));
        Assert.DoesNotContain(PlanCaptures.Ecrans.Take(44), e => e.DefilerVersRenvois || e.ViaRenvoi);
    }

    [Fact]
    public void Chaque_ecran_a_une_source_et_seules_les_relectures_sans_PDF_fictif_sont_non_capturees()
    {
        Assert.All(PlanCaptures.Ecrans, e => Assert.False(string.IsNullOrWhiteSpace(e.Source)));
        var non = PlanCaptures.Ecrans.Where(e => e.RaisonNonCapturee is not null).Select(e => e.Numero).ToArray();
        Assert.Equal([29, 30, 31, 32], non);
    }

    [Fact]
    public void Les_PDF_cites_existent_dans_le_dossier_des_PDF_fictifs()
    {
        var dossier = Path.Combine(DossierTemporaire.RacineDuDepot(), "tests", "ImpotSource.Presentation.Tests", "Import", "PdfFictifs");
        var cites = PlanCaptures.Ecrans.Where(e => e.FichierPdf.Length > 0).ToList();
        Assert.Equal(["declaration-2025-principale.pdf", "empreinte-foyer-fictif.pdf"], cites.Select(e => e.FichierPdf).ToArray());
        Assert.All(cites, e => Assert.True(File.Exists(Path.Combine(dossier, e.FichierPdf)), e.FichierPdf));
    }
}
