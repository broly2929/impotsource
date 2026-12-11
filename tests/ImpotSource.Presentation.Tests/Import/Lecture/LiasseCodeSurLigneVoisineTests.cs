using ImpotSource.Presentation.Import.Lecture;
using static ImpotSource.Presentation.Tests.Import.Lecture.LiasseFictive;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>J53, étape 2b (D56, ajout du 2026-12-09) : règle du code de ligne sur une ligne voisine du libellé (au plus 7 points), en complément des tests de capture de la page 20.</summary>
public class LiasseCodeSurLigneVoisineTests
{
    [Fact]
    public void Le_zero_de_case_vide_de_la_voie_voisine_porte_toujours_la_reserve_a_verifier_et_son_motif()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive().Lire(), 262);

        Assert.Equal(0m, v.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
        Assert.Contains("ligne voisine", v.Motif ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_code_a_exactement_sept_points_du_libelle_est_encore_voisin()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive { YCode262 = 534 }.Lire(), 262);

        Assert.Equal(0m, v.Valeur);
    }

    [Fact]
    public void Un_code_a_plus_de_sept_points_du_libelle_n_est_pas_voisin_et_rien_n_est_lu()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive { YCode262 = 535 }.Lire(), 262);

        Assert.Null(v.Valeur);
    }

    [Fact]
    public void Une_ligne_de_libelle_qui_porte_deja_un_code_n_active_pas_la_voie_du_code_voisin()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive { CodeSurLigneDuLibelle = "260" }.Lire(), 262);

        Assert.Null(v.Valeur);
    }

    [Fact]
    public void Un_montant_lu_par_la_voie_voisine_n_est_jamais_lu_sans_reserve()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive { Montant262 = "150", Montant264 = "3 744", Montant270 = "3 456", Montant310 = "2 556" }.Lire(), 262);

        Assert.Equal(150m, v.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
    }

    [Fact]
    public void Un_montant_apres_le_code_dont_suivant_262_sur_la_meme_sous_ligne_n_est_jamais_attribue_a_262()
    {
        // « 262 260 1 234 » : 1 234 est le montant de la case 260 ; 262 n'a aucun montant avant le code suivant.
        var v = Valeur(new LiasseEmpreintePage20Fictive { CodeApres262 = "260", Montant262 = "1 234" }.Lire(), 262);

        Assert.NotEqual(1234m, v.Valeur);
        Assert.True(v.Valeur is null || (v.Valeur == 0m && v.Confiance == NiveauConfiance.AVerifier), "ni lu à 1 234 ni lu 0 sans réserve");
    }

    [Fact]
    public void Un_montant_avant_le_code_dont_suivant_reste_lu_pour_262()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive { TexteApres262 = "77 260 1 234" }.Lire(), 262);

        Assert.Equal(77m, v.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
    }

    [Fact]
    public void Une_ligne_de_libelle_qui_porte_un_montant_non_rattache_a_gauche_du_code_ne_donne_jamais_0_pour_la_voie_voisine()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive { TexteSurLigneDuLibelle = "88" }.Lire(), 262);

        // Ni 0 (case vide) ni 88 (montant non rattaché, à gauche du code) : repli par la colonne, qui ne trouve rien.
        Assert.Null(v.Valeur);
    }

    [Fact]
    public void Un_montant_egal_au_code_262_sur_la_sous_ligne_sans_libelle_n_est_jamais_lu_0_sans_reserve_ni_pris_pour_le_montant()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive { Montant262 = "262" }.Lire(), 262);

        // Un montant égal au code est indiscernable d'un code répété : échec fermé (ambigu), jamais 262 ni 0 lu.
        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
    }

    [Fact]
    public void Deux_sous_lignes_voisines_qui_portent_le_code_sont_ambigues()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive { Code262AussiSurSousLigneBasse = true }.Lire(), 262);

        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Contains("plusieurs lignes voisines", v.Motif ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void Deux_montants_apres_le_code_sur_la_sous_ligne_sont_ambigus()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive { TexteApres262 = "150 EUR", Montant262 = "175" }.Lire(), 262);

        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Contains("plusieurs montants", v.Motif ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_motif_signale_le_montant_non_rattache_quand_le_zero_est_rendu_a_verifier()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive { Montant262 = "150", YMontant262 = 521 }.Lire(), 262);

        Assert.Equal(0m, v.Valeur);
        Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
        Assert.Contains("non rattaché", v.Motif ?? string.Empty, StringComparison.Ordinal);
    }
}
