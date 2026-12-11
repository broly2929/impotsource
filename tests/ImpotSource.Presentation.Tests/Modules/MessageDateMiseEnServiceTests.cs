using ImpotSource.Core;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Parcours;
using ImpotSource.Presentation.Tests.Parcours;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// J55, étape 2 (D74, partie 2) : le champ « Date de mise en service » vide explique d'où vient la date au lieu de « Champ obligatoire. » ; même message dans la vue experte et dans le parcours.
/// Source : BOI-BIC-AMT-20-10 § 120 et 140 (fiche du 2026-12-10). La date n'est jamais inventée ni déduite.
/// </summary>
public class MessageDateMiseEnServiceTests
{
    private const string Phrase = "Champ obligatoire : date de mise en service du logement, point de départ de l'amortissement ; elle peut différer de la date d'achat. Demandez-la à votre comptable.";

    [Fact]
    public void La_date_vide_porte_le_message_explique_et_les_autres_champs_gardent_Champ_obligatoire()
    {
        var m = OutilsLmnp.Nouveau();
        var b = m.AjouterBien();
        var i = b.AjouterImmobilisation();

        Assert.Equal(Phrase, i.MiseEnService.Erreur);
        Assert.Equal("Champ obligatoire.", i.Valeur.Erreur);
        Assert.Equal("Champ obligatoire.", i.DureeAnnees.Erreur);
    }

    [Fact]
    public void Une_date_mal_formee_garde_son_message_de_format_et_une_date_valide_n_a_plus_d_erreur()
    {
        var m = OutilsLmnp.Nouveau();
        var i = m.AjouterBien().AjouterImmobilisation();

        i.MiseEnService.Texte = "31-12";
        Assert.Equal("Date au format JJ/MM/AAAA (exemple : 31/12/2025), à partir de 1900.", i.MiseEnService.Erreur);

        i.MiseEnService.Texte = "01/04/2022";
        Assert.Null(i.MiseEnService.Erreur);
    }

    [Fact]
    public void Le_parcours_affiche_le_meme_message_sous_la_question_de_la_date_d_origine()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        var bien = OutilsParcoursLmnp.Logement(p, "Studio");
        bien.AjouterImmobilisation().Nature = NatureImmobilisation.Construction;

        Assert.Equal(Phrase, p["I23"].Erreur);
    }

    [Fact]
    public void L_aide_du_champ_dit_d_ou_vient_la_date_dans_les_deux_vues()
    {
        Assert.Contains("point de départ de l'amortissement ; elle peut différer de la date d'achat. Demandez-la à votre comptable", AideChampsLmnp.MiseEnService, StringComparison.Ordinal);
        Assert.Contains("BOI-BIC-AMT-20-10", AideChampsLmnp.MiseEnService, StringComparison.Ordinal);
        Assert.Contains("§ 120 et 140", AideChampsLmnp.MiseEnService, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_rappel_de_la_relecture_ne_dit_plus_que_la_duree_se_saisit_a_la_main()
    {
        foreach (var rappel in TextesImportLmnp.Rappels.Concat(TextesImportLmnp.RappelsBilan(2025)))
        {
            Assert.DoesNotContain("se saisissent à la main", rappel, StringComparison.Ordinal);
        }

        var date = TextesImportLmnp.Rappels.Single(r => r.Contains("date de mise en service", StringComparison.Ordinal));
        Assert.Contains("La date de mise en service d'origine se saisit à la main", date, StringComparison.Ordinal);
        Assert.Contains("la durée d'amortissement est proposée sous le champ quand les chiffres lus le permettent", date, StringComparison.Ordinal);
        Assert.Contains("« Utiliser cette durée »", date, StringComparison.Ordinal);
    }
}
