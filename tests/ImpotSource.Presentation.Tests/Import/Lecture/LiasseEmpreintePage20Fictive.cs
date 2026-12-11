using System.Globalization;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Page 2033-B <b>fictive</b> reproduisant la mise en page constatée sur l'empreinte anonymisée de la page 20 d'un bilan de cabinet réel (J53, étape 2b) pour les lignes 242 à 270 : positions x et y de l'empreinte
/// (libellé de 244 suivi d'une parenthèse puis de trois nombres à x = 416, 486 et 536 ; libellé « Autres charges » seul sur sa ligne à y = 527, ses deux sous-lignes « Dont … » à y = 533 et y = 521, le code 262 sur la
/// sous-ligne haute en colonne des codes, aucun montant). <b>Tous les montants sont inventés</b> (jeu cohérent : 232 − 264 = 270, 232 − 264 − 294 = 310, 254 = 572 de la 2033-C fictive) ; les mots masqués de
/// l'empreinte sont remplacés par des mots du formulaire ou neutres ; aucun texte copié d'un document réel. La 2033-C est celle de <see cref="LiasseFictive"/>.
/// </summary>
internal sealed class LiasseEmpreintePage20Fictive
{
    /// <summary>Montant imprimé de la ligne 244 (aligné à droite à 560, il commence vers x = 536 comme sur l'empreinte).</summary>
    internal string Montant244 { get; set; } = "1 234";

    /// <summary>Montant imprimé dans la case 262 (vide sur l'empreinte) ; non vide : imprimé à droite, à l'ordonnée de <see cref="YMontant262"/>.</summary>
    internal string Montant262 { get; set; } = string.Empty;

    internal double YMontant262 { get; set; } = 533;

    /// <summary>Ordonnée du code 262 (sous-ligne haute « Dont provisions… » sur l'empreinte).</summary>
    internal double YCode262 { get; set; } = 533;

    /// <summary>Non vide : code imprimé sur la ligne du libellé « Autres charges » elle-même (x = 416, colonne des codes « dont »).</summary>
    internal string CodeSurLigneDuLibelle { get; set; } = string.Empty;

    /// <summary>Non vide : code « dont » imprimé sur la sous-ligne haute juste après le code 262 (« 262 260 1 234 » avec <see cref="Montant262"/>), x = 515.</summary>
    internal string CodeApres262 { get; set; } = string.Empty;

    /// <summary>Non vide : texte imprimé sur la sous-ligne haute après le code 262 (x = 503), par exemple deux montants séparés par un mot.</summary>
    internal string TexteApres262 { get; set; } = string.Empty;

    /// <summary>Vrai : le code 262 est aussi imprimé sur la sous-ligne basse (deux lignes voisines portent le code).</summary>
    internal bool Code262AussiSurSousLigneBasse { get; set; }

    /// <summary>Non vide : texte imprimé sur la ligne du libellé « Autres charges » à x = 300 (à gauche du code).</summary>
    internal string TexteSurLigneDuLibelle { get; set; } = string.Empty;

    internal string Montant264 { get; set; } = "3 594";

    internal string Montant270 { get; set; } = "3 606";

    internal string Montant310 { get; set; } = "2 706";

    private static double Largeur(string texte) => texte.Sum(c => c switch { ' ' or ',' => 2.502, '-' => 2.997, _ => 5.004 });

    private static (double X, double Y, string Texte) Droite(double y, string texte) => (560 - Largeur(texte), y, texte);

