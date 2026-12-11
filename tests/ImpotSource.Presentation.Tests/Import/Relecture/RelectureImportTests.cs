using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.Lecture.DocumentDemo;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Écran de relecture générique (J36 étape 2b, D53) : en-tête (document, millésime, compteurs, contrôles), une ligne par poste, valeur modifiable validée comme le champ visé, case « retenir »,
/// jamais de valeur pré-remplie pour un poste non trouvé ou ambigu. Document de démonstration de l'étape 2a, module IR réel comme cible.
/// </summary>
public class RelectureImportTests
{
    private static (RelectureImport Relecture, MainViewModel Vm) Preparer(IEnumerable<(double X, double Y, string Texte)>? elements = null, params (string Code, string Texte)[] saisie)
    {
        var vm = new MainViewModel(Outils.Parametres);
        Outils.Remplir(vm, saisie);
        var resultat = Lire(elements ?? Elements());
        Assert.True(resultat.EstReconnu, resultat.Message);
        return (new RelectureImport(resultat.Document!, new ModuleIr(vm)), vm);
    }

    private static LigneRelecture Ligne(RelectureImport r, string poste) => Assert.Single(r.Lignes, l => l.PosteId == poste);

    // --- En-tête -----------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void L_en_tete_donne_le_document_reconnu_le_millesime_et_les_compteurs_par_niveau()
    {
        var (r, _) = Preparer();

        Assert.Equal("Relevé de démonstration", r.Titre);
        Assert.Equal(2025, r.Millesime);
        Assert.Equal("Revenus 2025", r.MillesimeAffiche);
        Assert.Equal("Lu : 2 — À vérifier : 2 — Non trouvé ou ambigu : 1", r.Compteurs);
        Assert.Equal(2, r.NombreLus);
        Assert.Equal(2, r.NombreAVerifier);
        Assert.Equal(1, r.NombreNonTrouves);
    }

    [Fact]
    public void Un_controle_reussi_est_affiche_avec_ses_termes_et_les_postes_en_mots_simples()
    {
        var (r, _) = Preparer();

        var c = Assert.Single(r.Controles);
        Assert.Equal("réussi : 72500 = 72500", c.Resultat);
        Assert.Equal("Total du relevé (poste de contrôle de démonstration) = Salaires du déclarant 1 + Pensions et retraites du déclarant 1 + Salaires du déclarant 2", c.Libelle);
        Assert.Equal(
            ["Salaires du déclarant 1 : 42000", "Pensions et retraites du déclarant 1 : 12000", "Salaires du déclarant 2 : 18500"],
            c.Termes.ToArray());
    }

    [Fact]
    public void Un_controle_en_echec_et_un_controle_non_evaluable_sont_decrits_sans_rien_corriger()
    {
        var (echec, _) = Preparer(Elements(total: "70 000"));
        var sansTerme = Elements();
        sansTerme.RemoveAll(e => e.Texte == "18 500");
        var (nonEvaluable, _) = Preparer(sansTerme);

        Assert.Equal("en échec : 70000 ≠ 72500", Assert.Single(echec.Controles).Resultat);
        var c = Assert.Single(nonEvaluable.Controles);
        Assert.Equal("non évaluable : au moins un poste n'a pas de valeur", c.Resultat);
        Assert.Contains("Salaires du déclarant 2 : non trouvé", c.Termes);
    }

    // --- Lignes ------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Une_ligne_par_poste_dans_l_ordre_du_descripteur_avec_poste_champ_source_page_et_confiance()
    {
        var (r, _) = Preparer();

        Assert.Equal(["salaires", "pensions", "salaires-conjoint", "total", "frais-reels"], r.Lignes.Select(l => l.PosteId).ToArray());
        var l = Ligne(r, "salaires");
        Assert.Equal("Salaires du déclarant 1", l.Poste);
        Assert.Equal("1AJ", l.Code);
        Assert.Equal("Salaires — déclarant 1", l.Champ);
        Assert.Equal("42000", l.Valeur);
        Assert.Equal("Salaires et traitements", l.LibelleSource);
        Assert.Equal("1", l.PageAffichee);
        Assert.Equal(NiveauConfiance.Lu, l.Confiance);
        Assert.Equal("lu", l.ConfianceAffichee);
        Assert.Equal("à vérifier", Ligne(r, "pensions").ConfianceAffichee);
        Assert.Equal(string.Empty, l.AncienneValeur);
    }

