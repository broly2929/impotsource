using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.Lecture.LiasseFictive;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// J37b, étape 2 (D56) : causes reproduites de « non trouvé » ou de valeur fausse pour les lignes 242, 244 et 262 de la 2033-B. PDF fictifs (montants inventés), mises en page variantes construites à partir de la page
/// fictive. Chaque test dit ce qui doit être lu : la valeur est lue (« lu » ou « à vérifier »), jamais « non trouvé » ni une valeur fausse.
/// </summary>
public class LiasseLibellesTests
{
    private const double Y242 = 735 - (11 * 12);
    private const double Y244 = 735 - (11 * 13);
    private const double Y262 = 735 - (11 * 18);

    private static List<(double X, double Y, string Texte)> Retire(List<(double X, double Y, string Texte)> p, double y, string texte)
    {
        Assert.Equal(1, p.Count(e => e.Y == y && e.Texte == texte));
        return [.. p.Where(e => !(e.Y == y && e.Texte == texte))];
    }

    private static List<(double X, double Y, string Texte)> Remplace(List<(double X, double Y, string Texte)> p, double y, string ancien, string nouveau)
    {
        var r = Retire(p, y, ancien);
        var x = p.Single(e => e.Y == y && e.Texte == ancien).X;
        r.Add((x, y, nouveau));
        return r;
    }

    private static ResultatLecture Lire(LiasseFictive l, Func<List<(double X, double Y, string Texte)>, List<(double X, double Y, string Texte)>> transfo) =>
        LiasseFictive.Lire(PdfDeTest.PositionneWinAnsi([.. transfo(l.PageB())], [.. l.PageC()]));

    private static void AssertLue(ResultatLecture r, int code, decimal attendu)
    {
        var v = Valeur(r, code);
        Assert.True(v.Valeur == attendu, $"poste {code} : valeur {v.Valeur?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "(aucune)"}, confiance {v.Confiance}, motif « {v.Motif} »");
        Assert.NotEqual(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
    }

    private static LiasseFictive AvecAutresCharges()
    {
        var l = new LiasseFictive();
        l.B[262] = "1 234";
        return l;
    }

    /// <summary>Libellé de la ligne <paramref name="y"/> coupé en deux lignes ; code et montant restent sur la première ligne (<paramref name="codeSurLaSeconde"/> faux) ou passent sur la seconde.</summary>
    private static Func<List<(double X, double Y, string Texte)>, List<(double X, double Y, string Texte)>> SurDeuxLignes(double y, string libelle, string premiere, string seconde, bool codeSurLaSeconde, double ecart = 6) => p =>
    {
        var q = Remplace(p, y, libelle, premiere);
        q.Add((46, y - ecart, seconde));
        return codeSurLaSeconde ? [.. q.Select(e => e.Y == y && e.X >= 400 ? (e.X, e.Y - ecart, e.Texte) : e)] : q;
    };

    private static void AssertNonLu(ResultatLecture r, int code)
    {
        var v = Valeur(r, code);
        Assert.True(v.Valeur is null, $"poste {code} : valeur {v.Valeur?.ToString(System.Globalization.CultureInfo.InvariantCulture)} lue alors que rien ne doit être deviné, confiance {v.Confiance}");
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
    }

    private static DescripteurDocument Modifie(Func<DescripteurDocument, DescripteurDocument> f) => f(Descripteur());

    private static DescripteurDocument ModifiePoste(string id, Func<PosteAttendu, PosteAttendu> f) =>
        Modifie(d => d with { Postes = [.. d.Postes.Select(p => p.Id == id ? f(p) : p)] });

    private static ResultatLecture LireAvec(DescripteurDocument d, List<(double X, double Y, string Texte)> pageB, List<(double X, double Y, string Texte)> pageC) =>
        MoteurLecture.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(PdfDeTest.PositionneWinAnsi([.. pageB], [.. pageC])), [d]);

    private static List<(double X, double Y, string Texte)> SansLigne(List<(double X, double Y, string Texte)> p, double y) => [.. p.Where(e => e.Y != y)];


