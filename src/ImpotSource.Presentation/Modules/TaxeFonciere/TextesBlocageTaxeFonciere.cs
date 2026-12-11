namespace ImpotSource.Presentation.Modules.TaxeFonciere;

/// <summary>Textes du bouton « Utiliser cette base » (J44, charte C5 et C7) : l'action quand il est actif, la raison et ce qu'il faut faire quand il est gris.</summary>
public static class TextesBlocageTaxeFonciere
{
    public const string BaseAction = "Recopie la base proposée dans « Revenu net cadastral » ; aucun autre champ n'est touché.";

    public const string BaseSansValeurLocative = "Saisissez la valeur locative cadastrale (elle figure sur l'avis de taxe foncière) pour obtenir une base à utiliser.";

    public const string BaseValeurLocativeInvalide = "Corrigez la valeur locative cadastrale (message sous le champ) pour obtenir une base.";
}
