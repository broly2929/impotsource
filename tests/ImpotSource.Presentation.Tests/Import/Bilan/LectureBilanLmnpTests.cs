using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Bilan;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.Lecture.BilanCabinetFictif;

namespace ImpotSource.Presentation.Tests.Import.Bilan;

/// <summary>
/// Adaptateur de lecture du bilan LMNP (J40, étape 1, D59) : la liasse 2033 et les pages de bilan et de compte de résultat d'un cabinet sont lues séparément ; quatre issues sans ambiguïté (liasse seule, liasse et cabinet,
/// cabinet seul, aucun des deux), refus ou rappel quand les pages du cabinet sont présentes mais refusées, millésime et période de la page de garde, contrôles croisés. PDF fictifs générés en mémoire (montants inventés).
/// </summary>
public sealed class LectureBilanLmnpTests
{
    private static readonly IReadOnlyList<DescripteurDocument> Descripteurs = RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.LocationMeublee).ToList();

    private static byte[] PdfLiasseEtCabinet(Action<BilanCabinetFictif>? cabinet = null, Action<LiasseFictive>? liasse = null)
    {
        var l = new LiasseFictive();
        liasse?.Invoke(l);
        var b = new BilanCabinetFictif { Liasse = l };
        cabinet?.Invoke(b);
        return b.Pdf();
    }

    private static ResultatLecture Lire(byte[] pdf) => LectureBilanLmnp.LireDocument(Extraire(pdf), Descripteurs);

    private static ResultatLecture LireCabinetSeul(Action<BilanCabinetFictif>? cabinet = null)
    {
        var b = new BilanCabinetFictif();
        cabinet?.Invoke(b);
        return Lire(b.Pdf());
    }

    private static ResultatLecture LireLiasseSeule(Action<LiasseFictive>? liasse = null)
    {
        var l = new LiasseFictive();
        liasse?.Invoke(l);
        return Lire(new BilanCabinetFictif { Liasse = l, SansPagesDuCabinet = true }.Pdf());
    }

    private static object[] Projection(DocumentLu d) => d.Valeurs.Select(v => (object)(v.PosteId, v.Valeur, v.Confiance, v.Motif, v.ChampCible)).ToArray();

    private static ControleCroise Croise(ResultatLecture r, string id) => Assert.Single(r.Document!.ControlesCroises, c => c.Id == id);

    // --- Concerne --------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void L_adaptateur_concerne_les_descripteurs_du_module_Location_meublee_liasse_et_cabinet()
    {
        Assert.True(LectureBilanLmnp.Concerne(Descripteurs));
        Assert.Equal(["bilan-cabinet-2026", "liasse-2033-2026"], Descripteurs.Select(d => d.Id).Order().ToArray());
    }

    [Fact]
    public void L_adaptateur_ne_concerne_ni_la_liasse_seule_ni_le_cabinet_seul_ni_un_autre_module()
    {
        Assert.False(LectureBilanLmnp.Concerne([]));
        Assert.False(LectureBilanLmnp.Concerne([.. Descripteurs.Where(d => d.Id.StartsWith("liasse-", StringComparison.Ordinal))]));
        Assert.False(LectureBilanLmnp.Concerne([.. Descripteurs.Where(d => d.Id.StartsWith("bilan-", StringComparison.Ordinal))]));
        Assert.False(LectureBilanLmnp.Concerne([.. RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.TaxeFonciere)]));
    }

    // --- Quatre issues ---------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Liasse_reconnue_et_cabinet_non_la_lecture_est_celle_de_la_liasse_sans_rappel_ni_controle_croise()
    {
        var pdf = new BilanCabinetFictif { Liasse = new LiasseFictive(), SansPagesDuCabinet = true }.Pdf();

        var r = Lire(pdf);

        Assert.True(r.EstReconnu, r.Message);
        var directe = MoteurLecture.Lire(Extraire(new BilanCabinetFictif { Liasse = new LiasseFictive(), SansPagesDuCabinet = true }.Pdf()), [LiasseFictive.Descripteur()]);
        Assert.Equal("liasse-2033-2026", r.Document!.Descripteur.Id);
        Assert.Equal(Projection(directe.Document!), Projection(r.Document));
        Assert.Equal(directe.Document!.Controles.Count, r.Document.Controles.Count);
        Assert.Empty(r.Document.ControlesCroises);
        Assert.Empty(r.Document.Rappels);
        Assert.Equal(PeriodeExercice.NonLue, r.Document.PeriodeCabinet);
    }

    [Fact]
    public void Liasse_et_cabinet_reconnus_le_document_est_la_liasse_et_les_valeurs_du_cabinet_sont_des_lignes_de_controle_seul()
    {
        var r = Lire(PdfLiasseEtCabinet());

        Assert.True(r.EstReconnu, r.Message);
        var document = r.Document!;
        Assert.Equal("liasse-2033-2026", document.Descripteur.Id);
        var seule = LireLiasseSeule().Document!;
        // Les valeurs de la liasse sont inchangées, dans l'ordre ; les valeurs du cabinet viennent ensuite, identifiants préfixés, jamais applicables.
        Assert.Equal(Projection(seule), Projection(document).Take(seule.Valeurs.Count).ToArray());
        var cabinet = document.Valeurs.Skip(seule.Valeurs.Count).ToList();
        Assert.Equal(13, cabinet.Count);
        Assert.All(cabinet, v =>
        {
            Assert.StartsWith("cabinet-", v.PosteId, StringComparison.Ordinal);
            Assert.Null(v.ChampCible);
            Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
        });
        Assert.Equal(7200m, cabinet.Single(v => v.PosteId == "cabinet-production-vendue-services").Valeur);
        // Chaque identifiant a son poste dans le descripteur du document (la relecture retrouve le libellé).
        Assert.All(document.Valeurs, v => Assert.Contains(document.Descripteur.Postes, p => p.Id == v.PosteId));
        Assert.All(document.Descripteur.Postes.Where(p => p.Id.StartsWith("cabinet-", StringComparison.Ordinal)), p => Assert.Null(p.ChampCible));
        Assert.Equal(PeriodeExercice.CivileDouzeMois, document.PeriodeCabinet);
        Assert.Empty(document.Rappels);
    }

    [Fact]
    public void Liasse_et_cabinet_le_controle_du_cabinet_est_repris_avec_ses_identifiants_prefixes()
    {
        var r = Lire(PdfLiasseEtCabinet());

        var controle = Assert.Single(r.Document!.Controles, c => c.Id.StartsWith("cabinet-", StringComparison.Ordinal));
        Assert.Equal("cabinet-constructions-brut-moins-amortissements", controle.Id);
        Assert.True(controle.Informatif);
        Assert.True(controle.Reussi);
        Assert.StartsWith("cabinet-", controle.Total.PosteId, StringComparison.Ordinal);
        Assert.All(controle.Termes, t => Assert.StartsWith("cabinet-", t.PosteId, StringComparison.Ordinal));
    }

    [Fact]
    public void Cabinet_seul_le_document_est_celui_du_cabinet_et_trois_valeurs_ont_un_champ_cible_depuis_l_etape_2()
    {
        var r = LireCabinetSeul();

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal("bilan-cabinet-2026", r.Document!.Descripteur.Id);
        Assert.Equal(13, r.Document.Valeurs.Count);
        Assert.All(r.Document.Valeurs, v => Assert.Equal(NiveauConfiance.AVerifier, v.Confiance));
        Assert.Equal(
            ["lmnp.cabinet.terrainBrut", "lmnp.cabinet.constructionsBrut", "lmnp.cabinet.dotationAmortissements"],
            r.Document.Valeurs.Where(v => v.ChampCible is not null).Select(v => v.ChampCible!).ToArray());
        Assert.Equal(10, r.Document.Valeurs.Count(v => v.ChampCible is null));
        Assert.Empty(r.Document.ControlesCroises);
        Assert.Equal(PeriodeExercice.CivileDouzeMois, r.Document.PeriodeCabinet);
    }

    [Fact]
    public void Aucun_des_deux_le_refus_est_une_phrase_fixe_sans_document()
    {
        var r = Lire(PdfDeTest.DeclarationStandard());

        Assert.False(r.EstReconnu);
        Assert.Null(r.Document);
        Assert.Equal(MotifImport.DocumentNonReconnu, r.Motif);
        Assert.Equal(
            "Ce PDF ne contient ni la liasse fiscale 2033 ni les pages de bilan et de compte de résultat reconnues : rien ne peut être importé. Saisissez les montants à la main.",
            r.Message);
    }

    [Fact]
    public void Des_pages_du_cabinet_incompletes_ne_valent_pas_cabinet_reconnu()
    {
        // Le bilan actif sans le compte de résultat : ni liasse ni cabinet reconnus.
        var mots = Extraire(new BilanCabinetFictif().Pdf());
        var seulementLeBilan = new ExtractionMots(mots.Mots.Where(m => m.Page == 4).ToList(), []);

        var r = LectureBilanLmnp.LireDocument(seulementLeBilan, Descripteurs);

        Assert.False(r.EstReconnu);
        Assert.Equal(LectureBilanLmnp.MessageAucunDocument, r.Message);
    }

    [Fact]
    public void Le_refus_plusieurs_formats_du_moteur_ne_se_declenche_jamais_pour_cette_paire()
    {
        var pdf = PdfLiasseEtCabinet();

        // Le moteur, lui, refuse un document que deux descripteurs reconnaissent (justification de l'adaptateur).
        var moteur = MoteurLecture.Lire(Extraire(pdf), Descripteurs);
        Assert.Equal(MotifImport.DocumentNonReconnu, moteur.Motif);
        Assert.Contains("plusieurs formats", moteur.Message, StringComparison.Ordinal);

        Assert.True(Lire(PdfLiasseEtCabinet()).EstReconnu);
    }

    // --- Pages du cabinet présentes mais refusées ---------------------------------------------------------------------------------------------

    [Fact]
    public void Liasse_reconnue_et_chiffres_du_cabinet_illisibles_la_liasse_est_lue_avec_un_rappel_sans_controle_croise()
    {
        var pdf = new BilanCabinetFictif { Liasse = new LiasseFictive(), Noms = NomsDeGlyphes.Absents }.Pdf();

        var r = Lire(pdf);

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal("liasse-2033-2026", r.Document!.Descripteur.Id);
        var rappel = Assert.Single(r.Document.Rappels);
        Assert.Equal("Les pages du cabinet n'ont pas pu être lues (chiffres écrits avec une police illisible) : aucun contrôle croisé.", rappel);
        Assert.Empty(r.Document.ControlesCroises);
        Assert.Equal(PeriodeExercice.NonLue, r.Document.PeriodeCabinet);
        Assert.DoesNotContain(r.Document.Valeurs, v => v.PosteId.StartsWith("cabinet-", StringComparison.Ordinal));
    }

    [Fact]
    public void Liasse_reconnue_et_cabinet_d_un_autre_exercice_la_liasse_est_lue_avec_un_rappel_du_millesime()
    {
        var r = Lire(PdfLiasseEtCabinet(b => { b.Cloture = "31/12/2024"; b.ClotureNMoins1 = "31/12/2023"; b.AnneeN = "2024"; b.AnneeNMoins1 = "2023"; }));

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal("liasse-2033-2026", r.Document!.Descripteur.Id);
        Assert.Equal("Les pages du cabinet n'ont pas pu être lues (exercice autre que 2025, ou date de clôture illisible) : aucun contrôle croisé.", Assert.Single(r.Document.Rappels));
        Assert.Empty(r.Document.ControlesCroises);
    }

    [Fact]
    public void Cabinet_seul_aux_chiffres_illisibles_le_refus_porte_le_motif_des_glyphes_illisibles()
    {
        var r = LireCabinetSeul(b => b.Noms = NomsDeGlyphes.Absents);

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.GlyphesIllisibles, r.Motif);
        Assert.Contains("saisissez les montants à la main", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Cabinet_seul_d_un_autre_exercice_le_refus_dit_l_annee_lue_sans_mentionner_un_formulaire()
    {
        var r = LireCabinetSeul(b => { b.Cloture = "31/12/2024"; b.ClotureNMoins1 = "31/12/2023"; b.AnneeN = "2024"; b.AnneeNMoins1 = "2023"; });

        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Equal(2024, r.AnneeLue);
        Assert.Contains("2025", r.Message, StringComparison.Ordinal);
        Assert.Contains("2024", r.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("formulaire", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_liasse_presente_mais_refusee_est_refusee_meme_si_le_cabinet_est_lisible()
    {
        // Décision de l'étape 1 (hors consigne, à confirmer) : une liasse reconnue mais refusée (ici une édition 2025 du formulaire) n'est pas écartée au profit du cabinet.
        var r = Lire(PdfLiasseEtCabinet(liasse: l => l.EditionB = "2025"));

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
    }

    [Fact]
    public void Une_liasse_en_double_n_est_jamais_remplacee_par_le_cabinet()
    {
        var b = new BilanCabinetFictif { Liasse = new LiasseFictive() };
        var elements = b.Elements();
        // La page 2033-B une seconde fois (page 21).
        elements.AddRange(new LiasseFictive().PageB().Select(x => new PdfPoliceSansUnicode.Element(x.X, x.Y, x.Texte, false, 21)));

        var r = Lire(PdfPoliceSansUnicode.Type0(new PdfPoliceSansUnicode.OptionsType0(Etendu: true), [.. elements]));

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.DocumentNonReconnu, r.Motif);
        Assert.Contains("plusieurs fois", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_liasse_sans_2033_C_n_est_jamais_remplacee_par_le_cabinet()
    {
        var mots = Extraire(PdfLiasseEtCabinet());
        var sansC = new ExtractionMots(mots.Mots.Where(m => m.Page != 20).ToList(), []);

        var r = LectureBilanLmnp.LireDocument(sansC, Descripteurs);

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.RepereIdentiteManquant, r.Motif);
        Assert.Contains("liasse-2033-2026", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_cabinet_partiel_avec_une_liasse_lue_donne_un_rappel_et_non_un_silence()
    {
        var mots = Extraire(PdfLiasseEtCabinet());
        var sansCompte = new ExtractionMots(mots.Mots.Where(m => m.Page != 7).ToList(), []);

        var r = LectureBilanLmnp.LireDocument(sansCompte, Descripteurs);

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal("liasse-2033-2026", r.Document!.Descripteur.Id);
        Assert.Equal("Les pages du cabinet n'ont pas pu être lues (pages du cabinet partielles ou en double) : aucun contrôle croisé.", Assert.Single(r.Document.Rappels));
    }

    [Fact]
    public void Un_cabinet_en_double_avec_une_liasse_lue_donne_un_rappel()
    {
        var b = new BilanCabinetFictif { Liasse = new LiasseFictive() };
        var elements = b.Elements();
        elements.AddRange(elements.Where(e => e.Page == 4).Select(e => e with { Page = 22 }).ToList());

        var r = Lire(PdfPoliceSansUnicode.Type0(new PdfPoliceSansUnicode.OptionsType0(Etendu: true), [.. elements]));

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal("liasse-2033-2026", r.Document!.Descripteur.Id);
        Assert.Contains("partielles ou en double", Assert.Single(r.Document.Rappels), StringComparison.Ordinal);
    }

    // --- Page de garde : millésime et période -------------------------------------------------------------------------------------------------------

    [Fact]
    public void Une_garde_dont_la_date_de_fin_est_d_une_autre_annee_fait_refuser_le_cabinet_sans_lecture_partielle()
    {
        var r = LireCabinetSeul(b => b.Garde = ("01/01/2024", "31/12/2024"));

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Null(r.Document);
        Assert.Equal(2024, r.AnneeLue);
    }

    [Fact]
    public void Une_garde_incoherente_avec_une_liasse_presente_donne_la_liasse_et_le_rappel_du_millesime()
    {
        var r = Lire(PdfLiasseEtCabinet(b => b.Garde = ("01/01/2024", "31/12/2024")));

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal("liasse-2033-2026", r.Document!.Descripteur.Id);
        Assert.StartsWith("Les pages du cabinet n'ont pas pu être lues (exercice autre que 2025", Assert.Single(r.Document.Rappels), StringComparison.Ordinal);
        Assert.Empty(r.Document.ControlesCroises);
    }

    [Fact]
    public void Une_garde_absente_est_acceptee_et_la_periode_n_est_pas_lue()
    {
        var r = LireCabinetSeul(b => b.Garde = null);

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal(PeriodeExercice.NonLue, r.Document!.PeriodeCabinet);
    }

    [Theory]
    [InlineData("01/01/2025", "31/12/2025", PeriodeExercice.CivileDouzeMois)]
    [InlineData("01/03/2025", "31/12/2025", PeriodeExercice.Autre)]
    [InlineData("01/01/2025", "30/11/2025", PeriodeExercice.Autre)]
    [InlineData("01/07/2024", "31/12/2025", PeriodeExercice.Autre)]
    public void La_periode_de_la_garde_dit_si_l_exercice_est_civil_de_douze_mois(string debut, string fin, PeriodeExercice attendue)
    {
        var r = LireCabinetSeul(b => b.Garde = (debut, fin));

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal(attendue, r.Document!.PeriodeCabinet);
    }

    [Theory]
    [InlineData("jj/mm/aaaa", "31/12/2025")]
    [InlineData("01/01/2025", "31/02/2025")]
    [InlineData("01/01/2025", "x")]
    [InlineData("31/12/2025", "01/01/2025")]
    public void Une_garde_aux_dates_illisibles_ou_inversees_est_acceptee_et_la_periode_n_est_pas_lue(string debut, string fin)
    {
        var r = LireCabinetSeul(b => b.Garde = (debut, fin));

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal(PeriodeExercice.NonLue, r.Document!.PeriodeCabinet);
    }

    [Fact]
    public void Deux_pages_portant_Exercice_du_rendent_la_garde_inutilisable_sans_refus()
    {
        // La page de garde est facultative : présente en plusieurs exemplaires elle n'est pas retenue ; la période n'est pas lue, même incohérente.
        var b = new BilanCabinetFictif { Garde = ("01/01/2024", "31/12/2024") };
        var elements = b.Elements();
        elements.Add(new PdfPoliceSansUnicode.Element(60, 500, "Exercice du 01/01/2025 au 31/12/2025", false, 18));

        var r = Lire(PdfPoliceSansUnicode.Type0(new PdfPoliceSansUnicode.OptionsType0(Etendu: true), [.. elements]));

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal(PeriodeExercice.NonLue, r.Document!.PeriodeCabinet);
    }

    [Fact]
    public void Deux_periodes_sur_la_meme_page_de_garde_ne_sont_pas_lues_et_aucune_n_est_choisie_au_hasard()
    {
        var b = new BilanCabinetFictif();
        var elements = b.Elements();
        elements.Add(new PdfPoliceSansUnicode.Element(60, 700, "Exercice du 01/01/2024 au 31/12/2024", false, 1));

        var r = Lire(PdfPoliceSansUnicode.Type0(new PdfPoliceSansUnicode.OptionsType0(Etendu: true), [.. elements]));

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal(PeriodeExercice.NonLue, r.Document!.PeriodeCabinet);
    }

    // --- Contrôles croisés -------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_quatre_controles_croises_reussissent_quand_le_cabinet_et_la_liasse_concordent()
    {
        var r = Lire(PdfLiasseEtCabinet());

        Assert.Equal(["resultat-310", "produits-232", "charges-264", "dotations-254"], r.Document!.ControlesCroises.Select(c => c.Id).ToArray());
        Assert.All(r.Document.ControlesCroises, c =>
        {
            Assert.Equal(EtatControleCroise.Reussi, c.Etat);
            Assert.EndsWith(": réussi", c.Phrase, StringComparison.Ordinal);
            Assert.Equal(0m, c.Ecart);
        });
    }

    [Fact]
    public void Le_resultat_du_cabinet_en_ecart_de_la_ligne_310_est_dit_en_ecart_de_n_euros_sans_toucher_la_liasse()
    {
        var r = Lire(PdfLiasseEtCabinet(b => b.Resultat = "3 000"));

        var c = Croise(r, "resultat-310");
        Assert.Equal(EtatControleCroise.Ecart, c.Etat);
        Assert.Equal(240m, c.Ecart);
        Assert.EndsWith(": en écart de 240 €", c.Phrase, StringComparison.Ordinal);
        Assert.Contains("310", c.Intitule, StringComparison.Ordinal);
        // La liasse n'est jamais rétrogradée par un contrôle croisé.
        Assert.Equal(Projection(LireLiasseSeule().Document!), Projection(r.Document!).Take(LireLiasseSeule().Document!.Valeurs.Count).ToArray());
    }

    [Theory]
    [InlineData("produits-232")]
    [InlineData("charges-264")]
    [InlineData("dotations-254")]
    public void Un_ecart_sur_un_controle_en_principe_dit_qu_un_classement_different_peut_l_expliquer(string id)
    {
        var r = Lire(PdfLiasseEtCabinet(b =>
        {
            b.TotalProduits = "7 500";
            b.TotalCharges = "3 500";
            b.Dotations = "1 500";
        }));

        var c = Croise(r, id);
        Assert.Equal(EtatControleCroise.Ecart, c.Etat);
        Assert.Contains("en écart de ", c.Phrase, StringComparison.Ordinal);
        Assert.Contains("un classement différent des comptes peut l'expliquer", c.Phrase, StringComparison.Ordinal);
        Assert.StartsWith("Informatif : ", c.Phrase, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_controle_d_egalite_du_resultat_ne_parle_pas_de_classement()
    {
        var r = Lire(PdfLiasseEtCabinet(b => b.Resultat = "3 000"));

        Assert.DoesNotContain("classement", Croise(r, "resultat-310").Phrase, StringComparison.Ordinal);
        Assert.DoesNotContain("Informatif", Croise(r, "resultat-310").Phrase, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_terme_absent_rend_le_controle_non_verifiable()
    {
        // Le résultat du cabinet n'est pas lu (« RÉSULTAT » sans « DE ») : le contrôle de la ligne 310 n'est pas vérifiable ; les autres sont évalués.
        var r = Lire(PdfLiasseEtCabinet(b => b.Libelles["resultat"] = "RÉSULTAT XXXXXXXXXXX"));

        var c = Croise(r, "resultat-310");
        Assert.Equal(EtatControleCroise.NonVerifiable, c.Etat);
        Assert.Null(c.Ecart);
        Assert.Contains("non vérifiable", c.Phrase, StringComparison.Ordinal);
        Assert.Equal(EtatControleCroise.Reussi, Croise(r, "produits-232").Etat);
    }

    [Fact]
    public void Un_terme_de_la_liasse_non_lu_rend_le_controle_non_verifiable()
    {
        var r = Lire(PdfLiasseEtCabinet(liasse: l => l.CodesRemplaces[310] = "306"));

        Assert.Equal(EtatControleCroise.NonVerifiable, Croise(r, "resultat-310").Etat);
    }

    public static TheoryData<string, EtatControleCroise, decimal> Tolerances => new()
    {
        { "3 239", EtatControleCroise.Reussi, 1m },
        { "3 241", EtatControleCroise.Reussi, 1m },
        { "3 240", EtatControleCroise.Reussi, 0m },
        { "3 241,01", EtatControleCroise.Ecart, 1.01m },
        { "3 238,99", EtatControleCroise.Ecart, 1.01m },
    };

    [Theory]
    [MemberData(nameof(Tolerances))]
    public void La_tolerance_est_d_un_euro_bornes_incluses(string cabinet, EtatControleCroise attendu, decimal ecart)
    {
        var r = Lire(PdfLiasseEtCabinet(b => { b.Resultat = cabinet; b.AvecExercicePrecedent = false; }));

        var c = Croise(r, "resultat-310");
        Assert.Equal(attendu, c.Etat);
        Assert.Equal(ecart, c.Ecart);
    }

    [Fact]
    public void Une_perte_imprimee_avec_le_meme_signe_des_deux_cotes_est_comparee_normalement()
    {
        var r = Lire(PdfLiasseEtCabinet(b => { b.Resultat = "-3 240"; b.AvecExercicePrecedent = false; }, l => l.B[310] = "-3 240"));

        var c = Croise(r, "resultat-310");
        Assert.Equal(EtatControleCroise.Reussi, c.Etat);
        Assert.Equal(0m, c.Ecart);
    }

    [Theory]
    [InlineData("-3 240", "3 240")]
    [InlineData("3 240", "-3 240")]
    public void Une_perte_au_signe_different_des_deux_cotes_est_non_verifiable_jamais_un_faux_ecart(string cabinet, string liasse)
    {
        var r = Lire(PdfLiasseEtCabinet(b => { b.Resultat = cabinet; b.AvecExercicePrecedent = false; }, l => l.B[310] = liasse));

        var c = Croise(r, "resultat-310");
        Assert.Equal(EtatControleCroise.NonVerifiable, c.Etat);
        Assert.Null(c.Ecart);
        Assert.Contains("perte", c.Phrase, StringComparison.Ordinal);
        Assert.DoesNotContain("en écart", c.Phrase, StringComparison.Ordinal);
    }

    // --- Relecture -----------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void La_relecture_montre_les_controles_croises_dans_le_bloc_des_controles_et_les_rappels_du_document()
    {
        var pdf = new BilanCabinetFictif { Liasse = new LiasseFictive(), Noms = NomsDeGlyphes.Absents }.Pdf();
        var refusee = Lire(pdf).Document!;
        var croisee = Lire(PdfLiasseEtCabinet(b => b.Resultat = "3 000")).Document!;
        var cible = new ModuleIr(new MainViewModel(Outils.Parametres));

        var avecRappel = new RelectureImport(refusee, cible);
        var avecCroises = new RelectureImport(croisee, cible);

        Assert.Contains(refusee.Rappels[0], avecRappel.Rappels);
        Assert.True(avecRappel.ADesRappels);
        var ecart = Assert.Single(avecCroises.Controles, c => c.Etat == EtatControle.Ecart);
        Assert.EndsWith(": en écart de 240 €", ecart.Phrase, StringComparison.Ordinal);
        Assert.Contains(avecCroises.Controles, c => c.Phrase.StartsWith("Informatif : ", StringComparison.Ordinal) && c.Phrase.EndsWith(": réussi", StringComparison.Ordinal));
        Assert.Contains("1 en écart", avecCroises.ResumeControles, StringComparison.Ordinal);
        // Les lignes du cabinet sont de contrôle seul : repliées par défaut, jamais cochables.
        Assert.DoesNotContain(avecCroises.LignesAffichees, l => l.PosteId.StartsWith("cabinet-", StringComparison.Ordinal));
        Assert.All(avecCroises.Lignes.Where(l => l.PosteId.StartsWith("cabinet-", StringComparison.Ordinal)), l =>
        {
            Assert.True(l.EstControleSeul);
            Assert.False(l.PeutRetenir);
        });
    }
}
