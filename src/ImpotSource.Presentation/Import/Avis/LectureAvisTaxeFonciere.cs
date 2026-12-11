using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Avis;

/// <summary>
/// Adaptateur de lecture de l'avis de taxe foncière (J38, étape 1, D57) : applique le moteur de lecture commun aux descripteurs du module Taxe foncière, puis les règles propres à l'avis (taxes spéciales, montant de
/// l'impôt et dégrèvements, contrôle base × taux) et rend des valeurs typées (clé du champ cible provisoire, niveau, motif, page). <b>Ne branche aucun module</b> (étape 2) et ne lit jamais le cadre des débiteurs ni
/// l'adresse du bien : seuls les libellés des postes du descripteur et les nombres du tableau sont lus. Aucune règle fiscale : les montants lus ne servent qu'à des contrôles de cohérence affichés, jamais enregistrés.
/// </summary>
internal static class LectureAvisTaxeFonciere
{
    /// <summary>Demi-unité de l'arrondi à l'euro de la cotisation (€) : la cotisation imprimée est l'arrondi à l'euro de base × taux exact (D57, ajouts J38b ; V175).</summary>
    internal const decimal DemiEuro = 0.5m;

    /// <summary>
    /// Tolérance (euros) du contrôle « cotisation ≈ base × taux » (D57, ajouts du 2026-12-08, J38b ; V163 amendé par V175) : 0,5 € + base × 0,5 × 10^(−d) / 100, où d est le nombre de décimales du taux <b>tel qu'imprimé</b>.
    /// 0,5 € : demi-unité de l'arrondi à l'euro de la cotisation ; base × 0,5 × 10^(−d) / 100 : effet de l'arrondi du taux affiché (demi-unité de sa dernière décimale, en points de pourcentage) sur base × taux / 100.
    /// La borne est atteignable : l'égalité réussit (≤).
    /// </summary>
    internal static decimal ToleranceBaseFoisTaux(decimal @base, int decimalesDuTaux) => DemiEuro + (Math.Abs(@base) * DemiEuro * DecimalePuissance(decimalesDuTaux) / 100m);

    /// <summary>10^(−d) en decimal, sans <c>Math.Pow</c> (jamais de double).</summary>
    private static decimal DecimalePuissance(int d)
    {
        var p = 1m;
        for (var i = 0; i < d; i++)
        {
            p /= 10m;
        }

        return p;
    }

    /// <summary>Nombre de décimales affichées dans le texte lu d'un nombre (chiffres après la dernière virgule ou le dernier point) ; nul si le texte est absent.</summary>
    internal static int? DecimalesAffichees(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return null;
        }

        var i = texte.LastIndexOfAny([',', '.']);
        if (i < 0)
        {
            return 0;
        }

        var n = 0;
        for (var k = i + 1; k < texte.Length && char.IsAsciiDigit(texte[k]); k++)
        {
            n++;
        }

