using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Golden « PDF → valeurs → résultat LMNP » (J37, étape 2b) : foyer fictif Sacha du guide G4. La liasse fictive est importée (logement choisi et confirmé, lignes retenues), puis « Utiliser cette durée » (50 ans) ;
/// le résultat est celui du même foyer saisi à la main (balises G4 du guide : dotation 1 440, limite 4 680, résultat 3 240 en 5NA, écart du cumul 4,93 €). Valeurs attendues dans <c>golden-import-liasse-g4.json</c>
/// (<c>"FoyerFictif": true</c>, écrites à la main à partir du guide ; figé : on ne le modifie pas pour faire passer un test).
/// </summary>
public class GoldenImportLiasseG4Tests
{
    private static JsonDocument Golden() => JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Import", "Relecture", "golden-import-liasse-g4.json")));

    private static void Saisir(ModuleLmnp m, JsonElement logement)
    {
        using (m.GrouperModifications())
        {
            m.OptionFrais = Enum.Parse<OptionFraisAcquisition>(logement.GetProperty("OptionFrais").GetString()!);
            var b = m.AjouterBien();
            b.Libelle.Texte = logement.GetProperty("Libelle").GetString()!;
            b.Loyers.Texte = logement.GetProperty("Loyers").GetString()!;
            var t = b.AjouterImmobilisation();
            t.Libelle.Texte = "Terrain";
            t.Nature = NatureImmobilisation.Terrain;
            t.MiseEnService.Texte = logement.GetProperty("MiseEnService").GetString()!;
            var c = b.AjouterImmobilisation();
            c.Libelle.Texte = "Constructions";
            c.Nature = NatureImmobilisation.Construction;
            c.MiseEnService.Texte = logement.GetProperty("MiseEnService").GetString()!;
            foreach (var (libelle, nature, cle) in new[]
            {
                ("Intérêts d'emprunt", NatureChargeLmnp.ChargesFinancieres, "Interets"), ("Taxe foncière", NatureChargeLmnp.ImpotsTaxes, "TaxeFonciere"),
                ("Charges de copropriété", NatureChargeLmnp.AutresChargesExternes, "Copropriete"), ("Assurance propriétaire non occupant", NatureChargeLmnp.AutresChargesExternes, "Assurance"),
            })
            {
                var ch = b.AjouterCharge();
                ch.Libelle.Texte = libelle;
                ch.Nature = nature;
                ch.Montant.Texte = logement.GetProperty(cle).GetString()!;
            }
        }
    }

    [Fact]
    public void Le_golden_est_marque_foyer_fictif()
    {
        using var golden = Golden();

        Assert.True(golden.RootElement.GetProperty("FoyerFictif").GetBoolean());
    }

    [Fact]
    public async Task Le_pdf_importe_puis_utiliser_cette_duree_donne_le_resultat_du_foyer_saisi_a_la_main()
    {
        using var golden = Golden();
        var racine = golden.RootElement;
        var import = racine.GetProperty("Import");
        var attendu = racine.GetProperty("Attendu");

        // Saisie à la main : mêmes valeurs, durée par « Utiliser cette durée » depuis la dotation.
        var manuel = new Coquille(new MainViewModel(Outils.Parametres)).Modules.OfType<ModuleLmnp>().Single();
        Saisir(manuel, racine.GetProperty("Logement"));
        var bienManuel = manuel.Biens.Single();
        bienManuel.Immobilisations[0].Valeur.Texte = import.GetProperty("TerrainValeurOrigine").GetString()!;
        bienManuel.Immobilisations[1].Valeur.Texte = import.GetProperty("ConstructionValeurOrigine").GetString()!;
        bienManuel.CumulComptable.Texte = import.GetProperty("CumulComptable").GetString()!;
        bienManuel.Immobilisations[1].DeductionDuree.Dotation.Texte = import.GetProperty("DotationAnneePleine").GetString()!;
        bienManuel.Immobilisations[1].DeductionDuree.Utiliser();

        // Import du PDF fictif.
        var vm = new MainViewModel(Outils.Parametres);
        var coquille = new Coquille(vm);
        var lmnp = coquille.Modules.OfType<ModuleLmnp>().Single();
        var dialogues = new DialoguesScriptes();
        var stockage = new StockageMemoire();
        var document = coquille.AttacherDocument(stockage, new CompteSimule("alice"), dialogues);
        Saisir(lmnp, racine.GetProperty("Logement"));
        stockage.Fichiers["/memoire/liasse.pdf"] = new LiasseFictive().Pdf();
        dialogues.FichiersPdf.Enqueue("/memoire/liasse.pdf");
        dialogues.Relectures.Enqueue(true);
        dialogues.ActionRelecture = r =>
        {
            r.Choix!.Selection = r.Choix.Options.Single();
            r.Choix.Confirme = true;
        };
        Assert.True(await document.ImporterDocumentAsync([.. RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.LocationMeublee)]));
        var bien = lmnp.Biens.Single();
        var construction = bien.Immobilisations[1];
        Assert.Equal(import.GetProperty("DureeProposee").GetInt32(), construction.DeductionDuree.DureeProposee);
        construction.DeductionDuree.Utiliser();

        // Valeurs écrites par l'import, durée comprise.
        Assert.Equal(import.GetProperty("TerrainValeurOrigine").GetString(), bien.Immobilisations[0].Valeur.Texte);
        Assert.Equal(import.GetProperty("ConstructionValeurOrigine").GetString(), construction.Valeur.Texte);
        Assert.Equal(import.GetProperty("CumulComptable").GetString(), bien.CumulComptable.Texte);
        Assert.Equal("50", construction.DureeAnnees.Texte);

        // Résultat : celui du golden et celui de la saisie à la main.
        Assert.True(lmnp.EstCalcule, lmnp.MessageEtat);
        var b = lmnp.ResultatsBiens.Single();
        var t = lmnp.ResultatsTitulaires.Single(x => x.Titulaire == TitulaireLmnp.Declarant1);
        Assert.Equal(Formats.Euros(attendu.GetProperty("Dotation").GetDecimal()), b.Dotation);
        Assert.Equal(Formats.Euros(attendu.GetProperty("Limite").GetDecimal()), b.Plafond);
        Assert.Equal(Formats.Euros(attendu.GetProperty("ResultatFiscal").GetDecimal()), t.ResultatFiscal);
        Assert.Equal(attendu.GetProperty("CaseAffectation").GetString(), t.CaseAffectation);
        Assert.Equal(Formats.Euros(attendu.GetProperty("MontantAffecte").GetDecimal()), t.MontantAffecte);
        var controle = lmnp.ControleCumulComptable.Single();
        Assert.Equal(Formats.Euros(attendu.GetProperty("AmortDebutCalcule").GetDecimal()), controle.AmortDebutCalcule);
        Assert.Equal(Formats.Euros(attendu.GetProperty("EcartCumul").GetDecimal()), controle.Ecart);

        Assert.True(manuel.EstCalcule, manuel.MessageEtat);
        Assert.Equal(manuel.ResultatsBiens.Single().Dotation, b.Dotation);
        Assert.Equal(manuel.ResultatsTitulaires.Single(x => x.Titulaire == TitulaireLmnp.Declarant1).ResultatFiscal, t.ResultatFiscal);
        Assert.Equal(manuel.ControleCumulComptable.Single().Ecart, controle.Ecart);
        Assert.Equal(manuel.Trace, lmnp.Trace);
    }
}
