using ImpotSource.Presentation.Import;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>
/// J39, étape 2 : lignes du récapitulatif de la déclaration à la FORME RÉELLE (empreinte d'une déclaration réelle, mots masqués par « X », montants inventés) pour les cases de la série 5 (location
/// meublée non professionnelle), les intertitres, la ligne d'identification et les blocs de détail. Les cases de la série 5 du catalogue sont lues depuis J15 (D42) : ces tests gardent ce comportement
/// sur la forme réelle des lignes (« - Déclarant 1 : N », mot quelconque après le tiret de 5WE, année dans le libellé de 5GH à 5GJ). Foyers fictifs ; les mots sont construits à la main.
/// </summary>
public class AnalyseDeclarationFormeReelleTests
{
    private const int Millesime = 2025;
    private const double PasLigne = 14;

    private static List<MotPositionne> Ligne(int page, double y, string texte, double x = 40)
    {
        var mots = new List<MotPositionne>();
        foreach (var jeton in texte.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            mots.Add(new MotPositionne(page, jeton, x, x + (6 * jeton.Length), y));
            x += (6 * jeton.Length) + 6;
        }

        return mots;
    }

    private static List<MotPositionne> Entete(int millesime) =>
        [.. Ligne(1, 810, "FOYER FICTIF - document genere par ImpotSource"), .. Ligne(1, 780, $"DÉCLARATION DES REVENUS {millesime}"), .. Ligne(1, 766, "Formulaire 2042")];

    /// <summary>Page 2 minimale : « Célibataire ........ C » coché.</summary>
    private static List<MotPositionne> SituationC() =>
        [.. Ligne(2, 778, "Libellé ........", 40), .. Ligne(2, 778, "C", 150), new MotPositionne(2, "X", 147, 153, 780)];

    private static ImportDeclaration Lire(int millesimePdf, params string[] recap)
    {
        var mots = new List<MotPositionne>(Entete(millesimePdf));
        mots.AddRange(SituationC());
        for (var i = 0; i < recap.Length; i++)
        {
            mots.AddRange(Ligne(3, 780 - (PasLigne * i), recap[i]));
        }

        var r = AnalyseDeclaration.Analyser(mots, Millesime);
        Assert.True(r.EstReussi, r.Erreur?.Message);
        return r.Import!;
    }

    private static ImportDeclaration Lire(params string[] recap) => Lire(Millesime, recap);

    private static string[] AVerifier(ImportDeclaration import) =>
        import.Lignes.Where(l => l.Statut == StatutImport.AVerifier).Select(l => l.Code + "=" + l.Valeur).Order(StringComparer.Ordinal).ToArray();

    [Fact]
    public void Les_cases_5NA_5NM_5NY_a_la_forme_reelle_sont_lues_dans_leur_case_a_verifier()
    {
        var import = Lire(
            "Location meublées non professionnelles",
            "Revenus des locations meublées non professionnelles",
            "5NA Revenus locations meublées non professionnelles - Déclarant 1 : 9000",
            "5NM Location meublée déjà X aux X. Sociaux - Déclarant 1 : 2500",
            "5NY Locations meublées non X. - Déficit - Déclarant 1 : 1200");

        Assert.Equal(["5NA=9000", "5NM=2500", "5NY=1200"], AVerifier(import));
        Assert.DoesNotContain(import.Lignes, l => l.Statut == StatutImport.Ignore && l.Code.StartsWith('5'));
    }

    [Theory]
    [InlineData("5WE", "Déclarant")]
    [InlineData("5WE", "X")]
    [InlineData("5WE", "Conjoint")]
    [InlineData("5XE", "X")]
    [InlineData("5YE", "Personne")]
    public void La_ligne_5WE_a_mot_quelconque_apres_le_tiret_est_lue_dans_la_case_du_code(string code, string mot)
    {
        var import = Lire($"{code} Déficits X des organismes de X. X - {mot} : 600");

        Assert.Equal([code + "=600"], AVerifier(import));
    }

    [Fact]
    public void Les_cases_5GH_5GI_5GJ_ont_pour_valeur_le_montant_apres_les_deux_points_jamais_l_annee_du_libelle()
    {
        var import = Lire(
            "5GH Locations meublées non professionnelles - Déficit de 2022 : 1500",
            "5GI Locations meublées non professionnelles - Déficit de 2023 : 800",
            "5GJ Locations meublées non professionnelles - Déficit de 2024 : 300");

        Assert.Equal(["5GH=1500", "5GI=800", "5GJ=300"], AVerifier(import));
    }

    [Fact]
    public void Un_deux_points_dans_le_libelle_ne_decale_pas_la_valeur_lue_apres_le_dernier_deux_points()
    {
        var import = Lire("5NA Revenus locations meublées : détail - Déclarant 1 : 9000", "1AJ Salaires - Déclarant 1 : 30000");

        Assert.Equal(["1AJ=30000", "5NA=9000"], AVerifier(import));
    }

