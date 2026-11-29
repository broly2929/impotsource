using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Enregistrement.Disque;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>Dossier temporaire hors du dépôt, supprimé à la fin du test.</summary>
internal sealed class DossierTemporaire : IDisposable
{
    public DossierTemporaire()
    {
        Chemin = Path.Combine(Path.GetTempPath(), "impotsource-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Chemin);
        Assert.False(SousUnDepot(Chemin), "le dossier temporaire ne doit pas être sous un dépôt git : " + Chemin);
    }

    public string Chemin { get; }

    public string Racine => Path.Combine(Chemin, "AppData");

    public string Dossier => Path.Combine(Racine, "ImpotSource");

    public StockageLocal Stockage() => new(Racine);

    public static bool SousUnDepot(string chemin)
    {
        for (var d = new DirectoryInfo(chemin); d is not null; d = d.Parent)
        {
            if (Directory.Exists(Path.Combine(d.FullName, ".git")) || File.Exists(Path.Combine(d.FullName, ".git")))
            {
                return true;
            }
        }

        return false;
    }

    public static string RacineDuDepot()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null && !File.Exists(Path.Combine(dossier.FullName, "ImpotSource.sln")))
        {
            dossier = dossier.Parent;
        }

        return dossier?.FullName ?? throw new InvalidOperationException("Racine du dépôt introuvable.");
    }

    public void Dispose() => Directory.Delete(Chemin, recursive: true);
}

public class StockageLocalTests
{
    private static readonly byte[] Octets = [1, 2, 3, 4, 5];

    private static MotifErreur Motif(Action action) => Assert.Throws<EnregistrementException>(action).Motif;

    [Fact]
    public void Le_dossier_racine_est_ImpotSource_sous_la_racine_injectee_et_n_est_pas_cree_a_la_construction()
    {
        using var t = new DossierTemporaire();
        var stockage = t.Stockage();
        Assert.Equal(t.Dossier, stockage.DossierRacine);
        Assert.False(Directory.Exists(t.Racine));
    }