    [Fact]
    public void Les_lignes_lues_et_a_verifier_sont_cochees_par_defaut_les_non_trouvees_ne_le_sont_pas()
    {
        var (r, _) = Preparer();

        Assert.True(Ligne(r, "salaires").Retenir);
        Assert.True(Ligne(r, "pensions").Retenir);
        Assert.True(Ligne(r, "total").Retenir);
        var absente = Ligne(r, "frais-reels");
        Assert.False(absente.Retenir);
        Assert.False(absente.PeutRetenir);
        Assert.Equal(string.Empty, absente.Valeur);
        Assert.Equal("non trouvé", absente.ConfianceAffichee);
        Assert.Equal(4, r.NombreRetenues);
        Assert.True(r.PeutAppliquer);
    }

    [Fact]
    public void L_ancienne_valeur_du_champ_est_montree_quand_il_n_est_pas_vide()
    {
        var (r, _) = Preparer(null, ("1AJ", "30 000"));

        Assert.Equal("30000", Ligne(r, "salaires").AncienneValeur);
        Assert.Equal(string.Empty, Ligne(r, "pensions").AncienneValeur);
    }

    [Fact]
    public void Un_poste_ambigu_montre_ses_candidats_sans_valeur_pre_remplie_ni_case_cochee()
    {
        var elements = Elements();
        elements.Add((40, 600, "Salaires et traitements"));
        elements.Add((300, 600, "43 000"));
        var (r, _) = Preparer(elements);

        var l = Ligne(r, "salaires");
        Assert.Equal(string.Empty, l.Valeur);
        Assert.Equal("ambigu", l.ConfianceAffichee);
        Assert.Equal("Candidats : 42000 ; 43000", l.CandidatsAffiches);
        Assert.False(l.Retenir);
        Assert.False(l.PeutRetenir);
    }

    [Fact]
    public void Toute_ligne_qui_n_est_pas_lue_dit_pourquoi_dans_son_motif()
    {
        const string total = "Total du relevé (poste de contrôle de démonstration)";
        var (normal, _) = Preparer();
        var (cabinet, _) = Preparer(Elements(libelleSalaires: "Total des salaires"));
        var (echec, _) = Preparer(Elements(total: "70 000"));
        var sansTerme = Elements();
        sansTerme.RemoveAll(e => e.Texte == "18 500");
        var (nonEvaluable, _) = Preparer(sansTerme);
        var ambigus = Elements();
        ambigus.Add((40, 600, "Salaires et traitements"));
        ambigus.Add((300, 600, "43 000"));
        var (ambigu, _) = Preparer(ambigus);

        Assert.Equal(string.Empty, Ligne(normal, "salaires").Motif);
        Assert.Equal("association par colonne, à vérifier", Ligne(normal, "pensions").Motif);
        Assert.Equal("synonyme constaté sur empreinte, à vérifier", Ligne(normal, "total").Motif);
        Assert.Equal("synonyme de cabinet, à vérifier", Ligne(cabinet, "salaires").Motif);
        Assert.Contains("contrôle de cohérence en échec : " + total, Ligne(echec, "salaires").Motif, StringComparison.Ordinal);
        Assert.Contains("contrôle de cohérence en échec : " + total, Ligne(echec, "total").Motif, StringComparison.Ordinal);
        Assert.Contains("contrôle de cohérence non évaluable : " + total, Ligne(nonEvaluable, "salaires").Motif, StringComparison.Ordinal);
        Assert.Equal("libellé non trouvé dans le document", Ligne(normal, "frais-reels").Motif);
        Assert.Equal("ambigu : plusieurs occurrences du libellé aux montants différents ou illisibles", Ligne(ambigu, "salaires").Motif);
    }

