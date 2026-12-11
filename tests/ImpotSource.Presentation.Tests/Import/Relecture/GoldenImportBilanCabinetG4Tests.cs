using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Import.Lecture;
using static ImpotSource.Presentation.Tests.Import.Relecture.BancImportBilanLmnp;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Golden « PDF de cabinet → valeurs → résultat LMNP » (J40, étape 2) : foyer fictif Sacha du guide G4, pages de bilan d'un cabinet fictif sans liasse (Terrains 18 000, Constructions 72 000, dotation 2025 de 1 440, exercice
/// civil 2025, aucun agencement), cumul 3 960 saisi à la main (jamais tiré du bilan), puis « Utiliser cette durée » (50 ans) : résultat 3 240 en 5NA, trace et fichier du foyer identiques à la saisie à la main. Second cas :
/// foyer sans logement, liasse fictive, « Nouveau logement » nommé : seul le cumul est repris, aucune immobilisation n'est créée. Valeurs attendues dans <c>golden-import-bilan-cabinet-g4.json</c>
/// (<c>"FoyerFictif": true</c>, écrites à la main à partir du guide ; figé : on ne le modifie pas pour faire passer un test).
/// </summary>
public class GoldenImportBilanCabinetG4Tests
{
    private static JsonDocument Golden() => JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Import", "Relecture", "golden-import-bilan-cabinet-g4.json")));

    private static BienSaisie Saisir(ModuleLmnp m, JsonElement logement)
    {
        using (m.GrouperModifications())
        {
            m.OptionFrais = Enum.Parse<OptionFraisAcquisition>(logement.GetProperty("OptionFrais").GetString()!);
            var b = m.AjouterBien();
            b.Libelle.Texte = logement.GetProperty("Libelle").GetString()!;
            b.Loyers.Texte = logement.GetProperty("Loyers").GetString()!;
            b.CumulComptable.Texte = logement.GetProperty("CumulComptableSaisiAMain").GetString()!;
            foreach (var (libelle, nature) in new[] { ("Terrain", NatureImmobilisation.Terrain), ("Constructions", NatureImmobilisation.Construction) })
            {
                var i = b.AjouterImmobilisation();
                i.Libelle.Texte = libelle;
                i.Nature = nature;
                i.MiseEnService.Texte = logement.GetProperty("MiseEnService").GetString()!;
            }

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

            return b;
        }
    }

    [Fact]
    public void Le_golden_est_marque_foyer_fictif()
    {
        using var golden = Golden();

        Assert.True(golden.RootElement.GetProperty("FoyerFictif").GetBoolean());
    }

