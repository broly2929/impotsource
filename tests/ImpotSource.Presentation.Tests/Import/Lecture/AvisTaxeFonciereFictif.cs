using System.Globalization;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Avis de taxe foncière <b>fictif</b> généré en mémoire (J38, étape 1) : page 1 (« Montant à payer », date, paragraphe à taux à ignorer), page 2 (cadre des débiteurs, tableau « Taxes foncières », partie « Propriétés bâties »
/// à sept colonnes dont des colonnes vides, un bloc « Adresse / Base / Cotisation » par bien, partie « Propriétés non bâties » aux valeurs pièges, pied de page avec frais, dégrèvements et « Montant de votre impôt »),
/// à la mise en page relevée par le propriétaire d'un avis réel (intitulés seulement). <b>Tous les montants, noms et adresses sont inventés</b> (foyer fictif, aucun avis réel) ; aucun PDF n'est versionné.
/// Les colonnes sont, dans l'ordre : commune, syndicat, intercommunalité, taxes spéciales, ordures ménagères, GEMAPI, total (texte vide : colonne vide).
/// </summary>
internal sealed class AvisTaxeFonciereFictif
{
    internal const string IdDescripteur = "avis-taxe-fonciere-2026";

    /// <summary>Noms et adresse inventés du cadre des débiteurs et de la ligne « Adresse » : ils ne doivent jamais apparaître dans une sortie de lecture.</summary>
    internal const string NomInvente = "ZORGLUBE";

    internal const string VilleInventee = "Villefictive";

    internal const string IdentifiantInvente = "IDENT-INVENTE-0001";

    internal const string RueInventee = "rue du Test";

    /// <summary>Centres horizontaux des sept colonnes (points) ; l'écart est de 60.</summary>
    internal static readonly double[] Centres = [175, 235, 295, 355, 415, 475, 535];

    /// <summary>Bien : adresse (inventée), base et cotisation par colonne.</summary>
    internal sealed class Bien
    {
        internal string Adresse { get; set; } = "12 " + RueInventee + " 00000 " + VilleInventee;

        internal string[] Base { get; set; } = ["1 250", "", "1 250", "", "", "1 250", ""];

        internal string[] Cotisation { get; set; } = ["293", "", "139", "", "", "10", "442"];
    }

    internal string Annee { get; set; } = "2026";

    internal string[] Taux2025 { get; set; } = ["22,98", "", "10,95", "", "", "0,75", ""];

    internal string[] Taux2026 { get; set; } = ["23,45", "", "11,10", "", "", "0,80", ""];

    internal List<Bien> Biens { get; } = [new Bien()];

    internal string[] Cotisation2025 { get; set; } = ["287", "", "137", "", "", "9", "433"];

    internal string[] Cotisation2026 { get; set; } = ["293", "", "139", "", "", "10", "442"];

    internal string[] Variation { get; set; } = ["+2,1", "", "+1,4", "", "", "+11,1", "+2,1"];

    /// <summary>Deux lignes d'en-tête par colonne (ligne haute, ligne basse) ; une ligne vide : l'en-tête tient sur l'autre (le total, « Total des cotisations », tient sur une seule ligne).</summary>
    internal (string Haute, string Basse)[] EnTetes { get; set; } =
    [
        ("", "Commune"), ("Syndicat de", "communes"), ("", "Intercommunalité"), ("Taxes", "spéciales"), ("Taxe ordures", "ménagères"), ("Taxe", "GEMAPI"), ("Total des cotisations", ""),
    ];

    internal string LibelleBase { get; set; } = "Base";

    internal string LibelleCotisation { get; set; } = "Cotisation";

    internal string LibelleTaux2026 { get; set; } = "Taux 2026";

    internal string TitreTableau { get; set; } = "Taxes foncières ";

    internal string TitreBati { get; set; } = "Propriétés bâties";

    internal bool AvecNonBati { get; set; } = true;

    internal bool AlignementADroite { get; set; }

    internal bool AvecPageUn { get; set; } = true;

    internal bool PageRecapitulatifEnDouble { get; set; }

    internal string MontantAPayer { get; set; } = "478,00 €";

    internal string Frais { get; set; } = "36";

    internal string DegrevementEcf { get; set; } = string.Empty;

    internal string DegrevementJaEtat { get; set; } = string.Empty;

    internal string DegrevementJaCollectivite { get; set; } = string.Empty;

    internal string MontantImpot { get; set; } = "478";

    /// <summary>Éléments supplémentaires de la page 2 (par exemple un nombre égaré).</summary>
    internal List<(double X, double Y, string Texte)> Parasites { get; } = [];

    /// <summary>Largeur approchée (points) d'un texte en Helvetica 9 points, d'après les largeurs standard de la police (millièmes d'em) ; les lettres accentuées ont celle de leur lettre de base.</summary>
    internal static double Largeur(string texte) => texte.Normalize(System.Text.NormalizationForm.FormD).Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).Sum(LargeurDuCaractere) * 9 / 1000;

    private static double LargeurDuCaractere(char c) => c switch
    {
        ' ' or ',' or '.' or ':' or '/' or 't' or 'f' or 'I' => 278,
        'i' or 'j' or 'l' => 222,
        '\'' => 191,
        '’' => 222,
        '(' or ')' or '-' or 'r' => 333,
        'c' or 'k' or 's' or 'v' or 'x' or 'y' or 'z' or 'J' => 500,
        'm' => 833,
        'w' => 722,
        'M' or 'W' => c == 'M' ? 833 : 944,
        'A' or 'B' or 'E' or 'K' or 'P' or 'S' or 'V' or 'X' or 'Y' or 'L' => c == 'L' ? 556 : 667,
        'C' or 'D' or 'H' or 'N' or 'R' or 'U' => 722,
        'G' or 'O' or 'Q' => 778,
        'F' or 'T' or 'Z' => c == 'F' ? 611 : 611,
        '+' => 584,
        '%' => 889,
        _ => 556,
    };

    private (double X, double Y, string Texte) Nombre(int colonne, double y, string texte) =>
        (AlignementADroite ? Centres[colonne] + 18 - Largeur(texte) : Centres[colonne] - (Largeur(texte) / 2), y, texte);

    private static (double X, double Y, string Texte) EnTete(int colonne, double y, string texte) => (Centres[colonne] - (Largeur(texte) / 2), y, texte);

    private void Ligne(List<(double X, double Y, string Texte)> p, double y, string libelle, string[] valeurs)
    {
        p.Add((40, y, libelle));
        for (var i = 0; i < valeurs.Length; i++)
        {
            if (valeurs[i].Length > 0)
            {
                p.Add(Nombre(i, y, valeurs[i]));
            }
        }
    }

    /// <summary>Page 1 : repère du texte, « Montant à payer » et le montant sur la ligne dessous, date plus bas, paragraphe aux taux à ignorer.</summary>
    internal List<(double X, double Y, string Texte)> PageUn() =>
    [
        (40, 800, "Les taxes foncières de votre bien"),
        (40, 770, "Montant à payer"),
        (40, 756, MontantAPayer),
        (40, 736, "Date limite de paiement : 15/10/2026"),
        (40, 650, "Les taux votés vont de 12,34 % à 45,67 % selon les collectivités."),
    ];

    /// <summary>Page 2 : débiteurs, tableau des propriétés bâties, partie non bâtie, pied de page.</summary>
    internal List<(double X, double Y, string Texte)> PageDeux()
    {
        var p = new List<(double X, double Y, string Texte)>
        {
            (40, 805, "Avis d'impôts locaux - page 2"),
            (40, 790, "DÉBITEUR(S) LÉGAL(AUX)"),
            (40, 778, "Identifiant"), (150, 778, "Droit"), (250, 778, "Désignation et adresse"),
            (40, 766, IdentifiantInvente), (150, 766, "Propriétaire"), (250, 766, "Madame " + NomInvente + " 12 " + RueInventee + " 00000 " + VilleInventee),
            (40, 740, TitreTableau + Annee),
            (40, 728, TitreBati),
        };
        for (var i = 0; i < EnTetes.Length; i++)
        {
            if (EnTetes[i].Haute.Length > 0)
            {
                p.Add(EnTete(i, 716, EnTetes[i].Haute));
            }

            if (EnTetes[i].Basse.Length > 0)
            {
                p.Add(EnTete(i, 706, EnTetes[i].Basse));
            }
        }

        var y = 692.0;
        Ligne(p, y, "Taux 2025", Taux2025);
        y -= 12;
        Ligne(p, y, LibelleTaux2026, Taux2026);
        y -= 12;
        foreach (var bien in Biens)
        {
            p.Add((40, y, "Adresse"));
            p.Add((95, y, bien.Adresse));
            y -= 12;
            Ligne(p, y, LibelleBase, bien.Base);
            y -= 12;
            Ligne(p, y, LibelleCotisation, bien.Cotisation);
            y -= 12;
        }

        Ligne(p, y, "Cotisation 2025", Cotisation2025);
        y -= 12;
        Ligne(p, y, "Cotisation 2026", Cotisation2026);
        y -= 12;
        Ligne(p, y, "Variation (en %)", Variation);
        y -= 24;

        if (AvecNonBati)
        {
            p.Add((40, y, "Propriétés non bâties"));
            y -= 12;
            p.Add((140, y, "Commune")); p.Add((200, y, "Syndicat")); p.Add((260, y, "Taxe additionnelle")); p.Add((340, y, "Chambre d'agriculture")); p.Add((440, y, "Total"));
            y -= 12;
            Ligne(p, y, "Taux 2025", ["88,11", "", "", "", "", "", ""]);
            y -= 12;
            Ligne(p, y, "Taux 2026", ["88,88", "", "", "", "", "", ""]);
            y -= 12;
            Ligne(p, y, "Base terres non agricoles", ["999", "", "", "", "", "", ""]);
            y -= 12;
            Ligne(p, y, "Cotisation", ["777", "", "", "", "", "", "777"]);
            y -= 12;
            p.Add((40, y, "Dégrèvement JA 555"));
            y -= 24;
        }

        // Pied de page : à gauche, compensation d'un montant propre à la commune (à ignorer) ; à droite, frais, dégrèvements et montant de l'impôt (valeur à droite du libellé, vide si sans valeur).
        var yPied = Math.Min(y, 300);
        p.Add((40, yPied, "Compensation commune : 2 345 678 €"));
        PiedLigne(p, yPied, "Frais de gestion de la fiscalité directe locale", Frais);
        PiedLigne(p, yPied - 12, "Dégrèvement ECF", DegrevementEcf);
        PiedLigne(p, yPied - 24, "Dégrèvement JA État", DegrevementJaEtat);
        PiedLigne(p, yPied - 36, "Dégrèvement JA Collectivité", DegrevementJaCollectivite);
        PiedLigne(p, yPied - 48, "Montant de votre impôt", MontantImpot);
        p.AddRange(Parasites);
        return p;
    }

    private static void PiedLigne(List<(double X, double Y, string Texte)> p, double y, string libelle, string valeur)
    {
        p.Add((300, y, libelle));
        if (valeur.Length > 0)
        {
            p.Add((580 - Largeur(valeur), y, valeur));
        }
    }

    /// <summary>Le PDF : page 1 (si présente), page 2, et éventuellement une seconde page « Montant à payer ».</summary>
    internal byte[] Pdf()
    {
        var pages = new List<(double X, double Y, string Texte)[]>();
        if (AvecPageUn)
        {
            pages.Add([.. PageUn()]);
        }

        pages.Add([.. PageDeux()]);
        if (PageRecapitulatifEnDouble)
        {
            pages.Add([(40, 770, "Montant à payer"), (40, 756, "999,00 €")]);
        }

        return PdfDeTest.PositionneWinAnsi([.. pages]);
    }

    /// <summary>Version 1 du descripteur (J38, figée) : cette fabrique écrit les intitulés en texte ; la version 2 (J53) lit l'avis sans intitulé, voir <see cref="AvisTaxeFonciereSansIntituleFictif"/>.</summary>
    internal static DescripteurDocument Descripteur() => RegistreDescripteurs.ToutesLesVersions().Single(d => d.Id == IdDescripteur && d.Version == 1);

    internal static ResultatLecture Lire(byte[] pdf) => MoteurLecture.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(pdf), [Descripteur()]);

    internal static ResultatLecture Lire(AvisTaxeFonciereFictif avis) => Lire(avis.Pdf());

    internal static ValeurLue Valeur(ResultatLecture r, string poste)
    {
        Assert.True(r.EstReconnu, "Document attendu reconnu, refus : " + r.Motif + " " + r.Message);
        return Assert.Single(r.Document!.Valeurs, v => v.PosteId == poste);
    }

    /// <summary>Valeur d'un poste attendue lue (« Lu », valeur exacte).</summary>
    internal static void AssertLu(ResultatLecture r, string poste, decimal attendu)
    {
        var v = Valeur(r, poste);
        Assert.Equal(attendu, v.Valeur);
        Assert.Equal(NiveauConfiance.Lu, v.Confiance);
        Assert.False(v.Vide);
    }
}
