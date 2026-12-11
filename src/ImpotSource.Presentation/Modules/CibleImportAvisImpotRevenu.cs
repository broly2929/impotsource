using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Cible de l'import de l'avis d'impôt sur le revenu (J39, passe B ; D58, D40) : placée hors des espaces des modules, composée par la coquille. Un avis des revenus 2024 écrit ses reports (déficits des locations meublées,
/// plafond d'épargne retraite) dans les cases 5GA à 5GJ, 6PS et 6PT du module Impôt sur le revenu, par l'interface d'import de ce module ; un avis des revenus 2025 propose son revenu fiscal de référence au champ de la zone
/// « Ma situation » du module Taxe foncière, après comparaison au recalcul du module Impôt sur le revenu (<paramref name="valeursIr"/>, état courant du foyer, jamais modifié, rien n'est enregistré). J39b : le nombre de parts
/// d'un avis des revenus du millésime est proposé au champ « Nombre de parts » de la même zone et comparé de la même façon (D53 choix 7). J54 (étape 2a ; D73 partie 2) : le détail des revenus de l'avis du millésime propose aussi des
/// cases du module Impôt sur le revenu, toujours non cochées ; deux états du foyer rendent une proposition inapplicable et la ligne n'est alors pas cochable : un logement dans le module Location meublée (cases 5NI, 5NH, 5OI, 5OH) et une
/// résidence alternée saisie (cases 7EA, 7EC, 7EF). Jamais écrits : l'impôt net, l'impôt dû, les taux, le module Location meublée. Les écritures sont regroupées (un seul recalcul de chaque module).
/// </summary>
internal sealed class CibleImportAvisImpotRevenu(ModuleIr ir, ModuleTaxeFonciere taxeFonciere, Func<ValeursIrPourTaxeFonciere?> valeursIr, Func<bool> aDesLogementsLocationMeublee) : ICibleImport
{
    /// <summary>Clé provisoire que l'adaptateur de l'avis donne au revenu fiscal de référence : le champ de la zone « Ma situation » du module Taxe foncière.</summary>
    internal const string CodeRfrTaxeFonciere = "tf.situation.rfr";

    /// <summary>Clé provisoire que l'adaptateur de l'avis donne au nombre de parts (J39b) : le champ « Nombre de parts » de la zone « Ma situation » du module Taxe foncière.</summary>
    internal const string CodePartsTaxeFonciere = "tf.situation.parts";

    // Le module IR ne porte aujourd'hui ni choix de sous-cible (Choix) ni préparation propre (Preparer) : les valeurs par défaut de ICibleImport s'appliquent, rien n'est relayé à _cibleIr.
    // À relayer (Choix, Preparer) si ModuleIr les implémente un jour.
    private readonly ICibleImport _cibleIr = ir;
    private readonly Dictionary<string, string> _reserves = new(StringComparer.Ordinal);
    private IReadOnlyList<string> _rappels = [];
    private string? _phraseDestination;
    private IReadOnlyList<LigneControle> _controles = [];
    private decimal? _revenuImposableLu;
    private decimal? _impotAvantReductionsLu;

    public ModuleCible Module => ModuleCible.Ir;

    public IReadOnlyList<string> Rappels => _rappels;

    public string? PhraseDestination => _phraseDestination;

    public IReadOnlyList<LigneControle> ControlesComplementaires => _controles;

    public void Preparer(DocumentLu document)
    {
        _reserves.Clear();
        _rappels = [];
        _controles = [];
        _phraseDestination = null;
        _revenuImposableLu = null;
        _impotAvantReductionsLu = null;
        if (LectureAvisImpotRevenu.ResultatDe(document) is not { } avis)
        {
            return;
        }

        var rappels = new List<string>(avis.Rappels);
        var controles = avis.Controles.Select(Decrire).ToList();
        if (avis.Nature == NatureAvisImpotRevenu.Millesime)
        {
            _phraseDestination = TextesCibleImportAvisImpotRevenu.PhraseDestination;
            rappels.Insert(0, TextesCibleImportAvisImpotRevenu.PhraseUsageAvisDeLAnnee);
            rappels.Add(TextesImportAvisImpotRevenu.RappelComparaison);
            rappels.Add(TextesCibleImportAvisImpotRevenu.RappelPlacementRfr);
            _revenuImposableLu = document.Valeurs.FirstOrDefault(v => v.PosteId == LectureAvisImpotRevenu.PosteRevenuImposable)?.Valeur;
            _impotAvantReductionsLu = document.Valeurs.FirstOrDefault(v => v.PosteId == LectureAvisImpotRevenu.PosteImpotAvantReductions)?.Valeur;
            controles.Add(ComparerRfr(document));
            controles.Add(ComparerParts(document));
        }

        _rappels = rappels;
        _controles = controles;
    }

