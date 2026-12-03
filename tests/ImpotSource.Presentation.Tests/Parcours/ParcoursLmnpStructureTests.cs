using ImpotSource.Presentation.Modules.Lmnp.Parcours;
using ImpotSource.Presentation.Parcours;
using static ImpotSource.Presentation.Tests.Parcours.TextesRapportLmnp;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Structure du parcours « Location meublée » (J32, passe A) : sections, ordre, textes mot pour mot du rapport du verificateur-fiscal du 2026-12-03 et de son erratum, types, choix, cases écrites, aides, sources. Foyers fictifs seulement.
/// Ordre : les questions du bilan (I20 à I25) précèdent I7 à I13 pour que les conditions ne référencent que des questions précédentes (I7 dépend de I25) ; la lecture visible reste celle du rapport dans chaque branche.
/// </summary>
public class ParcoursLmnpStructureTests
{
    private static readonly string[] IdsRegimes = ["A1N", "A2N", "A2Nc", "A3N", "A1O", "A2O", "A2Oc", "A3O", "A1P", "A2P", "A2Pc", "A3P"];

    private static readonly string[] IdsMicro =
        [.. new[] { "N", "O", "P" }.SelectMany(x => new[] { "M1", "M2", "M3", "M4", "M5", "M6" }.Select(m => m + x))];

    private static readonly string[] IdsCalcule = [.. new[] { "N", "O", "P" }.SelectMany(x => new[] { "R1", "R2", "R3", "R4" }.Select(m => m + x))];

    private static readonly string[] IdsLocation = ["B1", "B2", "B3", "B4", "B5"];

    private static readonly string[] IdsCharges = ["C1", "C2", "C3", "C4", "C5", "C6"];

    private static readonly string[] IdsBien =
        ["A4", "I1", "I2", "I3", "I4", "I5", "I6", "I20", "I21", "I22", "I23", "I24", "I25", "I7", "I8", "I9", "I10", "I11", "I12", "I13", "I13a", "I13b", "I13c"];

    private static readonly string[] IdsFrais = ["A5N", "A5Na", "A5O", "A5Oa", "A5P", "A5Pa"];

    private static readonly string[] IdsCas = ["P0", "P1", "P1a", "P2", "P3", .. "ABCDEFGHIJ".Select(c => "P3" + char.ToLowerInvariant(c))];

    private static readonly Dictionary<string, TypeQuestion> Types = BuildTypes();

    private static Dictionary<string, TypeQuestion> BuildTypes()
    {
        var t = new Dictionary<string, TypeQuestion>(StringComparer.Ordinal);
        foreach (var x in new[] { "N", "O", "P" })
        {
            t["A1" + x] = TypeQuestion.Choix;
            foreach (var id in new[] { "A2" + x, "A2" + x + "c", "A3" + x, "A5" + x }) { t[id] = TypeQuestion.OuiNon; }
            foreach (var m in new[] { "M1", "M2", "M3", "M4", "M5", "M6", "R1", "R2", "R3", "R4" }) { t[m + x] = TypeQuestion.Montant; }
            t["A5" + x + "a"] = TypeQuestion.Montant;
        }

        foreach (var id in new[] { "B2", "C1", "C2", "C3", "C4", "C5", "I3", "I4", "I5", "I7", "I10", "I13a", "I20", "I21", "I22" }) { t[id] = TypeQuestion.Montant; }
        foreach (var id in new[] { "B3", "A4" }) { t[id] = TypeQuestion.Choix; }
        foreach (var id in new[] { "B4", "B5", "I2", "I9", "I12", "I13c", "I23", "P1a" }) { t[id] = TypeQuestion.Date; }
        foreach (var id in new[] { "I6", "I8", "I11", "I13b", "I24" }) { t[id] = TypeQuestion.Entier; }
        foreach (var id in new[] { "C6", "I1", "I13", "I25", "P0", "P1", "P2", "P3" }) { t[id] = TypeQuestion.OuiNon; }
        t["B1"] = TypeQuestion.Texte;
        foreach (var c in "abcdefghij") { t["P3" + c] = TypeQuestion.Montant; }
        return t;
    }

    private static string[] Ids(SectionParcours s) => [.. s.Questions.Select(q => q.Id)];

