using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>Mentions de présentation du module « Location meublée » (jalon J18, D43) : texte, affichées par l'écran du module depuis J19, libellés neutres sans conseil.</summary>
public class ModuleLmnpMentionsTests
{
    private static readonly string[] MotsDeConseil = ["devez", "recommand", "conseill", "avantageu", "optimis", "il faut", "nous vous"];

    [Fact]
    public void La_mention_hors_perimetre_cite_l_article_199_sexvicies_et_l_article_39_G_sans_produit_tiers()
    {
        var m = new ModuleLmnp().MentionHorsPerimetre;
        Assert.Contains("article 199 sexvicies du CGI", m, StringComparison.Ordinal);
        Assert.Contains("régime de l'article 39 G du CGI", m, StringComparison.Ordinal);
        Assert.Contains("ne sont pas pris en charge", m, StringComparison.Ordinal);
        Assert.DoesNotContain("Censi", m, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Bouvard", m, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void La_mention_de_faible_valeur_est_une_information_sourcee_sans_classement_automatique()
    {
        var m = new ModuleLmnp().MentionFaibleValeur;
        Assert.Contains("à titre d'information", m, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("500", m, StringComparison.Ordinal);
        Assert.Contains("hors taxes", m, StringComparison.Ordinal);
        Assert.Contains("BOI-BIC-CHG-20-30-10-20170301", m, StringComparison.Ordinal);
        Assert.Contains("§ 20, 30, 40", m, StringComparison.Ordinal);
        Assert.Contains("2026-11-30", m, StringComparison.Ordinal);
        Assert.Contains("aucun classement automatique", m, StringComparison.Ordinal);
        Assert.Contains("V118", m, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_mentions_ne_contiennent_aucun_mot_de_conseil()
    {
        var module = new ModuleLmnp();
        foreach (var texte in new[] { module.MentionHorsPerimetre, module.MentionFaibleValeur })
        {
            foreach (var mot in MotsDeConseil)
            {
                Assert.DoesNotContain(mot, texte, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void Le_module_est_disponible_depuis_J19_et_ne_porte_plus_la_mention_a_venir()
    {
        var module = new ModuleLmnp();
        Assert.False(module.EstAVenir);
        Assert.Equal("Disponible", module.EtatAffiche);
        Assert.True(string.IsNullOrEmpty(module.Mention));
    }

    [Fact]
    public void La_mention_de_cession_est_vide_sans_cession_presente_avec_une_date_de_cession_et_disparait_quand_elle_est_effacee()
    {
        var m = OutilsLmnp.Nouveau();
        var b = OutilsLmnp.Bien(m, "3 000");
        Assert.Equal(string.Empty, m.MentionCessionHorsPerimetre);
        var notifications = new List<string>();
        m.PropertyChanged += (_, e) => notifications.Add(e.PropertyName ?? string.Empty);
        b.DateCession.Texte = "15/03/2025";
        Assert.Contains("Logement cédé : le résultat de cession des meubles et autres éléments de l'actif (BIC, BOI-BIC-CHAMP-40-20-20260819 § 280)", m.MentionCessionHorsPerimetre, StringComparison.Ordinal);
        Assert.Contains("la plus-value immobilière ne sont pas calculés par le module", m.MentionCessionHorsPerimetre, StringComparison.Ordinal);
        Assert.Contains("la dotation de l'exercice est arrêtée à la date de cession", m.MentionCessionHorsPerimetre, StringComparison.Ordinal);
        Assert.Contains(nameof(ModuleLmnp.MentionCessionHorsPerimetre), notifications);
        b.DateCession.Texte = string.Empty;
        Assert.Equal(string.Empty, m.MentionCessionHorsPerimetre);
    }

    [Fact]
    public void La_mention_de_cession_ne_contient_aucun_mot_de_conseil()
    {
        var m = OutilsLmnp.Nouveau();
        OutilsLmnp.Bien(m, "3 000").DateCession.Texte = "15/03/2025";
        foreach (var mot in MotsDeConseil)
        {
            Assert.DoesNotContain(mot, m.MentionCessionHorsPerimetre, StringComparison.OrdinalIgnoreCase);
        }
    }
}
