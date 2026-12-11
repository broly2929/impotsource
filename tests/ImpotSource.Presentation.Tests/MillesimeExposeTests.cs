using ImpotSource.Regles;

namespace ImpotSource.Presentation.Tests;

/// <summary>
/// Non-exposition du millésime 2024 à l'écran (J52 passe 2c, D62) : l'interface n'a pas de sélecteur de millésime alimenté par Regles ; le constructeur par défaut du modèle de vue
/// se construit sur le millésime exposé (revenus 2025), alors que les paramètres 2024 existent et que le modèle de vue sait les recevoir (jalon d'écran ultérieur).
/// </summary>
public class MillesimeExposeTests
{
    [Fact]
    public void Le_modele_de_vue_par_defaut_expose_les_revenus_2025_et_non_2024()
    {
        var vm = new MainViewModel();
        Assert.Equal("Revenus 2025 — imposition 2026", vm.Millesime);
        Assert.Equal(2025, vm.AnneeRevenus);
        Assert.Contains("Revenus 2025 — imposition 2026", vm.TitreFenetre, StringComparison.Ordinal);
        Assert.DoesNotContain("2024", vm.TitreFenetre, StringComparison.Ordinal);
        Assert.DoesNotContain("2024", vm.Millesime, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_parametres_2024_existent_mais_ne_sont_pas_ceux_du_modele_de_vue_par_defaut()
    {
        var p2024 = FabriqueParametres.Foyer(2024);
        Assert.Equal(2024, p2024.ReductionsCredits.AnneeRevenus);
        var vm2024 = new MainViewModel(p2024);
        Assert.Equal("Revenus 2024 — imposition 2025", vm2024.Millesime);
        Assert.NotEqual(new MainViewModel().Millesime, vm2024.Millesime);
    }
}
