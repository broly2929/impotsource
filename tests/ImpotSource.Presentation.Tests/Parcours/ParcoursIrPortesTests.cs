using System.ComponentModel;
using ImpotSource.Presentation.Modules;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Portes « non » (D50) : cases remplies, confirmation par un délégué fourni par la coquille ; accepté = vidées en un seul regroupement ; refusé ou sans dialogue = rien ne change.</summary>
public class ParcoursIrPortesTests
{
    private static (MainViewModel Vm, ImpotSource.Presentation.Modules.Ir.Parcours.ParcoursIr P, List<IReadOnlyList<ChangementCaseIr>> Demandes, int[] Modifications) Preparer(bool? reponse)
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var demandes = new List<IReadOnlyList<ChangementCaseIr>>();
        if (reponse is { } r)
        {
            p.Confirmation = changements =>
            {
                demandes.Add(changements);
                return r;
            };
        }

        Outils.Remplir(vm, ("1AJ", "30000"), ("1AK", "2000"), ("1BJ", "10"));
        var modifications = new int[1];
        vm.Formulaire.SaisieModifiee += (_, _) => modifications[0]++;
        return (vm, p, demandes, modifications);
    }

    [Fact]
    public void Non_confirme_vide_toutes_les_cases_de_la_porte_en_une_seule_modification()
    {
        var (vm, p, demandes, modifications) = Preparer(true);
        vm.Formulaire["1AS"].Texte = "9000";
        modifications[0] = 0;
        p.Q("R1").Reponse = "non";
        Assert.Equal(1, modifications[0]);
        Assert.Equal(["1AJ", "1BJ", "1AK", "1BK"], new[] { "1AJ", "1BJ", "1AK", "1BK" }.Where(c => vm.Formulaire[c].EstVide).ToArray());
        Assert.Equal("9000", vm.Formulaire["1AS"].Texte);
        Assert.Equal("non", p.Q("R1").Reponse);
        var demande = Assert.Single(demandes);
        Assert.Equal(
            [("1AJ", "30000", string.Empty), ("1BJ", "10", string.Empty), ("1AK", "2000", string.Empty)],
            demande.Select(c => (c.Code, c.Ancienne, c.Nouvelle)).ToArray());
        Assert.All(demande, c => Assert.Equal(vm.Formulaire[c.Code].Libelle, c.Libelle));
        Assert.False(p.Q("R1a").Visible);
    }

    [Fact]
    public void Non_refuse_ne_change_rien_et_la_porte_reste_a_oui()
    {
        var (vm, p, demandes, modifications) = Preparer(false);
        var avant = OutilsParcours.Textes(vm.Formulaire);
        var noms = new List<string?>();
        ((INotifyPropertyChanged)p.Q("R1")).PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        p.Q("R1").Reponse = "non";
        Assert.Single(demandes);
        Assert.Equal(avant, OutilsParcours.Textes(vm.Formulaire));
        Assert.Equal(0, modifications[0]);
        Assert.Equal("oui", p.Q("R1").Reponse);
        Assert.Contains("Reponse", noms);
    }

    [Fact]
    public void Non_sans_dialogue_ne_change_rien()
    {
        var (vm, p, _, modifications) = Preparer(null);
        var avant = OutilsParcours.Textes(vm.Formulaire);
        p.Q("R1").Reponse = "non";
        Assert.Equal(avant, OutilsParcours.Textes(vm.Formulaire));
        Assert.Equal(0, modifications[0]);
        Assert.Equal("oui", p.Q("R1").Reponse);
    }

    [Fact]
    public void Non_sans_case_remplie_ne_demande_aucune_confirmation()
    {
        var (_, p) = OutilsParcours.Nouveau();
        var appels = 0;
        p.Confirmation = _ =>
        {
            appels++;
            return true;
        };
        foreach (var porte in new[] { "F4", "R1", "R2v", "R2c", "R3", "P2" })
        {
            p.Q(porte).Reponse = "oui";
            p.Q(porte).Reponse = "non";
            Assert.Equal("non", p.Q(porte).Reponse);
        }

        Assert.Equal(0, appels);
    }

    [Fact]
    public void Une_porte_de_frais_reels_ne_vide_que_sa_propre_case()
    {
        var (vm, p, demandes, _) = Preparer(true);
        p.Q("R2v").Reponse = "non";
        Assert.True(vm.Formulaire["1AK"].EstVide);
        Assert.Equal("30000", vm.Formulaire["1AJ"].Texte);
        Assert.Equal(["1AK"], Assert.Single(demandes).Select(c => c.Code).ToArray());
    }

    [Fact]
    public void Les_cases_hors_parcours_ne_sont_jamais_effacees_meme_apres_non_a_toutes_les_portes()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Confirmation = _ => true;
        Outils.Remplir(vm, ("2OP", "oui"), ("3VG", "1200"), ("0AP", "oui"), ("5NG", "500"), ("1AJ", "100"), ("0CF", "1"), ("8HW", "5"));
        foreach (var porte in new[] { "F4", "R1", "R2v", "R2c", "R3", "P2" })
        {
            p.Q(porte).Reponse = "non";
        }

        Assert.Equal("oui", vm.Formulaire["2OP"].Texte);
        Assert.Equal("1200", vm.Formulaire["3VG"].Texte);
        Assert.Equal("oui", vm.Formulaire["0AP"].Texte);
        Assert.Equal("500", vm.Formulaire["5NG"].Texte);
        Assert.True(vm.Formulaire["1AJ"].EstVide);
        Assert.True(vm.Formulaire["0CF"].EstVide);
        Assert.True(vm.Formulaire["8HW"].EstVide);
    }
}
