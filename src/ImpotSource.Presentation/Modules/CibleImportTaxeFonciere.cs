using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Le module Taxe foncière vu comme cible de l'import de l'avis de taxe foncière (J38, étape 2, D57). Placé hors de l'espace du module (D40 : un module ne connaît pas l'import), comme <see cref="CibleImportLmnp"/>. Un avis
/// n'a qu'un bien et le module n'a qu'un bien : aucun choix de cible. <b>Écrits</b> (20 postes) : base, taux et cotisation lue de la commune, du syndicat, de l'intercommunalité, des taxes spéciales (TSE) et de la GEMAPI ;
/// taux, base lue et cotisation lue de la TEOM ; total lu et montant à payer lu ; depuis J54 (étape 3, D73 partie 3), le revenu net de l'art. 1388 quand l'adaptateur de l'avis le propose d'après les bases par colonne (poste dérivé).
/// <b>Jamais écrits</b> : les frais de gestion par catégorie, la part incitative de la TEOM, la taxe additionnelle
/// d'Île-de-France, la case des cinq premières années et la zone « Ma situation » (date de naissance, RFR, parts, occupation, maintien, quote-part). Le comparatif des montants lus au recalcul du module se fait sur une
/// copie de travail du module (aucune écriture dans le foyer) ; rien n'est enregistré.
/// </summary>
internal sealed class CibleImportTaxeFonciere(ModuleTaxeFonciere module) : ICibleImport
{
    private static readonly Dictionary<string, Func<ModuleTaxeFonciere, ChampTaxeFonciere>> Correspondance = new(StringComparer.Ordinal)
    {
        ["tf.commune.base"] = m => m.Commune.Base,
        ["tf.commune.tauxPourcent"] = m => m.Commune.Taux,
        ["tf.commune.cotisationAvis"] = m => m.Commune.Cotisation,
        ["tf.syndicat.base"] = m => m.Syndicat.Base,
        ["tf.syndicat.tauxPourcent"] = m => m.Syndicat.Taux,
        ["tf.syndicat.cotisationAvis"] = m => m.Syndicat.Cotisation,
        ["tf.epciFiscalitePropre.base"] = m => m.Epci.Base,
        ["tf.epciFiscalitePropre.tauxPourcent"] = m => m.Epci.Taux,
        ["tf.epciFiscalitePropre.cotisationAvis"] = m => m.Epci.Cotisation,
        ["tf.tse.base"] = m => m.Tse.Base,
        ["tf.tse.tauxPourcent"] = m => m.Tse.Taux,
        ["tf.tse.cotisationAvis"] = m => m.Tse.Cotisation,
        ["tf.gemapi.base"] = m => m.Gemapi.Base,
        ["tf.gemapi.tauxPourcent"] = m => m.Gemapi.Taux,
        ["tf.gemapi.cotisationAvis"] = m => m.Gemapi.Cotisation,
        ["tf.teom.tauxPourcent"] = m => m.Teom.Taux,
        ["tf.teom.baseAvis"] = m => m.Teom.BaseAvis,
        ["tf.teom.cotisationAvis"] = m => m.Teom.CotisationAvis,
        [LectureAvisTaxeFonciere.CleRevenuNet] = m => m.RevenuNet,
        [CodeTotal] = m => m.TotalAvis,
        [CodeAPayer] = m => m.MontantAPayerAvis,
    };

    internal const string CodeTotal = "tf.totalAvis";
    internal const string CodeAPayer = "tf.montantAPayerAvis";

    private readonly Dictionary<string, string> _reserves = new(StringComparer.Ordinal);
    private IReadOnlyList<string> _rappels = [];
    private IReadOnlyList<LigneControle> _controles = [];
    private ValeurAvis? _revenuNetPropose;

    public ModuleCible Module => ModuleCible.TaxeFonciere;

    public IReadOnlyList<string> Rappels => _rappels;

    public IReadOnlyList<LigneControle> ControlesComplementaires => _controles;

    /// <summary>Revenu net cadastral déduit des bases de l'avis (J54, étape 3, D73 partie 3), en tête de la relecture ; absent si aucune colonne n'est servie.</summary>
    public IReadOnlyList<(ValeurLue Valeur, string LibellePoste)> LignesDerivees =>
        _revenuNetPropose is { } v ? [(LectureAvisTaxeFonciere.VersValeurLue(v), LectureAvisTaxeFonciere.LibelleRevenuNet)] : [];

    public IDisposable GrouperModifications() => module.GrouperModifications();

