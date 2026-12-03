using System.Text.Json;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Enregistrement;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Golden de la campagne J8 (simulateur officiel, foyers fictifs) dont toutes les cases sont couvertes par le parcours IR (J29 et J30) : les réponses appliquées par l'API du parcours donnent
/// exactement les textes, les lignes de résultat et la trace du rejeu expert (<see cref="GoldenViewModelTests.Rejouer"/>), sans tolérance ; aller-retour sans perte ; fichier du foyer inchangé.
/// Aucun golden n'est modifié : les fichiers sont ceux de Core.Tests, liés.
/// </summary>
public class ParcoursIrGoldenTests
{
    private static readonly HashSet<string> CasesCouvertes = new(StringComparer.Ordinal)
    {
        "Situation", "0DA", "0DB", "0CF", "0CH", "0BT", "1AJ", "1BJ", "1AK", "1BK", "1AS", "1BS", "8HV", "8IV", "8HW", "8IW", "8HX", "8IX",
        // J30 : placements, location d'un logement vide, épargne retraite, dons, emploi à domicile, garde, scolarité.
        "2DC", "2TR", "2OP", "4BE", "4BA", "4BB", "4BC", "4BD", "6NS", "6NT", "6PS", "6PT", "7UD", "7UQ", "7UF", "7DB", "7DR", "7GA", "7GB", "7GC", "7GE", "7GF", "7GG",
        "7EA", "7EC", "7EF", "7EB", "7ED", "7EG",
        // J31 : revenus déjà soumis aux prélèvements sociaux (2BH) et prélèvement forfaitaire non libératoire déjà versé (2CK).
        "2BH", "2CK",
    };

    /// <summary>
    /// Liste figée (83 golden : les 43 de J29, 36 de plus avec les cases de J30 et 4 de plus avec 2BH en J31 : A05, A07, T24, V51 ; A10 reste exclu par 7AC et T10 par 2CA) : le test échoue si la liste calculée diffère. Elle ne peut croître que par une décision explicite (nouvelles cases couvertes).
    /// Seule la campagne J8 est rejouée : les golden J5, J6, J7 et « verdicts » n'ont pas de bloc « Saisie » en cases (modèle Situation, Declarant1…), ceux de J9 sont des variantes de l'optimiseur
    /// (résultat de la variante, non celui de la saisie) et ceux de J15 portent des cases de location meublée que le parcours ne couvre pas.
    /// </summary>
    private static readonly string[] ListeFigee =
    [
        "A01", "A02", "A04", "A05", "A07", "A09", "A11", "A12", "A14", "A15", "A19", "B01", "B02", "B03", "B04", "B05", "B06", "B07", "B08", "B09", "B10", "B11", "B12", "B13", "B14", "B17",
        "B18", "B19", "B20", "B21", "B22", "B23", "B24", "B25", "B26", "B27", "B28", "B29", "B30", "B31", "B34", "B35", "B36", "B37", "B38", "B39", "D2a", "D2b", "D2c", "D2d",
        "D2e", "D2f", "D3b", "D3c", "D7a", "T01", "T02", "T03", "T04", "T07", "T11", "T12", "T13", "T18", "T19", "T21", "T22", "T24", "T25", "T26", "T27", "T28", "V51", "V56a", "V56b",
        "V56c", "V56d", "V57a", "V57b", "V57c", "V57d", "V68", "V69",
    ];

    public static TheoryData<string> Golden => new(ListeFigee);

    private static IEnumerable<string> ListeCalculee() =>
        Directory.EnumerateFiles(GoldenViewModelTests.Dossier, "simulateur-j8-*.json").Select(f => Path.GetFileNameWithoutExtension(f)["simulateur-j8-".Length..]).Where(cas =>
        {
            using var document = GoldenViewModelTests.Lire(cas);
            var saisie = document.RootElement.GetProperty("Saisie");
            // Seuls les golden calculés par le simulateur (bloc « Resultat ») : V75a et V75b sont des refus du simulateur, sans résultat à comparer.
            return document.RootElement.TryGetProperty("Resultat", out _) && GoldenViewModelTests.AAnnees(saisie) && saisie.EnumerateObject().All(p => CasesCouvertes.Contains(p.Name));
        }).OrderBy(c => c, StringComparer.Ordinal);

