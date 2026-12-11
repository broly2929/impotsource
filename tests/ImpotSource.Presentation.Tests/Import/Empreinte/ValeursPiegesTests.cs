using System.Text;
using System.Text.RegularExpressions;
using ImpotSource.Presentation.Import.Empreinte;

namespace ImpotSource.Presentation.Tests.Import.Empreinte;

/// <summary>
/// Valeurs pièges de l'empreinte (D54, format 6 : D55), sur des PDF fictifs générés en mémoire (aucun PDF versionné) : un PDF par type de document (déclaration, avis IR, avis de taxe foncière,
/// liasse 2033-B/C avec codes de ligne, bilan de cabinet), qui mêle des libellés réalistes et des pièges (noms, IBAN, numéro fiscal, référence d'avis, adresse, e-mail, téléphone, dates,
/// montants à séparateurs variés, montant égal à un code de ligne). Aucun piège, aucune suite d'au moins deux chiffres et aucun chiffre hors des codes de case alphanumériques ne doit
/// subsister ; les libellés repères et les positions doivent rester.
/// </summary>
public class ValeursPiegesTests
{
    private const char Nbsp = (char)0x00A0;

    private static readonly double[] Colonnes = [40, 300, 420, 500];

    /// <summary>Page fictive : chaque ligne est une suite de segments rangés en colonnes (rupture d'espacement entre segments), y décroissant.</summary>
    private static (double X, double Y, string Texte)[] Page(params string[][] lignes)
    {
        var elements = new List<(double, double, string)>();
        var y = 800.0;
        foreach (var segments in lignes)
        {
            for (var i = 0; i < segments.Length; i++)
            {
                elements.Add((Colonnes[i], y, segments[i]));
            }

            y -= 14;
        }

        return [.. elements];
    }

    // Pièges communs : texte exact tel qu'il est imprimé dans les PDF ci-dessous.
    private static readonly string Iban = "FR76 3000 6000 0112 3456 7890 189";
    private static readonly string NumeroFiscal = "1234567890123";
    private static readonly string ReferenceAvis = "2612 9876 5432 100";
    private static readonly string Adresse = "12 rue des Lilas 75012 PARIS";
    private static readonly string Email = "marcelline.dupontel@exemple.invalid";
    private static readonly string Telephone = "06 12 34 56 78";

    /// <summary>Textes (sous-chaînes, casse indifférente) qui ne doivent jamais apparaître dans une empreinte.</summary>
    private static readonly string[] Interdits =
    [
        "DUPONTEL", "Marcelline", "Jean-Baptiste", "Baptiste", "ROUQUIER", "Rouquier", "FR76", "3000", "7890", "189", NumeroFiscal, "9876", "Lilas", "75012", "PARIS", "exemple", "invalid",
        "31/07/2026", "15 septembre 2026", "septembre", "2026", "12 345,67", "1 234 567", "12345", "234", "420", "136", "06 12", "5678", "Cabinet", "ASSOCIES", "Associés",
    ];

    private static string Empreinte(params (double X, double Y, string Texte)[][] pages) => GenerateurEmpreinte.Produire(PdfDeTest.PositionneWinAnsi(pages), "0.0.0");

    /// <summary>Corps de l'empreinte : sans l'en-tête et sans le bloc « Polices » (testé à part : il porte des chiffres d'alias, de type et de décompte).</summary>
    private static string Corps(string empreinte)
    {
        var sansBloc = empreinte.Contains("=== polices ===", StringComparison.Ordinal) ? empreinte[..empreinte.IndexOf("=== polices ===", StringComparison.Ordinal)] : empreinte;
        return string.Join("\n", sansBloc.Split('\n').Where(l => !l.StartsWith('#')));
    }

    /// <summary>Texte des segments seulement : sans titres de page, « [y=…] », « [x=…] », positions de glyphe ni « {police=…} ».</summary>
    private static string Textes(string empreinte)
    {
        var lignes = string.Join("\n", Corps(empreinte).Split('\n').Where(l => !l.StartsWith("===", StringComparison.Ordinal)));
        return Regex.Replace(lignes, @"\[[xy]=-?\d+\]|\{x=-?\d+\.\d y=-?\d+\.\d\}|\{police=[^}]*\}", string.Empty);
    }

