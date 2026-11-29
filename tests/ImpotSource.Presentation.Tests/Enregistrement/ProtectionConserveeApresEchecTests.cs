using System.Reflection;
using ImpotSource.Presentation.Enregistrement;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>Un échec d'écriture laisse chemin, mode, protection (même objet, clé non effacée) et indicateur « modifié » inchangés (D28, J11).</summary>
public class ProtectionConserveeApresEchecTests
{
    private const string Chemin = "/memoire/ImpotSource/foyer.impotsource";
    private const string Autre = "/memoire/ImpotSource/autre.impotsource";
    private const string MotDePasse = "un mot de passe";

    private static ProtectionDocument? Protection(DocumentFoyer d) =>
        (ProtectionDocument?)typeof(DocumentFoyer).GetField("_protection", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(d);

    private static byte[] Cle(ProtectionDocument p) =>
        (byte[])typeof(ProtectionDocument).GetField("_cle", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(p)!;

    private static async Task<(DocumentFoyer Document, StockageMemoire Stockage, DialoguesScriptes Dialogues, ProtectionDocument Protection, byte[] CleAvant)> Prepare()
    {
        var stockage = new StockageMemoire();
        var dialogues = new DialoguesScriptes();
        var vm = Outils.Remplir(new MainViewModel(Outils.Parametres), ("0DA", "1980"), ("1AJ", "40000"), ("Situation", "C"));
        var document = vm.AttacherDocument(stockage, new CompteSimule("alice"), dialogues);
        dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.MotDePasse, MotDePasse, MotDePasse));
        Assert.True(await document.EnregistrerSousAsync());

        Outils.Remplir(vm, ("1AJ", "41000"));
        Assert.True(document.Modifie);
        var protection = Protection(document)!;
        var cle = Cle(protection).ToArray();
        Assert.Contains(cle, o => o != 0);
        stockage.EcritureEnEchec = true;
        dialogues.Erreurs.Clear();
        return (document, stockage, dialogues, protection, cle);
    }

    private static void AssertInchange(DocumentFoyer d, ProtectionDocument protection, byte[] cleAvant)
    {
        Assert.Equal(Chemin, d.CheminCourant);
        Assert.Equal(ModeProtection.MotDePasse, d.Mode);
        Assert.True(d.Modifie);
        Assert.Same(protection, Protection(d));
        Assert.Equal(cleAvant, Cle(protection));
    }

    [Fact]
    public async Task Enregistrer_en_echec_d_ecriture_conserve_la_protection_courante()
    {
        var (document, _, dialogues, protection, cle) = await Prepare();
        Assert.False(await document.EnregistrerAsync());
        Assert.Equal(MotifErreur.EcritureImpossible, document.DerniereErreur!.Motif);
        Assert.Single(dialogues.Erreurs);
        AssertInchange(document, protection, cle);
    }

    [Fact]
    public async Task Enregistrer_sous_en_echec_d_ecriture_conserve_la_protection_courante()
    {
        var (document, stockage, dialogues, protection, cle) = await Prepare();
        dialogues.FichiersAEnregistrer.Enqueue(Autre);
        dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.False(await document.EnregistrerSousAsync());
        Assert.Equal(MotifErreur.EcritureImpossible, document.DerniereErreur!.Motif);
        Assert.False(stockage.Fichiers.ContainsKey(Autre));
        AssertInchange(document, protection, cle);
    }

    [Fact]
    public async Task Enregistrer_sous_en_mot_de_passe_en_echec_d_ecriture_conserve_la_protection_courante()
    {
        var (document, _, dialogues, protection, cle) = await Prepare();
        dialogues.FichiersAEnregistrer.Enqueue(Autre);
        dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.MotDePasse, "un second mot de passe", "un second mot de passe"));
        Assert.False(await document.EnregistrerSousAsync());
        AssertInchange(document, protection, cle);
    }
}
