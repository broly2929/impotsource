using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Retouches de J38b, étape 3 (D57, ajouts du 2026-12-08) : tolérance du contrôle « cotisation ≈ base × taux » déduite de la précision du taux tel qu'il est imprimé
/// (tolérance = 0,5 € + base × 0,5 × 10^-d / 100, d = décimales du texte lu du taux), et motif en langage courant pour un nombre lu à droite de la dernière colonne.
/// PDF fictifs générés en mémoire (montants inventés).
/// </summary>
public class ToleranceEtMotifsAvisTaxeFonciereTests
{
    private const string PhraseNombreADroite = "Un nombre a été lu à droite de la dernière colonne du tableau : il n'a pas été attribué à une collectivité, à vérifier sur l'avis.";

    private static ResultatAvisTaxeFonciere Lire(AvisTaxeFonciereFictif avis) => LectureAvisTaxeFonciere.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(avis.Pdf()));

    /// <summary>Avis dont la commune porte base, taux (texte imprimé) et cotisation donnés ; les autres colonnes restent celles de l'avis simple ; le total est la somme des cotisations.</summary>
    private static ResultatAvisTaxeFonciere LireCommune(string @base, string taux, decimal cotisation)
    {
        var avis = new AvisTaxeFonciereFictif { Taux2026 = [taux, "", "11,10", "", "", "0,80", ""] };
        avis.Biens[0].Base = [@base, "", "1 250", "", "", "1 250", ""];
        avis.Biens[0].Cotisation = [cotisation.ToString("0", System.Globalization.CultureInfo.InvariantCulture), "", "139", "", "", "10", (cotisation + 149m).ToString("0", System.Globalization.CultureInfo.InvariantCulture)];
        return Lire(avis);
    }

    private static ControleAvis Controle(ResultatAvisTaxeFonciere r) => Assert.Single(r.Controles, c => c.Id == "base-taux-commune");

    [Fact]
    public void Une_grosse_base_coherente_n_est_pas_signalee_a_tort_l_ecart_vient_de_l_arrondi_du_taux_affiche()
    {
        // Taux exact 23,4549 imprimé 23,45 ; base 100 000 : cotisation exacte 23 454,90 arrondie à 23 455 ; base × taux imprimé = 23 450 (écart 5 €, borne 5,5 €).
        var r = LireCommune("100 000", "23,45", 23455m);

        Assert.True(Controle(r).Reussi, Controle(r).Detail);
        Assert.All(new[] { "commune-taux", "commune-base", "commune-cotisation" }, p => Assert.Equal(NiveauValeurAvis.Lu, r.Valeurs.Single(v => v.PosteId == p).Niveau));
    }

    [Fact]
    public void Un_vrai_ecart_reste_signale_aussi_sur_une_grosse_base()
    {
        // Même base et même taux imprimé ; cotisation 23 520 : écart 70 € > borne 5,5 €.
        var r = LireCommune("100 000", "23,45", 23520m);

        Assert.False(Controle(r).Reussi);
        foreach (var poste in new[] { "commune-taux", "commune-base", "commune-cotisation" })
        {
            var v = r.Valeurs.Single(x => x.PosteId == poste);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Contains("base × taux", v.Motif, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Un_ecart_egal_a_la_tolerance_reussit_et_un_ecart_superieur_echoue()
    {
        // d = 2, base 10 000 : borne = 0,5 + 10 000 × 0,005 / 100 = 1,00 € ; la borne est atteignable (taux exact 20,005 : cotisation exacte 2 000,50 arrondie à 2 001).
        Assert.True(Controle(LireCommune("10 000", "20,00", 2001m)).Reussi);
        Assert.False(Controle(LireCommune("10 000", "20,00", 2002m)).Reussi);
        Assert.True(Controle(LireCommune("10 000", "20,00", 1999m)).Reussi);
        Assert.False(Controle(LireCommune("10 000", "20,00", 1998m)).Reussi);
    }

    [Fact]
    public void La_precision_est_celle_du_texte_lu_du_taux_20_0_tolere_plus_que_20_00()
    {
        // Même nombre (20), même base, même cotisation 2 004 : « 20,0 » (1 décimale, borne 0,5 + 10 000 × 0,05 / 100 = 5,5 €) réussit ; « 20,00 » (2 décimales, borne 1,00 €) échoue.
        Assert.True(Controle(LireCommune("10 000", "20,0", 2004m)).Reussi);
        Assert.False(Controle(LireCommune("10 000", "20,00", 2004m)).Reussi);
    }

    [Fact]
    public void Sur_une_base_de_1000_a_deux_decimales_la_borne_est_de_0_55_euro_V163_amende()
    {
        // Les cas V163 d'origine : cotisation 200 : réussi ; 202 : échec (inchangé). Cotisation 201 (écart 1 € > 0,55 €) : aucun taux imprimé à deux décimales ne l'explique (19,995 à 20,005 donne 199,95 à 200,05 arrondi à 200) : échec (V175).
        Assert.True(Controle(LireCommune("1 000", "20,00", 200m)).Reussi);
        Assert.False(Controle(LireCommune("1 000", "20,00", 201m)).Reussi);
        Assert.False(Controle(LireCommune("1 000", "20,00", 202m)).Reussi);
    }

    [Fact]
    public void L_avis_simple_a_1250_et_23_45_reste_coherent_sur_toutes_ses_colonnes()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        Assert.All(r.Controles.Where(c => c.Id.StartsWith("base-taux-", StringComparison.Ordinal)), c => Assert.True(c.Reussi, c.Id + " : " + c.Detail));
    }

    [Fact]
    public void Un_nombre_a_droite_de_la_derniere_colonne_met_a_verifier_les_valeurs_de_sa_ligne_avec_une_phrase_claire()
    {
        var avis = new AvisTaxeFonciereFictif();
        // Ligne « Base » (y = 656) : un nombre à x = 600, au-delà de la zone de la dernière colonne (centre 535, demi-largeur 30).
        avis.Parasites.Add((600, 656, "777"));

        var r = Lire(avis);

        Assert.True(r.EstReconnu, r.Message);
        foreach (var poste in new[] { "commune-base", "intercommunalite-base", "gemapi-base" })
        {
            var v = r.Valeurs.Single(x => x.PosteId == poste);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Contains(PhraseNombreADroite, v.Motif, StringComparison.Ordinal);
        }

        // Les autres lignes ne sont pas touchées.
        Assert.Equal(NiveauValeurAvis.Lu, r.Valeurs.Single(x => x.PosteId == "commune-cotisation").Niveau);
        Assert.Equal(1250m, r.Valeurs.Single(x => x.PosteId == "commune-base").Valeur);
    }

    [Fact]
    public void Le_texte_lu_du_nombre_est_conserve_tel_qu_imprime_avec_ses_decimales()
    {
        var avis = new AvisTaxeFonciereFictif { Taux2026 = ["20,0", "", "11,10", "", "", "0,80", ""] };

        var r = Lire(avis);

        Assert.Equal("20,0", r.Valeurs.Single(v => v.PosteId == "commune-taux").TexteLu);
        Assert.Equal("11,10", r.Valeurs.Single(v => v.PosteId == "intercommunalite-taux").TexteLu);
        Assert.Equal("1 250", r.Valeurs.Single(v => v.PosteId == "commune-base").TexteLu);
    }

    [Fact]
    public void Un_taux_lu_dont_le_texte_imprime_manque_a_un_motif_propre_et_non_celui_d_une_valeur_manquante()
    {
        // J39 étape 0.2 : taux, base et cotisation sont lus, mais le texte imprimé du taux n'a pas été conservé (précision inconnue) : le contrôle n'est pas évaluable, mais aucune valeur ne manque.
        var lu = LectureAvisTaxeFonciere.Adapter(MoteurLecture.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(new AvisTaxeFonciereFictif().Pdf()), [AvisTaxeFonciereFictif.Descripteur()]).Document!).Document!;
        var sansTexte = lu with { Valeurs = lu.Valeurs.Select(v => v.PosteId == "commune-taux" ? v with { TexteLu = null } : v).ToList() };

        var r = LectureAvisTaxeFonciere.Adapter(sansTexte);

        var controle = Controle(r);
        Assert.False(controle.Evaluable);
        Assert.Contains("texte imprimé du taux", controle.Detail, StringComparison.Ordinal);
        foreach (var poste in new[] { "commune-taux", "commune-base", "commune-cotisation" })
        {
            var v = r.Valeurs.Single(x => x.PosteId == poste);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            Assert.Contains("le texte imprimé du taux n'a pas été conservé", v.Motif, StringComparison.Ordinal);
            Assert.DoesNotContain("manque", v.Motif, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Une_valeur_manquante_garde_son_motif_de_valeur_manquante()
    {
        var lu = LectureAvisTaxeFonciere.Adapter(MoteurLecture.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(new AvisTaxeFonciereFictif().Pdf()), [AvisTaxeFonciereFictif.Descripteur()]).Document!).Document!;
        var sansBase = lu with { Valeurs = lu.Valeurs.Select(v => v.PosteId == "commune-base" ? v with { Valeur = null } : v).ToList() };

        var r = LectureAvisTaxeFonciere.Adapter(sansBase);

        Assert.False(Controle(r).Evaluable);
        Assert.Contains("l'une des trois valeurs (taux, base, cotisation) manque", r.Valeurs.Single(x => x.PosteId == "commune-taux").Motif, StringComparison.Ordinal);
    }
}
