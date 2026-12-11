using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>Contrôles de cohérence en langage courant (J37b) : un résumé d'une ligne et, par contrôle, un intitulé et une phrase ; la formule complète reste dans Libelle (détail).</summary>
public class ControlesRelectureTests
{
    private static RelectureImport Relecture(LiasseFictive liasse)
    {
        var resultat = LiasseFictive.Lire(liasse);
        Assert.True(resultat.EstReconnu, resultat.Message);
        return new RelectureImport(resultat.Document!, new ModuleIr(new MainViewModel(Outils.Parametres)));
    }

    private static LigneControle Controle(RelectureImport r, string debutIntitule) => Assert.Single(r.Controles, c => c.Intitule.StartsWith(debutIntitule, StringComparison.Ordinal));

    [Fact]
    public void Le_resume_compte_tous_les_controles_reussis_et_omet_les_categories_vides()
    {
        var r = Relecture(new LiasseFictive());

        Assert.Equal("Contrôles de cohérence : 11 réussis", r.ResumeControles);
    }

    [Fact]
    public void Le_resume_compte_non_evaluables_et_ecarts_y_compris_un_controle_informatif_selon_son_resultat_reel()
    {
        var l = new LiasseFictive();
        l.CodesRemplaces[540] = "5l0";
        l.CodesRemplaces[560] = "5l0";
        l.B[254] = "1 500";
        var r = Relecture(l);

        Assert.Equal("Contrôles de cohérence : 8 réussis, 1 non évaluable, 2 en écart", r.ResumeControles);
    }

    [Fact]
    public void Le_resume_compte_les_ecarts_hors_tolerance_et_omet_la_categorie_non_evaluable()
    {
        var l = new LiasseFictive();
        l.B[264] = "3 100";
        var r = Relecture(l);

        Assert.Equal("Contrôles de cohérence : 8 réussis, 3 en écart", r.ResumeControles);
    }

    [Fact]
    public void Un_controle_non_evaluable_dit_combien_de_lignes_ne_sont_pas_lues()
    {
        var l = new LiasseFictive();
        l.CodesRemplaces[540] = "5l0";
        l.CodesRemplaces[560] = "5l0";
        var c = Controle(Relecture(l), "Total, amortissements au début d'exercice");

        Assert.Equal("Total, amortissements au début d'exercice : non vérifiable, 2 lignes non lues : Installations générales, amortissements au début d'exercice (540) ; Autres immobilisations corporelles, amortissements au début d'exercice (560)", c.Phrase);
        Assert.StartsWith("2033-C cadre II : total, amortissements au début d'exercice = ", c.Libelle, StringComparison.Ordinal);
        Assert.Contains("non évaluable", c.Resultat, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_seule_ligne_non_lue_est_au_singulier()
    {
        var l = new LiasseFictive();
        l.CodesRemplaces[540] = "5l0";
        var c = Controle(Relecture(l), "Total, amortissements au début d'exercice");

        Assert.Equal("Total, amortissements au début d'exercice : non vérifiable, 1 ligne non lue : Installations générales, amortissements au début d'exercice (540)", c.Phrase);
    }

    [Fact]
    public void La_phrase_non_verifiable_nomme_au_plus_cinq_lignes_puis_compte_les_autres()
    {
        var noms = Enumerable.Range(1, 7).Select(i => "Ligne " + i).ToList();

        var phrase = TextesRelecture.PhraseNonVerifiable(noms);

        Assert.Equal("non vérifiable, 7 lignes non lues : Ligne 1 ; Ligne 2 ; Ligne 3 ; Ligne 4 ; Ligne 5 ; … et 2 autres", phrase);
        Assert.Equal("non vérifiable, 5 lignes non lues : Ligne 1 ; Ligne 2 ; Ligne 3 ; Ligne 4 ; Ligne 5", TextesRelecture.PhraseNonVerifiable(noms.Take(5).ToList()));
    }

    [Fact]
    public void Le_compte_des_lignes_non_nommees_s_accorde_au_singulier()
    {
        var noms = Enumerable.Range(1, 6).Select(i => "Ligne " + i).ToList();

        Assert.Equal("non vérifiable, 6 lignes non lues : Ligne 1 ; Ligne 2 ; Ligne 3 ; Ligne 4 ; Ligne 5 ; … et 1 autre", TextesRelecture.PhraseNonVerifiable(noms));
    }

    [Fact]
    public void Un_controle_non_evaluable_nomme_la_ligne_non_lue_avec_son_code_sans_aucun_montant()
    {
        var l = new LiasseFictive();
        l.CodesRemplaces[262] = "2l2";
        var c = Controle(Relecture(l), "Total des charges");

        Assert.Contains("1 ligne non lue : Autres charges (262)", c.Phrase, StringComparison.Ordinal);
        Assert.DoesNotContain("€", c.Phrase, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_controle_reussi_se_dit_en_un_mot()
    {
        var c = Controle(Relecture(new LiasseFictive()), "Total des produits d'exploitation hors TVA (I)");

        Assert.Equal("Total des produits d'exploitation hors TVA (I) : réussi", c.Phrase);
    }

    [Fact]
    public void Un_ecart_hors_tolerance_donne_le_montant_de_l_ecart_et_un_controle_informatif_est_prefixe()
    {
        var l = new LiasseFictive();
        l.B[254] = "1 500";
        var r = Relecture(l);

        Assert.Equal("Total des charges d'exploitation (II) : en écart de 60 €", Controle(r, "Total des charges d'exploitation (II)").Phrase);
        Assert.Equal("Informatif : Total, dotations de l'exercice : en écart de 60 €", Assert.Single(r.Controles, c => c.Phrase.StartsWith("Informatif", StringComparison.Ordinal)).Phrase);
    }

    [Fact]
    public void Un_ecart_d_arrondi_tolere_reste_un_succes()
    {
        var l = new LiasseFictive();
        l.B[264] = "3 061";
        var c = Controle(Relecture(l), "Total des charges d'exploitation (II)");

        Assert.Equal("Total des charges d'exploitation (II) : réussi", c.Phrase);
    }

    [Fact]
    public void Sans_controle_le_resume_est_vide()
    {
        var document = LiasseFictive.Lire(new LiasseFictive()).Document! with { Controles = [] };
        var vide = new RelectureImport(document, new ModuleIr(new MainViewModel(Outils.Parametres)));

        Assert.Equal(string.Empty, vide.ResumeControles);
    }
}
