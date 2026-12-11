using System.Globalization;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Liasse fiscale 2033 <b>fictive</b> générée en mémoire (J37, étape 2a) : pages « 2033-B » (compte de résultat simplifié) et « 2033-C » (immobilisations et amortissements) à la mise en page constatée
/// sur l'empreinte anonymisée (libellé et date de clôture sur deux lignes, codes « dont » avant le code de ligne, codes et montants alternés, cases vides à « 0 »), plus des pages de bilan de cabinet
/// (<see cref="Bilan"/>). <b>Tous les montants sont inventés</b> (foyer fictif du guide G4) ; aucun PDF n'est versionné ; aucun texte copié d'un document réel (libellés officiels du formulaire seulement).
/// </summary>
internal sealed class LiasseFictive
{
    internal const string IdDescripteur = "liasse-2033-2026";

    /// <summary>Montants imprimés de la 2033-B par code de ligne ; texte vide : la ligne ne porte que son code (case vide).</summary>
    internal Dictionary<int, string> B { get; } = new()
    {
        [210] = string.Empty, [214] = string.Empty, [218] = "7 200", [222] = string.Empty, [224] = string.Empty, [226] = string.Empty, [230] = string.Empty,
        [232] = "7 200",
        [234] = string.Empty, [236] = string.Empty, [238] = string.Empty, [240] = string.Empty, [242] = "920", [244] = "700", [250] = string.Empty, [252] = string.Empty,
        [254] = "1 440", [256] = string.Empty, [262] = string.Empty,
        [264] = "3 060", [270] = "4 140",
        [280] = string.Empty, [290] = string.Empty, [294] = "900", [300] = string.Empty, [306] = string.Empty,
        [310] = "3 240",
    };

    /// <summary>Montants imprimés de la 2033-C par code de case (quatre colonnes par ligne, chacune avec son code) ; les cases vides portent « 0 ».</summary>
    internal Dictionary<int, string> C { get; } = CasesC();

    /// <summary>Millésime : édition du formulaire (derrière « 2033-B-SD » et « 2033-C-SD »), et date de clôture (sous « N clos le »).</summary>
    internal string EditionB { get; set; } = "2026";

    internal string EditionC { get; set; } = "2026";

    internal string Cloture { get; set; } = "31/12/2025";

    /// <summary>Codes non imprimés (code absent de sa ligne).</summary>
    internal HashSet<int> CodesAbsents { get; } = [];

    /// <summary>Code imprimé à la place d'un autre (code de ligne → texte imprimé).</summary>
    internal Dictionary<int, string> CodesRemplaces { get; } = [];

    /// <summary>Libellé imprimé à la place de celui du formulaire (code de ligne de la 2033-B → libellé) : pour éprouver une variante d'impression.</summary>
    internal Dictionary<int, string> LibellesRemplaces { get; } = [];

    /// <summary>Quand vrai, un faux montant « dont » est imprimé entre le code « dont » et le code de ligne (le code « dont » ne doit jamais être pris pour le montant).</summary>
    internal bool MontantsDont { get; set; }

    /// <summary>Éléments supplémentaires de la 2033-B (par exemple un montant égaré entre deux lignes).</summary>
    internal List<(double X, double Y, string Texte)> Parasites { get; } = [];

    internal sealed record Ligne(string Libelle, double X, int? CodeDont, int Code);

