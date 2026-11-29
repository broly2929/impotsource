using System.Text.RegularExpressions;
using ImpotSource.Presentation;

namespace ImpotSource.Presentation.Tests;

/// <summary>Version applicative, titre de fenêtre et fenêtre « À propos » (D30).</summary>
public class AProposTests
{
    private static string Racine()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null && !File.Exists(Path.Combine(dossier.FullName, "ImpotSource.sln")))
        {
            dossier = dossier.Parent;
        }

        return dossier?.FullName ?? throw new InvalidOperationException("Racine du dépôt introuvable (ImpotSource.sln).");
    }

    private static string VersionDeclaree()
    {
        var props = File.ReadAllText(Path.Combine(Racine(), "Directory.Build.props"));
        var m = Regex.Match(props, @"<Version>([^<]+)</Version>", RegexOptions.CultureInvariant);
        Assert.True(m.Success, "<Version> absente de Directory.Build.props");
        return m.Groups[1].Value.Trim();
    }

    [Fact]
    public void La_version_est_celle_de_Directory_Build_props()
    {
        Assert.Equal(VersionDeclaree(), InformationsApplication.Version);
        Assert.DoesNotContain('+', InformationsApplication.Version);
    }

    [Fact]
    public void La_version_est_un_SemVer_x_y_z_sans_suffixe()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+$", InformationsApplication.Version);
        Assert.Matches(@"^\d+\.\d+\.\d+$", VersionDeclaree());
    }

    [Fact]
    public void Le_titre_contient_la_version_et_le_millesime()
    {
        var vm = new MainViewModel(Outils.Parametres);
        Assert.Equal("ImpotSource " + VersionDeclaree() + " — Revenus 2025 — imposition 2026", vm.TitreFenetre);
    }

    [Fact]
    public void Le_texte_MIT_est_celui_du_fichier_LICENSE()
    {
        var fichier = File.ReadAllText(Path.Combine(Racine(), "LICENSE")).Replace("\r\n", "\n", StringComparison.Ordinal);
        Assert.Equal(fichier.TrimEnd(), InformationsApplication.TexteLicenceMit.TrimEnd());
    }

    [Fact]
    public void La_fenetre_A_propos_donne_nom_version_millesime_mention_licence_et_composants()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var a = vm.APropos;
        Assert.Equal("ImpotSource", a.Nom);
        Assert.Equal(VersionDeclaree(), a.Version);
        Assert.Equal(vm.Millesime, a.Millesime);
        Assert.Equal(ImpotSource.Optimiseur.Optimiseur.MentionLegale, a.MentionLegale);
        Assert.False(string.IsNullOrWhiteSpace(a.MentionLegale));
        Assert.Equal(InformationsApplication.TexteLicenceMit, a.LicenceMit);
        Assert.Contains(".NET", a.ComposantsTiers, StringComparison.Ordinal);
        Assert.Contains("Windows Desktop", a.ComposantsTiers, StringComparison.Ordinal);
        Assert.Contains(".NET Foundation and Contributors", a.ComposantsTiers, StringComparison.Ordinal);
        Assert.Contains("THIRD-PARTY-NOTICES.txt", a.ComposantsTiers, StringComparison.Ordinal);
        Assert.Contains(a.Version, a.TexteComplet, StringComparison.Ordinal);
        Assert.Contains(a.MentionLegale, a.TexteComplet, StringComparison.Ordinal);
        Assert.Contains("Permission is hereby granted", a.TexteComplet, StringComparison.Ordinal);
    }
}
