using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Avis d'impôt sur le revenu <b>fictif des revenus 2024</b> (J39b, partie 2) : trois pages reconstituées d'après les seules <b>positions</b> (x, y en points ; un « [seg] » = un seul segment de texte) relevées par le
/// propriétaire d'un avis des revenus 2024 (copie hors dépôt, non sourcée officiellement). <b>Tous les montants, taux et dates sont inventés</b> ; les mots que l'empreinte masque sont remplacés par un mot inventé
/// (« zorg ») ; le texte exact des lignes dont seule la position est connue est inventé. Les positions des lignes de la page 2 hors de celles relevées (haut du tableau) sont inventées. Aucun PDF n'est versionné.
/// Différences voulues avec <see cref="AvisImpotRevenuFictif"/> (mise en page des revenus 2025) : signe collé au montant dans un même segment, libellé et points en un seul segment, impôt dû à l'année au milieu et renvoi
/// avant « : », trois déficits (et non quatre), explication des taux plus longue.
/// </summary>
internal sealed class AvisImpotRevenu2024Fictif
{
    internal const string Masque = AvisImpotRevenuFictif.Masque;

    internal const int Annee = 2024;

    /// <summary>Années d'origine et montants (texte) des trois lignes « déficits … de l'année AAAA » (points collés à l'année, valeur x = 511).</summary>
    internal List<(int Annee, string Montant)> Deficits { get; } = [(2022, "1 100"), (2023, "2 200"), (2024, "3 300")];

    /// <summary>Deux colonnes du plafond : déclarant 1 puis déclarant 2 ; texte vide : rien d'imprimé. Les trois plafonds non utilisés sont 2022 (sans signe), 2023 et 2024 (signe collé).</summary>
    internal string[] PlafondTotal { get; set; } = ["12 000", "11 000"];

    internal string[] NonUtilise2022 { get; set; } = ["1 000", "2 000"];

    internal string[] NonUtilise2023 { get; set; } = ["2 000", "1 500"];

    internal string[] NonUtilise2024 { get; set; } = ["3 000", "500"];

    internal string[] SurLesRevenus { get; set; } = ["4 000", "3 000"];

    internal string[] Cotisations { get; set; } = ["10 000", "7 000"];

    /// <summary>Première année de l'en-tête « en AAAA à … en AAAA » des déficits ; nulle : l'année de l'avis + 1.</summary>
    internal int? AnneeEnTeteDeficits { get; set; }

    internal string Rfr { get; set; } = "45 678";

    internal string TauxMoyen { get; set; } = "12,5%";

    internal string TauxMarginal { get; set; } = "30%";

    internal string ImpotNet { get; set; } = "4 100";

    internal string ImpotDu { get; set; } = "4 100";

    internal string Parts { get; set; } = "2,00";

    internal string EnfantsResidenceExclusive { get; set; } = "1";

    /// <summary>Lignes d'explication sous le taux moyen (y 213 à 158) : texte à nombres, dont la ligne « Le taux … d'imposition … du taux de prélèvement à la … ».</summary>
    internal string[] ExplicationMoyen { get; set; } =
    [
        "Il correspond au taux auquel l'ensemble des revenus de votre foyer fiscal déclarés pour 2024 est taxé",
        "soit un impôt de 1 234 € rapporté à un revenu de 9 876 € (arrondi à 12,5 %)",
        "Le taux " + Masque + " d'imposition " + Masque + " du taux de prélèvement à la " + Masque + " de 7,5 %",
        "Il ne tient pas compte des réductions de 500 € ni du crédit de 300 €",
        "Pour 2024, la tranche de 11 498 € à 29 315 € est imposée à 11 %",
        "Seuil de 1 500 € mentionné " + Masque + " en 2025",
    ];

    /// <summary>Lignes d'explication sous le taux marginal (y 125 à 103).</summary>
    internal string[] ExplicationMarginal { get; set; } =
    [
        "Le taux marginal correspond au taux de la tranche la plus élevée du barème pour l'année 2024",
        "Il s'applique à la fraction de revenu comprise entre 29 316 € et 83 823 €",
        "Tranche suivante à 41 % au-delà de 83 823 €",
    ];

    /// <summary>Éléments supplémentaires de la page 3.</summary>
    internal List<(double X, double Y, string Texte)> Parasites { get; } = [];

    private static string Titre => "Impôt sur les revenus de " + Annee.ToString(System.Globalization.CultureInfo.InvariantCulture);

    internal List<(double X, double Y, string Texte)> PageUn() =>
    [
        (128, 799, Titre),
        (15, 770, "Vous reste à payer : 1 234 € avant le 15 septembre"),
        (15, 700, "Échéancier : 1er acompte de 411 € le 15 août, 2e acompte de 411 € le 15 septembre"),
        (15, 120, "Texte explicatif : votre taux de 12,5 % s'applique pour 2024 ; le plafond de 4 399 € est atteint."),
    ];

