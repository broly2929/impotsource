using System.Text;
using System.Text.Json;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Import de l'avis de taxe foncière dans le module Taxe foncière (J38, étape 2, D57) : le module est la cible du descripteur <c>avis-taxe-fonciere-2026</c> ; l'import complète le foyer ouvert (aucune création),
/// confirme chaque remplacement, pose la marque « importé, à vérifier » (jamais enregistrée) et compare les montants lus au recalcul du module sur une copie. PDF fictifs générés en mémoire (montants inventés).
/// </summary>
public class ImportAvisTaxeFonciereTests
{
    private const string CheminPdf = "/memoire/Telechargements/avis.pdf";
    private const string Marque = "importé, à vérifier";

    private const string IntituleImpot = "Montant de votre impôt comparé au recalcul du module";
    private const string IntituleAPayer = "Montant à payer comparé au recalcul du module";
    private const string IntituleFrais = "Total des frais de gestion comparé au recalcul du module";

    private sealed class Banc
    {
        public Banc()
        {
            Vm = new MainViewModel(Outils.Parametres);
            Coquille = new Coquille(Vm);
            Tf = Coquille.Modules.OfType<ModuleTaxeFonciere>().Single();
            Document = Coquille.AttacherDocument(Stockage, new CompteSimule("alice"), Dialogues);
        }

        public MainViewModel Vm { get; }

        public Coquille Coquille { get; }

        public ModuleTaxeFonciere Tf { get; }

        public StockageMemoire Stockage { get; } = new();

        public DialoguesScriptes Dialogues { get; } = new();

        public DocumentFoyer Document { get; }

        public Banc Preparer(byte[] pdf, Action<RelectureImport>? geste = null, bool appliquer = true)
        {
            Stockage.Fichiers[CheminPdf] = pdf;
            Dialogues.FichiersPdf.Enqueue(CheminPdf);
            Dialogues.Relectures.Enqueue(appliquer);
            Dialogues.ActionRelecture = geste;
            return this;
        }

        public Task<bool> Importer() => Tf.ImporterAvisAsync();

        public RelectureImport Relecture => Assert.Single(Dialogues.RelecturesRecues);
    }

    /// <summary>
    /// Avis fictif cohérent (foyer fictif du golden de l'import) : revenu net 3 500, six colonnes servies. Cotisations 992 + 51 + 268 + 7 + 196 + 11 = 1 525, frais 38 + 4 + 1 + 16 = 59, total 1 584 (calcul du golden,
    /// vérifié par un second calcul indépendant).
    /// </summary>
    internal static AvisTaxeFonciereFictif AvisCoherent()
    {
        var avis = new AvisTaxeFonciereFictif
        {
            Taux2025 = ["27,80", "1,40", "7,50", "0,20", "5,40", "0,30", ""],
            Taux2026 = ["28,34", "1,47", "7,65", "0,21", "5,60", "0,31", ""],
            Cotisation2025 = ["980", "50", "262", "7", "189", "10", "1 498"],
            Cotisation2026 = ["992", "51", "268", "7", "196", "11", "1 525"],
            Variation = ["+1,2", "+2,0", "+2,3", "0,0", "+3,7", "+10,0", "+1,8"],
            Frais = "59",
            MontantImpot = "1 584",
            MontantAPayer = "1 584,00 €",
        };
        avis.Biens[0].Base = ["3 500", "3 500", "3 500", "3 500", "3 500", "3 500", ""];
        avis.Biens[0].Cotisation = ["992", "51", "268", "7", "196", "11", "1 525"];
        return avis;
    }

    /// <summary>Avis cohérent dont la base de l'intercommunalité diffère des autres (3 000 au lieu de 3 500) : aucun revenu net n'en est proposé (D73 partie 3, bases inégales).</summary>
    private static AvisTaxeFonciereFictif AvisBasesInegales()
    {
        var avis = AvisCoherent();
        avis.Biens[0].Base = ["3 500", "3 500", "3 000", "3 500", "3 500", "3 500", ""];
        return avis;
    }

    private static string Serialise(Banc b) => System.Convert.ToHexString(ContenuFoyer.Serialiser(b.Vm.Formulaire, b.Vm.SectionsFichier));

    private static string Texte(Banc b) => Encoding.UTF8.GetString(ContenuFoyer.Serialiser(b.Vm.Formulaire, b.Vm.SectionsFichier));

    private static LigneRelecture Ligne(RelectureImport r, string poste) => r.Lignes.Single(l => l.PosteId == poste);

    private static LigneControle Controle(RelectureImport r, string intitule) => Assert.Single(r.Controles, c => c.Intitule == intitule);