    [Fact]
    public async Task Le_bilan_de_cabinet_importe_puis_utiliser_cette_duree_donne_le_resultat_du_foyer_saisi_a_la_main()
    {
        using var golden = Golden();
        var racine = golden.RootElement;
        var import = racine.GetProperty("Import");
        var cabinet = racine.GetProperty("Cabinet");
        var attendu = racine.GetProperty("Attendu");

        // Saisie à la main : mêmes valeurs, durée par « Utiliser cette durée » depuis la dotation.
        var manuel = new BancImportBilanLmnp();
        var bienManuel = Saisir(manuel.Lmnp, racine.GetProperty("Logement"));
        bienManuel.Immobilisations[0].Valeur.Texte = import.GetProperty("TerrainValeurOrigine").GetString()!;
        bienManuel.Immobilisations[1].Valeur.Texte = import.GetProperty("ConstructionValeurOrigine").GetString()!;
        bienManuel.Immobilisations[1].DeductionDuree.Dotation.Texte = import.GetProperty("DotationAnneePleine").GetString()!;
        bienManuel.Immobilisations[1].DeductionDuree.Utiliser();

        // Import du PDF fictif du cabinet seul.
        var b = new BancImportBilanLmnp();
        var bien = Saisir(b.Lmnp, racine.GetProperty("Logement"));
        var pdf = new BilanCabinetFictif
        {
            TerrainsBrut = cabinet.GetProperty("TerrainsBrut").GetString()!,
            TerrainsNet = cabinet.GetProperty("TerrainsBrut").GetString()!,
            ConstructionsBrut = cabinet.GetProperty("ConstructionsBrut").GetString()!,
            Dotations = cabinet.GetProperty("Dotations").GetString()!,
            Garde = (cabinet.GetProperty("ExerciceDu").GetString()!, cabinet.GetProperty("ExerciceAu").GetString()!),
        }.Pdf();
        b.Preparer(pdf, Confirmer);
        Assert.True(await b.Importer());
        var construction = bien.Immobilisations[1];
        Assert.Equal(import.GetProperty("DureeProposee").GetInt32(), construction.DeductionDuree.DureeProposee);
        construction.DeductionDuree.Utiliser();

        // Valeurs écrites par l'import (durée par « Utiliser cette durée »), cumul resté celui de la saisie à la main.
        Assert.Equal(import.GetProperty("TerrainValeurOrigine").GetString(), bien.Immobilisations[0].Valeur.Texte);
        Assert.Equal(import.GetProperty("ConstructionValeurOrigine").GetString(), construction.Valeur.Texte);
        Assert.Equal(racine.GetProperty("Logement").GetProperty("CumulComptableSaisiAMain").GetString(), bien.CumulComptable.Texte);
        Assert.False(bien.CumulComptable.AVerifier);
        Assert.Equal("50", construction.DureeAnnees.Texte);

        // Résultat : celui du golden et celui de la saisie à la main.
        var lmnp = b.Lmnp;
        Assert.True(lmnp.EstCalcule, lmnp.MessageEtat);
        var resultatBien = lmnp.ResultatsBiens.Single();
        var t = lmnp.ResultatsTitulaires.Single(x => x.Titulaire == TitulaireLmnp.Declarant1);
        Assert.Equal(Formats.Euros(attendu.GetProperty("Dotation").GetDecimal()), resultatBien.Dotation);
        Assert.Equal(Formats.Euros(attendu.GetProperty("Limite").GetDecimal()), resultatBien.Plafond);
        Assert.Equal(Formats.Euros(attendu.GetProperty("ResultatFiscal").GetDecimal()), t.ResultatFiscal);
        Assert.Equal(attendu.GetProperty("CaseAffectation").GetString(), t.CaseAffectation);
        Assert.Equal(Formats.Euros(attendu.GetProperty("MontantAffecte").GetDecimal()), t.MontantAffecte);
        var controle = lmnp.ControleCumulComptable.Single();
        Assert.Equal(Formats.Euros(attendu.GetProperty("AmortDebutCalcule").GetDecimal()), controle.AmortDebutCalcule);
        Assert.Equal(Formats.Euros(attendu.GetProperty("EcartCumul").GetDecimal()), controle.Ecart);

        Assert.True(manuel.Lmnp.EstCalcule, manuel.Lmnp.MessageEtat);
        Assert.Equal(manuel.Lmnp.ResultatsBiens.Single().Dotation, resultatBien.Dotation);
        Assert.Equal(manuel.Lmnp.ResultatsTitulaires.Single(x => x.Titulaire == TitulaireLmnp.Declarant1).ResultatFiscal, t.ResultatFiscal);
        Assert.Equal(manuel.Lmnp.Trace, lmnp.Trace);
        Assert.Equal(manuel.Serialise(), b.Serialise());
    }

    [Fact]
    public async Task Une_liasse_fictive_dans_un_foyer_sans_logement_cree_le_logement_nomme_avec_le_seul_cumul_et_aucune_immobilisation()
    {
        using var golden = Golden();
        var nouveau = golden.RootElement.GetProperty("NouveauLogement");
        var nom = nouveau.GetProperty("Nom").GetString()!;
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            r.Choix!.Selection = r.Choix.Options.Single();
            r.Choix.NomNouveau = nom;
            r.Choix.Confirme = true;
            Assert.Equal(["c-570"], r.Lignes.Where(l => l.PeutRetenir).Select(l => l.PosteId).ToArray());
        });

        Assert.True(await b.Importer());

        var bien = Assert.Single(b.Lmnp.Biens);
        Assert.Equal(nom, bien.Libelle.Texte);
        Assert.Equal(nouveau.GetProperty("CumulComptable").GetString(), bien.CumulComptable.Texte);
        Assert.Equal(nouveau.GetProperty("NombreImmobilisations").GetInt32(), bien.Immobilisations.Count);

        // Même fichier que le logement créé à la main.
        var main = new BancImportBilanLmnp();
        var bienMain = main.Lmnp.AjouterBien();
        bienMain.Libelle.Texte = nom;
        bienMain.CumulComptable.Texte = nouveau.GetProperty("CumulComptable").GetString()!;
        Assert.Equal(main.Serialise(), b.Serialise());
    }
}