    public void Preparer(DocumentLu document)
    {
        _reserves.Clear();
        var avis = LectureAvisTaxeFonciere.Adapter(document);
        _revenuNetPropose = LectureAvisTaxeFonciere.DeduireRevenuNet(avis);
        var propose = _revenuNetPropose?.Valeur is not null;
        // Les rappels du document (ceux du moteur de lecture) sont repris par l'écran de relecture : ils ne sont pas répétés ici.
        var rappels = new List<string>();
        if (!propose && module.RevenuNet.EstVide)
        {
            rappels.Add(TextesImportTaxeFonciere.RappelRevenuNetASaisir);
        }

        rappels.AddRange(avis.Rappels.Where(r => !document.Rappels.Contains(r)));
        rappels.Add(TextesImportTaxeFonciere.RappelRfrEtParts);
        _rappels = rappels;
        var controles = new List<LigneControle>();
        foreach (var c in avis.Controles.Where(c => c.Id.StartsWith("base-taux-", StringComparison.Ordinal)))
        {
            controles.Add(DecrireBaseTaux(c, avis.Valeurs));
        }

        controles.AddRange(Recalculer(avis.Valeurs));
        _controles = controles;
    }

    public IChampImport? Resoudre(string code)
    {
        if (!Correspondance.TryGetValue(code, out var champ))
        {
            return null;
        }

        return new ChampImportTaxeFonciere(code, champ(module), _reserves.GetValueOrDefault(code));
    }

    // --- Contrôle base × taux (règle de l'adaptateur de l'avis) -----------------------------------------------------------------------------------

    private static LigneControle DecrireBaseTaux(ControleAvis c, IReadOnlyList<ValeurAvis> valeurs)
    {
        var colonne = c.Id["base-taux-".Length..];
        var trois = new[] { "-taux", "-base", "-cotisation" }.Select(suffixe => valeurs.First(v => v.PosteId == colonne + suffixe)).ToList();
        string diagnostic;
        EtatControle etat;
        if (!c.Evaluable)
        {
            etat = EtatControle.NonEvaluable;
            diagnostic = TextesRelecture.PhraseNonVerifiable(trois.Count(v => v.Valeur is null));
        }
        else if (c.Reussi)
        {
            etat = EtatControle.Reussi;
            diagnostic = TextesRelecture.PhraseReussi;
        }
        else
        {
            etat = EtatControle.Ecart;
            var ecart = Math.Round(Math.Abs(trois[2].Valeur!.Value - (trois[1].Valeur!.Value * trois[0].Valeur!.Value / 100m)), 2, MidpointRounding.AwayFromZero);
            diagnostic = TextesRelecture.PhraseEcart(LigneRelecture.TexteNombre(ecart));
        }

        var resultat = c.Evaluable ? (c.Reussi ? "réussi : " : "en échec : ") + c.Detail : c.Detail;
        return new LigneControle(c.Libelle, resultat, [c.Detail], c.Libelle, c.Libelle + " : " + diagnostic, etat);
    }

    // --- Comparaison des montants lus au recalcul du module, sur une copie ------------------------------------------------------------------------

    private IReadOnlyList<LigneControle> Recalculer(IReadOnlyList<ValeurAvis> valeurs)
    {
        // Le revenu net proposé d'après les bases (poste dérivé) sert au recalcul seulement s'il est proposé cochée, donc retenu par défaut ; sinon celui du module, jamais deviné.
        var proposeRetenu = _revenuNetPropose is { Valeur: not null, MotifNonProposee: null };
        if (module.RevenuNet.Valeur is null && !proposeRetenu)
        {
            // Sans revenu net, le module ne calcule pas (base de la TEOM, plafond des bases).
            return NonEvaluables(module.RevenuNet.EstVide ? TextesImportTaxeFonciere.PhraseRevenuNetAbsent : TextesImportTaxeFonciere.PhraseSaisieIncomplete);
        }

        var copie = module.CopieDeTravail();
        var refusee = false;
        // Le revenu net proposé d'après les bases remplace celui du module dans la copie (il est retenu par défaut, comme à l'écriture).
        if (proposeRetenu && _revenuNetPropose!.Valeur is { } revenuNet)
        {
            var texte = LigneRelecture.TexteNombre(revenuNet);
            if (copie.RevenuNet.Verifier(texte) is not null)
            {
                refusee = true;
            }
            else
            {
                copie.RevenuNet.Texte = texte;
            }
        }

        using (copie.GrouperModifications())
        {
            foreach (var v in valeurs.Where(v => !v.ControleSeul && v.Valeur is not null))
            {
                if (!Correspondance.TryGetValue(v.Cle, out var champ))
                {
                    continue;
                }

                var texte = LigneRelecture.TexteNombre(v.Valeur!.Value);
                if (champ(copie).Verifier(texte) is not null)
                {
                    refusee = true;
                }
                else
                {
                    champ(copie).Texte = texte;
                }
            }
        }

        if (refusee)
        {
            return NonEvaluables(TextesImportTaxeFonciere.PhraseValeurRefusee);
        }

        if (copie.EstRefuse)
        {
            return NonEvaluables(TextesImportTaxeFonciere.PhraseRefus(copie.MessageRefus ?? string.Empty));
        }

        if (!copie.EstCalcule || copie.Resultat is not { } resultat)
        {
            return NonEvaluables(TextesImportTaxeFonciere.PhraseSaisieIncomplete);
        }

        var lu = valeurs.ToDictionary(v => v.PosteId, StringComparer.Ordinal);
        var impot = Comparer(TextesImportTaxeFonciere.IntituleImpot, "Recalcul du module : total de l'avis (cotisations + frais ; CGI art. 1657 et 1641)", resultat.Total, lu["montant-impot"].Valeur, informatif: false);
        var aPayer = Comparer(TextesImportTaxeFonciere.IntituleAPayer, "Recalcul du module : montant à payer (total, ou 0 € sous le seuil de mise en recouvrement ; CGI art. 1657, 2)", resultat.MontantAPayer, lu["montant-a-payer"].Valeur, informatif: false);
        var frais = Comparer(TextesImportTaxeFonciere.IntituleFrais, "Recalcul du module : total des frais de gestion (CGI art. 1641)", resultat.TotalFrais, lu["frais-de-gestion"].Valeur, informatif: true);
        if (impot.Etat == EtatControle.Ecart)
        {
            _reserves[CodeTotal] = TextesImportTaxeFonciere.MotifEcartRecalcul;
            impot = Completer(impot, copie);
        }

        if (aPayer.Etat == EtatControle.Ecart)
        {
            _reserves[CodeAPayer] = TextesImportTaxeFonciere.MotifEcartRecalcul;
            aPayer = Completer(aPayer, copie);
        }

        // Le revenu net proposé a servi au recalcul : le comparatif le dit (phrase fixe), car il dépend de la case cochée à l'ouverture.
        return proposeRetenu ? [AvecNote(impot), AvecNote(aPayer), AvecNote(frais)] : [impot, aPayer, frais];
    }

