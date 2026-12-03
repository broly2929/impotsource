using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Exemples;

/// <summary>Aides des tests des foyers types (J33) : coquille avec les doubles de test existants (stockage en mémoire, dialogues scriptés, compte simulé).</summary>
internal sealed class BancExemples
{
    internal const string CheminOuvert = "/memoire/Documents/ancien.impotsource";

    internal BancExemples()
    {
        Coquille = new Coquille(new MainViewModel(Outils.Parametres));
        Document = Coquille.AttacherDocument(Stockage, Compte, Dialogues);
    }

    internal Coquille Coquille { get; }

    internal DocumentFoyer Document { get; }

    internal StockageMemoire Stockage { get; } = new();

    internal DialoguesScriptes Dialogues { get; } = new();

    internal CompteSimule Compte { get; } = new("alice");

    internal static ExempleFictif Exemple(string identifiant) => CatalogueExemples.Exemples.Single(e => e.Identifiant == identifiant);

    /// <summary>Enregistre la saisie courante sous <see cref="CheminOuvert"/> puis rouvre ce fichier : le document a un chemin et une protection.</summary>
    internal async Task AvoirUnFichierOuvertAsync()
    {
        Outils.Remplir(Coquille.Ir, ("0DA", "1970"), ("1AJ", "10000"), ("Situation", "C"));
        Dialogues.FichiersAEnregistrer.Enqueue(CheminOuvert);
        Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await Document.EnregistrerSousAsync(), Document.DerniereErreur?.Message);
        Assert.False(Document.Modifie);
    }

    internal string[] Textes() => Coquille.Ir.Formulaire.Champs.Concat(Coquille.Ir.Formulaire.ChampsVariantes).Select(c => c.Code + "=" + c.Texte).ToArray();
}
