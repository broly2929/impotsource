using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Ce que l'écran de relecture générique montre d'un document à postes de contrôle seul et à contrôles signés (J37, étape 2a, D56) : les postes sans champ cible sont montrés sans être applicables ; les contrôles
/// donnent leurs signes, l'écart d'arrondi toléré et leur caractère informatif. Aucune modification de l'interface : le module Location meublée recevra la liasse en 2b.
/// </summary>
public class RelectureLiasseTests
{
    private static RelectureImport Relecture(LiasseFictive liasse)
    {
        var resultat = LiasseFictive.Lire(liasse);
        Assert.True(resultat.EstReconnu, resultat.Message);
        return new RelectureImport(resultat.Document!, new ModuleIr(new MainViewModel(Outils.Parametres)));
    }

    [Fact]
    public void Un_poste_de_controle_seul_est_montre_avec_sa_valeur_sans_etre_applicable_ni_retenu()
    {
        var r = Relecture(new LiasseFictive());

        var ligne = Assert.Single(r.Lignes, l => l.PosteId == "b-218");

        Assert.Equal("7200", ligne.Valeur);
        Assert.Equal(string.Empty, ligne.Code);
        Assert.Equal(LigneRelecture.MessageControleSeul, ligne.Champ);
        Assert.False(ligne.PeutRetenir);
        Assert.False(ligne.Retenir);
        Assert.Equal(LigneRelecture.MessageControleSeul, ligne.Erreur);
    }

    [Fact]
    public void Un_controle_de_difference_montre_le_signe_de_chaque_terme()
    {
        var r = Relecture(new LiasseFictive());

        var c = Assert.Single(r.Controles, x => x.Libelle.StartsWith("2033-B : Résultat d'exploitation", StringComparison.Ordinal));

        Assert.Equal("2033-B : Résultat d'exploitation (I - II) = 2033-B : Total des produits d'exploitation hors TVA (I) − 2033-B : Total des charges d'exploitation (II)", c.Libelle);
        Assert.Equal("réussi : 4140 = 4140", c.Resultat);
    }

    [Fact]
    public void Un_ecart_hors_tolerance_est_un_echec_et_un_controle_informatif_est_signale_et_un_controle_informatif_est_signale()
    {
        var l = new LiasseFictive();
        l.B[264] = "3 061";
        l.B[254] = "1 500";
        var r = Relecture(l);

        var somme = Assert.Single(r.Controles, x => x.Libelle.StartsWith("2033-B : Total des charges d'exploitation (II) =", StringComparison.Ordinal));
        var informatif = Assert.Single(r.Controles, x => x.Resultat.StartsWith("informatif", StringComparison.Ordinal));

        Assert.Equal("en échec : 3061 ≠ 3120", somme.Resultat);
        Assert.Equal("informatif — en échec : 1440 ≠ 1500", informatif.Resultat);
    }

    [Fact]
    public void Un_ecart_d_arrondi_dans_la_tolerance_est_un_succes_qui_le_dit()
    {
        var l = new LiasseFictive();
        l.B[264] = "3 061";
        var r = Relecture(l);

        var somme = Assert.Single(r.Controles, x => x.Libelle.StartsWith("2033-B : Total des charges d'exploitation (II) =", StringComparison.Ordinal));

        Assert.Equal("réussi : 3061 ≈ 3060 (écart d'arrondi de 1 € toléré, au plus 6 €)", somme.Resultat);
    }
}
