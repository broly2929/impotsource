using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Parcours;
using static ImpotSource.Presentation.Tests.Parcours.TextesRapportLmnp;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Glossaire du parcours « Location meublée » (J32, passe A) : 35 entrées du rapport (erratum appliqué) mot pour mot, trois entrées communes sans doublon avec les glossaires de l'IR et de la taxe foncière, source sur chaque entrée.</summary>
public class ParcoursLmnpGlossaireTests
{
    private static Glossaire Lmnp() => OutilsParcoursLmnp.Nouveau().Parcours.Glossaire;

    // Ordre d'affichage attendu (47 entrées) ; les entrées communes sont marquées par GlossaireCommun et partagées avec les autres parcours.
    private static readonly string[] OrdreAttendu =
    [
        "Location meublée", "Recettes", "Micro-BIC (régime des micro-entreprises)", "Abattement forfaitaire (micro-BIC)", "Régime réel (bénéfice réel)", "Meublé de tourisme classé", "Meublé de tourisme non classé",
        "Chambre d'hôtes", "Autres locations meublées", "Revenus soumis aux cotisations sociales", "Bénéfice", "Déficit (location meublée non professionnelle)", "Déficits des années antérieures non encore déduits",
        "Amortissement", "Dotation aux amortissements", "Durée d'amortissement", "Composant", "Immobilisation", "Valeur d'origine (valeur brute)", "Valeur nette comptable", "Terrain", "Mise en service", "Amortissement différé",
        "Limite de déduction de l'amortissement", "Charges afférentes au logement", "Charges non afférentes", "Charges financières", "Dépenses d'entretien et de réparation", "Frais d'acquisition", "Bilan", "Compte de résultat",
        "Cumul des amortissements", "Cession", "Plus-value", "Résultat fiscal", "Titulaire", "Occupation privée", "Comptabilité super simplifiée", "Loueur en meublé non professionnel (LMNP)", "Loueur en meublé professionnel",
        "Pacte civil de solidarité (Pacs)", "Habitation principale", "Bulletin officiel des finances publiques-Impôts (BOFiP)", "Crédit d'impôt", "Assiette (des prélèvements sociaux)", "Impôt sur le revenu net", "Prélèvements sociaux",
    ];

    // Entrées communes à la location meublée et à d'autres parcours : même objet partout.
    private static readonly string[] Communes =
    [
        "Location meublée", "Micro-BIC (régime des micro-entreprises)", "Régime réel (bénéfice réel)", "Revenus soumis aux cotisations sociales", "Déficit (location meublée non professionnelle)", "Plus-value",
        "Loueur en meublé non professionnel (LMNP)", "Pacte civil de solidarité (Pacs)", "Habitation principale", "Bulletin officiel des finances publiques-Impôts (BOFiP)", "Crédit d'impôt", "Impôt sur le revenu net", "Prélèvements sociaux",
    ];

    [Fact]
    public void Le_glossaire_compte_quarante_sept_entrees_dans_l_ordre_attendu()
    {
        var g = Lmnp();
        Assert.Equal(47, g.Entrees.Count);
        Assert.Equal("2026-12-03", g.DateVerification);
        Assert.Equal(OrdreAttendu, g.Entrees.Select(e => e.Terme).ToArray());
        Assert.Same(GlossaireCommun.LocationMeublee, g.Entrees[0]);
        Assert.Same(GlossaireCommun.ImpotSurLeRevenuNet, g.Entrees[^2]);
        Assert.Same(GlossaireCommun.PrelevementsSociaux, g.Entrees[^1]);
    }

