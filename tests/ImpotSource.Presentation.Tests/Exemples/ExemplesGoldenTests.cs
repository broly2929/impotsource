using System.Text.Json;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Modules;
using ImpotSource.Presentation.Tests.Parcours;

namespace ImpotSource.Presentation.Tests.Exemples;

/// <summary>
/// Foyers types fictifs (J33, D50) : chaque exemple, ouvert par le document du foyer, donne exactement le résultat de son golden d'origine (valeurs lues dans le JSON, sans tolérance), et son contenu est celui que produit ce golden.
/// Foyers fictifs seulement ; aucun golden n'est modifié (fichiers liés de Core.Tests).
/// </summary>
public class ExemplesGoldenTests
{
    /// <summary>Champs du résultat du simulateur que le rapport du verificateur-fiscal du 2026-12-03 retient pour chaque exemple de l'impôt sur le revenu.</summary>
    private static readonly Dictionary<string, string[]> ChampsRetenus = new(StringComparer.Ordinal)
    {
        ["couple-salarie-deux-enfants"] = ["IINETIR", "IREST"],
        ["salarie-location-meublee-micro"] = ["IINETIR", "IINET", "NAPCRP"],
        ["couple-emploi-domicile-dons"] = ["IRESTIR", "IREST", "PSNET"],
    };

    private static readonly string[] ListeIdentifiants = ["couple-salarie-deux-enfants", "proprietaire-plus-de-75-ans", "studio-meuble-premiere-annee", "salarie-location-meublee-micro", "couple-emploi-domicile-dons", "bilan-comptable-seul"];

    public static TheoryData<string> Identifiants => new(ListeIdentifiants);

    private static (BancExemples Banc, ExempleFictif Exemple) Ouvrir(string identifiant)
    {
        var banc = new BancExemples();
        var exemple = BancExemples.Exemple(identifiant);
        Assert.True(banc.Coquille.OuvrirExemple(exemple), banc.Document.DerniereErreur?.Message);
        return (banc, exemple);
    }

