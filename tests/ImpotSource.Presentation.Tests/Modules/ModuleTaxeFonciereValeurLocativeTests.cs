using System.Reflection;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Regles;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Module Taxe foncière (J26, D48), zone « J'ai la valeur locative cadastrale » : base proposée = valeur locative réduite de l'abattement de l'art. 1388 (paramètre du millésime, jamais 50 en dur), arrondie à l'euro
/// (CGI art. 1657, 1 ; 0,50 compté pour 1), recopiée par « Utiliser cette base » dans le seul champ « Revenu net cadastral » ; champ jamais enregistré. Valeurs fictives.
/// </summary>
public class ModuleTaxeFonciereValeurLocativeTests
{
    [Theory]
    [InlineData("7000", 3500)]
    [InlineData("7 000", 3500)]
    [InlineData("7001", 3501)]
    [InlineData("7002", 3501)]
    [InlineData("7003", 3502)]
    [InlineData("1,5", 1)]
    [InlineData("0", 0)]
    public void La_base_proposee_est_la_valeur_locative_reduite_de_l_abattement_arrondie_a_l_euro_le_0_50_comptant_pour_1(string valeurLocative, int attendu)
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.ValeurLocative.Texte = valeurLocative;
        Assert.Null(m.ValeurLocative.Erreur);
        Assert.Equal(attendu, m.BaseProposeeValeur);
        Assert.Equal(Formats.Euros(attendu), m.BaseProposee);
        Assert.True(m.PeutUtiliserBase);
    }

    [Fact]
    public void Sans_valeur_locative_valide_aucune_base_n_est_proposee()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.Null(m.BaseProposeeValeur);
        Assert.Equal(string.Empty, m.BaseProposee);
        Assert.False(m.PeutUtiliserBase);
        m.ValeurLocative.Texte = "-5";
        Assert.Contains("Le signe n'est pas admis", m.ValeurLocative.Erreur, StringComparison.Ordinal);
        Assert.Null(m.BaseProposeeValeur);
        Assert.False(m.PeutUtiliserBase);
        m.ValeurLocative.Texte = "abc";
        Assert.Contains("Caractères non admis", m.ValeurLocative.Erreur, StringComparison.Ordinal);
        Assert.False(m.PeutUtiliserBase);
        m.ValeurLocative.Texte = "7000";
        Assert.True(m.PeutUtiliserBase);
        m.ValeurLocative.Texte = string.Empty;
        Assert.False(m.PeutUtiliserBase);
    }

    [Fact]
    public void Utiliser_cette_base_remplit_seulement_le_champ_revenu_net()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.ValeurLocative.Texte = "7001";
        var signaux = 0;
        m.SaisieModifiee += (_, _) => signaux++;
        m.UtiliserBase();
        Assert.Equal("3501", m.RevenuNet.Texte);
        Assert.Equal(1, signaux);
        Assert.Equal(string.Empty, m.Commune.Base.Texte);
        Assert.Equal(string.Empty, m.Epci.Base.Texte);
        Assert.All(m.Champs.Where(c => !ReferenceEquals(c, m.RevenuNet)), c => Assert.Equal(string.Empty, c.Texte));
        Assert.Equal("7001", m.ValeurLocative.Texte);
    }

    [Fact]
    public void Utiliser_cette_base_sans_base_proposee_ne_fait_rien()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.UtiliserBase();
        Assert.True(m.EstVide);
        m.ValeurLocative.Texte = "x";
        m.UtiliserBase();
        Assert.True(m.EstVide);
    }

    [Fact]
    public void Le_champ_valeur_locative_ne_signale_aucune_modification_et_n_est_pas_compte_dans_la_saisie()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        var signaux = 0;
        m.SaisieModifiee += (_, _) => signaux++;
        m.ValeurLocative.Texte = "7000";
        Assert.Equal(0, signaux);
        Assert.True(m.EstVide);
        Assert.DoesNotContain(m.ValeurLocative, m.Champs);
        Assert.Null(m.EcrireSection());
        Assert.False(m.ValeurLocativeOuverte);
        m.ValeurLocativeOuverte = true;
        Assert.True(m.ValeurLocativeOuverte);
    }

    [Fact]
    public void L_abattement_est_lu_dans_les_parametres_et_jamais_ecrit_en_dur()
    {
        var p = FabriqueParametres.TaxeFonciere(2025);
        Assert.Equal(0.5m, p.TauxAbattementArt1388.Valeur);
        var autre = new ParametresTaxeFonciere(
            p.AnneeRevenus, p.Tfpb, p.Gemapi, p.Tse, p.TaxeIdf, p.Syndicats, p.Teom, p.TeomPartIncitative, p.SeuilMiseEnRecouvrement,
            new ParametreFiscal(0.4m, p.TauxAbattementArt1388.Source));
        var m = new ModuleTaxeFonciere(autre);
        m.ValeurLocative.Texte = "1000";
        Assert.Equal(600m, m.BaseProposeeValeur);
        Assert.Contains("40\u00A0%", m.ExplicationBaseProposee, StringComparison.Ordinal);
        var courant = OutilsTaxeFonciere.Nouveau();
        Assert.Contains("50\u00A0%", courant.ExplicationBaseProposee, StringComparison.Ordinal);
        Assert.Contains("1388", courant.ExplicationBaseProposee, StringComparison.Ordinal);
        Assert.Contains("1657", courant.ExplicationBaseProposee, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_champ_valeur_locative_a_une_aide_et_figure_dans_les_entrees_d_aide()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.Equal(AideChampsTaxeFonciere.ValeurLocative, m.ValeurLocative.Aide);
        Assert.Contains(m.ValeurLocative, m.EntreesAide);
        Assert.Contains("jamais enregistrée", m.ValeurLocative.Aide, StringComparison.Ordinal);
        Assert.NotNull(typeof(AideChampsTaxeFonciere).GetField(nameof(AideChampsTaxeFonciere.ValeurLocative), BindingFlags.Public | BindingFlags.Static));
    }

    [Fact]
    public void Charger_null_ou_une_section_vide_la_valeur_locative_la_base_proposee_et_referme_la_zone()
    {
        foreach (var charger in new Action<ModuleTaxeFonciere>[] { m => m.ChargerSection(null), m => m.ChargerSection(System.Text.Json.JsonDocument.Parse("{\"revenuNet\":\"1\"}").RootElement) })
        {
            var m = OutilsTaxeFonciere.Nouveau();
            m.ValeurLocative.Texte = "7001";
            m.ValeurLocativeOuverte = true;
            Assert.True(m.PeutUtiliserBase);
            var notifies = new List<string?>();
            m.PropertyChanged += (_, e) => notifies.Add(e.PropertyName);
            charger(m);
            Assert.Equal(string.Empty, m.ValeurLocative.Texte);
            Assert.Null(m.BaseProposeeValeur);
            Assert.Equal(string.Empty, m.BaseProposee);
            Assert.False(m.PeutUtiliserBase);
            Assert.False(m.ValeurLocativeOuverte);
            Assert.Contains(nameof(ModuleTaxeFonciere.BaseProposee), notifies);
        }
    }

    [Fact]
    public void La_valeur_locative_cite_V137_dans_son_aide_et_son_explication()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.Contains("V137", m.ValeurLocative.Aide, StringComparison.Ordinal);
        Assert.Contains("V137", m.ExplicationBaseProposee, StringComparison.Ordinal);
        Assert.Contains("1657", m.ExplicationBaseProposee, StringComparison.Ordinal);
    }
}
