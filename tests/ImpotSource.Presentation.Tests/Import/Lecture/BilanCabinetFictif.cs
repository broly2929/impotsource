using System.Globalization;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.PdfPoliceSansUnicode;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Bilan et compte de résultat de cabinet <b>fictifs</b> générés en mémoire (J40, étape 1) : positions, titres, intercalaires, sommaire, pages détaillées et glyphe Type3 relevés sur la forme d'une empreinte (formes seulement),
/// <b>tous les noms, libellés de compte et montants sont inventés</b> (foyer fictif du guide G4 pour les montants de la liasse). Les <b>montants</b> sont écrits avec une police composite sans table ToUnicode dont les glyphes ont des noms
/// standard (D55) ; le séparateur de milliers est une espace fine U+202F d'une police à ToUnicode ; titres, libellés et dates sont en police lisible. Aucun PDF n'est versionné.
/// Pages : 1 garde, 2 sommaire, 3 intercalaire « Bilan », 4 bilan actif synthétique, 5 bilan passif (dates collées), 6 intercalaire « Compte de résultat », 7 compte de résultat, 8 suite (sans titre), 9 intercalaire,
/// 10 à 13 versions détaillées (glyphes Type3 aux pages 10, 12 et 13), 14 intercalaire, 15 à 17 soldes intermédiaires de gestion (glyphe Type3 en page 16), 18 intercalaire ; la liasse fictive (2033-B, 2033-C) suit si elle est fournie.
/// </summary>
internal sealed class BilanCabinetFictif
{
    internal const string IdDescripteur = "bilan-cabinet-2026";

    // --- Bilan actif (colonnes : brut, amortissements, net de l'exercice, net de l'exercice précédent) ---------------------------------------------

    internal string TerrainsBrut { get; set; } = "18 000";

    internal string TerrainsNet { get; set; } = "18 000";

    internal string TerrainsNetPrecedent { get; set; } = "17 500";

    internal string ConstructionsBrut { get; set; } = "72 000";

    internal string ConstructionsAmortissements { get; set; } = "7 920";

    internal string ConstructionsNet { get; set; } = "64 080";

    internal string ConstructionsNetPrecedent { get; set; } = "65 520";

    // --- Compte de résultat : exercice N (colonne « 2025 ») ; l'exercice précédent est toujours une valeur différente ------------------------------

    internal string Production { get; set; } = "7 200";

    internal string TotalProduits { get; set; } = "7 200";

    internal string ImpotsTaxes { get; set; } = "700";

    internal string Dotations { get; set; } = "1 440";

    internal string AutresCharges { get; set; } = "410";

    internal string TotalCharges { get; set; } = "3 060";

    internal string ChargesFinancieres { get; set; } = "125";

    internal string Resultat { get; set; } = "3 240";

    // --- Mise en page --------------------------------------------------------------------------------------------------------------------------------

    internal string Cloture { get; set; } = "31/12/2025";

    internal string ClotureNMoins1 { get; set; } = "31/12/2024";

    internal string AnneeN { get; set; } = "2025";

    internal string AnneeNMoins1 { get; set; } = "2024";

    /// <summary>Période imprimée sur la page de garde ; nulle : pas de page de garde (page 1 sans « Exercice du »).</summary>
    internal (string Debut, string Fin)? Garde { get; set; } = ("01/01/2025", "31/12/2025");

    internal NomsDeGlyphes Noms { get; set; } = NomsDeGlyphes.Standard;

    /// <summary>
    /// J53 (étape 3) : pages dont les <b>montants</b> sont écrits avec une police Type3 à ToUnicode en zone d'usage privé (<see cref="PoliceElement.Type3Pua"/>), à l'image de la page 4 d'un bilan de cabinet ; nul : aucune.
    /// Les libellés et la séparation des milliers (U+202F) restent lisibles.
    /// </summary>
    internal HashSet<int>? PagesChiffresPua { get; set; }

    /// <summary>Toutes les pages du cabinet (1 à 18).</summary>
    internal static HashSet<int> ToutesLesPages => [.. Enumerable.Range(1, 18)];

    /// <summary>Caractère hors des caractères admis de l'empreinte (le signe « marque déposée ») ajouté dans un libellé lisible de la page 4 : un caractère rejeté sans montant illisible.</summary>
    internal bool MarqueParasite { get; set; }

    /// <summary>J53 (étape 3, retouche) : la page 4 (bilan actif) ne porte aucun montant, seulement ses libellés : une page retenue sans valeur lue.</summary>
    internal bool SansMontantsPage4 { get; set; }

    /// <summary>
    /// J53 (étape 3, retouche) : le résultat de l'exercice (page 8) est écrit négatif, son signe ou ses parenthèses dans la police Type3 à zone d'usage privé (« ( » puis « ) », ou « - »), les chiffres restant lisibles ; nul : écriture normale.
    /// </summary>
    internal string? SigneResultatPua { get; set; }

