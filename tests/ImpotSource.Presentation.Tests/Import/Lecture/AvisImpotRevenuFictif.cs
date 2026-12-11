using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Avis d'impôt sur le revenu <b>fictif</b> généré en mémoire (J39, étape 1, passe A) : trois pages à la mise en page relevée sur l'empreinte anonymisée d'un avis réel (hors dépôt ; coordonnées PDF en points, y vers le haut,
/// page de 595 × 842). Page 1 : titre « Impôt sur les revenus de AAAA », texte explicatif à nombres, « vous reste à payer ». Page 2 : « Détail des revenus » (colonnes « Décl. 1 », « Décl. 2 », « Total », renvois surélevés de 3
/// points, signes isolés). Page 3 : « Revenu fiscal de référence » (renvoi surélevé), bloc des déficits (nombre de lignes variable), bloc « PLAFOND EPARGNE RETRAITE » (deux colonnes, signes « + » et « = »), « PRELEVEMENT A LA »
/// sans taux, « AUTRES » avec deux lignes « Taux … d'imposition » suivies de lignes d'explication à nombres. <b>Tous les montants, mots et taux sont inventés</b> ; les mots que la source masque sont remplacés par des mots
/// inventés (« zorg ») ; aucun PDF n'est versionné.
/// </summary>
internal sealed class AvisImpotRevenuFictif
{
    internal const string IdDescripteur = "avis-impot-revenu-2026";

    /// <summary>Mot inventé qui tient la place d'un mot que la source masque.</summary>
    internal const string Masque = "zorg";

    /// <summary>Année des revenus imprimée dans « Impôt sur les revenus de AAAA ».</summary>
    internal int Annee { get; set; } = 2025;

    /// <summary>Année de l'en-tête des déficits « en AAAA à … en AAAA » (première année) ; nulle : année de l'avis + 1.</summary>
    internal int? AnneeEnTeteDeficits { get; set; }

    /// <summary>Faux : le titre du bloc des déficits et ses lignes sont absents de la page 3.</summary>
    internal bool AvecBlocDeficits { get; set; } = true;

    /// <summary>Faux : la ligne d'en-tête « en AAAA à … en AAAA » est absente du bloc des déficits.</summary>
    internal bool AvecEnTeteDeficits { get; set; } = true;

    /// <summary>Lignes « déficits … de l'année Y » : année d'origine et montant imprimé (texte), dans l'ordre d'impression.</summary>
    internal List<(int Annee, string Montant)> Deficits { get; } = [(2021, "1 200"), (2022, "3 400"), (2023, "560"), (2024, "7 800")];

    /// <summary>Faux : les points de conduite du libellé des déficits sont collés à l'année (« 2021........ »), sinon séparés par une espace.</summary>
    internal bool PointsCollesALAnnee { get; set; } = true;

    internal string Rfr { get; set; } = "45 678";

    /// <summary>Années des versements (« Plafond total de AAAA », « Plafond … cotisations … en AAAA ») ; nulle : année de l'avis + 1.</summary>
    internal int? AnneeCotisations { get; set; }

    /// <summary>Colonnes du plafond (déclarant 1, déclarant 2) ; texte vide : la case n'imprime rien.</summary>
    internal sealed class LignePlafond
    {
        internal string[] Total { get; set; } = ["12 000", "11 000"];

        internal string[] NonUtilise1 { get; set; } = ["1 000", "2 000"];

        internal string[] NonUtilise2 { get; set; } = ["2 000", "1 500"];

        internal string[] NonUtilise3 { get; set; } = ["3 000", "500"];

        internal string[] SurLesRevenus { get; set; } = ["4 000", "3 000"];

        internal string[] Cotisations { get; set; } = ["10 000", "7 000"];
    }

    internal LignePlafond Plafond { get; } = new();

    /// <summary>Faux : le bloc plafond n'imprime aucun montant (toutes les cases vides).</summary>
    internal bool PlafondVide { get; set; }