    [Fact]
    public void Les_autres_lignes_du_recapitulatif_a_la_forme_reelle_sont_lues_a_cote_des_cases_de_location_meublee()
    {
        var import = Lire(
            "1AJ Salaires - Déclarant 1 : 30000",
            "5NA Revenus locations meublées non professionnelles - Déclarant 1 : 9000",
            "7EA Enfant X - Collège - Nombre : 2",
            "8HV X sur salaires et pensions - Déclarant 1 : 1234");

        Assert.Equal(["1AJ=30000", "5NA=9000", "7EA=2", "8HV=1234"], AVerifier(import));
    }

    [Fact]
    public void La_ligne_d_identification_et_les_intertitres_ne_sont_jamais_des_cases()
    {
        var import = Lire(
            "Location meublées non professionnelles",
            "Revenus des locations meublées non professionnelles",
            "X X / 12 X X X 34 X X / 56",
            "5NA Revenus locations meublées non professionnelles - Déclarant 1 : 9000");

        Assert.Equal(["5NA"], import.Lignes.Where(l => l.Code != "Situation" && l.Code != "0DA").Select(l => l.Code).ToArray());
    }

    [Fact]
    public void Le_bloc_de_detail_1AJ_parenthese_et_ses_lignes_ne_sont_jamais_des_cases()
    {
        var import = Lire(
            "1AJ Salaires - Déclarant 1 : 30000",
            "1AJ) Salaires - Déclarant 1",
            "30000 - X X X : 30000 euros",
            "Total : 30000 euros");

        Assert.Equal(["1AJ=30000"], AVerifier(import));
        Assert.Single(import.Lignes, l => l.Code == "1AJ");
        Assert.DoesNotContain(import.Lignes, l => l.Code == "1AJ)" || l.Code.StartsWith("300", StringComparison.Ordinal) || l.Code.StartsWith("Tot", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("5CD", "Durée de l'exercice en mois - Déclarant 1 : 12")]
    [InlineData("5DD", "Durée de l'exercice en mois - Déclarant 2 : 12")]
    [InlineData("5FD", "Durée de l'exercice en mois - Personne à charge : 12")]
    [InlineData("5CF", "Cession ou cessation - Déclarant 1 : 1")]
    [InlineData("5CI", "Cession ou cessation - Déclarant 2 : 1")]
    [InlineData("5CM", "Cession ou cessation - Personne à charge : 1")]
    public void Les_cases_de_duree_et_de_cession_absentes_du_catalogue_sont_non_reconnues_sans_valeur(string code, string suite)
    {
        var import = Lire($"{code} {suite}", "5NA Revenus locations meublées non professionnelles - Déclarant 1 : 9000");

        var ligne = Assert.Single(import.Lignes, l => l.Code == code);
        Assert.Equal(StatutImport.Ignore, ligne.Statut);
        Assert.Equal(string.Empty, ligne.Valeur);
        Assert.Contains("code non reconnu", ligne.Motif, StringComparison.Ordinal);
        Assert.DoesNotContain(import.Lignes, l => l.Valeur == "12" || l.Libelle.Contains("exercice", StringComparison.Ordinal));
        Assert.Equal(["5NA=9000"], AVerifier(import));
    }

    [Fact]
    public void Pour_un_pdf_de_l_annee_precedente_les_cases_5GA_a_5GJ_sont_ignorees_et_les_autres_cases_5_restent_lues()
    {
        var codes = Enumerable.Range(0, 10).Select(i => "5G" + (char)('A' + i)).ToArray();
        var recap = codes.Select(c => $"{c} Locations meublées non professionnelles - Déficit de 2020 : 700").Append("5NA Revenus locations meublées non professionnelles - Déclarant 1 : 9000").ToArray();

        var import = Lire(Millesime - 1, recap);

        Assert.True(import.AnneePrecedente);
        Assert.Equal(["5NA=9000"], AVerifier(import));
        Assert.All(codes, c =>
        {
            var l = Assert.Single(import.Lignes, x => x.Code == c);
            Assert.Equal(StatutImport.Ignore, l.Statut);
            Assert.Contains("sens différent", l.Motif, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Les_cases_6PS_et_6PT_du_recapitulatif_sont_lues_a_verifier_par_le_mecanisme_commun()
    {
        var import = Lire(
            "6PS Plafond d'épargne retraite - Déclarant 1 : 12345",
            "6PT Plafond d'épargne retraite - Déclarant 2 : 6789");

        Assert.Equal(["6PS=12345", "6PT=6789"], AVerifier(import));
    }
}