    private static void ControlerPieges(string empreinte, params string[] reperes)
    {
        var textes = Textes(empreinte);
        var plat = textes.Replace(Nbsp, ' ').Replace((char)0x202F, ' ');

        foreach (var interdit in Interdits.Concat([Iban, ReferenceAvis, Adresse, Email, Telephone]))
        {
            Assert.False(plat.Contains(interdit, StringComparison.OrdinalIgnoreCase), "piège présent dans l'empreinte : " + interdit);
        }

        // Aucun chiffre hors des codes de case alphanumériques admis : on retire les jetons {N}, les espaces visibles et les codes (« 1AJ », « 7UD »…), plus rien ne doit rester.
        var sansJetons = Regex.Replace(textes.Replace("{N}", " ", StringComparison.Ordinal), @"\{U\+[0-9A-F]{4,6}\}", " ");
        var sansCodes = Regex.Replace(sansJetons, @"(?<![\p{L}\p{N}])[0-9][A-Z]{2}(?![\p{L}\p{N}])", " ");
        Assert.DoesNotMatch(@"[0-9]{2,}", sansCodes);
        Assert.DoesNotMatch(@"\p{N}", sansCodes);
        Assert.Empty(ControleSortie.Violations(textes));

        // Les codes numériques ne sont pas des codes de case : « 420 » et « 136 » ont disparu, y compris quand un montant leur est égal.
        Assert.DoesNotMatch(@"(?<![\p{L}\p{N}])(420|136)(?![\p{L}\p{N}])", plat);
        Assert.Contains("{N}", textes, StringComparison.Ordinal);

        // Libellés repères conservés, positions présentes.
        foreach (var repere in reperes)
        {
            Assert.Contains(repere, textes, StringComparison.Ordinal);
        }

        Assert.Matches(@"\[y=\d{3}\] \[x=040\] ", empreinte);
        Assert.Matches(@"\[x=300\] ", empreinte);
        Assert.Contains("=== page 1 ===", empreinte, StringComparison.Ordinal);
        Assert.Contains("(format 6)", empreinte, StringComparison.Ordinal);

        // Bloc « Polices » (D55) : une seule police standard, aucun glyphe non résolu, aucune séquence de glyphes ni donnée du document.
        Assert.Equal("=== polices ===\nHelvetica ; type Type1 ; ToUnicode non ; glyphes non résolus 0 ; noms : 0 ; sans nom : non ; rejetés : 0\n", empreinte[empreinte.IndexOf("=== polices ===", StringComparison.Ordinal)..]);
    }

    [Fact]
    public void Declaration()
    {
        var empreinte = Empreinte(Page(
            ["FOYER FICTIF - Déclaration des revenus 2025"],
            ["Numéro fiscal", NumeroFiscal],
            ["Référence de l'avis", ReferenceAvis],
            ["Nom et prénom", "DUPONTEL Marcelline"],
            ["Adresse", Adresse],
            ["Courriel", Email, Telephone],
            ["Date de naissance", "31/07/2026", "15 septembre 2026"],
            ["Situation de famille", "Célibataire"],
            ["1AJ Salaires - Déclarant 1", "12" + Nbsp + "345,67 €", "(1 234 567)"],
            ["IBAN", Iban],
            ["Rouquier Jean-Baptiste ROUQUIER"]));

        ControlerPieges(empreinte, "Déclaration des revenus", "Numéro fiscal", "Référence de l'avis", "Situation de famille", "Célibataire", "1AJ Salaires - Déclarant {N}");
    }

    [Fact]
    public void Avis_d_impot_sur_le_revenu()
    {
        var empreinte = Empreinte(Page(
            ["Avis d'impôt 2026 sur les revenus 2025", "N° fiscal " + NumeroFiscal],
            ["Référence de l'avis d'impôt", ReferenceAvis],
            ["Monsieur Jean-Baptiste ROUQUIER", "Madame DUPONTEL Marcelline"],
            [Adresse],
            ["Revenu fiscal de référence", "42" + (char)0x202F + "000 €"],
            ["Nombre de parts", "2,5"],
            ["Montant de votre impôt sur le revenu net avant corrections", "-1 234,56 €", "136"],
            ["Taux de prélèvement", "7,5 %", "420"],
            ["Reste à payer", "(420,00) €", "Date limite : 15 septembre 2026"],
            ["Prélèvement sur le compte " + Iban],
            ["Contact", Email, Telephone],
            ["Fait le", "31/07/2026"]));

        ControlerPieges(empreinte, "Revenu fiscal de référence", "Nombre de parts", "Montant de votre impôt", "Taux de prélèvement", "Reste à payer");
    }