    // --- Libellé sur deux lignes ------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ligne_244_libelle_sur_deux_lignes(bool codeSurLaSeconde)
    {
        var r = Lire(new LiasseFictive(), SurDeuxLignes(Y244, "Impôts, taxes et versements assimilés", "Impôts, taxes et versements", "assimilés", codeSurLaSeconde));

        AssertLue(r, 244, 700m);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ligne_262_libelle_sur_deux_lignes(bool codeSurLaSeconde)
    {
        var r = Lire(AvecAutresCharges(), SurDeuxLignes(Y262, "Autres charges", "Autres", "charges", codeSurLaSeconde));

        AssertLue(r, 262, 1234m);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ligne_242_libelle_sur_deux_lignes_dont_la_premiere_est_le_libelle_de_la_ligne_262(bool codeSurLaSeconde)
    {
        var r = Lire(AvecAutresCharges(), SurDeuxLignes(Y242, "Autres charges externes", "Autres charges", "externes", codeSurLaSeconde));

        AssertLue(r, 242, 920m);
        AssertLue(r, 262, 1234m);
    }

    [Fact]
    public void Le_controle_264_est_evaluable_quand_les_libelles_des_lignes_244_et_262_sont_sur_deux_lignes()
    {
        var l = new LiasseFictive();
        var r = Lire(l, p => SurDeuxLignes(Y262, "Autres charges", "Autres", "charges", false)(SurDeuxLignes(Y244, "Impôts, taxes et versements assimilés", "Impôts, taxes et versements", "assimilés", true)(p)));

        var c = r.Document!.Controles.Single(x => x.Id == "b-264-somme");
        Assert.True(c.Evaluable && c.Reussi, "b-264-somme non évaluable ou en échec");
    }

    // --- Code de ligne collé au montant -----------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("244700", 700)]
    [InlineData("2441 234", 1234)]
    public void Ligne_244_code_colle_au_montant_n_est_jamais_lu_comme_une_valeur_fausse(string colle, int vrai)
    {
        var r = Lire(new LiasseFictive(), p =>
        {
            var q = Retire(Retire(p, Y244, "244"), Y244, p.Single(e => e.Y == Y244 && e.X > 500).Texte);
            q.Add((486, Y244, colle));
            return q;
        });

        // Le code collé peut être un montant entier (« 244 700 » sans code) : deux lectures possibles, le poste est ambigu (non retenu) ; la bonne valeur est parmi les candidats.
        var v = Valeur(r, 244);
        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Contains((decimal)vrai, v.Candidats);
        Assert.Contains("ambigu", v.Motif, StringComparison.Ordinal);
        Assert.Contains("collé", v.Motif, StringComparison.Ordinal);
    }

    // --- Garde-fous de la règle des deux lignes : rien n'est deviné ------------------------------------------------------------------------------

    [Fact]
    public void Deux_lignes_code_present_sur_les_deux_lignes_rien_n_est_devine()
    {
        var r = Lire(new LiasseFictive(), p => [.. SurDeuxLignes(Y244, "Impôts, taxes et versements assimilés", "Impôts, taxes et versements", "assimilés", false)(p), (486, Y244 - 6, "244")]);

        AssertNonLu(r, 244);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Deux_lignes_code_present_sur_aucune_ligne_rien_n_est_devine(bool montantSurLaSeconde)
    {
        var l = new LiasseFictive();
        l.CodesAbsents.Add(244);

        AssertNonLu(Lire(l, SurDeuxLignes(Y244, "Impôts, taxes et versements assimilés", "Impôts, taxes et versements", "assimilés", montantSurLaSeconde)), 244);
    }

    [Fact]
    public void Deux_lignes_ecart_de_12_points_retenu()
    {
        var r = Lire(new LiasseFictive(), p => SurDeuxLignes(Y244, "Impôts, taxes et versements assimilés", "Impôts, taxes et versements", "assimilés", false, 12)(SansLigne(p, 581)));

        AssertLue(r, 244, 700m);
    }

    [Fact]
    public void Deux_lignes_ecart_de_12_5_points_refuse()
    {
        var r = Lire(new LiasseFictive(), p => SurDeuxLignes(Y244, "Impôts, taxes et versements assimilés", "Impôts, taxes et versements", "assimilés", false, 12.5)(SansLigne(p, 581)));

        AssertNonLu(r, 244);
    }

    [Fact]
    public void Deux_lignes_seconde_ligne_sur_une_autre_page_rien_n_est_devine()
    {
        // Poste sans page (portée : tout le document) : seule la comparaison des pages empêche d'associer la dernière ligne de la page B à la première ligne de la page C.
        var d = ModifiePoste("b-244", p => p with { Page = null });
        var l = new LiasseFictive();
        var b = Retire(l.PageB(), Y244, "Impôts, taxes et versements assimilés");
        b.Add((46, 8, "Impôts, taxes et versements"));
        b.Add((486, 8, "244"));
        b.Add((560 - 15, 8, "999"));
        var c = l.PageC();
        c.Add((46, 810, "assimilés"));

        AssertNonLu(LireAvec(d, b, c), 244);
    }

    [Fact]
    public void Deux_lignes_seconde_ligne_hors_de_la_portee_du_poste_rien_n_est_devine()
    {
        // Section de la page B qui se termine sur la ligne de la seconde ligne (fin exclue) : la première ligne est dans la section, la seconde n'y est pas.
        var d = Modifie(x => x with { Sections = [.. x.Sections, new SectionDePage("test-portee", "2033-B", "A - RÉSULTAT COMPTABLE", "FINSECTION")], Postes = [.. x.Postes.Select(p => p.Id == "b-244" ? p with { Section = "test-portee" } : p)] });
        var l = new LiasseFictive();
        var b = Retire(l.PageB(), Y244, "Impôts, taxes et versements assimilés");
        b.Add((46, 410, "Impôts, taxes et versements"));
        b.Add((486, 410, "244"));
        b.Add((545, 410, "999"));
        b.Add((46, 403, "assimilés"));
        b.Add((300, 403, "FINSECTION"));

        AssertNonLu(LireAvec(d, b, l.PageC()), 244);
    }

    [Fact]
    public void Deux_lignes_poste_deja_trouve_sur_une_ligne_n_est_pas_modifie_par_une_cesure_ailleurs()
    {
        var l = new LiasseFictive();
        var b = l.PageB();
        b.Add((46, 30, "Impôts, taxes et versements"));
        b.Add((486, 30, "244"));
        b.Add((545, 30, "111"));
        b.Add((46, 24, "assimilés"));

        AssertLue(LireAvec(Descripteur(), b, l.PageC()), 244, 700m);
    }

    [Fact]
    public void Deux_lignes_debut_du_libelle_au_milieu_de_la_ligne_rien_n_est_devine()
    {
        var r = Lire(new LiasseFictive(), SurDeuxLignes(Y244, "Impôts, taxes et versements assimilés", "Impôts, taxes et versements divers", "assimilés", false));

        AssertNonLu(r, 244);
    }

    [Fact]
    public void Deux_lignes_jeton_egal_au_code_mais_fin_d_un_montant_n_est_pas_un_code()
    {
        // Code 244 non imprimé, montant « 1 244 » : le jeton « 244 » est le dernier groupe du montant, pas le code de la ligne.
        var l = new LiasseFictive();
        l.CodesAbsents.Add(244);
        l.B[244] = "1 244";

        AssertNonLu(Lire(l, SurDeuxLignes(Y244, "Impôts, taxes et versements assimilés", "Impôts, taxes et versements", "assimilés", false)), 244);
    }

    [Fact]
    public void Deux_lignes_jeton_egal_au_code_mais_montant_d_un_autre_code_n_est_pas_un_code()
    {
        // Le code imprimé est celui d'une autre ligne (250), le montant « 244 » qui le suit n'est pas le code de la ligne 244.
        var l = new LiasseFictive();
        l.CodesRemplaces[244] = "250";
        l.B[244] = "244";

        AssertNonLu(Lire(l, SurDeuxLignes(Y244, "Impôts, taxes et versements assimilés", "Impôts, taxes et versements", "assimilés", false)), 244);
    }

    [Fact]
    public void Deux_lignes_deux_postes_revendiquent_les_memes_lignes_aucun_n_est_devine()
    {
        // Le poste 242 prend aussi le libellé de la ligne 244 pour synonyme, son code est sur la seconde ligne, celui du 244 sur la première : aucun des deux n'est choisi.
        var d = ModifiePoste("b-242", p => p with { Synonymes = [.. p.Synonymes, new Synonyme("Impôts, taxes et versements assimilés", OrigineSynonyme.Officiel, "2026-12-07")] });
        var l = new LiasseFictive();
        var b = Retire(l.PageB(), Y242, "Autres charges externes");
        b = SurDeuxLignes(Y244, "Impôts, taxes et versements assimilés", "Impôts, taxes et versements", "assimilés", false)(b);
        b.Add((486, Y244 - 6, "242"));

        var r = LireAvec(d, b, l.PageC());
        AssertNonLu(r, 244);
        AssertNonLu(r, 242);
    }

    [Fact]
    public void Non_regression_montant_d_un_seul_jeton_commencant_par_le_code_sur_une_ligne_qui_porte_le_code()
    {
        var l = new LiasseFictive();
        l.B[244] = "2440";

        AssertLue(LireAvec(Descripteur(), l.PageB(), l.PageC()), 244, 2440m);
    }
}
