using System.Text.Json;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Golden « PDF fictif → valeurs → résultat du module Impôt sur le revenu » (J39, passe B) : un avis des revenus 2024 fictif porte des déficits de locations meublées et un plafond d'épargne retraite ; après l'import, le
/// module donne l'impôt, le revenu fiscal de référence et toutes les lignes du même foyer saisi à la main (cases 1AJ, 5NA, 6NS, 5G…, 6PS), sans tolérance ; le fichier du foyer est identique octet pour octet. Valeurs
/// attendues dans <c>golden-import-avis-impot-revenu-2024.json</c> (<c>"FoyerFictif": true</c>, écrites à la main avec un double calcul indépendant, D47 ; figé : on ne le modifie pas pour faire passer un test).
/// </summary>
public class GoldenImportAvisImpotRevenuTests
{
    private static JsonDocument Golden() => JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Import", "Relecture", "golden-import-avis-impot-revenu-2024.json")));

    private static AvisImpotRevenuFictif AvisDuGolden(JsonElement avis)
    {
        string Texte(string nom) => avis.GetProperty(nom).GetString()!;
        var fictif = new AvisImpotRevenuFictif { Annee = avis.GetProperty("Annee").GetInt32(), Rfr = Texte("Rfr"), DeuxDeclarants = !avis.GetProperty("UnSeulDeclarant").GetBoolean() };
        fictif.Deficits.Clear();
        foreach (var d in avis.GetProperty("Deficits").EnumerateArray())
        {
            fictif.Deficits.Add((d.GetProperty("Annee").GetInt32(), d.GetProperty("Montant").GetString()!));
        }

        var non = avis.GetProperty("PlafondNonUtilise").EnumerateArray().Select(e => e.GetString()!).ToArray();
        fictif.Plafond.Total = [Texte("PlafondTotal"), string.Empty];
        fictif.Plafond.NonUtilise1 = [non[0], string.Empty];
        fictif.Plafond.NonUtilise2 = [non[1], string.Empty];
        fictif.Plafond.NonUtilise3 = [non[2], string.Empty];
        fictif.Plafond.SurLesRevenus = [Texte("PlafondSurLesRevenus"), string.Empty];
        fictif.Plafond.Cotisations = [Texte("PlafondCotisations"), string.Empty];
        return fictif;
    }

    [Fact]
    public async Task Le_pdf_importe_donne_les_valeurs_le_resultat_la_trace_et_le_fichier_du_foyer_saisi_a_la_main()
    {
        using var golden = Golden();
        var racine = golden.RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        var foyer = racine.GetProperty("Foyer").EnumerateObject().Select(p => (p.Name, p.Value.GetString()!)).ToArray();
        var import = racine.GetProperty("Import").EnumerateObject().Select(p => (p.Name, p.Value.GetString()!)).ToArray();
        var attendu = racine.GetProperty("Attendu");

        // Saisie à la main : le foyer, puis les textes du golden pour les reports.
        var manuel = new ImportAvisImpotRevenuBanc();
        Outils.Remplir(manuel.Vm, foyer);
        Outils.Remplir(manuel.Vm, import);

        // Sans les déficits (le plafond seul), le résultat serait autre : les déficits importés ont un effet.
        var sans = new ImportAvisImpotRevenuBanc();
        Outils.Remplir(sans.Vm, foyer);
        Outils.Remplir(sans.Vm, import.Where(c => c.Name == "6PS").ToArray());

        // Import du PDF fictif : le foyer, puis l'avis.
        var banc = new ImportAvisImpotRevenuBanc();
        Outils.Remplir(banc.Vm, foyer);
        banc.Preparer(AvisDuGolden(racine.GetProperty("Avis")).Pdf());
        Assert.True(await banc.Importer());

        // Valeurs écrites par l'import : les textes du golden, et seulement elles, toutes « à vérifier ».
        foreach (var (code, texte) in import)
        {
            Assert.Equal(texte, banc.Vm.Formulaire[code].Texte);
            Assert.True(banc.Vm.Formulaire[code].AVerifier, code);
        }

        var codesFoyer = foyer.Select(c => c.Name).Concat(import.Select(c => c.Name)).Append("Situation").Order().ToArray();
        Assert.Equal(codesFoyer, banc.Vm.Formulaire.Champs.Where(c => !c.EstVide).Select(c => c.Code).Order().ToArray());

        // Résultat : celui du golden et celui de la saisie à la main, sans tolérance.
        var r = banc.Vm.Resultat!;
        foreach (var ligne in attendu.GetProperty("Lignes").EnumerateObject())
        {
            Assert.True(ligne.Value.GetDecimal() == r.Ligne(ligne.Name).Valeur, $"{ligne.Name} : attendu {ligne.Value.GetDecimal()}, obtenu {r.Ligne(ligne.Name).Valeur}");
        }

        Assert.Equal(attendu.GetProperty("ImpotNet").GetDecimal(), r.Ligne(ClesResultat.ImpotNet).Valeur);
        Assert.Equal(attendu.GetProperty("Rfr").GetDecimal(), r.Ligne(ClesResultat.Rfr).Valeur);
        Assert.NotEqual(sans.Vm.Resultat!.Ligne(ClesResultat.ImpotNet).Valeur, r.Ligne(ClesResultat.ImpotNet).Valeur);

        // Même résultat, même trace, même fichier que la saisie à la main.
        var m = manuel.Vm.Resultat!;
        Assert.Equal(m.Lignes.Select(l => (l.Cle, l.Valeur)).ToArray(), r.Lignes.Select(l => (l.Cle, l.Valeur)).ToArray());
        Assert.Equal(
            manuel.Vm.TraceImpot.Select(t => (t.Libelle, t.Base, t.Taux, t.Montant, t.Reference, t.Code)).ToArray(),
            banc.Vm.TraceImpot.Select(t => (t.Libelle, t.Base, t.Taux, t.Montant, t.Reference, t.Code)).ToArray());
        Assert.Equal(manuel.Vm.TracePas.Select(t => (t.Libelle, t.Montant, t.Code)).ToArray(), banc.Vm.TracePas.Select(t => (t.Libelle, t.Montant, t.Code)).ToArray());
        Assert.Equal(manuel.Serialise(), banc.Serialise());
        Assert.True(banc.Relecture.Titre.Length > 0);
    }
}
