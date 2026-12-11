using System;
using System.Globalization;
using System.Linq;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Champ du module Taxe foncière vu comme cible d'un import de document (J38, D57) : même texte, même validation et même marque « importé, à vérifier » que dans la saisie. Une valeur déjà présente (même nombre, écrit
/// autrement : « 0,8 » et « 0,80 ») n'est ni confirmée ni réécrite.
/// </summary>
internal sealed class ChampImportTaxeFonciere(string code, ChampTaxeFonciere champ, string? motifAVerifier = null) : IChampImport
{
    public string Code => code;

    public string Libelle => champ.Libelle;

    public string Texte
    {
        get => champ.Texte;
        set => champ.Texte = value;
    }

    public bool EstVide => champ.EstVide;

    public string? Verifier(string texte) => champ.Verifier(texte);

    public void DefinirAVerifier(string? marque) => champ.DefinirAVerifier(marque);

    public string? MotifAVerifier => motifAVerifier;

    public bool EstDejaLaValeur(string nouvelle)
    {
        var ancienne = ValidationSaisie.Normaliser(champ.Texte);
        return string.Equals(ancienne, nouvelle, StringComparison.Ordinal) || (Nombre(ancienne) is { } a && Nombre(nouvelle) is { } n && a == n);
    }

    /// <summary>Valeur d'un texte numérique (virgule ou point décimal, sans espace) ; nulle si le texte n'est pas un nombre simple.</summary>
    private static decimal? Nombre(string texte) =>
        texte.Length > 0 && texte.All(c => char.IsAsciiDigit(c) || c is ',' or '.') && decimal.TryParse(texte.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) ? v : null;
}
