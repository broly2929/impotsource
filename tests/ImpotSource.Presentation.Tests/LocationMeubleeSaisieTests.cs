using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Core.Tests;
using ImpotSource.Presentation;

namespace ImpotSource.Presentation.Tests;

/// <summary>
/// Saisie des cases de location meublée non professionnelle (J15, D42) dans le module IR : section « Location meublée (LMNP) », trois colonnes (déclarant 1, déclarant 2,
/// personnes à charge) et déficits 5GA à 5GJ, correspondance vers le foyer du moteur, refus de 5EY, 5FY et 5GY affiché comme les autres refus, rejeu des 24 golden J15
/// du simulateur officiel par le ViewModel. Foyers fictifs.
/// </summary>
public class LocationMeubleeSaisieTests
{
    private static readonly string[] Suffixes = ["G", "H", "I", "J", "K", "L", "A", "M", "Y"];

    private static readonly string[] CasesN = [.. Suffixes.Select(s => "5N" + s), "5WE", "5EY"];

    private static readonly string[] CasesO = [.. Suffixes.Select(s => "5O" + s), "5XE", "5FY"];

    private static readonly string[] CasesP = [.. Suffixes.Select(s => "5P" + s), "5YE", "5GY"];

    private static readonly string[] Deficits = ["5GA", "5GB", "5GC", "5GD", "5GE", "5GF", "5GG", "5GH", "5GI", "5GJ"];

    private static MainViewModel Couple() => Outils.Remplir(new MainViewModel(Outils.Parametres), ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"));

    [Fact]
    public void La_section_Location_meublee_porte_les_43_cases_dans_l_ordre_des_colonnes()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var section = vm.SectionLocationMeublee;

        Assert.Equal(SectionSaisie.LocationMeublee, section.Section);
        Assert.Equal("Location meublée (LMNP)", section.Titre);
        Assert.Equal(43, section.Champs.Count);
        Assert.All(section.Champs, c => Assert.Equal(SectionSaisie.LocationMeublee, c.Section));
        Assert.All(section.Champs, c => Assert.Equal(TypeChamp.Montant, c.Type));
        Assert.Equal(
            [.. Suffixes.SelectMany(s => new[] { "5N" + s, "5O" + s, "5P" + s }), "5WE", "5XE", "5YE", "5EY", "5FY", "5GY", .. Deficits],
            section.Champs.Select(c => c.Code).ToArray());
    }

    [Fact]
    public void La_section_suit_les_revenus_dans_l_ordre_de_l_interface()
    {
        var vm = new MainViewModel(Outils.Parametres);

        Assert.Equal(
            [SectionSaisie.Foyer, SectionSaisie.Revenus, SectionSaisie.LocationMeublee, SectionSaisie.Charges, SectionSaisie.ReductionsCredits, SectionSaisie.Pas],
            vm.Sections.Select(s => s.Section).ToArray());
        Assert.Same(vm.Sections[2], vm.SectionLocationMeublee);
        Assert.Equal(vm.Formulaire.Champs.Count, vm.Sections.Sum(s => s.Champs.Count));
    }

    [Fact]
    public void Les_cases_du_declarant_2_sont_reservees_au_couple_les_autres_non()
    {
        var f = new FormulaireSaisie(2025);

        Assert.All(CasesO, c => Assert.True(f[c].ReserveCouple, c));
        Assert.All(CasesN.Concat(CasesP).Concat(Deficits), c => Assert.False(f[c].ReserveCouple, c));
        Assert.All(CasesO, c => Assert.False(f[c].Visible, c));
        Assert.All(CasesN.Concat(CasesP).Concat(Deficits), c => Assert.True(f[c].Visible, c));
    }