    [Fact]
    public void Les_entrees_du_rapport_les_quatre_nouvelles_et_le_composant_corrige_reprennent_mot_pour_mot_la_demande()
    {
        var g = Lmnp();
        Assert.Equal(35, GlossaireRapport.Length);
        var attendues = GlossaireRapport.Select(e => new EntreeAttendue(e.Terme, e.MotSimple, e.Explication, e.Source)).Concat(TextesGlossaireJ33.LmnpNouvelles).ToList();
        Assert.Equal(39, attendues.Count);
        foreach (var attendue in attendues)
        {
            var entree = Assert.Single(g.Entrees, e => e.Terme == attendue.Terme);
            Assert.Equal(attendue.MotSimple, entree.MotSimple);
            Assert.Equal(attendue.Explication, entree.Explication);
            Assert.Equal(attendue.Source, entree.Source);
        }

        var composant = Assert.Single(g.Entrees, e => e.Terme == "Composant");
        Assert.Equal(TextesGlossaireJ33.Composant.Explication, composant.Explication);
        Assert.Equal(TextesGlossaireJ33.Composant.Source, composant.Source);
        foreach (var attendue in new[] { TextesGlossaireJ33.PlusValue, TextesGlossaireJ33.Bofip, TextesGlossaireJ33.CreditDImpot })
        {
            var entree = Assert.Single(g.Entrees, e => e.Terme == attendue.Terme);
            Assert.Equal(attendue.MotSimple, entree.MotSimple);
            Assert.Equal(attendue.Explication, entree.Explication);
            Assert.Equal(attendue.Source, entree.Source);
        }
    }

    [Fact]
    public void Les_entrees_communes_sont_les_memes_objets_dans_les_parcours_qui_les_portent_et_aucun_autre_terme_n_est_defini_deux_fois()
    {
        var (_, vm, _) = OutilsParcoursLmnp.Nouveau();
        var ir = new ParcoursIr(vm.Formulaire, OutilsParcours.Annee, OutilsParcours.TauxPourcent).Glossaire;
        var tf = OutilsParcoursTf.Nouveau().Parcours.Glossaire;
        var lmnp = Lmnp();

        foreach (var terme in Communes)
        {
            var dansLmnp = Assert.Single(lmnp.Entrees, e => e.Terme == terme);
            foreach (var autre in new[] { ir, tf })
            {
                var trouvee = autre.Entrees.Where(e => e.Terme == terme).ToList();
                if (trouvee.Count > 0)
                {
                    Assert.Same(dansLmnp, Assert.Single(trouvee));
                }
            }
        }

        // Parcours qui portent chaque entrée commune (IR, taxe foncière) : Pacs et habitation principale dans les trois ; plus-value et crédit d'impôt avec l'IR seul ; BOFiP avec la taxe foncière seule.
        Assert.Contains(tf.Entrees, e => e.Terme == "Pacte civil de solidarité (Pacs)");
        Assert.Contains(tf.Entrees, e => e.Terme == "Habitation principale");
        Assert.Contains(tf.Entrees, e => e.Terme == TextesGlossaireJ33.Bofip.Terme);
        Assert.DoesNotContain(ir.Entrees, e => e.Terme == TextesGlossaireJ33.Bofip.Terme);
        Assert.DoesNotContain(tf.Entrees, e => e.Terme == "Plus-value");
        Assert.DoesNotContain(tf.Entrees, e => e.Terme == "Crédit d'impôt");

        // Les termes présents dans l'IR et la location meublée sont exactement les entrées communes (aucun terme défini deux fois, même en casse différente).
        var enCommun = ir.Entrees.Select(e => e.Terme).Intersect(lmnp.Entrees.Select(e => e.Terme), StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(Communes.Where(t => t != "Bulletin officiel des finances publiques-Impôts (BOFiP)").Order(StringComparer.Ordinal).ToArray(), enCommun);
        Assert.Equal(68, ir.Entrees.Count);
    }

    [Fact]
    public void L_entree_des_prelevements_sociaux_est_amendee_une_seule_fois_pour_les_deux_parcours()
    {
        var e = GlossaireCommun.PrelevementsSociaux;
        Assert.Equal("Contributions dues en plus de l'impôt sur le revenu sur les revenus du patrimoine : revenus fonciers, rentes viagères achetées, revenus de capitaux et revenus de location meublée non professionnelle, sauf ceux soumis aux cotisations sociales. Elles regroupent la contribution sociale généralisée, la contribution au remboursement de la dette sociale et le prélèvement de solidarité.", e.Explication);
        Assert.Equal("Code de la sécurité sociale, art. L136-6, I, a, b, c et f ; ordonnance n° 96-50, art. 15 ; CGI art. 235 ter ; brochure pratique IR 2026, p. 174", e.Source);
    }
}
