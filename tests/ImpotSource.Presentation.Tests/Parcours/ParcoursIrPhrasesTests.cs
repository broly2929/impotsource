using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Modules.Ir.Phrases;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Résultat en phrases du parcours IR (D50, choix 5 a ; J30, passe B) : chaque montant cité est la valeur d'une ligne du résultat détaillé (ou le montant global restant à payer du moteur), mise en forme par
/// <see cref="Formats"/> ; la classe ne calcule rien. Les textes sont ceux du rapport du verificateur-fiscal (§ D), mot pour mot.
/// </summary>
public class ParcoursIrPhrasesTests
{
    private const string Esp = " ";
    private const string Eur = " €";

    public static TheoryData<string> Golden => ParcoursIrGoldenTests.Golden;

    internal static ResultatEnPhrases Phrases(MainViewModel vm) => ResultatEnPhrases.Construire(vm.Resultat, OutilsParcours.Annee, vm.MessagesRefusMoteur);

    internal static ResultatEnPhrases Depuis(string json)
    {
        using var document = JsonDocument.Parse(json);
        var (vm, _) = ParcoursIrGoldenTests.Appliquer(document.RootElement);
        Assert.True(vm.EstCalcule, vm.MessageEtat);
        return Phrases(vm);
    }

    private static string[] Ids(ResultatEnPhrases p) => p.Phrases.Select(x => x.Id).ToArray();

    private static LigneResultat Ligne(MainViewModel vm, string cle) => vm.Resultat!.Ligne(cle);

    /// <summary>Phrases attendues selon les seules lignes du résultat (spécification des conditions du rapport § D), dans l'ordre d'affichage.</summary>
    internal static string[] IdsAttendus(MainViewModel vm)
    {
        var r = vm.Resultat!;
        decimal V(string cle) => r.Ligne(cle).Valeur;
        var ids = new List<string>();
        ids.Add(V(ClesResultat.ImpotNet) >= 0m ? "1" : "1b");
        if (V(ClesResultat.ImpotNet) > 0m && V(ClesResultat.MontantMisEnRecouvrement) == 0m)
        {
            ids.Add("1c");
        }

        ids.AddRange(["liaison", "2", "3", "4"]);
        foreach (var (id, cle) in new[]
        {
            ("5", ClesResultat.Decote), ("6", ClesResultat.Reductions), ("7", ClesResultat.Credits), ("8", ClesResultat.Pfu), ("9", ClesResultat.Cehr), ("9b", ClesResultat.Cdhr),
            ("10", ClesResultat.PrelevementsSociaux), ("11", ClesResultat.PasPreleve), ("11b", ClesResultat.AcomptesVerses),
        })
        {
            if (V(cle) > 0m)
            {
                ids.Add(id);
            }
        }

        ids.Add("12");
        return [.. ids];
    }

    private static readonly Regex Montant = new("−?\\d{1,3}( \\d{3})*(,\\d{1,2})? €", RegexOptions.CultureInvariant);

    private static decimal Analyser(string montant) =>
        decimal.Parse(montant.Replace(" €", string.Empty, StringComparison.Ordinal).Replace(" ", string.Empty, StringComparison.Ordinal).Replace("−", "-", StringComparison.Ordinal).Replace(',', '.'), CultureInfo.InvariantCulture);

