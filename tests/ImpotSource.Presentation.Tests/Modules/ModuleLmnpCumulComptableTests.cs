using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Regles;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// J23b, point 5 : champ facultatif « Cumul des amortissements du comptable au 31/12/N-1 » (par bien), contrôle seulement : l'écart (cumul calculé − cumul saisi) est affiché dans un petit tableau
/// à côté de la 2033-C ; aucun calcul n'en dépend. Seuil de la note « écart faible » = un mois d'annuités pleines du bien : choix de présentation, sans effet de calcul. Foyers fictifs.
/// </summary>
public class ModuleLmnpCumulComptableTests
{
    private const string NoteFaible = "Écart faible : il peut venir du décompte des jours de la première année (cas V105, voir l'onglet Aide, limites de l'outil).";
    private const string NoteImportant = "Écart important : une valeur, une durée ou une date de mise en service diffère en général de celles du comptable.";

    /// <summary>Fichier écrit par la version 0.22.1 (aucun champ de cumul du comptable) pour un bien et une immobilisation.</summary>
    private const string Fichier0221 =
        "{\"optionFrais\":\"incorporation\",\"biens\":[{\"libelle\":\"Studio\",\"titulaire\":\"declarant1\",\"loyers\":\"6 000\",\"immobilisations\":" +
        "[{\"libelle\":\"Murs\",\"nature\":\"construction\",\"valeur\":\"20 000\",\"dureeAnnees\":\"20\",\"miseEnService\":\"01/01/2025\"}]}]}";

    /// <summary>Bien du guide (partie B, G3) : cumul calculé au 31/12/2024 de 24 841,88 ; annuités pleines 4 513,33 (un mois : 376,11).</summary>
    private static (ModuleLmnp Module, BienSaisie Bien) G3()
    {
        var module = new ModuleLmnp(FabriqueParametres.Lmnp(2025)) { OptionFrais = OptionFraisAcquisition.Charge };
        var bien = module.AjouterBien();
        bien.Libelle.Texte = "T2 avenue des Tilleuls";
        bien.Loyers.Texte = "9 600";
        void Immo(string libelle, NatureImmobilisation nature, string valeur, string? duree)
        {
            var i = bien.AjouterImmobilisation();
            i.Libelle.Texte = libelle;
            i.Nature = nature;
            i.Valeur.Texte = valeur;
            if (duree is not null)
            {
                i.DureeAnnees.Texte = duree;
            }

            i.MiseEnService.Texte = "01/07/2019";
        }

        Immo("Terrain", NatureImmobilisation.Terrain, "21 000", null);
        Immo("Gros œuvre", NatureImmobilisation.Construction, "84 000", "50");
        Immo("Agencements et équipements", NatureImmobilisation.AgencementsTravaux, "35 000", "15");
        Immo("Mobilier", NatureImmobilisation.Mobilier, "5 000", "10");
        return (module, bien);
    }

    [Fact]
    public void Le_champ_a_le_libelle_exact_et_est_facultatif()
    {
        var (_, bien) = G3();
        Assert.Equal("Cumul des amortissements du comptable au 31/12/2024", bien.CumulComptable.Libelle);
        Assert.Equal(TypeChampLmnp.Montant, bien.CumulComptable.Type);
        Assert.False(bien.CumulComptable.Obligatoire);
        Assert.False(bien.CumulComptable.HasErreur);
    }

    [Fact]
    public void L_annee_du_libelle_est_l_exercice_moins_un_calculee_jamais_ecrite_en_dur()
    {
        var p = FabriqueParametres.Lmnp(2025);
        var autre = new ParametresLmnp(2026, p.SeuilMicroRecettes, p.SeuilMicroTourismeNonClasse, p.TauxAbattement50, p.TauxAbattement30, p.MinimumAbattement, p.SeuilLmp, p.DureeReportAnnees, p.SeuilCotisationsSociales);
        Assert.Equal("Cumul des amortissements du comptable au 31/12/2025", new ModuleLmnp(autre).AjouterBien().CumulComptable.Libelle);
    }

    [Fact]
    public void Champ_vide_aucun_controle_n_est_affiche()
    {
        var (module, _) = G3();
        Assert.True(module.EstCalcule);
        Assert.Empty(module.ControleCumulComptable);
        Assert.False(module.AControleCumulComptable);
    }

    [Fact]
    public void Le_cumul_du_guide_24_823_33_donne_un_ecart_de_18_55_et_la_note_V105()
    {
        var (module, bien) = G3();
        bien.CumulComptable.Texte = "24 823,33";
        var ligne = Assert.Single(module.ControleCumulComptable);
        Assert.Equal("T2 avenue des Tilleuls", ligne.Bien);
        Assert.Equal(Formats.Euros(24841.88m), ligne.AmortDebutCalcule);
        Assert.Equal(Formats.Euros(24823.33m), ligne.CumulComptable);
        Assert.Equal(Formats.Euros(18.55m), ligne.Ecart);
        Assert.Contains("18,55", ligne.Ecart, StringComparison.Ordinal);
        Assert.Equal(NoteFaible, ligne.Note);
        Assert.True(module.AControleCumulComptable);
    }

    [Fact]
    public void L_ecart_est_signe_et_la_note_faible_vaut_dans_les_deux_sens()
    {
        var (module, bien) = G3();
        bien.CumulComptable.Texte = "24 860";
        var ligne = Assert.Single(module.ControleCumulComptable);
        Assert.Equal(Formats.Euros(-18.12m), ligne.Ecart);
        Assert.Equal(NoteFaible, ligne.Note);
    }