    [Fact]
    public void Le_catalogue_compte_six_exemples_dont_chaque_golden_d_origine_est_fictif()
    {
        Assert.Equal(6, CatalogueExemples.Exemples.Count);
        Assert.Equal(6, CatalogueExemples.Exemples.Select(e => e.Identifiant).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(ListeIdentifiants.Order(StringComparer.Ordinal), CatalogueExemples.Exemples.Select(e => e.Identifiant).Order(StringComparer.Ordinal));
        foreach (var exemple in CatalogueExemples.Exemples)
        {
            using var golden = GenerateurContenuExemples.LireGolden(exemple);
            Assert.True(golden.RootElement.GetProperty("FoyerFictif").GetBoolean(), exemple.GoldenOrigine);
        }
    }

    [Theory]
    [MemberData(nameof(Identifiants))]
    public void Le_resultat_de_l_exemple_ouvert_est_exactement_celui_de_son_golden(string identifiant)
    {
        var (banc, exemple) = Ouvrir(identifiant);
        using var golden = GenerateurContenuExemples.LireGolden(exemple);
        var racine = golden.RootElement;
        if (racine.TryGetProperty("Resultat", out var resultat))
        {
            ComparerImpot(banc, identifiant, resultat);
        }
        else if (racine.TryGetProperty("Entrees", out _))
        {
            ComparerTaxeFonciere(banc, racine.GetProperty("Attendu"));
        }
        else
        {
            ComparerLocationMeublee(banc, racine.GetProperty("Attendu"));
        }
    }

    /// <summary>Impôt sur le revenu : correspondance des champs du simulateur et des lignes (« Montant remboursé » = IREST ; restant à payer total = IINET ; prélèvements sociaux = NAPCRP ou PSNET).</summary>
    private static void ComparerImpot(BancExemples banc, string identifiant, JsonElement resultat)
    {
        var vm = banc.Coquille.Ir;
        Assert.True(vm.EstCalcule, vm.MessageEtat);
        Assert.All(ChampsRetenus[identifiant], champ => Assert.True(resultat.TryGetProperty(champ, out _), champ));
        var net = vm.Resultat!.Ligne(ClesResultat.ImpotNet).Valeur;
        Assert.Equal(resultat.TryGetProperty("IINETIR", out var a) ? a.GetDecimal() : 0m, Math.Max(0m, net));
        Assert.Equal(resultat.TryGetProperty("IRESTIR", out var b) ? b.GetDecimal() : 0m, Math.Min(0m, net));
        Assert.Equal(resultat.GetProperty("IREST").GetDecimal(), vm.Resultat.Ligne(ClesResultat.MontantRembourse).Valeur);
        Assert.Equal(resultat.GetProperty("IINET").GetDecimal(), vm.Resultat.Moteur.PrelevementSource!.Regularisation.MontantRestantAPayerTotal);
        var sociaux = resultat.TryGetProperty("NAPCRP", out var napcrp) ? napcrp.GetDecimal() : resultat.TryGetProperty("PSNET", out var psnet) ? psnet.GetDecimal() : 0m;
        Assert.Equal(sociaux, vm.Resultat.Ligne(ClesResultat.PrelevementsSociaux).Valeur);
    }

    private static void ComparerTaxeFonciere(BancExemples banc, JsonElement attendu)
    {
        var tf = Assert.IsType<ModuleTaxeFonciere>(banc.Coquille.Modules[2]);
        Assert.Equal(EtatCalcul.Calcule, tf.EtatCalcul);
        Assert.Empty(tf.Erreurs);
        Assert.Equal(attendu.GetProperty("Total").GetDecimal(), tf.Resultat!.Total);
        Assert.Equal(Formats.Euros(attendu.GetProperty("Total").GetDecimal()), tf.TotalAffiche);
        Assert.Equal(Formats.Euros(attendu.GetProperty("MontantAPayer").GetDecimal()), tf.MontantAPayerAffiche);
        Assert.Equal(attendu.GetProperty("Exoneration").GetDecimal(), tf.Resultat.Exoneration);
        Assert.Equal(attendu.GetProperty("Degrevement").GetDecimal(), tf.Resultat.Degrevement);
    }

    private static void ComparerLocationMeublee(BancExemples banc, JsonElement attendu)
    {
        var lmnp = Assert.IsType<ModuleLmnp>(banc.Coquille.Modules[1]);
        Assert.True(lmnp.EstCalcule, lmnp.MessageEtat);
        Assert.Empty(lmnp.Erreurs);
        var resultatFiscal = attendu.GetProperty("Liasses")[0].GetProperty("Arrondies").GetProperty("ResultatFiscal").GetDecimal();
        Assert.Equal(Formats.Euros(resultatFiscal), Assert.Single(lmnp.ResultatsTitulaires).ResultatFiscal);
        Assert.Equal(Formats.Euros(attendu.GetProperty("Biens")[0].GetProperty("DotationDeduite").GetDecimal()), Assert.Single(lmnp.ResultatsBiens).DotationDeduite);
    }

    [Fact]
    public void L_exemple_du_bilan_du_comptable_seul_donne_un_resultat_de_3240_et_5NA_3240_repris_dans_l_impot()
    {
        var (banc, _) = Ouvrir("bilan-comptable-seul");
        var lmnp = Assert.IsType<ModuleLmnp>(banc.Coquille.Modules[1]);
        Assert.Equal(Formats.Euros(3240m), Assert.Single(lmnp.ResultatsTitulaires).MontantAffecte);
        Assert.Equal("3240", lmnp.CasesPourIr!.Cases.Single(c => c.Code == "5NA").Valeur);
    }

    [Theory]
    [MemberData(nameof(Identifiants))]
    public void Les_contenus_embarques_sont_ceux_que_produit_le_golden(string identifiant)
    {
        var exemple = BancExemples.Exemple(identifiant);
        Assert.Equal(GenerateurContenuExemples.Produire(exemple), exemple.Contenu());
    }

    [Theory]
    [MemberData(nameof(Identifiants))]
    public void Apres_l_ouverture_les_cases_du_golden_sont_les_champs_et_aucun_autre_champ_n_est_rempli(string identifiant)
    {
        var (banc, exemple) = Ouvrir(identifiant);
        using var golden = GenerateurContenuExemples.LireGolden(exemple);
        var racine = golden.RootElement;
        var ir = banc.Coquille.Ir.Formulaire;
        var remplis = ir.Champs.Concat(ir.ChampsVariantes).Where(c => c.Texte != c.TexteInitial).Select(c => c.Code).ToHashSet(StringComparer.Ordinal);
        var lmnp = Assert.IsType<ModuleLmnp>(banc.Coquille.Modules[1]);
        var tf = Assert.IsType<ModuleTaxeFonciere>(banc.Coquille.Modules[2]);
        if (racine.TryGetProperty("Saisie", out var saisie))
        {
            foreach (var cas in saisie.EnumerateObject())
            {
                Assert.Equal(cas.Value.ValueKind switch { JsonValueKind.True => "oui", JsonValueKind.String => cas.Value.GetString()!, _ => cas.Value.GetRawText() }, ir[cas.Name].Texte);
            }

            Assert.Empty(remplis.Except(saisie.EnumerateObject().Select(p => p.Name)));
            Assert.True(lmnp.EstVide);
            Assert.True(tf.EstVide);
        }
        else if (racine.TryGetProperty("Entrees", out var entrees))
        {
            Assert.Empty(remplis);
            Assert.True(lmnp.EstVide);
            Assert.Equal(OutilsParcoursTf.Textes(OutilsParcoursTf.SaisirExpert(entrees)), OutilsParcoursTf.Textes(tf));
        }
        else
        {
            Assert.Empty(remplis);
            Assert.True(tf.EstVide);
            Assert.Equal(OutilsParcoursLmnp.Etat(OutilsParcoursLmnp.RejouerExpert(racine), new FormulaireSaisie(2025), true), OutilsParcoursLmnp.Etat(lmnp, ir, true));
        }
    }
}