    /// <summary>Libellés remplaçables (clé : nom court) pour éprouver un mot masqué ou une variante.</summary>
    internal Dictionary<string, string> Libelles { get; } = new(StringComparer.Ordinal)
    {
        ["totalProduits"] = "TOTAL DES PRODUITS D'EXPLOITATION (I)",
        ["impots"] = "Impôts, taxes, et versements assimilés",
        ["dotations"] = "- Sur immobilisations : dotations aux amortissements",
        ["totalCharges"] = "TOTAL DES CHARGES D'EXPLOITATION (II)",
        ["resultat"] = "RÉSULTAT DE L'EXERCICE",
        ["enTeteAmortissements"] = "X. &",
    };

    /// <summary>Quand faux, les pages 8 (suite du compte de résultat) est remplacée par une page sans rapport.</summary>
    internal bool AvecSuite { get; set; } = true;

    /// <summary>Quand vrai, la page 8 est précédée d'une page de plus (la suite n'est plus immédiatement après le compte de résultat).</summary>
    internal bool InterposerUnePage { get; set; }

    /// <summary>Quand faux, la colonne de l'exercice précédent n'est pas imprimée (les montants à décimales de l'exercice, plus larges, ne la touchent plus).</summary>
    internal bool AvecExercicePrecedent { get; set; } = true;

    /// <summary>Liasse fictive ajoutée après les pages du cabinet (2033-B puis 2033-C).</summary>
    internal LiasseFictive? Liasse { get; set; }

    /// <summary>Pages d'une copie de la liasse sans le cabinet : le PDF ne contient que les pages de la liasse.</summary>
    internal bool SansPagesDuCabinet { get; set; }

    internal int PremierePageDeLaLiasse => 19 + (InterposerUnePage ? 1 : 0);

    // --- Construction --------------------------------------------------------------------------------------------------------------------------------

    internal List<Element> Elements()
    {
        var e = new List<Element>();
        if (SansPagesDuCabinet)
        {
            AjouterLiasse(e, 1);
            return e;
        }

        void Texte(int page, double x, double y, string texte) => e.Add(new Element(x, y, texte, false, page));
        void Nombre(int page, double x, double y, string montant) => e.AddRange(PdfPoliceSansUnicode.Nombre(x, y, montant, page).Elements);
        void Type3(int page, double x, double y, string signes) => e.Add(new Element(x, y, signes, false, page, PoliceElement.Type3));

        // 1 : page de garde.
        Texte(1, 60, 780, "Dossier fictif du cabinet");
        if (Garde is { } g)
        {
            Texte(1, 60, 740, "Exercice du " + g.Debut + " au " + g.Fin);
        }
        else
        {
            Texte(1, 60, 740, "Dossier annuel");
        }

        Texte(1, 60, 720, "N° TVA : FR00000000000");

        // 2 : sommaire (le titre est suivi d'un numéro de page).
        Texte(2, 60, 780, "Sommaire");
        foreach (var (y, titre, numero) in new[] { (700.0, "Bilan actif", "4"), (688.0, "Bilan passif", "5"), (676.0, "Compte de résultat", "7"), (664.0, "Soldes intermédiaires de gestion", "15") })
        {
            Texte(2, 60, y, titre);
            Texte(2, 500, y, numero);
        }

        // Intercalaires : un titre seul sur sa ligne.
        Texte(3, 60, 631, "Bilan");
        Texte(6, 60, 631, "Compte de résultat");
        Texte(9, 60, 631, "Détail des comptes");
        Texte(14, 60, 631, "Soldes intermédiaires de gestion");
        Texte(18, 60, 631, "Annexes");

        PageBilanActif(e);

        // 5 : bilan passif, les deux dates d'en-tête collées en un seul jeton.
        Texte(5, 42, 763, "Bilan passif");
        Texte(5, 447, 728, Cloture + ClotureNMoins1);
        Texte(5, 52, 700, "Capital");
        Nombre(5, 461, 700, "10 000");

        PageCompteDeResultat(e);
        PageSuite(e);

        // 10 à 13 : versions détaillées (titre suivi d'un autre mot), montants distincts, numéros de compte en glyphes non résolus.
        Texte(10, 42, 763, "Bilan actif détaillé");
        Texte(10, 387, 721, "Brut");
        Texte(10, 52, 650, "Terrains");
        Nombre(10, 376, 650, "999 999");
        Type3(10, 60, 635, "12345");
        Texte(10, 100, 635, "- Constructions");
        Nombre(10, 371, 635, "888 888");
        Texte(11, 42, 763, "Compte de résultat détaillé");
        Texte(11, 52, 715, "Production vendue de services");
        Nombre(11, 473, 715, "999 999");
        Texte(12, 42, 763, "Compte de résultat détaillé");
        Type3(12, 300, 700, "1");
        Texte(12, 52, 715, "Autres charges");
        Nombre(12, 473, 715, "888 888");
        Texte(13, 42, 763, "Bilan passif détaillé");
        Type3(13, 60, 700, "123");
        Texte(13, 100, 700, "- Capital");

        // 15 à 17 : soldes intermédiaires de gestion (six valeurs par ligne : euros, %, euros, %, variation en euros, variation en %).
        for (var page = 15; page <= 17; page++)
        {
            Texte(page, 42, 763, "Soldes intermédiaires de gestion");
            Texte(page, 46, 700, "RÉSULTAT NET");
            double[] xs = [300, 345, 385, 430, 470, 515];
            string[] valeurs = ["12 345", "12,34", "10 987", "9,87", "1 358", "13,76"];
            for (var i = 0; i < xs.Length; i++)
            {
                Nombre(page, xs[i], 700, valeurs[i]);
            }
        }

        Type3(16, 300, 650, "1");

        if (InterposerUnePage)
        {
            // La page 19 est renvoyée ailleurs : l'intercalaire se glisse avant la liasse.
            Texte(19, 60, 631, "Intercalaire fictif");
        }

        AjouterLiasse(e, PremierePageDeLaLiasse);
        return e;
    }

