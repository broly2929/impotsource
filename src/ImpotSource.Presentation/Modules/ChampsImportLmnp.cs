using System;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Modules;

/// <summary>Champ du module Location meublée vu comme cible d'un import de document (J37, D56) : même texte, même validation et même marque « importé, à vérifier » que dans la saisie.</summary>
internal sealed class ChampImportLmnp(string code, string libelle, ChampLmnp champ, string? motifAVerifier = null, Action? apresEcriture = null, bool nonCocheeParDefaut = false) : IChampImport
{
    /// <summary>Champ de saisie visé (reconnu par le module pour savoir quelle immobilisation créer).</summary>
    internal ChampLmnp Champ => champ;

    public string Code => code;

    public string Libelle => libelle;

    public string Texte
    {
        get => champ.Texte;
        set
        {
            champ.Texte = value;
            apresEcriture?.Invoke();
        }
    }

    public bool EstVide => champ.EstVide;

    public string? Verifier(string texte) => champ.Verifier(texte);

    public void DefinirAVerifier(string? marque) => champ.DefinirAVerifier(marque);

    public string? MotifAVerifier => motifAVerifier;

    public bool NonCocheeParDefaut => nonCocheeParDefaut;
}

/// <summary>Champ qui ne peut pas recevoir de valeur dans l'état actuel du foyer (logement non choisi, immobilisation absente ou multiple, condition non remplie) : la ligne n'est pas cochable et dit pourquoi.</summary>
internal sealed class ChampImportIndisponible(string code, string libelle, string motif) : IChampImport
{
    public string Code => code;

    public string Libelle => libelle;

    public string Texte
    {
        get => string.Empty;
        set { }
    }

    public bool EstVide => true;

    public string? Verifier(string texte) => motif;

    public void DefinirAVerifier(string? marque)
    {
    }

    public string? Indisponible => motif;
}