    private static readonly Ligne[] LignesB =
    [
        new("Ventes de marchandises", 46, 209, 210),
        new("Production vendue biens", 46, 215, 214),
        new("Production vendue services", 46, 217, 218),
        new("Production stockée", 46, null, 222),
        new("Production immobilisée", 46, null, 224),
        new("Subventions d'exploitation reçues", 46, null, 226),
        new("Autres produits", 46, null, 230),
        new("Total des produits d'exploitation hors TVA (I)", 240, null, 232),
        new("Achats de marchandises", 46, null, 234),
        new("Variation de stock (marchandises)", 46, null, 236),
        new("Achats de matières premières et autres approvisionnements", 46, null, 238),
        new("Variation de stock (matières premières et approvisionnements)", 46, null, 240),
        new("Autres charges externes", 46, null, 242),
        new("Impôts, taxes et versements assimilés", 46, 243, 244),
        new("Rémunérations du personnel", 46, null, 250),
        new("Cotisations sociales", 46, null, 252),
        new("Dotations aux amortissements", 46, 255, 254),
        new("Dotations aux dépréciations", 46, null, 256),
        new("Autres charges", 46, 260, 262),
        new("Total des charges d'exploitation (II)", 240, null, 264),
        new("1 - Résultat d'exploitation (I - II)", 46, null, 270),
        new("Produits financiers", 46, null, 280),
        new("Produits exceptionnels", 46, null, 290),
        new("Charges financières", 46, null, 294),
        new("Charges exceptionnelles", 46, null, 300),
        new("Impôt sur les bénéfices", 46, null, 306),
        new("2 - Bénéfice ou perte : produits (I + III + IV) - charges (II + V + VI + VII)", 46, null, 310),
    ];

    /// <summary>Lignes de la 2033-C : libellé, ordonnée, code de la première colonne (les trois suivantes sont à +2 pour le cadre I, voir <see cref="CodesDeLigneC"/>).</summary>
    internal sealed record LigneC(string Libelle, double Y, double XLibelle, int[] Codes);

    private static readonly LigneC[] CadreI =
    [
        new("Terrains", 687, 46, [420, 422, 424, 426]),
        new("Constructions", 672.5, 46, [430, 432, 434, 436]),
        new("Installations techniques", 658, 46, [440, 442, 444, 446]),
        new("Installations générales, aménagements divers", 643.5, 46, [450, 452, 454, 456]),
        new("Matériel de transport", 629, 46, [460, 462, 464, 466]),
        new("Autres immobilisations corporelles", 614.5, 46, [470, 472, 474, 476]),
        new("Immobilisations financières", 600, 46, [480, 482, 484, 486]),
        new("TOTAL", 585, 180, [490, 492, 494, 496]),
    ];

    private static readonly LigneC[] CadreII =
    [
        new("Fonds commercial", 543, 46, [495, 497, 498, 499]),
        new("Autres immobilisations incorporelles", 531.75, 46, [500, 502, 504, 506]),
        new("Terrains", 520.5, 46, [510, 512, 514, 516]),
        new("Constructions", 509.25, 46, [520, 522, 524, 526]),
        new("Installations techniques", 498, 46, [530, 532, 534, 536]),
        new("Installations générales, aménagements divers", 486.75, 46, [540, 542, 544, 546]),
        new("Matériel de transport", 475.5, 46, [550, 552, 554, 556]),
        new("Autres immobilisations corporelles", 464.25, 46, [560, 562, 564, 566]),
        new("TOTAL", 453, 235, [570, 572, 574, 576]),
    ];

    private static Dictionary<int, string> CasesC()
    {
        var cases = new Dictionary<int, string>();
        foreach (var l in CadreI.Concat(CadreII))
        {
            foreach (var c in l.Codes)
            {
                cases[c] = "0";
            }
        }

        // Foyer fictif G4 : terrain 18 000 et construction 72 000 (cadre I), cumul d'amortissement 3 960 en début d'exercice, dotation 1 440 (cadre II).
        cases[420] = "18 000"; cases[426] = "18 000";
        cases[430] = "72 000"; cases[436] = "72 000";
        cases[490] = "90 000"; cases[496] = "90 000";
        cases[520] = "3 960"; cases[522] = "1 440"; cases[526] = "5 400";
        cases[570] = "3 960"; cases[572] = "1 440"; cases[576] = "5 400";
        return cases;
    }

    // --- Pages ------------------------------------------------------------------------------------------------------------------------------------

    private static double Largeur(string texte) => texte.Sum(c => c switch { ' ' or ',' => 2.502, '-' => 2.997, _ => 5.004 });

    private static (double X, double Y, string Texte) Montant(double xDroite, double y, string texte) => (xDroite - Largeur(texte), y, texte);