    [Fact]
    public void La_consigne_est_neutre_et_ne_donne_aucun_ordre()
    {
        Assert.StartsWith("Chaque valeur est à vérifier avant d'appliquer.", TextesRelecture.Consigne, StringComparison.Ordinal);
        Assert.DoesNotContain("Vérifiez", TextesRelecture.Consigne, StringComparison.Ordinal);
    }

    // --- Valeur modifiable -------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Une_ligne_non_trouvee_devient_cochable_quand_une_valeur_valide_est_saisie_mais_n_est_pas_cochee_d_office()
    {
        var (r, _) = Preparer();
        var l = Ligne(r, "frais-reels");

        l.Valeur = "1 500";

        Assert.True(l.PeutRetenir);
        Assert.False(l.Retenir);
        Assert.Equal("1500", l.TexteAEcrire);
        l.Retenir = true;
        Assert.True(l.Retenir);
        Assert.Equal(5, r.NombreRetenues);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("12a3")]
    [InlineData("-5")]
    [InlineData("(1 500)")]
    [InlineData("12,5")]
    public void Une_valeur_vide_illisible_ou_refusee_par_le_champ_empeche_de_retenir_la_ligne(string saisie)
    {
        var (r, _) = Preparer();
        var l = Ligne(r, "frais-reels");

        l.Valeur = saisie;
        l.Retenir = true;

        Assert.False(l.PeutRetenir);
        Assert.False(l.Retenir);
        Assert.Null(l.TexteAEcrire);
        if (saisie.Length > 0)
        {
            Assert.NotNull(l.Erreur);
        }
    }

    [Fact]
    public void Modifier_une_ligne_cochee_en_valeur_invalide_la_decoche_et_met_a_jour_le_bouton_Appliquer()
    {
        var (r, _) = Preparer();
        var l = Ligne(r, "salaires");
        var notifies = new List<string>();
        r.PropertyChanged += (_, e) => notifies.Add(e.PropertyName ?? string.Empty);

        l.Valeur = "abc";

        Assert.False(l.Retenir);
        Assert.Equal(3, r.NombreRetenues);
        Assert.Contains(nameof(RelectureImport.NombreRetenues), notifies);
        Assert.Contains(nameof(RelectureImport.PeutAppliquer), notifies);
        l.Valeur = "41 000";
        Assert.True(l.PeutRetenir);
        Assert.False(l.Retenir);
        Assert.Equal("41000", l.TexteAEcrire);
    }

    [Fact]
    public void Appliquer_n_est_pas_possible_quand_rien_n_est_coche()
    {
        var (r, _) = Preparer();
        Assert.True(r.PeutAppliquer);

        foreach (var l in r.Lignes)
        {
            l.Retenir = false;
        }

        Assert.Equal(0, r.NombreRetenues);
        Assert.False(r.PeutAppliquer);
    }

    [Fact]
    public void Une_valeur_lue_avec_des_decimales_est_montree_telle_quelle_mais_refusee_par_le_champ_sans_arrondi()
    {
        var (r, _) = Preparer(Elements(salaires: "42 000,50 €"));

        var l = Ligne(r, "salaires");
        Assert.Equal("42000,50", l.Valeur);
        Assert.NotNull(l.Erreur);
        Assert.False(l.PeutRetenir);
        Assert.False(l.Retenir);
        l.Valeur = "42000";
        Assert.True(l.PeutRetenir);
    }

    [Fact]
    public void Un_champ_cible_inconnu_du_module_n_est_jamais_retenu()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var inconnu = Descripteur() with { Postes = Descripteur().Postes.Select(p => p.Id == "salaires" ? p with { ChampCible = "9ZZ" } : p).ToList() };
        var resultat = Lire(Elements(), inconnu);

        var r = new RelectureImport(resultat.Document!, new ModuleIr(vm));

        var l = Ligne(r, "salaires");
        Assert.False(l.Retenir);
        Assert.False(l.PeutRetenir);
        Assert.Equal("Champ cible inconnu de ce module.", l.Erreur);
        Assert.Equal("9ZZ", l.Code);
    }
}