    // (a) Golden : chaque montant cité est la ligne d'origine, au centime.
    [Theory]
    [MemberData(nameof(Golden))]
    public void Chaque_montant_cite_est_la_valeur_de_la_ligne_d_origine_au_centime(string cas)
    {
        using var document = GoldenViewModelTests.Lire(cas);
        var saisie = document.RootElement.GetProperty("Saisie");
        var (vm, _) = ParcoursIrGoldenTests.Appliquer(saisie);
        Assert.True(vm.EstCalcule, vm.MessageEtat);
        var phrases = Phrases(vm);
        Assert.True(phrases.EstCalcule);
        Assert.Equal(IdsAttendus(vm), Ids(phrases));

        foreach (var phrase in phrases.Phrases.Where(p => p.Id != "liaison"))
        {
            var origine = Assert.IsType<LigneResultat>(phrase.Origine);
            var valeurDuResultat = origine.Cle == ResultatEnPhrases.CleMontantRestantAPayerTotal
                ? vm.Resultat!.Moteur.PrelevementSource!.Regularisation.MontantRestantAPayerTotal
                : vm.Resultat!.Ligne(origine.Cle).Valeur;
            Assert.Equal(valeurDuResultat, origine.Valeur);
            Assert.Equal(origine.Cle == ClesResultat.NombreParts ? Formats.Parts(valeurDuResultat) : Formats.Euros(valeurDuResultat), origine.Affichage);
            if (phrase.Id == "1c" || phrase.Texte == "Au total, il ne reste rien à payer.")
            {
                // Phrases sans montant écrit : leur condition est la nullité de la ligne d'origine (montant mis en recouvrement, reste à payer).
                Assert.Equal(0m, origine.Valeur);
                Assert.Empty(Montant.Matches(phrase.Texte));
                continue;
            }

            Assert.Contains(origine.Affichage, phrase.Texte, StringComparison.Ordinal);
            if (origine.Cle == ClesResultat.NombreParts)
            {
                Assert.Empty(Montant.Matches(phrase.Texte));
                continue;
            }

            // Montant tel que cité dans le texte, relu : égal au centime à la valeur du résultat.
            var cites = Montant.Matches(phrase.Texte).Select(m => m.Value).ToList();
            var cite = Assert.Single(cites);
            Assert.Equal(origine.Affichage, cite);
            Assert.Equal(Math.Round(valeurDuResultat, 2, MidpointRounding.AwayFromZero), Analyser(cite));
        }

        // Le texte ne cite aucun montant hors des lignes d'origine : phrase de liaison et phrases neutres sans montant.
        Assert.Empty(Montant.Matches(phrases.Phrases.Single(p => p.Id == "liaison").Texte));
    }

    // (a) Golden : phrase 12 cohérente avec IINET et IREST du simulateur (les 79 golden portent les deux).
    [Theory]
    [MemberData(nameof(Golden))]
    public void La_phrase_12_est_coherente_avec_IINET_et_IREST_et_la_phrase_1_avec_IINETIR(string cas)
    {
        using var document = GoldenViewModelTests.Lire(cas);
        var resultat = document.RootElement.GetProperty("Resultat");
        var (vm, _) = ParcoursIrGoldenTests.Appliquer(document.RootElement.GetProperty("Saisie"));
        var phrases = Phrases(vm);
        var iinet = resultat.GetProperty("IINET").GetDecimal();
        var irest = resultat.GetProperty("IREST").GetDecimal();
        var douze = phrases.Phrases.Single(p => p.Id == "12");
        if (iinet > 0m)
        {
            Assert.Equal($"Au total, impôt et prélèvements sociaux réunis, et après déduction de ce qui a déjà été payé, il resterait {Formats.Euros(iinet)} à payer (montant restant à payer).", douze.Texte);
        }
        else if (irest > 0m)
        {
            Assert.Equal($"Au total, impôt et prélèvements sociaux réunis, et après déduction de ce qui a déjà été payé, il vous serait remboursé {Formats.Euros(irest)} (restitution).", douze.Texte);
        }
        else
        {
            Assert.Equal("Au total, il ne reste rien à payer.", douze.Texte);
        }

        var un = phrases.Phrases.First();
        if (resultat.TryGetProperty("IINETIR", out var iinetir))
        {
            Assert.Equal("1", un.Id);
            Assert.Equal(Formats.Euros(iinetir.GetDecimal()), un.Origine!.Affichage);
        }
        else
        {
            Assert.Equal("1b", un.Id);
            Assert.Equal(Formats.Euros(-resultat.GetProperty("IRESTIR").GetDecimal()), un.Origine!.Affichage);
        }
    }