    private static LigneControle AvecNote(LigneControle c) => c with { Resultat = c.Resultat + " ; " + TextesImportTaxeFonciere.NoteRevenuNetPropose };

    private static LigneControle[] NonEvaluables(string diagnostic) =>
    [
        Controle(TextesImportTaxeFonciere.IntituleImpot, "Recalcul du module : total de l'avis", EtatControle.NonEvaluable, diagnostic, diagnostic, [], informatif: false),
        Controle(TextesImportTaxeFonciere.IntituleAPayer, "Recalcul du module : montant à payer", EtatControle.NonEvaluable, diagnostic, diagnostic, [], informatif: false),
        Controle(TextesImportTaxeFonciere.IntituleFrais, "Recalcul du module : total des frais de gestion", EtatControle.NonEvaluable, diagnostic, diagnostic, [], informatif: true),
    ];

    private static LigneControle Comparer(string intitule, string libelle, decimal recalcul, decimal? lu, bool informatif)
    {
        if (lu is not { } valeurLue)
        {
            var phrase = TextesRelecture.PhraseNonVerifiable(1);
            return Controle(intitule, libelle, EtatControle.NonEvaluable, phrase, "non évaluable : le montant n'a pas été lu sur l'avis", [Texte("Recalcul du module", recalcul)], informatif);
        }

        var ecart = Math.Abs(recalcul - valeurLue);
        var termes = new[] { Texte("Recalcul du module", recalcul), Texte("Lu sur l'avis", valeurLue) };
        var corps = $"recalcul du module {Formats.Euros(recalcul)} ; lu sur l'avis {Formats.Euros(valeurLue)}";
        return ecart == 0m
            ? Controle(intitule, libelle, EtatControle.Reussi, TextesRelecture.PhraseReussi, "réussi : " + corps, termes, informatif)
            : Controle(intitule, libelle, EtatControle.Ecart, TextesRelecture.PhraseEcart(LigneRelecture.TexteNombre(ecart)), "en écart : " + corps + $" ; écart de {Formats.Euros(ecart)}", termes, informatif);
    }

    /// <summary>Ajoute au détail d'un écart les écarts du module et sa lecture alternative de V132 (le module la donne à titre d'information : rien n'est tranché).</summary>
    private static LigneControle Completer(LigneControle c, ModuleTaxeFonciere copie)
    {
        var supplements = new List<string>();
        if (copie.MessagesEcart.Count > 0)
        {
            supplements.Add("Écarts du recalcul : " + string.Join(" ; ", copie.MessagesEcart) + ".");
        }

        if (copie.MessageArrondi.Length > 0)
        {
            supplements.Add(copie.MessageArrondi);
        }

        return supplements.Count == 0 ? c : c with { Resultat = c.Resultat + " " + string.Join(" ", supplements) };
    }

    private static string Texte(string nom, decimal valeur) => nom + " : " + Formats.Euros(valeur);

    private static LigneControle Controle(string intitule, string libelle, EtatControle etat, string diagnostic, string resultat, IReadOnlyList<string> termes, bool informatif) =>
        new(libelle, resultat, termes, intitule, (informatif ? TextesRelecture.PrefixeInformatif : string.Empty) + intitule + " : " + diagnostic, etat);
}