    [Fact]
    public void Ecriture_cree_le_dossier_et_ecrit_le_fichier_sans_laisser_de_temporaire()
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Dossier, "foyer.impotsource");
        t.Stockage().Ecrire(chemin, Octets);
        Assert.Equal(Octets, File.ReadAllBytes(chemin));
        Assert.Equal([chemin], Directory.GetFileSystemEntries(t.Dossier));
    }

    [Fact]
    public void Les_sous_dossiers_sont_admis_et_crees()
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Dossier, "2025", "famille", "foyer.impotsource");
        t.Stockage().Ecrire(chemin, Octets);
        Assert.Equal(Octets, File.ReadAllBytes(chemin));
    }

    [Fact]
    public void Un_chemin_normalise_qui_reste_dans_le_dossier_est_admis()
    {
        using var t = new DossierTemporaire();
        t.Stockage().Ecrire(Path.Combine(t.Dossier, "a", "..", "b.impotsource"), Octets);
        Assert.Equal(Octets, File.ReadAllBytes(Path.Combine(t.Dossier, "b.impotsource")));
    }

    [Fact]
    public void Un_ecrasement_remplace_le_contenu_et_un_temporaire_perime_est_ecarte()
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Dossier, "foyer.impotsource");
        var stockage = t.Stockage();
        stockage.Ecrire(chemin, Octets);
        File.WriteAllBytes(chemin + ".tmp", [9, 9, 9]);
        stockage.Ecrire(chemin, [7, 7]);
        Assert.Equal([7, 7], File.ReadAllBytes(chemin));
        Assert.False(File.Exists(chemin + ".tmp"));
    }

    [Fact]
    public void Un_echec_de_remplacement_est_traduit_en_motif_et_ne_laisse_pas_de_temporaire()
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Dossier, "foyer.impotsource");
        Directory.CreateDirectory(chemin);
        Assert.Equal(MotifErreur.EcritureImpossible, Motif(() => t.Stockage().Ecrire(chemin, Octets)));
        Assert.False(File.Exists(chemin + ".tmp"));
        Assert.True(Directory.Exists(chemin));
    }

    [Theory]
    [InlineData("..", "x.impotsource")]
    [InlineData("AppData", "x.impotsource")]
    [InlineData("AppData/ImpotSource/..", "x.impotsource")]
    [InlineData("AppData/ImpotSource/sous/../..", "x.impotsource")]
    [InlineData("AppData/ImpotSourceBis", "x.impotsource")]
    [InlineData("AppData/impotsource-autre", "x.impotsource")]
    [InlineData("AppData/Autre", "x.impotsource")]
    [InlineData("AppData/ImpotSource/../Autre", "x.impotsource")]
    public void Ecriture_hors_du_dossier_ImpotSource_refusee_sans_rien_creer(string dossierRelatifAuTemp, string nom)
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Chemin, dossierRelatifAuTemp.Replace('/', Path.DirectorySeparatorChar), nom);
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(chemin, Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().VerifierEcriture(chemin)));
        Assert.False(Directory.Exists(t.Racine));
        Assert.Empty(Directory.GetFileSystemEntries(t.Chemin));
    }

    [Fact]
    public void Ecriture_refusee_pour_un_chemin_vide_ou_invalide()
    {
        using var t = new DossierTemporaire();
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(string.Empty, Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire("  ", Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(Path.Combine(t.Dossier, "a\0b.impotsource"), Octets)));
    }

    [Theory]
    [InlineData("foyer.txt")]
    [InlineData("foyer")]
    [InlineData("foyer.impotsource.bak")]
    [InlineData("foyer.impotsource.tmp")]
    [InlineData("foyer.impotsourcex")]
    [InlineData(".impotsource")]
    [InlineData("foyer.impotsource.")]
    [InlineData("foyer.impotsource ")]
    [InlineData("foyer.impotsource..")]
    [InlineData("foyer.impotsource. .")]
    [InlineData("CON.impotsource")]
    [InlineData("nul.impotsource")]
    [InlineData("COM1.impotsource")]
    [InlineData("foyer.txt:x.impotsource")]
    [InlineData("a?b.impotsource")]
    [InlineData("a|b.impotsource")]
    [InlineData("a<b.impotsource")]
    public void Le_nom_de_fichier_doit_etre_valide_et_porter_l_extension_impotsource(string nom)
    {
        using var t = new DossierTemporaire();
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(Path.Combine(t.Dossier, nom), Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().VerifierEcriture(Path.Combine(t.Dossier, nom))));
        Assert.False(Directory.Exists(t.Racine));
    }

    [Theory]
    [InlineData("sous.")]
    [InlineData("sous ")]
    [InlineData("CON")]
    [InlineData("a:b")]
    [InlineData(".git.")]
    public void Un_dossier_intermediaire_sous_la_racine_doit_avoir_un_nom_valide(string segment)
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Dossier, segment, "foyer.impotsource");
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(chemin, Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().VerifierEcriture(chemin)));
        Assert.False(Directory.Exists(t.Racine));
    }

    [Fact]
    public void Ecriture_refusee_si_un_parent_contient_un_dossier_git()
    {
        using var t = new DossierTemporaire();
        Directory.CreateDirectory(Path.Combine(t.Racine, ".git"));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(Path.Combine(t.Dossier, "foyer.impotsource"), Octets)));
        Assert.False(Directory.Exists(t.Dossier));
    }

    [Fact]
    public void Ecriture_refusee_si_un_parent_contient_un_fichier_git_de_worktree()
    {
        using var t = new DossierTemporaire();
        Directory.CreateDirectory(t.Racine);
        File.WriteAllText(Path.Combine(t.Racine, ".git"), "gitdir: ailleurs");
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(Path.Combine(t.Dossier, "sous", "foyer.impotsource"), Octets)));
        Assert.False(Directory.Exists(t.Dossier));
    }

    [Fact]
    public void Ecriture_refusee_si_le_chemin_passe_par_un_dossier_nomme_git()
    {
        using var t = new DossierTemporaire();
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(Path.Combine(t.Dossier, ".git", "foyer.impotsource"), Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(Path.Combine(t.Dossier, ".GIT", "x", "foyer.impotsource"), Octets)));
        Assert.False(Directory.Exists(t.Racine));
    }

    [Fact]
    public void Ecriture_refusee_sous_la_racine_du_depot_courant_et_aucun_fichier_cree()
    {
        var depot = DossierTemporaire.RacineDuDepot();
        Assert.True(Directory.Exists(Path.Combine(depot, ".git")) || File.Exists(Path.Combine(depot, ".git")));
        var avant = Directory.Exists(Path.Combine(depot, "ImpotSource"));
        var stockage = new StockageLocal(depot);
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => stockage.Ecrire(Path.Combine(depot, "ImpotSource", "foyer.impotsource"), Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => stockage.Ecrire(Path.Combine(depot, "foyer.impotsource"), Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => stockage.Ecrire(Path.Combine(depot, "tests", "foyer.impotsource"), Octets)));
        Assert.Equal(avant, Directory.Exists(Path.Combine(depot, "ImpotSource")));
        Assert.False(File.Exists(Path.Combine(depot, "foyer.impotsource")));
    }

    // --- Lecture ----------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Lecture_depuis_n_importe_quel_dossier()
    {
        using var t = new DossierTemporaire();
        var ailleurs = Path.Combine(t.Chemin, "ailleurs", "x.bin");
        Directory.CreateDirectory(Path.GetDirectoryName(ailleurs)!);
        File.WriteAllBytes(ailleurs, Octets);
        Assert.Equal(Octets, t.Stockage().Lire(ailleurs));
    }

    [Fact]
    public void Lecture_d_un_fichier_introuvable_ou_d_un_dossier_donne_fichier_introuvable_ou_illisible()
    {
        using var t = new DossierTemporaire();
        Assert.Equal(MotifErreur.FichierIntrouvableOuIllisible, Motif(() => t.Stockage().Lire(Path.Combine(t.Chemin, "absent.impotsource"))));
        Assert.Equal(MotifErreur.FichierIntrouvableOuIllisible, Motif(() => t.Stockage().Lire(Path.Combine(t.Chemin, "absent", "x.impotsource"))));
        Assert.Equal(MotifErreur.FichierIntrouvableOuIllisible, Motif(() => t.Stockage().Lire(t.Chemin)));
        Assert.Equal(MotifErreur.FichierIntrouvableOuIllisible, Motif(() => t.Stockage().Lire(string.Empty)));
    }

    [Fact]
    public void Lecture_limitee_a_16_Mio()
    {
        using var t = new DossierTemporaire();
        var limite = Path.Combine(t.Chemin, "limite.bin");
        File.WriteAllBytes(limite, new byte[16 * 1024 * 1024]);
        Assert.Equal(16 * 1024 * 1024, t.Stockage().Lire(limite).Length);
        var trop = Path.Combine(t.Chemin, "trop.bin");
        File.WriteAllBytes(trop, new byte[(16 * 1024 * 1024) + 1]);
        var e = Assert.Throws<EnregistrementException>(() => t.Stockage().Lire(trop));
        Assert.Equal(MotifErreur.FormatNonReconnu, e.Motif);
        Assert.Contains("16 Mio", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void NomFichier_rend_le_dernier_element()
    {
        using var t = new DossierTemporaire();
        Assert.Equal("foyer.impotsource", t.Stockage().NomFichier(Path.Combine(t.Dossier, "sous", "foyer.impotsource")));
    }
}
