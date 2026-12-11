using System.Reflection;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// J23c (D45), aide par champ : chaque champ de saisie du module porte une aide non vide, centralisée dans <see cref="AideChampsLmnp"/> ; les aides des listes et des cases sont des constantes publiques de la même classe
/// (liées au XAML par x:Static). Les textes décrivent le comportement du code actuel. Foyers fictifs.
/// </summary>
public class ModuleLmnpAideChampsTests
{
    /// <summary>Module complètement peuplé : bien avec immobilisation, charge et différé ; titulaire avec charge non afférente ; déficits (tous les champs du module).</summary>
    internal static ModuleLmnp Peuple()
    {
        var module = OutilsLmnp.Nouveau();
        var bien = OutilsLmnp.Bien(module, "6 000");
        bien.AjouterCharge();
        bien.AjouterDiffere();
        module.Titulaires[0].AjouterCharge();
        return module;
    }

    internal static IEnumerable<(string Contexte, ChampLmnp Champ)> TousLesChamps(ModuleLmnp module) =>
        module.Biens.SelectMany(b => b.Champs).Concat(module.Titulaires.SelectMany(t => t.Champs)).Concat(module.Deficits.SelectMany(d => d.Champs));

    private static IEnumerable<FieldInfo> Aides() =>
        typeof(AideChampsLmnp).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(string));

    [Fact]
    public void Chaque_champ_d_un_module_peuple_a_une_aide_non_vide()
    {
        var champs = TousLesChamps(Peuple()).ToList();
        Assert.True(champs.Count >= 25, "Trop peu de champs : le contrôle ne prouve rien.");
        foreach (var (contexte, champ) in champs)
        {
            Assert.False(string.IsNullOrWhiteSpace(champ.Aide), "Aide vide : " + contexte);
            Assert.Equal("Aide : " + champ.Libelle, champ.NomAide);
        }
    }

    [Fact]
    public void Chaque_aide_statique_est_non_vide_et_courte()
    {
        var aides = Aides().ToList();
        Assert.True(aides.Count >= 28, "Trop peu d'aides : le contrôle ne prouve rien.");
        foreach (var f in aides)
        {
            var texte = (string?)f.GetRawConstantValue();
            Assert.False(string.IsNullOrWhiteSpace(texte), "Aide vide : " + f.Name);
            Assert.True(texte!.Length <= 700, "Aide trop longue (" + texte.Length + " caractères) : " + f.Name);
        }
    }

    [Fact]
    public void Les_aides_des_listes_et_des_cases_sont_exposees_en_statique()
    {
        foreach (var nom in new[] { "ListeOptionFrais", "ListeTitulaire", "ListeNatureImmobilisation", "ListeNatureCharge", "CaseSuperSimplifiee", "CaseNonLoue", "CaseCotisations" })
        {
            var champ = typeof(AideChampsLmnp).GetField(nom, BindingFlags.Public | BindingFlags.Static);
            Assert.NotNull(champ);
            Assert.False(string.IsNullOrWhiteSpace((string?)champ!.GetRawConstantValue()));
        }
    }

    [Fact]
    public void Un_champ_de_titulaire_a_l_aide_des_charges_non_afferentes_et_un_champ_de_bien_celle_des_charges_du_bien()
    {
        var module = Peuple();
        var bien = module.Biens[0];
        Assert.Equal(AideChampsLmnp.LibelleCharge, bien.Charges[0].Libelle.Aide);
        Assert.Equal(AideChampsLmnp.MontantCharge, bien.Charges[0].Montant.Aide);
        Assert.Equal(AideChampsLmnp.LibelleChargeNonAfferente, module.Titulaires[0].ChargesNonAfferentes[0].Libelle.Aide);
        Assert.Equal(AideChampsLmnp.MontantChargeNonAfferente, module.Titulaires[0].ChargesNonAfferentes[0].Montant.Aide);
        Assert.NotEqual(AideChampsLmnp.LibelleCharge, AideChampsLmnp.LibelleChargeNonAfferente);
        Assert.Equal(AideChampsLmnp.Deficit, module.Deficits[0].Montant.Aide);
    }

    [Fact]
    public void L_option_des_frais_dit_qu_elle_est_sans_effet_sans_frais_et_commune_a_tous_les_biens()
    {
        var a = AideChampsLmnp.ListeOptionFrais;
        Assert.Contains("sans effet", a, StringComparison.Ordinal);
        Assert.Contains("aucun frais", a, StringComparison.Ordinal);
        Assert.Contains("comptable", a, StringComparison.Ordinal);
        Assert.Contains("incorporés", a, StringComparison.Ordinal);
        Assert.Contains("en charges", a, StringComparison.Ordinal);
        Assert.Contains("tous les logements", a, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_frais_d_acquisition_sont_facultatifs_et_a_laisser_vides_pour_un_achat_repris_d_un_comptable()
    {
        var a = AideChampsLmnp.FraisAcquisition;
        Assert.Contains("facultatif", a, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("laisser vide", a, StringComparison.Ordinal);
        Assert.Contains("valeur brute", a, StringComparison.Ordinal);
        Assert.Contains("déduits", a, StringComparison.Ordinal);
    }

    [Fact]
    public void La_date_d_acquisition_reste_facultative_et_decrit_le_comportement_du_code()
    {
        var a = AideChampsLmnp.DateAcquisition;
        Assert.Contains("facultative", a, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("obligatoire", a.Replace("n'est pas obligatoire", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.Contains("en charges", a, StringComparison.Ordinal);
        Assert.Contains("vide", a, StringComparison.Ordinal);
        Assert.Contains("année antérieure", a, StringComparison.Ordinal);
        Assert.False(OutilsLmnp.Nouveau().AjouterBien().DateAcquisition.Obligatoire);
    }

    [Fact]
    public void Les_champs_a_sens_impose_portent_les_mentions_verifiees_dans_le_code()
    {
        Assert.Contains("sans effet sur le calcul", AideChampsLmnp.CaseSuperSimplifiee, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("01/01", AideChampsLmnp.DebutLocation, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("facultatif", AideChampsLmnp.DebutLocation, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("31/12", AideChampsLmnp.FinLocation, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("définitivement", AideChampsLmnp.FinLocation, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("locataires", AideChampsLmnp.FinLocation, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("valeur brute", AideChampsLmnp.ValeurOrigine, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("valeur nette", AideChampsLmnp.ValeurOrigine, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("date d'origine", AideChampsLmnp.MiseEnService, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("01/01", AideChampsLmnp.MiseEnService, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("cession", AideChampsLmnp.MiseEnService, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("100 ÷ taux", AideChampsLmnp.DureeAmortissement, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("aucune valeur par défaut", AideChampsLmnp.DureeAmortissement, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("terrain", AideChampsLmnp.DureeAmortissement, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("39 C", AideChampsLmnp.AnneeOrigineDiffere, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("39 C", AideChampsLmnp.MontantDiffere, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("contrôle", AideChampsLmnp.CumulComptable, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("5GA", AideChampsLmnp.Deficit, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("terrain", AideChampsLmnp.ListeNatureImmobilisation, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Aucune_aide_ne_contient_de_conseil()
    {
        foreach (var f in Aides())
        {
            var texte = (string)f.GetRawConstantValue()!;
            foreach (var formule in new[] { "vous devriez", "nous vous conseillons", "il est préférable", "il vaut mieux", "optimisez" })
            {
                Assert.DoesNotContain(formule, texte, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