    /// <summary>Faux : l'en-tête « Décl. 2 » n'est pas imprimé alors que les montants de la seconde colonne le sont (en-tête non repérable).</summary>
    internal bool AvecEnTeteDeclarant2 { get; set; } = true;

    /// <summary>Vrai : le libellé « Plafond pour les cotisations … » n'imprime pas son année.</summary>
    internal bool AnneeCotisationsAbsente { get; set; }

    /// <summary>Faux : la seconde colonne du plafond n'imprime rien (foyer d'un seul déclarant : l'en-tête « Décl. 2 » est absent aussi).</summary>
    internal bool DeuxDeclarants { get; set; } = true;

    internal string TauxPremier { get; set; } = "12,5%";

    internal string TauxSecond { get; set; } = "30%";

    /// <summary>Lignes d'explication sous chaque taux (texte et nombres) ; elles ne doivent jamais être lues comme des valeurs.</summary>
    internal string[] ExplicationPremier { get; set; } = ["Ce taux est le rapport entre l'impôt de 1 234 € et le revenu de 9 876 € pour 2025", "soit un impôt de 1 234 € sur 9 876 €"];

    internal string[] ExplicationSecond { get; set; } = ["Ce taux s'applique à la tranche de 29 315 € à 83 823 € pour 2025", "Une tranche de 11 497 € est imposée à 11 %"];

    /// <summary>Faux : la page 3 n'a ni « PRELEVEMENT A LA » ni « AUTRES » (aucune ligne de taux).</summary>
    internal bool AvecTaux { get; set; } = true;

    /// <summary>Éléments supplémentaires de la page 3 (par exemple un nombre égaré).</summary>
    internal List<(double X, double Y, string Texte)> Parasites { get; } = [];

    // --- J39b : cadre de la situation (page 2), impôt net (page 2), récapitulatif (page 3) ------------------------------------------------------
    // Positions inventées à partir des seules abscisses relevées par Broly sur son avis (aucun intitulé du cadre n'est lisible dans le PDF) : un entier sous « enfants mineurs ou handicapés (résidence exclusive) » à x = 153,
    // le nombre de parts à virgule sous « NOMBRE DE PARTS » à x = 497 ; les autres colonnes du cadre ont des abscisses INCONNUES : les positions des tests sont inventées et jamais égales à 153 ou 497.

    /// <summary>Abscisse de l'entier de la rangée de valeurs sous les enfants mineurs ou handicapés en résidence exclusive (relevée une fois).</summary>
    internal const double XEntierResidenceExclusive = 153;

    /// <summary>Abscisse du nombre à virgule de la rangée de valeurs sous « NOMBRE DE PARTS » (relevée une fois).</summary>
    internal const double XParts = 497;

    /// <summary>Vrai : le haut de la page 2 imprime le cadre de la situation (pagination, déclarants, lettre de situation, rangée de valeurs).</summary>
    internal bool AvecSituation { get; set; }

    /// <summary>Lettre de situation imprimée seule dans le cadre de la situation (« M » : marié).</summary>
    internal string SituationLue { get; set; } = "M";

    /// <summary>Nombre de parts imprimé sous « NOMBRE DE PARTS » (texte, par exemple « 2,00 ») ; nul : absent de la rangée.</summary>
    internal string? Parts { get; set; } = "2,00";

    /// <summary>Position du nombre de parts (points) ; par défaut celle relevée.</summary>
    internal double XDesParts { get; set; } = XParts;

    /// <summary>Entier imprimé à la position de la résidence exclusive (x = 153) ; nul : absent.</summary>
    internal string? EnfantsResidenceExclusive { get; set; }

    /// <summary>Autres nombres de la rangée de valeurs (position inventée, texte) : colonnes dont l'abscisse n'est pas connue.</summary>
    internal List<(double X, string Texte)> AutresNombresDeLaRangee { get; } = [];

