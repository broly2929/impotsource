using ImpotSource.Core;
using ImpotSource.Optimiseur;
using ImpotSource.Presentation;

namespace ImpotSource.Presentation.Tests;

/// <summary>Variantes et effets marginaux : ordre de l'optimiseur, écarts signés formatés, libellés neutres.</summary>
public class VariantesTests
{
    private static readonly string[] MotsInterdits =
    {
        "choisi", "optez", "opter", "recommand", "meilleur", "conseil", "économis", "economis", "privilégi", "privilegi", "avantag", "gagn", "profit",
        "intéressant", "interessant", "devez", "devriez", "il faut", "mieux", "optimal", "idéal", "ideal", "préférable", "preferable", "bénéfic", "benefic",
        "épargnez", "epargnez", "faites", "pensez", "nous vous",
    };

    private static MainViewModel AvecVariantes() => Outils.Remplir(
        new MainViewModel(Outils.Parametres), ("0DA", "1980"), ("1AJ", "40000"), ("2DC", "5000"), ("4BE", "10000"), ("7UF", "300"), ("6NS", "1000"), ("6PS", "4000"),
        ("AltFraisReels1", "6000"), ("Alt4BA", "2000"));

    private static ResultatOptimisation Optimisation(MainViewModel vm)
    {
        var f = vm.Formulaire;
        return Optimiseur.Optimiseur.Optimiser(
            new EntreeOptimisation(CorrespondanceFoyer.Construire(f, Outils.Parametres), CorrespondanceFoyer.Alternatives(f), null), Outils.Parametres);
    }

    [Fact]
    public void L_ordre_est_celui_de_l_optimiseur_avec_les_memes_valeurs()
    {
        var vm = AvecVariantes();
        var attendu = Optimisation(vm);
        Assert.True(attendu.Variantes.Count >= 4);
        Assert.Equal(attendu.Variantes.Select(v => v.Identifiant), vm.Variantes.Select(v => v.Identifiant));
        for (var i = 0; i < attendu.Variantes.Count; i++)
        {
            var v = attendu.Variantes[i];
            var l = vm.Variantes[i];
            Assert.Equal(i + 1, l.Rang);
            Assert.Equal(v.Description, l.Description);
            Assert.Equal((v.ImpotNet, v.PrelevementsSociauxDus, v.TotalPaye, v.Ecart, v.Rfr, v.TauxPasFoyer), (l.ImpotNet, l.PrelevementsSociauxDus, l.TotalPaye, l.Ecart, l.Rfr, l.TauxPas));
            Assert.Equal(Formats.EcartEuros(v.Ecart), l.EcartAffiche);
            Assert.Equal(Formats.Euros(v.TotalPaye), l.TotalPayeAffiche);
            Assert.Equal(Formats.Euros(v.ImpotNet), l.ImpotNetAffiche);
            Assert.Equal(Formats.Euros(v.PrelevementsSociauxDus), l.PrelevementsSociauxAffiches);
            Assert.Equal(Formats.Euros(v.Rfr), l.RfrAffiche);
            Assert.Equal(Formats.Pourcentage(v.TauxPasFoyer), l.TauxPasAffiche);
        }
    }

    [Fact]
    public void La_situation_saisie_est_marquee_une_seule_fois()
    {
        var vm = AvecVariantes();
        var marquee = Assert.Single(vm.Variantes, v => v.EstSituationSaisie);
        Assert.Equal("situation saisie", marquee.Marque);
        Assert.Equal(Formats.EcartEuros(0m), marquee.EcartAffiche);
        Assert.All(vm.Variantes.Where(v => !v.EstSituationSaisie), v => Assert.Equal(string.Empty, v.Marque));
    }

    [Fact]
    public void Une_variante_non_calculable_est_signalee_avec_le_message_du_moteur()
    {
        var vm = Outils.Remplir(
            new MainViewModel(Outils.Parametres), ("0DA", "1980"), ("1AJ", "40000"), ("4BA", "1000"), ("AltRecettesMicroFoncier", "20000"));
        var refusee = vm.Variantes.Where(v => !v.Calculable).ToList();
        Assert.NotEmpty(refusee);
        Assert.All(refusee, v =>
        {
            Assert.StartsWith("non calculable : ", v.Statut, StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(v.MessageRefus));
            Assert.EndsWith(v.MessageRefus!, v.Statut, StringComparison.Ordinal);
        });
        // Les variantes non calculables viennent en dernier.
        var indexPremiere = vm.Variantes.ToList().FindIndex(v => !v.Calculable);
        Assert.All(vm.Variantes.Skip(indexPremiere), v => Assert.False(v.Calculable));
        Assert.All(vm.Variantes.Where(v => v.Calculable), v => Assert.Equal(string.Empty, v.Statut));
    }