    private void AjouterLiasse(List<Element> e, int premierePage)
    {
        if (Liasse is null)
        {
            if (!SansPagesDuCabinet && !InterposerUnePage)
            {
                e.Add(new Element(60, 780, "Fin du dossier", false, 19));
            }

            return;
        }

        e.AddRange(Liasse.PageB().Select(x => new Element(x.X, x.Y, x.Texte, false, premierePage)));
        e.AddRange(Liasse.PageC().Select(x => new Element(x.X, x.Y, x.Texte, false, premierePage + 1)));
    }

    private void PageBilanActif(List<Element> e)
    {
        void Texte(double x, double y, string t) => e.Add(new Element(x, y, t, false, 4));
        void Nombre(double x, double y, string m)
        {
            if (m.Length > 0 && !SansMontantsPage4)
            {
                e.AddRange(PdfPoliceSansUnicode.Nombre(x, y, m, 4).Elements);
            }
        }

        Texte(42, 763, "Bilan actif");
        if (MarqueParasite)
        {
            Texte(300, 790, "Cabinet fictif " + (char)0xAE);
        }

        Texte(387, 721, "Brut");
        Texte(409, 728, Libelles["enTeteAmortissements"]);
        Texte(413, 715, "X.");
        Texte(474, 728, "Net");
        Texte(447, 715, Cloture);
        Texte(521, 728, "Net");
        Texte(493, 715, ClotureNMoins1);
        Texte(46, 690, "IMMOBILISATIONS INCORPORELLES");
        Texte(52, 676, "Fonds commercial");
        Texte(46, 660, "IMMOBILISATIONS CORPORELLES");
        Texte(52, 645, "Terrains");
        Nombre(376, 645, TerrainsBrut);
        Nombre(461, 645, TerrainsNet);
        Nombre(508, 645, TerrainsNetPrecedent);
        Texte(52, 630, "Constructions");
        Nombre(371, 630, ConstructionsBrut);
        Nombre(414, 630, ConstructionsAmortissements);
        Nombre(456, 630, ConstructionsNet);
        Nombre(503, 630, ConstructionsNetPrecedent);
        Texte(52, 615, "Installations techniques, matériel et outillage");
        Texte(52, 600, "Autres immobilisations corporelles");
        Texte(46, 585, "IMMOBILISATIONS FINANCIÈRES");
        Texte(255, 565, "TOTAL ACTIF IMMOBILISÉ (II)");
        Nombre(371, 565, "90 000");
        Nombre(414, 565, "7 920");
        Nombre(456, 565, "82 080");
        Nombre(503, 565, "83 020");
        Texte(255, 545, "TOTAL ACTIF (I à VI)");
        Nombre(371, 545, "90 000");
        Nombre(414, 545, "7 920");
        Nombre(456, 545, "82 080");
        Nombre(503, 545, "83 020");
    }

