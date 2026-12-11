using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Core;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// J37 étape 3, tests de CARACTÉRISATION : établissent si les cases calculées par le module Location meublée (réel : 5NA, 5NY, 5NM, 5WE…, déficits 5GA-5GJ) sont recopiées
/// automatiquement dans la déclaration du module IR, sans clic sur « Reprendre dans le module IR ». Aucun appel à ReprendreDansIr ici. Foyers fictifs seulement.
/// </summary>
public class RecopieAutomatiqueDansIrTests
{
    private static readonly string[] CasesReel = ["5NA", "5OA", "5PA", "5NM", "5OM", "5PM", "5NY", "5OY", "5PY", "5WE", "5XE", "5YE", "5GA", "5GB", "5GJ"];

    private static (Coquille Coquille, ModuleLmnp Module, DialoguesScriptes Dialogues) Nouvelle(StockageMemoire? stockage = null)
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(stockage ?? new StockageMemoire(), new CompteSimule("alice"), dialogues);
        Outils.Remplir(coquille.Ir, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"));
        return (coquille, (ModuleLmnp)coquille.Modules[1], dialogues);
    }

    private static string T(Coquille c, string code) => c.Ir.Formulaire[code].Texte;

    private static void ToutesVides(Coquille c)
    {
        foreach (var code in CasesReel)
        {
            Assert.Equal(string.Empty, T(c, code));
        }
    }

    [Fact]
    public void Vue_experte_une_saisie_calculee_ne_recopie_aucune_case_dans_l_IR()
    {
        var (coquille, m, dialogues) = Nouvelle();
        OutilsLmnp.Bien(m, "12 000");
        m.Deficits[0].Montant.Texte = "1 500";
        Assert.True(m.EstCalcule);
        Assert.Equal("11000", m.CasesPourIr!.Cases.Single(c => c.Code == "5NA").Valeur);
        ToutesVides(coquille);
        Assert.Null(coquille.Ir.Lmnp);
        Assert.Empty(dialogues.Journal);
    }

    [Fact]
    public void Vue_experte_une_modification_ulterieure_ou_une_case_videe_ne_touche_pas_a_l_IR()
    {
        var (coquille, m, _) = Nouvelle();
        var b = OutilsLmnp.Bien(m, "12 000");
        b.Loyers.Texte = "8 000";
        Assert.Equal("7000", m.CasesPourIr!.Cases.Single(c => c.Code == "5NA").Valeur);
        b.Loyers.Texte = string.Empty;
        ToutesVides(coquille);
        Outils.Remplir(coquille.Ir, ("5NA", "4 000"));
        b.Loyers.Texte = "9 000";
        Assert.Equal("4 000", T(coquille, "5NA"));
        b.Loyers.Texte = string.Empty;
        Assert.Equal("4 000", T(coquille, "5NA"));
    }

    [Fact]
    public void Vue_experte_une_valeur_IR_saisie_a_la_main_reste_sans_confirmation_ni_ecrasement()
    {
        var (coquille, m, dialogues) = Nouvelle();
        Outils.Remplir(coquille.Ir, ("5NA", "5 000"), ("5NY", "300"));
        OutilsLmnp.Bien(m, "12 000");
        Assert.Equal("5 000", T(coquille, "5NA"));
        Assert.Equal("300", T(coquille, "5NY"));
        Assert.Empty(dialogues.Journal);
        Assert.Empty(dialogues.Confirmations);
    }

    [Fact]
    public void Vue_experte_un_calcul_incomplet_ou_refuse_ne_recopie_rien()
    {
        var (coquille, m, dialogues) = Nouvelle();
        var b = OutilsLmnp.Bien(m, "12 000");
        b.Loyers.Texte = "abc";
        Assert.Null(m.CasesPourIr);
        ToutesVides(coquille);
        b.Loyers.Texte = "12 000";
        b.Immobilisations[0].Nature = NatureImmobilisation.Terrain;
        Assert.True(m.EstRefuse);
        ToutesVides(coquille);
        Assert.Empty(dialogues.Journal);
    }

    [Fact]
    public void Parcours_une_saisie_au_regime_reel_ne_recopie_aucune_case_dans_l_IR()
    {
        var (coquille, m, dialogues) = Nouvelle();
        var p = m.Parcours;
        p["A1N"].Reponse = "reel";
        p.AjouterLogement();
        var b = m.Biens[0];
        b.Libelle.Texte = "Studio";
        b.Loyers.Texte = "12 000";
        var i = b.AjouterImmobilisation();
        i.Libelle.Texte = "Murs";
        i.Nature = NatureImmobilisation.Construction;
        i.Valeur.Texte = "20 000";
        i.DureeAnnees.Texte = "20";
        i.MiseEnService.Texte = "01/01/2025";
        Assert.True(m.EstCalcule, m.MessageEtat);
        ToutesVides(coquille);
        Assert.Empty(dialogues.Journal);
    }

    [Fact]
    public void Parcours_le_micro_ecrit_directement_les_cases_de_l_IR_car_elles_sont_la_saisie()
    {
        var (coquille, m, _) = Nouvelle();
        m.Parcours["A1N"].Reponse = "micro";
        m.Parcours["M1N"].Reponse = "10000";
        Assert.Equal("10000", T(coquille, "5NI"));
        m.Parcours["M1N"].Reponse = "9000";
        Assert.Equal("9000", T(coquille, "5NI"));
    }

    [Fact]
    public async Task Foyer_rouvert_depuis_le_fichier_les_cases_de_l_IR_sont_celles_enregistrees_sans_recopie()
    {
        var stockage = new StockageMemoire();
        var compte = new CompteSimule("alice");
        var (coquille, m, dialogues) = Nouvelle(stockage);
        var document = coquille.Document!;
        OutilsLmnp.Bien(m, "12 000");
        dialogues.FichiersAEnregistrer.Enqueue("/d/foyer.impotsource");
        dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await document.EnregistrerSousAsync(), document.DerniereErreur?.Message);

        var neuve = new Coquille(new MainViewModel(Outils.Parametres));
        var dialoguesNeuf = new DialoguesScriptes();
        var documentNeuf = neuve.AttacherDocument(stockage, compte, dialoguesNeuf);
        dialoguesNeuf.FichiersAOuvrir.Enqueue("/d/foyer.impotsource");
        Assert.True(await documentNeuf.OuvrirAsync(), documentNeuf.DerniereErreur?.Message);
        var mNeuf = (ModuleLmnp)neuve.Modules[1];
        Assert.Single(mNeuf.Biens);
        Assert.True(mNeuf.EstCalcule);
        ToutesVides(neuve);
        Assert.Equal("30000", T(neuve, "1AJ"));
    }
}
