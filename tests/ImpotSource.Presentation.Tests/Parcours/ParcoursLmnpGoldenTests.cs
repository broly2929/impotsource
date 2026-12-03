using System.Text.Json;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.Lmnp.Parcours;
using ImpotSource.Presentation.Tests.Modules;
using static ImpotSource.Presentation.Tests.Parcours.OutilsParcoursLmnp;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Golden rejoués par les questions du parcours « Location meublée » (J32, passe A), sans tolérance : les réponses (lues dans le JSON, sans passer par le parcours) donnent la même saisie champ par champ (charges comparées sans ordre,
/// libellés d'immobilisation écartés pour les cas construits de résultat et d'amortissement, qui n'en fixent pas) et le même résultat que le rejeu expert ; aller-retour saisie, réponses, saisie ; octets du fichier identiques.
/// Foyers fictifs seulement ; aucun golden n'est modifié (fichiers liés de Core.Tests).
/// </summary>
public class ParcoursLmnpGoldenTests
{
    /// <summary>Golden J15 (simulateur officiel) exprimables : 21 sur 24. Exclus : L07 (colonne du conjoint à la fois au micro et au réel), L13 (colonne des personnes à charge à la fois au micro et au réel), L15 (5EY refusé par le moteur, vue experte).</summary>
    private static readonly string[] ListeFigeeJ15 =
        ["L01", "L02", "L03", "L04", "L05", "L06", "L08", "L09", "L10", "L11", "L12", "L14", "L16", "L17", "L18", "L19", "L20", "L21", "L22", "L23", "L24"];

    /// <summary>
    /// Golden du module exprimables : 24 (lmnp-res : C1 à C4, C7 à C9, C11, C13, C16 à C18, E1 à E3 ; lmnp-amort : C1 à C4, O1, O2 ; guide : G1, G3, G4). Passés de 27 à 24 à la passe B : lmnp-res C5, C14 et C15 sont des golden remplacés (D43 : C5 par C9, C14 par C16, C15 par C17 ; Core : GoldenResultatLmnpTests.Remplaces), exclus avec le motif « golden remplacé (D43) ». Autres exclus avec leur motif : G2 (exercice 2026), lmnp-res C6 et C10 (valeur locative de l'occupation privée),
    /// C12 et E4 (bien non loué de l'année), lmnp-amort C5 (date de sortie et deux constructions) : tous en vue experte. La liste ne peut que croître, par une décision explicite.
    /// </summary>
    private static readonly string[] ListeFigeeModule =
    [
        "lmnp-amort-C1", "lmnp-amort-C2", "lmnp-amort-C3", "lmnp-amort-C4", "lmnp-amort-O1", "lmnp-amort-O2", "lmnp-guide-G1", "lmnp-guide-G3", "lmnp-guide-G4",
        "lmnp-res-C1", "lmnp-res-C11", "lmnp-res-C13", "lmnp-res-C16", "lmnp-res-C17", "lmnp-res-C18", "lmnp-res-C2", "lmnp-res-C3", "lmnp-res-C4", "lmnp-res-C7", "lmnp-res-C8",
        "lmnp-res-C9", "lmnp-res-E1", "lmnp-res-E2", "lmnp-res-E3",
    ];

    private static readonly Dictionary<string, string> Exclus = new(StringComparer.Ordinal)
    {
        ["lmnp-guide-G2"] = "exercice 2026 (non saisissable)", ["lmnp-res-C6"] = "valeur locative de l'occupation privée", ["lmnp-res-C10"] = "valeur locative de l'occupation privée",
        ["lmnp-res-C5"] = MotifRemplace, ["lmnp-res-C14"] = MotifRemplace, ["lmnp-res-C15"] = MotifRemplace,
        ["lmnp-res-C12"] = "bien non loué de l'année", ["lmnp-res-E4"] = "bien non loué de l'année", ["lmnp-amort-C5"] = "date de sortie d'une immobilisation",
    };

    /// <summary>Golden figés remplacés par un successeur (Core, <c>GoldenResultatLmnpTests.Remplaces</c> : C5 par C9, C14 par C16, C15 par C17) : leur « Attendu » est celui de la lecture abandonnée, ils ne sont pas rejoués.</summary>
    private const string MotifRemplace = "golden remplacé (D43)";

    public static TheoryData<string> GoldenJ15 => new(ListeFigeeJ15);

    public static TheoryData<string> GoldenModule => new(ListeFigeeModule);

    private static JsonDocument LireModule(string cas) => JsonDocument.Parse(File.ReadAllText(Path.Combine(GoldenViewModelTests.Dossier, cas + ".json")));

    private static JsonDocument LireJ15(string cas) => JsonDocument.Parse(File.ReadAllText(Path.Combine(GoldenViewModelTests.Dossier, $"simulateur-j15-{cas}.json")));

    private static IEnumerable<string> ModulesGolden() =>
        Directory.EnumerateFiles(GoldenViewModelTests.Dossier, "lmnp-*.json").Select(f => Path.GetFileNameWithoutExtension(f)).OrderBy(c => c, StringComparer.Ordinal);

    // --- Golden J15 : cases de l'IR ---------------------------------------------------------------------------------------------------------------------

    private static bool Mixte(JsonElement saisie, string x)
    {
        var we = x switch { "N" => "5WE", "O" => "5XE", _ => "5YE" };
        var micro = new[] { "I", "G", "H", "J", "K", "L" }.Any(c => saisie.TryGetProperty("5" + x + c, out _));
        var calcule = new[] { "A", "M", "Y" }.Any(c => saisie.TryGetProperty("5" + x + c, out _)) || saisie.TryGetProperty(we, out _);
        return micro && calcule;
    }

    [Fact]
    public void La_liste_des_golden_J15_exprimables_est_figee_et_les_exclus_ont_leur_motif()
    {
        var calculee = Directory.EnumerateFiles(GoldenViewModelTests.Dossier, "simulateur-j15-*.json").Select(f => Path.GetFileNameWithoutExtension(f)["simulateur-j15-".Length..]).OrderBy(c => c, StringComparer.Ordinal)
            .Where(cas =>
            {
                using var d = LireJ15(cas);
                var saisie = d.RootElement.GetProperty("Saisie");
                return new[] { "N", "O", "P" }.All(x => !Mixte(saisie, x)) && !saisie.EnumerateObject().Any(p => p.Name is "5EY" or "5FY" or "5GY");
            }).ToArray();
        Assert.Equal(21, ListeFigeeJ15.Length);
        Assert.Equal(ListeFigeeJ15, calculee);
    }

    private static string Colonne(string code) => code[1] switch { 'N' or 'W' => "N", 'O' or 'X' => "O", _ => "P" };

    /// <summary>Rejeu par questions : l'IR par son parcours (situation, naissances, salaires, placements, prélèvement à la source), puis les cases de location meublée par le parcours du module, dans la coquille.</summary>
    private static (Coquille Coquille, ParcoursLmnp Parcours) AppliquerJ15(JsonElement saisie)
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var ir = ((ModuleIr)coquille.Modules[0]).Parcours;
        var lmnp = (ModuleLmnp)coquille.Modules[1];
        var p = lmnp.Parcours;
        var codesLmnp = p.Questions.SelectMany(q => q.Codes).ToHashSet(StringComparer.Ordinal);
        foreach (var q in ir.Questions.Where(q => !q.Codes.Any(codesLmnp.Contains)))
        {
            if (q.EstPorte)
            {
                if (q.Codes.Any(c => saisie.TryGetProperty(c, out _)))
                {
                    q.Reponse = "oui";
                }
            }
        }

        foreach (var q in ir.Questions.Where(q => !q.EstPorte && q.Codes.Count == 1 && saisie.TryGetProperty(q.Codes[0], out _) && !codesLmnp.Contains(q.Codes[0])))
        {
            q.Reponse = saisie.GetProperty(q.Codes[0]).ValueKind switch { JsonValueKind.True => "oui", JsonValueKind.String => saisie.GetProperty(q.Codes[0]).GetString()!, _ => saisie.GetProperty(q.Codes[0]).GetRawText() };
        }

        foreach (var x in new[] { "N", "O", "P" })
        {
            var we = x switch { "N" => "5WE", "O" => "5XE", _ => "5YE" };
            bool A(string c) => saisie.TryGetProperty(c, out _);
            var micro = new[] { "I", "G", "H", "J", "K", "L" }.Any(c => A("5" + x + c));
            var calcule = new[] { "A", "M", "Y" }.Any(c => A("5" + x + c)) || A(we);
            if (micro)
            {
                p["A1" + x].Reponse = "micro";
                if (new[] { "J", "K", "L" }.Any(c => A("5" + x + c)))
                {
                    p["A2" + x].Reponse = "oui";
                }
            }
            else if (calcule)
            {
                p["A1" + x].Reponse = "reelCalcule";
                if (A("5" + x + "M") || A(we))
                {
                    p["A2" + x + "c"].Reponse = "oui";
                }
            }
        }

        p["P0"].Reponse = "oui";
        p["P3"].Reponse = "oui";
        foreach (var q in p.Questions.Where(q => q.Codes.Count == 1 && q.Type == ImpotSource.Presentation.Parcours.TypeQuestion.Montant && saisie.TryGetProperty(q.Codes[0], out _)))
        {
            q.Reponse = saisie.GetProperty(q.Codes[0]).GetRawText();
        }

        return (coquille, p);
    }

    [Theory]
    [MemberData(nameof(GoldenJ15))]
    public void Les_reponses_donnent_les_memes_cases_et_le_meme_impot_que_le_rejeu_expert_et_le_simulateur_officiel(string cas)
    {
        using var document = LireJ15(cas);
        Assert.True(document.RootElement.GetProperty("FoyerFictif").GetBoolean());
        var saisie = document.RootElement.GetProperty("Saisie");
        var expert = GoldenViewModelTests.Rejouer(saisie);
        var (coquille, p) = AppliquerJ15(saisie);
        var vm = coquille.Ir;

        Assert.Equal(OutilsParcours.Textes(expert.Formulaire), OutilsParcours.Textes(vm.Formulaire));
        Assert.Equal(expert.Etat, vm.Etat);
        Assert.Equal(expert.Lignes, vm.Lignes);
        Assert.Equal(expert.Trace, vm.Trace);
        Assert.Equal(expert.MessageEtat, vm.MessageEtat);
        Assert.True(vm.EstCalcule, vm.MessageEtat);
        var resultat = document.RootElement.GetProperty("Resultat");
        var net = vm.Resultat!.Ligne(ClesResultat.ImpotNet).Valeur;
        Assert.Equal(resultat.TryGetProperty("IINETIR", out var a) ? a.GetDecimal() : 0m, Math.Max(0m, net));
        Assert.Equal(resultat.TryGetProperty("IRESTIR", out var b) ? b.GetDecimal() : 0m, Math.Min(0m, net));
        Assert.Empty(p.ElementsLectureSeule);
        Assert.Empty(((ModuleLmnp)coquille.Modules[1]).Biens);
    }

    [Theory]
    [MemberData(nameof(GoldenJ15))]
    public void Aller_retour_cases_reponses_cases_sans_perte_pour_les_golden_J15(string cas)
    {
        using var document = LireJ15(cas);
        var saisie = document.RootElement.GetProperty("Saisie");
        var expert = GoldenViewModelTests.Rejouer(saisie);
        var lmnpExpert = new ParcoursLmnp(OutilsLmnp.Nouveau(), expert.Formulaire);
        var lues = lmnpExpert.Reponses().Where(r => r.Value.Length > 0).ToList();
        var neuf = new MainViewModel(Outils.Parametres);
        foreach (var champ in expert.Formulaire.Champs.Where(c => !c.EstVide && !c.Code.StartsWith("5", StringComparison.Ordinal)))
        {
            neuf.Formulaire[champ.Code].Texte = champ.Texte;
        }

        var p = new ParcoursLmnp(OutilsLmnp.Nouveau(), neuf.Formulaire);
        foreach (var (id, reponse) in lues.Where(r => !r.Key.StartsWith("A1", StringComparison.Ordinal)))
        {
            p[id].Reponse = reponse;
        }

        Assert.Equal(OutilsParcours.Textes(expert.Formulaire).Where(c => c.Key.StartsWith("5", StringComparison.Ordinal)).ToDictionary(c => c.Key, c => c.Value), OutilsParcours.Textes(neuf.Formulaire).Where(c => c.Key.StartsWith("5", StringComparison.Ordinal)).ToDictionary(c => c.Key, c => c.Value));
    }

    [Theory]
    [InlineData("L01")]
    [InlineData("L05")]
    [InlineData("L06")]
    [InlineData("L08")]
    [InlineData("L17")]
    public void Le_contenu_du_fichier_est_identique_par_le_parcours_et_par_la_vue_experte_pour_l_IR(string cas)
    {
        using var document = LireJ15(cas);
        var saisie = document.RootElement.GetProperty("Saisie");
        var expert = GoldenViewModelTests.Rejouer(saisie);
        var (coquille, _) = AppliquerJ15(saisie);
        Assert.Equal(ContenuFoyer.Serialiser(expert.Formulaire), ContenuFoyer.Serialiser(coquille.Ir.Formulaire));
        Assert.StartsWith("{\"contenu\":1,\"millesime\":2025,\"champs\":{", System.Text.Encoding.UTF8.GetString(ContenuFoyer.Serialiser(coquille.Ir.Formulaire)), StringComparison.Ordinal);
    }

    // --- Golden du module -------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void La_liste_des_golden_du_module_exprimables_est_figee_et_les_exclus_ont_leur_motif()
    {
        var exprimables = new List<string>();
        foreach (var cas in ModulesGolden())
        {
            using var d = LireModule(cas);
            Assert.True(d.RootElement.GetProperty("FoyerFictif").GetBoolean(), cas);
            var motif = Inexprimable(d.RootElement) ?? (Exclus.TryGetValue(cas, out var remplace) && remplace == MotifRemplace ? remplace : null);
            if (motif is null)
            {
                exprimables.Add(cas);
            }
            else
            {
                Assert.True(Exclus.ContainsKey(cas), cas + " : " + motif);
            }
        }

        Assert.Equal(24, ListeFigeeModule.Length);
        Assert.Equal(ListeFigeeModule, exprimables.ToArray());
        Assert.Equal(9, Exclus.Count);
        Assert.All(Exclus.Keys, cas => Assert.DoesNotContain(cas, ListeFigeeModule));
    }

    private static (ModuleLmnp Expert, ModuleLmnp Module, MainViewModel Vm, ParcoursLmnp Parcours) Rejouer(string cas, JsonElement g)
    {
        var expert = RejouerExpert(g);
        var avecDeclarant2 = g.GetProperty("Biens").EnumerateArray().Any(b => b.GetProperty("Titulaire").GetString() == "Declarant2");
        var (module, vm, p) = Nouveau(couple: avecDeclarant2);
        Appliquer(p, g, bilan: cas == "lmnp-guide-G4");
        return (expert, module, vm, p);
    }

    [Theory]
    [MemberData(nameof(GoldenModule))]
    public void Les_reponses_donnent_la_meme_saisie_et_le_meme_resultat_que_le_rejeu_expert(string cas)
    {
        using var document = LireModule(cas);
        var g = document.RootElement;
        var (expert, module, vm, p) = Rejouer(cas, g);
        var guide = cas.StartsWith("lmnp-guide", StringComparison.Ordinal);
        var neuf = new FormulaireSaisie(2025);

        Assert.Equal(Etat(expert, neuf, guide), Etat(module, vm.Formulaire, guide));
        Assert.Equal(Resultats(expert), Resultats(module));
        if (guide)
        {
            Assert.Equal(expert.Trace, module.Trace);
        }

        Assert.True(module.EstCalcule, module.MessageEtat);
        Assert.Empty(module.Erreurs);
        Assert.Empty(p.ElementsLectureSeule);
        // Les cas construits de résultat (lmnp-res) ne sont comparés qu'au rejeu expert : leurs « Attendu » de Core ne tiennent pas compte de la limite globale par titulaire ni de l'arrêt de l'amortissement à la cession du module (C5, C15 : écart constaté, voir state.md).
        if (guide && g.TryGetProperty("Attendu", out var attendu) && attendu.TryGetProperty("Liasses", out var liasses))
        {
            foreach (var (liasse, resultat) in liasses.EnumerateArray().Zip(module.ResultatsTitulaires))
            {
                Assert.Equal(Formats.Euros(liasse.GetProperty("Arrondies").GetProperty("ResultatFiscal").GetDecimal()), resultat.ResultatFiscal);
            }
        }
    }

    [Theory]
    [MemberData(nameof(GoldenModule))]
    public void Aller_retour_saisie_reponses_saisie_sans_perte_pour_les_golden_du_module(string cas)
    {
        using var document = LireModule(cas);
        var g = document.RootElement;
        var (_, module, vm, p) = Rejouer(cas, g);
        var guide = cas.StartsWith("lmnp-guide", StringComparison.Ordinal);

        var (neuf, vm2, p2) = Nouveau(couple: vm.Formulaire.EstCouple);
        var biens = module.Biens.Count;
        foreach (var x in new[] { "A1N", "A1O", "A1P", "A4" })
        {
            p2[x].Reponse = p[x].Reponse;
        }

        foreach (var x in new[] { "A3N", "A3O", "A3P" }.Where(id => p[id].Reponse == "oui"))
        {
            p2[x].Reponse = "oui";
        }

        for (var i = 0; i < biens; i++)
        {
            p.AfficherLogement(i);
            p2.AjouterLogement();
            foreach (var q in p.Questions.Where(q => ParLogement.Contains(q.Id) && q.Reponse.Length > 0 && q.Condition.Evaluer(p)))
            {
                p2[q.Id].Reponse = q.Reponse;
            }

            foreach (var ligne in p.AutresCharges.Lignes)
            {
                p2.AutresCharges.Ajouter();
                var cible = p2.AutresCharges.Lignes[^1];
                for (var k = 0; k < 3; k++)
                {
                    cible.Questions[k].Reponse = ligne.Questions[k].Reponse;
                }
            }

            foreach (var ligne in p.Differes.Lignes)
            {
                p2.Differes.Ajouter();
                var cible = p2.Differes.Lignes[^1];
                for (var k = 0; k < 2; k++)
                {
                    cible.Questions[k].Reponse = ligne.Questions[k].Reponse;
                }
            }
        }

        foreach (var x in new[] { "N", "O", "P" })
        {
            if (p["A5" + x].Reponse == "oui")
            {
                p2["A5" + x].Reponse = "oui";
                p2["A5" + x + "a"].Reponse = p["A5" + x + "a"].Reponse;
                foreach (var ligne in p.FraisActivite(x).Lignes)
                {
                    p2.FraisActivite(x).Ajouter();
                    var cible = p2.FraisActivite(x).Lignes[^1];
                    for (var k = 0; k < 3; k++)
                    {
                        cible.Questions[k].Reponse = ligne.Questions[k].Reponse;
                    }
                }
            }
        }

        Assert.Equal(Etat(module, vm.Formulaire, guide), Etat(neuf, vm2.Formulaire, guide));
    }

    [Theory]
    [InlineData("lmnp-guide-G3")]
    [InlineData("lmnp-guide-G4")]
    public void Les_octets_du_fichier_sont_ceux_de_la_vue_experte_sans_champ_ni_section_nouveaux(string cas)
    {
        using var document = LireModule(cas);
        var g = document.RootElement;
        var (expert, module, vm, _) = Rejouer(cas, g);
        var octetsExpert = ContenuFoyer.Serialiser(new FormulaireSaisie(2025), [expert]);
        var octetsParcours = ContenuFoyer.Serialiser(vm.Formulaire, [module]);
        Assert.Equal(octetsExpert, octetsParcours);
        var json = System.Text.Encoding.UTF8.GetString(octetsParcours);
        using var relu = JsonDocument.Parse(json);
        var noms = relu.RootElement.EnumerateObject().Select(p => p.Name).ToArray();
        Assert.Equal(4, noms.Length);
        Assert.Contains("locationMeublee", noms);
        Assert.Equal(2, relu.RootElement.GetProperty("contenu").GetInt32());
    }

    [Fact]
    public void Un_parcours_sans_reponse_donne_un_fichier_vide_comme_la_vue_experte()
    {
        var (module, vm, _) = Nouveau();
        Assert.True(module.EstVide);
        Assert.Equal(ContenuFoyer.Serialiser(new FormulaireSaisie(2025)), ContenuFoyer.Serialiser(vm.Formulaire, [module]));
    }
}