    private string CodeImprime(int code) => CodesRemplaces.TryGetValue(code, out var autre) ? autre : code.ToString(CultureInfo.InvariantCulture);

    /// <summary>Éléments (x, y, texte) de la page 2033-B.</summary>
    internal List<(double X, double Y, string Texte)> PageB()
    {
        var p = new List<(double X, double Y, string Texte)>
        {
            (473, 795, "DGFiP N° 2033-B-SD " + EditionB),
            (154, 787, "2."),
            (176, 787, "COMPTE DE RÉSULTAT SIMPLIFIÉ DE L'EXERCICE (en liste)"),
            (46, 764, "Désignation de l'entreprise"),
            (46, 749, "A - RÉSULTAT COMPTABLE"),
            (514, 753, "N clos le"),
            (509, 746, Cloture),
            (539, 15, "20 / 33"),
        };
        var y = 735.0;
        foreach (var l in LignesB)
        {
            p.Add((l.X, y, LibellesRemplaces.GetValueOrDefault(l.Code, l.Libelle)));
            if (l.Code == 244)
            {
                p.Add((297, y, "(dont taxe pro., CFE)"));
            }

            if (l.Code == 254)
            {
                p.Add((169, y, "dont amortissement du fonds commercial"));
            }

            if (l.CodeDont is { } dont && !CodesAbsents.Contains(dont))
            {
                p.Add((416, y, dont.ToString(CultureInfo.InvariantCulture)));
                if (MontantsDont)
                {
                    p.Add((445, y, "5 555"));
                }
            }

            if (!CodesAbsents.Contains(l.Code))
            {
                p.Add((486, y, CodeImprime(l.Code)));
            }

            if (B.TryGetValue(l.Code, out var montant) && montant.Length > 0)
            {
                p.Add(Montant(560, y, montant));
            }

            y -= 11;
        }

        p.AddRange(Parasites);

        // Cadre « B - RÉSULTAT FISCAL » (non lu) : une ligne au même libellé que « Dotations aux amortissements » mais à un autre code (piège).
        p.Add((46, y - 5, "B - RÉSULTAT FISCAL"));
        p.Add((46, y - 16, "Dotations aux amortissements excédentaires"));
        p.Add((486, y - 16, "312"));
        p.Add(Montant(560, y - 16, "450"));
        return p;
    }

    /// <summary>Éléments de la page 2033-C.</summary>
    internal List<(double X, double Y, string Texte)> PageC()
    {
        var p = new List<(double X, double Y, string Texte)>
        {
            (473, 795, "DGFiP N° 2033-C-SD " + EditionC),
            (128, 778, "3."),
            (151, 778, "IMMOBILISATIONS – AMORTISSEMENTS – PLUS-VALUES – MOINS-VALUES"),
            (51, 730, "I"),
            (67, 730, "IMMOBILISATIONS"),
            (221, 723, "Valeur brute des"), (303, 723, "Augmentations"), (379, 723, "Diminutions"), (435, 723, "Valeur brute des"), (509, 723, "Réévaluation"),
            (221, 716, "immoBILISATIONS en"), (435, 716, "immobilisations à la"),
            (221, 709, "début de l'exercice"), (435, 709, "fin de l'exercice"),
            (102, 708, "ACTIF IMMOBILISÉ"),
            (50, 571, "II"),
            (67, 571, "AMORTISSEMENTS"),
            (268, 571, "Amortissements"), (345, 571, "Augmentations :"), (411, 571, "Diminutions :"), (486, 571, "Amortissements"),
            (268, 564, "au début de l'exercice"), (345, 564, "dotations de l'exercice"), (411, 564, "afférents aux éléments sortis"), (486, 564, "à la fin de l'exercice"),
            (102, 558, "IMMOBILISATIONS AMORTISSABLES"),
            (539, 15, "22 / 33"),
        };
        double[] codesX = [221, 293, 364, 436];
        double[] droitesX = [290, 351, 423, 494];
        foreach (var l in CadreI)
        {
            AjouterLigne(p, l, codesX, droitesX);
            p.Add((545, l.Y, "0"));
        }

        double[] codesX2 = [272, 344, 415, 487];
        double[] droitesX2 = [331, 402, 474, 545];
        foreach (var l in CadreII)
        {
            AjouterLigne(p, l, codesX2, droitesX2);
        }

        // Cadre III (non lu) : mêmes libellés, autres codes (piège) ; ne doit jamais être pris pour le cadre II.
        p.Add((50, 430, "III"));
        p.Add((67, 430, "PLUS-VALUES ET MOINS-VALUES"));
        p.Add((46, 418, "Terrains"));
        p.Add((300, 418, "640"));
        p.Add(Montant(360, 418, "12 345"));
        return p;
    }

