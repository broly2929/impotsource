using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Test de capture (J54, étape 3, diagnostic) : constat de Broly sous Windows (0.50.0) : après l'import de son avis de taxe foncière, la question du parcours « Quelle est la base de la taxe foncière de ce bien
/// (revenu net cadastral) ? » (T2, case « revenu-net », champ <c>RevenuNet</c> de la vue experte, libellé « Revenu net cadastral ») reste vide et « Champ obligatoire. ». Cause établie : la relecture lit et coche les
/// bases par colonne, mais la cible de l'import n'écrit jamais le revenu net (D57, décision 3, et étape 2 ; lecture alternative V172). PDF fictif <b>à l'image de l'empreinte anonymisée de la page 2</b> (aucun intitulé
/// de ligne ni de colonne dans la couche texte, quatrième colonne vide, colonne du total, deux blocs de rangées, variation en partie entière), montants fictifs ronds, généré en mémoire (aucun PDF versionné).
/// </summary>
public class ImportAvisTaxeFonciereBaseDuBienTests
{
    private const string Marque = "importé, à vérifier";

    /// <summary>Un seul bien, base identique dans toutes les colonnes renseignées (1 000 €), taux ronds ; quatrième emplacement (taxes spéciales) vide ; variation imprimée en partie entière sur trois colonnes.</summary>
    private static AvisTaxeFonciereSansIntituleFictif Avis()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif
        {
            Taux2025 = ["19,00", "1,00", "9,00", "", "5,00", "0,50", ""],
            Taux2026 = ["20,00", "1,00", "10,00", "", "5,00", "0,50", ""],
            Cotisation2025 = ["190", "10", "90", "", "50", "5", ""],
            Cotisation2026 = ["200", "10", "100", "", "50", "5", "365"],
            Variation = ["+5,3", "0", "+11", "", "+0,0", "0", ""],
            Frais = "14",
            MontantImpot = "379",
            MontantAPayer = "379,00 €",
        };
        avis.Biens.Clear();
        avis.Biens.Add(new AvisTaxeFonciereSansIntituleFictif.Bien
        {
            Adresse = "1 rue Fictive",
            Base = ["1 000", "1 000", "1 000", "", "1 000", "1 000", ""],
            Cotisation = ["200", "10", "100", "", "50", "5", "365"],
        });
        return avis;
    }

    [Fact]
    public async Task Temoin_les_bases_par_colonne_sont_lues_et_cochees_sur_un_avis_a_l_image_de_l_empreinte()
    {
        var b = new ImportAvisTaxeFonciereBanc();
        RelectureImport? relecture = null;
        b.Dialogues.ActionRelecture = r => relecture = r;

        Assert.True(await b.ImporterAsync(Avis().Pdf()));

        Assert.NotNull(relecture);
        foreach (var poste in new[] { "commune-base", "syndicat-base", "intercommunalite-base", "teom-base", "gemapi-base" })
        {
            var ligne = Assert.Single(relecture!.Lignes, l => l.PosteId == poste);
            Assert.Equal("1000", ligne.Valeur);
            Assert.True(ligne.Retenir, poste);
        }

        Assert.Equal("1000", b.Tf.Commune.Base.Texte);
        Assert.True(b.Tf.Commune.Base.AVerifier);
    }

    [Fact]
    public async Task Apres_import_d_un_avis_a_un_seul_bien_la_base_du_bien_demandee_par_le_parcours_est_remplie_et_a_verifier()
    {
        var b = new ImportAvisTaxeFonciereBanc();
        var question = b.Tf.Parcours.Questions.First(q => q.Codes.SequenceEqual(new[] { "revenu-net" }));

        Assert.True(await b.ImporterAsync(Avis().Pdf()));

        // Vue experte : champ « Revenu net cadastral » (RevenuNet), base commune aux colonnes de l'avis.
        Assert.Equal("1000", b.Tf.RevenuNet.Texte);
        Assert.True(b.Tf.RevenuNet.AVerifier);
        Assert.Equal(Marque, b.Tf.RevenuNet.LibelleAVerifier);
        Assert.Null(b.Tf.RevenuNet.Erreur);

        // Parcours : question T2 « Quelle est la base de la taxe foncière de ce bien (revenu net cadastral) ? ».
        Assert.True(question.Visible);
        Assert.Equal("1000", question.Reponse);
        Assert.True(question.AVerifier);
        Assert.Equal(Marque, question.LibelleAVerifier);
        Assert.Null(question.Erreur);
    }

    // --- J54 étape 3 (D73 partie 3) : poste dérivé « revenu net cadastral » ------------------------------------------------------------------------

    private const string PosteRevenuNet = "revenu-net-cadastral";

    private const string MotifCoche =
        "Revenu net proposé : toutes les bases lues sur l'avis sont égales, y compris celle de la taxe d'enlèvement des ordures ménagères, établie d'après le revenu net (CGI art. 1522). Vérifiez-le sur l'avis.";

    private const string MotifNonCoche =
        "Valeur non cochée : les bases lues sont égales, mais aucune base de la taxe d'enlèvement des ordures ménagères ne permet de le confirmer ; un abattement ou une exonération partielle appliqué à toutes les colonnes donnerait aussi des bases égales. Vérifiez le revenu net cadastral puis cochez la valeur ou saisissez-la à la main.";

    private const string MotifBasesDifferentes =
        "Revenu net non proposé : les bases de l'avis ne sont pas toutes égales. Une exonération ou un abattement propre à une collectivité (construction nouvelle, délibération) réduit la base de sa colonne, et la base des ordures ménagères peut être plafonnée : aucune base ne peut être retenue sans deviner. Le revenu net cadastral est la moitié de la valeur locative cadastrale du bien (CGI art. 1388) : saisissez-le, ou utilisez « J'ai la valeur locative cadastrale ».";

    private const string MotifBasesNulles =
        "Revenu net non proposé : toutes les bases lues valent 0 (bien exonéré pour toutes les collectivités) ; le revenu net du bien ne se lit pas sur cet avis. Saisissez-le à la main.";

    private const string DebutRappelASaisir = "Le revenu net cadastral reste à saisir : ";

    private const string IntituleImpot = "Montant de votre impôt comparé au recalcul du module";

    private static AvisTaxeFonciereSansIntituleFictif AvisSansTeom()
    {
        var avis = Avis();
        avis.Taux2025[4] = "";
        avis.Taux2026[4] = "";
        avis.Cotisation2025[4] = "";
        avis.Cotisation2026[4] = "";
        avis.Cotisation2026[6] = "315";
        avis.Variation[4] = "";
        avis.Frais = "10";
        avis.MontantImpot = "325";
        avis.MontantAPayer = "325,00 €";
        avis.Biens[0].Base[4] = "";
        avis.Biens[0].Cotisation[4] = "";
        avis.Biens[0].Cotisation[6] = "315";
        return avis;
    }

    /// <summary>Cas B de la fiche (D47) : bases 900 / 1 500 / 900 / 1 500 (commune, intercommunalité, taxes spéciales, ordures ménagères), colonnes syndicat et GEMAPI vides ; cotisations 180, 150, 4, 90 = 424 ; frais 17 ; montant 441.</summary>
    private static AvisTaxeFonciereSansIntituleFictif AvisBasesDifferentes()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif
        {
            Taux2025 = ["19,00", "", "9,00", "0,40", "6,00", "", ""],
            Taux2026 = ["20,00", "", "10,00", "0,40", "6,00", "", ""],
            Cotisation2025 = ["171", "", "135", "4", "90", "", ""],
            Cotisation2026 = ["180", "", "150", "4", "90", "", "424"],
            Variation = ["+5,3", "", "+11", "0", "+0,0", "", ""],
            Frais = "17",
            MontantImpot = "441",
            MontantAPayer = "441,00 €",
        };
        avis.Biens.Clear();
        avis.Biens.Add(new AvisTaxeFonciereSansIntituleFictif.Bien
        {
            Adresse = "1 rue Fictive",
            Base = ["900", "", "1 500", "900", "1 500", "", ""],
            Cotisation = ["180", "", "150", "4", "90", "", "424"],
        });
        return avis;
    }

    /// <summary>Cas C de la fiche (D47) : commune 5 000, intercommunalité 5 000, ordures ménagères plafonnée à 2 000 (lecture retenue).</summary>
    private static AvisTaxeFonciereSansIntituleFictif AvisTeomPlafonnee()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif
        {
            Taux2025 = ["19,00", "", "9,00", "", "6,00", "", ""],
            Taux2026 = ["20,00", "", "10,00", "", "6,00", "", ""],
            Cotisation2025 = ["950", "", "450", "", "120", "", ""],
            Cotisation2026 = ["1 000", "", "500", "", "120", "", "1 620"],
            Variation = ["+5,3", "", "+11", "", "0", "", ""],
            Frais = "55",
            MontantImpot = "1 675",
            MontantAPayer = "1 675,00 €",
        };
        avis.Biens.Clear();
        avis.Biens.Add(new AvisTaxeFonciereSansIntituleFictif.Bien
        {
            Adresse = "1 rue Fictive",
            Base = ["5 000", "", "5 000", "", "2 000", "", ""],
            Cotisation = ["1 000", "", "500", "", "120", "", "1 620"],
        });
        return avis;
    }

    private static AvisTaxeFonciereSansIntituleFictif AvisBasesNulles()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif
        {
            Taux2025 = ["19,00", "", "9,00", "", "5,00", "", ""],
            Taux2026 = ["20,00", "", "10,00", "", "5,00", "", ""],
            Cotisation2025 = ["0", "", "0", "", "0", "", ""],
            Cotisation2026 = ["0", "", "0", "", "0", "", "0"],
            Variation = ["0", "", "0", "", "0", "", ""],
            Frais = "0",
            MontantImpot = "0",
            MontantAPayer = "0,00 €",
        };
        avis.Biens.Clear();
        avis.Biens.Add(new AvisTaxeFonciereSansIntituleFictif.Bien
        {
            Adresse = "1 rue Fictive",
            Base = ["0", "", "0", "", "0", "", ""],
            Cotisation = ["0", "", "0", "", "0", "", "0"],
        });
        return avis;
    }

    private static async Task<(ImportAvisTaxeFonciereBanc Banc, RelectureImport Relecture)> RelireAsync(AvisTaxeFonciereSansIntituleFictif avis, Action<ImportAvisTaxeFonciereBanc>? avant = null, bool appliquer = false)
    {
        var b = new ImportAvisTaxeFonciereBanc();
        avant?.Invoke(b);
        RelectureImport? relecture = null;
        b.Dialogues.ActionRelecture = r => relecture = r;
        await b.ImporterAsync(avis.Pdf(), appliquer);
        Assert.NotNull(relecture);
        return (b, relecture!);
    }

    [Fact]
    public async Task Le_rappel_des_caracteres_illisibles_n_est_affiche_qu_une_fois_dans_la_relecture_de_l_avis()
    {
        var (_, relecture) = await RelireAsync(Avis());

        Assert.Single(relecture.Rappels, t => t == "Des caractères illisibles figurent sur la page 1, hors des lignes lues : ils ont été ignorés.");
        Assert.Equal(relecture.Rappels.Count, relecture.Rappels.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public async Task Toutes_les_bases_egales_avec_la_base_des_ordures_menageres_la_ligne_du_revenu_net_est_proposee_cochee_avec_son_motif()
    {
        var (b, relecture) = await RelireAsync(Avis());

        var ligne = Assert.Single(relecture.Lignes, l => l.PosteId == PosteRevenuNet);
        Assert.Equal("tf.revenuNet", ligne.Code);
        Assert.Equal("Revenu net cadastral", ligne.Champ);
        Assert.Equal("1000", ligne.Valeur);
        Assert.True(ligne.Retenir);
        Assert.Equal(NiveauConfiance.AVerifier, ligne.Confiance);
        Assert.Contains(MotifCoche, ligne.Motif, StringComparison.Ordinal);
        Assert.DoesNotContain(relecture.Rappels, t => t.StartsWith(DebutRappelASaisir, StringComparison.Ordinal));
        Assert.True(b.Tf.RevenuNet.EstVide);
    }

    [Fact]
    public async Task Le_revenu_net_propose_rend_le_comparatif_au_recalcul_evaluable_et_reussi()
    {
        var (_, relecture) = await RelireAsync(Avis());

        var impot = Assert.Single(relecture.Controles, c => c.Intitule == IntituleImpot);
        Assert.Equal(EtatControle.Reussi, impot.Etat);
    }

    [Fact]
    public async Task Un_controle_base_fois_taux_en_echec_propose_le_revenu_net_non_coche()
    {
        var avis = Avis();
        avis.Cotisation2026[0] = "250";
        avis.Biens[0].Cotisation[0] = "250";

        var (_, relecture) = await RelireAsync(avis);

        var ligne = Assert.Single(relecture.Lignes, l => l.PosteId == PosteRevenuNet);
        Assert.Equal("1000", ligne.Valeur);
        Assert.False(ligne.Retenir);
        Assert.True(ligne.PeutRetenir);
        Assert.Contains("Valeur non cochée : ", ligne.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sans_base_des_ordures_menageres_le_revenu_net_est_propose_non_coche_avec_son_motif_et_reste_vide_apres_l_import()
    {
        var b = new ImportAvisTaxeFonciereBanc();
        RelectureImport? relecture = null;
        b.Dialogues.ActionRelecture = r => relecture = r;

        Assert.True(await b.ImporterAsync(AvisSansTeom().Pdf()));

        var ligne = Assert.Single(relecture!.Lignes, l => l.PosteId == PosteRevenuNet);
        Assert.Equal("1000", ligne.Valeur);
        Assert.False(ligne.Retenir);
        Assert.True(ligne.PeutRetenir);
        Assert.Contains(MotifNonCoche, ligne.Motif, StringComparison.Ordinal);
        Assert.True(b.Tf.RevenuNet.EstVide);
        // La colonne des bases par collectivité est bien importée : seul le revenu net, non coché, reste à saisir.
        Assert.Equal("1000", b.Tf.Commune.Base.Texte);
    }

    [Fact]
    public async Task Des_bases_differentes_ne_proposent_aucun_revenu_net_la_ligne_dit_pourquoi_et_la_relecture_dit_qu_il_reste_a_saisir()
    {
        var (_, relecture) = await RelireAsync(AvisBasesDifferentes());

        var ligne = Assert.Single(relecture.Lignes, l => l.PosteId == PosteRevenuNet);
        Assert.Equal(string.Empty, ligne.Valeur);
        Assert.False(ligne.Retenir);
        Assert.False(ligne.PeutRetenir);
        Assert.Contains(MotifBasesDifferentes, ligne.Motif, StringComparison.Ordinal);
        Assert.StartsWith(DebutRappelASaisir, relecture.Rappels[0], StringComparison.Ordinal);
        Assert.Contains("Revenu net cadastral", relecture.Rappels[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Une_base_des_ordures_menageres_plafonnee_ne_propose_aucun_revenu_net()
    {
        var (_, relecture) = await RelireAsync(AvisTeomPlafonnee());

        var ligne = Assert.Single(relecture.Lignes, l => l.PosteId == PosteRevenuNet);
        Assert.Equal(string.Empty, ligne.Valeur);
        Assert.False(ligne.PeutRetenir);
        Assert.Contains(MotifBasesDifferentes, ligne.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Toutes_les_bases_a_zero_ne_proposent_aucun_revenu_net()
    {
        var (_, relecture) = await RelireAsync(AvisBasesNulles());

        var ligne = Assert.Single(relecture.Lignes, l => l.PosteId == PosteRevenuNet);
        Assert.Equal(string.Empty, ligne.Valeur);
        Assert.False(ligne.PeutRetenir);
        Assert.Contains(MotifBasesNulles, ligne.Motif, StringComparison.Ordinal);
        Assert.StartsWith(DebutRappelASaisir, relecture.Rappels[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_revenu_net_deja_saisi_n_appelle_pas_le_rappel_a_saisir_quand_rien_n_est_propose()
    {
        var (_, relecture) = await RelireAsync(AvisBasesDifferentes(), b => b.Tf.RevenuNet.Texte = "1500");

        Assert.False(Assert.Single(relecture.Lignes, l => l.PosteId == PosteRevenuNet).PeutRetenir);
        Assert.DoesNotContain(relecture.Rappels, t => t.StartsWith(DebutRappelASaisir, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Le_remplacement_d_un_revenu_net_deja_saisi_est_confirme_avant_ecriture()
    {
        var b = new ImportAvisTaxeFonciereBanc();
        b.Tf.RevenuNet.Texte = "800";
        b.Dialogues.ConfirmationsRemplacement.Enqueue(true);

        Assert.True(await b.ImporterAsync(Avis().Pdf()));

        Assert.Contains(("Revenu net cadastral", "800", "1000"), b.Dialogues.RemplacementsPresentes);
        Assert.Equal("1000", b.Tf.RevenuNet.Texte);
        Assert.True(b.Tf.RevenuNet.AVerifier);
    }

    [Fact]
    public async Task Un_refus_du_remplacement_laisse_le_revenu_net_saisi()
    {
        var b = new ImportAvisTaxeFonciereBanc();
        b.Tf.RevenuNet.Texte = "800";
        b.Dialogues.ConfirmationsRemplacement.Enqueue(false);

        await b.ImporterAsync(Avis().Pdf());

        Assert.Contains(("Revenu net cadastral", "800", "1000"), b.Dialogues.RemplacementsPresentes);
        Assert.Equal("800", b.Tf.RevenuNet.Texte);
        Assert.False(b.Tf.RevenuNet.AVerifier);
    }

    [Fact]
    public async Task Apres_l_import_si_le_revenu_net_reste_vide_le_module_le_dit_par_une_phrase_fixe()
    {
        var b = new ImportAvisTaxeFonciereBanc();
        Assert.False(b.Tf.AMessageImport);

        Assert.True(await b.ImporterAsync(AvisBasesDifferentes().Pdf()));

        Assert.True(b.Tf.AMessageImport);
        Assert.StartsWith("Le revenu net cadastral reste à saisir : ", b.Tf.MessageImport, StringComparison.Ordinal);
        Assert.Contains("Quelle est la base de la taxe foncière de ce bien (revenu net cadastral) ?", b.Tf.MessageImport, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Aucun_message_apres_l_import_quand_le_revenu_net_est_rempli_ou_quand_l_import_est_annule()
    {
        var rempli = new ImportAvisTaxeFonciereBanc();
        Assert.True(await rempli.ImporterAsync(Avis().Pdf()));
        Assert.Equal("1000", rempli.Tf.RevenuNet.Texte);
        Assert.False(rempli.Tf.AMessageImport);

        var annule = new ImportAvisTaxeFonciereBanc();
        Assert.False(await annule.ImporterAsync(AvisBasesDifferentes().Pdf(), appliquer: false));
        Assert.False(annule.Tf.AMessageImport);
    }

    [Fact]
    public async Task Le_message_est_efface_au_nouvel_import()
    {
        var b = new ImportAvisTaxeFonciereBanc();
        Assert.True(await b.ImporterAsync(AvisBasesDifferentes().Pdf()));
        Assert.True(b.Tf.AMessageImport);
        // Le second avis remplace des valeurs déjà écrites par le premier : chaque remplacement est confirmé.
        for (var i = 0; i < 30; i++)
        {
            b.Dialogues.ConfirmationsRemplacement.Enqueue(true);
        }

        Assert.True(await b.ImporterAsync(Avis().Pdf()));

        Assert.False(b.Tf.AMessageImport);
    }

    [Fact]
    public void La_question_du_revenu_net_dit_ou_lire_le_chiffre_et_qu_on_peut_importer_l_avis_par_son_indication_visible()
    {
        var b = new ImportAvisTaxeFonciereBanc();
        var question = b.Tf.Parcours.Questions.First(q => q.Codes.SequenceEqual(new[] { "revenu-net" }));

        Assert.Equal("Quelle est la base de la taxe foncière de ce bien (revenu net cadastral) ?", question.Texte);
        Assert.Equal("Sur l'avis de taxe foncière, à la deuxième page, ligne des bases : si toutes les bases sont égales, c'est en principe le revenu net cadastral. Vous pouvez aussi importer l'avis par « Importer un avis de taxe foncière (PDF)… », en haut.", question.Indication);
    }

    [Fact]
    public void L_aide_du_champ_revenu_net_est_accordee_sans_aucun_montant()
    {
        const string attendu =
            "Sur l'avis de taxe foncière, page 2, la ligne des bases donne une base par colonne. Si toutes les bases sont égales, c'est en principe le revenu net cadastral ; la colonne des ordures ménagères le suit, sauf plafonnement voté. Si elles diffèrent, une exonération ou un abattement propre à une collectivité a réduit une base : aucune n'est sûre. Le revenu net est la moitié de la valeur locative cadastrale (CGI art. 1388).";

        Assert.Contains(attendu, ImpotSource.Presentation.Modules.TaxeFonciere.AideChampsTaxeFonciere.RevenuNet, StringComparison.Ordinal);
        var b = new ImportAvisTaxeFonciereBanc();
        Assert.Contains(attendu, b.Tf.RevenuNet.Aide, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Le_message_disparait_des_que_le_revenu_net_est_saisi_a_la_main_apres_l_import()
    {
        var b = new ImportAvisTaxeFonciereBanc();
        Assert.True(await b.ImporterAsync(AvisBasesDifferentes().Pdf()));
        Assert.True(b.Tf.AMessageImport);
        var notifies = new List<string>();
        b.Tf.PropertyChanged += (_, e) => notifies.Add(e.PropertyName ?? string.Empty);

        b.Tf.RevenuNet.Texte = "1500";

        Assert.False(b.Tf.AMessageImport);
        Assert.Equal(string.Empty, b.Tf.MessageImport);
        Assert.Contains(nameof(b.Tf.AMessageImport), notifies);
    }

    [Fact]
    public async Task Le_comparatif_dit_qu_il_est_calcule_avec_le_revenu_net_propose_s_il_est_coche_a_l_ouverture()
    {
        const string phrase = "calculé avec le revenu net proposé, s'il est coché à l'ouverture";
        var (_, avecPropose) = await RelireAsync(Avis());
        var comparatifs = avecPropose.Controles.Where(c => c.Intitule.EndsWith("comparé au recalcul du module", StringComparison.Ordinal)).ToList();
        Assert.Equal(3, comparatifs.Count);
        Assert.All(comparatifs, c => Assert.Contains(phrase, c.Resultat, StringComparison.Ordinal));

        // Revenu net saisi et rien de proposé coché : le comparatif ne le dit pas.
        var (_, sansPropose) = await RelireAsync(AvisBasesDifferentes(), b => b.Tf.RevenuNet.Texte = "1500");
        Assert.All(sansPropose.Controles.Where(c => c.Intitule.EndsWith("comparé au recalcul du module", StringComparison.Ordinal)), c => Assert.DoesNotContain(phrase, c.Resultat, StringComparison.Ordinal));
    }

    [Fact]
    public void La_question_du_revenu_net_porte_son_indication_visible_sous_la_question_et_aucune_autre_question_n_en_porte()
    {
        var b = new ImportAvisTaxeFonciereBanc();
        var question = b.Tf.Parcours.Questions.First(q => q.Codes.SequenceEqual(new[] { "revenu-net" }));

        Assert.True(question.AIndication);
        Assert.Equal("Sur l'avis de taxe foncière, à la deuxième page, ligne des bases : si toutes les bases sont égales, c'est en principe le revenu net cadastral. Vous pouvez aussi importer l'avis par « Importer un avis de taxe foncière (PDF)… », en haut.", question.Indication);
        Assert.Single(b.Tf.Parcours.Questions, q => q.AIndication);
    }

    [Fact]
    public void L_aide_du_point_d_interrogation_de_la_question_ne_repete_pas_l_indication_toujours_visible_et_garde_la_definition_et_le_renvoi_a_la_vue_experte()
    {
        var b = new ImportAvisTaxeFonciereBanc();
        var question = b.Tf.Parcours.Questions.First(q => q.Codes.SequenceEqual(new[] { "revenu-net" }));

        Assert.DoesNotContain(question.Indication, question.Aide, StringComparison.Ordinal);
        Assert.DoesNotContain("deuxième page", question.Aide, StringComparison.Ordinal);
        Assert.DoesNotContain("Importer un avis de taxe foncière", question.Aide, StringComparison.Ordinal);
        Assert.Contains("valeur locative cadastrale du bien, diminuée d'une déduction", question.Aide, StringComparison.Ordinal);
        Assert.Contains("la vue experte propose une base", question.Aide, StringComparison.Ordinal);
    }
}
