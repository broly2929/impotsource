using ImpotSource.Presentation.Import.Relecture;

namespace ImpotSource.Presentation.Modules.Ir;

/// <summary>Case de la déclaration vue comme cible d'un import de document (J36, D53) : même texte, même validation et même marque « à vérifier » que dans la vue experte.</summary>
internal sealed class ChampImportIr(ChampSaisie champ, int anneeRevenus) : IChampImport
{
    public string Code => champ.Code;

    public string Libelle => champ.Libelle;

    public string Texte
    {
        get => champ.Texte;
        set => champ.Texte = value;
    }

    public bool EstVide => champ.EstVide;

    public bool EstValeurInitiale => champ.TexteInitial == ValidationSaisie.Normaliser(champ.Texte);

    public string? Verifier(string texte) =>
        champ.Type == TypeChamp.Situation
            ? (ChampSaisie.NormaliserSituation(texte) is null ? "Situation inconnue : choisir célibataire, marié(e), pacsé(e), divorcé(e) ou veuf(ve)." : null)
            : ValidationSaisie.Valider(champ.Type, texte, anneeRevenus).Erreur;

    public void DefinirAVerifier(string? libelle) => champ.DefinirAVerifier(libelle);
}