    /// <summary>Faux : la rangée de valeurs est absente du cadre de la situation.</summary>
    internal bool AvecRangeeDeValeurs { get; set; } = true;

    /// <summary>Une seconde ligne portant un nombre à virgule dans le cadre (nombre inventé à la position donnée), pour tester l'ambiguïté entre lignes.</summary>
    internal (double X, double Y, string Texte)? SecondeLigneADecimaux { get; set; }

    /// <summary>Faux : la ligne « Total de l'impôt sur le revenu net » est absente de la page 2.</summary>
    internal bool AvecImpotNet { get; set; } = true;

    /// <summary>Montant imprimé dans la colonne « Total » de « Total de l'impôt sur le revenu net » ; nul : aucun montant (libellé seul).</summary>
    internal string? ImpotNetTotal { get; set; } = "4 100";

    /// <summary>Vrai : le libellé « Total de l'impôt sur le revenu net » est collé à ses points de conduite en un seul mot (« net………… »).</summary>
    internal bool PointsCollesALImpotNet { get; set; }

    /// <summary>Nombre inventé placé dans la colonne Total de la ligne-titre « IMPOT NET » (qui n'a jamais de montant) ; nul : aucun.</summary>
    internal string? NombreSurLeTitreImpotNet { get; set; }

    /// <summary>Vrai : la page 3 imprime le repère « >>> … de votre avis » puis « Impôt sur le revenu AAAA dû » et les lignes de solde (non lues).</summary>
    internal bool AvecRecapitulatif { get; set; }

    /// <summary>Montant imprimé à droite de « Impôt sur le revenu AAAA dû » (x = 508) ; nul : aucun montant.</summary>
    internal string? ImpotDu { get; set; } = "4 100";

    // --- J54, étape 2a : « Détail des revenus » à deux déclarants (foyer FICTIF, aucun montant réel) -----------------------------------------------------------
    // Positions inventées à partir de la structure relevée une fois (libellés à gauche x ≈ 15 ; colonnes Décl. 1 x ≈ 255-270, Décl. 2 x ≈ 337-350, colonne intermédiaire x ≈ 413-430, Total x ≈ 490-516 ;
    // un montant négatif s'écrit « - » à l'abscisse de la colonne puis le nombre 15 points plus loin). Les libellés des locations meublées sont INVENTÉS : aucune source n'en décrit la mise en page.

    /// <summary>
    /// Ligne du détail des revenus : libellé et texte imprimé dans chaque colonne (vide : rien d'imprimé) ; un texte qui commence par « - » est écrit en deux éléments, le signe puis le nombre, comme sur l'avis relevé.
    /// <paramref name="Intermediaire"/> : texte de la colonne intermédiaire (x = 420), qui n'est jamais une colonne lue.
    /// </summary>
    internal sealed record LigneDetail(string Libelle, string D1, string D2, string Total, string Intermediaire = "");

    /// <summary>Faux : le détail n'est pas celui du foyer fictif du jalon J54 (lignes par défaut de la passe A).</summary>
    internal List<LigneDetail>? Detail { get; set; }

    /// <summary>
    /// Foyer fictif de J54 (situation M, 0DA 1980, 0DB 1982, 0CF 2 ; 1AJ 45 000 ; 1BJ 30 000 ; 1BK 4 000 ; 5NI 5 000 ; 5GJ 1 000 ; 7EA 1 ; 7EC 1 ; 8HV 1 800 ; 8IV 1 200) : les lignes du détail des revenus, le cadre de la situation
    /// (lettre M, 2 enfants, 3,00 parts), le revenu fiscal de référence et l'impôt net. Les nombres sont inventés ; la cohérence interne (66 500, 68 000, 3 438) est celle du foyer fictif.
    /// </summary>
    internal static AvisImpotRevenuFictif FoyerFictifJ54(string masque = Masque)
    {
        var avis = new AvisImpotRevenuFictif
        {
            AvecSituation = true,
            Parts = "3,00",
            EnfantsResidenceExclusive = "2",
            Rfr = "68 000",
            ImpotNetTotal = "3 438",
            ImpotDu = "3 438",
            AvecRecapitulatif = true,
            Detail = LignesDuFoyerFictifJ54(masque),
        };
        return avis;
    }

