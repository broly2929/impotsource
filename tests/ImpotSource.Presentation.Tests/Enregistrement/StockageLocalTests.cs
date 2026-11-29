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
        Directory.CreateDirectory(Dossier);
        Assert.False(SousUnDepot(Chemin), "le dossier temporaire ne doit pas être sous un dépôt git : " + Chemin);
    }

    public string Chemin { get; }

    /// <summary>Dossier « Documents » fictif (existant), dossier par défaut des dialogues du stockage de test.</summary>
    public string Dossier => Path.Combine(Chemin, "Documents");

    public StockageLocal Stockage() => new(Dossier);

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
    public void Le_dossier_par_defaut_est_celui_injecte_et_rien_n_est_cree_a_la_construction()
    {
        using var t = new DossierTemporaire();
        var inexistant = Path.Combine(t.Chemin, "Absent");
        var stockage = new StockageLocal(inexistant);
        Assert.Equal(inexistant, stockage.DossierParDefaut);
        Assert.Equal(t.Dossier, t.Stockage().DossierParDefaut);
        Assert.False(Directory.Exists(inexistant));
    }

    [Fact]
    public void DossierDe_rend_le_dossier_du_fichier()
    {
        using var t = new DossierTemporaire();
        Assert.Equal(Path.Combine(t.Dossier, "sous"), t.Stockage().DossierDe(Path.Combine(t.Dossier, "sous", "foyer.impotsource")));
    }

    [Fact]
    public void Ecriture_ecrit_le_fichier_sans_laisser_de_temporaire()
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Dossier, "foyer.impotsource");
        t.Stockage().Ecrire(chemin, Octets);
        Assert.Equal(Octets, File.ReadAllBytes(chemin));
        Assert.Equal([chemin], Directory.GetFileSystemEntries(t.Dossier));
    }

    [Theory]
    [InlineData("Téléchargements")]
    [InlineData("Documents")]
    [InlineData("Bureau")]
    [InlineData("Documents/2025/famille/archives/anciens")]
    [InlineData("Clé USB (E)/dossier avec espaces")]
    public void Ecriture_admise_dans_n_importe_quel_dossier_existant_hors_depot_git(string dossierRelatif)
    {
        using var t = new DossierTemporaire();
        var dossier = Path.Combine(t.Chemin, dossierRelatif.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(dossier);
        var chemin = Path.Combine(dossier, "foyer.impotsource");
        t.Stockage().VerifierEcriture(chemin);
        t.Stockage().Ecrire(chemin, Octets);
        Assert.Equal(Octets, File.ReadAllBytes(chemin));
        Assert.Equal([chemin], Directory.GetFileSystemEntries(dossier));
    }

    [Fact]
    public void Un_chemin_normalise_est_admis()
    {
        using var t = new DossierTemporaire();
        Directory.CreateDirectory(Path.Combine(t.Dossier, "a"));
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
    [InlineData("Absent")]
    [InlineData("Documents/absent/profond")]
    public void Dossier_absent_donne_EcritureImpossible_sans_rien_creer(string dossierRelatif)
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Chemin, dossierRelatif.Replace('/', Path.DirectorySeparatorChar), "foyer.impotsource");
        Assert.Equal(MotifErreur.EcritureImpossible, Motif(() => t.Stockage().Ecrire(chemin, Octets)));
        Assert.Equal(MotifErreur.EcritureImpossible, Motif(() => t.Stockage().VerifierEcriture(chemin)));
        Assert.Equal([t.Dossier], Directory.GetFileSystemEntries(t.Chemin));
        Assert.Empty(Directory.GetFileSystemEntries(t.Dossier));
    }

    [Theory]
    [InlineData("foyer.impotsource")]
    [InlineData("./foyer.impotsource")]
    [InlineData("Documents/foyer.impotsource")]
    [InlineData("../foyer.impotsource")]
    public void Un_chemin_relatif_est_refuse(string relatif)
    {
        using var t = new DossierTemporaire();
        var courant = Directory.GetCurrentDirectory();
        // Le répertoire courant des tests est dans le dépôt : le motif seul ne prouve rien, le message doit être celui du refus du chemin relatif (et pas celui du dépôt git).
        foreach (var action in new Action[] { () => t.Stockage().Ecrire(relatif, Octets), () => t.Stockage().VerifierEcriture(relatif) })
        {
            var e = Assert.Throws<EnregistrementException>(action);
            Assert.Equal(MotifErreur.EmplacementRefuse, e.Motif);
            Assert.Contains("doit être absolu", e.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("git", e.Message, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Empty(Directory.GetFileSystemEntries(t.Dossier));
        Assert.Equal(courant, Directory.GetCurrentDirectory());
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
        Assert.Empty(Directory.GetFileSystemEntries(t.Dossier));
    }

    [Theory]
    [InlineData("sous.")]
    [InlineData("sous ")]
    [InlineData("CON")]
    [InlineData("a:b")]
    [InlineData(".git.")]
    public void Un_dossier_intermediaire_doit_avoir_un_nom_valide_meme_s_il_existe(string segment)
    {
        using var t = new DossierTemporaire();
        // Le dossier existe (créé par le test) : seul le nom du segment justifie le refus.
        var dossier = Path.Combine(t.Dossier, segment);
        var cree = false;
        try
        {
            Directory.CreateDirectory(dossier);
            cree = true;
        }
        catch (Exception e) when (e is IOException or ArgumentException or NotSupportedException or UnauthorizedAccessException)
        {
            // Nom impossible à créer sur cette plateforme : le refus s'applique alors a fortiori.
        }

        var chemin = Path.Combine(dossier, "foyer.impotsource");
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(chemin, Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().VerifierEcriture(chemin)));
        if (cree)
        {
            Assert.Empty(Directory.GetFileSystemEntries(dossier));
        }
    }

    [Fact]
    public void Un_nom_piegeux_dans_un_dossier_intermediaire_profond_est_refuse()
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Dossier, "CON", "sous", "foyer.impotsource");
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(chemin, Octets)));
        Assert.Empty(Directory.GetFileSystemEntries(t.Dossier));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void Ecriture_refusee_si_un_parent_contient_un_dossier_git_a_n_importe_quel_niveau(int niveauxAuDessus)
    {
        using var t = new DossierTemporaire();
        var profond = Path.Combine(t.Dossier, "a", "b", "c", "d");
        Directory.CreateDirectory(profond);
        var parent = profond;
        for (var i = 0; i < niveauxAuDessus; i++)
        {
            parent = Path.GetDirectoryName(parent)!;
        }

        Directory.CreateDirectory(Path.Combine(parent, ".git"));
        var chemin = Path.Combine(profond, "foyer.impotsource");
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(chemin, Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().VerifierEcriture(chemin)));
        Assert.Empty(Directory.GetFiles(profond));
        Assert.Empty(Directory.GetFiles(parent));
    }

    [Fact]
    public void Ecriture_refusee_si_un_parent_contient_un_fichier_git_de_worktree()
    {
        using var t = new DossierTemporaire();
        File.WriteAllText(Path.Combine(t.Dossier, ".git"), "gitdir: ailleurs");
        var sous = Path.Combine(t.Dossier, "sous", "profond");
        Directory.CreateDirectory(sous);
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(Path.Combine(sous, "foyer.impotsource"), Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(Path.Combine(t.Dossier, "foyer.impotsource"), Octets)));
        Assert.Empty(Directory.GetFiles(sous));
        Assert.Equal([Path.Combine(t.Dossier, ".git")], Directory.GetFiles(t.Dossier));
    }

    [Fact]
    public void Ecriture_refusee_si_le_chemin_passe_par_un_dossier_nomme_git()
    {
        using var t = new DossierTemporaire();
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(Path.Combine(t.Dossier, ".git", "foyer.impotsource"), Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(Path.Combine(t.Dossier, ".GIT", "x", "foyer.impotsource"), Octets)));
        Assert.Empty(Directory.GetFileSystemEntries(t.Dossier));
    }

    [Theory]
    [InlineData("")]
    [InlineData("tests")]
    [InlineData("tests/ImpotSource.Presentation.Tests/bin")]
    [InlineData("src/ImpotSource.Core")]
    public void Ecriture_refusee_sous_le_depot_courant_et_aucun_fichier_cree(string sousDossier)
    {
        var depot = DossierTemporaire.RacineDuDepot();
        Assert.True(Directory.Exists(Path.Combine(depot, ".git")) || File.Exists(Path.Combine(depot, ".git")));
        var dossier = Path.Combine(depot, sousDossier.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(Directory.Exists(dossier), dossier);
        var avant = Directory.GetFileSystemEntries(dossier);
        var stockage = new StockageLocal(depot);
        var chemin = Path.Combine(dossier, "foyer.impotsource");
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => stockage.Ecrire(chemin, Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => stockage.VerifierEcriture(chemin)));
        Assert.Equal(avant, Directory.GetFileSystemEntries(dossier));
        Assert.False(File.Exists(chemin));
        Assert.False(File.Exists(chemin + ".tmp"));
    }

    [Theory]
    [InlineData(@"\\?\C:\Users\x\foyer.impotsource")]
    [InlineData(@"\\.\C:\Users\x\foyer.impotsource")]
    [InlineData(@"//?/C:/Users/x/foyer.impotsource")]
    [InlineData(@"\\?\UNC\serveur\partage\foyer.impotsource")]
    public void Les_prefixes_de_chemin_peripherique_sont_refuses(string chemin)
    {
        using var t = new DossierTemporaire();
        foreach (var action in new Action[] { () => t.Stockage().Ecrire(chemin, Octets), () => t.Stockage().VerifierEcriture(chemin) })
        {
            var e = Assert.Throws<EnregistrementException>(action);
            Assert.Equal(MotifErreur.EmplacementRefuse, e.Motif);
            Assert.Contains("préfixe", e.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Un_chemin_absolu_avec_points_points_aboutissant_sous_un_depot_git_est_refuse()
    {
        using var t = new DossierTemporaire();
        Directory.CreateDirectory(Path.Combine(t.Chemin, "a"));
        Directory.CreateDirectory(Path.Combine(t.Chemin, "depot", ".git"));
        var chemin = Path.Combine(t.Chemin, "a", "..", "depot", "x.impotsource");
        var e = Assert.Throws<EnregistrementException>(() => t.Stockage().Ecrire(chemin, Octets));
        Assert.Equal(MotifErreur.EmplacementRefuse, e.Motif);
        Assert.Contains("git", e.Message, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(Path.Combine(t.Chemin, "depot")));
    }

    // --- Liens symboliques (D31, revue de l'étape 0) : dépôt simulé par un dossier temporaire contenant .git, hors du vrai dépôt ------------------------------

    private static string DepotSimule(DossierTemporaire t, params string[] sousDossiers)
    {
        var depot = Path.Combine(t.Chemin, "depot");
        Directory.CreateDirectory(Path.Combine(depot, ".git"));
        foreach (var sous in sousDossiers)
        {
            Directory.CreateDirectory(Path.Combine(depot, sous));
        }

        return depot;
    }

    private static void AssertRefusGit(DossierTemporaire t, string chemin)
    {
        var e = Assert.Throws<EnregistrementException>(() => t.Stockage().Ecrire(chemin, Octets));
        Assert.Equal(MotifErreur.EmplacementRefuse, e.Motif);
        Assert.Contains("git", e.Message, StringComparison.Ordinal);
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().VerifierEcriture(chemin)));
    }

    [Fact]
    public void Un_dossier_cible_qui_est_un_lien_vers_un_depot_git_est_refuse_sans_rien_ecrire()
    {
        using var t = new DossierTemporaire();
        var depot = DepotSimule(t, "sous");
        var lien = Path.Combine(t.Dossier, "lien");
        Directory.CreateSymbolicLink(lien, Path.Combine(depot, "sous"));

        AssertRefusGit(t, Path.Combine(lien, "foyer.impotsource"));

        Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(depot, "sous")));
        Assert.Empty(Directory.GetFiles(depot));
    }

    [Fact]
    public void Un_ancetre_qui_est_un_lien_vers_un_depot_git_est_refuse_sans_rien_ecrire()
    {
        using var t = new DossierTemporaire();
        var depot = DepotSimule(t, "profond");
        Directory.CreateSymbolicLink(Path.Combine(t.Dossier, "lien"), depot);

        AssertRefusGit(t, Path.Combine(t.Dossier, "lien", "profond", "foyer.impotsource"));

        Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(depot, "profond")));
    }

    [Fact]
    public void Un_lien_vers_un_lien_vers_un_depot_git_est_refuse()
    {
        using var t = new DossierTemporaire();
        var depot = DepotSimule(t, "sous");
        var intermediaire = Path.Combine(t.Chemin, "intermediaire");
        Directory.CreateSymbolicLink(intermediaire, Path.Combine(depot, "sous"));
        Directory.CreateSymbolicLink(Path.Combine(t.Dossier, "lien"), intermediaire);

        AssertRefusGit(t, Path.Combine(t.Dossier, "lien", "foyer.impotsource"));

        Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(depot, "sous")));
    }

    [Fact]
    public void Un_fichier_existant_qui_est_un_lien_vers_un_fichier_du_depot_est_refuse_et_la_cible_est_intacte()
    {
        using var t = new DossierTemporaire();
        var depot = DepotSimule(t);
        var cible = Path.Combine(depot, "cible.impotsource");
        File.WriteAllBytes(cible, [42]);
        File.CreateSymbolicLink(Path.Combine(t.Dossier, "foyer.impotsource"), cible);

        AssertRefusGit(t, Path.Combine(t.Dossier, "foyer.impotsource"));

        Assert.Equal([42], File.ReadAllBytes(cible));
        Assert.Equal([cible], Directory.GetFiles(depot));
    }

    [Fact]
    public void Un_fichier_qui_est_un_lien_pendant_vers_le_depot_est_refuse_et_la_cible_n_est_pas_creee()
    {
        using var t = new DossierTemporaire();
        var depot = DepotSimule(t);
        var cible = Path.Combine(depot, "absente.impotsource");
        File.CreateSymbolicLink(Path.Combine(t.Dossier, "foyer.impotsource"), cible);

        AssertRefusGit(t, Path.Combine(t.Dossier, "foyer.impotsource"));

        Assert.False(File.Exists(cible));
        Assert.Empty(Directory.GetFiles(depot));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Un_temporaire_preexistant_qui_est_un_lien_est_supprime_sans_toucher_sa_cible(bool cibleDansLeDepot)
    {
        using var t = new DossierTemporaire();
        var depot = DepotSimule(t);
        var victime = cibleDansLeDepot ? Path.Combine(depot, "victime.bin") : Path.Combine(t.Chemin, "victime.bin");
        File.WriteAllBytes(victime, [1, 1, 1]);
        var chemin = Path.Combine(t.Dossier, "foyer.impotsource");
        File.CreateSymbolicLink(chemin + ".tmp", victime);

        t.Stockage().Ecrire(chemin, Octets);

        Assert.Equal(Octets, File.ReadAllBytes(chemin));
        Assert.Equal([1, 1, 1], File.ReadAllBytes(victime));
        Assert.False(File.Exists(chemin + ".tmp"));
        Assert.Null(new FileInfo(chemin).LinkTarget);
        Assert.Equal([chemin], Directory.GetFileSystemEntries(t.Dossier));
    }

    [Fact]
    public void Un_temporaire_pendant_qui_est_un_lien_vers_une_cible_absente_ne_cree_pas_la_cible()
    {
        using var t = new DossierTemporaire();
        var cible = Path.Combine(t.Chemin, "cible-absente.bin");
        var chemin = Path.Combine(t.Dossier, "foyer.impotsource");
        File.CreateSymbolicLink(chemin + ".tmp", cible);

        t.Stockage().Ecrire(chemin, Octets);

        Assert.False(File.Exists(cible));
        Assert.Equal(Octets, File.ReadAllBytes(chemin));
    }

    [Fact]
    public void Un_lien_vers_un_dossier_hors_depot_reste_admis()
    {
        using var t = new DossierTemporaire();
        var bureau = Path.Combine(t.Chemin, "Bureau");
        Directory.CreateDirectory(bureau);
        Directory.CreateSymbolicLink(Path.Combine(t.Dossier, "lien"), bureau);

        t.Stockage().Ecrire(Path.Combine(t.Dossier, "lien", "foyer.impotsource"), Octets);

        Assert.Equal(Octets, File.ReadAllBytes(Path.Combine(bureau, "foyer.impotsource")));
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
