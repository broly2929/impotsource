using System.Text.Json;
using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>
/// Millésime des revenus 2024 (imposition 2025), jalon J52 passe 2a : valeurs, millésime, références et dates des paramètres, règles propres à l'année portées par
/// le millésime (CDHR sans objet, location meublée à deux groupes, case 7UQ inexistante). Valeurs de la fiche de vérification du 2026-12-09.
/// </summary>
public class Millesime2024ParametresTests
{
    private const string Mill = "revenus 2024 / imposition 2025";
    private const string Date = "2026-12-09";
    private static readonly Regex FormatDate = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant);

    private static void Source(string nom, SourceFiscale s, params string[] fragments)
    {
        Assert.Equal(Mill, s.Millesime);
        Assert.False(string.IsNullOrWhiteSpace(s.Reference), nom);
        Assert.Matches(FormatDate, s.DateVerification);
        Assert.Equal(Date, s.DateVerification);
        foreach (var f in fragments)
        {
            Assert.Contains(f, s.Reference, StringComparison.Ordinal);
        }
    }

    private static void Param(string nom, ParametreFiscal p, decimal valeur, params string[] fragments)
    {
        Assert.Equal(valeur, p.Valeur);
        Source(nom, p.Source, fragments);
    }

    // ---- Ressources : tout fichier 2024 porte le millésime et la date, sauf périmètre exclu.

    [Fact]
    public void Tous_les_fichiers_2024_portent_le_millesime_et_la_date_de_verification()
    {
        var noms = typeof(FabriqueParametres).Assembly.GetManifestResourceNames().Where(n => n.StartsWith("ImpotSource.Regles.Millesimes.2024.", StringComparison.Ordinal)).ToArray();
        Assert.Equal(17, noms.Length); // 16 fichiers de la passe 2a + recouvrement.json (J52, passe 2b)
        Assert.DoesNotContain(noms, n => n.Contains("taxe-fonciere", StringComparison.Ordinal));
        foreach (var nom in noms)
        {
            using var flux = typeof(FabriqueParametres).Assembly.GetManifestResourceStream(nom)!;
            using var doc = JsonDocument.Parse(new StreamReader(flux).ReadToEnd());
            var n = 0;
            foreach (var objet in Sources(doc.RootElement))
            {
                n++;
                Assert.Equal(Mill, objet.GetProperty("millesime").GetString());
                Assert.Equal(Date, objet.GetProperty("dateVerification").GetString());
                Assert.False(string.IsNullOrWhiteSpace(objet.GetProperty("reference").GetString()), nom);
            }

            Assert.True(n > 0, nom);
        }
    }

    private static IEnumerable<JsonElement> Sources(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.Object)
        {
            if (e.TryGetProperty("millesime", out _))
            {
                yield return e;
            }
            else
            {
                foreach (var p in e.EnumerateObject())
                {
                    foreach (var s in Sources(p.Value))
                    {
                        yield return s;
                    }
                }
            }
        }
        else if (e.ValueKind == JsonValueKind.Array)
        {
            foreach (var x in e.EnumerateArray())
            {
                foreach (var s in Sources(x))
                {
                    yield return s;
                }
            }
        }
    }

    [Fact]
    public void Les_parametres_de_taxe_fonciere_sont_hors_perimetre_du_millesime_2024()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.TaxeFonciere(2024));
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.DispositifsTaxeFonciere(2024));
    }

    [Fact]
    public void Le_foyer_2024_se_charge_en_entier()
    {
        var p = FabriqueParametres.Foyer(2024);
        Assert.NotNull(p.Pas);
        Assert.NotNull(p.Rattachement);
        Assert.NotNull(p.Categories.Lmnp);
    }

    // ---- Barème, quotient familial, décote.

    [Fact]
    public void Bareme_2024()
    {
        var b = FabriqueParametres.Bareme(2024);
        Assert.Equal(new[] { 0m, 11_497m, 29_315m, 83_823m, 180_294m }, b.Tranches.Select(t => t.SeuilBas).ToArray());
        Assert.Equal(new[] { 0m, 0.11m, 0.30m, 0.41m, 0.45m }, b.Tranches.Select(t => t.Taux).ToArray());
        foreach (var t in b.Tranches)
        {
            Source("tranche", t.Source, "CGI art. 197 I-1", "LEGIARTI000051212954", "loi n° 2025-127", "art. 2 I B");
        }
    }

    [Fact]
    public void Quotient_familial_et_decote_2024()
    {
        var q = FabriqueParametres.QuotientFamilial(2024);
        Param("plafondDemiPart", q.PlafondDemiPart, 1_791m, "CGI art. 197 I-2", "LEGIARTI000051212954", "loi n° 2025-127");
        Param("plafondParentIsole", q.PlafondParentIsolePremierePart, 4_224m, "CGI art. 197 I-2");
        Param("plafondCaseL", q.PlafondCaseL, 1_069m, "CGI art. 197 I-2");
        Param("reductionDemiPart", q.ReductionDemiPartInvaliditeAncienCombattant, 1_785m, "CGI art. 197 I-2");
        Param("reductionVeuf", q.ReductionVeufAvecEnfants, 1_993m, "CGI art. 197 I-2");
        Param("parts", q.PartsMarieOuPacse, 2m, "CGI art. 194");
        var d = FabriqueParametres.Decote(2024);
        Param("forfaitSeule", d.ForfaitPersonneSeule, 889m, "CGI art. 197 I-4 a", "LEGIARTI000051212954");
        Param("forfaitCommune", d.ForfaitImpositionCommune, 1_470m, "CGI art. 197 I-4 a");
        Param("coefficient", d.Coefficient, 0.4525m, "CGI art. 197 I-4 a");
    }

    // ---- Abattements, déductions, rattachement : valeurs actualisées par le décret n° 2025-547.

    [Fact]
    public void Abattements_et_deductions_2024()
    {
        var r = FabriqueParametres.RevenuImposable(2024);
        Param("minSalaires", r.MinimumDeductionSalaires, 504m, "CGI art. 83 3°", "LEGIARTI000051765287", "décret n° 2025-547");
        Param("plafondSalaires", r.PlafondDeductionSalaires, 14_426m, "CGI art. 83 3°", "décret n° 2025-547");
        Param("tauxSalaires", r.TauxDeductionSalaires, 0.10m, "CGI art. 83 3°");
        Param("minPensions", r.MinimumAbattementPensions, 450m, "CGI art. 158 5 a", "LEGIARTI000051765203", "décret n° 2025-547");
        Param("plafondPensions", r.PlafondAbattementPensions, 4_399m, "CGI art. 158 5 a");
        Param("m1", r.AbattementSpecialMontant1, 2_796m, "CGI art. 157 bis", "LEGIARTI000051765211", "décret n° 2025-547");
        Param("s1", r.AbattementSpecialSeuil1, 17_510m, "CGI art. 157 bis");
        Param("m2", r.AbattementSpecialMontant2, 1_398m, "CGI art. 157 bis");
        Param("s2", r.AbattementSpecialSeuil2, 28_170m, "CGI art. 157 bis");
        Param("pension", r.PlafondPensionEnfantMajeur, 6_794m, "CGI art. 156 II 2°", "LEGIARTI000051212977");
        Param("coefficient", r.CoefficientPlafondEnfantMarieOuChargeDeFamille, 2m, "CGI art. 156 II 2°");
    }

    [Fact]
    public void Rattachement_2024()
    {
        var r = FabriqueParametres.Rattachement(2024);
        Assert.Equal(2024, r.AnneeRevenus);
        Param("abattement", r.AbattementParPersonne, 6_794m, "CGI art. 196 B", "LEGIARTI000051212977", "loi n° 2025-127");
        Param("forfait", r.ForfaitHebergementEnfantMajeur, 4_039m, "CGI art. 156 II 2°");
        Param("age", r.AgeLimiteRattachement, 21m, "CGI art. 6-3");
        Param("etudes", r.AgeLimiteRattachementEtudes, 25m, "CGI art. 6-3");
        Param("majorite", r.AgeMajorite, 18m, "CGI art. 6-3");
    }

    // ---- Prélèvements sociaux : CSG du patrimoine à taux unique de 9,2 %.

    [Fact]
    public void Csg_du_patrimoine_a_taux_unique_en_2024()
    {
        var ps = FabriqueParametres.PrelevementsSociaux(2024);
        Param("csgPatrimoine", ps.TauxCsgPatrimoine, 0.092m, "CSS art. L136-8 I 2°", "LEGIARTI000051287395");
        Param("csgFonciers", ps.TauxCsgRevenusFonciers, 0.092m, "CSS art. L136-8");
        Assert.Equal(0.172m, ps.TauxCsgPatrimoine.Valeur + ps.TauxCrds.Valeur + ps.TauxSolidarite.Valeur);
        Param("csgDeductible", ps.TauxCsgDeductible, 0.068m, "CGI art. 154 quinquies II");
    }

    // ---- CDHR sans objet.

    [Fact]
    public void La_CDHR_est_declaree_sans_objet_en_2024_avec_sa_source()
    {
        var p = FabriqueParametres.Cdhr(2024);
        Assert.False(p.Applicable);
        Assert.NotNull(p.SourceSansObjet);
        Source("cdhr", p.SourceSansObjet!, "CGI art. 224", "loi n° 2025-127", "art. 10 IV A", "revenus de l'année 2025");
        Assert.Same(p.SourceSansObjet, p.SeuilPersonneSeule.Source);
        Assert.True(FabriqueParametres.Cdhr(2025).Applicable);
        Assert.Null(FabriqueParametres.Cdhr(2025).SourceSansObjet);
    }

    // ---- Location meublée : deux groupes en 2024.

    [Fact]
    public void Location_meublee_2024_deux_groupes()
    {
        var p = FabriqueParametres.Lmnp(2024);
        Assert.Equal(2024, p.AnneeRevenus);
        Param("seuilGeneral", p.SeuilMicroRecettes, 77_700m, "CGI art. 50-0", "LEGIARTI000047622490", "loi n° 2024-1039", "art. 7 III");
        Assert.NotNull(p.SeuilMicroTourismeClasse);
        Param("seuilClasse", p.SeuilMicroTourismeClasse!, 188_700m, "CGI art. 50-0", "LEGIARTI000047622490", "loi n° 2024-1039");
        Param("tauxClasse", p.TauxTourismeClasse, 0.71m, "CGI art. 50-0", "LEGIARTI000047622490", "loi n° 2024-1039");
        Param("tauxGeneral", p.TauxAutres, 0.50m, "CGI art. 50-0", "LEGIARTI000047622490");
        Param("tauxNonClasse", p.TauxTourismeNonClasse, 0.50m, "CGI art. 50-0");
        Assert.False(p.SeuilTourismeNonClasseApplicable);
        Param("minimum", p.MinimumAbattement, 305m, "CGI art. 50-0");
        Param("lmp", p.SeuilLmp, 23_000m, "CGI art. 155 IV 2");
        Param("report", p.DureeReportAnnees, 10m, "CGI art. 156 I 1° ter");
        Param("cotisations", p.SeuilCotisationsSociales, 23_000m, "CSS art. L. 611-1, 6°");
    }

    [Fact]
    public void Location_meublee_2025_garde_ses_trois_groupes()
    {
        var p = FabriqueParametres.Lmnp(2025);
        Assert.Null(p.SeuilMicroTourismeClasse);
        Assert.True(p.SeuilTourismeNonClasseApplicable);
        Assert.Equal(0.50m, p.TauxTourismeClasse.Valeur);
        Assert.Equal(0.30m, p.TauxTourismeNonClasse.Valeur);
        Assert.Equal(0.50m, p.TauxAutres.Valeur);
    }

    // ---- Réductions et crédits : 7UQ n'existe pas en 2024.

    [Fact]
    public void La_case_7UQ_n_existe_pas_en_2024_et_7UD_est_plafonnee_seule()
    {
        var p = FabriqueParametres.ReductionsCredits(2024);
        Assert.False(p.Case7UqExiste);
        Param("7UD", p.DonsPlafond7Ud, 1_000m, "CGI art. 200", "loi n° 2025-127", "art. 6");
        Assert.Equal(p.DonsPlafond7Ud.Valeur, p.DonsPlafond7Uq.Valeur);
        Assert.True(FabriqueParametres.ReductionsCredits(2025).Case7UqExiste);
    }

    [Fact]
    public void Reductions_et_credits_2024_valeurs_identiques_a_2025_avec_millesime_2024()
    {
        var p = FabriqueParametres.ReductionsCredits(2024);
        Param("taux66", p.DonsTauxDroitCommun, 0.66m);
        Param("taux75", p.DonsTauxAidePersonnes, 0.75m);
        Param("report", p.DonsDureeReport, 5m);
        Param("domicile", p.SalarieDomicileTaux, 0.5m, "CGI art. 199 sexdecies");
        Param("plafondBase", p.SalarieDomicilePlafondBase, 12_000m);
        Param("age", p.SalarieDomicileAgeMajoration, 65m);
        Param("garde", p.GardePlafondEnfant, 3_500m, "CGI art. 200 quater B");
        Param("global", p.PlafondAvantagesFiscaux, 10_000m, "CGI art. 200-0 A", "LEGIARTI000051213369");
        Param("recouvrement", p.SeuilRecouvrement, 61m, "CGI art. 1657");
        Assert.Equal(2024, p.AnneeRevenus);
    }

    // ---- Prélèvement à la source.

    [Fact]
    public void Pas_2024_seuil_et_six_grilles()
    {
        var p = FabriqueParametres.Pas(2024);
        Param("seuilNul", p.SeuilTauxNulParPart, 28_792m, "CGI art. 204 H II", "LEGIARTI000051765116");
        Param("modulation", p.SeuilModulationBaisse, 0.05m, "CGI art. 204 J III-1");
        Param("seuil5", p.SeuilVersementAcompte, 5m, "CGI art. 1663 C");
        Assert.Equal(6, p.Grilles.Count);
        foreach (var zone in Enum.GetValues<ZoneGrille>())
        {
            var dates = p.Grilles.Where(g => g.Zone == zone).Select(g => g.ApplicableDepuis).OrderBy(d => d).ToArray();
            Assert.Equal(new[] { new DateOnly(2025, 1, 1), new DateOnly(2025, 5, 1) }, dates);
        }

        foreach (var g in p.Grilles)
        {
            Source("grille", g.Source, "CGI art. 204 H");
            Assert.Equal(20, g.Lignes.Count);
        }
    }

    [Fact]
    public void Pas_2024_grille_metropole_de_janvier_2025_et_de_mai_2025()
    {
        var p = FabriqueParametres.Pas(2024);
        var janvier = p.Grilles.Single(g => g.Zone == ZoneGrille.Metropole && g.ApplicableDepuis == new DateOnly(2025, 1, 1));
        var mai = p.Grilles.Single(g => g.Zone == ZoneGrille.Metropole && g.ApplicableDepuis == new DateOnly(2025, 5, 1));
        Assert.Equal(1_591m, janvier.Lignes[1].Borne);
        Assert.Equal(54_088m, janvier.Lignes[19].Borne);
        Assert.Equal(1_620m, mai.Lignes[1].Borne);
        Assert.Equal(55_062m, mai.Lignes[19].Borne);
        Assert.Contains("LF 2024", janvier.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("loi n° 2025-127", mai.Source.Reference, StringComparison.Ordinal);
    }
}