    /// <summary>
    /// Lignes du détail du foyer fictif, dans la disposition relevée sur un avis réel : un libellé peut tenir sur DEUX lignes (« \n » : le montant est sur la seconde) ; les montants des déficits de location meublée et du forfait de
    /// scolarité sont dans la colonne INTERMÉDIAIRE (x = 420) ; le tableau des réductions a deux lignes d'en-têtes de colonnes (« réduction » au-dessus de la colonne intermédiaire) ; l'impôt au barème est préfixé « * ».
    /// <paramref name="masque"/> : mot qui tient la place d'un mot masqué dans l'empreinte (jamais lu par la lecture).
    /// </summary>
    internal static List<LigneDetail> LignesDuFoyerFictifJ54(string masque = Masque) =>
    [
        new("Salaires", "45 000", "30 000", "75 000"),
        new("Déduction 10 % ou frais réels", "-4 500", "-4 000", "-8 500"),
        new("Salaires, pensions, rentes nettes", "40 500", "26 000", "66 500"),
        new("Revenus des locations meublées\nnon professionnelles " + masque, "-2 500", string.Empty, string.Empty),
        new("Déficits des locations meublées non\nprofessionnelles antérieurs " + masque + " par le foyer", string.Empty, string.Empty, string.Empty, "1 000"),
        new("Revenus des locations meublées\nnon professionnelles imposables", "2 500", string.Empty, string.Empty),
        new("Déficits des locations meublées non\nprofessionnelles antérieurs imputés en 2025", string.Empty, string.Empty, string.Empty, "1 000"),
        new("Revenus des locations meublées non " + masque + ".\timposables du foyer", string.Empty, string.Empty, "1 500"),
        new("Revenu brut global", string.Empty, string.Empty, "68 000"),
        new("Revenu imposable", string.Empty, string.Empty, "68 000"),
        new("Impôt sur les revenus soumis au barème", string.Empty, string.Empty, "*3 652"),
        new("Impôt avant réductions d'impôt", string.Empty, string.Empty, "3 652"),
        new("REDUCTIONS D'IMPOT", string.Empty, string.Empty, string.Empty),
        new(string.Empty, "Montant", "Montant", string.Empty, "Montant"),
        new(string.Empty, masque, masque, string.Empty, "réduction"),
        new("Forfait scolarité : Nombre d'enfants", "1", "1", string.Empty),
        new("Montant de la réduction d'impôt", string.Empty, string.Empty, string.Empty, "214"),
        new("Total des réductions d'impôt", string.Empty, string.Empty, "-214"),
        new("IMPOT NET", string.Empty, string.Empty, string.Empty),
        new("Total de l'impôt sur le revenu net", string.Empty, string.Empty, "3 438"),
        new("Retenue à la source", string.Empty, string.Empty, "3 000"),
    ];

    private static void Cellule(List<(double X, double Y, string Texte)> p, double x, double y, string texte)
    {
        if (texte.Length == 0)
        {
            return;
        }

        if (texte.StartsWith('-') || texte.StartsWith('*'))
        {
            p.Add((x, y, texte[..1]));
            p.Add((x + 15, y, texte[1..]));
        }
        else
        {
            p.Add((x, y, texte));
        }
    }

    /// <summary>Largeur approchée d'un texte (points) en Helvetica 9 points, pour aligner à droite.</summary>
    internal static double Largeur(string texte) => AvisTaxeFonciereFictif.Largeur(texte);

