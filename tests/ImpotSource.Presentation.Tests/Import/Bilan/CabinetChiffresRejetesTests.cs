using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Bilan;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.Lecture.BilanCabinetFictif;

namespace ImpotSource.Presentation.Tests.Import.Bilan;

/// <summary>
/// Pages du cabinet aux chiffres rejetés (J53, étape 3 ; D59 point 6) : les montants d'un bilan sont écrits avec une police Type3 dont la table ToUnicode les envoie en zone d'usage privé (reproduction fictive de la
/// page 4 d'un bilan réel : tous les chiffres sortent « ? » dans l'empreinte). Rien n'est deviné : aucune correspondance « zone privée vers chiffres » n'est appliquée ; la relecture le dit en une phrase fixe au lieu de
/// contrôles croisés muets, les valeurs de la liasse restent lues normalement, un cabinet seul ainsi illisible est refusé par une phrase fixe. PDF fictifs générés en mémoire.
/// </summary>
public sealed class CabinetChiffresRejetesTests
{
    private static readonly IReadOnlyList<DescripteurDocument> Descripteurs = RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.LocationMeublee).ToList();

    private const string PhraseAttendue =
        "Montants des pages du cabinet non lisibles dans ce PDF : les contrôles croisés avec le cabinet ne sont pas faits ; contrôlez à la main les montants du bilan du cabinet. Pour nous aider, produisez une empreinte anonymisée (menu Aide) et transmettez-la.";

    private const string RefusAttendu =
        "Montants des pages du cabinet non lisibles dans ce PDF : rien ne peut être importé, saisissez les montants à la main. Pour nous aider, produisez une empreinte anonymisée (menu Aide) et transmettez-la.";

    private static ResultatLecture Lire(BilanCabinetFictif bilan) => LectureBilanLmnp.LireDocument(Extraire(bilan.Pdf()), Descripteurs);

    private static BilanCabinetFictif CabinetPua() => new() { PagesChiffresPua = ToutesLesPages };

    private static BilanCabinetFictif LiasseEtCabinetPua() => new() { PagesChiffresPua = ToutesLesPages, Liasse = new LiasseFictive() };

    private static object[] Projection(DocumentLu d) => d.Valeurs.Select(v => (object)(v.PosteId, v.Valeur, v.Confiance, v.Motif, v.ChampCible)).ToArray();

    // --- Reproduction ----------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Reproduction_les_chiffres_de_la_page_4_sortent_tous_en_point_d_interrogation_dans_l_empreinte_et_le_bloc_dit_combien()
    {
        var empreinte = GenerateurEmpreinte.Produire(CabinetPua().Pdf(), "0.0.0");

        var page4 = empreinte[empreinte.IndexOf("=== page 4 ===", StringComparison.Ordinal)..empreinte.IndexOf("=== page 5 ===", StringComparison.Ordinal)];
        Assert.Contains("Terrains", page4, StringComparison.Ordinal);
        var ligneTerrains = page4.Split('\n').Single(l => l.StartsWith("[y=645]", StringComparison.Ordinal));
        Assert.DoesNotContain("{N}", ligneTerrains, StringComparison.Ordinal);
        Assert.Matches(@"\[x=376\] \?\?\{U\+202F\}\?\?\?", page4);
        Assert.Matches(@"type Type3 ; ToUnicode oui ; glyphes non résolus 0 ; noms : 0 ; sans nom : non ; rejetés : [1-9][0-9]* ; Co \(zone d'usage privé U\+E000–U\+F8FF\) : [1-9][0-9]*", empreinte);
    }

    [Fact]
    public void L_extraction_signale_les_pages_aux_caracteres_rejetes_sans_confondre_avec_les_glyphes_non_resolus()
    {
        var extraction = Extraire(CabinetPua().Pdf());

        Assert.DoesNotContain(extraction.PagesGlyphesNonResolus, p => p is 4 or 7 or 8);
        Assert.Contains(4, extraction.PagesCaracteresRejetes!);
        Assert.Contains(7, extraction.PagesCaracteresRejetes!);
        Assert.Contains(8, extraction.PagesCaracteresRejetes!);
        Assert.DoesNotContain(1, extraction.PagesCaracteresRejetes!);
        Assert.DoesNotContain(2, extraction.PagesCaracteresRejetes!);
    }

    [Fact]
    public void Reproduction_le_moteur_seul_ne_lit_aucun_montant_des_pages_du_cabinet()
    {
        var r = MoteurLecture.Lire(Extraire(CabinetPua().Pdf()), [Descripteur()]);

        Assert.True(!r.EstReconnu || r.Document!.Valeurs.All(v => v.Valeur is null), "aucun montant ne doit être lu");
    }

    // --- Cabinet seul ----------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_cabinet_seul_aux_chiffres_rejetes_est_refuse_par_une_phrase_fixe()
    {
        var r = Lire(CabinetPua());

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.GlyphesIllisibles, r.Motif);
        Assert.Equal(RefusAttendu, r.Message);
        Assert.Equal(RefusAttendu, TextesBilanLmnp.RefusMontantsIllisibles);
    }

    // --- Liasse et cabinet --------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Avec_une_liasse_les_valeurs_de_la_liasse_restent_lues_et_la_phrase_fixe_remplace_les_controles_croises()
    {
        var r = Lire(LiasseEtCabinetPua());
        var liasseSeule = Lire(new BilanCabinetFictif { Liasse = new LiasseFictive(), SansPagesDuCabinet = true });

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal("liasse-2033-2026", r.Document!.Descripteur.Id);
        Assert.Equal(Projection(liasseSeule.Document!), Projection(r.Document));
        Assert.Empty(r.Document.ControlesCroises);
        Assert.DoesNotContain(r.Document.Valeurs, v => v.PosteId.StartsWith(LectureBilanLmnp.PrefixeCabinet, StringComparison.Ordinal));
        Assert.Equal([PhraseAttendue], r.Document.Rappels);
        Assert.Equal(PhraseAttendue, TextesBilanLmnp.RappelMontantsIllisibles);
    }

    [Fact]
    public void Une_seule_page_du_cabinet_aux_chiffres_rejetes_suffit_aucun_controle_croise_n_est_fait()
    {
        var r = Lire(new BilanCabinetFictif { PagesChiffresPua = [4], Liasse = new LiasseFictive() });

        Assert.True(r.EstReconnu, r.Message);
        Assert.Empty(r.Document!.ControlesCroises);
        Assert.Equal([PhraseAttendue], r.Document.Rappels);
    }

    [Fact]
    public void Controle_positif_un_cabinet_lisible_garde_ses_controles_croises_et_n_a_pas_la_phrase()
    {
        var r = Lire(new BilanCabinetFictif { Liasse = new LiasseFictive() });

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal(4, r.Document!.ControlesCroises.Count);
        Assert.DoesNotContain(PhraseAttendue, r.Document.Rappels);
    }

    [Fact]
    public void Un_caractere_rejete_isole_sur_une_page_dont_les_montants_sont_lus_ne_declenche_pas_la_phrase()
    {
        var extraction = Extraire(new BilanCabinetFictif { Liasse = new LiasseFictive(), MarqueParasite = true }.Pdf());

        Assert.Contains(4, extraction.PagesCaracteresRejetes!);
        var r = LectureBilanLmnp.LireDocument(extraction, Descripteurs);
        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal(4, r.Document!.ControlesCroises.Count);
        Assert.DoesNotContain(PhraseAttendue, r.Document.Rappels);
    }

    [Fact]
    public void Une_page_retenue_sans_valeur_lue_et_un_caractere_rejete_isole_dans_un_libelle_ne_declenchent_pas_la_phrase()
    {
        var extraction = Extraire(new BilanCabinetFictif { Liasse = new LiasseFictive(), SansMontantsPage4 = true, MarqueParasite = true }.Pdf());

        Assert.Contains(4, extraction.PagesCaracteresRejetes!);
        var r = LectureBilanLmnp.LireDocument(extraction, Descripteurs);
        Assert.True(r.EstReconnu, r.Message);
        Assert.Empty(r.Document!.Rappels);
        Assert.Equal(4, r.Document.ControlesCroises.Count);
    }

    [Fact]
    public void Controle_de_la_page_sans_valeur_les_chiffres_rejetes_a_la_place_des_montants_declenchent_toujours_la_phrase()
    {
        var r = Lire(new BilanCabinetFictif { Liasse = new LiasseFictive(), PagesChiffresPua = [4], MarqueParasite = true });

        Assert.True(r.EstReconnu, r.Message);
        Assert.Contains(PhraseAttendue, r.Document!.Rappels);
    }

    [Theory]
    [InlineData("(")]
    [InlineData("-")]
    public void Un_resultat_negatif_dont_le_signe_ou_les_parentheses_sont_rejetes_n_est_jamais_lu_positif(string signe)
    {
        var r = LectureBilanLmnp.LireDocument(Extraire(new BilanCabinetFictif { SigneResultatPua = signe }.Pdf()), Descripteurs);

        Assert.True(r.EstReconnu, r.Message);
        var valeur = Valeur(r, "resultat-exercice").Valeur;
        Assert.True(valeur is null or < 0m, "valeur lue : " + valeur);
    }

    [Fact]
    public void Un_cabinet_seul_a_caractere_rejete_isole_et_montants_lus_est_lu_normalement()
    {
        var r = Lire(new BilanCabinetFictif { MarqueParasite = true });

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal(7200m, Valeur(r, "production-vendue-services").Valeur);
    }
}
