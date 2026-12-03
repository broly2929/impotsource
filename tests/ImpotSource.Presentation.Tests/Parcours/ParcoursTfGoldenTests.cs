using System.Text.Json;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;
using ImpotSource.Presentation.Tests.Modules;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Golden de la taxe foncière (tf-*, tfp-* ; foyers fictifs) rejoués par le parcours (D50, J31) : les réponses appliquées par l'API du parcours donnent exactement la saisie, le résultat et la trace de la vue experte, sans
/// tolérance ; aller-retour saisie, réponses, saisie sans perte ; fichier du foyer inchangé (octets identiques à ceux de la vue experte). Les golden dont la saisie porte une case que le parcours ne demande pas
/// (maintien, part incitative, cinq premières années) ou l'avis n'a pas de commune (tf-C11) ne sont pas rejoués ; la base de la taxe des ordures lue sur l'avis (A1, A2) est posée par la vue experte, puis lue en lecture seule. Aucun golden n'est modifié.
/// </summary>
public class ParcoursTfGoldenTests
{
    /// <summary>Liste figée des golden rejoués (36) : les 13 tf-* sauf C9 (part incitative, cinq premières années) et C11 (sans commune : le module l'exige) et les 31 tfp-* sauf les six du maintien ; A1 et A2 avec la base de la taxe des ordures posée par la vue experte.</summary>
    private static readonly string[] ListeFigee =
    [
        "tf-A1", "tf-A2", "tf-C1", "tf-C10", "tf-C2", "tf-C3", "tf-C4", "tf-C5", "tf-C6", "tf-C7", "tf-C8",
        "tfp-A75", "tfp-B1-12792", "tfp-B1-12793", "tfp-B1-12794", "tfp-B2-23040", "tfp-B2-23041", "tfp-B2-23042", "tfp-B3", "tfp-B65", "tfp-E1", "tfp-E2", "tfp-E3", "tfp-E3a", "tfp-E3b",
        "tfp-R1", "tfp-S1391-12792", "tfp-S1391-12793", "tfp-S1391-12794", "tfp-V138", "tfp-V140", "tfp-V141a", "tfp-V141b", "tfp-V142", "tfp-V144a", "tfp-V144b",
    ];

    /// <summary>Golden non rejoués, avec le champ qui empêche de les exprimer par le parcours.</summary>
    private static readonly (string Cas, string Champ)[] Exclus =
    [
        ("tf-C9", "teom.part-incitative et teom.cinq-annees (part incitative, cinq premières années : vue experte)"),
        ("tf-C11", "commune.base et commune.taux (la commune est obligatoire dans le module ; cet avis fictif du moteur n'a qu'une taxe spéciale d'équipement : saisie impossible, même dans la vue experte)"),
        ("tfp-M1", "situation.maintien-origine et situation.maintien-annee (maintien : vue experte)"),
        ("tfp-M2", "situation.maintien-origine et situation.maintien-annee (maintien : vue experte)"),
        ("tfp-M3", "situation.maintien-origine et situation.maintien-annee (maintien : vue experte)"),
        ("tfp-M3B", "situation.maintien-origine et situation.maintien-annee (maintien : vue experte)"),
        ("tfp-M4", "situation.maintien-origine et situation.maintien-annee (maintien : vue experte)"),
        ("tfp-V143", "situation.maintien-origine et situation.maintien-annee (maintien : vue experte)"),
    ];

    /// <summary>Golden entièrement exprimables par les questions seules (sans case posée par la vue experte).</summary>
    private static readonly string[] SansVueExperte = ListeFigee.Where(c => c is not ("tf-A1" or "tf-A2")).ToArray();

    public static TheoryData<string> Golden => new(ListeFigee);

    private static JsonDocument Lire(string cas) => OutilsTaxeFonciere.Golden(cas);