    private void PageCompteDeResultat(List<Element> e)
    {
        void Texte(double x, double y, string t) => e.Add(new Element(x, y, t, false, 7));
        void Ligne(double xLibelle, double y, string libelle, double xN, string n, double xN1, string precedent)
        {
            Texte(xLibelle, y, libelle);
            e.AddRange(PdfPoliceSansUnicode.Nombre(xN, y, n, 7).Elements);
            if (AvecExercicePrecedent)
            {
                e.AddRange(PdfPoliceSansUnicode.Nombre(xN1, y, precedent, 7).Elements);
            }
        }

        Texte(42, 763, "Compte de résultat");
        Texte(476, 745, AnneeN);
        Texte(514, 745, AnneeNMoins1);
        Ligne(52, 725, "Production vendue de services", 473, Production, 512, "6 900");
        Ligne(250, 710, Libelles["totalProduits"], 474, TotalProduits, 513, "6 900");
        Ligne(52, 695, "Autres achats et charges externes", 474, "555", 513, "444");
        Ligne(52, 680, Libelles["impots"], 480, ImpotsTaxes, 519, "650");
        Ligne(52, 665, Libelles["dotations"], 474, Dotations, 513, "1 380");
        Ligne(52, 650, "Autres charges", 475, AutresCharges, 514, "390");
        Ligne(250, 635, Libelles["totalCharges"], 474, TotalCharges, 513, "2 840");
        Ligne(52, 620, "RÉSULTAT D'EXPLOITATION (I - II)", 474, "4 140", 513, "4 060");
        Ligne(52, 605, "Intérêts et charges assimilées", 474, ChargesFinancieres, 513, "98");
        Ligne(250, 590, "TOTAL CHARGES FINANCIÈRES (VI)", 474, ChargesFinancieres, 513, "98");
    }

    private void PageSuite(List<Element> e)
    {
        var page = InterposerUnePage ? 9 : 8;
        if (InterposerUnePage)
        {
            e.Add(new Element(60, 700, "Page intercalée fictive", false, 8));
        }

        void Texte(double x, double y, string t) => e.Add(new Element(x, y, t, false, page));
        void Ligne(double x, double y, string libelle, string n, string precedent)
        {
            Texte(x, y, libelle);
            e.AddRange(PdfPoliceSansUnicode.Nombre(474, y, n, page).Elements);
            if (AvecExercicePrecedent)
            {
                e.AddRange(PdfPoliceSansUnicode.Nombre(513, y, precedent, page).Elements);
            }
        }

        if (!AvecSuite)
        {
            Texte(60, 700, "Page sans rapport");
            return;
        }

        Texte(476, 775, AnneeN);
        Texte(514, 775, AnneeNMoins1);
        Ligne(52, 755, "RÉSULTAT FINANCIER (V - VI)", "-125", "-98");
        Ligne(52, 740, "RÉSULTAT COURANT AVANT IMPÔTS", "4 015", "3 962");
        Ligne(52, 725, "Charges exceptionnelles", "0", "0");
        Ligne(52, 710, "Impôts sur les bénéfices", "0", "0");
        Ligne(250, 695, "TOTAL DES PRODUITS (I + III + V)", TotalProduits, "6 900");
        Ligne(250, 680, "TOTAL DES CHARGES (II + IV + VI + VII)", "3 960", "3 660");
        if (SigneResultatPua is { } signe)
        {
            Texte(46, 665, Libelles["resultat"]);
            e.Add(new Element(474 - PdfPoliceSansUnicode.LargeurGlyphe, 665, signe, false, page, PoliceElement.Type3Pua));
            var (chiffres, xFin) = PdfPoliceSansUnicode.Nombre(474, 665, Resultat, page);
            e.AddRange(chiffres);
            if (signe == "(")
            {
                e.Add(new Element(xFin, 665, ")", false, page, PoliceElement.Type3Pua));
            }

            return;
        }

        Ligne(46, 665, Libelles["resultat"], Resultat, "3 000");
    }

    // --- Lecture ---------------------------------------------------------------------------------------------------------------------------------------

    internal byte[] Pdf() => Type0(
        new OptionsType0(Noms, Etendu: true),
        [.. Elements().Select(e => PagesChiffresPua?.Contains(e.Page) == true ? EnPua([e])[0] : e)]);

    internal static DescripteurDocument Descripteur() => RegistreDescripteurs.Tous().Single(d => d.Id == IdDescripteur);

    internal static ExtractionMots Extraire(byte[] pdf) => ExtracteurPdf.ExtraireMotsDiagnostiques(pdf);

    internal static ResultatLecture Lire(byte[] pdf) => MoteurLecture.Lire(Extraire(pdf), [Descripteur()]);

    internal static ResultatLecture Lire(BilanCabinetFictif bilan) => Lire(bilan.Pdf());

    internal static ValeurLue Valeur(ResultatLecture r, string poste)
    {
        Assert.True(r.EstReconnu, "Document attendu reconnu, refus : " + r.Motif + " " + r.Message);
        return Assert.Single(r.Document!.Valeurs, v => v.PosteId == poste);
    }

    /// <summary>Nombre imprimé (« 12 345 ») converti en valeur attendue.</summary>
    internal static decimal Nb(string imprime) => decimal.Parse(imprime.Replace(" ", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);
}