    internal List<(double X, double Y, string Texte)> PageB()
    {
        var p = new List<(double X, double Y, string Texte)>
        {
            (473, 795, "DGFiP N° 2033-B-SD 2026"),
            (154, 787, "2."),
            (176, 787, "COMPTE DE RÉSULTAT SIMPLIFIÉ DE L'EXERCICE (en liste)"),
            (46, 764, "Désignation de l'entreprise"),
            (46, 749, "A - RÉSULTAT COMPTABLE"),
            (514, 753, "N clos le"),
            (509, 746, "31/12/2025"),
            (539, 15, "20 / 33"),
        };

        // Lignes 210 à 240 : mise en page de la liasse fictive, au-dessus de la ligne 242 (non relevées sur l'empreinte transmise).
        (string Libelle, double X, int Code, string Montant)[] haut =
        [
            ("Ventes de marchandises", 46, 210, ""), ("Production vendue biens", 46, 214, ""), ("Production vendue services", 46, 218, "7 200"),
            ("Production stockée", 46, 222, ""), ("Production immobilisée", 46, 224, ""), ("Subventions d'exploitation reçues", 46, 226, ""), ("Autres produits", 46, 230, ""),
            ("Total des produits d'exploitation hors TVA (I)", 240, 232, "7 200"), ("Achats de marchandises", 46, 234, ""), ("Variation de stock (marchandises)", 46, 236, ""),
            ("Achats de matières premières et autres approvisionnements", 46, 238, ""), ("Variation de stock (matières premières et approvisionnements)", 46, 240, ""),
        ];
        var y = 600.0 + (11 * haut.Length);
        foreach (var (libelle, x, code, montant) in haut)
        {
            p.Add((x, y, libelle));
            p.Add((486, y, code.ToString(CultureInfo.InvariantCulture)));
            if (montant.Length > 0)
            {
                p.Add(Droite(y, montant));
            }

            y -= 11;
        }

        // Lignes 242 à 270 : positions de l'empreinte de la page 20.
        p.Add((46, 600, "Autres charges externes"));
        p.Add((240, 600, "dont crédit-bail mobilier"));
        p.Add((381, 600, "immobilier"));
        p.Add((486, 600, "242"));
        p.Add(Droite(600, "920"));

        p.Add((46, 589, "Impôts, taxes et versements assimilés"));
        p.Add((297, 589, "(dont taxe pro., CFE et CVAE)"));
        p.Add((416, 589, "243"));
        p.Add((486, 589, "244"));
        p.Add(Droite(589, Montant244));

        p.Add((46, 578, "Rémunérations du personnel"));
        p.Add((486, 578, "250"));

        p.Add((46, 566, "Cotisations sociales"));
        p.Add((298, 566, "dont cotisation perso. de l’exploitant"));
        p.Add((416, 566, "251"));
        p.Add((486, 566, "252"));

        p.Add((46, 555, "Dotations aux amortissements"));
        p.Add((169, 555, "dont amortissement du fonds de commerce en application de l’article 39, 1-2°, al.2 du CGI"));
        p.Add((416, 555, "255"));
        p.Add((486, 555, "254"));
        p.Add(Droite(555, "1 440"));

        p.Add((46, 544, "Dotations aux dépréciations"));
        p.Add((486, 544, "256"));

        p.Add((46, 527, "Autres charges"));
        if (CodeSurLigneDuLibelle.Length > 0)
        {
            p.Add((416, 527, CodeSurLigneDuLibelle));
        }

        if (TexteSurLigneDuLibelle.Length > 0)
        {
            p.Add((300, 527, TexteSurLigneDuLibelle));
        }

        p.Add((99, 533, "Dont provisions fiscales pour implant. commerciales à l'étranger"));
        p.Add((416, 533, "259"));
        p.Add((486, YCode262, "262"));
        if (CodeApres262.Length > 0)
        {
            p.Add((515, YCode262, CodeApres262));
        }

        if (TexteApres262.Length > 0)
        {
            p.Add((503, YCode262, TexteApres262));
        }

        if (Montant262.Length > 0)
        {
            p.Add(Droite(YMontant262, Montant262));
        }

        p.Add((99, 521, "Dont cotisations versées aux org. syndicales et professionnelles"));
        p.Add((416, 521, "260"));
        if (Code262AussiSurSousLigneBasse)
        {
            p.Add((486, 521, "262"));
        }

        p.Add((378, 510, "Total des charges d'exploitation (II)"));
        p.Add((486, 510, "264"));
        p.Add(Droite(510, Montant264));

        p.Add((46, 499, "1 - Résultat d'exploitation (I - II)"));
        p.Add((486, 499, "270"));
        p.Add(Droite(499, Montant270));

        // Lignes 280 à 310 : sous la ligne 270 (non relevées sur l'empreinte transmise).
        (string Libelle, int Code, string Montant)[] bas =
        [
            ("Produits financiers", 280, ""), ("Produits exceptionnels", 290, ""), ("Charges financières", 294, "900"), ("Charges exceptionnelles", 300, ""), ("Impôt sur les bénéfices", 306, ""),
            ("2 - Bénéfice ou perte : produits (I + III + IV) - charges (II + V + VI + VII)", 310, Montant310),
        ];
        y = 488;
        foreach (var (libelle, code, montant) in bas)
        {
            p.Add((46, y, libelle));
            p.Add((486, y, code.ToString(CultureInfo.InvariantCulture)));
            if (montant.Length > 0)
            {
                p.Add(Droite(y, montant));
            }

            y -= 11;
        }

        return p;
    }

    internal byte[] Pdf() => PdfDeTest.PositionneWinAnsi([.. PageB()], [.. new LiasseFictive().PageC()]);

    internal ResultatLecture Lire() => LiasseFictive.Lire(Pdf());
}
