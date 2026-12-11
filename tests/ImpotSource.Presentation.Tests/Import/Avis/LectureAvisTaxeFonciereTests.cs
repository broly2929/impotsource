using System.Globalization;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Tests.Import.Lecture;
using static ImpotSource.Presentation.Tests.Import.Lecture.AvisTaxeFonciereFictif;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Adaptateur de lecture de l'avis de taxe foncière (J38, étape 1, D57) : valeurs typées (clé du champ cible provisoire, valeur, niveau, motif, page), correspondance des colonnes, règles de confiance
/// (taxes spéciales, montant de l'impôt, dégrèvements), contrôles internes (somme des cotisations, base × taux), refus à phrase claire, rappels. Aucun module n'est branché. PDF fictifs générés en mémoire.
/// </summary>
public class LectureAvisTaxeFonciereTests
{
    private static ResultatAvisTaxeFonciere Lire(AvisTaxeFonciereFictif avis) => LectureAvisTaxeFonciere.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(avis.Pdf()));

    private static ValeurAvis V(ResultatAvisTaxeFonciere r, string poste)
    {
        Assert.True(r.EstReconnu, "Avis attendu reconnu, refus : " + r.Motif + " " + r.Message);
        return Assert.Single(r.Valeurs, v => v.PosteId == poste);
    }

    private static void AssertLu(ResultatAvisTaxeFonciere r, string poste, decimal attendu)
    {
        var v = V(r, poste);
        Assert.Equal(attendu, v.Valeur);
        Assert.Equal(NiveauValeurAvis.Lu, v.Niveau);
        Assert.Null(v.Motif);
    }

    private static void AssertAVerifier(ResultatAvisTaxeFonciere r, string poste, decimal attendu, string motif)
    {
        var v = V(r, poste);
        Assert.Equal(attendu, v.Valeur);
        Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
        Assert.Contains(motif, v.Motif, StringComparison.Ordinal);
    }

    // --- Correspondance et exactitude -----------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_avis_simple_donne_les_valeurs_inventees_sous_les_cles_provisoires_du_module()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        Assert.True(r.EstReconnu, r.Message);
        Assert.Null(r.Motif);
        Assert.Equal(2025, r.Millesime);
        AssertLu(r, "commune-taux", 23.45m);
        AssertLu(r, "commune-base", 1250m);
        AssertLu(r, "commune-cotisation", 293m);
        AssertLu(r, "intercommunalite-taux", 11.10m);
        AssertLu(r, "intercommunalite-base", 1250m);
        AssertLu(r, "intercommunalite-cotisation", 139m);
        AssertLu(r, "gemapi-taux", 0.80m);
        AssertLu(r, "gemapi-base", 1250m);
        AssertLu(r, "gemapi-cotisation", 10m);
        AssertLu(r, "montant-a-payer", 478.00m);
        Assert.Equal("tf.commune.tauxPourcent", V(r, "commune-taux").Cle);
        Assert.Equal("tf.commune.base", V(r, "commune-base").Cle);
        Assert.Equal("tf.commune.cotisationAvis", V(r, "commune-cotisation").Cle);
        Assert.Equal("tf.epciFiscalitePropre.base", V(r, "intercommunalite-base").Cle);
        Assert.Equal("tf.gemapi.cotisationAvis", V(r, "gemapi-cotisation").Cle);
        Assert.Equal("tf.montantAPayerAvis", V(r, "montant-a-payer").Cle);
        Assert.Equal(1, V(r, "montant-a-payer").Page);
        Assert.Equal(2, V(r, "commune-taux").Page);
        Assert.Equal("Commune : taux 2026", V(r, "commune-taux").Libelle);
    }

    [Fact]
    public void Les_ordures_menageres_donnent_leur_taux_leur_base_lue_et_leur_cotisation_lue()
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

        var r = Lire(avis);

        AssertLu(r, "teom-taux", 8.50m);
        AssertLu(r, "teom-base", 1250m);
        AssertLu(r, "teom-cotisation", 106m);
        Assert.Equal("tf.teom.tauxPourcent", V(r, "teom-taux").Cle);
        Assert.Equal("tf.teom.baseAvis", V(r, "teom-base").Cle);
        Assert.Equal("tf.teom.cotisationAvis", V(r, "teom-cotisation").Cle);
    }

    [Fact]
    public void Le_total_des_cotisations_et_les_frais_sont_des_valeurs_de_controle_seul_jamais_applicables()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        var total = V(r, "total-cotisations");
        Assert.True(total.ControleSeul);
        Assert.Equal("controle.total-cotisations", total.Cle);
        Assert.Equal(442m, total.Valeur);
        var frais = V(r, "frais-de-gestion");
        Assert.True(frais.ControleSeul);
        Assert.Equal("controle.frais-de-gestion", frais.Cle);
        Assert.Equal(36m, frais.Valeur);
        Assert.Equal(5, r.Valeurs.Count(v => v.ControleSeul));
        Assert.DoesNotContain(r.Valeurs.Where(v => !v.ControleSeul), v => v.Cle.StartsWith("controle.", StringComparison.Ordinal));
    }

    [Fact]
    public void Les_cles_sont_exactement_celles_du_module_et_le_revenu_net_n_est_jamais_importe()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        var cles = r.Valeurs.Where(v => !v.ControleSeul).Select(v => v.Cle).Order(StringComparer.Ordinal).ToArray();
        string[] colonnes = ["commune", "epciFiscalitePropre", "gemapi", "syndicat", "tse"];
        string[] attendues =
        [
            .. colonnes.SelectMany(c => new[] { $"tf.{c}.base", $"tf.{c}.cotisationAvis", $"tf.{c}.tauxPourcent" }),
            "tf.teom.baseAvis", "tf.teom.cotisationAvis", "tf.teom.tauxPourcent", "tf.totalAvis", "tf.montantAPayerAvis",
        ];
        Assert.Equal(attendues.Order(StringComparer.Ordinal).ToArray(), cles);
        Assert.DoesNotContain(r.Valeurs, v => v.Cle.Contains("revenuNet", StringComparison.OrdinalIgnoreCase) || v.Cle.Contains("1388", StringComparison.Ordinal));
        Assert.DoesNotContain(r.Valeurs, v => v.Cle.Contains("frais", StringComparison.OrdinalIgnoreCase) && !v.ControleSeul);
        Assert.DoesNotContain(r.Valeurs, v => v.Cle.Contains("additionnelle", StringComparison.OrdinalIgnoreCase) || v.Cle.Contains("incitative", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Une_colonne_vide_est_non_trouvee_sans_erreur_avec_un_motif()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        foreach (var poste in new[] { "syndicat", "tse", "teom" }.SelectMany(c => new[] { c + "-taux", c + "-base", c + "-cotisation" }))
        {
            var v = V(r, poste);
            Assert.Null(v.Valeur);
            Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
            Assert.True(v.Vide);
            Assert.NotNull(v.Motif);
            Assert.Empty(v.Candidats);
        }

        // Contrôle positif : une colonne servie n'est pas vide.
        Assert.False(V(r, "commune-taux").Vide);
    }

    [Fact]
    public void Un_nombre_entre_deux_colonnes_est_ambigu_avec_ses_candidats()
    {
        var avis = new AvisTaxeFonciereFictif { Taux2026 = ["", "", "11,10", "", "", "0,80", ""] };
        avis.Parasites.Add((196.25, 680, "9,99"));

        var r = Lire(avis);

        var v = V(r, "commune-taux");
        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.Ambigu, v.Niveau);
        Assert.Equal([9.99m], v.Candidats);
        Assert.False(v.Vide);
        AssertLu(r, "gemapi-taux", 0.80m);
    }

    [Fact]
    public void Sans_la_page_un_le_montant_a_payer_est_non_trouve_sans_etre_vide()
    {
        var r = Lire(new AvisTaxeFonciereFictif { AvecPageUn = false });

        var v = V(r, "montant-a-payer");
        Assert.Null(v.Valeur);
        Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
        Assert.False(v.Vide);
        AssertLu(r, "commune-taux", 23.45m);
    }

    // --- Taxes spéciales, montant de l'impôt, dégrèvements -------------------------------------------------------------------------------------

    [Fact]
    public void La_colonne_taxes_speciales_est_toujours_a_verifier_avec_son_motif_et_les_autres_colonnes_restent_lues()
    {
        var avis = new AvisTaxeFonciereFictif
        {
            Taux2026 = ["23,45", "", "11,10", "0,60", "", "0,80", ""],
            Cotisation2026 = ["293", "", "139", "8", "", "10", "450"],
            MontantImpot = "486",
            MontantAPayer = "486,00 €",
        };
        avis.Biens[0].Base = ["1 250", "", "1 250", "1 250", "", "1 250", ""];
        avis.Biens[0].Cotisation = ["293", "", "139", "8", "", "10", "450"];

        var r = Lire(avis);

        AssertAVerifier(r, "tse-taux", 0.60m, "taxes spéciales");
        AssertAVerifier(r, "tse-base", 1250m, "taxes spéciales");
        AssertAVerifier(r, "tse-cotisation", 8m, "taxes spéciales");
        Assert.Contains("Île-de-France", V(r, "tse-taux").Motif, StringComparison.Ordinal);
        Assert.Equal("tf.tse.tauxPourcent", V(r, "tse-taux").Cle);
        AssertLu(r, "commune-taux", 23.45m);
        AssertLu(r, "gemapi-cotisation", 10m);
        AssertLu(r, "total-cotisations", 450m);
    }

    [Fact]
    public void Une_colonne_taxes_speciales_vide_reste_non_trouvee_et_non_a_verifier()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        var v = V(r, "tse-taux");
        Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
        Assert.True(v.Vide);
    }

    [Fact]
    public void Le_montant_de_votre_impot_est_toujours_a_verifier_et_le_montant_a_payer_est_lu_sans_degrevement()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        AssertAVerifier(r, "montant-impot", 478m, "nature");
        Assert.Equal("tf.totalAvis", V(r, "montant-impot").Cle);
        AssertLu(r, "montant-a-payer", 478.00m);
        Assert.DoesNotContain(r.Rappels, t => t.Contains("dégrèvement", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("DegrevementEcf", "120")]
    [InlineData("DegrevementJaEtat", "50")]
    [InlineData("DegrevementJaCollectivite", "30")]
    public void Une_ligne_de_degrevement_servie_met_le_montant_de_l_impot_et_le_montant_a_payer_a_verifier_avec_un_rappel(string ligne, string montant)
    {
        var avis = new AvisTaxeFonciereFictif();
        typeof(AvisTaxeFonciereFictif).GetProperty(ligne, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(avis, montant);

        var r = Lire(avis);

        Assert.True(r.EstReconnu, r.Message);
        AssertAVerifier(r, "montant-a-payer", 478.00m, "dégrèvement");
        AssertAVerifier(r, "montant-impot", 478m, "dégrèvement");
        Assert.Contains(r.Rappels, t => t.Contains("dégrèvement", StringComparison.OrdinalIgnoreCase));
        // Pas de refus et les cellules du tableau ne changent pas.
        AssertLu(r, "commune-taux", 23.45m);
        AssertLu(r, "gemapi-cotisation", 10m);
    }

    [Fact]
    public void Une_ligne_de_degrevement_illisible_met_le_montant_a_payer_a_verifier()
    {
        var r = Lire(new AvisTaxeFonciereFictif { DegrevementEcf = "1x2" });

        AssertAVerifier(r, "montant-a-payer", 478.00m, "dégrèvement");
        Assert.Contains("illisible", V(r, "montant-a-payer").Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_ligne_de_degrevement_a_zero_n_est_pas_un_degrevement()
    {
        var r = Lire(new AvisTaxeFonciereFictif { DegrevementEcf = "0" });

        AssertLu(r, "montant-a-payer", 478.00m);
        Assert.DoesNotContain(r.Rappels, t => t.Contains("dégrèvement", StringComparison.OrdinalIgnoreCase));
    }

    // --- Contrôles de cohérence internes --------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_controles_de_l_avis_simple_sont_evaluables_et_reussis()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        Assert.Equal(["somme-des-cotisations", "base-taux-commune", "base-taux-intercommunalite", "base-taux-gemapi"], r.Controles.Select(c => c.Id).ToArray());
        Assert.All(r.Controles, c =>
        {
            Assert.True(c.Evaluable, c.Id);
            Assert.True(c.Reussi, c.Id);
            Assert.False(string.IsNullOrWhiteSpace(c.Libelle));
            Assert.False(string.IsNullOrWhiteSpace(c.Detail));
        });
    }

    [Fact]
    public void Un_avis_incoherent_dont_le_total_n_est_pas_la_somme_met_a_verifier_les_cotisations_et_le_total()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.Biens[0].Cotisation = ["293", "", "139", "", "", "10", "450"];

        var r = Lire(avis);

        var c = r.Controles.Single(x => x.Id == "somme-des-cotisations");
        Assert.True(c.Evaluable);
        Assert.False(c.Reussi);
        Assert.Contains("442", c.Detail, StringComparison.Ordinal);
        Assert.Contains("450", c.Detail, StringComparison.Ordinal);
        foreach (var poste in new[] { "commune-cotisation", "intercommunalite-cotisation", "gemapi-cotisation", "total-cotisations" })
        {
            Assert.Equal(NiveauValeurAvis.AVerifier, V(r, poste).Niveau);
            Assert.Contains("cohérence", V(r, poste).Motif, StringComparison.Ordinal);
        }

        // Rien d'autre n'est rétrogradé : taux et bases restent lus, les colonnes vides restent non trouvées.
        AssertLu(r, "commune-taux", 23.45m);
        AssertLu(r, "intercommunalite-base", 1250m);
        Assert.Equal(NiveauValeurAvis.NonTrouve, V(r, "syndicat-cotisation").Niveau);
    }

    [Fact]
    public void Base_fois_taux_retrouve_la_cotisation_a_l_arrondi_pres()
    {
        // Commune : base 1 000, taux 20,00 : 200 ; cotisation imprimée 200. (Version J38 : 201, écart de 1 euro, tolérée ; amendé en J38b par la tolérance déduite du taux imprimé, D57 / V175 : 201 est désormais signalée.)
        var avis = new AvisTaxeFonciereFictif { Taux2026 = ["20,00", "", "11,10", "", "", "0,80", ""] };
        avis.Biens[0].Base = ["1 000", "", "1 250", "", "", "1 250", ""];
        avis.Biens[0].Cotisation = ["200", "", "139", "", "", "10", "349"];

        var r = Lire(avis);

        Assert.True(r.Controles.Single(c => c.Id == "base-taux-commune").Reussi);
        AssertLu(r, "commune-taux", 20.00m);
        AssertLu(r, "commune-base", 1000m);
        AssertLu(r, "commune-cotisation", 200m);
    }

    [Fact]
    public void Un_ecart_de_plus_d_un_euro_met_a_verifier_le_taux_la_base_et_la_cotisation_de_cette_colonne_seulement()
    {
        // Même avis, cotisation imprimée 202 (écart de 2 euros) ; le total est ajusté pour que la somme reste cohérente.
        var avis = new AvisTaxeFonciereFictif { Taux2026 = ["20,00", "", "11,10", "", "", "0,80", ""] };
        avis.Biens[0].Base = ["1 000", "", "1 250", "", "", "1 250", ""];
        avis.Biens[0].Cotisation = ["202", "", "139", "", "", "10", "351"];

        var r = Lire(avis);

        var c = r.Controles.Single(x => x.Id == "base-taux-commune");
        Assert.True(c.Evaluable);
        Assert.False(c.Reussi);
        foreach (var poste in new[] { "commune-taux", "commune-base", "commune-cotisation" })
        {
            Assert.Equal(NiveauValeurAvis.AVerifier, V(r, poste).Niveau);
            Assert.Contains("base × taux", V(r, poste).Motif, StringComparison.Ordinal);
        }

        AssertLu(r, "intercommunalite-taux", 11.10m);
        AssertLu(r, "gemapi-cotisation", 10m);
        Assert.True(r.Controles.Single(x => x.Id == "somme-des-cotisations").Reussi);
    }

    [Fact]
    public void Une_colonne_servie_sans_base_rend_son_controle_non_evaluable_et_met_ses_valeurs_a_verifier()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.Biens[0].Base = ["", "", "1 250", "", "", "1 250", ""];

        var r = Lire(avis);

        var c = r.Controles.Single(x => x.Id == "base-taux-commune");
        Assert.False(c.Evaluable);
        Assert.False(c.Reussi);
        AssertAVerifier(r, "commune-taux", 23.45m, "non évaluable");
        AssertAVerifier(r, "commune-cotisation", 293m, "non évaluable");
        AssertLu(r, "intercommunalite-taux", 11.10m);
    }

    [Fact]
    public void Une_colonne_entierement_vide_n_a_pas_de_controle_base_taux()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        // Contrôle positif : les colonnes servies ont leur contrôle.
        Assert.Contains(r.Controles, c => c.Id == "base-taux-commune");
        Assert.DoesNotContain(r.Controles, c => c.Id is "base-taux-syndicat" or "base-taux-tse" or "base-taux-teom");
    }

    // --- Rappels --------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_rappels_disent_ce_que_l_import_ne_fait_pas()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        Assert.Contains(r.Rappels, t => t.Contains("revenu net", StringComparison.Ordinal) && t.Contains("1388", StringComparison.Ordinal));
        Assert.Contains(r.Rappels, t => t.Contains("frais de gestion", StringComparison.OrdinalIgnoreCase) && t.Contains("quatre", StringComparison.Ordinal));
        Assert.Contains(r.Rappels, t => t.Contains("Île-de-France", StringComparison.Ordinal) && t.Contains("incitative", StringComparison.Ordinal) && t.Contains("parts", StringComparison.Ordinal));
    }

    // --- Refus ----------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_avis_de_plusieurs_biens_est_refuse_avec_un_renvoi_a_la_saisie_manuelle_et_sans_valeur()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.Biens.Add(new AvisTaxeFonciereFictif.Bien
        {
            Base = ["800", "", "800", "", "", "800", ""],
            Cotisation = ["188", "", "89", "", "", "6", "283"],
        });

        var r = Lire(avis);

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.PlusieursBiens, r.Motif);
        Assert.Contains("Cet avis porte plusieurs biens", r.Message, StringComparison.Ordinal);
        Assert.Contains("saisissez-les à la main", r.Message, StringComparison.Ordinal);
        Assert.Empty(r.Valeurs);
        Assert.Empty(r.Controles);
        Assert.DoesNotContain(VilleInventee, r.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("2025", "2025")]
    [InlineData("2027", "2027")]
    public void Un_autre_millesime_est_refuse_par_une_phrase_qui_cite_l_annee_lue_et_l_annee_attendue(string annee, string attendue)
    {
        var r = Lire(new AvisTaxeFonciereFictif { Annee = annee });

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Contains(attendue, r.Message, StringComparison.Ordinal);
        Assert.Contains("2026", r.Message, StringComparison.Ordinal);
        Assert.Empty(r.Valeurs);
    }

    [Fact]
    public void Une_annee_illisible_est_refusee_par_une_phrase_qui_cite_l_annee_attendue()
    {
        var r = Lire(new AvisTaxeFonciereFictif { Annee = "ABCD" });

        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Contains("illisible", r.Message, StringComparison.Ordinal);
        Assert.Contains("2026", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_autre_document_est_refuse_par_une_phrase_claire_sans_aucune_lecture_de_nombres()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(PdfDeTest.Declaration(2025, "1AJ Salaires - Declarant 1 : 40000", "Montant a payer : 1234"));

        var r = LectureAvisTaxeFonciere.Lire(extraction);

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.DocumentNonReconnu, r.Motif);
        Assert.Contains("n'est pas un avis de taxe foncière 2026", r.Message, StringComparison.Ordinal);
        Assert.Contains("aucun nombre n'a été lu", r.Message, StringComparison.Ordinal);
        Assert.Empty(r.Valeurs);
        Assert.Empty(r.Controles);
        Assert.Empty(r.Rappels);
    }

    [Fact]
    public void Une_liasse_n_est_pas_un_avis_de_taxe_fonciere()
    {
        var r = LectureAvisTaxeFonciere.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(new LiasseFictive().Pdf()));

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.DocumentNonReconnu, r.Motif);
        Assert.Empty(r.Valeurs);
    }

    [Fact]
    public void Un_repere_manquant_est_refuse_par_la_meme_phrase_claire()
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(PdfDeTest.PositionneWinAnsi(
        [
            (40, 740, "Taxes foncières 2026"),
            (40, 728, "Propriétés bâties"),
            (40, 700, "Taux 2026"),
            (165, 700, "23,45"),
        ]));

        var r = LectureAvisTaxeFonciere.Lire(extraction);

        Assert.Equal(MotifImport.RepereIdentiteManquant, r.Motif);
        Assert.Contains("n'est pas un avis de taxe foncière 2026", r.Message, StringComparison.Ordinal);
        Assert.Empty(r.Valeurs);
    }

    // --- Confidentialité ------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Aucun_nom_aucune_adresse_aucun_identifiant_n_apparait_dans_la_sortie()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        AssertLu(r, "commune-taux", 23.45m);
        var sortie = string.Join(
            '\n',
            r.Valeurs.SelectMany(v => new[] { v.PosteId, v.Cle, v.Libelle, v.Motif }.Concat(v.Candidats.Select(c => c.ToString(CultureInfo.InvariantCulture)))).Where(t => t is not null)
                .Concat(r.Controles.SelectMany(c => new[] { c.Id, c.Libelle, c.Detail }))
                .Concat(r.Rappels)
                .Append(r.Message));
        foreach (var donnee in new[] { NomInvente, VilleInventee, IdentifiantInvente, "Test", "Madame", "Propriétaire", "Désignation", "Adresse" })
        {
            Assert.DoesNotContain(donnee, sortie, StringComparison.OrdinalIgnoreCase);
        }
    }
}