    public IChampImport? Resoudre(string code) => code switch
    {
        CodeRfrTaxeFonciere => new ChampImportTaxeFonciere(code, taxeFonciere.Situation.Rfr, _reserves.GetValueOrDefault(code)),
        CodePartsTaxeFonciere => new ChampImportTaxeFonciere(code, taxeFonciere.Situation.Parts, _reserves.GetValueOrDefault(code)),
        _ => ResoudreIr(code),
    };

    /// <summary>Cases de location meublée que l'avis peut proposer (recettes, par catégorie) : jamais proposées si le module Location meublée suit déjà des logements.</summary>
    private static readonly HashSet<string> CasesLocationMeublee = new(["5NI", "5NH", "5OI", "5OH"], StringComparer.Ordinal);

    /// <summary>Cases du forfait de scolarité que l'avis peut proposer : jamais proposées si une résidence alternée est saisie (la réduction ne se décompose plus par niveau d'études).</summary>
    private static readonly HashSet<string> CasesScolarite = new(["7EA", "7EC", "7EF"], StringComparer.Ordinal);

    private IChampImport? ResoudreIr(string code)
    {
        var champ = _cibleIr.Resoudre(code);
        if (champ is null)
        {
            return null;
        }

        if (CasesLocationMeublee.Contains(code) && aDesLogementsLocationMeublee())
        {
            return new ChampIndisponible(champ, TextesCibleImportAvisImpotRevenu.MotifLogementsSuivis);
        }

        return CasesScolarite.Contains(code) && ResidenceAlterneeSaisie() ? new ChampIndisponible(champ, TextesCibleImportAvisImpotRevenu.MotifResidenceAlternee) : champ;
    }

    /// <summary>Vrai si la case 0CH porte autre chose que « vide » ou « 0 » (un texte illisible compte : prudence).</summary>
    private bool ResidenceAlterneeSaisie() => _cibleIr.Resoudre("0CH") is { } c && ValidationSaisie.Normaliser(c.Texte) is not ("" or "0");

    public IDisposable GrouperModifications() => new Groupes(_cibleIr.GrouperModifications(), taxeFonciere.GrouperModifications());

    /// <summary>
    /// Contrôle de bouclage après « Appliquer » (J54, passe b ; aide, ne bloque rien) : le revenu imposable recalculé par le module avec la saisie telle qu'elle est après l'écriture, et l'impôt après quotient familial et décote, avant
    /// réductions et crédits (<c>ResultatImpotBrut.ImpotApresDecote</c>), sont comparés (égalité stricte, en euros) à ceux lus sur l'avis. « Total de l'impôt net » et « impôt dû » ne sont jamais comparés (V187). Phrase fixe sans montant ;
    /// nul pour un avis des revenus précédents. « Non évaluable » si une valeur n'a pas été lue ou si le module n'a pas de résultat.
    /// </summary>
    internal string? ControleDeBouclage()
    {
        if (_phraseDestination is null)
        {
            return null;
        }

        if (_revenuImposableLu is not { } revenu || _impotAvantReductionsLu is not { } impot || ir.ViewModel.Resultat is not { } resultat)
        {
            return TextesCibleImportAvisImpotRevenu.BouclageNonEvaluable;
        }

        return resultat.Moteur.RevenuImposable.RevenuImposable == revenu && resultat.Moteur.Impot.ImpotApresDecote == impot
            ? TextesCibleImportAvisImpotRevenu.BouclageEgal
            : TextesCibleImportAvisImpotRevenu.BouclageEcart;
    }

    // --- Contrôles de l'avis (règles de l'adaptateur) ------------------------------------------------------------------------------------------

    private static LigneControle Decrire(ControleAvis c)
    {
        var etat = !c.Evaluable ? EtatControle.NonEvaluable : c.Reussi ? EtatControle.Reussi : EtatControle.Ecart;
        var diagnostic = etat switch
        {
            EtatControle.NonEvaluable => c.Detail,
            EtatControle.Reussi => TextesRelecture.PhraseReussi,
            _ => "en échec",
        };
        var resultat = c.Evaluable ? (c.Reussi ? "réussi : " : "en échec : ") + c.Detail : c.Detail;
        return new LigneControle(c.Libelle, resultat, [c.Detail], c.Libelle, c.Libelle + " : " + diagnostic, etat);
    }

    // --- Comparaison du revenu fiscal de référence au recalcul du module Impôt sur le revenu ------------------------------------------------------

