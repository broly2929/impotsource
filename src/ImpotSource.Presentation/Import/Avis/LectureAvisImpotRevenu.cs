using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Avis;

/// <summary>
/// Adaptateur de lecture de l'avis d'impôt sur le revenu (J39, étape 1, passe A ; D58) : applique le moteur de lecture commun au descripteur <c>avis-impot-revenu-…</c> (identité, millésime, revenu fiscal de référence), puis la
/// lecture libre de trois sections de la page de synthèse (déficits par année d'origine, plafond d'épargne retraite par déclarant, taux imprimés) et les règles propres à l'avis. <b>Ne branche aucun module</b> ; ne compare jamais l'impôt
/// au recalcul ; le taux de prélèvement à la source n'est pas imprimé sur l'avis. J54 (étape 2a) : avec les paramètres du millésime, un avis des revenus du millésime propose aussi des cases du « Détail des revenus » (page 2) et de la situation,
/// toujours non cochées (voir <c>LectureAvisImpotRevenu.Detail.cs</c>). Aucune règle fiscale : les montants lus ne servent qu'à des contrôles de cohérence affichés.
/// <para>
/// <b>Millésimes</b> : un seul descripteur publié (revenus 2025). Un avis des revenus précédents (2024, refusé par le moteur : année lue différente) est relu avec le <b>même descripteur dont le millésime est décalé d'un an en
/// mémoire</b> (<see cref="DescripteurPrecedent"/>) : la mise en page est une seule, et le refus de millésime du moteur reste celui de tous les autres descripteurs. Seuls les reports de l'avis 2024 sont applicables.
/// </para>
/// </summary>
internal static partial class LectureAvisImpotRevenu
{
    private const string PrefixeId = "avis-impot-revenu-";

    /// <summary>Case 5GA : première année d'origine des déficits reportables de la déclaration des revenus 2025 (dix ans avant l'année des revenus, comme <c>Catalogue</c> ; V177).</summary>
    private const int PremiereAnneeCinqGa = 2015;

    private static readonly string[] CodesDeficits = ["5GA", "5GB", "5GC", "5GD", "5GE", "5GF", "5GG", "5GH", "5GI", "5GJ"];

    private static readonly (string Colonne, string Code, int Numero)[] Declarants = [("declarant1", "6PS", 1), ("declarant2", "6PT", 2)];

    /// <summary>Postes que cet adaptateur attend du descripteur d'un avis (garde du registre, comme celle de l'avis de taxe foncière).</summary>
    internal static IReadOnlyList<string> PostesAttendus { get; } = ["rfr"];

    /// <summary>Sections que l'adaptateur lit librement ; une section absente du descripteur donne un bloc « non trouvé », jamais une exception.</summary>
    internal static IReadOnlyList<string> SectionsAttendues { get; } = ["deficits", "plafond", "autres"];

    /// <summary>Tableaux que l'adaptateur lit librement : le plafond à deux colonnes, puis son repli à une colonne (foyer d'un seul déclarant dont l'avis n'imprime pas l'en-tête de la seconde colonne).</summary>
    internal static IReadOnlyList<string> TableauxAttendus { get; } = ["plafond", "plafond-seul"];

    private const string MotifReserve = "mise en page constatée sur un avis des revenus 2025 seulement, correspondance non confirmée : à vérifier";

    /// <summary>
    /// Réserve des deux taux (J39b, V179) : l'ordre « moyen puis marginal » et les libellés « Taux moyen d'imposition » / « Taux marginal d'imposition » sont ceux copiés par Broly (le mot du milieu est masqué dans le PDF : seul le
    /// repère « Taux … d'imposition » identifie une ligne de taux, le mot masqué n'est jamais deviné) ; aucune source officielle ; la définition du taux moyen diffère entre la FAQ et l'avis.
    /// </summary>
    private const string MotifOrdreDesTaux =
        "libellés copiés par Broly, non sourcés officiellement ; définition du taux moyen contradictoire entre FAQ et avis : jamais comparé ni saisi : à vérifier";

    private const string RappelFixe = "L'impôt et les taux ne sont jamais saisis ; le taux de prélèvement à la source n'est pas imprimé sur l'avis.";

    /// <summary>Vrai si tous les descripteurs sont ceux d'un avis d'impôt sur le revenu (module IR, identifiant « avis-impot-revenu-… ») : seuls ceux-là passent par cet adaptateur.</summary>
    internal static bool Concerne(IReadOnlyList<DescripteurDocument> descripteurs) =>
        descripteurs.Count > 0 && descripteurs.All(d => d.Module == ModuleCible.Ir && d.Id.StartsWith(PrefixeId, StringComparison.Ordinal));