    [Fact]
    public void Les_libelles_nomment_la_colonne_et_l_annee_d_origine_des_deficits()
    {
        var f = new FormulaireSaisie(2025);

        Assert.All(CasesN, c => Assert.EndsWith("déclarant 1", f[c].Libelle, StringComparison.Ordinal));
        Assert.All(CasesO, c => Assert.EndsWith("déclarant 2", f[c].Libelle, StringComparison.Ordinal));
        Assert.All(CasesP, c => Assert.EndsWith("personnes à charge", f[c].Libelle, StringComparison.Ordinal));
        for (var i = 0; i < Deficits.Length; i++)
        {
            Assert.Contains((2015 + i).ToString(System.Globalization.CultureInfo.InvariantCulture), f[Deficits[i]].Libelle, StringComparison.Ordinal);
        }

        var tous = CasesN.Concat(CasesO).Concat(CasesP).Concat(Deficits).Select(c => f[c].Libelle).ToList();
        Assert.Equal(tous.Count, tous.Distinct(StringComparer.Ordinal).Count());
        Assert.Contains("micro", f["5NG"].Libelle, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("cotisations sociales", f["5NJ"].Libelle, StringComparison.Ordinal);
        Assert.Contains("déficit", f["5NY"].Libelle, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Chaque_case_du_formulaire_atteint_la_bonne_propriete_du_foyer()
    {
        var vm = Couple();
        var valeurs = new Dictionary<string, decimal>();
        var n = 1;
        foreach (var code in CasesN.Concat(CasesO).Concat(CasesP).Concat(Deficits).Where(c => c is not ("5EY" or "5FY" or "5GY")))
        {
            valeurs[code] = 100m * n++;
        }

        using (vm.GrouperModifications())
        {
            foreach (var (code, valeur) in valeurs)
            {
                vm.Formulaire[code].Texte = valeur.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        var foyer = CorrespondanceFoyer.Construire(vm.Formulaire, Outils.Parametres).LocationMeublee;
        foreach (var (colonne, lettre, wE) in new[] { (foyer.Declarant1, "N", "5WE"), (foyer.Declarant2, "O", "5XE"), (foyer.PersonnesACharge, "P", "5YE") })
        {
            Assert.Equal(valeurs["5" + lettre + "G"], colonne.RecettesTourismeClasse);
            Assert.Equal(valeurs["5" + lettre + "H"], colonne.RecettesTourismeNonClasse);
            Assert.Equal(valeurs["5" + lettre + "I"], colonne.RecettesAutres);
            Assert.Equal(valeurs["5" + lettre + "J"], colonne.RecettesTourismeClasseCotisations);
            Assert.Equal(valeurs["5" + lettre + "K"], colonne.RecettesTourismeNonClasseCotisations);
            Assert.Equal(valeurs["5" + lettre + "L"], colonne.RecettesAutresCotisations);
            Assert.Equal(valeurs["5" + lettre + "A"], colonne.BeneficeReel);
            Assert.Equal(valeurs["5" + lettre + "M"], colonne.BeneficeReelCotisations);
            Assert.Equal(valeurs["5" + lettre + "Y"], colonne.DeficitReel);
            Assert.Equal(valeurs[wE], colonne.DeficitReelCotisations);
            Assert.Equal(0m, colonne.SourceEtrangere);
        }

        Assert.Equal(Deficits.Select(c => valeurs[c]).ToArray(), foyer.Deficits.ParAnnee.ToArray());
    }

    [Fact]
    public void Sans_saisie_LMNP_le_foyer_a_des_cases_LMNP_vides()
    {
        var vm = Couple();

        Assert.True(CorrespondanceFoyer.Construire(vm.Formulaire, Outils.Parametres).LocationMeublee.Vide);
    }

    [Theory]
    [InlineData("5EY")]
    [InlineData("5FY")]
    [InlineData("5GY")]
    public void Les_cases_de_source_etrangere_sont_saisissables_et_le_refus_du_moteur_est_affiche(string code)
    {
        var vm = Couple();
        Outils.Remplir(vm, ("1AJ", "30000"), (code, "10000"));

        Assert.True(vm.Formulaire.EstValide);
        Assert.Equal(EtatCalcul.Refuse, vm.Etat);
        Assert.Null(vm.Resultat);
        Assert.Contains("crédit d'impôt égal à l'impôt français", vm.MessageRefus, StringComparison.Ordinal);
        Assert.Contains("contactez votre service des impôts des particuliers", vm.MessageRefus, StringComparison.Ordinal);
        Assert.StartsWith("Calcul refusé : ", vm.MessageEtat, StringComparison.Ordinal);
        Assert.False(vm.AfficheLmnp);

        vm.Formulaire[code].Texte = string.Empty;
        Assert.Equal(EtatCalcul.Calcule, vm.Etat);
    }

    [Fact]
    public void Une_case_du_declarant_2_remplie_hors_couple_est_une_erreur_de_saisie()
    {
        var vm = Outils.Remplir(new MainViewModel(Outils.Parametres), ("0DA", "1980"), ("5OA", "1000"));

        Assert.Equal(EtatCalcul.Incomplet, vm.Etat);
        Assert.Contains(vm.Erreurs, e => e.Code == "5OA");
    }

    // --- Rejeu des 24 golden J15 par le ViewModel -------------------------------------------------------------------------------------------------

    public static TheoryData<string> GoldenJ15
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var f in Directory.EnumerateFiles(GoldenViewModelTests.Dossier, "simulateur-j15-*.json").OrderBy(f => f, StringComparer.Ordinal))
            {
                data.Add(Path.GetFileNameWithoutExtension(f)["simulateur-j15-".Length..]);
            }

            return data;
        }
    }

    private static JsonDocument LireJ15(string cas) => JsonDocument.Parse(File.ReadAllText(Path.Combine(GoldenViewModelTests.Dossier, $"simulateur-j15-{cas}.json")));

    [Fact]
    public void Les_24_golden_J15_sont_presents_et_fictifs()
    {
        var cas = Directory.EnumerateFiles(GoldenViewModelTests.Dossier, "simulateur-j15-*.json").Select(f => Path.GetFileNameWithoutExtension(f)["simulateur-j15-".Length..]).ToList();

        Assert.Equal(24, cas.Count);
        foreach (var c in cas)
        {
            using var document = LireJ15(c);
            Assert.True(document.RootElement.GetProperty("FoyerFictif").GetBoolean(), c);
        }
    }

    [Theory]
    [MemberData(nameof(GoldenJ15))]
    public void Le_ViewModel_rejoue_chaque_golden_J15_comme_le_simulateur_officiel_et_comme_le_moteur(string cas)
    {
        using var document = LireJ15(cas);
        var saisie = document.RootElement.GetProperty("Saisie");
        Assert.True(GoldenViewModelTests.AAnnees(saisie));
        var vm = GoldenViewModelTests.Rejouer(saisie);

        if (cas == "L15")
        {
            Assert.Equal(EtatCalcul.Refuse, vm.Etat);
            Assert.Contains("crédit d'impôt égal à l'impôt français", vm.MessageRefus, StringComparison.Ordinal);
            return;
        }

        Assert.True(vm.EstCalcule, vm.MessageEtat);
        var resultat = document.RootElement.GetProperty("Resultat");
        var net = vm.Resultat!.Ligne(ClesResultat.ImpotNet).Valeur;
        decimal Champ(string nom) => resultat.TryGetProperty(nom, out var v) ? v.GetDecimal() : 0m;
        Assert.Equal(Champ("IINETIR"), Math.Max(0m, net));
        Assert.Equal(Champ("IRESTIR"), Math.Min(0m, net));

        var attendu = ImpotFoyer.Calculer(SaisieCases.Construire(saisie), Outils.Parametres);
        Assert.Equal(attendu.ImpotNet, net);
        Assert.Equal(attendu.RfrRetenu, vm.Resultat.Ligne(ClesResultat.Rfr).Valeur);
        Assert.Equal(attendu.PrelevementsSociaux.Total, vm.Resultat.Ligne(ClesResultat.PrelevementsSociaux).Valeur);
        Assert.Equal(attendu.PrelevementSource!.TauxFoyer.Taux, vm.Resultat.Ligne(ClesResultat.TauxPas).Valeur);
        Assert.Equal(string.Empty, vm.MessageVariantes);
        Assert.NotEmpty(vm.Variantes);
    }
}