    [Fact]
    public void Avis_de_taxe_fonciere()
    {
        var empreinte = Empreinte(Page(
            ["Avis d'impôt 2026 - Taxe foncière sur les propriétés bâties", "Date : 31/07/2026"],
            ["Référence de l'avis", ReferenceAvis, "N° fiscal " + NumeroFiscal],
            ["Propriétaire", "DUPONTEL Marcelline"],
            ["Désignation du bien", Adresse],
            ["Valeur locative cadastrale", "7" + Nbsp + "654 €", "Base nette 3 827"],
            ["Taxe foncière", "Commune", "Taux 38,25 %", "1 234 €"],
            ["Taxe d'enlèvement des ordures ménagères", "Taux 9,36 %", "420 €"],
            ["Taxe spéciale d'équipement", "136 €"],
            ["Frais de gestion de la fiscalité locale", "12,50"],
            ["Syndicat", "Intercommunalité", "Prélèvement 06 12 34 56 78"],
            ["Courriel", Email, "IBAN " + Iban]));

        ControlerPieges(empreinte, "Taxe foncière", "Taxe d'enlèvement des ordures ménagères", "Valeur locative cadastrale", "Taxe spéciale d'équipement", "Frais de gestion de la fiscalité locale");
    }

    [Fact]
    public void Liasse_2033_B_et_C_avec_codes_de_ligne()
    {
        var empreinte = Empreinte(
            Page(
                ["Cerfa 2033-B-SD - Compte de résultat simplifié de l'exercice 2025", "Numéro fiscal " + NumeroFiscal],
                ["Entreprise", "DUPONTEL Marcelline", Adresse],
                ["Production vendue : services", "232", "420"],
                ["Impôts, taxes et versements assimilés", "136", "6" + Nbsp + "789"],
                ["Dotations aux amortissements", "136", "1 234 567"],
                ["Bénéfice ou perte", "420", "12" + (char)0x202F + "345,67"]),
            Page(
                ["Cerfa 2033-C-SD - Immobilisations et amortissements"],
                ["Terrains", "136", "42" + Nbsp + "000"],
                ["Constructions", "420", "(210" + Nbsp + "000)"],
                ["Installations générales, agencements, aménagements divers", "214", "420"],
                ["Augmentations", "Diminutions", "Cumul début d'exercice"],
                ["Courriel", Email, Telephone]));

        ControlerPieges(empreinte, "Terrains", "Constructions", "Dotations aux amortissements", "Bénéfice ou perte", "Immobilisations et amortissements", "Installations générales, agencements, aménagements divers");
        Assert.Contains("=== page 2 ===", empreinte, StringComparison.Ordinal);
    }

    [Fact]
    public void Bilan_de_cabinet()
    {
        var empreinte = Empreinte(Page(
            ["Cabinet Rouquier & Associés - Bilan simplifié au 31/12/2025", Email],
            ["Client : DUPONTEL Marcelline", Adresse, Telephone],
            ["ACTIF", "Brut", "Amortissements", "Net"],
            ["Immobilisations corporelles"],
            ["Terrains", "42" + Nbsp + "000", "0", "42" + Nbsp + "000"],
            ["Constructions", "210 000", "21" + (char)0x202F + "000", "189 000"],
            ["PASSIF", "Capital", "Emprunts et dettes", "Fiscalité locale"],
            ["Capitaux propres", "136", "420,00"],
            ["Résultat de l'exercice", "12 345,67", "(1 234 567)"],
            ["Compte bancaire", Iban, "Dossier " + ReferenceAvis, "Édité le 15 septembre 2026"]));

        ControlerPieges(empreinte, "Bilan simplifié", "ACTIF", "Immobilisations corporelles", "Terrains", "Constructions", "Capital", "Résultat de l'exercice", "Amortissements");
    }
}