    private void AjouterLigne(List<(double X, double Y, string Texte)> p, LigneC l, double[] codesX, double[] droitesX)
    {
        p.Add((l.XLibelle, l.Y, l.Libelle));
        for (var i = 0; i < 4; i++)
        {
            var code = l.Codes[i];
            if (!CodesAbsents.Contains(code))
            {
                p.Add((codesX[i], l.Y, CodeImprime(code)));
            }

            p.Add(Montant(droitesX[i], l.Y, C[code]));
        }
    }

    /// <summary>La liasse seule : deux pages (2033-B puis 2033-C).</summary>
    internal byte[] Pdf() => PdfDeTest.PositionneWinAnsi([.. PageB()], [.. PageC()]);

    /// <summary>
    /// La liasse dont les <b>nombres</b> (codes de ligne et montants) sont écrits avec une police sans table ToUnicode (D55), libellés et dates en police lisible ; les séparateurs de milliers sont retirés
    /// (l'espace de la police fictive est aussi large qu'un chiffre : au-delà de l'écart admis entre groupes d'un même nombre).
    /// </summary>
    internal byte[] PdfChiffresSansUnicode(NomsDeGlyphes noms)
    {
        static bool EstNombre(string t) => t.Length > 0 && t.All(c => char.IsAsciiDigit(c) || c is ' ' or ',' or '-');
        var elements = new List<PdfPoliceSansUnicode.Element>();
        foreach (var (page, contenu) in new[] { (1, PageB()), (2, PageC()) })
        {
            elements.AddRange(contenu.Select(e => new PdfPoliceSansUnicode.Element(e.X, e.Y, EstNombre(e.Texte) ? e.Texte.Replace(" ", string.Empty, StringComparison.Ordinal) : e.Texte, EstNombre(e.Texte), page)));
        }

        return PdfPoliceSansUnicode.Type0(noms, 1, [.. elements]);
    }