    internal static ResultatAvisImpotRevenu Lire(ExtractionMots extraction) =>
        Lire(extraction, [.. RegistreDescripteurs.Tous().Where(d => Concerne([d]))]);

    internal static ResultatAvisImpotRevenu Lire(ExtractionMots extraction, IReadOnlyList<DescripteurDocument> descripteurs) => Lire(extraction, descripteurs, null);

    internal static ResultatAvisImpotRevenu Lire(ExtractionMots extraction, IReadOnlyList<DescripteurDocument> descripteurs, ParametresLectureAvis? parametres)
    {
        ArgumentNullException.ThrowIfNull(extraction);
        ArgumentNullException.ThrowIfNull(descripteurs);
        if (descripteurs.Count == 0)
        {
            return ResultatAvisImpotRevenu.Refus(MotifImport.DocumentNonReconnu, "Aucun descripteur d'avis d'impôt sur le revenu n'est disponible : aucun nombre n'a été lu.", null);
        }

        // Un seul descripteur d'avis est publié (avis-impot-revenu-2026) : le plus récent est le principal. Si un second est publié, revoir ce choix (le décalage d'un an est calculé sur lui seul).
        var principal = descripteurs.MaxBy(d => d.Millesime.AnneeLue)!;
        var lecture = MoteurLecture.Lire(extraction, [principal]);
        var nature = NatureAvisImpotRevenu.Millesime;
        if (!lecture.EstReconnu && lecture.Motif == MotifImport.MillesimeDifferent && lecture.AnneeLue == principal.Millesime.AnneeLue - 1)
        {
            lecture = MoteurLecture.Lire(extraction, [DescripteurPrecedent(principal)]);
            nature = NatureAvisImpotRevenu.MillesimePrecedent;
        }

        return lecture.EstReconnu
            ? Adapter(extraction, lecture.Document!, nature, parametres)
            : ResultatAvisImpotRevenu.Refus(lecture.Motif!.Value, MessageDeRefus(lecture, principal.Millesime.AnneeRevenus), lecture.AnneeLue);
    }