    private static IEnumerable<string> ListeCalculee() =>
        Directory.GetFiles(OutilsTaxeFonciere.Dossier, "*.json").Select(Path.GetFileName).Select(f => f!)
            .Where(f => f.StartsWith("tf-", StringComparison.Ordinal) || f.StartsWith("tfp-", StringComparison.Ordinal))
            .Where(f =>
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(OutilsTaxeFonciere.Dossier, f)));
                var saisie = OutilsParcoursTf.SaisieDuGolden(doc.RootElement.GetProperty("Entrees"));
                return saisie.ContainsKey("commune.base") && !saisie.Keys.Any(k => OutilsParcoursTf.CodesNonDemandes.Contains(k) && k != "teom.base");
            })
            .Select(f => f);

    [Fact]
    public void La_liste_des_golden_rejoues_est_figee_et_les_exclus_sont_motives()
    {
        Assert.Equal(36, ListeFigee.Length);
        Assert.Equal(44, ListeFigee.Length + Exclus.Length);
        Assert.Equal(44, Directory.GetFiles(OutilsTaxeFonciere.Dossier, "tf-*.json").Length + Directory.GetFiles(OutilsTaxeFonciere.Dossier, "tfp-*.json").Length);
        var calculee = ListeCalculee().Count();
        Assert.Equal(ListeFigee.Length, calculee);
        // Chaque exclu porte bien une case que le parcours ne demande pas, hors la base de la taxe des ordures lue.
        foreach (var (cas, champ) in Exclus)
        {
            using var doc = Lire(cas);
            var saisie = OutilsParcoursTf.SaisieDuGolden(doc.RootElement.GetProperty("Entrees"));
            var empechants = saisie.Keys.Where(k => OutilsParcoursTf.CodesNonDemandes.Contains(k) && k != "teom.base").ToList();
            if (cas == "tf-C11")
            {
                Assert.False(saisie.ContainsKey("commune.base"));
                Assert.Empty(empechants);
                continue;
            }

            Assert.NotEmpty(empechants);
            Assert.All(empechants, k => Assert.Contains(k, champ, StringComparison.Ordinal));
        }

        Assert.Equal(34, SansVueExperte.Length);
    }

    [Theory]
    [MemberData(nameof(Golden))]
    public void Les_reponses_du_parcours_donnent_la_meme_saisie_et_le_meme_resultat_que_la_vue_experte_sans_tolerance(string cas)
    {
        using var doc = Lire(cas);
        Assert.True(doc.RootElement.GetProperty("FoyerFictif").GetBoolean());
        var entrees = doc.RootElement.GetProperty("Entrees");
        var attendu = doc.RootElement.GetProperty("Attendu");
        var expert = OutilsParcoursTf.SaisirExpert(entrees);

        var (rejoue, parcours) = OutilsParcoursTf.Nouveau();
        var saisie = OutilsParcoursTf.SaisieDuGolden(entrees);
        OutilsParcoursTf.Repondre(parcours, saisie);
        OutilsParcoursTf.PoserParLaVueExperte(rejoue, saisie);

        Assert.Equal(OutilsParcoursTf.Textes(expert), OutilsParcoursTf.Textes(rejoue));
        Assert.Equal(expert.EtatCalcul, rejoue.EtatCalcul);
        Assert.Equal(EtatCalcul.Calcule, rejoue.EtatCalcul);
        Assert.Equal(expert.MessageEtat, rejoue.MessageEtat);
        Assert.Equal(expert.Erreurs, rejoue.Erreurs);
        var a = expert.Resultat!;
        var b = rejoue.Resultat!;
        Assert.Equal(a.Lignes, b.Lignes);
        Assert.Equal(a.Trace, b.Trace);
        Assert.Equal(a.Dispositifs, b.Dispositifs);
        Assert.Equal(a.Mentions, b.Mentions);
        Assert.Equal((a.Total, a.MontantAPayer, a.TotalAvantDispositifs, a.Exoneration, a.Degrevement, a.TotalAlternatif, a.EcartGlobal, a.Conforme, a.NonMisEnRecouvrement),
            (b.Total, b.MontantAPayer, b.TotalAvantDispositifs, b.Exoneration, b.Degrevement, b.TotalAlternatif, b.EcartGlobal, b.Conforme, b.NonMisEnRecouvrement));
        Assert.Equal(expert.LignesControle, rejoue.LignesControle);
        Assert.Equal(expert.MessagesEcart, rejoue.MessagesEcart);

        // Valeurs attendues du golden, comparées sans condition.
        Assert.Equal(attendu.GetProperty("Total").GetDecimal(), b.Total);
        Assert.Equal(attendu.GetProperty("MontantAPayer").GetDecimal(), b.MontantAPayer);
        foreach (var ligne in attendu.GetProperty("Lignes").EnumerateObject())
        {
            Assert.Equal(ligne.Value.GetDecimal(), b.Ligne(ligne.Name).Recalcul);
        }
    }

    [Theory]
    [MemberData(nameof(Golden))]
    public void Aller_retour_saisie_reponses_saisie_sans_perte(string cas)
    {
        using var doc = Lire(cas);
        var expert = OutilsParcoursTf.SaisirExpert(doc.RootElement.GetProperty("Entrees"));
        var lues = new ParcoursTaxeFonciere(expert).Reponses();

        var (neuf, parcours) = OutilsParcoursTf.Nouveau();
        foreach (var (id, reponse) in lues.Where(r => r.Value.Length > 0))
        {
            parcours[id].Reponse = reponse;
        }

        OutilsParcoursTf.PoserParLaVueExperte(neuf, OutilsParcoursTf.Textes(expert));
        var attendu = OutilsParcoursTf.Textes(expert);
        var obtenu = OutilsParcoursTf.Textes(neuf);
        var ecarts = attendu.Where(a => obtenu[a.Key] != a.Value).Select(a => $"{a.Key} : attendu « {a.Value} », obtenu « {obtenu[a.Key]} »").ToList();
        Assert.True(ecarts.Count == 0, string.Join(" ; ", ecarts));
    }

    [Theory]
    [MemberData(nameof(Golden))]
    public void La_lecture_seule_ne_contient_que_les_cases_que_le_parcours_ne_demande_pas(string cas)
    {
        using var doc = Lire(cas);
        var (m, parcours) = OutilsParcoursTf.Nouveau();
        var saisie = OutilsParcoursTf.SaisieDuGolden(doc.RootElement.GetProperty("Entrees"));
        OutilsParcoursTf.Repondre(parcours, saisie);
        Assert.Empty(parcours.ElementsLectureSeule);
        OutilsParcoursTf.PoserParLaVueExperte(m, saisie);
        var attendus = saisie.Keys.Where(OutilsParcoursTf.CodesNonDemandes.Contains).ToArray();
        Assert.Equal(attendus.OrderBy(c => c, StringComparer.Ordinal), parcours.ElementsLectureSeule.Select(e => e.Code).OrderBy(c => c, StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("tf-A1")]
    [InlineData("tf-A2")]
    [InlineData("tfp-V141b")]
    [InlineData("tfp-E3")]
    public void La_saisie_par_le_parcours_donne_les_memes_octets_du_fichier_que_la_vue_experte_sans_champ_ni_section_nouveaux(string cas)
    {
        // Foyers fictifs ; le contenu en clair est celui du contenu 3 (section « taxeFonciere »), inchangé.
        using var doc = Lire(cas);
        var entrees = doc.RootElement.GetProperty("Entrees");
        var expert = OutilsParcoursTf.SaisirExpert(entrees);
        var (rejoue, parcours) = OutilsParcoursTf.Nouveau();
        var saisie = OutilsParcoursTf.SaisieDuGolden(entrees);
        OutilsParcoursTf.Repondre(parcours, saisie);
        OutilsParcoursTf.PoserParLaVueExperte(rejoue, saisie);

        var formulaire = new FormulaireSaisie(2025);
        var octetsExpert = ContenuFoyer.Serialiser(formulaire, [expert]);
        var octetsParcours = ContenuFoyer.Serialiser(formulaire, [rejoue]);
        Assert.Equal(octetsExpert, octetsParcours);
        var json = System.Text.Encoding.UTF8.GetString(octetsParcours);
        Assert.StartsWith("{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{", json, StringComparison.Ordinal);
        using var relu = JsonDocument.Parse(json);
        Assert.Equal(["contenu", "millesime", "champs", "taxeFonciere"], relu.RootElement.EnumerateObject().Select(p => p.Name).ToArray());
        var section = relu.RootElement.GetProperty("taxeFonciere");
        Assert.All(section.EnumerateObject(), p => Assert.Contains(p.Name, new[] { "revenuNet", "collectivites", "teom", "frais", "totalAvis", "aPayerAvis", "situation" }));
    }

    [Fact]
    public void Un_parcours_sans_reponse_laisse_le_fichier_en_contenu_1_et_une_reponse_de_situation_seule_donne_le_contenu_3()
    {
        var formulaire = new FormulaireSaisie(2025);
        var (m, p) = OutilsParcoursTf.Nouveau();
        Assert.Equal(ContenuFoyer.Serialiser(formulaire), ContenuFoyer.Serialiser(formulaire, [m]));
        Assert.StartsWith("{\"contenu\":1,", System.Text.Encoding.UTF8.GetString(ContenuFoyer.Serialiser(formulaire, [m])), StringComparison.Ordinal);
        p["T1"].Reponse = "non";
        p["S2"].Reponse = "non";
        Assert.StartsWith("{\"contenu\":1,", System.Text.Encoding.UTF8.GetString(ContenuFoyer.Serialiser(formulaire, [m])), StringComparison.Ordinal);
        p["S1"].Reponse = "10/05/1949";
        Assert.Equal(
            "{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{\"situation\":{\"dateNaissance\":\"10/05/1949\"}}}",
            System.Text.Encoding.UTF8.GetString(ContenuFoyer.Serialiser(formulaire, [m])));
    }

    [Fact]
    public void Un_fichier_ecrit_par_la_vue_experte_se_relit_en_reponses_deduites_des_cases()
    {
        using var doc = Lire("tfp-V141b");
        var expert = OutilsParcoursTf.SaisirExpert(doc.RootElement.GetProperty("Entrees"));
        var formulaire = new FormulaireSaisie(2025);
        var octets = ContenuFoyer.Serialiser(formulaire, [expert]);
        var (m, p) = OutilsParcoursTf.Nouveau();
        using var contenu = JsonDocument.Parse(octets);
        m.ChargerSection(contenu.RootElement.GetProperty("taxeFonciere"));
        Assert.Equal("oui", p["T1"].Reponse);
        Assert.Equal("2000", p["T2"].Reponse);
        Assert.Equal("oui", p["S5"].Reponse);
        Assert.Equal("50", p["S5a"].Reponse);
        Assert.Equal("10/05/1949", p["S1"].Reponse);
        Assert.Equal("habitationPrincipale", p["S4"].Reponse);
        Assert.Equal("12000", p["S7a"].Reponse);
        Assert.Equal("1", p["S7b"].Reponse);
        Assert.Equal("oui", p["T5"].Reponse);
        Assert.Equal("oui", p["T4"].Reponse);
        Assert.Equal(string.Empty, p["T6"].Reponse);
    }
}