    /// <summary>Saisie à la main des valeurs de l'avis cohérent (mêmes textes que l'import).</summary>
    private static void SaisirALaMain(ModuleTaxeFonciere m, bool teom = true, string total = "1584", string aPayer = "1584")
    {
        using (m.GrouperModifications())
        {
            var colonnes = new (LigneCollectiviteSaisie Ligne, string Taux, string Cotisation)[]
            {
                (m.Commune, "28,34", "992"), (m.Syndicat, "1,47", "51"), (m.Epci, "7,65", "268"), (m.Tse, "0,21", "7"), (m.Gemapi, "0,31", "11"),
            };
            foreach (var (ligne, taux, cotisation) in colonnes)
            {
                ligne.Base.Texte = "3500";
                ligne.Taux.Texte = taux;
                ligne.Cotisation.Texte = cotisation;
            }

            if (teom)
            {
                m.Teom.Taux.Texte = "5,60";
                m.Teom.BaseAvis.Texte = "3500";
                m.Teom.CotisationAvis.Texte = "196";
            }

            m.TotalAvis.Texte = total;
            m.MontantAPayerAvis.Texte = aPayer;
        }
    }

    // --- Valeurs écrites -----------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Un_avis_simple_ecrit_commune_intercommunalite_gemapi_total_et_montant_a_payer_avec_la_marque_et_rien_d_autre()
    {
        var b = new Banc();
        b.Preparer(new AvisTaxeFonciereFictif().Pdf());

        Assert.True(await b.Importer());

        var m = b.Tf;
        Assert.Equal(["1250", "23,45", "293"], new[] { m.Commune.Base.Texte, m.Commune.Taux.Texte, m.Commune.Cotisation.Texte });
        Assert.Equal(["1250", "11,10", "139"], new[] { m.Epci.Base.Texte, m.Epci.Taux.Texte, m.Epci.Cotisation.Texte });
        Assert.Equal(["1250", "0,80", "10"], new[] { m.Gemapi.Base.Texte, m.Gemapi.Taux.Texte, m.Gemapi.Cotisation.Texte });
        Assert.Equal("478", m.TotalAvis.Texte);
        Assert.Equal("478", m.MontantAPayerAvis.Texte);
        var ecrits = new[] { m.Commune.Base, m.Commune.Taux, m.Commune.Cotisation, m.Epci.Base, m.Epci.Taux, m.Epci.Cotisation, m.Gemapi.Base, m.Gemapi.Taux, m.Gemapi.Cotisation, m.TotalAvis, m.MontantAPayerAvis };
        Assert.All(ecrits, c =>
        {
            Assert.True(c.AVerifier, c.Libelle);
            Assert.Equal(Marque, c.LibelleAVerifier);
        });
        Assert.All(m.Champs.Except(ecrits), c =>
        {
            Assert.True(c.EstVide, c.Libelle);
            Assert.False(c.AVerifier, c.Libelle);
        });
        Assert.True(b.Document.Modifie);
        Assert.Null(b.Document.DerniereErreurImport);
    }

    [Fact]
    public async Task Un_avis_avec_ordures_menageres_ecrit_le_taux_la_base_lue_et_la_cotisation_lue_de_la_TEOM_sans_la_part_incitative()
    {
        var avis = new AvisTaxeFonciereFictif
        {
            Taux2026 = ["23,45", "", "11,10", "", "8,50", "0,80", ""],
            Cotisation2026 = ["293", "", "139", "", "106", "10", "548"],
            MontantImpot = "584",
            MontantAPayer = "584,00 €",
        };
        avis.Biens[0].Base = ["1 250", "", "1 250", "", "1 250", "1 250", ""];
        avis.Biens[0].Cotisation = ["293", "", "139", "", "106", "10", "548"];
        var b = new Banc();
        b.Preparer(avis.Pdf());

        Assert.True(await b.Importer());

        Assert.Equal("8,50", b.Tf.Teom.Taux.Texte);
        Assert.Equal("1250", b.Tf.Teom.BaseAvis.Texte);
        Assert.Equal("106", b.Tf.Teom.CotisationAvis.Texte);
        Assert.True(b.Tf.Teom.PartIncitative.EstVide);
        Assert.False(b.Tf.Teom.CinqPremieresAnnees.Coche);
        Assert.Equal("584", b.Tf.TotalAvis.Texte);
    }