    [Fact]
    public void Les_effets_marginaux_sont_a_part_avec_levier_plafond_et_points()
    {
        var vm = AvecVariantes();
        var attendu = Optimisation(vm).EffetsMarginaux;
        Assert.NotEmpty(attendu);
        Assert.Equal(attendu.Select(e => e.Levier), vm.EffetsMarginaux.Select(e => e.Levier));
        for (var i = 0; i < attendu.Count; i++)
        {
            var e = attendu[i];
            var a = vm.EffetsMarginaux[i];
            Assert.Equal(e.Description, a.Description);
            Assert.Equal(e.PlafondDisponible, a.PlafondDisponible);
            Assert.Equal(Formats.Euros(e.PlafondDisponible), a.PlafondAffiche);
            Assert.Equal(e.Points.Count, a.Points.Count);
            for (var j = 0; j < e.Points.Count; j++)
            {
                var p = e.Points[j];
                var b = a.Points[j];
                Assert.Equal(p.MontantSupplementaire, b.MontantSupplementaire);
                Assert.Equal(Formats.Euros(p.MontantSupplementaire), b.MontantAffiche);
                Assert.Equal(p.Variante.Ecart, b.Ecart);
                Assert.Equal(Formats.EcartEuros(p.Variante.Ecart), b.EcartAffiche);
                Assert.Equal(p.EcartParEuro, b.EcartParEuro);
                Assert.Equal(Formats.EcartParEuro(p.EcartParEuro), b.EcartParEuroAffiche);
            }
        }
    }

    [Fact]
    public void Aucun_libelle_produit_ne_contient_de_mot_de_conseil()
    {
        var vm = AvecVariantes();
        var textes = new List<string>
        {
            Libelles.Variante, Libelles.Ecart, Libelles.SituationSaisie, Libelles.TotalPaye, Libelles.ImpotNet, Libelles.PrelevementsSociaux, Libelles.Rfr, Libelles.TauxPas,
            Libelles.VariantesTitre, Libelles.EffetsMarginauxTitre, Libelles.EffetMarginalPrecision, Libelles.SaisieIncomplete,
        };
        textes.AddRange(vm.Variantes.SelectMany(v => new[] { v.Identifiant, v.Description, v.Marque, v.Statut }));
        textes.AddRange(vm.EffetsMarginaux.SelectMany(e => new[] { e.Levier, e.Description }));
        textes.AddRange(vm.EffetsMarginaux.SelectMany(e => e.Points).SelectMany(p => new[] { p.Statut }));
        textes.AddRange(vm.Sections.Where(s => s.Section != SectionSaisie.LocationMeublee).SelectMany(s => s.Champs).Select(c => c.Libelle));
        textes.AddRange(vm.SectionVariantes.Champs.Select(c => c.Libelle));
        textes.AddRange(vm.Lignes.Select(l => l.Libelle));
        textes.Add(vm.MessageEtat);
        Assert.True(textes.Count > 100);
        foreach (var t in textes)
        {
            Assert.True(!MotsInterdits.Any(m => t.Contains(m, StringComparison.OrdinalIgnoreCase)), "mot de conseil dans : " + t);
        }

        // Libellés de la section « Location meublée (LMNP) » (J15, D42) : « bénéfice » y est le terme officiel de la 2042 C PRO (cases 5NA, 5NM, 5OA…), sans valeur de conseil ;
        // tous les autres mots de la liste restent interdits.
        var motsLmnp = MotsInterdits.Where(m => !m.StartsWith("bénéfic", StringComparison.Ordinal) && !m.StartsWith("benefic", StringComparison.Ordinal)).ToArray();
        foreach (var c in vm.SectionLocationMeublee.Champs)
        {
            Assert.True(!motsLmnp.Any(m => c.Libelle.Contains(m, StringComparison.OrdinalIgnoreCase)), "mot de conseil dans : " + c.Libelle);
            Assert.Equal(c.Code is "5NA" or "5OA" or "5PA" or "5NM" or "5OM" or "5PM", c.Libelle.Contains("bénéfice", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Les_variantes_suivent_la_saisie_et_disparaissent_si_elle_est_incomplete()
    {
        var vm = AvecVariantes();
        var n = vm.Variantes.Count;
        vm.Formulaire["AltFraisReels1"].Texte = "";
        Assert.True(vm.Variantes.Count < n);
        vm.Formulaire["0DA"].Texte = "";
        Assert.Empty(vm.Variantes);
        Assert.Empty(vm.EffetsMarginaux);
    }
}