    [Fact]
    public void Au_moins_un_golden_a_un_impot_net_negatif_dont_la_restitution_et_la_phrase_1b_citent_le_montant()
    {
        var negatifs = 0;
        foreach (var f in Directory.EnumerateFiles(GoldenViewModelTests.Dossier, "simulateur-j8-*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(f));
            if (!document.RootElement.TryGetProperty("Resultat", out _) || !GoldenViewModelTests.AAnnees(document.RootElement.GetProperty("Saisie")))
            {
                continue;
            }

            var vm = GoldenViewModelTests.Rejouer(document.RootElement.GetProperty("Saisie"));
            if (!vm.EstCalcule || Ligne(vm, ClesResultat.ImpotNet).Valeur >= 0m)
            {
                continue;
            }

            negatifs++;
            var impotNet = Ligne(vm, ClesResultat.ImpotNet).Valeur;
            Assert.Equal(-impotNet, Ligne(vm, ClesResultat.Restitution).Valeur);
            var un = Phrases(vm).Phrases.First();
            Assert.Equal("1b", un.Id);
            Assert.Contains(Formats.Euros(-impotNet), un.Texte, StringComparison.Ordinal);
        }

        Assert.True(negatifs >= 1, "aucun golden à impôt net négatif");
    }

    // (c) Conditions : mêmes règles sur toutes les saisies du corpus ; chaque phrase conditionnelle est vue affichée et absente.
    internal static IEnumerable<MainViewModel> Corpus()
    {
        foreach (var f in Directory.EnumerateFiles(GoldenViewModelTests.Dossier, "simulateur-j8-*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(f));
            var saisie = document.RootElement.GetProperty("Saisie");
            if (!document.RootElement.TryGetProperty("Resultat", out _) || !GoldenViewModelTests.AAnnees(saisie))
            {
                continue;
            }

            var vm = GoldenViewModelTests.Rejouer(saisie);
            if (vm.EstCalcule)
            {
                yield return vm;
            }
        }
    }

    [Fact]
    public void Les_conditions_de_chaque_phrase_sont_celles_du_rapport_sur_tout_le_corpus()
    {
        var affichees = new Dictionary<string, int>(StringComparer.Ordinal);
        var absentes = new Dictionary<string, int>(StringComparer.Ordinal);
        var corpus = Corpus().Concat(SaisiesSupplementaires()).ToList();
        Assert.True(corpus.Count > 100);
        foreach (var vm in corpus)
        {
            var ids = Ids(Phrases(vm));
            Assert.Equal(IdsAttendus(vm), ids);
            foreach (var id in new[] { "1", "1b", "1c", "5", "6", "7", "8", "9", "9b", "10", "11", "11b" })
            {
                var dico = ids.Contains(id) ? affichees : absentes;
                dico[id] = dico.GetValueOrDefault(id) + 1;
            }
        }

        foreach (var id in new[] { "1", "1b", "1c", "5", "6", "7", "8", "9", "9b", "10", "11", "11b" })
        {
            Assert.True(affichees.GetValueOrDefault(id) > 0, "phrase " + id + " jamais affichée dans le corpus");
            Assert.True(absentes.GetValueOrDefault(id) > 0, "phrase " + id + " jamais absente dans le corpus");
        }
    }

    /// <summary>Saisies fictives ajoutées pour exercer les phrases que les golden n'affichent pas ; chacune est une saisie du formulaire (cases de la déclaration).</summary>
    internal static IEnumerable<MainViewModel> SaisiesSupplementaires()
    {
        foreach (var cases in new[]
        {
            // Hauts revenus : contribution exceptionnelle (CEHR).
            new Dictionary<string, string> { ["Situation"] = "C", ["0DA"] = "1970", ["1AJ"] = "600000" },
            // Impôt avant crédits sous le seuil de mise en recouvrement : non réclamé.
            new Dictionary<string, string> { ["Situation"] = "C", ["0DA"] = "1970", ["1AJ"] = "17000" },
        })
        {
            var (vm, parcours) = OutilsParcours.Nouveau();
            using (vm.GrouperModifications())
            {
                foreach (var (code, texte) in cases)
                {
                    vm.Formulaire[code].Texte = texte;
                }
            }

            _ = parcours;
            if (vm.EstCalcule)
            {
                yield return vm;
            }
        }
    }

    [Fact]
    public void La_liaison_vient_apres_la_phrase_1_et_son_complement_et_avant_la_phrase_2()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Q("F1").Reponse = "C";
        p.Q("F2").Reponse = "1980";
        p.Q("R1").Reponse = "oui";
        p.Q("R1a").Reponse = "20000";
        var phrases = Phrases(vm);
        Assert.Equal("liaison", phrases.Phrases[phrases.Phrases[1].Id == "1c" ? 2 : 1].Id);
        Assert.Equal("Voici le détail du calcul.", phrases.Phrases.Single(x => x.Id == "liaison").Texte);
        Assert.Null(phrases.Phrases.Single(x => x.Id == "liaison").Origine);
        Assert.Equal("2", phrases.Phrases[phrases.Phrases[1].Id == "1c" ? 3 : 2].Id);
    }

    [Fact]
    public void Les_textes_sont_ceux_du_rapport_mot_pour_mot()
    {
        Assert.Equal("Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi.", ResultatEnPhrases.MentionLegale);
        Assert.Equal("ImpotSource simule, il ne conseille pas.", ResultatEnPhrases.MentionNeConseillePas);
        Assert.Equal(ImpotSource.Optimiseur.Optimiseur.MentionLegale, ResultatEnPhrases.MentionLegale);
        Assert.Equal("Le résultat s'affichera quand la saisie sera complète.", ResultatEnPhrases.PhraseNeutre);
        var spec = File.ReadAllText(Path.Combine(DepotTests.Racine(), "SPEC.md"));
        Assert.Contains(ResultatEnPhrases.MentionLegale, spec, StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_resultat_une_seule_phrase_neutre_sans_montant()
    {
        var vm = new MainViewModel(Outils.Parametres);
        vm.Formulaire["1AJ"].Texte = "abc";
        Assert.True(vm.EstIncomplet);
        var phrases = Phrases(vm);
        Assert.False(phrases.EstCalcule);
        var seule = Assert.Single(phrases.Phrases);
        Assert.Equal(ResultatEnPhrases.PhraseNeutre, seule.Texte);
        Assert.Null(seule.Origine);
        Assert.Null(seule.Trace);
        Assert.Empty(Montant.Matches(seule.Texte));
        Assert.Equal(seule.Texte, ResultatEnPhrases.Construire(null, OutilsParcours.Annee).Phrases.Single().Texte);
    }

    [Fact]
    public void Chaque_phrase_a_un_montant_porte_par_sa_ligne_et_sa_trace_quand_elle_existe_est_de_meme_montant()
    {
        var comptes = 0;
        foreach (var vm in Corpus().Take(40))
        {
            foreach (var phrase in Phrases(vm).Phrases.Where(p => p.Trace is not null))
            {
                comptes++;
                Assert.Equal(phrase.Origine!.Valeur, phrase.Trace!.MontantBrut);
                Assert.False(string.IsNullOrWhiteSpace(phrase.Trace.Libelle));
                Assert.Contains(phrase.Trace, vm.Resultat!.Trace);
            }
        }

        Assert.True(comptes > 40, "trop peu de phrases avec trace : le contrôle ne prouve rien");
    }

    [Fact]
    public void La_phrase_12_a_pour_origine_le_montant_global_du_moteur_et_la_trace_de_la_regularisation()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Q("F1").Reponse = "C";
        p.Q("F2").Reponse = "1980";
        p.Q("R1").Reponse = "oui";
        p.Q("R1a").Reponse = "40000";
        var douze = Phrases(vm).Phrases.Single(x => x.Id == "12");
        Assert.Equal(ResultatEnPhrases.CleMontantRestantAPayerTotal, douze.Origine!.Cle);
        Assert.Equal(vm.Resultat!.Moteur.PrelevementSource!.Regularisation.MontantRestantAPayerTotal, douze.Origine.Valeur);
        Assert.True(douze.Origine.Valeur > 0m);
        Assert.Equal($"Au total, impôt et prélèvements sociaux réunis, et après déduction de ce qui a déjà été payé, il resterait {Formats.Euros(douze.Origine.Valeur)} à payer (montant restant à payer).", douze.Texte);
        Assert.Equal(ImpotSource.Core.CodesTrace.RegularisationRestantAPayer, douze.Trace!.Code);
        // La vue experte est inchangée : aucune ligne n'est ajoutée au résultat détaillé.
        Assert.DoesNotContain(vm.Resultat.Lignes, l => l.Cle == ResultatEnPhrases.CleMontantRestantAPayerTotal);
    }

    // (e) Foyer fictif W30 : valeurs du simulateur officiel et phrases complètes.
    private const string SaisieW30 =
        "{\"Situation\":\"M\",\"0DA\":1980,\"0DB\":1982,\"0CF\":1,\"1AJ\":42000,\"1BJ\":28000,\"2DC\":1200,\"2TR\":800,\"7UD\":200,\"7UF\":600,\"7DB\":3000,\"7EC\":1,\"8HV\":2600,\"8IV\":900}";

    [Fact]
    public void Le_foyer_fictif_W30_donne_les_valeurs_du_simulateur_officiel_et_les_phrases_attendues()
    {
        // Source : simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet »
        // (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, POST calc-2026.cgi du 2026-12-03), foyer fictif :
        // NBPT 2,5 ; RNICOL 63 000 ; IDRS2 3 740 ; IPROP 256 ; ITRED 699 ; CIADCRE 1 500 ; IINETIR 1 797 ; NAPCRP 372 ; IINET 0 ; IREST 1 331 ; REVKIRE 65 000.
        using var document = JsonDocument.Parse(SaisieW30);
        var (vm, _) = ParcoursIrGoldenTests.Appliquer(document.RootElement);
        Assert.True(vm.EstCalcule, vm.MessageEtat);
        var r = vm.Resultat!;
        Assert.Equal(2.5m, r.Ligne(ClesResultat.NombreParts).Valeur);
        Assert.Equal(63000m, r.Ligne(ClesResultat.RevenuNetImposable).Valeur);
        Assert.Equal(3740m, r.Ligne(ClesResultat.DroitsSimples).Valeur);
        Assert.Equal(0m, r.Ligne(ClesResultat.Decote).Valeur);
        Assert.Equal(256m, r.Ligne(ClesResultat.Pfu).Valeur);
        Assert.Equal(699m, r.Ligne(ClesResultat.Reductions).Valeur);
        Assert.Equal(1500m, r.Ligne(ClesResultat.Credits).Valeur);
        Assert.Equal(1797m, r.Ligne(ClesResultat.ImpotNet).Valeur);
        Assert.Equal(372m, r.Ligne(ClesResultat.PrelevementsSociaux).Valeur);
        Assert.Equal(65000m, r.Ligne(ClesResultat.Rfr).Valeur);
        Assert.Equal(0m, r.Moteur.PrelevementSource!.Regularisation.MontantRestantAPayerTotal);
        Assert.Equal(1331m, r.Ligne(ClesResultat.MontantRembourse).Valeur);

        var phrases = Phrases(vm);
        Assert.Equal(["1", "liaison", "2", "3", "4", "6", "7", "8", "10", "11", "12"], Ids(phrases));
        Assert.Equal(
            [
                $"Votre impôt sur les revenus de 2025 est estimé à 1{Esp}797{Eur} (impôt sur le revenu net).",
                "Voici le détail du calcul.",
                $"Votre revenu soumis au barème est de 63{Esp}000{Eur} (revenu net imposable).",
                "Le barème s'applique à ce revenu divisé par le nombre de parts de votre foyer (quotient familial) ; nombre de parts de votre foyer : 2,5.",
                $"L'impôt calculé selon le barème est de 3{Esp}740{Eur} (droits simples).",
                $"Des réductions d'impôt le diminuent de 699{Eur}.",
                $"Des crédits d'impôt de 1{Esp}500{Eur} sont déduits ; contrairement aux réductions, ce qui dépasse l'impôt n'est pas perdu.",
                $"Vos revenus de placement (intérêts, dividendes, plus-values de valeurs mobilières) sont imposés à part, à un taux fixe : 256{Eur} (prélèvement forfaitaire unique), compris dans votre impôt.",
                $"Des contributions sociales sur vos revenus de placement ou vos loyers sont calculées en plus de l'impôt : 372{Eur} (prélèvements sociaux).",
                $"Vous avez déjà payé 3{Esp}500{Eur} retenus sur vos salaires et pensions (retenue à la source).",
                $"Au total, impôt et prélèvements sociaux réunis, et après déduction de ce qui a déjà été payé, il vous serait remboursé 1{Esp}331{Eur} (restitution).",
            ],
            phrases.Phrases.Select(x => x.Texte).ToArray());
    }

    // (c) Textes des phrases conditionnelles non exercées par W30.
    [Fact]
    public void Les_phrases_de_restitution_de_seuil_de_decote_de_contributions_et_d_acomptes_ont_le_texte_du_rapport()
    {
        var textes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var vm in Corpus().Concat(SaisiesSupplementaires()))
        {
            foreach (var x in Phrases(vm).Phrases)
            {
                textes[x.Id] = Regex.Replace(x.Texte, @"−?\d{1,3}( \d{3})*(,\d{1,2})? €", "{X}", RegexOptions.CultureInvariant);
            }
        }

        Assert.Equal("Vos crédits d'impôt dépassent de {X} votre impôt sur les revenus de 2025 (impôt sur le revenu net négatif).", textes["1b"]);
        Assert.Equal("Il n'est pas réclamé, car il est inférieur au seuil fixé par la loi (seuil de mise en recouvrement).", textes["1c"]);
        Assert.Equal("Une réduction accordée aux foyers dont l'impôt est faible le diminue de {X} (décote).", textes["5"]);
        Assert.Equal("Votre impôt comprend {X} de contribution exceptionnelle sur les hauts revenus.", textes["9"]);
        Assert.Equal("Votre impôt comprend {X} de contribution différentielle sur les hauts revenus.", textes["9b"]);
        Assert.Equal("Vous avez déjà payé {X} d'acomptes d'impôt sur le revenu prélevés sur votre compte (acomptes).", textes["11b"]);
    }

    // Foyer fictif commun à la vue : le bloc suit le résultat du ViewModel.
    [Fact]
    public void Le_bloc_du_module_est_recalcule_a_chaque_changement_du_resultat_et_notifie()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var module = new ModuleIr(vm);
        var bloc = module.Phrases;
        Assert.Equal(ResultatEnPhrases.Titre, bloc.Titre);
        Assert.Equal(ResultatEnPhrases.MentionLegale, bloc.MentionLegale);
        Assert.Equal(ResultatEnPhrases.MentionNeConseillePas, bloc.MentionNeConseillePas);
        var notifications = new List<string?>();
        bloc.PropertyChanged += (_, e) => notifications.Add(e.PropertyName);

        var avant = bloc.Phrases;
        using (vm.GrouperModifications())
        {
            vm.Formulaire["Situation"].Texte = "C";
            vm.Formulaire["0DA"].Texte = "1980";
            vm.Formulaire["1AJ"].Texte = "40000";
        }

        Assert.True(vm.EstCalcule, vm.MessageEtat);
        Assert.Contains(nameof(bloc.Phrases), notifications);
        Assert.NotSame(avant, bloc.Phrases);
        Assert.Contains(bloc.Phrases, x => x.Id == "1");
        Assert.Equal(Ids(Phrases(vm)), bloc.Phrases.Select(x => x.Id).ToArray());

        notifications.Clear();
        vm.Formulaire["1AJ"].Texte = "abc";
        Assert.Contains(nameof(bloc.Phrases), notifications);
        Assert.Equal(ResultatEnPhrases.PhraseNeutre, Assert.Single(bloc.Phrases).Texte);
        Assert.False(bloc.EstCalcule);
    }
}

internal static class DepotTests
{
    internal static string Racine()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null && !File.Exists(Path.Combine(dossier.FullName, "SPEC.md")))
        {
            dossier = dossier.Parent;
        }

        return dossier?.FullName ?? throw new InvalidOperationException("Racine du dépôt introuvable.");
    }
}
