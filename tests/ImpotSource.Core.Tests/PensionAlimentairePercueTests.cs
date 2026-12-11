using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Pension alimentaire perçue (1AO, J51, D61) : même catégorie et même abattement de 10 % que les pensions pour l'impôt (BOI-IR-BASE-20-30-20-20-20200529 § 270) ;
/// dans le PAS, revenu soumis à acompte pour son montant net imposable (CGI art. 204 C, 204 G 2-5° ; BOI-IR-PAS-10-10-20-20230706 § 80 ; BOI-IR-PAS-20-20-10-20260407
/// § 10, 30, 60), hors retenue (golden simulateur R12b, R12c, R13). Foyers fictifs.
/// </summary>
public class PensionAlimentairePercueTests
{
    private static readonly ParametresFoyer P = FabriqueParametres.Foyer(2025);

    private static Foyer Seul(RevenusPersonne r) => new(new SituationFoyer(SituationFamiliale.Celibataire), r);

    [Fact]
    public void Champ_distinct_entier_et_nul_par_defaut()
    {
        Assert.Equal(0m, new RevenusPersonne(1_000m).PensionsAlimentairesPercues);
        Assert.Equal(6_855m, new RevenusPersonne(PensionsAlimentairesPercues: 6_855m).PensionsAlimentairesPercues);
        Assert.Throws<ArgumentOutOfRangeException>(() => new RevenusPersonne(PensionsAlimentairesPercues: -1m));
        Assert.Throws<ArgumentException>(() => new RevenusPersonne(PensionsAlimentairesPercues: 10.5m));
        Assert.Equal(0m, new RevenusPersonne(Pensions: 500m).PensionsAlimentairesPercues);
    }

    [Fact]
    public void Impot_meme_abattement_de_10_pour_cent_que_les_pensions_R12b()
    {
        var r = ImpotFoyer.Calculer(Seul(new RevenusPersonne(8_000m, PensionsAlimentairesPercues: 6_855m)), P);
        Assert.Equal(13_369m, r.RevenuImposable.RevenuImposable);
        Assert.Equal(6_169m, r.RevenuImposable.PensionsAlimentairesPercuesNettes);
    }

    [Fact]
    public void Dans_le_PAS_hors_retenue_et_denominateur_au_net_R13()
    {
        var r = ImpotFoyer.Calculer(Seul(new RevenusPersonne(24_000m, PensionsAlimentairesPercues: 6_855m)), P);
        var pas = r.PrelevementSource!;
        Assert.Equal(30_169m, pas.TauxFoyer.DenominateurF);
        Assert.Equal(5.6m, pas.TauxFoyer.Taux);
        Assert.Equal(6_169m, pas.Acomptes.AssiettePensionsAlimentaires);
        Assert.Equal(29m, pas.Acomptes.MontantMensuelDu);
        Assert.Equal(0m, pas.Acomptes.PsMensuel);
        Assert.Equal(0m, r.PrelevementsSociaux.Total);
    }

    [Fact]
    public void Acompte_sur_pension_sans_prelevements_sociaux_arrondi_separe_du_foncier()
    {
        var a = Acomptes.Calculer(7_000m, 12.8m, P.Pas!, P.Categories.PrelevementsSociaux, 6_169m);
        var seulFoncier = Acomptes.Calculer(7_000m, 12.8m, P.Pas!, P.Categories.PrelevementsSociaux);
        Assert.Equal(7_000m, a.Assiette);
        Assert.Equal(seulFoncier.PsMensuel, a.PsMensuel);
        Assert.Equal(Math.Round(6_169m * 0.128m / 12m, 0, MidpointRounding.AwayFromZero), a.IrPensionsAlimentairesMensuel);
        Assert.Equal(seulFoncier.IrMensuel + a.IrPensionsAlimentairesMensuel + seulFoncier.PsMensuel, a.TotalMensuel);
    }

    [Fact]
    public void Plafond_de_l_abattement_atteint_avec_1AO_refus_non_pris_en_charge()
    {
        var ex = Assert.Throws<ArgumentException>(() => ImpotFoyer.Calculer(Seul(new RevenusPersonne(0m, null, 20_000m, PensionsAlimentairesPercues: 30_000m)), P));
        Assert.Contains("non pris en charge", ex.Message, StringComparison.Ordinal);
        Assert.Contains("1AO", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Plafond_non_atteint_avec_1AO_aucun_refus()
        => Assert.Equal(40_000m - 4_000m, ImpotFoyer.Calculer(Seul(new RevenusPersonne(PensionsAlimentairesPercues: 40_000m)), P).RevenuImposable.RevenuImposable);

    [Fact]
    public void Plafond_atteint_sans_1AO_comportement_inchange()
        => Assert.Equal(50_000m - 4_439m, ImpotFoyer.Calculer(Seul(new RevenusPersonne(0m, null, 50_000m)), P).RevenuImposable.RevenuImposable);

    [Fact]
    public void Couple_1AO_revenu_personnel_du_beneficiaire_designe_le_conjoint_faible()
    {
        // Déclarant 1 : 15 000 − 1 500 = 13 500 ; déclarant 2 : 5 000 − 509 = 4 491 sans 1AO, + 12 000 − 1 200 = 15 291 avec : le faible change.
        var sans = new Foyer(new SituationFoyer(SituationFamiliale.Marie), new RevenusPersonne(15_000m), new RevenusPersonne(5_000m));
        var avec = new Foyer(new SituationFoyer(SituationFamiliale.Marie), new RevenusPersonne(15_000m), new RevenusPersonne(5_000m, PensionsAlimentairesPercues: 12_000m));
        Assert.Equal(2, ImpotFoyer.Calculer(sans, P).PrelevementSource!.Individualises!.ConjointRevenusFaibles);
        Assert.Equal(1, ImpotFoyer.Calculer(avec, P).PrelevementSource!.Individualises!.ConjointRevenusFaibles);
    }
}