    [Fact]
    public void Les_huit_sections_sont_titrees_et_ordonnees()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        Assert.Equal(Sections, p.Sections.Select(s => s.Titre).ToArray());
        Assert.Equal(Enum.GetNames<IdSectionLmnp>(), p.Sections.Select(s => s.Id).ToArray());
    }

    [Fact]
    public void Les_questions_de_chaque_section_sont_dans_l_ordre_prevu()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        Assert.Equal(IdsRegimes, Ids(p.Sections[0]));
        Assert.Equal(IdsMicro, Ids(p.Sections[1]));
        Assert.Equal(IdsCalcule, Ids(p.Sections[2]));
        Assert.Equal(IdsLocation, Ids(p.Sections[3]));
        Assert.Equal(IdsCharges, Ids(p.Sections[4]));
        Assert.Equal(IdsBien, Ids(p.Sections[5]));
        Assert.Equal(IdsFrais, Ids(p.Sections[6]));
        Assert.Equal(IdsCas, Ids(p.Sections[7]));
    }

    [Fact]
    public void Les_loyers_sont_la_deuxieme_question_de_la_section_Votre_location_apres_le_nom_et_ne_sont_pas_facultatifs()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        var s = p.Sections[3];
        Assert.Equal("B1", s.Questions[0].Id);
        Assert.Equal("B2", s.Questions[1].Id);
        Assert.DoesNotContain("facultatif", s.Questions[1].Texte, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("facultatif", s.Questions[1].Aide, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Chaque_texte_et_chaque_aide_reprend_mot_pour_mot_le_rapport()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        foreach (var (id, (texte, aide)) in Questions)
        {
            Assert.Equal(Annees(texte), p[id].Texte);
            Assert.Equal(Annees(aide), p[id].Aide);
        }
    }

    [Fact]
    public void Toutes_les_questions_du_rapport_existent_et_aucune_autre_n_est_posee()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        var attendues = Questions.Keys.Concat("abcdefghij".Select(c => "P3" + c)).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Equal(attendues, p.Questions.Select(q => q.Id).OrderBy(x => x, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void Les_dix_questions_de_deficits_portent_l_annee_et_le_code_de_la_case_fournis_par_le_module()
    {
        var (m, _, p) = OutilsParcoursLmnp.Nouveau();
        for (var i = 0; i < 10; i++)
        {
            var q = p["P3" + (char)('a' + i)];
            Assert.Equal($"Déficit de {m.Deficits[i].AnneeOrigine} pas encore déduit (case {m.Deficits[i].Code})", q.Texte);
            Assert.Equal(["5G" + (char)('A' + i)], q.Codes);
            Assert.Equal(Annees(Questions["P3"].Aide), p["P3"].Aide);
            Assert.Equal(Divers["P3x.aide"].Replace("{année}", m.Deficits[i].AnneeOrigine.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal), q.Aide);
            Assert.False(string.IsNullOrWhiteSpace(q.Source));
        }
    }

    [Fact]
    public void Les_types_de_question_sont_ceux_du_rapport()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        Assert.Equal(Types.Count, p.Questions.Count);
        foreach (var q in p.Questions)
        {
            Assert.Equal(Types[q.Id], q.Type);
        }

        Assert.True(p["B1"].EstTexte);
    }

    [Fact]
    public void Les_choix_sont_ceux_du_rapport()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        foreach (var x in new[] { "N", "O", "P" })
        {
            Assert.Equal([(string.Empty, ParcoursLmnp.LibelleSansReponse), .. Choix["A1"].Select(c => (c.Valeur, c.Libelle))], p["A1" + x].Options.Select(o => (o.Valeur, o.Libelle)).ToArray());
        }

        Assert.Equal(Choix["B3"], p["B3"].Options.Select(o => (o.Valeur, o.Libelle)).ToArray());
        Assert.Equal(Choix["A4"], p["A4"].Options.Select(o => (o.Valeur, o.Libelle)).ToArray());
    }

    [Fact]
    public void Les_cases_de_l_impot_ecrites_par_les_questions_sont_celles_du_rapport()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        var attendu = new Dictionary<string, string[]>(StringComparer.Ordinal) { ["P3a"] = ["5GA"], ["P3j"] = ["5GJ"] };
        foreach (var x in new[] { "N", "O", "P" })
        {
            var we = x switch { "N" => "5WE", "O" => "5XE", _ => "5YE" };
            attendu["M1" + x] = ["5" + x + "I"];
            attendu["M2" + x] = ["5" + x + "G"];
            attendu["M3" + x] = ["5" + x + "H"];
            attendu["M4" + x] = ["5" + x + "L"];
            attendu["M5" + x] = ["5" + x + "J"];
            attendu["M6" + x] = ["5" + x + "K"];
            attendu["A2" + x] = ["5" + x + "J", "5" + x + "K", "5" + x + "L"];
            attendu["A2" + x + "c"] = ["5" + x + "M", we];
            attendu["R1" + x] = ["5" + x + "A"];
            attendu["R2" + x] = ["5" + x + "Y"];
            attendu["R3" + x] = ["5" + x + "M"];
            attendu["R4" + x] = [we];
        }

        foreach (var (id, codes) in attendu)
        {
            Assert.Equal(codes, p[id].Codes);
        }

        Assert.Equal("(cases 5NJ, 5NK, 5NL)", p["A2N"].CodesAffiches);
        Assert.Equal("(case 5NI)", p["M1N"].CodesAffiches);
    }

    [Fact]
    public void Les_groupes_repetables_portent_les_textes_du_rapport()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        OutilsParcoursLmnp.Logement(p, "Studio");
        p["A1N"].Reponse = "reel";
        p["C6"].Reponse = "oui";
        Assert.Equal(Divers["C6.ajouter"], p.AutresCharges.LibelleAjouter);
        Assert.Equal(Divers["C6.retirer"], p.AutresCharges.LibelleRetirer);
        p.AutresCharges.Ajouter();
        var l = p.AutresCharges.Lignes[0].Questions;
        Assert.Equal(["C6a", "C6b", "C6c"], l.Select(q => q.Id).ToArray());
        Assert.Equal(Groupes["C6a"], l[0].Texte);
        Assert.Equal(Annees(Groupes["C6c"]), l[2].Texte);
        Assert.Equal(Annees(Groupes["C6b"]), l[1].Texte);
        Assert.Equal(Choix["C6b"], l[1].Options.Select(o => (o.Valeur, o.Libelle)).ToArray());
        Assert.Equal([TypeQuestion.Texte, TypeQuestion.Choix, TypeQuestion.Montant], l.Select(q => q.Type).ToArray());
        Assert.Equal(Divers["P2.ajouter"], p.Differes.LibelleAjouter);
        Assert.Equal(Divers["P2.retirer"], p.Differes.LibelleRetirer);
        p.Differes.Ajouter();
        var d = p.Differes.Lignes[0].Questions;
        Assert.Equal(["P2a", "P2b"], d.Select(q => q.Id).ToArray());
        Assert.Equal(Groupes["P2a"], d[0].Texte);
        Assert.Equal(Groupes["P2b"], d[1].Texte);
        Assert.Equal([TypeQuestion.Annee, TypeQuestion.Montant], d.Select(q => q.Type).ToArray());
        var f = p.FraisActivite("N");
        f.Ajouter();
        Assert.Equal(["A5Nb", "A5Nc", "A5Nd"], f.Lignes[0].Questions.Select(q => q.Id).ToArray());
        Assert.Equal(Groupes["A5ba"], f.Lignes[0].Questions[0].Texte);
    }

    [Fact]
    public void Introduction_selecteur_renvoi_et_reprise_sont_ceux_du_rapport()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        Assert.Equal(Divers["intro"], p.Introduction);
        Assert.Equal(Divers["introAide"], p.AideIntroduction);
        Assert.False(p.AideIntroductionDepliee);
        p.BasculerAideIntroduction();
        Assert.True(p.AideIntroductionDepliee);
        Assert.Equal("Aide : " + Divers["intro"], p.NomAccessibleAideIntroduction);
        Assert.Equal(Divers["sel.libelle"], p.LibelleSelecteur);
        Assert.Equal(Divers["sel.ajouter"], p.LibelleAjouterLogement);
        Assert.Equal(Divers["sel.supprimer"], p.LibelleSupprimerLogement);
        Assert.Equal(Divers["renvoi"], p.Renvoi);
        var reprise = ParcoursLmnp.LibelleReprise;
        Assert.Equal(Divers["reprise.libelle"], reprise);
        Assert.Equal(Divers["reprise.texte"], p.TexteReprise);
        Assert.Equal("Ce que ce parcours ne demande pas", ParcoursLmnp.TitreRenvoi);
        Assert.Equal("Saisies faites dans la vue experte", ParcoursLmnp.TitreLectureSeule);
        Assert.Equal("Glossaire", ParcoursLmnp.TitreGlossaire);
        Assert.Equal("Sans réponse", ParcoursLmnp.LibelleSansReponse);
        Assert.Equal("(pour tous vos logements)", ParcoursLmnp.MentionPourTousLesLogements);
    }

    [Fact]
    public void Les_sources_et_aides_des_charges_nommees_sont_celles_du_rapport_du_2026_12_03()
    {
        const string aideLigne = "Reprenez la ligne où votre comptable a rangé cette charge. Sans comptable, prenez la ligne dont le nom correspond à la charge. Quelle que soit la ligne, la charge réduit le résultat.";
        var groupes = TextesParcoursLmnp.Groupes.ToDictionary(g => g.Id, StringComparer.Ordinal);
        Assert.Equal("BOI-BIC-AMT-20-40-10-20-20170301 § 60 ; D43", groupes["C6a"].Source);
        Assert.Equal(aideLigne, groupes["C6b"].Aide);
        Assert.Equal("BOI-BIC-AMT-20-40-10-20-20170301 § 60 ; D43", groupes["C6b"].Source);
        foreach (var x in new[] { "N", "O", "P" })
        {
            Assert.Equal("BOI-BIC-AMT-20-40-10-20-20170301 § 70 ; D43", groupes["A5" + x + "b"].Source);
            Assert.Equal(aideLigne, groupes["A5" + x + "c"].Aide);
            Assert.Equal("BOI-BIC-AMT-20-40-10-20-20170301 § 70 ; D43", groupes["A5" + x + "c"].Source);
        }
    }

    [Fact]
    public void Chaque_question_avec_aide_porte_sa_source_et_les_sources_de_l_erratum_sont_reprises()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        foreach (var q in p.Questions.Where(q => q.Aide.Length > 0 && q.Id is not ("B1" or "P0")))
        {
            Assert.False(string.IsNullOrWhiteSpace(q.Source), q.Id);
        }

        Assert.Contains("CGI art. 1400, I (version en vigueur depuis le 2017-03-02) et art. 1415 (version en vigueur depuis le 2025-02-16)", p["C2"].Source, StringComparison.Ordinal);
        Assert.Contains("lectures V123 et V127", p["P1"].Source, StringComparison.Ordinal);
        Assert.Contains("BOI-BIC-AMT-10-40-20170104 § 1", p["I6"].Source, StringComparison.Ordinal);
        Assert.Contains("V151", p["C2"].Source, StringComparison.Ordinal);
        Assert.Equal("D46 ; BOI-BIC-AMT-20-10-20120912 § 210 et 220", p["I22"].Source);
    }

    [Fact]
    public void J34_l_aide_de_C2_dit_que_le_montant_total_de_l_avis_est_saisi_et_sa_source_cite_le_cgi_la_doctrine_et_la_brochure()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        var aide = Annees(p["C2"].Aide);
        Assert.Contains("montant total de votre avis de taxe foncière de l'année 2025", aide, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("frais et taxe d'ordures ménagères compris", aide, StringComparison.Ordinal);
        Assert.Contains("n'est pas reprise pour la location meublée", aide, StringComparison.Ordinal);
        Assert.Contains("CGI art. 39, 1, 4°", p["C2"].Source, StringComparison.Ordinal);
        Assert.Contains("BOI-BIC-CHG-40-30-20181003 § 1, 30 et 40", p["C2"].Source, StringComparison.Ordinal);
        Assert.Contains("BOI-ANNX-000121-20210526", p["C2"].Source, StringComparison.Ordinal);
        Assert.Contains("p. 350", p["C2"].Source, StringComparison.Ordinal);
        Assert.Contains("BOI-RFPI-BASE-20-50-20200506 § 100", p["C2"].Source, StringComparison.Ordinal);
        Assert.Contains("V151 (tranchée le 2026-12-03)", p["C2"].Source, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_aides_reprises_de_I6_et_de_I5_sont_celles_du_rapport_apres_erratum()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        Assert.Equal(p["I6"].Aide, p["I8"].Aide);
        Assert.Equal(p["I6"].Aide, p["I11"].Aide);
        Assert.Equal(p["I6"].Aide, p["I13b"].Aide);
        Assert.Equal(p["I5"].Aide, p["I7"].Aide);
        Assert.StartsWith("C'est en principe la durée réelle d'utilisation de cet élément ; au plan fiscal, l'amortissement déduit est limité à celui qu'admettent les usages.", p["I6"].Aide, StringComparison.Ordinal);
        Assert.StartsWith("ImpotSource calcule l'amortissement de l'année jusqu'à la date de la vente", p["P1"].Aide, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_questions_des_groupes_ont_leur_aide_et_leur_source()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        OutilsParcoursLmnp.Logement(p, "Studio");
        p["A1N"].Reponse = "reel";
        p.AutresCharges.Ajouter();
        p.Differes.Ajouter();
        foreach (var x in new[] { "N", "O", "P" })
        {
            p.FraisActivite(x).Ajouter();
        }

        var c = p.AutresCharges.Lignes[0].Questions;
        Assert.Equal(GroupesAide["C6a"], c[0].Aide);
        Assert.Equal(Annees(Questions["C6"].Aide.Length > 0 ? p["C6"].Aide : string.Empty), p["C6"].Aide);
        Assert.Equal(GroupesAide["C6c"], c[2].Aide);
        var d = p.Differes.Lignes[0].Questions;
        Assert.Equal(Annees(GroupesAide["P2a"]), d[0].Aide);
        Assert.Equal(Annees(GroupesAide["P2b"]), d[1].Aide);
        foreach (var x in new[] { "N", "O", "P" })
        {
            var f = p.FraisActivite(x).Lignes[0].Questions;
            Assert.Equal(GroupesAide["A5b"], f[0].Aide);
            Assert.Equal(GroupesAide["A5d"], f[2].Aide);
            Assert.All(f, q => Assert.False(q.Aide.Length == 0 && q.Id.EndsWith('c')));
        }

        Assert.All(c.Concat(d), q => Assert.False(string.IsNullOrWhiteSpace(q.Source), q.Id));
    }

    [Fact]
    public void Les_parties_par_colonne_ont_leur_titre_leurs_questions_et_le_nom_accessible_avec_le_titre()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau(couple: true);
        var titres = new[] { Divers["partie.N"], Divers["partie.O"], Divers["partie.P"] };
        foreach (var (section, nombre) in new[] { (IdSectionLmnp.Regimes, 4), (IdSectionLmnp.Micro, 6), (IdSectionLmnp.ReelCalcule, 4), (IdSectionLmnp.Frais, 2) })
        {
            var parties = p.Parties(section);
            Assert.Equal(titres, parties.Select(x => x.Titre).ToArray());
            Assert.All(parties, x => Assert.Equal(nombre, x.Questions.Count));
            Assert.Equal(p.Sections.Single(s => s.Id == section.ToString()).Questions.Select(q => q.Id), parties.SelectMany(x => x.Questions).Select(q => q.Id));
        }

        var micro = p.Parties(IdSectionLmnp.Micro);
        Assert.False(micro[0].Visible);
        p["A1N"].Reponse = "micro";
        Assert.True(micro[0].Visible);
        Assert.False(micro[1].Visible);
        Assert.Equal(Divers["partie.O"] + " — " + Annees(Questions["M1O"].Texte), p["M1O"].NomAccessible);
        Assert.Equal(Divers["partie.P"] + " — " + Annees(Questions["R2P"].Texte), p["R2P"].NomAccessible);
        Assert.Equal("Aide : " + p["M1O"].NomAccessible, p["M1O"].NomAccessibleAide);
        Assert.Equal(Annees(Questions["B2"].Texte), p["B2"].NomAccessible);
    }

    [Fact]
    public void La_zone_du_selecteur_a_son_titre()
    {
        var (_, _, p) = OutilsParcoursLmnp.Nouveau();
        Assert.Equal(Divers["selecteur.titre"], p.TitreSelecteur);
    }
}
