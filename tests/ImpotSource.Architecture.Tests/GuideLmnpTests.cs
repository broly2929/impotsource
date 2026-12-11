using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Regles;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Montants du guide du module Location meublée (D44, J22) : chaque balise <c>&lt;!-- G1:cle --&gt;</c> de <c>docs/guide/guide-lmnp.md</c> est suivie du montant affiché par le ViewModel du module
/// pour l'exemple correspondant (G1 : partie A, année 1 ; G2 : partie A, année 2 ; G3 : partie B ; G4 : partie B, document sans durée, D46), construit champ par champ comme le guide l'indique. Contrôle dans les deux sens : toute balise a une clé
/// connue et toute clé du test figure dans le guide. Jeux de test « construits, guide » (foyers fictifs), sans lien avec les golden officiels.
/// </summary>
public class GuideLmnpTests
{
    private static readonly Regex Balise = new(@"<!--\s*(?<cle>G\d:[a-z0-9-]+)\s*-->", RegexOptions.CultureInvariant);

    private static string Normaliser(string s) => s.Replace(' ', ' ').Replace(' ', ' ').Replace('−', '-');

    private static string Guide() => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "docs", "guide", "guide-lmnp.md"));

    // Millésime 2026 de l'année 2 de la partie A : transposition de test (paramètres 2025 recopiés avec AnneeRevenus = 2026) ; l'application ne calcule que 2025 (D1).
    private static ParametresLmnp Parametres(int annee)
    {
        var p = FabriqueParametres.Lmnp(2025);
        return new ParametresLmnp(annee, p.SeuilMicroRecettes, p.SeuilMicroTourismeNonClasse, p.TauxAbattement50, p.TauxAbattement30, p.MinimumAbattement, p.SeuilLmp, p.DureeReportAnnees, p.SeuilCotisationsSociales);
    }

    private static void Immobilisation(BienSaisie bien, string libelle, NatureImmobilisation nature, string valeur, string? duree, string miseEnService)
    {
        var i = bien.AjouterImmobilisation();
        i.Libelle.Texte = libelle;
        i.Nature = nature;
        i.Valeur.Texte = valeur;
        if (duree is not null)
        {
            i.DureeAnnees.Texte = duree;
        }

        i.MiseEnService.Texte = miseEnService;
    }

    private static void Charge(BienSaisie bien, string libelle, NatureChargeLmnp nature, string montant)
    {
        var c = bien.AjouterCharge();
        c.Libelle.Texte = libelle;
        c.Nature = nature;
        c.Montant.Texte = montant;
    }

    private static void Comptabilite(ModuleLmnp module)
    {
        var c = module.Titulaires[0].AjouterCharge();
        c.Libelle.Texte = "Comptabilité";
        c.Nature = NatureChargeLmnp.AutresChargesExternes;
        c.Montant.Texte = "300";
    }

    private static void ImmobilisationsStudio(BienSaisie bien)
    {
        Immobilisation(bien, "Terrain", NatureImmobilisation.Terrain, "18 000", null, "01/03/2025");
        Immobilisation(bien, "Gros œuvre", NatureImmobilisation.Construction, "72 000", "50", "01/03/2025");
        Immobilisation(bien, "Agencements et équipements", NatureImmobilisation.AgencementsTravaux, "30 000", "20", "01/03/2025");
        Immobilisation(bien, "Mobilier", NatureImmobilisation.Mobilier, "4 000", "10", "01/03/2025");
    }

    private static ModuleLmnp ExempleG1()
    {
        var module = new ModuleLmnp(FabriqueParametres.Lmnp(2025)) { OptionFrais = OptionFraisAcquisition.Incorporation };
        var bien = module.AjouterBien();
        bien.Libelle.Texte = "Studio rue des Lilas";
        bien.Titulaire = TitulaireLmnp.Declarant1;
        bien.DateAcquisition.Texte = "03/02/2025";
        bien.FraisAcquisition.Texte = "9 000";
        bien.DebutLocation.Texte = "01/03/2025";
        bien.Loyers.Texte = "6 000";
        ImmobilisationsStudio(bien);
        Charge(bien, "Intérêts d'emprunt", NatureChargeLmnp.ChargesFinancieres, "1 100");
        Charge(bien, "Frais de dossier et de garantie du prêt", NatureChargeLmnp.ChargesFinancieres, "1 400");
        Charge(bien, "Assurance emprunteur", NatureChargeLmnp.AutresChargesExternes, "150");
        Charge(bien, "Charges de copropriété", NatureChargeLmnp.AutresChargesExternes, "800");
        Charge(bien, "Assurance propriétaire non occupant", NatureChargeLmnp.AutresChargesExternes, "120");
        Comptabilite(module);
        return module;
    }

    private static ModuleLmnp ExempleG2()
    {
        var module = new ModuleLmnp(Parametres(2026)) { OptionFrais = OptionFraisAcquisition.Incorporation };
        var bien = module.AjouterBien();
        bien.Libelle.Texte = "Studio rue des Lilas";
        bien.Titulaire = TitulaireLmnp.Declarant1;
        bien.DateAcquisition.Texte = "03/02/2025";
        bien.FraisAcquisition.Texte = "9 000";
        bien.Loyers.Texte = "7 200";
        ImmobilisationsStudio(bien);
        Charge(bien, "Intérêts d'emprunt", NatureChargeLmnp.ChargesFinancieres, "1 150");
        Charge(bien, "Assurance emprunteur", NatureChargeLmnp.AutresChargesExternes, "150");
        Charge(bien, "Taxe foncière", NatureChargeLmnp.ImpotsTaxes, "600");
        Charge(bien, "Charges de copropriété", NatureChargeLmnp.AutresChargesExternes, "800");
        Charge(bien, "Assurance propriétaire non occupant", NatureChargeLmnp.AutresChargesExternes, "120");
        var stock = bien.AjouterDiffere();
        stock.AnneeOrigine.Texte = "2025";
        stock.Montant.Texte = "490,83";
        Comptabilite(module);
        module.Deficits[9].Montant.Texte = "300";
        return module;
    }

    private static ModuleLmnp ExempleG3()
    {
        var module = new ModuleLmnp(FabriqueParametres.Lmnp(2025)) { OptionFrais = OptionFraisAcquisition.Charge };
        var bien = module.AjouterBien();
        bien.Libelle.Texte = "T2 avenue des Tilleuls";
        bien.Titulaire = TitulaireLmnp.Declarant1;
        bien.Loyers.Texte = "9 600";
        Immobilisation(bien, "Terrain", NatureImmobilisation.Terrain, "21 000", null, "01/07/2019");
        Immobilisation(bien, "Gros œuvre", NatureImmobilisation.Construction, "84 000", "50", "01/07/2019");
        Immobilisation(bien, "Agencements et équipements", NatureImmobilisation.AgencementsTravaux, "35 000", "15", "01/07/2019");
        Immobilisation(bien, "Mobilier", NatureImmobilisation.Mobilier, "5 000", "10", "01/07/2019");
        Charge(bien, "Intérêts d'emprunt", NatureChargeLmnp.ChargesFinancieres, "1 400");
        Charge(bien, "Taxe foncière", NatureChargeLmnp.ImpotsTaxes, "900");
        Charge(bien, "Charges de copropriété", NatureChargeLmnp.AutresChargesExternes, "1 100");
        Charge(bien, "Assurance propriétaire non occupant", NatureChargeLmnp.AutresChargesExternes, "150");
        Charge(bien, "Petit entretien", NatureChargeLmnp.AutresChargesExternes, "300");
        var d1 = bien.AjouterDiffere();
        d1.AnneeOrigine.Texte = "2019";
        d1.Montant.Texte = "1 200";
        var d2 = bien.AjouterDiffere();
        d2.AnneeOrigine.Texte = "2020";
        d2.Montant.Texte = "800";
        module.Deficits[4].Montant.Texte = "1 300";
        // J23b : cumul du comptable saisi à titre de contrôle (lecture « six mois de 30 jours », V105) ; sans effet sur les autres montants du guide.
        bien.CumulComptable.Texte = "24 823,33";
        return module;
    }

    private static ModuleLmnp ExempleG4()
    {
        var module = new ModuleLmnp(FabriqueParametres.Lmnp(2025)) { OptionFrais = OptionFraisAcquisition.Charge };
        var bien = module.AjouterBien();
        bien.Libelle.Texte = "Studio rue des Acacias";
        bien.Titulaire = TitulaireLmnp.Declarant1;
        bien.Loyers.Texte = "7 200";
        Immobilisation(bien, "Terrain", NatureImmobilisation.Terrain, "18 000", null, "01/04/2022");
        Immobilisation(bien, "Constructions", NatureImmobilisation.Construction, "72 000", null, "01/04/2022");
        // « Je n'ai pas la durée » (D46) : deux cumuls pratiqués d'années pleines successives (fin 2023, fin 2024), puis « Utiliser cette durée ».
        var duree = bien.Immobilisations[1].DeductionDuree;
        duree.CumulPremiereAnnee.Texte = "2 520";
        duree.CumulAnneeSuivante.Texte = "3 960";
        Assert.Equal(50, duree.DureeProposee);
        duree.Utiliser();
        Charge(bien, "Intérêts d'emprunt", NatureChargeLmnp.ChargesFinancieres, "900");
        Charge(bien, "Taxe foncière", NatureChargeLmnp.ImpotsTaxes, "700");
        Charge(bien, "Charges de copropriété", NatureChargeLmnp.AutresChargesExternes, "800");
        Charge(bien, "Assurance propriétaire non occupant", NatureChargeLmnp.AutresChargesExternes, "120");
        bien.CumulComptable.Texte = "3 960";
        return module;
    }

    private static Ligne2033CAffichee Ligne(ModuleLmnp m, string libelle) => m.Immobilisations2033C.Single(l => l.Libelle == libelle);

    private static string Trace(ModuleLmnp m, string finLibelle) => m.Trace.Single(t => t.Libelle.EndsWith(finLibelle, StringComparison.Ordinal)).Montant;

    private static string Origine(ListeAffichee<OrigineAffichee> origines, int annee) => origines.Single(o => o.Annee == annee).Montant;

    private static string Deficit(ModuleLmnp m, string code) => m.Reprise!.Deficits.Single(d => d.Code == code).Montant;

    /// <summary>Clé de balise du guide → texte affiché par le ViewModel (avant normalisation).</summary>
    internal static IReadOnlyDictionary<string, string> Attendus()
    {
        var attendus = new Dictionary<string, string>(StringComparer.Ordinal);
        void Renseigner(string exemple, ModuleLmnp m, IEnumerable<(string Cle, string Valeur)> valeurs)
        {
            Assert.Equal("Calcul à jour.", m.MessageEtat);
            foreach (var (cle, valeur) in valeurs)
            {
                attendus.Add(exemple + ":" + cle, valeur);
            }
        }

        var g1 = ExempleG1();
        var b1 = g1.ResultatsBiens.Single();
        var t1 = g1.ResultatsTitulaires.Single(t => t.Titulaire == TitulaireLmnp.Declarant1);
        Renseigner("G1", g1,
        [
            ("frais-terrain", Trace(g1, "Terrain — frais d'acquisition incorporés")),
            ("frais-construction", Trace(g1, "Gros œuvre — frais d'acquisition incorporés")),
            ("brut-terrain", Ligne(g1, "Terrains").BrutFin),
            ("brut-construction", Ligne(g1, "Constructions").BrutFin),
            ("brut-agencements", Ligne(g1, "Agencements, installations, travaux").BrutFin),
            ("brut-mobilier", Ligne(g1, "Autres immobilisations corporelles").BrutFin),
            ("brut-total", Ligne(g1, "Total").BrutFin),
            ("differes-imputes", t1.DifferesImputes),
            ("reintegration", t1.Reintegration),
            ("deduction", t1.Deduction),
            ("jours-loues", b1.JoursLoues.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("dotation-construction", Ligne(g1, "Constructions").Dotations),
            ("dotation-agencements", Ligne(g1, "Agencements, installations, travaux").Dotations),
            ("dotation-mobilier", Ligne(g1, "Autres immobilisations corporelles").Dotations),
            ("dotation", Ligne(g1, "Total").Dotations),
            ("charges-bien", b1.Charges),
            ("limite", b1.Plafond),
            ("dotation-deduite", b1.DotationDeduite),
            ("differe", b1.DiffereExercice),
            ("charges-titulaire", t1.Charges),
            ("resultat-comptable", t1.ResultatComptable),
            ("resultat-fiscal", t1.ResultatFiscal),
            ("case", t1.CaseAffectation),
            ("montant-case", t1.MontantAffecte),
            ("cumul-pratique", g1.CumulPratiqueTotal),
            ("cumul-admis", g1.CumulAdmisTotal),
            ("stock-reprise", Origine(g1.Reprise!.Stocks.Single().Origines, 2025)),
            ("deficit-reprise", Deficit(g1, "5GJ")),
        ]);

        var g2 = ExempleG2();
        var b2 = g2.ResultatsBiens.Single();
        var t2 = g2.ResultatsTitulaires.Single(t => t.Titulaire == TitulaireLmnp.Declarant1);
        Renseigner("G2", g2,
        [
            ("stock-debut", b2.Suivi.StockDebut),
            ("dotation", b2.Dotation),
            ("dotation-construction", Ligne(g2, "Constructions").Dotations),
            ("dotation-agencements", Ligne(g2, "Agencements, installations, travaux").Dotations),
            ("dotation-mobilier", Ligne(g2, "Autres immobilisations corporelles").Dotations),
            ("charges-bien", b2.Charges),
            ("limite", b2.Plafond),
            ("dotation-deduite", b2.DotationDeduite),
            ("differes-imputes", b2.TotalDifferesImputes),
            ("stock-fin", b2.Suivi.StockFin),
            ("resultat-fiscal", t2.ResultatFiscal),
            ("case", t2.CaseAffectation),
            ("montant-case", t2.MontantAffecte),
            ("amort-debut", Ligne(g2, "Total").AmortDebut),
            ("amort-fin", Ligne(g2, "Total").AmortFin),
            ("deficits-imputes", g2.Reprise!.DeficitsImputes),
            ("deficit-reprise", Deficit(g2, "5GI")),
        ]);

        var g3 = ExempleG3();
        var b3 = g3.ResultatsBiens.Single();
        var t3 = g3.ResultatsTitulaires.Single(t => t.Titulaire == TitulaireLmnp.Declarant1);
        Renseigner("G3", g3,
        [
            ("amort-debut", Ligne(g3, "Total").AmortDebut),
            ("amort-debut-construction", Ligne(g3, "Constructions").AmortDebut),
            ("amort-debut-agencements", Ligne(g3, "Agencements, installations, travaux").AmortDebut),
            ("amort-debut-mobilier", Ligne(g3, "Autres immobilisations corporelles").AmortDebut),
            ("ecart-cumul", g3.ControleCumulComptable.Single().Ecart),
            ("dotation", b3.Dotation),
            ("dotation-construction", Ligne(g3, "Constructions").Dotations),
            ("dotation-agencements", Ligne(g3, "Agencements, installations, travaux").Dotations),
            ("dotation-mobilier", Ligne(g3, "Autres immobilisations corporelles").Dotations),
            ("charges-bien", b3.Charges),
            ("limite", b3.Plafond),
            ("differes-imputes", b3.TotalDifferesImputes),
            ("stock-fin", b3.Suivi.StockFin),
            ("resultat-fiscal", t3.ResultatFiscal),
            ("impute-2019", Origine(b3.Suivi.OriginesImputees, 2019)),
            ("impute-2020", Origine(b3.Suivi.OriginesImputees, 2020)),
            ("stock-fin-2020", Origine(b3.Suivi.OriginesFin, 2020)),
            ("deficit-reprise", Deficit(g3, "5GD")),
            ("cumul-pratique", g3.CumulPratiqueTotal),
            ("cumul-admis", g3.CumulAdmisTotal),
        ]);
        var g4 = ExempleG4();
        var b4 = g4.ResultatsBiens.Single();
        var t4 = g4.ResultatsTitulaires.Single(t => t.Titulaire == TitulaireLmnp.Declarant1);
        Renseigner("G4", g4,
        [
            ("duree-par-cumuls", CalculDureeDeduite.Nombre(CalculDureeDeduite.Proposer(72_000m, null, 2_520m, 3_960m).DureeExacte!.Value)),
            ("duree-cumul-seul", CalculDureeDeduite.Nombre(CalculDureeDeduite.Proposer(72_000m, 1_080m, null, null).DureeExacte!.Value)),
            ("amort-debut", Ligne(g4, "Total").AmortDebut),
            ("ecart-cumul", g4.ControleCumulComptable.Single().Ecart),
            ("dotation", b4.Dotation),
            ("limite", b4.Plafond),
            ("resultat-fiscal", t4.ResultatFiscal),
            ("case", t4.CaseAffectation),
            ("montant-case", t4.MontantAffecte),
            ("cumul-pratique", g4.CumulPratiqueTotal),
            ("cumul-admis", g4.CumulAdmisTotal),
        ]);
        return attendus;
    }

    /// <summary>Écarts entre le guide et les valeurs attendues : balise inconnue, clé absente du guide, ou texte qui ne commence pas par la valeur (ou suivi d'un chiffre ou de décimales).</summary>
    internal static IReadOnlyList<string> Ecarts(string guide, IReadOnlyDictionary<string, string> attendus)
    {
        var texte = Normaliser(guide);
        var ecarts = new List<string>();
        var vues = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match m in Balise.Matches(texte))
        {
            var cle = m.Groups["cle"].Value;
            vues.Add(cle);
            if (!attendus.TryGetValue(cle, out var brut))
            {
                ecarts.Add($"{cle} : balise du guide sans clé connue du test");
                continue;
            }

            var attendu = Normaliser(brut);
            var suite = texte.Substring(m.Index + m.Length).TrimStart(' ');
            var suivant = suite.Length > attendu.Length ? suite[attendu.Length] : ' ';
            var apres = suite.Length > attendu.Length + 1 ? suite[attendu.Length + 1] : ' ';

            // Le nombre doit être complet : ni chiffre ni décimales à la suite (« 2 430 » ne valide pas « 2 430,5 »). Une virgule de ponctuation (« 2 920,83 €, ceux ») est admise.
            if (!suite.StartsWith(attendu, StringComparison.Ordinal) || char.IsDigit(suivant) || (suivant == ',' && char.IsDigit(apres)))
            {
                var trouve = suite.Length > 30 ? suite.Substring(0, 30) : suite;
                ecarts.Add($"{cle} : attendu « {attendu} », trouvé « {trouve.Replace('\n', ' ')} »");
            }
        }

        ecarts.AddRange(attendus.Keys.Where(k => !vues.Contains(k)).Select(k => $"{k} : clé du test absente du guide"));
        return ecarts;
    }

    [Fact]
    public void Chaque_montant_balise_du_guide_est_celui_que_le_module_affiche()
    {
        var attendus = Attendus();
        Assert.True(attendus.Count >= 66, "Trop peu de clés : le contrôle ne prouve rien.");
        var ecarts = Ecarts(Guide(), attendus);
        Assert.True(ecarts.Count == 0, "Montants du guide différents du module : " + string.Join(" ; ", ecarts));
    }

    [Fact]
    public void Le_controle_detecte_un_montant_faux_une_balise_inconnue_une_cle_absente_et_un_chiffre_en_trop()
    {
        var attendus = new Dictionary<string, string> { ["G1:a"] = "2 430 €", ["G1:b"] = "−300 €", ["G1:c"] = "5NY" };
        Assert.Empty(Ecarts("<!-- G1:a -->2 430 € ; <!-- G1:b -->−300 € <!-- G1:c --> 5NY", attendus));
        Assert.Single(Ecarts("<!-- G1:a -->2 431 € <!-- G1:b -->-300 € <!-- G1:c -->5NY", attendus));
        Assert.Single(Ecarts("<!-- G1:a -->2 430 € <!-- G1:b -->-300 € <!-- G1:c -->5NY <!-- G1:z -->1 €", attendus));
        Assert.Single(Ecarts("<!-- G1:a -->2 430 € <!-- G1:b -->-300 €", attendus));
        Assert.Single(Ecarts("<!-- G1:a -->2 430,5 € <!-- G1:b -->-300 € <!-- G1:c -->5NY", new Dictionary<string, string> { ["G1:a"] = "2 430", ["G1:b"] = "−300 €", ["G1:c"] = "5NY" }));
    }

    private static readonly Regex CelluleTableau = new(@"^\|\s*(?<premiere>[^|]*?)\s*\|", RegexOptions.CultureInvariant);

    /// <summary>
    /// Libellés de la première colonne des tableaux du guide dont l'en-tête est « Ligne » (tableaux des lignes de la 2033-C : brut, dotations, amortissements de début) qui ne sont pas un libellé
    /// de ligne du module (J23b, remarque e du reviewer J22).
    /// </summary>
    internal static IReadOnlyList<string> LibellesInconnus2033C(string guide, IReadOnlySet<string> libellesDuModule)
    {
        var inconnus = new List<string>();
        var dansTableau = false;
        var lignes = Normaliser(guide).Split('\n');
        for (var i = 0; i < lignes.Length; i++)
        {
            var ligne = lignes[i].TrimEnd('\r');
            var cellule = CelluleTableau.Match(ligne);
            if (!cellule.Success)
            {
                dansTableau = false;
                continue;
            }

            var premiere = cellule.Groups["premiere"].Value;
            if (!dansTableau)
            {
                dansTableau = premiere == "Ligne";
                continue;
            }

            if (premiere.StartsWith("---", StringComparison.Ordinal))
            {
                continue;
            }

            if (!libellesDuModule.Contains(premiere))
            {
                inconnus.Add(premiere);
            }
        }

        return inconnus;
    }

    [Fact]
    public void Les_libelles_des_lignes_de_la_2033_C_du_guide_sont_ceux_du_module()
    {
        var libelles = ExempleG1().Immobilisations2033C.Select(l => l.Libelle).ToHashSet(StringComparer.Ordinal);
        Assert.Equal(5, libelles.Count);
        Assert.Empty(LibellesInconnus2033C(Guide(), libelles));
        // Contrôle de contrôle : le contrôle lit bien des lignes, et détecte un libellé inventé.
        const string tableau = "| Ligne | Valeur brute |\n|---|---|\n| Terrains | 1 |\n| Constructions | 2 |\n\n| Autre | x |\n|---|---|\n| Inconnu | 3 |\n";
        Assert.Empty(LibellesInconnus2033C(tableau, libelles));
        Assert.Equal(["Murs"], LibellesInconnus2033C(tableau.Replace("Constructions", "Murs", StringComparison.Ordinal), libelles));
        Assert.Equal(["Terrain"], LibellesInconnus2033C(tableau.Replace("Terrains", "Terrain", StringComparison.Ordinal), libelles));
    }

    [Fact]
    public void Le_guide_cite_au_moins_deux_tableaux_de_lignes_de_la_2033_C()
    {
        var guide = Normaliser(Guide());
        Assert.True(Regex.Matches(guide, @"^\| Ligne \|", RegexOptions.Multiline | RegexOptions.CultureInvariant).Count >= 2);
    }
}