    internal List<(double X, double Y, string Texte)> PageDeux()
    {
        var p = new List<(double X, double Y, string Texte)>
        {
            (379, 806, Titre),
            (152, 725, "M"),
            (XEntier, 673, EnfantsResidenceExclusive),
            (XParts, 673, Parts),
            (15, 598, "Détail des revenus"),
            (255, 598, "Décl. 1"), (337, 598, "Décl. 2"), (509, 598, "Total"),
        };
        void Ligne(double y, string libelle, string a, string b, string total)
        {
            p.Add((15, y, libelle + "........"));
            if (a.Length > 0)
            {
                p.Add((255, y, a));
            }

            if (b.Length > 0)
            {
                p.Add((337, y, b));
            }

            if (total.Length > 0)
            {
                p.Add((506, y, total));
            }
        }

        Ligne(578, "Salaires", "30 000", "20 000", "50 000");
        Ligne(556, "Revenu brut global", "27 000", "18 000", "45 000");
        Ligne(534, "Revenu imposable", "27 000", "18 000", "45 000");
        p.Add((15, 400, "Déficits des locations meublées non professionnelles antérieurs imputés en " + Annee + "...."));
        p.Add((430, 400, "1 050"));
        Ligne(300, "Impôt sur les revenus soumis au barème", "2 900", "1 700", "4 600");
        Ligne(250, "Impôt avant réductions d'impôt", "2 900", "1 700", "4 600");
        p.Add((15, 213, "REDUCTIONS D'IMPOT"));
        Ligne(202, "Total des réductions d'impôt", "- 500", string.Empty, "- 500");
        p.Add((15, 191, "IMPOT NET"));
        p.Add((15, 169, "Total de l'impôt sur le revenu net......."));
        p.Add((508, 169, ImpotNet));
        return p;
    }

    internal const double XEntier = 153;

    internal const double XParts = 497;

    internal List<(double X, double Y, string Texte)> PageTrois()
    {
        var p = new List<(double X, double Y, string Texte)>
        {
            (379, 806, Titre),
            (58, 790, "1"), (520, 790, "2"), (538, 790, "3"),
            (15, 730, ">>> " + Masque + " de votre avis"),
            (15, 708, "Impôt sur le revenu " + Annee + " dû"), (136, 711, "1"), (143, 708, ":"), (508, 708, ImpotDu),
            (15, 697, "Retenue à la " + Masque + " prélevée en " + Annee + " par vos " + Masque + " :"), (508, 697, "- 777"),
            (15, 686, "Réductions d'impôt et crédits " + Masque), (505, 686, "+ 300"),
            (15, 664, "Solde d'impôt sur les revenus " + Annee + " :...."), (511, 664, "321"),
            (15, 642, "TOTAL DE VOTRE IMPOSITION NETTE " + Masque + " A PAYER"), (511, 642, "654"),
            (15, 598, "Revenu fiscal de référence......."), (138, 601, "N"), (503, 598, Rfr),
            (15, 565, "Déficits des locations meublées non professionnelles non"),
            (15, 554, "imputés à " + Masque + " sur la déclaration de vos revenus " + Masque),
            (15, 543, "en " + (AnneeEnTeteDeficits ?? (Annee + 1)) + " à " + Masque + " en " + (Annee + 2)), (138, 546, "1"),
        };
        var y = 532.0;
        foreach (var (an, montant) in Deficits)
        {
            p.Add((15, y, "déficits " + Masque + " de l'année " + an + "...."));
            p.Add((511, y, montant));
            y -= 11;
        }

        var versements = Annee + 1;
        p.Add((15, 488, "PLAFOND EPARGNE RETRAITE"));
        p.Add((15, 477, "Le plafond " + Masque + " pour la " + Masque + " des"));
        p.Add((15, 466, "cotisations " + Masque + " en " + versements + ", pour la"));
        p.Add((15, 455, "déclaration des revenus à " + Masque + " en " + (versements + 1) + " " + Masque + " de :"));
        p.Add((337, 444, "Décl. 1"));
        p.Add((417, 444, "Décl. 2"));

        void Colonnes(double y, string libelle, string[] valeurs, string signe, double x1, double x2)
        {
            p.Add((15, y, libelle));
            for (var i = 0; i < valeurs.Length; i++)
            {
                if (valeurs[i].Length > 0)
                {
                    p.Add((i == 0 ? x1 : x2, y, signe.Length > 0 ? signe + " " + valeurs[i] : valeurs[i]));
                }
            }
        }

        Colonnes(433, "Plafond total de " + versements + ".......", PlafondTotal, string.Empty, 340, 420);
        Colonnes(411, "Plafond non " + Masque + " pour les revenus de 2022.......", NonUtilise2022, string.Empty, 342, 422);
        Colonnes(400, "Plafond non " + Masque + " pour les revenus de 2023", NonUtilise2023, "+", 339, 419);
        Colonnes(389, "Plafond non " + Masque + " pour les revenus de 2024", NonUtilise2024, "+", 339, 419);
        Colonnes(378, "Plafond " + Masque + " sur les revenus de " + versements, SurLesRevenus, "+", 339, 419);
        Colonnes(356, "Plafond pour les cotisations " + Masque + " en " + versements + ".......", Cotisations, "=", 337, 417);
        p.Add((15, 345, new string('-', 40)));
        p.Add((15, 334, "PRELEVEMENT A LA " + Masque + " " + (Annee + 2)));
        p.Add((15, 246, "AUTRES " + Masque));
        p.Add((15, 224, "Taux " + Masque + " d'imposition......."));
        p.Add((257, 224, TauxMoyen));
        var yy = 213.0;
        foreach (var ligne in ExplicationMoyen)
        {
            p.Add((15, yy, ligne));
            yy -= 11;
        }

        p.Add((15, 136, "Taux " + Masque + " d'imposition......."));
        p.Add((255, 136, TauxMarginal));
        yy = 125;
        foreach (var ligne in ExplicationMarginal)
        {
            p.Add((15, yy, ligne));
            yy -= 11;
        }

        p.AddRange(Parasites);
        return p;
    }

    internal byte[] Pdf() => PdfDeTest.PositionneWinAnsi([.. PageUn()], [.. PageDeux()], [.. PageTrois()]);

    internal ExtractionMots Extraction() => ExtracteurPdf.ExtraireMotsDiagnostiques(Pdf());
}