    private LigneControle ComparerRfr(DocumentLu document)
    {
        const string Intitule = TextesCibleImportAvisImpotRevenu.IntituleRfr;
        var libelle = "Recalcul du module Impôt sur le revenu : revenu fiscal de référence";
        if (valeursIr() is not { } calcule)
        {
            return new LigneControle(libelle, TextesCibleImportAvisImpotRevenu.PhraseSansResultat, [], Intitule, Intitule + " : " + TextesCibleImportAvisImpotRevenu.PhraseSansResultat, EtatControle.NonEvaluable);
        }

        if (document.Valeurs.FirstOrDefault(v => v.PosteId == "rfr")?.Valeur is not { } lu)
        {
            var terme = "Recalcul du module : " + Formats.Euros(calcule.Rfr);
            return new LigneControle(libelle, TextesImportAvisImpotRevenu.PhraseRfrNonLu, [terme], Intitule, Intitule + " : " + TextesImportAvisImpotRevenu.PhraseRfrNonLu, EtatControle.NonEvaluable);
        }

        var termes = new[] { "Recalcul du module : " + Formats.Euros(calcule.Rfr), "Lu sur l'avis : " + Formats.Euros(lu) };
        var corps = $"recalcul du module {Formats.Euros(calcule.Rfr)} ; lu sur l'avis {Formats.Euros(lu)}";
        var ecart = Math.Abs(calcule.Rfr - lu);
        if (ecart == 0m)
        {
            return new LigneControle(libelle, "réussi : " + corps, termes, Intitule, Intitule + " : " + TextesRelecture.PhraseReussi, EtatControle.Reussi);
        }

        _reserves[CodeRfrTaxeFonciere] = TextesCibleImportAvisImpotRevenu.MotifEcartRfr(Formats.Euros(calcule.Rfr), Formats.Euros(lu));
        return new LigneControle(libelle, "en écart : " + corps + $" ; écart de {Formats.Euros(ecart)}", termes, Intitule, Intitule + " : " + TextesRelecture.PhraseEcart(LigneRelecture.TexteNombre(ecart)), EtatControle.Ecart);
    }

    // --- Comparaison du nombre de parts au recalcul du module Impôt sur le revenu (J39b) --------------------------------------------------------------

    private LigneControle ComparerParts(DocumentLu document)
    {
        const string Intitule = TextesCibleImportAvisImpotRevenu.IntituleParts;
        var libelle = "Recalcul du module Impôt sur le revenu : nombre de parts";
        if (valeursIr() is not { } calcule)
        {
            return new LigneControle(libelle, TextesCibleImportAvisImpotRevenu.PhraseSansResultat, [], Intitule, Intitule + " : " + TextesCibleImportAvisImpotRevenu.PhraseSansResultat, EtatControle.NonEvaluable);
        }

        if (document.Valeurs.FirstOrDefault(v => v.PosteId == "parts")?.Valeur is not { } lu)
        {
            var terme = "Recalcul du module : " + Formats.Parts(calcule.Parts);
            return new LigneControle(libelle, TextesCibleImportAvisImpotRevenu.PhrasePartsNonLues, [terme], Intitule, Intitule + " : " + TextesCibleImportAvisImpotRevenu.PhrasePartsNonLues, EtatControle.NonEvaluable);
        }

        var termes = new[] { "Recalcul du module : " + Formats.Parts(calcule.Parts), "Lu sur l'avis : " + Formats.Parts(lu) };
        var corps = $"recalcul du module {Formats.Parts(calcule.Parts)} ; lu sur l'avis {Formats.Parts(lu)}";
        var ecart = Math.Abs(calcule.Parts - lu);
        if (ecart == 0m)
        {
            return new LigneControle(libelle, "réussi : " + corps, termes, Intitule, Intitule + " : " + TextesRelecture.PhraseReussi, EtatControle.Reussi);
        }

        _reserves[CodePartsTaxeFonciere] = TextesCibleImportAvisImpotRevenu.MotifEcartParts(Formats.Parts(calcule.Parts), Formats.Parts(lu));
        return new LigneControle(libelle, "en écart : " + corps + $" ; écart de {Formats.Parts(ecart)} part(s)", termes, Intitule, Intitule + " : " + TextesCibleImportAvisImpotRevenu.PhraseEcartParts(Formats.Parts(ecart)), EtatControle.Ecart);
    }

    /// <summary>Champ de l'impôt sur le revenu que l'état du foyer rend inapplicable (J54) : mêmes textes et mêmes écritures, mais la ligne n'est pas cochable et dit pourquoi.</summary>
    private sealed class ChampIndisponible(IChampImport champ, string motif) : IChampImport
    {
        public string Code => champ.Code;

        public string Libelle => champ.Libelle;

        public string Texte
        {
            get => champ.Texte;
            set => champ.Texte = value;
        }

        public bool EstVide => champ.EstVide;

        public string? Indisponible => motif;

        public string? Verifier(string texte) => champ.Verifier(texte);

        public void DefinirAVerifier(string? libelle) => champ.DefinirAVerifier(libelle);

        public bool EstDejaLaValeur(string nouvelle) => champ.EstDejaLaValeur(nouvelle);

        public bool EstValeurInitiale => champ.EstValeurInitiale;
    }

    private sealed class Groupes(IDisposable premier, IDisposable second) : IDisposable
    {
        public void Dispose()
        {
            second.Dispose();
            premier.Dispose();
        }
    }
}