    [Fact]
    public async Task L_import_ne_touche_jamais_les_frais_la_part_incitative_la_taxe_d_Ile_de_France_ni_la_situation_et_complete_le_foyer_ouvert()
    {
        var b = new Banc();
        var m = b.Tf;
        using (m.GrouperModifications())
        {
            m.RevenuNet.Texte = "3500";
            m.FraisTfpbEtGemapi.Texte = "40";
            m.FraisSyndicatsEtTaxeIdf.Texte = "5";
            m.FraisTse.Texte = "1";
            m.FraisTeom.Texte = "16";
            m.Teom.PartIncitative.Texte = "12";
            m.Teom.CinqPremieresAnnees.Coche = true;
            m.TaxeIdf.Base.Texte = "3500";
            m.TaxeIdf.Taux.Texte = "0,59";
            m.TaxeIdf.Cotisation.Texte = "21";
            m.Situation.DateNaissance.Texte = "10/05/1949";
            m.Situation.Rfr.Texte = "20000";
            m.Situation.Parts.Texte = "2";
            m.Situation.QuotePart.Texte = "50";
            m.Situation.AspaOuAsi.Coche = true;
            m.Situation.MaintienOrigine.Valeur = "art1391";
            m.Situation.MaintienAnnee.Texte = "2025";
        }

        var avant = m.EcrireSection()!.ToJsonString();
        b.Preparer(AvisCoherent().Pdf());

        Assert.True(await b.Importer());

        // Depuis J54 (étape 3, D73 partie 3) le revenu net peut être proposé d'après les bases : ici il vaut déjà 3 500, la valeur proposée : ni remplacé, ni marqué.
        Assert.Equal("3500", m.RevenuNet.Texte);
        Assert.Equal(["40", "5", "1", "16"], new[] { m.FraisTfpbEtGemapi.Texte, m.FraisSyndicatsEtTaxeIdf.Texte, m.FraisTse.Texte, m.FraisTeom.Texte });
        Assert.Equal("12", m.Teom.PartIncitative.Texte);
        Assert.True(m.Teom.CinqPremieresAnnees.Coche);
        Assert.Equal(["3500", "0,59", "21"], new[] { m.TaxeIdf.Base.Texte, m.TaxeIdf.Taux.Texte, m.TaxeIdf.Cotisation.Texte });
        Assert.Equal(["10/05/1949", "20000", "2", "50"], new[] { m.Situation.DateNaissance.Texte, m.Situation.Rfr.Texte, m.Situation.Parts.Texte, m.Situation.QuotePart.Texte });
        Assert.True(m.Situation.AspaOuAsi.Coche);
        Assert.Equal("art1391", m.Situation.MaintienOrigine.Valeur);
        Assert.Equal("2025", m.Situation.MaintienAnnee.Texte);
        Assert.All(new[] { m.RevenuNet, m.FraisTfpbEtGemapi, m.FraisSyndicatsEtTaxeIdf, m.FraisTse, m.FraisTeom, m.Teom.PartIncitative, m.TaxeIdf.Base, m.Situation.Rfr, m.Situation.Parts, m.Situation.DateNaissance }, c => Assert.False(c.AVerifier));
        // Le module complété contient bien les valeurs de l'avis, et le foyer ouvert reste le même (aucun chemin, aucun nouveau foyer).
        Assert.Equal("992", m.Commune.Cotisation.Texte);
        Assert.Null(b.Document.CheminCourant);
        Assert.NotEqual(avant, m.EcrireSection()!.ToJsonString());
    }

    // --- Refus : rien n'est écrit ------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Un_avis_a_plusieurs_biens_est_refuse_par_la_phrase_de_renvoi_sans_ouvrir_la_relecture_et_rien_n_est_ecrit()
    {
        var b = new Banc();
        var avis = new AvisTaxeFonciereFictif();
        avis.Biens.Add(new AvisTaxeFonciereFictif.Bien());
        var avant = Serialise(b);
        var modifie = b.Document.Modifie;
        b.Preparer(avis.Pdf());

        Assert.False(await b.Importer());

        const string phrase = "Cet avis porte plusieurs biens : saisissez-les à la main dans le module Taxe foncière ; rien n'est réparti entre eux et aucun nombre n'a été importé.";
        Assert.Equal(phrase, Assert.Single(b.Dialogues.Erreurs));
        Assert.Equal(MotifImport.PlusieursBiens, b.Document.DerniereErreurImport!.Motif);
        Assert.Empty(b.Dialogues.RelecturesRecues);
        Assert.Equal(avant, Serialise(b));
        Assert.Equal(modifie, b.Document.Modifie);
        Assert.True(b.Tf.EstVide);
    }

    [Fact]
    public async Task Un_avis_d_un_autre_millesime_est_refuse_en_citant_l_annee_lue_et_l_annee_attendue_et_rien_n_est_ecrit()
    {
        var b = new Banc();
        var avant = Serialise(b);
        b.Preparer(new AvisTaxeFonciereFictif { Annee = "2025" }.Pdf());

        Assert.False(await b.Importer());

        Assert.Equal("Cet avis est de l'année 2025 : seul l'avis de taxe foncière 2026 est accepté, aucun nombre n'a été lu.", Assert.Single(b.Dialogues.Erreurs));
        Assert.Equal(MotifImport.MillesimeDifferent, b.Document.DerniereErreurImport!.Motif);
        Assert.Empty(b.Dialogues.RelecturesRecues);
        Assert.Equal(avant, Serialise(b));
    }

    [Fact]
    public async Task Un_autre_document_est_refuse_par_une_phrase_claire_sans_lecture_de_nombres_et_rien_n_est_ecrit()
    {
        var b = new Banc();
        var avant = Serialise(b);
        // J54 (D73) : un document d'un autre type connu (liasse, déclaration…) est refusé en nommant son bouton (RefusNommesParBoutonTests) ; un PDF inconnu garde cette phrase.
        b.Preparer(PdfDeTest.Creer(["Texte quelconque", "sans aucun repère connu"]));

        Assert.False(await b.Importer());

        Assert.Equal("Ce document n'est pas un avis de taxe foncière 2026 (propriétés bâties) : aucun nombre n'a été lu.", Assert.Single(b.Dialogues.Erreurs));
        Assert.Equal(MotifImport.DocumentNonReconnu, b.Document.DerniereErreurImport!.Motif);
        Assert.Empty(b.Dialogues.RelecturesRecues);
        Assert.Equal(avant, Serialise(b));
    }