    [Fact]
    public void Un_ecart_superieur_a_un_mois_d_annuites_donne_la_note_neutre()
    {
        var (module, bien) = G3();
        bien.CumulComptable.Texte = "20 000";
        var ligne = Assert.Single(module.ControleCumulComptable);
        Assert.Equal(Formats.Euros(4841.88m), ligne.Ecart);
        Assert.Equal(NoteImportant, ligne.Note);
    }

    [Fact]
    public void Le_seuil_est_un_mois_d_annuites_pleines_376_11_est_faible_376_12_est_important()
    {
        var (module, bien) = G3();
        bien.CumulComptable.Texte = "24 465,77";
        Assert.Equal(Formats.Euros(376.11m), Assert.Single(module.ControleCumulComptable).Ecart);
        Assert.Equal(NoteFaible, module.ControleCumulComptable[0].Note);
        bien.CumulComptable.Texte = "24 465,76";
        Assert.Equal(Formats.Euros(376.12m), Assert.Single(module.ControleCumulComptable).Ecart);
        Assert.Equal(NoteImportant, module.ControleCumulComptable[0].Note);
    }

    [Fact]
    public void Un_ecart_nul_n_affiche_aucune_note()
    {
        var (module, bien) = G3();
        bien.CumulComptable.Texte = "24 841,88";
        var ligne = Assert.Single(module.ControleCumulComptable);
        Assert.Equal(Formats.Euros(0m), ligne.Ecart);
        Assert.Equal(string.Empty, ligne.Note);
    }

    [Fact]
    public void Le_controle_ne_change_aucun_resultat()
    {
        var (module, bien) = G3();
        var avant = (module.ResultatsBiens.Single(), module.Immobilisations2033C.Single(l => l.Libelle == "Total"), module.CumulPratiqueTotal);
        bien.CumulComptable.Texte = "20 000";
        Assert.Equal(avant.Item1, module.ResultatsBiens.Single());
        Assert.Equal(avant.Item2, module.Immobilisations2033C.Single(l => l.Libelle == "Total"));
        Assert.Equal(avant.CumulPratiqueTotal, module.CumulPratiqueTotal);
    }

    [Fact]
    public void Une_ligne_par_bien_ayant_un_cumul_saisi_seulement()
    {
        var (module, bien) = G3();
        OutilsLmnp.Bien(module, "3 000");
        bien.CumulComptable.Texte = "24 823,33";
        Assert.Equal("T2 avenue des Tilleuls", Assert.Single(module.ControleCumulComptable).Bien);
        module.Biens[1].CumulComptable.Texte = "0";
        Assert.Equal(2, module.ControleCumulComptable.Count);
        Assert.Equal("Studio", module.ControleCumulComptable[1].Bien);
    }

    [Fact]
    public void Un_cumul_invalide_met_la_saisie_en_incomplet_et_efface_le_controle()
    {
        var (module, bien) = G3();
        bien.CumulComptable.Texte = "24 823,33";
        bien.CumulComptable.Texte = "abc";
        Assert.True(bien.CumulComptable.HasErreur);
        Assert.True(module.EstIncomplet);
        Assert.Empty(module.ControleCumulComptable);
        Assert.Contains(module.Erreurs, e => e.Contexte.Contains("Cumul du comptable", StringComparison.Ordinal));
    }

    [Fact]
    public void Le_fichier_est_octet_pour_octet_celui_de_la_version_0_22_1_quand_le_champ_est_vide()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "6 000");
        Assert.Equal(Fichier0221, m.EcrireSection()!.ToJsonString());
    }

    [Fact]
    public void Un_fichier_de_la_version_0_22_1_s_ouvre_sans_cumul_du_comptable()
    {
        var m = OutilsLmnp.Nouveau();
        using var doc = JsonDocument.Parse(Fichier0221);
        m.ChargerSection(doc.RootElement);
        Assert.True(m.EstCalcule);
        Assert.Equal(string.Empty, m.Biens.Single().CumulComptable.Texte);
        Assert.Empty(m.ControleCumulComptable);
    }

    [Fact]
    public void Le_cumul_saisi_est_ecrit_puis_relu_tel_quel()
    {
        var (module, bien) = G3();
        bien.CumulComptable.Texte = "24 823,33";
        var json = module.EcrireSection()!.ToJsonString();
        Assert.Contains("\"cumulComptable\":\"24 823,33\"", json, StringComparison.Ordinal);
        var relu = new ModuleLmnp(FabriqueParametres.Lmnp(2025));
        using var doc = JsonDocument.Parse(json);
        relu.ChargerSection(doc.RootElement);
        Assert.Equal("24 823,33", relu.Biens.Single().CumulComptable.Texte);
        Assert.Equal(Formats.Euros(18.55m), Assert.Single(relu.ControleCumulComptable).Ecart);
    }

    [Fact]
    public void Une_valeur_invalide_dans_le_fichier_met_le_champ_en_erreur_comme_les_autres_champs()
    {
        var m = OutilsLmnp.Nouveau();
        using var doc = JsonDocument.Parse(Fichier0221.Replace("\"loyers\"", "\"cumulComptable\":\"12,345\",\"loyers\"", StringComparison.Ordinal));
        m.ChargerSection(doc.RootElement);
        Assert.True(m.Biens.Single().CumulComptable.HasErreur);
        Assert.True(m.EstIncomplet);
    }
}
