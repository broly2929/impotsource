using System.Text.Json;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.Lmnp.Phrases;
using static ImpotSource.Presentation.Tests.Parcours.OutilsParcoursLmnp;
using static ImpotSource.Presentation.Tests.Parcours.TextesRapportLmnp;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Résultat en phrases du parcours « Location meublée » (J32, passe A) : exemple complet du rapport sur G1 mot pour mot, choix des phrases par signe ou nullité, montants lus jamais recalculés, origine « D'où vient ce montant ? », états sans calcul,
/// mentions. Foyers fictifs seulement.
/// </summary>
public class ParcoursLmnpPhrasesTests
{
    private static string N(string t) => t.Replace(' ', ' ').Replace(' ', ' ');

    private static (Coquille Coquille, ModuleLmnp Module) G1()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var module = (ModuleLmnp)coquille.Modules[1];
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(GoldenViewModelTests.Dossier, "lmnp-guide-G1.json")));
        Appliquer(module.Parcours, document.RootElement, bilan: false);
        return (coquille, module);
    }

    [Fact]
    public void Les_constantes_sont_celles_du_rapport()
    {
        Assert.Equal("Votre résultat en phrases", ResultatEnPhrasesLmnp.Titre);
        Assert.Equal("D'où vient ce montant ?", ResultatEnPhrasesLmnp.TitreOrigine);
        var legale0 = ResultatEnPhrasesLmnp.MentionLegale;
        var neConseille0 = ResultatEnPhrasesLmnp.MentionNeConseillePas;
        Assert.Equal(Phrases["mention1"], legale0);
        Assert.Equal(Phrases["mention2"], neConseille0);
        var (_, m) = G1();
        var titre = ResultatEnPhrasesLmnp.Titre;
        var legale = ResultatEnPhrasesLmnp.MentionLegale;
        var neConseille = ResultatEnPhrasesLmnp.MentionNeConseillePas;
        Assert.Equal(titre, m.Phrases.Titre);
        Assert.Equal(legale, m.Phrases.MentionLegale);
        Assert.Equal(neConseille, m.Phrases.MentionNeConseillePas);
    }

    [Fact]
    public void L_exemple_du_rapport_sur_G1_donne_les_huit_phrases_mot_pour_mot_dans_l_ordre()
    {
        var (_, m) = G1();
        Assert.True(m.Phrases.EstCalcule);
        var phrases = m.Phrases.Phrases;
        Assert.Equal(["L1b", "L1d", "L2", "L3", "L4", "L6", "L8", "L12", "ir-non-calcule"], phrases.Select(p => p.Id).ToArray());
        for (var i = 0; i < 8; i++)
        {
            Assert.Equal(N(ExempleG1[i]), N(phrases[i].Texte));
        }

        Assert.Equal(Phrases["refus"], phrases[8].Texte);
        Assert.False(phrases[8].ADesOrigine);
    }

    [Fact]
    public void Les_phrases_avec_montant_ont_une_origine_et_une_trace_de_meme_montant_les_autres_non()
    {
        var (_, m) = G1();
        var phrases = m.Phrases.Phrases.ToDictionary(p => p.Id);
        foreach (var id in new[] { "L1b", "L2", "L3", "L4", "L6", "L8" })
        {
            Assert.True(phrases[id].ADesOrigine, id);
            Assert.False(string.IsNullOrWhiteSpace(phrases[id].Origine!.Libelle), id);
            Assert.Contains(phrases[id].Origine!.Affichage, phrases[id].Texte, StringComparison.Ordinal);
            if (phrases[id].Trace is { } t)
            {
                Assert.Equal(phrases[id].Origine!.Valeur, t.MontantBrut);
            }
        }

        Assert.Equal(300m, phrases["L1b"].Origine!.Valeur);
        Assert.True(phrases["L1b"].ATrace);
        Assert.Equal("lmnp-res.affectation", phrases["L1b"].Trace!.Code);
        Assert.Equal("Montant affecté à la case", phrases["L1b"].Origine!.Libelle);
        Assert.False(phrases["L1d"].ADesOrigine);
        Assert.False(phrases["L12"].ADesOrigine);
        Assert.StartsWith(phrases["L2"].Origine!.Libelle, phrases["L2"].TexteOrigine, StringComparison.Ordinal);
    }

    [Fact]
    public void Apres_la_reprise_les_phrases_de_l_impot_s_ajoutent_avec_le_report_et_sa_mention()
    {
        var (coquille, m) = G1();
        coquille.Ir.Formulaire["0DA"].Texte = "1980";
        coquille.Ir.Formulaire["1AJ"].Texte = "30000";
        m.ReprendreDansIr();
        Assert.Equal("300", coquille.Ir.Formulaire["5NY"].Texte);
        Assert.True(coquille.Ir.EstCalcule, coquille.Ir.MessageEtat);
        var phrases = m.Phrases.Phrases;
        Assert.Equal(["L1b", "L1d", "L2", "L3", "L4", "L6", "L8", "L12b", "I1b", "I3", "I3-mention", "I4"], phrases.Select(p => p.Id).Where(i => i is not "I5").ToArray());
        Assert.Equal("Le résultat de ce module est repris dans le module Impôt sur le revenu.", phrases.Single(p => p.Id == "L12b").Texte);
        Assert.DoesNotContain(phrases, p => p.Id == "L12");
        Assert.Equal(N(ExempleG1[8]), N(phrases.Single(p => p.Id == "I1b").Texte));
        Assert.Equal(N(ExempleG1[9]), N(phrases.Single(p => p.Id == "I3").Texte));
        Assert.Equal(coquille.Ir.Resultat!.Lmnp!.MentionReports, phrases.Single(p => p.Id == "I3-mention").Texte);
        var impot = phrases.Single(p => p.Id == "I4");
        Assert.Equal(N(Phrases["I4"].Replace("{N}", "2025", StringComparison.Ordinal).Replace("{X}", Formats.Euros(coquille.Ir.Resultat.Ligne(ClesResultat.ImpotNet).Valeur), StringComparison.Ordinal)), N(impot.Texte));
        Assert.Equal(coquille.Ir.Resultat.Ligne(ClesResultat.ImpotNet).Valeur, impot.Origine!.Valeur);
        Assert.DoesNotContain(phrases, p => p.Id == "ir-non-calcule");
    }

    [Fact]
    public void Un_benefice_donne_la_phrase_de_benefice_sans_la_phrase_du_deficit()
    {
        var (m, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        Logement(p, "Studio");
        p["B2"].Reponse = "6000";
        p["C3"].Reponse = "800";
        var phrases = ResultatEnPhrasesLmnp.Construire(m).Phrases;
        Assert.Equal("L1", phrases[0].Id);
        Assert.Equal(N("Pour le déclarant 1, le résultat de la location meublée de 2025 au régime réel est un bénéfice de 5 200 € (résultat fiscal) ; case de la déclaration : 5NA."), N(phrases[0].Texte));
        Assert.DoesNotContain(phrases, x => x.Id is "L1d" or "L1b");
    }

    [Fact]
    public void Un_resultat_affecte_nul_donne_la_phrase_de_resultat_nul()
    {
        var (m, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        Logement(p, "Studio");
        p["B2"].Reponse = "1000";
        p["C3"].Reponse = "1000";
        var phrases = ResultatEnPhrasesLmnp.Construire(m).Phrases;
        Assert.Equal("L1c", phrases[0].Id);
        Assert.Equal("Pour le déclarant 1, le résultat de la location meublée de 2025 au régime réel est nul : aucune case de résultat n'est remplie.", phrases[0].Texte);
        Assert.False(phrases[0].ADesOrigine);
    }

    [Fact]
    public void Les_amortissements_mis_de_cote_imputes_et_les_deficits_anterieurs_ont_leurs_phrases_quand_leurs_montants_sont_positifs()
    {
        var (m, vm, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        Logement(p, "Studio");
        p["B2"].Reponse = "20000";
        p["I5"].Reponse = "50000";
        p["I6"].Reponse = "50";
        p["I9"].Reponse = "01/01/2024";
        p["P0"].Reponse = "oui";
        p["P2"].Reponse = "oui";
        p.Differes.Ajouter();
        p.Differes.Lignes[0].Questions[0].Reponse = "2023";
        p.Differes.Lignes[0].Questions[1].Reponse = "400";
        p["P3"].Reponse = "oui";
        p["P3j"].Reponse = "700";
        var ids = ResultatEnPhrasesLmnp.Construire(m).Phrases.Select(x => x.Id).ToList();
        Assert.Contains("L5", ids);
        Assert.Contains("L7", ids);
        Assert.DoesNotContain("L4", ids);
        Assert.DoesNotContain("L8", ids);
        var l5 = ResultatEnPhrasesLmnp.Construire(m).Phrases.Single(x => x.Id == "L5");
        Assert.Equal(N("Un montant de 400 € d'amortissement mis de côté les années passées est déduit cette année (amortissements différés imputés)."), N(l5.Texte));
        Assert.NotNull(vm);
    }

    [Fact]
    public void Le_controle_du_cumul_du_comptable_a_sa_phrase_et_sa_note()
    {
        var (m, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        Logement(p, "Studio");
        p["B2"].Reponse = "20000";
        p["I1"].Reponse = "oui";
        p["I21"].Reponse = "50000";
        p["I24"].Reponse = "50";
        p["I23"].Reponse = "01/01/2024";
        p["I22"].Reponse = "500";
        var phrases = ResultatEnPhrasesLmnp.Construire(m).Phrases.Where(x => x.Id.StartsWith("L11", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(phrases);
        Assert.StartsWith("Contrôle du cumul repris du comptable pour « Studio » : cumul calculé ", phrases[0].Texte, StringComparison.Ordinal);
        Assert.Contains(m.ControleCumulComptable[0].Note, phrases.Select(x => x.Texte));
    }

    [Fact]
    public void Le_micro_et_le_reel_deja_calcule_ont_leur_phrase_avec_les_montants_de_l_impot()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var m = (ModuleLmnp)coquille.Modules[1];
        var f = coquille.Ir.Formulaire;
        f["0DA"].Texte = "1980";
        f["1AJ"].Texte = "30000";
        m.Parcours["A1N"].Reponse = "micro";
        m.Parcours["M1N"].Reponse = "10000";
        var micro = m.Phrases.Phrases.Single(x => x.Id == "M");
        Assert.Equal(N("Au régime simplifié (micro-BIC), vous déclarez 10 000 € de loyers ; une somme forfaitaire de 5 000 € est retirée pour les charges (abattement forfaitaire) ; reste : 5 000 €."), N(micro.Texte));
        Assert.Contains(m.Phrases.Phrases, x => x.Id == "I1" && N(x.Texte) == N("Dans le calcul de l'impôt de votre foyer, le résultat de location meublée retenu est de 5 000 € (résultat de la location meublée)."));
        Assert.Contains(m.Phrases.Phrases, x => x.Id == "I2");
        Assert.Contains(m.Phrases.Phrases, x => x.Id == "I5");
        Assert.DoesNotContain(m.Phrases.Phrases, x => x.Id is "L1" or "L1b" or "L1c");
        coquille.Ir.Formulaire["5NI"].Texte = string.Empty;
        m.Parcours.Confirmation = _ => true;
        m.Parcours["A1N"].Reponse = "reelCalcule";
        m.Parcours["R1N"].Reponse = "10000";
        var rc = m.Phrases.Phrases.Single(x => x.Id == "Rc");
        Assert.Equal("Au régime réel, le résultat déjà calculé saisi pour vous est repris tel quel dans le calcul de l'impôt.", rc.Texte);
        Assert.DoesNotContain(m.Phrases.Phrases, x => x.Id == "M");
    }

    [Fact]
    public void Un_impot_refuse_reprend_les_messages_du_moteur_tels_quels()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var m = (ModuleLmnp)coquille.Modules[1];
        var f = coquille.Ir.Formulaire;
        f["0DA"].Texte = "1980";
        f["1AJ"].Texte = "30000";
        f["5EY"].Texte = "100";
        Assert.True(coquille.Ir.EstRefuse);
        Assert.Contains(m.Phrases.Phrases, x => x.Id.StartsWith("ir-refus", StringComparison.Ordinal) && x.Texte.Contains("crédit d'impôt égal à l'impôt français", StringComparison.Ordinal));
        Assert.DoesNotContain(m.Phrases.Phrases, x => x.Id == "ir-non-calcule");
    }

    [Fact]
    public void Sans_calcul_une_phrase_neutre_ou_le_message_du_module_refuse_remplace_les_phrases()
    {
        var (m, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        Logement(p, "Studio");
        p["B2"].Reponse = "abc";
        var phrases = ResultatEnPhrasesLmnp.Construire(m);
        Assert.False(phrases.EstCalcule);
        Assert.Equal(["neutre"], phrases.Phrases.Select(x => x.Id).ToArray());
        Assert.Equal(Phrases["incomplet"], phrases.Phrases[0].Texte);
        p["B2"].Reponse = "1000";
        p["A4"].Reponse = "Charge";
        p["I3"].Reponse = "100";
        p["I5"].Reponse = "1000";
        p["I6"].Reponse = "50";
        p["I9"].Reponse = "01/01/2024";
        Assert.True(m.EstRefuse, m.MessageEtat);
        var refuse = ResultatEnPhrasesLmnp.Construire(m);
        Assert.False(refuse.EstCalcule);
        Assert.Equal(["refus"], refuse.Phrases.Select(x => x.Id).ToArray());
        Assert.Equal(m.MessageEtat, refuse.Phrases[0].Texte);
    }

    [Fact]
    public void Le_bloc_suit_le_resultat_du_module_et_notifie_les_phrases()
    {
        var (_, m) = G1();
        var notifications = new List<string?>();
        m.Phrases.PropertyChanged += (_, e) => notifications.Add(e.PropertyName);
        m.Parcours["B2"].Reponse = "7000";
        Assert.Contains("Phrases", notifications);
        Assert.Contains("7 000", N(m.Phrases.Phrases.Single(x => x.Id == "L2").Texte), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("O", "5OI", "A1O", "M1O", "Au régime simplifié (micro-BIC), votre conjoint ou partenaire déclare 10 000 € de loyers ; une somme forfaitaire de 5 000 € est retirée pour les charges (abattement forfaitaire) ; reste : 5 000 €.")]
    [InlineData("P", "5PI", "A1P", "M1P", "Au régime simplifié (micro-BIC), les personnes à votre charge déclarent 10 000 € de loyers ; une somme forfaitaire de 5 000 € est retirée pour les charges (abattement forfaitaire) ; reste : 5 000 €.")]
    public void La_phrase_du_regime_simplifie_a_un_gabarit_par_colonne(string x, string case_, string a1, string m1, string attendu)
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var m = (ModuleLmnp)coquille.Modules[1];
        var f = coquille.Ir.Formulaire;
        f["Situation"].Texte = "M";
        f["0DA"].Texte = "1980";
        f["0DB"].Texte = "1982";
        f["1AJ"].Texte = "30000";
        m.Parcours[a1].Reponse = "micro";
        m.Parcours[m1].Reponse = "10000";
        Assert.Equal("10000", f[case_].Texte);
        Assert.Equal(N(attendu), N(m.Phrases.Phrases.Single(p => p.Id == "M").Texte));
        Assert.NotNull(x);
    }

    [Fact]
    public void Un_impot_net_negatif_donne_la_phrase_des_credits_qui_depassent_l_impot_avec_la_ligne_restitution()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var m = (ModuleLmnp)coquille.Modules[1];
        Outils.Remplir(coquille.Ir, ("Situation", "C"), ("0DA", "1988"), ("0BT", "oui"), ("0CF", "1"), ("1AJ", "28000"), ("7GA", "2500"), ("8HV", "600"));
        m.Parcours["A1N"].Reponse = "micro";
        m.Parcours["M1N"].Reponse = "100";
        var ligne = coquille.Ir.Resultat!.Ligne(ClesResultat.Restitution);
        Assert.True(coquille.Ir.Resultat.Ligne(ClesResultat.ImpotNet).Valeur < decimal.Zero);
        var phrases = m.Phrases.Phrases;
        var texte = phrases.Single(p => p.Id == "I4b");
        Assert.Equal(N("Vos crédits d'impôt dépassent de " + ligne.Affichage + " votre impôt sur les revenus de 2025 (impôt sur le revenu net négatif)."), N(texte.Texte));
        Assert.Equal(ligne.Libelle, texte.Origine!.Libelle);
        Assert.DoesNotContain(phrases, p => p.Id == "I4");
    }

    [Fact]
    public void L12_n_est_affichee_que_si_une_case_a_reprendre_differe_de_la_saisie_de_l_impot()
    {
        var (coquille, m) = G1();
        Assert.Contains(m.Phrases.Phrases, p => p.Id == "L12");
        Assert.DoesNotContain(m.Phrases.Phrases, p => p.Id == "L12b");
        coquille.Ir.Formulaire["0DA"].Texte = "1980";
        coquille.Ir.Formulaire["1AJ"].Texte = "30000";
        m.ReprendreDansIr();
        Assert.Contains(m.Phrases.Phrases, p => p.Id == "L12b");
        coquille.Ir.Formulaire["5NY"].Texte = "1";
        Assert.Contains(m.Phrases.Phrases, p => p.Id == "L12");
        Assert.DoesNotContain(m.Phrases.Phrases, p => p.Id == "L12b");
    }

    [Fact]
    public void Aucune_phrase_n_est_choisie_par_un_calcul_ou_une_difference_avec_ou_sans()
    {
        var (_, m) = G1();
        Assert.DoesNotContain(m.Phrases.Phrases, x => x.Texte.Contains("sans le", StringComparison.Ordinal) || x.Texte.Contains("avec le", StringComparison.Ordinal));
    }
}