    // --- Confirmation de chaque remplacement ----------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Un_champ_vide_est_ecrit_directement_sans_confirmation()
    {
        var b = new Banc();
        b.Preparer(new AvisTaxeFonciereFictif().Pdf());

        Assert.True(await b.Importer());

        Assert.Empty(b.Dialogues.RemplacementsPresentes);
        Assert.Equal("1250", b.Tf.Commune.Base.Texte);
    }

    [Fact]
    public async Task Chaque_champ_deja_rempli_et_different_est_confirme_avec_l_ancienne_et_la_nouvelle_valeur_un_refus_n_ecrit_pas_ce_champ_seulement()
    {
        var b = new Banc();
        b.Tf.Commune.Base.Texte = "1000";
        b.Tf.Commune.Taux.Texte = "20";
        b.Tf.Commune.Cotisation.Texte = "293";
        b.Dialogues.ConfirmationsRemplacement.Enqueue(true);
        b.Dialogues.ConfirmationsRemplacement.Enqueue(false);
        b.Preparer(new AvisTaxeFonciereFictif().Pdf());

        Assert.True(await b.Importer());

        // Deux champs remplis et différents : deux confirmations, dans l'ordre du descripteur (taux puis base) ; « Oui » écrit le taux, « Non » laisse la base.
        Assert.Equal([("Commune : taux (%)", "20", "23,45"), ("Commune : base nette", "1000", "1250")], b.Dialogues.RemplacementsPresentes.ToArray());
        Assert.Equal("23,45", b.Tf.Commune.Taux.Texte);
        Assert.True(b.Tf.Commune.Taux.AVerifier);
        Assert.Equal("1000", b.Tf.Commune.Base.Texte);
        Assert.False(b.Tf.Commune.Base.AVerifier);
        // La cotisation identique n'est ni confirmée ni marquée.
        Assert.Equal("293", b.Tf.Commune.Cotisation.Texte);
        Assert.False(b.Tf.Commune.Cotisation.AVerifier);
        Assert.Equal("1250", b.Tf.Epci.Base.Texte);
        Assert.True(b.Tf.Epci.Base.AVerifier);
        Assert.Empty(b.Dialogues.ConfirmationsRemplacement);
    }

    [Fact]
    public async Task La_confirmation_est_posee_avant_toute_ecriture_et_l_ordre_est_celui_du_descripteur()
    {
        var b = new Banc();
        b.Tf.Commune.Taux.Texte = "20";
        b.Tf.Commune.Base.Texte = "1000";
        var etatPendantLaQuestion = new List<string>();
        b.Dialogues.ActionRemplacement = () => etatPendantLaQuestion.Add(b.Tf.Epci.Base.Texte + "|" + b.Tf.Commune.Taux.Texte);
        b.Dialogues.ConfirmationsRemplacement.Enqueue(true);
        b.Dialogues.ConfirmationsRemplacement.Enqueue(true);
        b.Preparer(new AvisTaxeFonciereFictif().Pdf());

        Assert.True(await b.Importer());

        Assert.Equal(["Commune : taux (%)", "Commune : base nette"], b.Dialogues.RemplacementsPresentes.Select(r => r.Champ).ToArray());
        Assert.All(etatPendantLaQuestion, e => Assert.Equal("|20", e));
        Assert.Equal("23,45", b.Tf.Commune.Taux.Texte);
        Assert.Equal("1250", b.Tf.Commune.Base.Texte);
    }

    [Fact]
    public async Task Une_valeur_deja_presente_est_ni_confirmee_ni_marquee_meme_ecrite_autrement_0_8_et_0_80()
    {
        var b = new Banc();
        b.Tf.Gemapi.Taux.Texte = "0,8";
        b.Tf.Commune.Base.Texte = "1 250";
        b.Preparer(new AvisTaxeFonciereFictif().Pdf());

        Assert.True(await b.Importer());

        Assert.Empty(b.Dialogues.RemplacementsPresentes);
        Assert.Equal("0,8", b.Tf.Gemapi.Taux.Texte);
        Assert.Equal("1 250", b.Tf.Commune.Base.Texte);
        Assert.False(b.Tf.Gemapi.Taux.AVerifier);
        Assert.False(b.Tf.Commune.Base.AVerifier);
        Assert.True(b.Tf.Commune.Taux.AVerifier);
    }

    [Fact]
    public async Task Annuler_n_ecrit_rien_et_ne_change_ni_le_fichier_ni_l_indicateur_modifie()
    {
        var b = new Banc();
        b.Tf.RevenuNet.Texte = "3500";
        var avant = Serialise(b);
        var modifie = b.Document.Modifie;
        b.Preparer(new AvisTaxeFonciereFictif().Pdf(), appliquer: false);

        Assert.False(await b.Importer());

        // La relecture a bien été présentée, avec des lignes cochées qui auraient été écrites : l'annulation seule les écarte.
        Assert.Contains(b.Relecture.Lignes, l => l.Retenir);
        Assert.Equal(avant, Serialise(b));
        Assert.Equal(modifie, b.Document.Modifie);
        Assert.Empty(b.Dialogues.RemplacementsPresentes);
        Assert.All(b.Tf.Champs, c => Assert.False(c.AVerifier));
    }

