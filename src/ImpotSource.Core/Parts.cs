using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>Nature du plafond applicable à une majoration de parts (CGI art. 197 I-2).</summary>
public enum NaturePlafond
{
    /// <summary>Plafond par demi-part (1er alinéa).</summary>
    Generale,

    /// <summary>Parent isolé, case T (2e alinéa) : enfants et majoration T.</summary>
    ParentIsole,

    /// <summary>Case L (3e alinéa).</summary>
    CaseL,

    /// <summary>Invalidité ou ancien combattant (1er alinéa, avec réduction complémentaire du 4e alinéa).</summary>
    InvaliditeAncienCombattant,

    /// <summary>Part supplémentaire du veuf avec enfant (1er alinéa, avec réduction complémentaire du 5e alinéa).</summary>
    Veuf,
}

/// <summary>Majoration de parts avec la nature de plafond qui lui est applicable.</summary>
public sealed record Majoration(string Libelle, decimal Parts, NaturePlafond Nature, string Reference);

/// <summary>Nombre de parts, décomposition en parts de base et majorations, et trace.</summary>
public sealed record ResultatParts(
    decimal NombreParts, decimal PartsBase, IReadOnlyList<Majoration> Majorations, IReadOnlyList<LigneTrace> Trace);

/// <summary>Nombre de parts de quotient familial (CGI art. 194 et 195). Fonction pure.</summary>
public static class Parts
{
    private const string ReferenceRattache =
        "CGI art. 6-3, 194 et 196 ; BOFiP BOI-IR-LIQ-10-10-10-20-20140502 § 160 ; brochure pratique IR 2026, « Situation du foyer » p. 81 et 83 (05-situation_foyer_75a84.pdf), « Calcul de l'impôt » p. 369 et 380 (21-calcul_impot_369a382.pdf) ; simulateur officiel, cas R05 et R06 (J51)";

    private const string ReferenceCaseW =
        "CGI art. 195, 1 et 5 ; brochure pratique IR 2026, « Situation du foyer » p. 79 ; simulateur officiel, cas W1b, W2b, W4b (V221)";