    private static string Texte(JsonElement valeur, string cle) => valeur.ValueKind switch
    {
        JsonValueKind.Number => valeur.GetRawText(),
        JsonValueKind.True => "oui",
        JsonValueKind.String => valeur.GetString()!,
        _ => throw new InvalidOperationException("valeur de saisie inattendue : " + cle),
    };

    /// <summary>Applique les réponses par l'API du parcours : portes à « oui », puis montants, dans l'ordre des questions.</summary>
    internal static (MainViewModel Vm, ParcoursIr Parcours) Appliquer(JsonElement saisie)
    {
        var (vm, parcours) = OutilsParcours.Nouveau();
        var reponses = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var q in parcours.Questions)
        {
            if (q.EstPorte)
            {
                if (q.Codes.Any(c => saisie.TryGetProperty(c, out _)))
                {
                    reponses[q.Id] = "oui";
                }
            }
            else if (q.Codes.Count == 1 && saisie.TryGetProperty(q.Codes[0], out var valeur))
            {
                reponses[q.Id] = Texte(valeur, q.Codes[0]);
            }
        }

        foreach (var q in parcours.Questions.Where(q => reponses.ContainsKey(q.Id)))
        {
            q.Reponse = reponses[q.Id];
        }

        return (vm, parcours);
    }

    [Fact]
    public void La_liste_des_golden_couverts_est_figee()
    {
        Assert.Equal(83, ListeFigee.Length);
        Assert.Equal(ListeFigee, ListeCalculee().ToArray());
    }

    [Theory]
    [MemberData(nameof(Golden))]
    public void Les_reponses_du_parcours_donnent_les_memes_textes_et_le_meme_resultat_que_le_rejeu_expert(string cas)
    {
        using var document = GoldenViewModelTests.Lire(cas);
        Assert.True(document.RootElement.GetProperty("FoyerFictif").GetBoolean());
        var saisie = document.RootElement.GetProperty("Saisie");
        var expert = GoldenViewModelTests.Rejouer(saisie);
        var (vm, _) = Appliquer(saisie);

        Assert.Equal(OutilsParcours.Textes(expert.Formulaire), OutilsParcours.Textes(vm.Formulaire));
        Assert.Equal(expert.Etat, vm.Etat);
        Assert.Equal(expert.Lignes, vm.Lignes);
        Assert.Equal(expert.Trace, vm.Trace);
        Assert.Equal(expert.LignesCles, vm.LignesCles);
        Assert.Equal(expert.MessageEtat, vm.MessageEtat);
        Assert.Equal(expert.Variantes.Count, vm.Variantes.Count);

        // Valeurs attendues du golden (simulateur officiel), comparées sans condition : tout golden de la liste est calculé et porte IINETIR (impôt) ou IRESTIR (restitution).
        Assert.True(vm.EstCalcule, vm.MessageEtat);
        var resultat = document.RootElement.GetProperty("Resultat");
        Assert.True(resultat.TryGetProperty("IINETIR", out var iinetir) || resultat.TryGetProperty("IRESTIR", out _), cas);
        var attendu = resultat.TryGetProperty("IINETIR", out iinetir) ? iinetir.GetDecimal() : 0m;
        var net = vm.Resultat!.Ligne(ClesResultat.ImpotNet).Valeur;
        var restitution = resultat.TryGetProperty("IRESTIR", out var ir) ? ir.GetDecimal() : 0m;
        Assert.Equal(attendu, Math.Max(0m, net));
        Assert.Equal(restitution, Math.Min(0m, net));
    }

    [Theory]
    [MemberData(nameof(Golden))]
    public void Aller_retour_saisie_reponses_saisie_sans_perte(string cas)
    {
        using var document = GoldenViewModelTests.Lire(cas);
        var saisie = document.RootElement.GetProperty("Saisie");
        var expert = GoldenViewModelTests.Rejouer(saisie);
        var lues = new ParcoursIr(expert.Formulaire, OutilsParcours.Annee, OutilsParcours.TauxPourcent).Reponses();

        var (neuf, parcours) = OutilsParcours.Nouveau();
        foreach (var (id, reponse) in lues.Where(r => r.Value.Length > 0))
        {
            parcours[id].Reponse = reponse;
        }

        Assert.Equal(OutilsParcours.Textes(expert.Formulaire), OutilsParcours.Textes(neuf.Formulaire));
    }

    [Fact]
    public void Aucun_golden_de_la_liste_ne_laisse_de_case_en_lecture_seule()
    {
        foreach (var cas in ListeFigee)
        {
            using var document = GoldenViewModelTests.Lire(cas);
            var (_, parcours) = Appliquer(document.RootElement.GetProperty("Saisie"));
            Assert.Empty(parcours.ElementsLectureSeule);
        }
    }

    [Theory]
    [InlineData("B06")]
    [InlineData("A11")] // placements (2DC), location (4BA), dons (7UF), emploi à domicile (7DB)
    [InlineData("A01")] // épargne retraite (6NS, 6PS)
    [InlineData("T07")] // placements (2TR), épargne retraite, scolarité (7EC, 7EF)
    [InlineData("T12")] // garde d'enfant (7GA, 7GE)
    [InlineData("A05")] // revenus déjà soumis aux prélèvements sociaux (2BH)
    [InlineData("T24")] // placements (2DC, 2OP) avec 2BH
    public void La_saisie_par_le_parcours_donne_les_memes_octets_du_fichier_que_la_vue_experte_sans_champ_ni_section_nouveaux(string cas)
    {
        // Foyers fictifs du simulateur officiel ; le contenu en clair est celui des contenus 1 à 3, inchangés.
        using var document = GoldenViewModelTests.Lire(cas);
        var saisie = document.RootElement.GetProperty("Saisie");
        var expert = GoldenViewModelTests.Rejouer(saisie);
        var (vm, _) = Appliquer(saisie);
        var octetsExpert = ContenuFoyer.Serialiser(expert.Formulaire);
        var octetsParcours = ContenuFoyer.Serialiser(vm.Formulaire);
        Assert.Equal(octetsExpert, octetsParcours);
        var json = System.Text.Encoding.UTF8.GetString(octetsParcours);
        Assert.StartsWith("{\"contenu\":1,\"millesime\":2025,\"champs\":{", json, StringComparison.Ordinal);
        using var relu = JsonDocument.Parse(json);
        Assert.Equal(["contenu", "millesime", "champs"], relu.RootElement.EnumerateObject().Select(p => p.Name).ToArray());
        Assert.All(relu.RootElement.GetProperty("champs").EnumerateObject(), p => Assert.True(CasesCouvertes.Contains(p.Name) && p.Value.ValueKind == JsonValueKind.String, p.Name));
    }

    [Fact]
    public void Une_saisie_fictive_avec_2BH_et_2CK_donne_les_memes_octets_du_fichier_par_le_parcours_et_par_la_vue_experte()
    {
        // Saisie fictive de V148B (intérêts 1 000, revenus déjà soumis aux prélèvements sociaux 1 000, impôt déjà prélevé 128) : aucun golden J8 ne porte 2CK.
        using var document = JsonDocument.Parse("{\"Situation\":\"C\",\"0DA\":1990,\"1AJ\":30000,\"2TR\":1000,\"2BH\":1000,\"2CK\":128}");
        var saisie = document.RootElement;
        var expert = GoldenViewModelTests.Rejouer(saisie);
        var (vm, _) = Appliquer(saisie);
        Assert.Equal(ContenuFoyer.Serialiser(expert.Formulaire), ContenuFoyer.Serialiser(vm.Formulaire));
        Assert.Equal("1000", vm.Formulaire["2BH"].Texte);
        Assert.Equal("128", vm.Formulaire["2CK"].Texte);
        Assert.DoesNotContain(vm.Formulaire.Champs, c => !c.EstVide && c.Code is "2CG" or "2DF" or "2CA");
        Assert.Equal(expert.Lignes, vm.Lignes);
    }
}