    // --- Bilan de cabinet -------------------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Bilan de cabinet fictif de 33 pages : pages 1 à 18 propres au cabinet (libellés lisibles, montants dans une police <b>sans correspondance Unicode et sans nom de glyphe</b>), page 19 le bilan simplifié (2033-A),
    /// page 20 la 2033-B, page 21 le détail des réintégrations, page 22 la 2033-C, page 23 la 2033-D (mêmes libellés « Terrains » et « Constructions », cadre d'amortissements dérogatoires, autres codes), pages 24 à 29 autres tableaux,
    /// page 31 la 2031, page 32 la 2031 bis, page 33 presque vide. <paramref name="sansLiasse"/> : les pages 20 et 22 sont remplacées par des pages du cabinet (bilan sans liasse).
    /// </summary>
    internal byte[] Bilan(bool sansLiasse = false, NomsDeGlyphes noms = NomsDeGlyphes.Absents)
    {
        var elements = new List<PdfPoliceSansUnicode.Element>();

        void Texte(int page, double x, double y, string texte) => elements.Add(new PdfPoliceSansUnicode.Element(x, y, texte, false, page));
        void Chiffres(int page, double x, double y, string montant) => elements.Add(new PdfPoliceSansUnicode.Element(x, y, montant, true, page));
        void Liasse(int page, List<(double X, double Y, string Texte)> contenu) => elements.AddRange(contenu.Select(e => new PdfPoliceSansUnicode.Element(e.X, e.Y, e.Texte, false, page)));

        for (var page = 1; page <= 18; page++)
        {
            Texte(page, 60, 780, "Dossier du cabinet - page " + (page == 1 ? "de garde" : "de travail"));
            Texte(page, 60, 760, "Terrains");
            Chiffres(page, 300, 760, "18 000,00");
            Texte(page, 60, 746, "Dotations aux amortissements");
            Chiffres(page, 300, 746, "9 999,00");
            Texte(page, 60, 732, "Résultat");
            Chiffres(page, 300, 732, "3 240,00");
        }

        Texte(19, 200, 790, "BILAN SIMPLIFIÉ");
        Texte(19, 46, 700, "Immobilisations corporelles");
        Texte(19, 400, 700, "90 000");
        Texte(19, 46, 688, "Résultat de l'exercice");
        Texte(19, 400, 688, "3 240");
        Texte(19, 46, 676, "TOTAL I");
        Texte(19, 400, 676, "95 000");
        if (sansLiasse)
        {
            Texte(20, 60, 780, "Compte de résultat du cabinet");
            Texte(20, 60, 760, "Dotations aux amortissements");
            Chiffres(20, 300, 760, "1 440,00");
        }
        else
        {
            Liasse(20, PageB());
        }

        Texte(21, 200, 790, "DÉTAIL DES RÉINTÉGRATIONS");
        Texte(21, 46, 700, "Résultat Meublé");
        Texte(21, 400, 700, "4 140");
        if (sansLiasse)
        {
            Texte(22, 60, 780, "Tableau des immobilisations du cabinet");
            Texte(22, 60, 760, "Terrains");
            Chiffres(22, 300, 760, "18 000,00");
        }
        else
        {
            Liasse(22, PageC());
        }

        Texte(23, 473, 795, "DGFiP N° 2033-D-SD 2026");
        Texte(23, 128, 778, "4. RELEVÉ DES PROVISIONS ET AMORTISSEMENTS DÉROGATOIRES");
        Texte(23, 46, 700, "B - AMORTISSEMENTS DÉROGATOIRES");
        Texte(23, 46, 688, "Terrains");
        Texte(23, 300, 688, "710");
        Texte(23, 340, 688, "11 111");
        Texte(23, 46, 676, "Constructions");
        Texte(23, 300, 676, "720");
        Texte(23, 340, 676, "22 222");
        foreach (var page in new[] { 24, 25, 26, 27, 28, 29 })
        {
            Texte(page, 60, 780, "Autre tableau de la liasse - page " + page.ToString(CultureInfo.InvariantCulture));
            Texte(page, 60, 760, "Dotations aux amortissements");
            Texte(page, 300, 760, "7 777");
        }

        Texte(30, 200, 780, "ATTESTATION");
        Texte(31, 200, 790, "IMPÔT SUR LE REVENU");
        Texte(31, 46, 700, "Bénéfices non commerciaux");
        Texte(31, 46, 688, "Résultat fiscal");
        Texte(31, 400, 688, "3 240");
        Texte(32, 200, 790, "Locations meublées non professionnelles");
        Texte(32, 46, 700, "Résultat avant imputation des déficits antérieurs");
        Texte(32, 400, 700, "3 240");
        Texte(33, 60, 780, "Fin du dossier");

        return PdfPoliceSansUnicode.Type0(noms, 1, [.. elements]);
    }

    // --- Lecture ----------------------------------------------------------------------------------------------------------------------------------

    internal static DescripteurDocument Descripteur() => RegistreDescripteurs.Tous().Single(d => d.Id == IdDescripteur);

    internal static ResultatLecture Lire(byte[] pdf) => MoteurLecture.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(pdf), [Descripteur()]);

    internal static ResultatLecture Lire(LiasseFictive liasse) => Lire(liasse.Pdf());

    internal static ValeurLue Valeur(ResultatLecture r, int code)
    {
        Assert.True(r.EstReconnu, "Document attendu reconnu, refus : " + r.Motif + " " + r.Message);
        return Assert.Single(r.Document!.Valeurs, v => v.PosteId == (code < 400 ? "b-" : "c-") + code.ToString(CultureInfo.InvariantCulture));
    }
}