    private static void Points(List<(double X, double Y, string Texte)> p, double x, double y, string libelle)
    {
        p.Add((x, y, libelle));
        p.Add((x + Largeur(libelle) + 4, y, new string('.', 12)));
    }

    private static string Titre(int annee) => "Impôt sur les revenus de " + annee.ToString(System.Globalization.CultureInfo.InvariantCulture);

    internal List<(double X, double Y, string Texte)> PageUn() =>
    [
        (128, 799, Titre(Annee)),
        (15, 770, "Vous reste à payer : 1 234 € avant le 15 septembre"),
        (15, 700, "Échéancier : 1er acompte de 411 € le 15 août, 2e acompte de 411 € le 15 septembre"),
        (15, 120, "Texte explicatif : votre taux de 12,5 % s'applique pour 2025 ; le plafond de 4 399 € est atteint."),
        (15, 109, "Pour 2025, le seuil de 1 500 € et le barème de 11 497 € à 29 315 € figurent sur la notice."),
    ];

    internal List<(double X, double Y, string Texte)> PageDeux()
    {
        var p = new List<(double X, double Y, string Texte)>
        {
            (379, 806, Titre(Annee)),
            (15, 598, "Détail des revenus"),
            (255, 598, "Décl. 1"), (337, 598, "Décl. 2"), (509, 598, "Total"),
        };
        var lignes = new (string Libelle, string A, string B, string Total)[]
        {
            ("Salaires", "30 000", "20 000", "50 000"),
            ("Revenu brut global", "27 000", "18 000", "45 000"),
            ("Revenu imposable", "27 000", "18 000", "45 000"),
            ("Impôt sur les revenus soumis au barème", "2 900", "1 700", "4 600"),
            ("Impôt avant réductions d'impôt", "2 900", "1 700", "4 600"),
            ("REDUCTIONS D'IMPOT", "", "", ""),
            ("Total des réductions d'impôt", "- 500", "", "- 500"),
            ("IMPOT NET", "", "", NombreSurLeTitreImpotNet ?? string.Empty),
            ("Total de l'impôt sur le revenu net", "2 400", "1 700", ImpotNetTotal ?? string.Empty),
        };
        if (!AvecImpotNet)
        {
            lignes = lignes[..^1];
        }

        var y = 578.0;
        var details = Detail ?? [.. lignes.Select(l => new LigneDetail(l.Libelle, l.A, l.B, l.Total))];
        foreach (var (libelleComplet, a, b, total, intermediaire) in details)
        {
            var libelle = libelleComplet;
            if (libelle.Contains('\n', StringComparison.Ordinal))
            {
                // Libellé sur deux lignes : la première sans montant, la seconde (à la même ordonnée que les montants) porte les points de conduite.
                p.Add((15, y, libelle[..libelle.IndexOf('\n', StringComparison.Ordinal)]));
                y -= 11;
                libelle = libelle[(libelle.IndexOf('\n', StringComparison.Ordinal) + 1)..];
            }

            if (libelle.Contains('\t', StringComparison.Ordinal))
            {
                // Libellé long d'une seule ligne : ses derniers mots (après la tabulation) tombent à x = 262, au-delà du début de la colonne Décl. 1 (chevauchement relevé sur l'avis réel).
                var coupe = libelle.IndexOf('\t', StringComparison.Ordinal);
                p.Add((15, y, libelle[..coupe]));
                p.Add((262, y, libelle[(coupe + 1)..]));
            }
            else if (PointsCollesALImpotNet && libelle.StartsWith("Total de l'impôt", StringComparison.Ordinal))
            {
                p.Add((15, y, libelle + new string('.', 12)));
            }
            else
            {
                Points(p, 15, y, libelle);
            }

            if (Detail is not null)
            {
                Cellule(p, 255, y, a);
                Cellule(p, 337, y, b);
                Cellule(p, 420, y, intermediaire);
                Cellule(p, 490, y, total);
            }
            else
            {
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

            y -= 11;
        }

        if (AvecSituation)
        {
            Situation(p);
        }

        p.Add((189, 578 - (3 * 11) + 3, "1"));
        p.Add((15, y - 11, "CALCUL DU SOLDE DE VOTRE IMPOT POUR " + Annee + " :"));
        Points(p, 15, y - 22, "Impôt sur le revenu " + Annee + " dû");
        p.Add((506, y - 22, "4 100"));
        Points(p, 15, y - 33, "Solde d'impôt sur les revenus " + Annee + " :");
        p.Add((506, y - 33, "+ 1 234"));
        return p;
    }

    private void Situation(List<(double X, double Y, string Texte)> p)
    {
        // Pagination (nombres entiers à ne jamais lire), deux lignes « Déclarant n », lettre de situation seule, puis la rangée de valeurs.
        p.Add((58, 790, "1")); p.Add((520, 790, "2")); p.Add((538, 790, "3"));
        p.Add((15, 773, "Déclarant 1 - " + Masque + " de naissance : 01/02/1980"));
        p.Add((15, 762, "Déclarant 2 - " + Masque + " de naissance : 03/04/1982"));
        p.Add((152, 725, SituationLue));
        if (!AvecRangeeDeValeurs)
        {
            return;
        }

        if (EnfantsResidenceExclusive is { } e)
        {
            p.Add((XEntierResidenceExclusive, 673, e));
        }

        foreach (var (x, texte) in AutresNombresDeLaRangee)
        {
            p.Add((x, 673, texte));
        }

        if (Parts is { } parts)
        {
            p.Add((XDesParts, 673, parts));
        }

        if (SecondeLigneADecimaux is { } t)
        {
            p.Add(t);
        }
    }

    internal List<(double X, double Y, string Texte)> PageTrois()
    {
        var p = new List<(double X, double Y, string Texte)> { (379, 806, Titre(Annee)) };
        Points(p, 15, 675, "Revenu fiscal de référence");
        p.Add((138, 678, "N"));
        p.Add((503, 675, Rfr));

        var anneeAvis = Annee + 1;
        var y = 642.0;
        if (AvecBlocDeficits)
        {
            p.Add((15, y, "Déficits des locations meublées non professionnelles non"));
            p.Add((15, y - 11, "imputés à " + Masque + " sur la déclaration de vos revenus " + Masque));
            y -= 22;
            if (AvecEnTeteDeficits)
            {
                p.Add((15, y, "en " + (AnneeEnTeteDeficits ?? anneeAvis) + " à " + Masque + " en " + (anneeAvis + 1)));
                p.Add((138, y + 3, "1"));
            }

            y -= 11;
            foreach (var (an, montant) in Deficits)
            {
                var libelle = "déficits " + Masque + " de l'année " + an;
                if (PointsCollesALAnnee)
                {
                    p.Add((15, y, libelle + "........"));
                }
                else
                {
                    p.Add((15, y, libelle));
                    p.Add((15 + Largeur(libelle) + 4, y, "........"));
                }

                p.Add((511, y, montant));
                y -= 11;
            }
        }

        // Le bloc plafond est décalé d'autant de lignes que le bloc des déficits en compte de plus que les quatre de l'avis relevé.
        var y0 = 554.0 - (11 * Math.Max(0, Deficits.Count - 4));
        var versements = AnneeCotisations ?? anneeAvis;
        p.Add((15, y0, "PLAFOND EPARGNE RETRAITE"));
        p.Add((15, y0 - 11, "Le plafond " + Masque + " pour la " + Masque + " des"));
        p.Add((15, y0 - 22, "cotisations " + Masque + " en " + versements + ", pour la"));
        p.Add((15, y0 - 33, "déclaration des revenus à " + Masque + " en " + (versements + 1) + " " + Masque + " de :"));
        p.Add((337, y0 - 44, "Décl. 1"));
        if (DeuxDeclarants && AvecEnTeteDeclarant2)
        {
            p.Add((417, y0 - 44, "Décl. 2"));
        }

        void Ligne(double dy, string signe, string libelle, string[] valeurs)
        {
            p.Add((15, y0 - dy, libelle));
            if (signe.Length > 0)
            {
                p.Add((328, y0 - dy, signe));
            }

            for (var i = 0; i < valeurs.Length; i++)
            {
                if (PlafondVide || valeurs[i].Length == 0 || (i == 1 && !DeuxDeclarants))
                {
                    continue;
                }

                p.Add((i == 0 ? 340 : 420, y0 - dy, valeurs[i]));
            }
        }

        Ligne(55, string.Empty, "Plafond total de " + versements, Plafond.Total);
        Ligne(77, string.Empty, "Plafond non " + Masque + " pour les revenus de " + (Annee - 2), Plafond.NonUtilise1);
        Ligne(88, "+", "Plafond non " + Masque + " pour les revenus de " + (Annee - 1), Plafond.NonUtilise2);
        Ligne(99, "+", "Plafond non " + Masque + " pour les revenus de " + Annee, Plafond.NonUtilise3);
        Ligne(110, "+", "Plafond " + Masque + " sur les revenus de " + Annee, Plafond.SurLesRevenus);
        Ligne(132, "=", "Plafond pour les cotisations " + Masque + (AnneeCotisationsAbsente ? string.Empty : " en " + versements), Plafond.Cotisations);
        p.Add((15, y0 - 143, new string('-', 40)));

        if (AvecTaux)
        {
            p.Add((15, y0 - 176, "PRELEVEMENT A LA " + Masque + " " + anneeAvis));
            p.Add((15, y0 - 187, "Votre taux n'est pas imprimé ici : consultez votre espace en ligne."));
            var yTaux = y0 - 264;
            p.Add((15, yTaux + 12, "AUTRES " + Masque));
            Taux(p, yTaux, "Taux alpha d'imposition", TauxPremier, ExplicationPremier);
            Taux(p, yTaux - 88, "Taux beta d'imposition", TauxSecond, ExplicationSecond);
        }

        if (AvecRecapitulatif)
        {
            p.Add((15, 730, ">>> " + Masque + " de votre avis"));
            Points(p, 15, 708, "Impôt sur le revenu " + Annee + " dû");
            p.Add((136, 711, "1"));
            p.Add((143, 708, ":"));
            if (ImpotDu is { } du)
            {
                p.Add((508, 708, du));
            }

            p.Add((15, 700, "Retenue à la " + Masque + " prélevée en " + Annee + "........"));
            p.Add((508, 700, "- 777"));
            p.Add((15, 692, "Solde d'impôt sur les revenus " + Annee + " :........."));
            p.Add((511, 692, "321"));
            p.Add((15, 684, "TOTAL DE VOTRE IMPOSITION NETTE " + Masque + " A PAYER"));
            p.Add((511, 684, "654"));
        }

        p.AddRange(Parasites);
        return p;
    }

    private static void Taux(List<(double X, double Y, string Texte)> p, double y, string libelle, string valeur, string[] explication)
    {
        p.Add((15, y, libelle + "......."));
        p.Add((255, y, valeur));
        var yy = y - 11;
        foreach (var ligne in explication)
        {
            p.Add((15, yy, ligne));
            yy -= 11;
        }
    }

    internal byte[] Pdf() => PdfDeTest.PositionneWinAnsi([.. PageUn()], [.. PageDeux()], [.. PageTrois()]);

    internal static DescripteurDocument Descripteur() => RegistreDescripteurs.Tous().Single(d => d.Id == IdDescripteur);

    internal ExtractionMots Extraction() => ExtracteurPdf.ExtraireMotsDiagnostiques(Pdf());
}
