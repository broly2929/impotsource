using ImpotSource.Core.Tests;
using ImpotSource.Presentation;

namespace ImpotSource.Presentation.Tests;

/// <summary>Formulaire de saisie (D27) : catalogue des cases, champs obligatoires, cases du déclarant 2 hors couple, erreurs par champ et liste globale.</summary>
public class FormulaireSaisieTests
{
    private static FormulaireSaisie Nouveau() => new(2025);

    [Fact]
    public void Le_catalogue_couvre_exactement_les_cases_de_SaisieCases()
    {
        var codes = Nouveau().Champs.Select(c => c.Code).ToList();
        Assert.Equal(codes.Count, codes.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(SaisieCases.CasesSaisie.OrderBy(c => c, StringComparer.Ordinal), codes.OrderBy(c => c, StringComparer.Ordinal));
    }

    [Fact]
    public void Chaque_champ_porte_un_code_un_libelle_francais_et_une_section()
    {
        var f = Nouveau();
        Assert.All(f.Champs, c =>
        {
            Assert.False(string.IsNullOrWhiteSpace(c.Libelle));
            Assert.True(Enum.IsDefined(c.Section));
            Assert.NotEqual(SectionSaisie.Variantes, c.Section);
        });
        Assert.Equal(6, f.Champs.Select(c => c.Section).Distinct().Count());
        Assert.Equal(("Foyer", "Revenus"), (f["0DA"].Section.ToString(), f["1AJ"].Section.ToString()));
        Assert.Equal(SectionSaisie.Charges, f["6NS"].Section);
        Assert.Equal(SectionSaisie.ReductionsCredits, f["7UF"].Section);
        Assert.Equal(SectionSaisie.Pas, f["8HV"].Section);
    }

    [Fact]
    public void Les_types_des_champs_sont_ceux_de_la_declaration()
    {
        var f = Nouveau();
        foreach (var c in new[] { "0CF", "0CG", "0CH", "0CI", "7DL", "7EA", "7EB", "7EC", "7ED", "7EF", "7EG" })
        {
            Assert.Equal(TypeChamp.Entier, f[c].Type);
        }

        foreach (var c in new[] { "0DA", "0DB" })
        {
            Assert.Equal(TypeChamp.Annee, f[c].Type);
        }

        foreach (var c in new[] { "0BT", "0AL", "0AP", "0AF", "2OP", "7DQ", "7DG", "6QR" })
        {
            Assert.Equal(TypeChamp.Case, f[c].Type);
        }

        Assert.Equal(TypeChamp.Situation, f["Situation"].Type);
        Assert.Equal(TypeChamp.Montant, f["1AJ"].Type);
        Assert.Equal(TypeChamp.Montant, f["8EA"].Type);
    }

    [Fact]
    public void Le_formulaire_vide_est_celibataire_et_sans_annee_de_naissance()
    {
        var f = Nouveau();
        Assert.Equal("C", f["Situation"].Texte);
        Assert.False(f.EstCouple);
        Assert.False(f.EstValide);
        var erreur = Assert.Single(f.Erreurs);
        Assert.Equal("0DA", erreur.Code);
        Assert.Contains("obligatoire", erreur.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("déclarant 2", erreur.Message, StringComparison.Ordinal);
        Assert.True(f["0DA"].HasErrors);
        Assert.Equal(erreur.Message, f["0DA"].Erreur);
    }

    [Fact]
    public void L_annee_du_declarant_1_rend_le_formulaire_valide()
    {
        var f = Nouveau();
        f["0DA"].Texte = "1980";
        Assert.True(f.EstValide);
        Assert.Empty(f.Erreurs);
        Assert.Equal(1980m, f["0DA"].Valeur);
    }

    [Theory]
    [InlineData("M")]
    [InlineData("O")]
    public void L_annee_du_declarant_2_est_obligatoire_pour_un_couple(string situation)
    {
        var f = Nouveau();
        f["0DA"].Texte = "1980";
        f["Situation"].Texte = situation;
        Assert.True(f.EstCouple);
        Assert.False(f.EstValide);
        var erreur = Assert.Single(f.Erreurs);
        Assert.Equal("0DB", erreur.Code);
        // Message porté par la définition du champ : propre au déclarant 2, distinct de celui du déclarant 1.
        Assert.Contains("déclarant 2", erreur.Message, StringComparison.Ordinal);
        Assert.Contains("obligatoire", erreur.Message, StringComparison.Ordinal);
        f["0DB"].Texte = "1982";
        Assert.True(f.EstValide);
    }

    [Fact]
    public void Les_cases_du_declarant_2_hors_couple_sont_une_erreur_explicite()
    {
        var f = Nouveau();
        f["0DA"].Texte = "1980";
        var cases = new[] { "1BJ", "1BK", "1BS", "0DB", "7AE", "8IV", "8IW", "8IX", "6NT", "6PT" };
        foreach (var c in cases)
        {
            f[c].Texte = c == "0DB" ? "1982" : "100";
        }

        f["0AF"].Coche = true;
        f["6QR"].Coche = true;
        Assert.False(f.EstValide);
        Assert.Equal(cases.Concat(["0AF", "6QR"]).Order(StringComparer.Ordinal), f.Erreurs.Select(e => e.Code).Order(StringComparer.Ordinal));
        Assert.All(f.Erreurs, e => Assert.Contains("couple", e.Message, StringComparison.Ordinal));
        Assert.All(cases, c => Assert.True(f[c].HasErrors));

        // Le passage en couple lève ces erreurs.
        f["Situation"].Texte = "M";
        Assert.True(f.EstValide);
        Assert.Empty(f.Erreurs);
    }

    [Fact]
    public void Vider_une_case_du_declarant_2_hors_couple_leve_l_erreur()
    {
        var f = Nouveau();
        f["0DA"].Texte = "1980";
        f["1BJ"].Texte = "100";
        Assert.False(f.EstValide);
        f["1BJ"].Texte = "";
        Assert.True(f.EstValide);
    }

    [Fact]
    public void Une_case_du_declarant_2_est_visible_en_couple_ou_si_elle_n_est_pas_vide()
    {
        var f = Nouveau();
        var champ = f["1BJ"];
        var changements = new List<string?>();
        champ.PropertyChanged += (_, e) => changements.Add(e.PropertyName);
        f["0DA"].Texte = "1980";

        // Hors couple et vide : masquée.
        Assert.False(champ.Visible);

        // Saisie hors couple : visible (et en erreur), pour que l'utilisateur puisse la vider.
        champ.Texte = "100";
        Assert.True(champ.Visible);
        Assert.True(champ.HasErrors);
        Assert.Contains(nameof(ChampSaisie.Visible), changements);

        // En couple : visible ; retour hors couple avec le champ rempli : reste visible et en erreur.
        f["Situation"].Texte = "M";
        Assert.True(champ.Visible);
        f["Situation"].Texte = "D";
        Assert.True(champ.Visible);
        Assert.True(champ.HasErrors);

        // Vidé : masqué de nouveau, notification émise.
        changements.Clear();
        champ.Texte = "";
        Assert.False(champ.Visible);
        Assert.Contains(nameof(ChampSaisie.Visible), changements);

        // Une case du déclarant 1 est toujours visible.
        Assert.True(f["1AJ"].Visible);
    }

    [Fact]
    public void Une_case_du_declarant_2_a_zero_hors_couple_est_aussi_une_erreur()
    {
        var f = Nouveau();
        f["0DA"].Texte = "1980";
        f["1BK"].Texte = "0";
        Assert.False(f.EstValide);
    }

    [Fact]
    public void Un_refus_de_format_porte_sur_le_champ_et_dans_la_liste_globale()
    {
        var f = Nouveau();
        f["0DA"].Texte = "1980";
        f["1AJ"].Texte = "12,5";
        var erreur = Assert.Single(f.Erreurs);
        Assert.Equal("1AJ", erreur.Code);
        Assert.Equal(f["1AJ"].Libelle, erreur.Libelle);
        Assert.Contains("décimales", erreur.Message, StringComparison.Ordinal);
        Assert.Null(f["1AJ"].Valeur);
        Assert.False(f.EstValide);
    }

    [Fact]
    public void Vide_et_zero_sont_distingues_dans_le_champ()
    {
        var f = Nouveau();
        Assert.True(f["1AK"].EstVide);
        Assert.Null(f["1AK"].Valeur);
        f["1AK"].Texte = "0";
        Assert.False(f["1AK"].EstVide);
        Assert.Equal(0m, f["1AK"].Valeur);
    }

    [Fact]
    public void La_case_a_cocher_se_lie_par_Coche_et_par_Texte()
    {
        var f = Nouveau();
        var c = f["2OP"];
        Assert.False(c.Coche);
        c.Coche = true;
        Assert.Equal("oui", c.Texte);
        c.Texte = "non";
        Assert.False(c.Coche);
        c.Texte = "oui";
        Assert.True(c.Coche);
        c.Coche = false;
        Assert.Equal(string.Empty, c.Texte);
    }

    [Fact]
    public void Une_situation_inconnue_ou_vide_est_refusee()
    {
        var f = Nouveau();
        f["0DA"].Texte = "1980";
        f["Situation"].Texte = "X";
        Assert.Contains(f.Erreurs, e => e.Code == "Situation");
        f["Situation"].Texte = "";
        Assert.Contains(f.Erreurs, e => e.Code == "Situation");
        f["Situation"].Texte = "V";
        Assert.True(f.EstValide);
        Assert.Equal(5, f["Situation"].Choix.Count);
        Assert.Equal(new[] { "C", "M", "O", "D", "V" }, f["Situation"].Choix.Select(o => o.Valeur));
    }

    [Fact]
    public void Les_champs_notifient_PropertyChanged_et_ErrorsChanged()
    {
        var f = Nouveau();
        var champ = f["1AJ"];
        var proprietes = new List<string?>();
        var erreurs = 0;
        champ.PropertyChanged += (_, e) => proprietes.Add(e.PropertyName);
        champ.ErrorsChanged += (_, _) => erreurs++;
        champ.Texte = "abc";
        Assert.Contains("Texte", proprietes);
        Assert.Contains("Erreur", proprietes);
        Assert.Equal(1, erreurs);
        Assert.NotEmpty(champ.GetErrors("Texte").Cast<string>());
        champ.Texte = "100";
        Assert.Equal(2, erreurs);
        Assert.Empty(champ.GetErrors(null).Cast<string>());
    }

    [Fact]
    public void Les_champs_de_variantes_sont_a_part_et_sans_obligation()
    {
        var f = Nouveau();
        Assert.Equal(7, f.ChampsVariantes.Count);
        Assert.All(f.ChampsVariantes, c => Assert.Equal(SectionSaisie.Variantes, c.Section));
        Assert.All(f.ChampsVariantes, c => Assert.Equal(TypeChamp.Montant, c.Type));
        f["0DA"].Texte = "1980";
        Assert.True(f.EstValide);
        f["AltFraisReels2"].Texte = "500";
        Assert.False(f.EstValide);
        Assert.Contains(f.Erreurs, e => e.Code == "AltFraisReels2" && e.Message.Contains("couple", StringComparison.Ordinal));
        f["AltFraisReels1"].Texte = "x";
        Assert.Contains(f.Erreurs, e => e.Code == "AltFraisReels1");
    }
}