        return n;
    }

    /// <summary>Colonnes de collectivités (dans l'ordre de l'avis), avec le libellé qui nomme la collectivité dans les phrases affichées.</summary>
    private static readonly (string Id, string Nom)[] Collectivites =
    [
        ("commune", "Commune"),
        ("syndicat", "Syndicat de communes"),
        ("intercommunalite", "Intercommunalité"),
        ("tse", "Taxes spéciales"),
        ("teom", "Ordures ménagères"),
        ("gemapi", "GEMAPI"),
    ];

    private static readonly string[] PostesDegrevement = ["degrevement-ecf", "degrevement-ja-etat", "degrevement-ja-collectivite"];

    /// <summary>
    /// Postes que cet adaptateur attend du descripteur d'un avis : lignes de dégrèvement, taux, base et cotisation de chaque collectivité, montant de l'impôt et montant à payer. L'adaptateur tolère un poste absent (D57 décision 4) ;
    /// cette liste permet à un test de garde de détecter qu'une version du descripteur en perd un (J39, étape 0.2).
    /// </summary>
    internal static IReadOnlyList<string> PostesAttendus { get; } =
        [.. PostesDegrevement, .. Collectivites.SelectMany(c => new[] { c.Id + "-taux", c.Id + "-base", c.Id + "-cotisation" }), "montant-impot", "montant-a-payer"];

    private const string MotifTse =
        "colonne « Taxes spéciales » : elle peut cumuler des taxes spéciales à frais de gestion différents ou la taxe additionnelle d'Île-de-France, ce que l'avis ne distingue pas ; à vérifier";

    private const string MotifMontantImpot = "nature du « Montant de votre impôt » non établie (avant ou après dégrèvements) : à vérifier";

    private const string RappelDegrevement =
        "Une ligne de dégrèvement de l'avis porte un montant ou n'est pas lisible : le montant de l'impôt et le montant à payer sont à vérifier sur l'avis avant tout rapprochement avec le recalcul.";

    private static readonly string[] RappelsFixes =
    [
        "Le revenu net de l'article 1388 n'est pas lu tel quel sur l'avis : il est proposé d'après les bases par colonne quand elles sont toutes égales, jamais deviné sinon ; la base d'une colonne peut en différer (exonération, abattement, plafonnement).",
        "Le total des frais de gestion n'est pas réparti : l'avis n'en donne qu'un total, le module en a quatre (par catégorie) ; saisissez les quatre frais à la main.",
        "La taxe additionnelle d'Île-de-France, la part incitative de la taxe d'enlèvement des ordures ménagères et les données de votre situation (date de naissance, revenu fiscal de référence, parts, situation, quote-part) ne sont pas importées.",
    ];

    /// <summary>
    /// Postes attendus d'un descripteur précis : tous ceux de <see cref="PostesAttendus"/>, sauf les lignes de dégrèvement pour un descripteur à grille sans intitulé (J53 : l'avis réel n'imprime aucun intitulé dans sa couche
    /// texte, ces lignes ne peuvent pas être lues ; l'adaptateur le dit par un rappel).
    /// </summary>
    internal static IReadOnlyList<string> PostesAttendusDe(DescripteurDocument descripteur) =>
        descripteur.Grilles.Count > 0 ? [.. PostesAttendus.Where(p => !PostesDegrevement.Contains(p, StringComparer.Ordinal))] : PostesAttendus;

    internal static ResultatAvisTaxeFonciere Lire(ExtractionMots extraction)
    {
        ArgumentNullException.ThrowIfNull(extraction);
        var descripteurs = RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.TaxeFonciere).ToList();
        var lecture = LireVersions(extraction, descripteurs);
        if (!lecture.EstReconnu)
        {
            return ResultatAvisTaxeFonciere.Refus(lecture.Motif!.Value, MessageDeRefus(lecture, AnneeAttendue(descripteurs)));
        }

        return Adapter(lecture.Document!);
    }

    /// <summary>
    /// Lecture d'un avis pour la relecture du module (J38, étape 2) : le moteur de lecture, puis les règles de l'avis. Reconnu : le <see cref="DocumentLu"/> porte les niveaux et motifs rétrogradés (taxes spéciales, montant de
    /// l'impôt, dégrèvements, base × taux), sans autre changement ; refusé : le motif du moteur et la phrase de l'avis (année lue et attendue, plusieurs biens, autre document).
    /// </summary>
    internal static ResultatLecture LireDocument(ExtractionMots extraction, IReadOnlyList<DescripteurDocument> descripteurs)
    {
        ArgumentNullException.ThrowIfNull(extraction);
        ArgumentNullException.ThrowIfNull(descripteurs);
        var lecture = LireVersions(extraction, descripteurs);
        return lecture.EstReconnu
            ? ResultatLecture.Reussi(Adapter(lecture.Document!).Document!)
            : ResultatLecture.Refus(lecture.Motif!.Value, MessageDeRefus(lecture, AnneeAttendue(descripteurs)), lecture.AnneeLue);
    }

    /// <summary>
    /// Lecture d'un avis par toutes les versions publiées de chaque descripteur (J53) : la version la plus récente d'abord (celle que le registre expose), puis les précédentes, de sorte qu'un avis à intitulés en texte
    /// (version 1) reste lisible à côté de l'avis sans intitulé (version 2). Les versions d'un même identifiant ne sont jamais en concurrence dans un même appel du moteur (le refus « plusieurs formats » ne vise que des
    /// documents différents). Aucune version ne reconnaît le document : le refus le plus informatif est rendu (millésime, plusieurs biens, glyphes illisibles…), sinon celui de la version la plus récente.
    /// </summary>
    private static ResultatLecture LireVersions(ExtractionMots extraction, IReadOnlyList<DescripteurDocument> descripteurs)
    {
        var parId = descripteurs
            .SelectMany(d => RegistreDescripteurs.ToutesLesVersions().Where(v => v.Id == d.Id && v.Version < d.Version).Prepend(d))
            .GroupBy(d => d.Id, StringComparer.Ordinal)
            .Select(g => g.OrderByDescending(d => d.Version).ToList())
            .ToList();
        ResultatLecture? retenu = null;
        for (var rang = 0; parId.Any(l => l.Count > rang); rang++)
        {
            var lecture = MoteurLecture.Lire(extraction, [.. parId.Where(l => l.Count > rang).Select(l => l[rang])]);
            if (lecture.EstReconnu)
            {
                return lecture;
            }

            if (retenu is null || Informatif(lecture.Motif) < Informatif(retenu.Motif))
            {
                retenu = lecture;
            }
        }

        return retenu!;
    }

    /// <summary>Rang d'un motif de refus (le plus petit est retenu) : un motif précis d'abord, puis « document non reconnu » (aucun repère), puis « repère manquant » (un repère d'un format vu par hasard dans un autre document).</summary>
    private static int Informatif(MotifImport? motif) => motif switch
    {
        MotifImport.DocumentNonReconnu => 1,
        MotifImport.RepereIdentiteManquant => 2,
        _ => 0,
    };

    /// <summary>Vrai si tous les descripteurs sont ceux d'un avis de taxe foncière (module Taxe foncière, identifiant « avis-taxe-fonciere-… ») : seuls ceux-là passent par cet adaptateur.</summary>
    internal static bool Concerne(IReadOnlyList<DescripteurDocument> descripteurs) =>
        descripteurs.Count > 0 && descripteurs.All(d => d.Module == ModuleCible.TaxeFonciere && d.Id.StartsWith("avis-taxe-fonciere-", StringComparison.Ordinal));

    private static string AnneeAttendue(IReadOnlyList<DescripteurDocument> descripteurs) => descripteurs.Max(d => d.Millesime.AnneeLue).ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Applique les règles de l'avis à un document lu : valeurs typées, contrôles (somme des cotisations, base × taux), rappels, et <see cref="ResultatAvisTaxeFonciere.Document"/> (le document lu dont les niveaux et motifs sont
    /// ceux des valeurs typées). Idempotent : adapter un document déjà adapté donne les mêmes valeurs, motifs, contrôles et rappels.
    /// </summary>
    internal static ResultatAvisTaxeFonciere Adapter(DocumentLu document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var valeurs = document.Valeurs.Select(v => Convertir(v, document.Descripteur)).ToList();
        var controles = document.Controles.Select(ControleDeSomme).ToList();
        var rappels = new List<string>(RappelsFixes);
        var parPosition = document.Descripteur.Grilles.Count > 0;
        rappels.AddRange(document.Rappels);

        foreach (var poste in new[] { "tse-taux", "tse-base", "tse-cotisation" })
        {
            Abaisser(valeurs, poste, MotifTse);
        }

        Abaisser(valeurs, "montant-impot", MotifMontantImpot);
        var degrevement = parPosition ? null : EtatDegrevement(valeurs);
        if (degrevement is not null)
        {
            Abaisser(valeurs, "montant-impot", degrevement);
            Abaisser(valeurs, "montant-a-payer", degrevement);
            rappels.Add(RappelDegrevement);
        }

        foreach (var (id, nom) in Collectivites)
        {
            if (ControleBaseTaux(valeurs, id, nom) is { } controle)
            {
                controles.Add(controle);
            }
        }

        if (parPosition)
        {
            rappels.Add(RappelLectureParPosition);
            controles.Add(ControleTotalDeLImpot(valeurs));
            Proposer(valeurs, controles);
        }

        var parPoste = valeurs.ToDictionary(v => v.PosteId, StringComparer.Ordinal);
        var adapte = document with { Valeurs = document.Valeurs.Select(v => Fusionner(v, parPoste[v.PosteId])).ToList() };
        return ResultatAvisTaxeFonciere.Reussi(document.Millesime, valeurs, controles, rappels, adapte);
    }

    /// <summary>
    /// Revenu net cadastral déduit des bases d'un avis adapté (J54, étape 3, D73 partie 3) ; nul si aucune colonne n'est servie. La lecture pure (<see cref="Lire"/>, <see cref="Adapter"/>, <see cref="LireDocument"/>) ne porte jamais ce poste : il n'est ajouté
    /// que pour la relecture, par la cible de l'import du module (<c>CibleImportTaxeFonciere</c>), de sorte que les valeurs lues, figées par le golden, restent celles du document.
    /// </summary>
    internal static ValeurAvis? DeduireRevenuNet(ResultatAvisTaxeFonciere avis) => DeduireRevenuNet([.. avis.Valeurs], [.. avis.Controles]);

    /// <summary>Identifiant du poste dérivé « revenu net cadastral » (J54, étape 3) : ajouté pour la relecture, absent de tout descripteur publié.</summary>
    internal const string PosteRevenuNet = "revenu-net-cadastral";

    /// <summary>Champ cible du poste dérivé : le revenu net cadastral du module Taxe foncière (art. 1388).</summary>
    internal const string CleRevenuNet = "tf.revenuNet";

    /// <summary>Libellé du poste dérivé dans la relecture.</summary>
    internal const string LibelleRevenuNet = "Revenu net cadastral (déduit des bases de l'avis)";

    private const string LibelleSourceRevenuNet = "Bases par colonne de l'avis";

    private const string MotifRevenuNetCoche =
        "Revenu net proposé : toutes les bases lues sur l'avis sont égales, y compris celle de la taxe d'enlèvement des ordures ménagères, établie d'après le revenu net (CGI art. 1522). Vérifiez-le sur l'avis.";

    private const string MotifRevenuNetNonCoche =
        "Valeur non cochée : les bases lues sont égales, mais aucune base de la taxe d'enlèvement des ordures ménagères ne permet de le confirmer ; un abattement ou une exonération partielle appliqué à toutes les colonnes donnerait aussi des bases égales. Vérifiez le revenu net cadastral puis cochez la valeur ou saisissez-la à la main.";

    private const string MotifRevenuNetControleEnEchec =
        "Valeur non cochée : le contrôle base × taux d'au moins une colonne n'est pas réussi, une base est peut-être mal lue. Vérifiez le revenu net cadastral sur l'avis puis cochez la valeur ou saisissez-la à la main.";

    private const string MotifRevenuNetBasesDifferentes =
        "Revenu net non proposé : les bases de l'avis ne sont pas toutes égales. Une exonération ou un abattement propre à une collectivité (construction nouvelle, délibération) réduit la base de sa colonne, et la base des ordures ménagères peut être plafonnée : aucune base ne peut être retenue sans deviner. Le revenu net cadastral est la moitié de la valeur locative cadastrale du bien (CGI art. 1388) : saisissez-le, ou utilisez « J'ai la valeur locative cadastrale ».";

    private const string MotifRevenuNetBasesNulles =
        "Revenu net non proposé : toutes les bases lues valent 0 (bien exonéré pour toutes les collectivités) ; le revenu net du bien ne se lit pas sur cet avis. Saisissez-le à la main.";

    private const string MotifRevenuNetBaseIllisible =
        "Revenu net non proposé : la base d'au moins une colonne de l'avis n'a pas pu être lue ; aucune base ne peut être retenue sans deviner. Le revenu net cadastral est la moitié de la valeur locative cadastrale du bien (CGI art. 1388) : saisissez-le, ou utilisez « J'ai la valeur locative cadastrale ».";

    /// <summary>Valeur lue du poste dérivé, telle que la relecture la montre (libellé de la source : les bases par colonne).</summary>
    internal static ValeurLue VersValeurLue(ValeurAvis v) => new(
        v.PosteId,
        v.Cle,
        v.Valeur,
        LibelleSourceRevenuNet,
        v.Page,
        v.Niveau == NiveauValeurAvis.AVerifier ? NiveauConfiance.AVerifier : NiveauConfiance.NonTrouveOuAmbigu,
        v.Motif,
        [],
        false,
        null,
        v.MotifNonProposee);

    /// <summary>
    /// Revenu net cadastral déduit des bases par colonne (J54, étape 3, D73 partie 3 ; fiche du verificateur-fiscal du 2026-12-10 : CGI art. 1388 et 1522, BOI-IF-AUT-90-10, V253). Seules les colonnes servies (une valeur lue sur le
    /// taux, la base ou la cotisation) comptent. Une base illisible dans une colonne servie, des bases différentes ou toutes nulles : rien n'est proposé, le motif le dit. Bases égales et positives : valeur proposée <b>cochée</b> si la
    /// base de la TEOM (établie d'après le revenu net, art. 1522) et celle d'au moins une autre colonne sont lues et si le contrôle base × taux de chaque colonne servie est réussi, <b>non cochée</b> sinon. Aucune colonne servie : aucune ligne.
    /// Un avis à plusieurs biens est refusé en amont par le moteur de lecture (<see cref="MotifImport.PlusieursBiens"/>) : cette règle ne voit jamais qu'un bien.
    /// </summary>
    private static ValeurAvis? DeduireRevenuNet(List<ValeurAvis> valeurs, List<ControleAvis> controles)
    {
        var servies = new List<(string Id, ValeurAvis Base)>();
        foreach (var (id, _) in Collectivites)
        {
            var colonne = new[] { "-taux", "-base", "-cotisation" }.Select(suffixe => valeurs.FirstOrDefault(v => v.PosteId == id + suffixe)).ToList();
            var @base = colonne[1];
            if (@base is null || colonne.All(v => v?.Valeur is null))
            {
                continue;
            }

            servies.Add((id, @base));
        }

        if (servies.Count == 0)
        {
            return null;
        }

        var page = servies.Select(c => c.Base.Page).FirstOrDefault(p => p > 0);

        ValeurAvis Sans(string motif) => new(PosteRevenuNet, CleRevenuNet, LibelleRevenuNet, null, NiveauValeurAvis.NonTrouve, motif, page, [], false, false);
        ValeurAvis Avec(decimal valeur, string motif, string? nonProposee) =>
            new(PosteRevenuNet, CleRevenuNet, LibelleRevenuNet, valeur, NiveauValeurAvis.AVerifier, motif, page, [], false, false, MotifNonProposee: nonProposee);

        if (servies.Any(c => c.Base.Valeur is not { } b || b < 0m))
        {
            return Sans(MotifRevenuNetBaseIllisible);
        }

        var bases = servies.Select(c => c.Base.Valeur!.Value).ToList();
        if (bases.All(b => b == 0m))
        {
            return Sans(MotifRevenuNetBasesNulles);
        }

        if (bases.Distinct().Count() > 1)
        {
            return Sans(MotifRevenuNetBasesDifferentes);
        }

        var revenuNet = bases[0];
        var avecTeom = servies.Any(c => c.Id == "teom");
        if (!avecTeom || servies.Count < 2)
        {
            return Avec(revenuNet, MotifRevenuNetNonCoche, MotifRevenuNetNonCoche);
        }

        var controlesReussis = servies.All(c => controles.FirstOrDefault(x => x.Id == "base-taux-" + c.Id) is { Evaluable: true, Reussi: true });
        return controlesReussis ? Avec(revenuNet, MotifRevenuNetCoche, null) : Avec(revenuNet, MotifRevenuNetControleEnEchec, MotifRevenuNetControleEnEchec);
    }

    /// <summary>Valeur lue dont le niveau et le motif sont ceux de la valeur typée ; une valeur sans valeur (non trouvée, ambiguë, colonne vide) n'est jamais rehaussée ni abaissée.</summary>
    private static ValeurLue Fusionner(ValeurLue lue, ValeurAvis avis) =>
        lue with { Confiance = avis.Niveau == NiveauValeurAvis.AVerifier && lue.Valeur is not null ? NiveauConfiance.AVerifier : lue.Confiance, Motif = avis.Motif, MotifNonProposee = avis.MotifNonProposee };

    private static string MessageDeRefus(ResultatLecture lecture, string attendue) => lecture.Motif switch
    {
        MotifImport.DocumentNonReconnu or MotifImport.RepereIdentiteManquant =>
            $"Ce document n'est pas un avis de taxe foncière {attendue} (propriétés bâties) : aucun nombre n'a été lu.",
        MotifImport.MillesimeDifferent when lecture.AnneeLue is { } lue =>
            $"Cet avis est de l'année {lue.ToString(CultureInfo.InvariantCulture)} : seul l'avis de taxe foncière {attendue} est accepté, aucun nombre n'a été lu.",
        MotifImport.MillesimeDifferent =>
            $"L'année de cet avis est illisible : seul l'avis de taxe foncière {attendue} est accepté, aucun nombre n'a été lu.",
        MotifImport.PlusieursBiens =>
            "Cet avis porte plusieurs biens : saisissez-les à la main dans le module Taxe foncière ; rien n'est réparti entre eux et aucun nombre n'a été importé.",
        _ => lecture.Message,
    };

    private static ValeurAvis Convertir(ValeurLue v, DescripteurDocument descripteur)
    {
        var niveau = v.Confiance switch
        {
            NiveauConfiance.Lu => NiveauValeurAvis.Lu,
            NiveauConfiance.AVerifier => NiveauValeurAvis.AVerifier,
            _ when v.Candidats.Count > 0 || (v.Motif?.StartsWith("ambigu", StringComparison.Ordinal) ?? false) => NiveauValeurAvis.Ambigu,
            _ => NiveauValeurAvis.NonTrouve,
        };
        var poste = descripteur.Postes.First(p => p.Id == v.PosteId);
        return new ValeurAvis(v.PosteId, v.ChampCible ?? "controle." + v.PosteId, poste.LibellePoste, v.Valeur, niveau, v.Motif, v.Page, v.Candidats, v.Vide, v.ChampCible is null, v.TexteLu, v.MotifNonProposee);
    }

    /// <summary>Met une valeur lue « à vérifier » avec le motif donné (ajouté aux motifs existants) ; sans effet sur une valeur absente.</summary>
    private static void Abaisser(List<ValeurAvis> valeurs, string poste, string motif)
    {
        var i = valeurs.FindIndex(v => v.PosteId == poste);
        if (i < 0 || valeurs[i].Valeur is null)
        {
            return;
        }

        var v = valeurs[i];
        valeurs[i] = v with
        {
            Niveau = NiveauValeurAvis.AVerifier,
            Motif = v.Motif is null ? motif : v.Motif.Contains(motif, StringComparison.Ordinal) ? v.Motif : v.Motif + " ; " + motif,
        };
    }

    /// <summary>Motif à porter sur le montant de l'impôt et le montant à payer si une ligne de dégrèvement porte un montant ou n'est pas lisible ; nul sinon (lignes vides ou à zéro).</summary>
    private static string? EtatDegrevement(List<ValeurAvis> valeurs)
    {
        var lignes = PostesDegrevement.Select(p => valeurs.FirstOrDefault(v => v.PosteId == p)).ToList();
        if (lignes.Any(l => l is null))
        {
            // D57 décision 4 : un poste de dégrèvement absent du descripteur est non lisible, jamais une exception.
            return "une ligne de dégrèvement est illisible ou absente : à vérifier";
        }

        if (lignes.Any(l => l!.Valeur is { } m && m != 0m))
        {
            return "une ligne de dégrèvement porte un montant : à vérifier";
        }

        return lignes.Any(l => l!.Valeur is null && !l.Vide) ? "une ligne de dégrèvement est illisible ou absente : à vérifier" : null;
    }

    private const string RappelLectureParPosition =
        "Cet avis n'imprime aucun intitulé de ligne ni de colonne dans son texte : chaque nombre est lu par sa position dans la grille, donc à vérifier sur l'avis ; les lignes de dégrèvement ne sont pas lues (si l'avis en porte, le montant de l'impôt peut différer de la somme des cotisations et des frais).";

    private const string NonCocheeColonneEchec = "Valeur non cochée : base × taux ne retrouve pas la cotisation de cette colonne. Vérifiez les trois nombres sur l'avis, puis cochez-les ou saisissez-les à la main.";

    private const string NonCocheeColonneNonEvaluable =
        "Valeur non cochée : le contrôle base × taux de cette colonne n'a pas pu être fait (un nombre manque ou est ambigu). Vérifiez les trois nombres sur l'avis, puis cochez-les ou saisissez-les à la main.";

    private const string NonCocheeSomme =
        "Valeur non cochée : la somme des cotisations ne retrouve pas le total des cotisations, ou n'a pas pu être calculée. Vérifiez les cotisations sur l'avis, puis cochez-les ou saisissez-les à la main.";

    private const string NonCocheeTotal =
        "Valeur non cochée : cotisations + frais de gestion ne retrouvent pas le montant de votre impôt, ou le calcul n'a pas pu être fait (dégrèvement, frais ou nombre mal lu ?). Vérifiez sur l'avis, puis cochez la valeur ou saisissez-la à la main.";

    private const string NonCocheeAPayer =
        "Valeur non cochée : le montant à payer diffère du montant de votre impôt, ou celui-ci n'est pas confirmé (acompte, dégrèvement ?). Vérifiez sur l'avis, puis cochez la valeur ou saisissez-la à la main.";

    /// <summary>
    /// Contrôle « cotisations + frais de gestion = montant de votre impôt » (J53, lecture par positions) : égalité stricte en euros, une colonne vide valant 0 ; non évaluable si un nombre manque ou est ambigu.
    /// </summary>
    private static ControleAvis ControleTotalDeLImpot(List<ValeurAvis> valeurs)
    {
        const string libelle = "Cotisations + frais de gestion = montant de votre impôt";
        var cotisations = Collectivites.Select(c => valeurs.FirstOrDefault(v => v.PosteId == c.Id + "-cotisation")).ToList();
        var frais = valeurs.FirstOrDefault(v => v.PosteId == "frais-de-gestion");
        var impot = valeurs.FirstOrDefault(v => v.PosteId == "montant-impot");
        if (frais?.Valeur is not { } f || impot?.Valeur is not { } i || cotisations.Any(c => c is null || (c.Valeur is null && !c.Vide)))
        {
            return new ControleAvis("total-impot", libelle, false, false, "non évaluable : une cotisation, les frais de gestion ou le montant de l'impôt n'a pas été lu");
        }

        var somme = cotisations.Sum(c => c!.Valeur ?? 0m) + f;
        return new ControleAvis("total-impot", libelle, true, somme == i, $"cotisations lues + frais {Formater(somme)} ; montant de votre impôt lu {Formater(i)}");
    }

    /// <summary>
    /// Ce qui est proposé par défaut (J53, charte C5/C7) pour un avis lu par positions : une valeur dont un contrôle de cohérence est en échec ou n'a pas pu être évalué est montrée mais <b>non cochée</b>, avec la raison et
    /// ce qu'il faut faire. Colonne : base × taux (taux, base, cotisation) ; somme des cotisations (cotisations) ; cotisations + frais = montant de l'impôt (montant de l'impôt) ; le montant à payer suit le montant de l'impôt.
    /// </summary>
    private static void Proposer(List<ValeurAvis> valeurs, List<ControleAvis> controles)
    {
        static bool Sain(ControleAvis? c) => c is { Evaluable: true, Reussi: true };
        foreach (var (id, _) in Collectivites)
        {
            var c = controles.FirstOrDefault(x => x.Id == "base-taux-" + id);
            if (c is not null && !Sain(c))
            {
                foreach (var poste in new[] { id + "-taux", id + "-base", id + "-cotisation" })
                {
                    NePasProposer(valeurs, poste, c.Evaluable ? NonCocheeColonneEchec : NonCocheeColonneNonEvaluable);
                }
            }
        }

        if (!Sain(controles.FirstOrDefault(x => x.Id == "somme-des-cotisations")))
        {
            foreach (var poste in Collectivites.Select(c => c.Id + "-cotisation").Append("total-cotisations"))
            {
                NePasProposer(valeurs, poste, NonCocheeSomme);
            }
        }

        if (!Sain(controles.FirstOrDefault(x => x.Id == "total-impot")))
        {
            NePasProposer(valeurs, "montant-impot", NonCocheeTotal);
        }

        var impot = valeurs.FirstOrDefault(v => v.PosteId == "montant-impot");
        var aPayer = valeurs.FirstOrDefault(v => v.PosteId == "montant-a-payer");
        if (aPayer?.Valeur is not null && (impot is not { Valeur: not null, MotifNonProposee: null } || impot.Valeur != aPayer.Valeur))
        {
            NePasProposer(valeurs, "montant-a-payer", NonCocheeAPayer);
        }
    }

    /// <summary>Valeur montrée mais jamais cochée par défaut (la raison s'ajoute aux motifs) ; sans effet sur une valeur absente.</summary>
    private static void NePasProposer(List<ValeurAvis> valeurs, string poste, string motif)
    {
        var i = valeurs.FindIndex(v => v.PosteId == poste);
        if (i < 0 || valeurs[i].Valeur is null || valeurs[i].MotifNonProposee is not null)
        {
            return;
        }

        var v = valeurs[i];
        valeurs[i] = v with { Niveau = NiveauValeurAvis.AVerifier, MotifNonProposee = motif, Motif = v.Motif is null ? motif : v.Motif + " ; " + motif };
    }

    private static ControleAvis ControleDeSomme(ResultatControle c) => new(
        c.Id,
        "Somme des cotisations des collectivités = total des cotisations",
        c.Evaluable,
        c.Reussi,
        c.Evaluable
            ? $"somme des cotisations lues {Formater(c.SommeTermes!.Value)} ; total des cotisations lu {Formater(c.Total.Valeur!.Value)}"
            : "non évaluable : le total ou une cotisation n'a pas été lu");

    /// <summary>
    /// Contrôle « cotisation ≈ base × taux » d'une collectivité (tolérance <see cref="ToleranceBaseFoisTaux"/>, déduite de la précision du taux imprimé) ; nul si aucune des trois valeurs n'est servie (colonne vide ou tableau non lu). Une colonne servie dont l'une des trois valeurs manque est
    /// non évaluable : les valeurs lues passent « à vérifier ». Un échec met les trois valeurs « à vérifier ».
    /// </summary>
    private static ControleAvis? ControleBaseTaux(List<ValeurAvis> valeurs, string colonne, string nom)
    {
        var taux = valeurs.FirstOrDefault(v => v.PosteId == colonne + "-taux");
        var @base = valeurs.FirstOrDefault(v => v.PosteId == colonne + "-base");
        var cotisation = valeurs.FirstOrDefault(v => v.PosteId == colonne + "-cotisation");
        // Colonne absente du descripteur : rien à contrôler (jamais une exception).
        if (taux is null || @base is null || cotisation is null)
        {
            return null;
        }

        // Aucune des trois valeurs servie (colonne vide, ou tableau non lu) : rien à contrôler, aucun contrôle « non évaluable » n'est émis.
        if (taux.Valeur is null && @base.Valeur is null && cotisation.Valeur is null)
        {
            return null;
        }

        var libelle = $"Cotisation = base × taux, à la précision du taux imprimé près : {nom}";
        var id = "base-taux-" + colonne;
        if (taux.Valeur is not { } t || @base.Valeur is not { } b || cotisation.Valeur is not { } c)
        {
            foreach (var poste in new[] { taux, @base, cotisation })
            {
                Abaisser(valeurs, poste.PosteId, "contrôle base × taux non évaluable : l'une des trois valeurs (taux, base, cotisation) manque");
            }

            return new ControleAvis(id, libelle, false, false, "non évaluable : taux, base ou cotisation non lu");
        }

        // Les trois valeurs sont lues, mais le texte imprimé du taux n'a pas été conservé : sa précision (donc la tolérance) est inconnue.
        if (DecimalesAffichees(taux.TexteLu) is not { } d)
        {
            foreach (var poste in new[] { taux, @base, cotisation })
            {
                Abaisser(valeurs, poste.PosteId, "contrôle base × taux non évaluable : le texte imprimé du taux n'a pas été conservé, sa précision est inconnue");
            }

            return new ControleAvis(id, libelle, false, false, "non évaluable : le texte imprimé du taux n'a pas été conservé, sa précision est inconnue");
        }

        var attendu = Math.Round(b * t / 100m, 2, MidpointRounding.AwayFromZero);
        var ecart = Math.Abs(c - (b * t / 100m));
        var tolerance = ToleranceBaseFoisTaux(b, d);
        var reussi = ecart <= tolerance;
        if (!reussi)
        {
            foreach (var poste in new[] { taux, @base, cotisation })
            {
                Abaisser(valeurs, poste.PosteId, $"base × taux ne retrouve pas la cotisation (attendu {Formater(attendu)} €, lu {Formater(c)} €) : à vérifier");
            }
        }

        return new ControleAvis(id, libelle, true, reussi, $"base {Formater(b)} × taux {Formater(t)} % = {Formater(attendu)} ; cotisation lue {Formater(c)} ; écart {Formater(Math.Round(ecart, 2, MidpointRounding.AwayFromZero))} € (tolérance {Formater(Math.Round(tolerance, 2, MidpointRounding.AwayFromZero))} €, taux à {d.ToString(CultureInfo.InvariantCulture)} décimale(s))");
    }

    /// <summary>Nombre affiché à la française (virgule), sans culture implicite.</summary>
    private static string Formater(decimal valeur) => valeur.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
}
