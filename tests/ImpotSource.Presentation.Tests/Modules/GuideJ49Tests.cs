using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Modules;

namespace ImpotSource.Presentation.Tests;

/// <summary>J49 (étape 2) : guide de la taxe foncière embarqué tel quel, glossaire de l'impôt sur le revenu en blocs d'aide, titres des fenêtres d'aide. Aucun texte fiscal nouveau.</summary>
public class GuideJ49Tests
{
    private static string Racine()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null && !File.Exists(Path.Combine(dossier.FullName, "ImpotSource.sln")))
        {
            dossier = dossier.Parent;
        }

        return dossier?.FullName ?? throw new InvalidOperationException("Racine du dépôt introuvable.");
    }

    private static string Normaliser(string s) => s.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    [Fact]
    public void La_ressource_embarquee_du_guide_de_la_taxe_fonciere_est_identique_au_fichier()
    {
        var fichier = Normaliser(File.ReadAllText(Path.Combine(Racine(), "docs", "guide", "guide-taxe-fonciere.md")));
        Assert.False(string.IsNullOrWhiteSpace(GuideTaxeFonciere.Texte));
        Assert.Equal(fichier, Normaliser(GuideTaxeFonciere.Texte));
    }

    [Fact]
    public void Le_guide_de_la_taxe_fonciere_est_expose_en_blocs_par_le_module()
    {
        var module = OutilsTaxeFonciere.Nouveau();
        Assert.NotEmpty(module.Guide);
        Assert.IsType<BlocTitre>(module.Guide[0]);
        Assert.Same(GuideTaxeFonciere.Blocs, module.Guide);
    }

    [Fact]
    public void Le_glossaire_de_l_IR_est_montre_en_blocs_un_titre_par_terme_puis_mot_simple_explication_et_source()
    {
        var module = new ModuleIr(new MainViewModel(Outils.Parametres));
        var entrees = module.Parcours.Glossaire.Entrees;
        Assert.NotEmpty(entrees);
        Assert.Equal(entrees.Count * 4, module.Aide.Count);
        for (var i = 0; i < entrees.Count; i++)
        {
            Assert.Equal(new BlocTitre(2, entrees[i].Terme), module.Aide[4 * i]);
            Assert.Equal(new BlocParagraphe(entrees[i].MotSimple), module.Aide[(4 * i) + 1]);
            Assert.Equal(new BlocParagraphe(entrees[i].Explication), module.Aide[(4 * i) + 2]);
            Assert.Equal(new BlocParagraphe(entrees[i].SourceAffichee), module.Aide[(4 * i) + 3]);
        }
    }

    [Fact]
    public void Chaque_fenetre_d_aide_a_son_titre_et_son_nom_accessible()
    {
        var ir = new ModuleIr(new MainViewModel(Outils.Parametres));
        Assert.Equal("Glossaire de l'impôt sur le revenu", ir.TitreFenetreAide);
        Assert.Equal(ir.TitreFenetreAide, ir.NomFenetreAide);
        var lmnp = new ModuleLmnp();
        Assert.Equal("Aide — Location meublée", lmnp.TitreFenetreAide);
        Assert.Equal("Guide d'utilisation du module Location meublée", lmnp.NomFenetreAide);
    }
}