    [Fact]
    public async Task Une_ligne_decochee_n_est_pas_ecrite_et_une_valeur_modifiee_dans_la_relecture_est_celle_qui_est_ecrite()
    {
        var b = new Banc();
        b.Preparer(new AvisTaxeFonciereFictif().Pdf(), r =>
        {
            Ligne(r, "gemapi-cotisation").Retenir = false;
            Ligne(r, "commune-base").Valeur = "1300";
        });

        Assert.True(await b.Importer());

        Assert.True(b.Tf.Gemapi.Cotisation.EstVide);
        Assert.Equal("1300", b.Tf.Commune.Base.Texte);
        Assert.True(b.Tf.Gemapi.Base.AVerifier);
    }

    // --- Marque « importé, à vérifier » ------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_marque_est_levee_a_la_premiere_modification_du_champ_et_pas_pour_les_autres()
    {
        var b = new Banc();
        b.Preparer(new AvisTaxeFonciereFictif().Pdf());
        await b.Importer();
        var notifies = new List<string>();
        b.Tf.Commune.Base.PropertyChanged += (_, e) => notifies.Add(e.PropertyName ?? string.Empty);
        Assert.True(b.Tf.Commune.Base.AVerifier);

        b.Tf.Commune.Base.Texte = "1251";

        Assert.False(b.Tf.Commune.Base.AVerifier);
        Assert.Equal(string.Empty, b.Tf.Commune.Base.LibelleAVerifier);
        Assert.Contains(nameof(ChampTaxeFonciere.AVerifier), notifies);
        Assert.Contains(nameof(ChampTaxeFonciere.LibelleAVerifier), notifies);
        Assert.True(b.Tf.Commune.Taux.AVerifier);
        Assert.True(b.Tf.TotalAvis.AVerifier);
    }

    [Fact]
    public async Task La_marque_est_levee_au_chargement_d_un_fichier_et_n_est_jamais_enregistree()
    {
        var b = new Banc();
        b.Preparer(new AvisTaxeFonciereFictif().Pdf());
        await b.Importer();
        Assert.True(b.Tf.Commune.Base.AVerifier);

        var texte = Texte(b);
        Assert.DoesNotContain("importé", texte, StringComparison.Ordinal);
        Assert.DoesNotContain("érifier", texte, StringComparison.Ordinal);
        using var section = JsonDocument.Parse(b.Tf.EcrireSection()!.ToJsonString());
        b.Tf.ChargerSection(section.RootElement);

        Assert.Equal("1250", b.Tf.Commune.Base.Texte);
        Assert.All(b.Tf.Champs, c => Assert.False(c.AVerifier, c.Libelle));
    }

    [Fact]
    public async Task La_marque_est_visible_dans_le_parcours_par_questions_et_levee_quand_la_reponse_est_modifiee()
    {
        var b = new Banc();
        b.Preparer(new AvisTaxeFonciereFictif().Pdf());
        var base1 = b.Tf.Parcours.Questions.First(q => q.Codes.SequenceEqual(new[] { "commune.base" }));
        var taux = b.Tf.Parcours.Questions.First(q => q.Codes.SequenceEqual(new[] { "commune.taux" }));
        var revenu = b.Tf.Parcours.Questions.First(q => q.Codes.SequenceEqual(new[] { "revenu-net" }));
        var notifies = new List<string>();
        ((System.ComponentModel.INotifyPropertyChanged)base1).PropertyChanged += (_, e) => notifies.Add(e.PropertyName ?? string.Empty);
        Assert.False(base1.AVerifier);

        Assert.True(await b.Importer());

        Assert.True(base1.AVerifier);
        Assert.Equal(Marque, base1.LibelleAVerifier);
        Assert.Equal(b.Tf.Commune.Base.LibelleAVerifier, base1.LibelleAVerifier);
        Assert.Contains(nameof(ImpotSource.Presentation.Parcours.Question.AVerifier), notifies);
        Assert.True(taux.AVerifier);
        // Les bases de cet avis ne sont pas toutes égales : aucun revenu net n'est proposé (D73 partie 3), la question reste sans marque.
        Assert.False(revenu.AVerifier);
        Assert.Equal(string.Empty, revenu.Reponse);

        base1.Reponse = "1300";

        Assert.False(base1.AVerifier);
        Assert.False(b.Tf.Commune.Base.AVerifier);
        Assert.True(taux.AVerifier);
    }

    [Fact]
    public async Task Le_fichier_du_foyer_apres_import_est_identique_octet_pour_octet_a_la_saisie_a_la_main_des_memes_valeurs()
    {
        var importe = new Banc();
        importe.Tf.RevenuNet.Texte = "3500";
        importe.Preparer(AvisCoherent().Pdf());
        Assert.True(await importe.Importer());

        var manuel = new Banc();
        manuel.Tf.RevenuNet.Texte = "3500";
        SaisirALaMain(manuel.Tf);

        Assert.Equal(Serialise(manuel), Serialise(importe));
        Assert.Equal(manuel.Tf.EcrireSection()!.ToJsonString(), importe.Tf.EcrireSection()!.ToJsonString());
        Assert.Equal(manuel.Tf.Trace, importe.Tf.Trace);
        Assert.DoesNotContain("importé", Texte(importe), StringComparison.Ordinal);
    }

