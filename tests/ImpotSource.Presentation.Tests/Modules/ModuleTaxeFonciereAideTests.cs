using System.Reflection;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Module Taxe foncière (J26, D48), aide : chaque champ porte une aide non vide centralisée dans <see cref="AideChampsTaxeFonciere"/> (aucune aide orpheline), générique (aucun intitulé de l'avis), sans conseil ;
/// la fenêtre d'aide expose l'aide générale et l'élément mis en évidence (état testable sans WPF).
/// </summary>
public class ModuleTaxeFonciereAideTests
{
    private static IEnumerable<FieldInfo> Constantes() =>
        typeof(AideChampsTaxeFonciere).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(string));

    /// <summary>
    /// Aides produites à partir des paramètres (taux de frais, seuil ; J27 : âges, seuils de l'art. 1417) : méthodes publiques statiques à un paramètre <see cref="ImpotSource.Core.ParametresTaxeFonciere"/> ou
    /// <see cref="ImpotSource.Core.ParametresDispositifsTaxeFonciere"/>.
    /// </summary>
    private static IEnumerable<MethodInfo> Producteurs() =>
        typeof(AideChampsTaxeFonciere).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(m => m.ReturnType == typeof(string) && m.GetParameters().Length == 1);

    private static string Produire(MethodInfo m, ImpotSource.Core.ParametresTaxeFonciere p)
        => (string)m.Invoke(null, [m.GetParameters()[0].ParameterType == typeof(ImpotSource.Core.ParametresDispositifsTaxeFonciere) ? ImpotSource.Regles.FabriqueParametres.DispositifsTaxeFonciere(p.AnneeRevenus) : p])!;

    [Fact]
    public void Chaque_champ_et_chaque_case_a_une_aide_non_vide_et_un_nom_accessible()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.True(m.EntreesAide.Count >= 30, "Trop peu d'éléments : le contrôle ne prouve rien.");
        foreach (var e in m.EntreesAide)
        {
            Assert.False(string.IsNullOrWhiteSpace(e.Aide), "Aide vide : " + e.Cle);
            Assert.False(string.IsNullOrWhiteSpace(e.Libelle), "Libellé vide : " + e.Cle);
            Assert.Equal("Aide : " + e.Libelle, e.NomAide);
        }

        Assert.Equal(m.EntreesAide.Count, m.EntreesAide.Select(e => e.Cle).Distinct(StringComparer.Ordinal).Count());
        Assert.All(m.Champs, c => Assert.Contains(c, m.EntreesAide));
        Assert.Contains(m.Teom.CinqPremieresAnnees, m.EntreesAide);
    }

    [Fact]
    public void Aucune_aide_n_est_orpheline_chaque_constante_est_portee_par_un_element_ou_est_l_aide_generale()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        var utilisees = m.EntreesAide.Select(e => e.Aide).Append(m.AideGenerale).ToHashSet(StringComparer.Ordinal);
        var constantes = Constantes().ToList();
        var parametres = ImpotSource.Regles.FabriqueParametres.TaxeFonciere(2025);
        var produits = Producteurs().Select(x => (x.Name, Texte: Produire(x, parametres))).ToList();
        // J27 : 5 producteurs et 7 constantes d'aide de « Ma situation » s'ajoutent aux 7 producteurs et 25 constantes de J26.
        Assert.Equal(12, produits.Count);
        Assert.Equal(44, constantes.Count + produits.Count);
        foreach (var (nom, texte) in produits)
        {
            Assert.False(string.IsNullOrWhiteSpace(texte), "Aide vide : " + nom);
            Assert.Contains(texte, utilisees);
            Assert.True(texte.Length <= (nom == nameof(AideChampsTaxeFonciere.AideGenerale) ? 1500 : 800), "Aide trop longue : " + nom);
        }

        Assert.True(constantes.Count >= 20, "Trop peu de constantes : le contrôle ne prouve rien.");
        foreach (var f in constantes)
        {
            var texte = (string?)f.GetRawConstantValue();
            Assert.False(string.IsNullOrWhiteSpace(texte), "Aide vide : " + f.Name);
            Assert.Contains(texte!, utilisees);
            Assert.True(texte!.Length <= 800, "Aide trop longue (" + texte.Length + ") : " + f.Name);
        }

        // Réciproque : tout texte d'aide porté par un élément est une constante (aucun texte en dur dans le module).
        var textes = constantes.Select(f => (string?)f.GetRawConstantValue()).Concat(produits.Select(x => (string?)x.Texte)).ToHashSet(StringComparer.Ordinal);
        Assert.All(m.EntreesAide, e => Assert.Contains(e.Aide, textes));
    }

    [Fact]
    public void Les_aides_ne_reproduisent_aucun_intitule_de_l_avis_et_ne_donnent_aucun_conseil()
    {
        var p0 = ImpotSource.Regles.FabriqueParametres.TaxeFonciere(2025);
        foreach (var texte in Constantes().Select(f => (string)f.GetRawConstantValue()!).Concat(Producteurs().Select(x => Produire(x, p0))))
        {
            foreach (var mot in new[] { "réclam", "contest", "conseill", "devez", "recommand" })
            {
                Assert.DoesNotContain(mot, texte, StringComparison.OrdinalIgnoreCase);
            }
        }

        Assert.DoesNotContain("1388 bis", string.Concat(Constantes().Select(f => (string)f.GetRawConstantValue()!)), StringComparison.Ordinal);
        // J54, étape 3 (D73 partie 3, demande de Broly, écart assumé avec D48) : l'aide du revenu net dit où lire le chiffre sur l'avis ; les autres aides restent génériques.
        Assert.Contains("la ligne des bases donne une base par colonne", AideChampsTaxeFonciere.RevenuNet, StringComparison.Ordinal);
        Assert.Contains("ne sont pas reproduits", AideChampsTaxeFonciere.CommuneBase, StringComparison.Ordinal);
    }

    [Fact]
    public void L_aide_generale_cite_les_regles_deja_couvertes_et_le_contenu_3()
    {
        var a = OutilsTaxeFonciere.Nouveau().AideGenerale;
        Assert.Contains("12\u00A0€", a, StringComparison.Ordinal);
        foreach (var attendu in new[] { "1388", "1641", "1657", "1522", "V132", "V133", "0 €", "0.25.0", "contenu 3", "Propriétés non bâties" })
        {
            Assert.Contains(attendu, a, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Les_aides_des_champs_disent_obligatoire_ou_facultatif_et_leur_effet()
    {
        Assert.Contains("Obligatoire", AideChampsTaxeFonciere.RevenuNet, StringComparison.Ordinal);
        Assert.Contains("Obligatoire", AideChampsTaxeFonciere.CommuneBase, StringComparison.Ordinal);
        Assert.Contains("Obligatoire", AideChampsTaxeFonciere.CommuneTaux, StringComparison.Ordinal);
        Assert.Contains("obligatoires", AideChampsTaxeFonciere.EpciBase, StringComparison.Ordinal);
        Assert.Contains("aucune valeur n'est reprise du revenu net", AideChampsTaxeFonciere.EpciBase, StringComparison.Ordinal);
        Assert.Contains("Facultative", AideChampsTaxeFonciere.CommuneCotisation, StringComparison.Ordinal);
        Assert.Contains("tolérance de 0 €", AideChampsTaxeFonciere.CommuneCotisation, StringComparison.Ordinal);
        var p = ImpotSource.Regles.FabriqueParametres.TaxeFonciere(2025);
        Assert.Contains("1641, I-A, h", AideChampsTaxeFonciere.TeomCinqAnnees(p), StringComparison.Ordinal);
        Assert.Contains("1391", AideChampsTaxeFonciere.SituationAspaOuAsi + AideChampsTaxeFonciere.SituationAah + AideChampsTaxeFonciere.SituationOccupation, StringComparison.Ordinal);
        Assert.Contains("V133", AideChampsTaxeFonciere.MontantAPayerAvis(p), StringComparison.Ordinal);
        Assert.Contains("V132", AideChampsTaxeFonciere.TeomPartIncitative, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_champ_texte_porte_l_aide_de_sa_constante()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.Equal(AideChampsTaxeFonciere.RevenuNet, m.RevenuNet.Aide);
        Assert.Equal(AideChampsTaxeFonciere.CommuneTaux, m.Commune.Taux.Aide);
        Assert.Equal(AideChampsTaxeFonciere.TaxeIdfCotisation, m.TaxeIdf.Cotisation.Aide);
        Assert.Equal(AideChampsTaxeFonciere.TeomCinqAnnees(ImpotSource.Regles.FabriqueParametres.TaxeFonciere(2025)), m.Teom.CinqPremieresAnnees.Aide);
        Assert.Equal(AideChampsTaxeFonciere.MontantAPayerAvis(ImpotSource.Regles.FabriqueParametres.TaxeFonciere(2025)), m.MontantAPayerAvis.Aide);
    }

    [Fact]
    public void Le_bouton_d_aide_met_l_element_en_evidence_dans_la_fenetre_d_aide()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.Null(m.EntreeAideSelectionnee);
        var notifies = new List<string?>();
        m.PropertyChanged += (_, e) => notifies.Add(e.PropertyName);
        m.SelectionnerAide(m.Commune.Taux);
        Assert.Same(m.Commune.Taux, m.EntreeAideSelectionnee);
        Assert.Contains(nameof(ModuleTaxeFonciere.EntreeAideSelectionnee), notifies);
        m.SelectionnerAide(m.Teom.CinqPremieresAnnees);
        Assert.Same(m.Teom.CinqPremieresAnnees, m.EntreeAideSelectionnee);
        m.SelectionnerAide(null);
        Assert.Null(m.EntreeAideSelectionnee);
        Assert.Throws<ArgumentException>(() => m.SelectionnerAide(OutilsTaxeFonciere.Nouveau().RevenuNet));
        Assert.True(m.EstVide);
    }

    [Fact]
    public void Les_aides_qui_citent_un_taux_ou_le_seuil_suivent_les_parametres_et_utilisent_Formats()
    {
        var p = ImpotSource.Regles.FabriqueParametres.TaxeFonciere(2025);
        Assert.Contains("3\u00A0%", AideChampsTaxeFonciere.FraisTfpbGemapi(p), StringComparison.Ordinal);
        Assert.Contains("8\u00A0%", AideChampsTaxeFonciere.FraisSyndicatsTaxeIdf(p), StringComparison.Ordinal);
        Assert.Contains("9\u00A0%", AideChampsTaxeFonciere.FraisTse(p), StringComparison.Ordinal);
        Assert.Contains("12\u00A0€", AideChampsTaxeFonciere.MontantAPayerAvis(p), StringComparison.Ordinal);
        var src = p.SeuilMiseEnRecouvrement.Source;
        ImpotSource.Core.TauxFraisTaxeFonciere Frais(decimal degrevement, decimal assiette) => new(new ImpotSource.Core.ParametreFiscal(degrevement, src), new ImpotSource.Core.ParametreFiscal(assiette, src), new ImpotSource.Core.ParametreFiscal(degrevement + assiette, src));
        var autre = new ImpotSource.Core.ParametresTaxeFonciere(
            p.AnneeRevenus, Frais(0.02m, 0.005m), Frais(0.02m, 0.005m), Frais(0.04m, 0.06m), Frais(0.03m, 0.03m), Frais(0.03m, 0.03m), Frais(0.05m, 0.05m), Frais(0.01m, 0.01m),
            new ImpotSource.Core.ParametreFiscal(15m, src), p.TauxAbattementArt1388);
        var m = new ModuleTaxeFonciere(autre);
        Assert.Contains("2,5\u00A0%", m.FraisTfpbEtGemapi.Aide, StringComparison.Ordinal);
        Assert.Contains("6\u00A0%", m.FraisSyndicatsEtTaxeIdf.Aide, StringComparison.Ordinal);
        Assert.Contains("10\u00A0%", m.FraisTse.Aide, StringComparison.Ordinal);
        Assert.Contains("10\u00A0%", m.FraisTeom.Aide, StringComparison.Ordinal);
        Assert.Contains("2\u00A0%", m.FraisTeom.Aide, StringComparison.Ordinal);
        Assert.Contains("2\u00A0%", m.Teom.CinqPremieresAnnees.Aide, StringComparison.Ordinal);
        Assert.Contains("15\u00A0€", m.MontantAPayerAvis.Aide, StringComparison.Ordinal);
        Assert.Contains("15\u00A0€", m.AideGenerale, StringComparison.Ordinal);
        Assert.DoesNotContain("12\u00A0€", m.AideGenerale, StringComparison.Ordinal);
    }

    [Fact]
    public void Chaque_demande_d_aide_leve_AideDemandee_meme_pour_l_element_deja_selectionne()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        var demandes = 0;
        m.AideDemandee += (_, _) => demandes++;
        m.SelectionnerAide(m.Commune.Taux);
        m.SelectionnerAide(m.Commune.Taux);
        Assert.Equal(2, demandes);
        Assert.Same(m.Commune.Taux, m.EntreeAideSelectionnee);
    }

    [Fact]
    public void Le_libelle_d_une_base_ne_cite_aucun_abattement_non_couvert()
    {
        var a = AideChampsTaxeFonciere.CommuneBase;
        Assert.DoesNotContain("abattement", a, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("celle de sa ligne sur l'avis", a, StringComparison.Ordinal);
        Assert.Contains("tel que porté sur l'avis", AideChampsTaxeFonciere.RevenuNet, StringComparison.Ordinal);
    }
}