    public static ResultatParts Calculer(SituationFoyer situation, ParametresQuotientFamilial parametres)
    {
        ArgumentNullException.ThrowIfNull(situation);
        ArgumentNullException.ThrowIfNull(parametres);

        var marie = situation.Situation == SituationFamiliale.Marie;
        var parametreBase = marie ? parametres.PartsMarieOuPacse : parametres.PartsCelibataireDivorceVeuf;
        var partsBase = parametreBase.Valeur;
        var rattaches = situation.EnfantsMajeursRattaches;
        var enfants = situation.EnfantsExclusifs + rattaches + situation.EnfantsResidenceAlternee;
        var natureEnfant = situation.CaseT ? NaturePlafond.ParentIsole : NaturePlafond.Generale;
        var coefRa = parametres.CoefficientResidenceAlternee;
        var majorations = new List<Majoration>();
        var neutralisationW = false;

        // Rang de chaque enfant : les enfants à charge exclusive d'abord, puis les enfants majeurs rattachés (case J : comme un enfant à charge, BOFiP
        // BOI-IR-LIQ-10-10-10-20-20140502 § 160 ; brochure IR 2026 SF p. 81, 83 ; simulateur, cas R05 et R06), puis ceux en résidence alternée (CGI art. 194 I).
        for (var rang = 1; rang <= enfants; rang++)
        {
            var parametreRang = rang <= 2 ? parametres.MajorationEnfantRang1Et2 : parametres.MajorationEnfantRang3EtPlus;
            if (rang <= situation.EnfantsExclusifs)
            {
                majorations.Add(new Majoration(
                    Texte($"Enfant à charge exclusive, rang {rang}"), parametreRang.Valeur, natureEnfant, parametreRang.Source.Reference));
            }
            else if (rang <= situation.EnfantsExclusifs + rattaches)
            {
                majorations.Add(new Majoration(
                    Texte($"Enfant majeur rattaché, rang {rang}"), parametreRang.Valeur, natureEnfant, parametreRang.Source.Reference + " ; " + ReferenceRattache));
            }
            else
            {
                majorations.Add(new Majoration(
                    Texte($"Enfant en résidence alternée, rang {rang}"), parametreRang.Valeur * coefRa.Valeur, natureEnfant,
                    parametreRang.Source.Reference + " ; " + coefRa.Source.Reference));
            }
        }

        var invalide = parametres.DemiPartEnfantInvalide;
        for (var i = 1; i <= situation.InvalidesExclusifs; i++)
        {
            majorations.Add(new Majoration(
                Texte($"Enfant invalide à charge exclusive, n° {i}"), invalide.Valeur, NaturePlafond.InvaliditeAncienCombattant, invalide.Source.Reference));
        }

        for (var i = 1; i <= situation.InvalidesResidenceAlternee; i++)
        {
            majorations.Add(new Majoration(
                Texte($"Enfant invalide en résidence alternée, n° {i}"), invalide.Valeur * coefRa.Valeur, NaturePlafond.InvaliditeAncienCombattant,
                invalide.Source.Reference + " ; " + coefRa.Source.Reference));
        }

        if (situation.Situation == SituationFamiliale.Veuf && enfants > 0)
        {
            var v = parametres.PartSupplementaireVeuf;
            majorations.Add(new Majoration("Part supplémentaire du veuf ayant un enfant à charge", v.Valeur, NaturePlafond.Veuf, v.Source.Reference));
        }

        if (situation.CaseT)
        {
            var seulEnResidenceAlternee = situation.EnfantsExclusifs == 0 && rattaches == 0 && situation.EnfantsResidenceAlternee == 1;
            var t = seulEnResidenceAlternee ? parametres.MajorationCaseTResidenceAlterneeSeule : parametres.MajorationCaseT;
            majorations.Add(new Majoration("Majoration du parent isolé (case T)", t.Valeur, NaturePlafond.ParentIsole, t.Source.Reference));
        }

        var demiPart195 = parametres.DemiPartArticle195;
        var decl = situation.ConditionDeclarant;
        var conj = situation.ConditionConjoint;
        if (marie)
        {
            // 195-3 (+0,5) et 195-4 (+1) : une demi-part par conjoint invalide.
            if (decl == ConditionPersonnelle.Invalidite)
            {
                majorations.Add(new Majoration(
                    "Invalidité du déclarant (art. 195-3 ou 195-4)", demiPart195.Valeur, NaturePlafond.InvaliditeAncienCombattant, demiPart195.Source.Reference));
            }

            if (conj == ConditionPersonnelle.Invalidite)
            {
                majorations.Add(new Majoration(
                    "Invalidité du conjoint (art. 195-3 ou 195-4)", demiPart195.Valeur, NaturePlafond.InvaliditeAncienCombattant, demiPart195.Source.Reference));
            }

            // 195-6 : une seule demi-part, non cumulable avec 195-3 et 195-4.
            var aucunInvalide = decl != ConditionPersonnelle.Invalidite && conj != ConditionPersonnelle.Invalidite;
            if (aucunInvalide && (decl == ConditionPersonnelle.AncienCombattant || conj == ConditionPersonnelle.AncienCombattant))
            {
                majorations.Add(new Majoration(
                    "Conjoint ancien combattant de plus de 74 ans (art. 195-6)", demiPart195.Valeur, NaturePlafond.InvaliditeAncienCombattant, demiPart195.Source.Reference));
            }
        }
        else if (decl == ConditionPersonnelle.AncienCombattant && enfants > 0)
        {
            // Art. 195-1 f : la demi-part est réservée aux personnes seules sans enfant à charge (F, H) ni rattaché (J) ; le foyer reste accepté, la case W est sans effet.
            // Un rattaché marié (case N) ne compte pas ici : le simulateur accorde la demi-part (V225, divergence avec le BOFiP § 420 consignée en D61).
            neutralisationW = true;
        }
        else if (decl != ConditionPersonnelle.Aucune)
        {
            // Rattaché N seul : demi-part accordée comme le simulateur (W3b), divergence BOFiP § 420 : V225, D61 amendement J52.
            // Une seule demi-part même si plusieurs cas sont réunis (art. 195-1) ; nature la plus favorable lorsque la case L est aussi cochée
            // (NON SOURCÉ : choix à confirmer au simulateur officiel en J8, voir D13).
            var libelle = decl == ConditionPersonnelle.Invalidite
                ? (enfants > 0 ? "Invalidité du déclarant ayant un enfant à charge (art. 195-5)" : "Invalidité du déclarant (art. 195-1 c, d, d bis)")
                : "Ancien combattant de plus de 74 ans (art. 195-1 f)";
            majorations.Add(new Majoration(libelle, demiPart195.Valeur, NaturePlafond.InvaliditeAncienCombattant, demiPart195.Source.Reference));
        }
        else if (situation.CaseL)
        {
            majorations.Add(new Majoration("Case L (art. 195-1 a, b, e)", demiPart195.Valeur, NaturePlafond.CaseL, demiPart195.Source.Reference));
        }

        var total = partsBase + majorations.Sum(m => m.Parts);
        var trace = new List<LigneTrace> { new("Parts de base", 0m, 0m, partsBase, parametreBase.Source.Reference) };
        trace.AddRange(majorations.Select(m => new LigneTrace(m.Libelle, 0m, 0m, m.Parts, m.Reference)));
        if (neutralisationW)
        {
            trace.Add(new LigneTrace(
                "Ancien combattant (art. 195-1 f) : demi-part non applicable avec un enfant à charge ou rattaché", 0m, 0m, 0m, ReferenceCaseW));
        }

        trace.Add(new LigneTrace(
            "Nombre de parts du foyer", 0m, 0m, total, parametreBase.Source.Reference + " ; " + demiPart195.Source.Reference));
        return new ResultatParts(total, partsBase, majorations, trace);
    }

    /// <summary>
    /// Moitié des parts d'un foyer (parts de base, majorations et total divisés par deux, natures de plafond conservées) : parts de chaque conjoint pour le
    /// taux individualisé du prélèvement à la source (CGI art. 204 M).
    /// </summary>
    public static ResultatParts Moitie(ResultatParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var majorations = parts.Majorations.Select(m => m with { Libelle = "Moitié — " + m.Libelle, Parts = m.Parts / 2m }).ToList();
        var partsBase = parts.PartsBase / 2m;
        var total = parts.NombreParts / 2m;
        var trace = new List<LigneTrace>
        {
            new("Moitié des parts du foyer (parts de base)", parts.PartsBase, 0m, partsBase, "CGI art. 204 M (LEGIARTI000048806572) : moitié du nombre de parts de quotient familial", CodesTrace.PartsMoitie),
        };
        trace.AddRange(majorations.Select(m => new LigneTrace(m.Libelle, 0m, 0m, m.Parts, m.Reference, CodesTrace.PartsMoitieMajoration)));
        trace.Add(new LigneTrace("Nombre de parts de chaque conjoint (moitié des parts du foyer)", parts.NombreParts, 0m, total, "CGI art. 204 M (LEGIARTI000048806572)", CodesTrace.PartsMoitieTotal));
        return new ResultatParts(total, partsBase, majorations, trace);
    }

    private static string Texte(FormattableString texte) => texte.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