    /// <summary>
    /// Lecture d'un avis pour l'import de document (aiguillage de <c>DocumentFoyer</c>) : le document de relecture (voir <see cref="DocumentRelecture"/>), ou le refus avec la phrase de l'avis. Le résultat de l'adaptateur
    /// (contrôles, rappels, nature) reste retrouvable depuis le document par <see cref="ResultatDe"/>.
    /// </summary>
    internal static ResultatLecture LireDocument(ExtractionMots extraction, IReadOnlyList<DescripteurDocument> descripteurs, ParametresLectureAvis? parametres = null)
    {
        var r = Lire(extraction, descripteurs, parametres);
        if (!r.EstReconnu)
        {
            return ResultatLecture.Refus(r.Motif!.Value, r.Message, r.AnneeLue);
        }

        var document = DocumentRelecture(r);
        Origines.Add(document, r);
        return ResultatLecture.Reussi(document);
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DocumentLu, ResultatAvisImpotRevenu> Origines = new();

    /// <summary>Résultat de l'adaptateur dont est issu un document de relecture (contrôles, rappels, nature) ; nul si le document ne vient pas de <see cref="LireDocument"/>.</summary>
    internal static ResultatAvisImpotRevenu? ResultatDe(DocumentLu document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return Origines.TryGetValue(document, out var r) ? r : null;
    }

    /// <summary>
    /// Document de l'écran de relecture : une valeur lue par valeur typée de l'avis (déficits, plafonds, taux, revenu fiscal de référence), avec le niveau et le motif de l'adaptateur ; le champ cible est la case de la déclaration
    /// (« 5GD », « 6PS ») ou la clé provisoire du module Taxe foncière, nul pour un contrôle seul. Le descripteur publié n'est pas modifié : l'écran en reçoit une copie dont les postes sont ceux des valeurs lues et dont le titre
    /// nomme la déclaration et l'année des revenus de l'avis.
    /// </summary>
    private static DocumentLu DocumentRelecture(ResultatAvisImpotRevenu r)
    {
        var publie = r.Document!.Descripteur;
        var regle = publie.Postes[0].Regle;
        // Une année d'origine en double donne deux valeurs identiques (« ambigu », mêmes candidats) : l'écran n'en montre qu'une (un poste, une ligne).
        var uniques = r.Valeurs.GroupBy(v => v.PosteId, StringComparer.Ordinal).Select(g => g.First()).ToList();
        var postes = uniques.Select(v => new PosteAttendu(v.PosteId, v.ControleSeul ? null : v.Cle, v.Libelle, [], regle)).ToList();
        var titre = $"Avis d'impôt sur le revenu {(r.AnneeRevenus + 1).ToString(CultureInfo.InvariantCulture)} (revenus {r.AnneeRevenus.ToString(CultureInfo.InvariantCulture)})";
        var valeurs = uniques.Select(v => new ValeurLue(
            v.PosteId,
            v.ControleSeul ? null : v.Cle,
            v.Valeur,
            v.Page > 0 ? v.Libelle : string.Empty,
            v.Page,
            v.Niveau switch { NiveauValeurAvis.Lu => NiveauConfiance.Lu, NiveauValeurAvis.AVerifier => NiveauConfiance.AVerifier, _ => NiveauConfiance.NonTrouveOuAmbigu },
            v.Motif,
            v.Candidats,
            v.Vide,
            v.TexteLu,
            v.MotifNonProposee,
            v.TexteProposee)).ToList();
        return new DocumentLu(publie with { Titre = titre, Postes = postes }, r.AnneeRevenus, valeurs, []);
    }

    /// <summary>Le descripteur de l'avis dont le millésime est décalé d'un an (revenus précédents) : même mise en page, même identité, millésime et année lue moins un.</summary>
    internal static DescripteurDocument DescripteurPrecedent(DescripteurDocument d) =>
        d with { Millesime = d.Millesime with { AnneeRevenus = d.Millesime.AnneeRevenus - 1, AnneeLue = d.Millesime.AnneeLue - 1 } };

    private static string MessageDeRefus(ResultatLecture lecture, int anneeRevenus)
    {
        var admises = $"seuls les avis des revenus {anneeRevenus.ToString(CultureInfo.InvariantCulture)} (avis du millésime) et des revenus {(anneeRevenus - 1).ToString(CultureInfo.InvariantCulture)} (reports seulement) sont acceptés, aucun nombre n'a été lu.";
        return lecture.Motif switch
        {
            MotifImport.DocumentNonReconnu or MotifImport.RepereIdentiteManquant => "Ce document n'est pas un avis d'impôt sur le revenu : aucun nombre n'a été lu.",
            MotifImport.MillesimeDifferent when lecture.AnneeLue is { } lue => $"Cet avis est celui des revenus {lue.ToString(CultureInfo.InvariantCulture)} : {admises}",
            MotifImport.MillesimeDifferent => $"L'année de cet avis est illisible : {admises}",
            _ => lecture.Message,
        };
    }

    // --- Adaptation --------------------------------------------------------------------------------------------------------------------------

    private static ResultatAvisImpotRevenu Adapter(ExtractionMots extraction, DocumentLu document, NatureAvisImpotRevenu nature, ParametresLectureAvis? parametres)
    {
        var descripteur = document.Descripteur;
        var anneeAvis = document.Millesime;
        var contexte = new Contexte(nature, anneeAvis);
        var valeurs = new List<ValeurAvis>();
        var controles = new List<ControleAvis>();
        var rappels = new List<string> { RappelFixe };

        valeurs.Add(Rfr(document, contexte));
        Deficits(Section(extraction, descripteur, "deficits"), contexte, valeurs, controles, rappels);
        Plafonds(extraction, descripteur, contexte, valeurs, controles);
        Taux(Section(extraction, descripteur, "autres"), contexte, valeurs);
        PartsEtEntiers(Section(extraction, descripteur, "situation"), contexte, valeurs);
        ImpotNetEtImpotDu(Section(extraction, descripteur, "detail"), Section(extraction, descripteur, "recapitulatif"), contexte, valeurs, controles);
        if (!contexte.Precedent && parametres is not null)
        {
            // J54 (D73 partie 2) : cases proposées non cochées ; l'avis des revenus précédents n'en propose aucune (ses revenus ne sont pas ceux du millésime).
            DetailDesRevenus(Section(extraction, descripteur, "detail"), parametres, valeurs, controles, rappels);
            SituationEtEnfants(Section(extraction, descripteur, "situation"), parametres, valeurs);
            rappels.Add(RappelNaissance);
        }

        rappels.Add(RappelPartsEtImpot);
        if (nature == NatureAvisImpotRevenu.Millesime)
        {
            rappels.Add($"Les déficits et le plafond d'épargne retraite imprimés sur cet avis concernent la déclaration des revenus {contexte.Declaration.ToString(CultureInfo.InvariantCulture)} : ils sont montrés, jamais saisis.");
        }
        else
        {
            // J54, passe b : phrase fixe en tête de la relecture (années tirées du millésime : revenus de l'avis, revenus de la déclaration, année de l'avis du millésime).
            rappels.Insert(0, $"Cet avis porte sur les revenus {anneeAvis.ToString(CultureInfo.InvariantCulture)} : seuls les reports (déficits des locations meublées, plafond d'épargne retraite) sont repris. Pour remplir vos revenus {contexte.Declaration.ToString(CultureInfo.InvariantCulture)}, importez la déclaration ou l'avis {(contexte.Declaration + 1).ToString(CultureInfo.InvariantCulture)}.");
        }

        return ResultatAvisImpotRevenu.Reussi(anneeAvis, nature, valeurs, controles, rappels, document);
    }

    private sealed record Contexte(NatureAvisImpotRevenu Nature, int AnneeAvis)
    {
        /// <summary>Année des revenus de la déclaration que visent les reports imprimés sur l'avis (année de l'avis + 1).</summary>
        internal int Declaration => AnneeAvis + 1;

        internal string MotifHorsMillesime => $"concerne la déclaration des revenus {Declaration.ToString(CultureInfo.InvariantCulture)}, hors du millésime de l'application";

        internal string MotifRevenusPrecedents => $"revenus {AnneeAvis.ToString(CultureInfo.InvariantCulture)} : ne sont pas ceux des revenus {Declaration.ToString(CultureInfo.InvariantCulture)}";

        internal bool Precedent => Nature == NatureAvisImpotRevenu.MillesimePrecedent;
    }

    /// <summary>Section du descripteur lue librement ; absente du descripteur, elle est inutilisable (jamais une exception).</summary>
    private static SectionLue Section(ExtractionMots extraction, DescripteurDocument d, string section) =>
        d.Sections.Any(s => s.Id == section) ? MoteurLecture.LireSection(extraction.Mots, d, section) : new SectionLue("section absente du descripteur", []);

    private static string Motifs(params string?[] motifs) => string.Join(" ; ", motifs.Where(m => !string.IsNullOrEmpty(m)).Distinct(StringComparer.Ordinal));

    /// <summary>Met la valeur « à vérifier » avec le motif ajouté ; sans effet sur une valeur absente (rien n'est rehaussé ni abaissé sans valeur).</summary>
    private static ValeurAvis Abaisser(ValeurAvis v, string motif) =>
        v.Valeur is null ? v : v with { Niveau = NiveauValeurAvis.AVerifier, Motif = Motifs(v.Motif, motif) };

    // --- Revenu fiscal de référence ----------------------------------------------------------------------------------------------------------

    private static ValeurAvis Rfr(DocumentLu document, Contexte c)
    {
        var lue = document.Valeurs.FirstOrDefault(v => v.PosteId == "rfr");
        var niveau = lue is null ? NiveauValeurAvis.NonTrouve : lue.Confiance switch
        {
            NiveauConfiance.Lu => NiveauValeurAvis.Lu,
            NiveauConfiance.AVerifier => NiveauValeurAvis.AVerifier,
            _ when lue.Candidats.Count > 0 || (lue.Motif?.StartsWith("ambigu", StringComparison.Ordinal) ?? false) => NiveauValeurAvis.Ambigu,
            _ => NiveauValeurAvis.NonTrouve,
        };
        var rfr = new ValeurAvis(
            "rfr",
            c.Precedent ? "controle.rfr" : "tf.situation.rfr",
            "Revenu fiscal de référence",
            lue?.Valeur,
            niveau,
            lue is null ? "poste absent du descripteur" : lue.Motif,
            lue?.Page ?? 0,
            lue?.Candidats ?? [],
            lue?.Vide ?? false,
            c.Precedent,
            lue?.TexteLu);
        return c.Precedent ? rfr with { Motif = Motifs(rfr.Motif, c.MotifRevenusPrecedents) } : rfr;
    }

    // --- Déficits ----------------------------------------------------------------------------------------------------------------------------

    private sealed record LigneDeficit(int Annee, decimal? Valeur, string? TexteLu, IReadOnlyList<decimal> Candidats, string? Motif, int Page);

    /// <summary>Quatre chiffres (ponctuation finale tolérée) : l'année d'un jeton, nulle sinon.</summary>
    private static int? Annee(string jeton)
    {
        var t = Normalisation.SansPonctuationFinale(jeton);
        return t.Length == 4 && t.All(char.IsAsciiDigit) ? int.Parse(t, NumberStyles.None, CultureInfo.InvariantCulture) : null;
    }

    private static void Deficits(SectionLue section, Contexte c, List<ValeurAvis> valeurs, List<ControleAvis> controles, List<string> rappels)
    {
        if (section.Erreur is not null)
        {
            rappels.Add("Le bloc des déficits de l'avis n'a pas été trouvé (" + section.Erreur + ") : aucun déficit n'est lu ni deviné ; saisissez-les à la main si l'avis en porte.");
            return;
        }

        var lignes = new List<LigneDeficit>();
        foreach (var l in section.Lignes)
        {
            if (l.Jetons.Count == 0 || l.Jetons[0] != "deficits")
            {
                continue;
            }

            var i = IndexDe(l.Jetons, "de", "l'annee");
            if (i < 0 || i + 2 >= l.Jetons.Count || Annee(l.Jetons[i + 2]) is not { } annee)
            {
                continue;
            }

            var apres = l.Nombres.Where(n => n.Debut > i + 2).ToList();
            var lisibles = apres.Where(n => n.Lisible).Select(n => n.Valeur).Distinct().ToList();
            lignes.Add(apres.Count switch
            {
                0 => new LigneDeficit(annee, null, null, [], "aucun montant à droite du libellé", l.Page),
                1 when apres[0].Lisible => new LigneDeficit(annee, apres[0].Valeur, apres[0].Texte, [], null, l.Page),
                1 => new LigneDeficit(annee, null, null, [], "valeur illisible", l.Page),
                _ => new LigneDeficit(annee, null, null, lisibles, "ambigu : plusieurs montants à droite du libellé", l.Page),
            });
        }

        if (lignes.Count == 0)
        {
            return;
        }

        var (enteteTrouve, enteteOk, detailEntete) = EnTeteDesDeficits(section, c);
        controles.Add(new ControleAvis("entete-deficits", $"L'en-tête des déficits désigne la déclaration des revenus {c.Declaration.ToString(CultureInfo.InvariantCulture)}", enteteTrouve, enteteOk, detailEntete));
        var motifEntete = enteteOk ? null : $"l'en-tête « en AAAA à … en AAAA » du bloc des déficits ne désigne pas la déclaration des revenus {c.Declaration.ToString(CultureInfo.InvariantCulture)} ({detailEntete}) : à vérifier";

        foreach (var ligne in lignes)
        {
            var doublon = lignes.Count(x => x.Annee == ligne.Annee) > 1;
            var v = doublon
                ? DeficitAmbigu(ligne, lignes.Where(x => x.Annee == ligne.Annee).Select(x => x.Valeur).OfType<decimal>().Distinct().ToList())
                : Deficit(ligne);
            var applicable = Applicabilite(v, ligne.Annee, c);
            if (c.Precedent && !enteteOk && !applicable.ControleSeul)
            {
                // Échec fermé (avis des revenus précédents) : sans en-tête qui désigne la déclaration visée, aucune case 5G n'est visée.
                applicable = applicable with { Cle = "controle." + applicable.PosteId, ControleSeul = true, Motif = Motifs(applicable.Motif, "en-tête des déficits non confirmé : aucune case 5G visée") };
            }

            valeurs.Add(motifEntete is null ? applicable : Abaisser(applicable, motifEntete));
        }
    }

    private static ValeurAvis Deficit(LigneDeficit l) => new(
        "deficit-" + l.Annee.ToString(CultureInfo.InvariantCulture),
        string.Empty,
        "Déficit de l'année " + l.Annee.ToString(CultureInfo.InvariantCulture),
        l.Valeur,
        l.Valeur is null ? (l.Candidats.Count > 0 ? NiveauValeurAvis.Ambigu : NiveauValeurAvis.NonTrouve) : NiveauValeurAvis.Lu,
        l.Motif,
        l.Page,
        l.Candidats,
        false,
        false,
        l.TexteLu);

    private static ValeurAvis DeficitAmbigu(LigneDeficit l, IReadOnlyList<decimal> candidats) => Deficit(l) with
    {
        Valeur = null,
        TexteLu = null,
        Niveau = NiveauValeurAvis.Ambigu,
        Candidats = candidats,
        Motif = $"ambigu : l'année d'origine {l.Annee.ToString(CultureInfo.InvariantCulture)} figure sur plusieurs lignes du bloc des déficits",
    };

    /// <summary>Case visée ou motif de non-applicabilité d'un déficit, selon la nature de l'avis (D58 décisions 2 et 3).</summary>
    private static ValeurAvis Applicabilite(ValeurAvis v, int annee, Contexte c)
    {
        if (!c.Precedent)
        {
            return v with { Cle = "controle." + v.PosteId, ControleSeul = true, Motif = Motifs(v.Motif, c.MotifHorsMillesime) };
        }

        var derniere = PremiereAnneeCinqGa + CodesDeficits.Length - 1;
        if (annee < PremiereAnneeCinqGa)
        {
            return v with { Cle = "controle." + v.PosteId, ControleSeul = true, Motif = Motifs(v.Motif, "année antérieure à 2015 : hors des cases 5GA à 5GJ") };
        }

        if (annee > derniere)
        {
            return v with { Cle = "controle." + v.PosteId, ControleSeul = true, Motif = Motifs(v.Motif, $"année d'origine postérieure aux revenus {c.AnneeAvis.ToString(CultureInfo.InvariantCulture)} de l'avis : hors millésime") };
        }

        return Abaisser(v with { Cle = CodesDeficits[annee - PremiereAnneeCinqGa] }, MotifReserve);
    }

    /// <summary>Ligne d'en-tête « en AAAA à … en AAAA » : sa première année est celle des revenus de la déclaration visée ; exactement une ligne attendue.</summary>
    private static (bool Trouve, bool Ok, string Detail) EnTeteDesDeficits(SectionLue section, Contexte c)
    {
        var annees = section.Lignes.Where(l => l.Jetons.Count > 1 && l.Jetons[0] == "en" && Annee(l.Jetons[1]) is not null).Select(l => Annee(l.Jetons[1])!.Value).ToList();
        if (annees.Count != 1)
        {
            return (false, false, annees.Count == 0 ? "en-tête non trouvé" : "plusieurs en-têtes");
        }

        return (true, annees[0] == c.Declaration, $"première année lue {annees[0].ToString(CultureInfo.InvariantCulture)}, attendue {c.Declaration.ToString(CultureInfo.InvariantCulture)}");
    }

    private static int IndexDe(IReadOnlyList<string> jetons, params string[] cible)
    {
        for (var i = 0; i + cible.Length <= jetons.Count; i++)
        {
            var egal = true;
            for (var t = 0; t < cible.Length && egal; t++)
            {
                egal = string.Equals(Normalisation.SansPonctuationFinale(jetons[i + t]), cible[t], StringComparison.Ordinal);
            }

            if (egal)
            {
                return i;
            }
        }

        return -1;
    }

    // --- Plafond d'épargne retraite ----------------------------------------------------------------------------------------------------------

    private static void Plafonds(ExtractionMots extraction, DescripteurDocument d, Contexte c, List<ValeurAvis> valeurs, List<ControleAvis> controles)
    {
        var (section, seul) = SectionPlafond(extraction, d);
        var cotisations = Lignes(section, "plafond", "pour", "les", "cotisations");
        var total = Lignes(section, "plafond", "total", "de");
        var non = section.Lignes.Where(l => l.Libelle.Count >= 2 && l.Libelle[0] == "plafond" && l.Libelle[1] == "non").ToList();
        var sur = section.Lignes.Where(l => l.Libelle.Count > 0 && l.Libelle[0] == "plafond" && IndexDe(l.Libelle, "sur", "les", "revenus", "de") > 0).ToList();

        var anneeAttendue = c.Declaration;
        var anneeOk = true;
        if (section.Erreur is null && cotisations.Count == 1)
        {
            var annee = AnneeDesCotisations(cotisations[0]);
            anneeOk = annee == anneeAttendue;
            controles.Add(new ControleAvis(
                "annee-cotisations",
                $"L'année des cotisations du plafond est celle de la déclaration des revenus {anneeAttendue.ToString(CultureInfo.InvariantCulture)}",
                annee is not null,
                anneeOk,
                annee is null ? "année des cotisations non trouvée" : $"année lue {annee.Value.ToString(CultureInfo.InvariantCulture)}, attendue {anneeAttendue.ToString(CultureInfo.InvariantCulture)}"));
        }

        foreach (var (colonne, code, numero) in Declarants)
        {
            var id = "plafond-declarant-" + numero.ToString(CultureInfo.InvariantCulture);
            var libelle = $"Plafond d'épargne retraite (déclarant {numero.ToString(CultureInfo.InvariantCulture)})";
            ValeurAvis Absent(string motif, bool vide = false) => new(id, "controle." + id, libelle, null, NiveauValeurAvis.NonTrouve, motif, 0, [], vide, true);

            if (section.Erreur is not null)
            {
                valeurs.Add(Absent("bloc du plafond non lu : " + section.Erreur));
                continue;
            }

            // Échec fermé assumé : la garde porte sur toute la section (et non sur les seules lignes du plafond) ; un montant hors colonne ailleurs dans la section suffit à refuser le repli à une colonne,
            // faute de pouvoir distinguer une seconde colonne non repérée d'un montant étranger : mieux vaut ne rien proposer que proposer 6PS sur une lecture douteuse (V181).
            if (seul && section.Lignes.Any(l => l.HorsColonnes > 0))
            {
                valeurs.Add(Absent("seconde colonne non repérée alors que des montants y figurent"));
                continue;
            }

            if (seul && numero == 2)
            {
                valeurs.Add(Absent("seconde colonne absente de l'avis : un seul déclarant lu", vide: true));
                continue;
            }

            if (cotisations.Count != 1)
            {
                valeurs.Add(Absent(cotisations.Count == 0 ? "ligne « Plafond pour les cotisations » non trouvée" : "ambigu : plusieurs lignes « Plafond pour les cotisations »"));
                continue;
            }

            var ligne = cotisations[0];
            var cellule = ligne.Cellules[colonne];
            var servie = !cellule.Vide || new[] { total, non, sur }.SelectMany(x => x).Any(l => !l.Cellules[colonne].Vide);
            if (!servie)
            {
                valeurs.Add(Absent("colonne sans montant sur l'avis : aucun montant imprimé", vide: true));
                continue;
            }

            // Cas « la ligne = seule » volontairement refusé : sans aucun autre montant de la colonne (total, plafonds non utilisés, plafond sur les revenus), le montant de la ligne « = » ne peut être ni recoupé ni distingué
            // d'un chiffre parasite (constaté : un « 2 » isolé) ; il n'est jamais retenu, même sur un avis des revenus 2025 (V176, V181).
            if (new[] { total, non, sur }.SelectMany(x => x).All(l => l.Cellules[colonne].Vide))
            {
                // Une seule case servie, la ligne « = » : sans aucun autre montant de la colonne, c'est peut-être un chiffre parasite, jamais retenu.
                valeurs.Add(Absent("montant isolé sur la ligne « = » sans aucun autre montant de la colonne : non retenu"));
                continue;
            }

            var v = ValeurDePlafond(id, libelle, cellule, ligne.Page, c, code);
            var terme = SommeDesTermes(non, sur, colonne);
            decimal? lue = cellule.Valeur;
            var evaluable = terme is not null && lue is not null;
            var reussi = evaluable && terme == lue;
            controles.Add(new ControleAvis(
                "somme-" + id,
                $"Plafonds non utilisés + plafond sur les revenus = plafond pour les cotisations (déclarant {numero.ToString(CultureInfo.InvariantCulture)})",
                evaluable,
                reussi,
                evaluable
                    ? $"somme lue {Formater(terme!.Value)} ; plafond pour les cotisations lu {Formater(lue!.Value)}"
                    : "non évaluable : un terme (trois plafonds non utilisés, plafond sur les revenus) ou la ligne « = » manque ou n'est pas lisible"));
            if (!reussi)
            {
                v = Abaisser(v, evaluable ? $"somme des plafonds non utilisés et du plafond sur les revenus ({Formater(terme!.Value)}) différente du plafond lu : à vérifier" : "contrôle arithmétique du plafond non évaluable : un terme manque : à vérifier");
            }

            if (!anneeOk && c.Precedent)
            {
                // Échec fermé (avis des revenus précédents) : année des cotisations différente ou introuvable, le plafond ne vise ni 6PS ni 6PT.
                v = v with { Cle = "controle." + id, ControleSeul = true, Motif = Motifs(v.Motif, $"année des cotisations lue différente de {anneeAttendue.ToString(CultureInfo.InvariantCulture)} / introuvable : non applicable") };
            }

            if (!anneeOk)
            {
                v = Abaisser(v, $"l'année des cotisations lue n'est pas {anneeAttendue.ToString(CultureInfo.InvariantCulture)} : à vérifier");
            }

            valeurs.Add(v);
            if (total.Count == 1 && total[0].Cellules[colonne].Valeur is { } t)
            {
                valeurs.Add(new ValeurAvis(
                    "plafond-total-declarant-" + numero.ToString(CultureInfo.InvariantCulture),
                    "controle.plafond-total-declarant-" + numero.ToString(CultureInfo.InvariantCulture),
                    $"Plafond total (déclarant {numero.ToString(CultureInfo.InvariantCulture)})",
                    t,
                    NiveauValeurAvis.Lu,
                    "plafond total imprimé : hors du contrôle arithmétique, montré seulement",
                    total[0].Page,
                    [],
                    false,
                    true,
                    total[0].Cellules[colonne].Texte));
            }
        }
    }

    private static ValeurAvis ValeurDePlafond(string id, string libelle, CelluleLibre cellule, int page, Contexte c, string code)
    {
        var niveau = cellule.Valeur is not null ? NiveauValeurAvis.Lu : cellule.Ambigue ? NiveauValeurAvis.Ambigu : NiveauValeurAvis.NonTrouve;
        var v = new ValeurAvis(id, "controle." + id, libelle, cellule.Valeur, niveau, cellule.Valeur is null ? cellule.Motif ?? "valeur illisible" : cellule.Motif, page, cellule.Candidats, cellule.Vide, true, cellule.Texte);
        return c.Precedent ? Abaisser(v with { Cle = code, ControleSeul = false }, MotifReserve) : v with { Motif = Motifs(v.Motif, c.MotifHorsMillesime) };
    }

    /// <summary>Somme des trois plafonds non utilisés et du plafond sur les revenus de la colonne ; nulle si une ligne ou une valeur manque.</summary>
    private static decimal? SommeDesTermes(List<LigneLibre> non, List<LigneLibre> sur, string colonne)
    {
        if (non.Count != 3 || sur.Count != 1)
        {
            return null;
        }

        var valeurs = non.Concat(sur).Select(l => l.Cellules[colonne].Valeur).ToList();
        return valeurs.Any(v => v is null) ? null : valeurs.Sum(v => v!.Value);
    }

    private static List<LigneLibre> Lignes(SectionLue section, params string[] debut) =>
        [.. section.Lignes.Where(l => l.Libelle.Count >= debut.Length && l.Libelle.Take(debut.Length).SequenceEqual(debut))];

    /// <summary>Année qui suit le dernier « en » du libellé « Plafond pour les cotisations … en AAAA » ; nulle si absente.</summary>
    private static int? AnneeDesCotisations(LigneLibre l)
    {
        for (var i = l.Libelle.Count - 2; i >= 0; i--)
        {
            if (l.Libelle[i] == "en" && Annee(l.Libelle[i + 1]) is { } a)
            {
                return a;
            }
        }

        return null;
    }

    private static (SectionLue Section, bool Seul) SectionPlafond(ExtractionMots extraction, DescripteurDocument d)
    {
        SectionLue Lire(string tableau) =>
            d.Sections.Any(s => s.Id == "plafond") && d.Tableaux.Any(t => t.Id == tableau) ? MoteurLecture.LireSection(extraction.Mots, d, "plafond", tableau) : new SectionLue("tableau absent du descripteur", []);

        var deux = Lire("plafond");
        // Un foyer d'un seul déclarant : l'avis peut ne pas imprimer l'en-tête de la seconde colonne ; seul ce cas passe au tableau à une colonne (jamais un en-tête ambigu).
        return deux.Erreur == "tableau illisible : en-tête de colonne introuvable" ? (Lire("plafond-seul"), true) : (deux, false);
    }

    // --- Taux imprimés -----------------------------------------------------------------------------------------------------------------------

    private static void Taux(SectionLue section, Contexte c, List<ValeurAvis> valeurs)
    {
        var lignes = section.Erreur is not null
            ? []
            : section.Lignes.Where(l => l.Jetons.Count > 0 && l.Jetons[0] == "taux" && IndexDe(l.Jetons, "d'imposition") > 0).ToList();
        var definitions = new[] { ("taux-moyen", "Taux moyen d'imposition (imprimé)"), ("taux-marginal", "Taux marginal d'imposition (imprimé)") };
        for (var k = 0; k < definitions.Length; k++)
        {
            var (id, libelle) = definitions[k];
            ValeurAvis Nv(decimal? valeur, NiveauValeurAvis niveau, string motif, int page, string? texte = null) =>
                new(id, "controle." + id, libelle, valeur, niveau, c.Precedent ? Motifs(motif, c.MotifRevenusPrecedents) : motif, page, [], false, true, texte);

            if (section.Erreur is not null)
            {
                valeurs.Add(Nv(null, NiveauValeurAvis.NonTrouve, "bloc « AUTRES » non lu : " + section.Erreur, 0));
            }
            else if (lignes.Count != 2)
            {
                valeurs.Add(Nv(null, lignes.Count == 0 ? NiveauValeurAvis.NonTrouve : NiveauValeurAvis.Ambigu, lignes.Count == 0 ? "ligne de taux non trouvée" : "ambigu : le nombre de lignes de taux n'est pas deux (ordre moyen puis marginal indéterminable)", 0));
            }
            else if (LireTaux(lignes[k]) is { } taux)
            {
                valeurs.Add(Nv(taux.Valeur, NiveauValeurAvis.AVerifier, MotifOrdreDesTaux, lignes[k].Page, taux.Texte));
            }
            else
            {
                valeurs.Add(Nv(null, NiveauValeurAvis.NonTrouve, "valeur illisible : aucun taux « N,N% » à droite du libellé", lignes[k].Page));
            }
        }
    }

    /// <summary>Premier « N,N% » après le libellé de la ligne : le signe % collé au nombre, ou jeton séparé. Les autres nombres de la ligne (années, explications) ne sont jamais lus.</summary>
    private static (decimal Valeur, string Texte)? LireTaux(LigneLibre l)
    {
        for (var i = IndexDe(l.Jetons, "d'imposition") + 1; i < l.Jetons.Count; i++)
        {
            var t = l.Jetons[i];
            if (t.EndsWith('%') && LectureMontant.TryLire(t[..^1], out var colle))
            {
                return (colle, t[..^1]);
            }

            if (i + 1 < l.Jetons.Count && l.Jetons[i + 1] == "%" && LectureMontant.TryLire(t, out var separe))
            {
                return (separe, t);
            }
        }

        return null;
    }

    /// <summary>Nombre affiché à la française (virgule), sans culture implicite.</summary>
    private static string Formater(decimal valeur) => valeur.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
}
