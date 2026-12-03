using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Modules.TaxeFonciere.Phrases;
using ImpotSource.Presentation.Tests.Modules;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Résultat en phrases du parcours « Taxe foncière » (D50, J31) : textes exacts du rapport du verificateur-fiscal du 2026-12-03 (§ C) pour A2 et A2-75, phrase choisie par présence d'une ligne, d'un booléen ou d'un statut, montants lus
/// dans le résultat et jamais recalculés, ligne d'origine et ligne de trace de chaque phrase, libellés propres au parcours (aucun sigle seul). Foyers fictifs.
/// </summary>
public class ParcoursTfPhrasesTests
{
    private const string E1 = "1 €";

    internal static ResultatEnPhrasesTaxeFonciere Phrases(ModuleTaxeFonciere m) => ResultatEnPhrasesTaxeFonciere.Construire(m);

    private static ModuleTaxeFonciere Golden(string debut)
    {
        using var doc = OutilsTaxeFonciere.Golden(debut);
        return OutilsParcoursTf.SaisirExpert(doc.RootElement.GetProperty("Entrees"));
    }

    private static string[] Textes(ModuleTaxeFonciere m) => Phrases(m).Phrases.Select(p => p.Texte).ToArray();

    /// <summary>Corpus des phrases : les 44 golden de la taxe foncière (foyers fictifs), A2-75 et des saisies fictives (refus, neutre).</summary>
    internal static IEnumerable<ModuleTaxeFonciere> Corpus()
    {
        foreach (var fichier in Directory.GetFiles(OutilsTaxeFonciere.Dossier, "t*-*.json").Where(f => Path.GetFileName(f).StartsWith("tf-", StringComparison.Ordinal) || Path.GetFileName(f).StartsWith("tfp-", StringComparison.Ordinal)).OrderBy(f => f, StringComparer.Ordinal))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(fichier));
            yield return OutilsParcoursTf.SaisirExpert(doc.RootElement.GetProperty("Entrees"));
        }

        yield return OutilsParcoursTf.FoyerA275().Module;
        yield return OutilsParcoursTf.Nouveau().Module;
        yield return Refuse();
    }

    private static ModuleTaxeFonciere Refuse()
    {
        var m = OutilsTaxeFonciere.Simple();
        m.Situation.DateNaissance.Texte = "01/01/2027";
        return m;
    }

    [Fact]
    public void Texte_exact_du_rapport_pour_A2_avec_ses_trois_ecarts_et_la_phrase_de_l_autre_lecture_de_V132()
    {
        var m = Golden("tf-A2");
        Assert.Equal(
            [
                "Votre taxe foncière 2026 est recalculée à 1 607 € (total, frais de gestion compris).",
                "Montant à payer recalculé : 1 607 €.",
                "Le recalcul diffère des montants recopiés de votre avis :",
                "Écart de " + E1 + " sur la ligne Commune.",
                "Écart de " + E1 + " sur la ligne Total.",
                "Écart de " + E1 + " sur la ligne Montant à payer.",
                "Le niveau d'arrondi des frais n'est pas sourcé (V132) : selon l'autre lecture, le total serait de 1 606 €, à titre d'information.",
                "Propriétés non bâties et taxe d'habitation sur les résidences secondaires : non prises en compte.",
            ],
            Textes(m));
        Assert.Equal(["F1", "F2", "F7b", "F7b-ecart", "F7b-ecart", "F7b-ecart", "F8", "F9"], Phrases(m).Phrases.Select(p => p.Id).ToArray());
        Assert.True(Phrases(m).EstCalcule);
    }

    [Fact]
    public void Texte_exact_du_rapport_pour_A2_75_sans_la_phrase_de_V132_les_deux_totaux_etant_egaux_D52()
    {
        var (m, _) = OutilsParcoursTf.FoyerA275();
        Assert.Equal(m.Resultat!.Total, m.Resultat.TotalAlternatif);
        Assert.Equal(
            [
                "Votre taxe foncière 2026 est recalculée à 212 € (total, frais de gestion compris).",
                "Montant à payer recalculé : 212 €.",
                "Sans les allègements liés à votre situation (exonérations et dégrèvements), le total recalculé serait de 1 607 €.",
                "« Exonération art. 1391, I (plus de 75 ans) » : appliqué, conditions remplies d'après la saisie ; le total en est diminué de 1 395 €.",
                "Les allègements liés à votre situation ne portent ni sur la taxe d'enlèvement des ordures ménagères ni sur ses frais de gestion.",
                "Le recalcul diffère des montants recopiés de votre avis :",
                "Écart de " + E1 + " sur la ligne Commune.",
                "Propriétés non bâties et taxe d'habitation sur les résidences secondaires : non prises en compte.",
            ],
            Textes(m));
        Assert.Equal(["F1", "F2", "F3", "F4", "F4b", "F7b", "F7b-ecart", "F9"], Phrases(m).Phrases.Select(p => p.Id).ToArray());
    }

    [Fact]
    public void A2_75_cite_les_montants_lus_dans_le_resultat_212_1607_et_1395()
    {
        var (m, _) = OutilsParcoursTf.FoyerA275();
        Assert.Equal(212m, m.Resultat!.Total);
        Assert.Equal(212m, m.Resultat.MontantAPayer);
        Assert.Equal(1607m, m.Resultat.TotalAvantDispositifs);
        Assert.Equal(1395m, m.Resultat.Dispositifs.Single().Montant);
        Assert.Equal(1395m, m.Resultat.Exoneration);
    }

    [Fact]
    public void A1_est_conforme_sans_ecart_ni_phrase_d_arrondi()
    {
        var m = Golden("tf-A1");
        var textes = Textes(m);
        Assert.Equal(
            ["F1", "F2", "F7", "F9"],
            Phrases(m).Phrases.Select(p => p.Id).ToArray());
        Assert.Equal("Les montants de votre avis recopiés ici sont égaux au recalcul : aucun écart.", textes[2]);
    }

    [Fact]
    public void Sans_montant_recopie_de_l_avis_rien_n_est_compare()
    {
        var m = OutilsTaxeFonciere.Simple();
        Assert.Equal(
            [
                "Votre taxe foncière 2026 est recalculée à 1 030 € (total, frais de gestion compris).",
                "Montant à payer recalculé : 1 030 €.",
                "Aucun montant de votre avis n'est recopié : rien n'est comparé.",
                "Propriétés non bâties et taxe d'habitation sur les résidences secondaires : non prises en compte.",
            ],
            Textes(m));
        Assert.Equal(["F1", "F2", "F7c", "F9"], Phrases(m).Phrases.Select(p => p.Id).ToArray());
    }

    [Fact]
    public void Un_total_sous_le_seuil_reprend_le_message_du_module_puis_le_montant_a_payer_nul()
    {
        var m = Golden("tf-C5");
        Assert.True(m.Resultat!.NonMisEnRecouvrement);
        var f2 = Phrases(m).Phrases.Single(p => p.Id == "F2b");
        Assert.Equal(m.MessageNonMisEnRecouvrement + " ; montant à payer recalculé : " + Formats.Euros(0m) + ".", f2.Texte);
        Assert.Equal("Montant inférieur à 12 € : non mis en recouvrement ; montant à payer recalculé : 0 €.", f2.Texte);
        Assert.DoesNotContain(Phrases(m).Phrases, p => p.Id == "F2");
        Assert.Equal("tf.a-payer", f2.Origine!.Code);
    }

    [Fact]
    public void Un_dispositif_non_applique_est_dit_avec_son_motif_et_un_dispositif_applique_avec_son_effet_sur_le_total()
    {
        var applique = Golden("tfp-E2");
        var f4 = Phrases(applique).Phrases.Single(p => p.Id == "F4");
        Assert.StartsWith("« Exonération des titulaires du minimum vieillesse (allocation de solidarité aux personnes âgées) ou de l'allocation supplémentaire d'invalidité » : appliqué, conditions remplies d'après la saisie ; le total en est diminué de ", f4.Texte, StringComparison.Ordinal);
        Assert.EndsWith(Formats.Euros(applique.Resultat!.Exoneration) + ".", f4.Texte, StringComparison.Ordinal);

        var non = Golden("tfp-R1");
        var f5 = Phrases(non).Phrases.Single(p => p.Id == "F5");
        Assert.Equal("« " + non.Resultat!.Dispositifs.Single().Libelle + " » : non appliqué, " + non.Resultat.Dispositifs.Single().Detail + ".", f5.Texte);
        Assert.Contains("revenu fiscal de référence non saisi", f5.Texte, StringComparison.Ordinal);
        Assert.DoesNotContain(Phrases(non).Phrases, p => p.Id is "F3" or "F4" or "F4b");
    }

    [Fact]
    public void L_exoneration_de_l_AAH_porte_un_libelle_sans_sigle()
    {
        var m = Golden("tfp-E3");
        var f4 = Phrases(m).Phrases.Single(p => p.Id == "F4");
        Assert.StartsWith("« Exonération des titulaires de l'allocation aux adultes handicapés (BOFiP) » : appliqué, ", f4.Texte, StringComparison.Ordinal);
        Assert.DoesNotContain("AAH", f4.Texte, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_degrevement_garde_le_libelle_du_moteur_et_la_phrase_sur_la_taxe_des_ordures_s_affiche_avec_une_ligne_d_allegement()
    {
        var m = Golden("tfp-B3");
        var textes = Phrases(m).Phrases;
        Assert.Contains(textes, p => p.Id == "F4" && p.Texte.StartsWith("« Dégrèvement art. 1391 B (plus de 65 ans) » : appliqué, ", StringComparison.Ordinal));
        var f4b = textes.Single(p => p.Id == "F4b");
        Assert.Equal("tf.degrevement", f4b.Origine!.Code);
    }

    [Fact]
    public void Les_mentions_du_moteur_donnent_les_phrases_F6_et_F6b()
    {
        var f6 = Phrases(Golden("tfp-V144a")).Phrases.Single(p => p.Id == "F6");
        Assert.Equal("Un plafonnement en fonction du revenu peut s'appliquer ; il n'est pas calculé.", f6.Texte);
        var f6b = Phrases(Golden("tfp-M3B")).Phrases.Single(p => p.Id == "F6b");
        Assert.Equal("Ici, le dégrèvement s'applique après la réduction de base du maintien ; dans ce cas, ce dégrèvement n'est pas accordé d'office (BOI-IF-TFB-10-55-30 § 70) : l'avis peut ne pas le comporter.", f6b.Texte);
        Assert.DoesNotContain(Phrases(Golden("tfp-V144b")).Phrases, p => p.Id == "F6");
    }

    [Fact]
    public void Un_calcul_refuse_reprend_le_message_d_etat_du_module_tel_quel_sans_montant()
    {
        var m = Refuse();
        Assert.True(m.EstRefuse);
        var phrases = Phrases(m);
        Assert.False(phrases.EstCalcule);
        var seule = Assert.Single(phrases.Phrases);
        Assert.Equal("refus", seule.Id);
        Assert.Equal(m.MessageEtat, seule.Texte);
        Assert.Null(seule.Origine);
        Assert.Null(seule.Trace);
    }

    [Fact]
    public void Une_saisie_incomplete_donne_la_phrase_neutre_sans_montant()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        var phrases = Phrases(m);
        Assert.False(phrases.EstCalcule);
        var seule = Assert.Single(phrases.Phrases);
        Assert.Equal("neutre", seule.Id);
        Assert.Equal("Le résultat s'affichera quand la saisie sera complète.", seule.Texte);
        Assert.Equal(ResultatEnPhrasesTaxeFonciere.PhraseNeutre, seule.Texte);
        Assert.Null(seule.Origine);
        m.Commune.Base.Texte = "abc";
        Assert.Equal("neutre", Assert.Single(Phrases(m).Phrases).Id);
    }

    [Fact]
    public void Les_titres_et_mentions_sont_ceux_du_rapport()
    {
        Assert.Equal("Votre résultat en phrases", ResultatEnPhrasesTaxeFonciere.Titre);
        Assert.Equal("Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi.", ResultatEnPhrasesTaxeFonciere.MentionLegale);
        Assert.Equal("ImpotSource simule, il ne conseille pas.", ResultatEnPhrasesTaxeFonciere.MentionNeConseillePas);
        Assert.Equal("Propriétés non bâties et taxe d'habitation sur les résidences secondaires : non prises en compte.", ResultatEnPhrasesTaxeFonciere.MentionHorsPerimetre);
        Assert.Equal(ResultatEnPhrasesTaxeFonciere.MentionHorsPerimetre, OutilsTaxeFonciere.Nouveau().MentionHorsPerimetre);
    }

    [Fact]
    public void Chaque_montant_cite_est_egal_a_la_ligne_du_resultat_dont_il_vient_et_la_phrase_porte_sa_ligne_d_origine()
    {
        var avecOrigine = 0;
        foreach (var m in Corpus().Where(m => m.EstCalcule))
        {
            var r = m.Resultat!;
            foreach (var phrase in Phrases(m).Phrases)
            {
                var origine = phrase.Origine;
                if (origine is null)
                {
                    Assert.DoesNotContain(phrase.Id, new[] { "F1", "F2", "F2b", "F3", "F4", "F5", "F4b", "F7b-ecart" });
                    continue;
                }

                avecOrigine++;
                var estEcart = phrase.Id == "F7b-ecart";
                var attendu = origine.Code switch
                {
                    "tf.total-avant-dispositifs" => r.TotalAvantDispositifs,
                    var c when r.Dispositifs.Any(d => d.Code == c) => r.Dispositifs.Single(d => d.Code == c).Montant,
                    var c => estEcart ? r.Ligne(c).Ecart!.Value : r.Ligne(c).Recalcul,
                };
                Assert.Equal(attendu, origine.Valeur);
                Assert.Equal(Formats.Euros(estEcart ? Math.Abs(attendu) : attendu), origine.Affichage);
                if (phrase.Id is not ("F4b" or "F5"))
                {
                    Assert.Contains(origine.Affichage, phrase.Texte, StringComparison.Ordinal);
                }

                Assert.False(string.IsNullOrWhiteSpace(origine.Libelle));
            }
        }

        Assert.True(avecOrigine > 100, "Le corpus est trop court : " + avecOrigine);
    }

    [Fact]
    public void Les_phrases_a_montant_portent_la_ligne_de_trace_de_meme_code_et_de_meme_montant()
    {
        var (m, _) = OutilsParcoursTf.FoyerA275();
        var phrases = Phrases(m).Phrases;
        foreach (var id in new[] { "F1", "F2", "F3", "F4", "F4b" })
        {
            var phrase = phrases.Single(p => p.Id == id);
            Assert.NotNull(phrase.Trace);
            Assert.Equal(phrase.Origine!.Code, phrase.Trace!.Code);
            Assert.Equal(phrase.Origine.Valeur, phrase.Trace.MontantBrut);
            Assert.Contains(phrase.Trace, m.Trace);
        }

        Assert.Equal("tf.total", phrases.Single(p => p.Id == "F1").Origine!.Code);
        Assert.Equal("tf.a-payer", phrases.Single(p => p.Id == "F2").Origine!.Code);
        Assert.Equal("tf.total-avant-dispositifs", phrases.Single(p => p.Id == "F3").Origine!.Code);
        Assert.Equal("tf.dispositif.1391-i", phrases.Single(p => p.Id == "F4").Origine!.Code);
        Assert.Equal("tf.exoneration", phrases.Single(p => p.Id == "F4b").Origine!.Code);
        Assert.StartsWith("Total", phrases.Single(p => p.Id == "F1").TexteOrigine, StringComparison.Ordinal);
        Assert.Contains("tf.total", string.Concat(phrases.Single(p => p.Id == "F1").Trace!.Code), StringComparison.Ordinal);
    }

    [Fact]
    public void Les_phrases_sans_montant_n_ont_ni_origine_ni_trace_sauf_F4b_qui_porte_la_ligne_d_allegement()
    {
        var (m, _) = OutilsParcoursTf.FoyerA275();
        var phrases = Phrases(m).Phrases;
        foreach (var id in new[] { "F7b", "F9" })
        {
            Assert.Null(phrases.Single(p => p.Id == id).Origine);
        }

        Assert.All(phrases.Where(p => p.Origine is null), p => Assert.Null(p.Trace));
        Assert.Equal(string.Empty, phrases.Single(p => p.Id == "F9").TexteOrigine);
    }

    [Fact]
    public void Les_libelles_des_lignes_sont_propres_au_parcours_et_sans_sigle_seul()
    {
        using var doc = OutilsTaxeFonciere.Golden("tf-A2");
        var m = OutilsTaxeFonciere.Saisir(doc.RootElement.GetProperty("Entrees"));
        m.Epci.Cotisation.Texte = "269";
        m.Syndicat.Cotisation.Texte = "52";
        m.Tse.Cotisation.Texte = "8";
        m.Gemapi.Cotisation.Texte = "12";
        m.TaxeIdf.Cotisation.Texte = "22";
        m.Teom.CotisationAvis.Texte = "197";
        m.FraisTfpbEtGemapi.Texte = "39";
        m.FraisSyndicatsEtTaxeIdf.Texte = "7";
        m.FraisTse.Texte = "2";
        m.FraisTeom.Texte = "17";
        var ecarts = Phrases(m).Phrases.Where(p => p.Id == "F7b-ecart").Select(p => p.Texte).ToArray();
        Assert.Equal(
            [
                "Écart de " + E1 + " sur la ligne Commune.",
                "Écart de " + E1 + " sur la ligne Intercommunalité.",
                "Écart de " + E1 + " sur la ligne Syndicat de communes.",
                "Écart de " + E1 + " sur la ligne Taxe spéciale d'équipement.",
                "Écart de " + E1 + " sur la ligne Taxe pour les milieux aquatiques et les inondations.",
                "Écart de " + E1 + " sur la ligne Taxe de la région Île-de-France.",
                "Écart de " + E1 + " sur la ligne Taxe des ordures ménagères.",
                "Écart de " + E1 + " sur la ligne Frais de gestion (commune, intercommunalité et taxe pour les milieux aquatiques).",
                "Écart de " + E1 + " sur la ligne Frais de gestion (syndicats et taxe de la région Île-de-France).",
                "Écart de " + E1 + " sur la ligne Frais de gestion (taxe spéciale d'équipement).",
                "Écart de " + E1 + " sur la ligne Frais de gestion (taxe des ordures ménagères).",
                "Écart de " + E1 + " sur la ligne Total.",
                "Écart de " + E1 + " sur la ligne Montant à payer.",
            ],
            ecarts);
    }

    [Fact]
    public void Le_bloc_suit_le_module_notifie_les_phrases_et_porte_le_titre_et_les_mentions()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        var bloc = new BlocPhrasesTaxeFonciere(m);
        var notifications = new List<string>();
        bloc.PropertyChanged += (_, e) => notifications.Add(e.PropertyName ?? string.Empty);
        Assert.False(bloc.EstCalcule);
        Assert.Equal("neutre", Assert.Single(bloc.Phrases).Id);
        OutilsTaxeFonciere.Remplir(m);
        Assert.True(bloc.EstCalcule);
        Assert.Equal("F1", bloc.Phrases[0].Id);
        Assert.Contains(nameof(BlocPhrasesTaxeFonciere.Phrases), notifications);
        Assert.Equal("Votre résultat en phrases", bloc.Titre);
        Assert.Equal(ResultatEnPhrasesTaxeFonciere.MentionLegale, bloc.MentionLegale);
        Assert.Equal(ResultatEnPhrasesTaxeFonciere.MentionNeConseillePas, bloc.MentionNeConseillePas);
        Assert.Equal(ResultatEnPhrasesTaxeFonciere.MentionHorsPerimetre, bloc.MentionHorsPerimetre);
    }
}
