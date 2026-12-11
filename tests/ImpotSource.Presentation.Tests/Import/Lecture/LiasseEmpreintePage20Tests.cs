using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using static ImpotSource.Presentation.Tests.Import.Lecture.LiasseFictive;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Capture J53, étape 2b (debugger) : lignes 244 et 262 de la 2033-B « non lues » sur la page 20 d'un bilan de cabinet réel. PDF fictifs générés en mémoire (<see cref="LiasseEmpreintePage20Fictive"/>) aux positions
/// de l'empreinte anonymisée ; montants inventés. Cause établie pour 262 : le libellé « Autres charges » est seul sur sa ligne (y = 527), le code 262 est sur la sous-ligne « Dont provisions… » 6 points au-dessus
/// (y = 533) ; la ligne du libellé ne porte donc pas le code, le moteur passe au repli par la colonne (<c>AssocierCodeConfirme</c>), ne trouve aucun montant sur la ligne du libellé et rend « aucun montant sous
/// l'en-tête de colonne » : poste sans valeur, contrôle 264 non évaluable. Pour 244, la mise en page de l'empreinte (parenthèse puis trois nombres, montant à x = 536) est lue : la cause n'est pas dans ces positions.
/// </summary>
public class LiasseEmpreintePage20Tests
{
    [Fact]
    public void La_ligne_262_dont_le_code_est_sur_la_sous_ligne_Dont_au_dessus_du_libelle_et_sans_montant_est_une_case_vide_lue_0()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive().Lire(), 262);

        // Formulaire 2033-B-SD : la case 262 est la case du montant de la ligne « Autres charges » ; vide = 0 (D56, lecture V241). Le code « dont » 259 imprimé sur la même sous-ligne n'est jamais un montant.
        Assert.Equal(0m, v.Valeur);
        Assert.NotEqual(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
    }

    [Fact]
    public void La_ligne_262_dont_le_code_et_le_montant_sont_sur_la_sous_ligne_Dont_au_dessus_du_libelle_est_lue_a_ce_montant()
    {
        var page = new LiasseEmpreintePage20Fictive { Montant262 = "150", YMontant262 = 533, Montant264 = "3 744", Montant270 = "3 456", Montant310 = "2 556" };

        var r = page.Lire();

        Assert.Equal(150m, Valeur(r, 262).Valeur);
        Assert.All(r.Document!.Controles, c => Assert.True(c.Evaluable && c.Reussi, c.Id));
    }

    [Fact]
    public void Sur_la_mise_en_page_de_la_page_20_le_controle_du_total_des_charges_est_evaluable_et_reussi()
    {
        var r = new LiasseEmpreintePage20Fictive().Lire();

        Assert.True(r.EstReconnu, r.Motif + " " + r.Message);
        var nonLues = r.Document!.Valeurs.Where(v => v.PosteId.StartsWith("b-", StringComparison.Ordinal) && v.Valeur is null).Select(v => v.PosteId + " : " + v.Motif).ToList();
        Assert.True(nonLues.Count == 0, string.Join(" | ", nonLues));
        var total = r.Document.Controles.Single(c => c.Id == "b-264-somme");
        Assert.True(total.Evaluable, "b-264-somme non évaluable");
        Assert.True(total.Reussi, "b-264-somme en écart");
        Assert.True(r.Document.Controles.Single(c => c.Id == "b-310-resultat") is { Evaluable: true, Reussi: true });
    }

    // --- Gardes (vertes aujourd'hui) : le correctif de 262 ne doit pas les faire tomber -------------------------------------------------------

    [Fact]
    public void Garde_la_ligne_244_suivie_d_une_parenthese_puis_de_trois_nombres_est_lue_au_montant_qui_suit_le_code_meme_hors_de_la_colonne_habituelle()
    {
        var v = Valeur(new LiasseEmpreintePage20Fictive().Lire(), 244);

        // Code « dont » 243 à x = 416, code 244 à x = 486, montant à x ≈ 536 (court, aligné à droite) : le montant est le premier après le code de ligne, la colonne n'intervient pas.
        Assert.Equal(1234m, v.Valeur);
    }

    [Fact]
    public void Garde_un_nombre_dans_la_colonne_des_montants_sur_la_sous_ligne_Dont_basse_n_est_jamais_lu_0_sans_reserve_pour_262()
    {
        var page = new LiasseEmpreintePage20Fictive { Montant262 = "150", YMontant262 = 521 };

        var v = Valeur(page.Lire(), 262);

        // Un nombre à droite du code sur la sous-ligne basse (portée par le code « dont » 260) : soit il n'est pas rattaché (aucune valeur), soit il l'est avec réserve ; jamais un 0 « lu ».
        Assert.False(v.Valeur == 0m && v.Confiance == NiveauConfiance.Lu, "262 lu 0 alors qu'un montant non rattaché est à 6 points");
    }
}