    // --- Comparaison avec le recalcul du module (sur une copie) -------------------------------------------------------------------------------------

    [Fact]
    public async Task Sans_revenu_net_saisi_ni_propose_le_recalcul_est_non_evaluable_avec_la_consigne_de_le_saisir_et_aucune_valeur_n_est_devinee()
    {
        var b = new Banc();
        b.Preparer(AvisBasesInegales().Pdf(), appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        foreach (var intitule in new[] { IntituleImpot, IntituleAPayer, IntituleFrais })
        {
            var c = Controle(r, intitule);
            Assert.Equal(EtatControle.NonEvaluable, c.Etat);
            Assert.EndsWith(" : non évaluable, saisissez le revenu net", c.Phrase.Replace("Informatif : ", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
        }

        // Ni le module ni le foyer ne sont touchés par la copie de travail.
        Assert.True(b.Tf.EstVide);
        Assert.Null(b.Tf.Resultat);
        // Le non évaluable ne rétrograde aucune ligne : le montant à payer lu reste « lu ».
        Assert.Equal(NiveauConfiance.Lu, Ligne(r, "montant-a-payer").Confiance);
    }

    [Fact]
    public async Task Avec_le_revenu_net_saisi_le_recalcul_est_evalue_et_confirme_le_total_le_montant_a_payer_et_les_frais()
    {
        var b = new Banc();
        b.Tf.RevenuNet.Texte = "3500";
        b.Preparer(AvisCoherent().Pdf(), appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        Assert.Equal(EtatControle.Reussi, Controle(r, IntituleImpot).Etat);
        Assert.Equal(EtatControle.Reussi, Controle(r, IntituleAPayer).Etat);
        var frais = Controle(r, IntituleFrais);
        Assert.Equal(EtatControle.Reussi, frais.Etat);
        Assert.StartsWith("Informatif : ", frais.Phrase, StringComparison.Ordinal);
        Assert.Equal(IntituleImpot + " : réussi", Controle(r, IntituleImpot).Phrase);
        Assert.Equal(NiveauConfiance.Lu, Ligne(r, "montant-a-payer").Confiance);
        Assert.Equal(0, r.Controles.Count(c => c.Etat == EtatControle.Ecart));
        Assert.Contains("réussis", r.ResumeControles, StringComparison.Ordinal);
        // La copie n'a rien changé au module : toujours seul le revenu net, aucun calcul d'avis.
        Assert.True(b.Tf.Commune.Base.EstVide);
        Assert.Equal(EtatCalcul.Incomplet, b.Tf.EtatCalcul);
    }

    [Fact]
    public async Task Un_ecart_est_affiche_met_le_total_et_le_montant_a_payer_a_verifier_et_n_est_jamais_enregistre()
    {
        var avis = AvisCoherent();
        avis.MontantImpot = "1 600";
        avis.MontantAPayer = "1 600,00 €";
        var b = new Banc();
        b.Tf.RevenuNet.Texte = "3500";
        b.Preparer(avis.Pdf());

        Assert.True(await b.Importer());

        var r = b.Relecture;
        var impot = Controle(r, IntituleImpot);
        Assert.Equal(EtatControle.Ecart, impot.Etat);
        Assert.Equal(IntituleImpot + " : en écart de 16 €", impot.Phrase);
        Assert.Contains($"recalcul du module {Formats.Euros(1584m)}", impot.Resultat, StringComparison.Ordinal);
        Assert.Contains($"lu sur l'avis {Formats.Euros(1600m)}", impot.Resultat, StringComparison.Ordinal);
        Assert.Equal(EtatControle.Ecart, Controle(r, IntituleAPayer).Etat);
        Assert.Contains("en écart", r.ResumeControles, StringComparison.Ordinal);
        var total = Ligne(r, "montant-impot");
        var aPayer = Ligne(r, "montant-a-payer");
        Assert.Equal(NiveauConfiance.AVerifier, total.Confiance);
        Assert.Equal(NiveauConfiance.AVerifier, aPayer.Confiance);
        Assert.Contains("recalcul du module", aPayer.Motif, StringComparison.Ordinal);
        Assert.Contains("recalcul du module", total.Motif, StringComparison.Ordinal);
        // Les lignes qui ne sont pas en cause restent « lues ».
        Assert.Equal(NiveauConfiance.Lu, Ligne(r, "commune-cotisation").Confiance);
        // La valeur lue est écrite telle quelle (rien n'est corrigé) ; l'écart n'est jamais enregistré.
        Assert.Equal("1600", b.Tf.TotalAvis.Texte);
        var texte = Texte(b);
        Assert.DoesNotContain("écart", texte, StringComparison.Ordinal);
        Assert.DoesNotContain("recalcul", texte, StringComparison.Ordinal);
        Assert.True(b.Tf.AEcart);
    }

    [Fact]
    public async Task L_ecart_d_un_euro_affiche_la_lecture_alternative_de_V132_a_titre_d_information_sans_trancher()
    {
        var avis = AvisCoherent();
        avis.MontantImpot = "1 583";
        avis.MontantAPayer = "1 583,00 €";
        var b = new Banc();
        b.Tf.RevenuNet.Texte = "3500";
        b.Preparer(avis.Pdf(), appliquer: false);

        await b.Importer();

        var impot = Controle(b.Relecture, IntituleImpot);
        Assert.Equal(EtatControle.Ecart, impot.Etat);
        Assert.Equal(IntituleImpot + " : en écart de 1 €", impot.Phrase);
        Assert.Contains("V132", impot.Resultat, StringComparison.Ordinal);
        Assert.Contains($"selon l'autre lecture, le total serait de {Formats.Euros(1583m)}", impot.Resultat, StringComparison.Ordinal);
        Assert.Contains("à titre d'information", impot.Resultat, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Le_total_des_frais_lu_est_compare_en_controle_seul_un_ecart_n_abaisse_aucune_ligne()
    {
        var avis = AvisCoherent();
        avis.Frais = "40";
        var b = new Banc();
        b.Tf.RevenuNet.Texte = "3500";
        b.Preparer(avis.Pdf(), appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        var frais = Controle(r, IntituleFrais);
        Assert.Equal(EtatControle.Ecart, frais.Etat);
        Assert.Equal("Informatif : " + IntituleFrais + " : en écart de 19 €", frais.Phrase);
        Assert.Equal(EtatControle.Reussi, Controle(r, IntituleImpot).Etat);
        Assert.Equal(NiveauConfiance.Lu, Ligne(r, "montant-a-payer").Confiance);
        Assert.Equal(NiveauConfiance.Lu, Ligne(r, "commune-base").Confiance);
        Assert.True(Ligne(r, "frais-de-gestion").EstControleSeul);
    }

    [Fact]
    public async Task Quand_le_module_refuse_le_recalcul_le_controle_est_non_evaluable_avec_le_message_du_module()
    {
        var b = new Banc();
        b.Tf.RevenuNet.Texte = "1000";
        // Bases inégales : aucun revenu net n'est proposé, le revenu net saisi (1 000) reste celui du recalcul.
        b.Preparer(AvisBasesInegales().Pdf(), appliquer: false);

        await b.Importer();

        var impot = Controle(b.Relecture, IntituleImpot);
        Assert.Equal(EtatControle.NonEvaluable, impot.Etat);
        Assert.Contains("non évaluable, le module refuse le recalcul : La base de la commune ne peut pas dépasser le revenu net de l'article 1388.", impot.Phrase, StringComparison.Ordinal);
        Assert.Equal(NiveauConfiance.Lu, Ligne(b.Relecture, "montant-a-payer").Confiance);
        Assert.Equal("1000", b.Tf.RevenuNet.Texte);
        Assert.True(b.Tf.Commune.Base.EstVide);
    }

    [Fact]
    public async Task Le_recalcul_se_fait_sur_une_copie_le_module_et_son_resultat_ne_changent_pas_pendant_la_relecture()
    {
        var b = new Banc();
        b.Tf.RevenuNet.Texte = "3500";
        b.Tf.Commune.Base.Texte = "3500";
        b.Tf.Commune.Taux.Texte = "28,34";
        var resultat = b.Tf.Resultat;
        var avant = Serialise(b);
        var geste = false;
        b.Preparer(AvisCoherent().Pdf(), r =>
        {
            geste = true;
            Assert.Same(resultat, b.Tf.Resultat);
            Assert.Equal(avant, Serialise(b));
            Assert.Equal(EtatControle.Reussi, Controle(r, IntituleImpot).Etat);
        }, appliquer: false);

        Assert.False(await b.Importer());

        Assert.True(geste, "la relecture n'a pas été présentée : les contrôles n'ont pas été vérifiés");
        Assert.Same(resultat, b.Tf.Resultat);
        Assert.Equal(avant, Serialise(b));
    }

    // --- Relecture : phrases, rappels, structure ------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_relecture_porte_le_titre_de_l_avis_sans_choix_de_cible_avec_les_rappels_les_valeurs_utiles_et_les_controles_de_seul_repliees()
    {
        var b = new Banc();
        b.Preparer(AvisCoherent().Pdf(), appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        Assert.StartsWith("Avis de taxe foncière 2026", r.Titre, StringComparison.Ordinal);
        Assert.Equal("Revenus 2025", r.MillesimeAffiche);
        Assert.Null(r.Choix);
        Assert.False(r.ADeChoix);
        Assert.True(r.ADesRappels);
        Assert.True(r.ADesControlesSeuls);
        Assert.False(r.AfficherControlesSeuls);
        // 20 postes applicables + la ligne du revenu net cadastral déduit des bases (J54, étape 3) ; 25 postes du descripteur + cette ligne.
        Assert.Equal(21, r.LignesAffichees.Count);
        Assert.Equal(26, r.Lignes.Count);
        Assert.All(r.LignesAffichees, l => Assert.False(l.EstControleSeul));
        Assert.Null(r.PhraseBlocage);
        Assert.True(r.PeutAppliquer);
        r.AfficherControlesSeuls = true;
        Assert.Equal(26, r.LignesAffichees.Count);
    }

    [Fact]
    public async Task Appliquer_grise_la_phrase_de_blocage_dit_qu_aucune_ligne_n_est_cochee()
    {
        var b = new Banc();
        var geste = false;
        b.Preparer(AvisCoherent().Pdf(), r =>
        {
            geste = true;
            foreach (var ligne in r.Lignes.Where(l => l.Retenir))
            {
                ligne.Retenir = false;
            }

            Assert.False(r.PeutAppliquer);
            Assert.Equal("Aucune ligne cochée : cochez au moins une ligne à reprendre.", r.PhraseBlocage);
            Assert.True(r.APhraseBlocage);
        }, appliquer: false);

        Assert.False(await b.Importer());
        Assert.True(geste, "la relecture n'a pas été présentée : la phrase de blocage n'a pas été vérifiée");
    }

    [Fact]
    public async Task Les_rappels_disent_que_le_revenu_net_les_frais_et_la_situation_se_saisissent_a_la_main_et_d_ou_viennent_le_RFR_et_les_parts()
    {
        var b = new Banc();
        b.Preparer(AvisCoherent().Pdf(), appliquer: false);

        await b.Importer();

        var rappels = b.Relecture.Rappels;
        Assert.Equal(4, rappels.Count);
        Assert.Contains(rappels, t => t.StartsWith("Le revenu net de l'article 1388 n'est pas lu tel quel sur l'avis", StringComparison.Ordinal) && t.Contains("jamais deviné sinon", StringComparison.Ordinal));
        Assert.Contains(rappels, t => t.StartsWith("Le total des frais de gestion n'est pas réparti", StringComparison.Ordinal) && t.Contains("saisissez les quatre frais à la main", StringComparison.Ordinal));
        Assert.Contains(rappels, t => t.Contains("données de votre situation", StringComparison.Ordinal) && t.Contains("ne sont pas importées", StringComparison.Ordinal));
        Assert.Contains(
            rappels,
            t => t == "Le revenu fiscal de référence et le nombre de parts se reprennent du module Impôt sur le revenu (bouton « Reprendre de l'impôt sur le revenu ») ou, plus tard, de l'avis d'impôt sur le revenu : ils ne sont pas lus sur l'avis de taxe foncière.");
    }

    [Fact]
    public async Task Un_degrevement_lu_ajoute_son_rappel_et_met_le_montant_a_payer_a_verifier()
    {
        var avis = AvisCoherent();
        avis.DegrevementEcf = "100";
        var b = new Banc();
        b.Preparer(avis.Pdf(), appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        Assert.Equal(5, r.Rappels.Count);
        Assert.Equal(NiveauConfiance.AVerifier, Ligne(r, "montant-a-payer").Confiance);
        Assert.Contains("dégrèvement", Ligne(r, "montant-a-payer").Motif, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Les_taxes_speciales_lues_restent_a_verifier_dans_la_relecture_du_module()
    {
        var b = new Banc();
        b.Preparer(AvisCoherent().Pdf(), appliquer: false);

        await b.Importer();

        Assert.Equal(NiveauConfiance.AVerifier, Ligne(b.Relecture, "tse-cotisation").Confiance);
        Assert.Contains("Taxes spéciales", Ligne(b.Relecture, "tse-cotisation").Motif, StringComparison.Ordinal);
        Assert.Equal(NiveauConfiance.Lu, Ligne(b.Relecture, "commune-cotisation").Confiance);
    }

    // --- Préalable : foyer ouvert ---------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Sans_foyer_ouvert_le_bouton_est_inactif_dit_pourquoi_et_aucun_selecteur_de_PDF_n_est_ouvert()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var tf = coquille.Modules.OfType<ModuleTaxeFonciere>().Single();

        Assert.False(tf.PeutImporterAvis);
        Assert.Equal("Aucun foyer ouvert : ouvrez ou créez un foyer avant d'importer un avis de taxe foncière.", tf.InfobulleImporterAvis);
        Assert.False(await tf.ImporterAvisAsync());
        Assert.True(tf.EstVide);

        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), dialogues);

        Assert.True(tf.PeutImporterAvis);
        Assert.NotEqual("Aucun foyer ouvert : ouvrez ou créez un foyer avant d'importer un avis de taxe foncière.", tf.InfobulleImporterAvis);
        Assert.Empty(dialogues.Erreurs);
    }

    [Fact]
    public async Task Avec_un_foyer_ouvert_le_selecteur_de_PDF_s_ouvre_et_annuler_le_choix_du_fichier_ne_change_rien()
    {
        var b = new Banc();
        b.Dialogues.FichiersPdf.Enqueue(null);

        Assert.False(await b.Importer());

        Assert.Equal(["pdf"], b.Dialogues.Journal);
        Assert.Empty(b.Dialogues.Erreurs);
        Assert.True(b.Tf.EstVide);
    }
}
