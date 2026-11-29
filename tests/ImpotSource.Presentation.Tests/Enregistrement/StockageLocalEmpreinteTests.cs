using ImpotSource.Presentation.Enregistrement;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>
/// Écriture de l'empreinte anonymisée par le stockage disque (D34) : <b>même règle d'emplacement que D31</b> (chemin absolu, segments validés, jamais sous un dépôt git, liens résolus,
/// dossier existant, écriture atomique), seule l'extension diffère (<c>.txt</c>). Les tests de <see cref="StockageLocalTests"/> sur <c>.impotsource</c> restent inchangés.
/// </summary>
public class StockageLocalEmpreinteTests
{
    private static readonly byte[] Octets = [1, 2, 3, 4, 5];

    private static MotifErreur Motif(Action action) => Assert.Throws<EnregistrementException>(action).Motif;

    [Fact]
    public void Ecriture_ecrit_le_fichier_txt_sans_laisser_de_temporaire()
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Dossier, "empreinte-declaration.txt");

        t.Stockage().VerifierEcritureEmpreinte(chemin);
        t.Stockage().EcrireEmpreinte(chemin, Octets);

        Assert.Equal(Octets, File.ReadAllBytes(chemin));
        Assert.Equal([chemin], Directory.GetFileSystemEntries(t.Dossier));
    }

    [Theory]
    [InlineData("Téléchargements")]
    [InlineData("Bureau")]
    [InlineData("Documents/2025/famille/archives")]
    [InlineData("Clé USB (E)/dossier avec espaces")]
    public void Ecriture_admise_dans_n_importe_quel_dossier_existant_hors_depot_git(string dossierRelatif)
    {
        using var t = new DossierTemporaire();
        var dossier = Path.Combine(t.Chemin, dossierRelatif.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(dossier);
        var chemin = Path.Combine(dossier, "e.txt");

        t.Stockage().EcrireEmpreinte(chemin, Octets);

        Assert.Equal(Octets, File.ReadAllBytes(chemin));
        Assert.Equal([chemin], Directory.GetFileSystemEntries(dossier));
    }

    [Fact]
    public void Un_ecrasement_remplace_le_contenu_et_un_temporaire_perime_est_ecarte()
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Dossier, "e.txt");
        t.Stockage().EcrireEmpreinte(chemin, Octets);
        File.WriteAllBytes(chemin + ".tmp", [9, 9, 9]);

        t.Stockage().EcrireEmpreinte(chemin, [7, 7]);

        Assert.Equal([7, 7], File.ReadAllBytes(chemin));
        Assert.False(File.Exists(chemin + ".tmp"));
    }

    [Theory]
    [InlineData("e.impotsource")]
    [InlineData("e.pdf")]
    [InlineData("e.exe")]
    [InlineData("e")]
    [InlineData(".txt")]
    [InlineData("e.txt.")]
    [InlineData("e.txt ")]
    [InlineData("CON.txt")]
    [InlineData("nul.txt")]
    [InlineData("COM1.txt")]
    [InlineData("a?b.txt")]
    [InlineData("a|b.txt")]
    [InlineData("a:b.txt")]
    public void Le_nom_doit_etre_valide_et_porter_l_extension_txt(string nom)
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Dossier, nom);

        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().EcrireEmpreinte(chemin, Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().VerifierEcritureEmpreinte(chemin)));
        Assert.Empty(Directory.GetFileSystemEntries(t.Dossier));
    }

    [Theory]
    [InlineData("sous.")]
    [InlineData("sous ")]
    [InlineData("CON")]
    [InlineData("a:b")]
    public void Un_dossier_intermediaire_doit_avoir_un_nom_valide(string segment)
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Dossier, segment, "e.txt");

        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().EcrireEmpreinte(chemin, Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().VerifierEcritureEmpreinte(chemin)));
    }

    [Theory]
    [InlineData("e.txt")]
    [InlineData("sous/e.txt")]
    [InlineData("C:relatif.txt")]
    [InlineData("../e.txt")]
    public void Un_chemin_relatif_est_refuse(string relatif)
    {
        using var t = new DossierTemporaire();
        Directory.CreateDirectory(Path.Combine(t.Dossier, "sous"));
        var ancien = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(t.Dossier);
            Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().EcrireEmpreinte(relatif, Octets)));
            Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().VerifierEcritureEmpreinte(relatif)));
        }
        finally
        {
            Directory.SetCurrentDirectory(ancien);
        }

        Assert.Empty(Directory.GetFiles(t.Dossier));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_chemin_vide_est_refuse(string chemin)
    {
        using var t = new DossierTemporaire();

        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().EcrireEmpreinte(chemin, Octets)));
    }

    [Theory]
    [InlineData(@"\\?\C:\e.txt")]
    [InlineData(@"\\.\C:\e.txt")]
    public void Les_prefixes_de_chemin_peripherique_sont_refuses(string chemin)
    {
        using var t = new DossierTemporaire();

        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().EcrireEmpreinte(chemin, Octets)));
    }

    [Theory]
    [InlineData("Absent")]
    [InlineData("Absent/Sous")]
    public void Un_dossier_absent_donne_EcritureImpossible_sans_rien_creer(string dossierRelatif)
    {
        using var t = new DossierTemporaire();
        var dossier = Path.Combine(t.Dossier, dossierRelatif.Replace('/', Path.DirectorySeparatorChar));
        var chemin = Path.Combine(dossier, "e.txt");

        Assert.Equal(MotifErreur.EcritureImpossible, Motif(() => t.Stockage().EcrireEmpreinte(chemin, Octets)));
        Assert.Equal(MotifErreur.EcritureImpossible, Motif(() => t.Stockage().VerifierEcritureEmpreinte(chemin)));
        Assert.False(Directory.Exists(Path.Combine(t.Dossier, "Absent")));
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
        var chemin = Path.Combine(profond, "e.txt");

        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().EcrireEmpreinte(chemin, Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().VerifierEcritureEmpreinte(chemin)));
        Assert.Empty(Directory.GetFiles(profond));
    }

    [Fact]
    public void Ecriture_refusee_si_un_parent_contient_un_fichier_git_de_worktree()
    {
        using var t = new DossierTemporaire();
        File.WriteAllText(Path.Combine(t.Dossier, ".git"), "gitdir: ailleurs");
        var sous = Path.Combine(t.Dossier, "sous");
        Directory.CreateDirectory(sous);

        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().EcrireEmpreinte(Path.Combine(sous, "e.txt"), Octets)));
        Assert.Empty(Directory.GetFiles(sous));
    }

    [Fact]
    public void Ecriture_refusee_si_le_chemin_passe_par_un_dossier_nomme_git()
    {
        using var t = new DossierTemporaire();

        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().EcrireEmpreinte(Path.Combine(t.Dossier, ".git", "e.txt"), Octets)));
        Assert.Empty(Directory.GetFileSystemEntries(t.Dossier));
    }

    [Theory]
    [InlineData("")]
    [InlineData("tests")]
    [InlineData("src/ImpotSource.Core")]
    public void Ecriture_refusee_sous_le_depot_courant_et_aucun_fichier_cree(string sousDossier)
    {
        var dossier = Path.Combine(DossierTemporaire.RacineDuDepot(), sousDossier.Replace('/', Path.DirectorySeparatorChar));
        var chemin = Path.Combine(dossier, "empreinte-ne-doit-pas-exister.txt");
        using var t = new DossierTemporaire();

        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().EcrireEmpreinte(chemin, Octets)));

        Assert.False(File.Exists(chemin));
        Assert.False(File.Exists(chemin + ".tmp"));
    }

    private static string DepotSimule(DossierTemporaire t)
    {
        var depot = Path.Combine(t.Chemin, "depot");
        Directory.CreateDirectory(Path.Combine(depot, ".git"));
        Directory.CreateDirectory(Path.Combine(depot, "sous"));
        return depot;
    }

    [Fact]
    public void Un_dossier_cible_qui_est_un_lien_vers_un_depot_git_est_refuse_sans_rien_ecrire()
    {
        using var t = new DossierTemporaire();
        var depot = DepotSimule(t);
        var lien = Path.Combine(t.Dossier, "lien");
        Directory.CreateSymbolicLink(lien, Path.Combine(depot, "sous"));

        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().EcrireEmpreinte(Path.Combine(lien, "e.txt"), Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().VerifierEcritureEmpreinte(Path.Combine(lien, "e.txt"))));

        Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(depot, "sous")));
    }

    [Fact]
    public void Un_fichier_existant_qui_est_un_lien_vers_un_fichier_du_depot_est_refuse_et_la_cible_est_intacte()
    {
        using var t = new DossierTemporaire();
        var depot = DepotSimule(t);
        var cible = Path.Combine(depot, "cible.txt");
        File.WriteAllBytes(cible, [42]);
        File.CreateSymbolicLink(Path.Combine(t.Dossier, "e.txt"), cible);

        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().EcrireEmpreinte(Path.Combine(t.Dossier, "e.txt"), Octets)));

        Assert.Equal([42], File.ReadAllBytes(cible));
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
        var chemin = Path.Combine(t.Dossier, "e.txt");
        File.CreateSymbolicLink(chemin + ".tmp", victime);

        t.Stockage().EcrireEmpreinte(chemin, Octets);

        Assert.Equal(Octets, File.ReadAllBytes(chemin));
        Assert.Equal([1, 1, 1], File.ReadAllBytes(victime));
        Assert.False(File.Exists(chemin + ".tmp"));
        Assert.Null(new FileInfo(chemin).LinkTarget);
    }

    [Fact]
    public void Un_lien_vers_un_dossier_hors_depot_reste_admis()
    {
        using var t = new DossierTemporaire();
        var vrai = Path.Combine(t.Chemin, "ailleurs");
        Directory.CreateDirectory(vrai);
        Directory.CreateSymbolicLink(Path.Combine(t.Dossier, "lien"), vrai);

        t.Stockage().EcrireEmpreinte(Path.Combine(t.Dossier, "lien", "e.txt"), Octets);

        Assert.Equal(Octets, File.ReadAllBytes(Path.Combine(vrai, "e.txt")));
    }

    [Fact]
    public void L_ecriture_d_un_foyer_refuse_toujours_l_extension_txt_et_l_empreinte_ne_change_pas_la_regle_du_foyer()
    {
        using var t = new DossierTemporaire();
        var chemin = Path.Combine(t.Dossier, "foyer.txt");

        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().Ecrire(chemin, Octets)));
        Assert.Equal(MotifErreur.EmplacementRefuse, Motif(() => t.Stockage().VerifierEcriture(chemin)));
        Assert.Empty(Directory.GetFileSystemEntries(t.Dossier));
    }
}
