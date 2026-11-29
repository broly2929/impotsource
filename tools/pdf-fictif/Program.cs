using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UglyToad.PdfPig;

namespace ImpotSource.OutilPdfFictif;

/// <summary>
/// Régénère les PDF fictifs de <c>tests/ImpotSource.Presentation.Tests/Import/PdfFictifs/</c> (D32, J13).
/// Usage : <c>dotnet run --project tools/pdf-fictif [-- [--sortie DOSSIER] [--golden DOSSIER] [--verifier]]</c>.
/// Sans option : écrit les fixtures dans le dossier versionné. <c>--verifier</c> : n'écrit rien, échoue (code 1) si un fichier diffère, manque ou est en trop.
/// </summary>
internal static class Program
{
    private const string DossierFixtures = "tests/ImpotSource.Presentation.Tests/Import/PdfFictifs";
    private const string DossierGolden = "tests/ImpotSource.Core.Tests/Golden/2025";

    private static int Main(string[] args)
    {
        string? sortie = null;
        string? golden = null;
        var verifier = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--sortie" when i + 1 < args.Length:
                    sortie = args[++i];
                    break;
                case "--golden" when i + 1 < args.Length:
                    golden = args[++i];
                    break;
                case "--verifier":
                    verifier = true;
                    break;
                default:
                    Console.Error.WriteLine("Option inconnue ou incomplète : " + args[i]);
                    return 2;
            }
        }

        var racine = Racine();
        sortie ??= Path.Combine(racine, DossierFixtures);
        golden ??= Path.Combine(racine, DossierGolden);

        var fixtures = GenerateurPdf.Fixtures(golden);
        foreach (var f in fixtures.Where(f => !f.NomFichier.StartsWith("erreur-", StringComparison.Ordinal)))
        {
            ControlerRelecture(f);
        }

        return verifier ? Verifier(sortie, fixtures) : Ecrire(sortie, fixtures);
    }

    private static int Ecrire(string sortie, IReadOnlyList<PdfFictif> fixtures)
    {
        Directory.CreateDirectory(sortie);
        foreach (var f in fixtures)
        {
            File.WriteAllBytes(Path.Combine(sortie, f.NomFichier), f.Octets);
            Console.WriteLine($"{f.NomFichier} ({f.Octets.Length} octets)");
        }

        var orphelins = Directory.EnumerateFiles(sortie, "*.pdf").Select(Path.GetFileName).Where(n => fixtures.All(f => f.NomFichier != n)).ToList();
        foreach (var o in orphelins)
        {
            Console.Error.WriteLine("Fichier en trop (non généré, à supprimer à la main) : " + o);
        }

        return 0;
    }

    private static int Verifier(string sortie, IReadOnlyList<PdfFictif> fixtures)
    {
        var ecarts = 0;
        foreach (var f in fixtures)
        {
            var chemin = Path.Combine(sortie, f.NomFichier);
            if (!File.Exists(chemin))
            {
                Console.Error.WriteLine("Manquant : " + f.NomFichier);
                ecarts++;
            }
            else if (!File.ReadAllBytes(chemin).AsSpan().SequenceEqual(f.Octets))
            {
                Console.Error.WriteLine("Différent : " + f.NomFichier);
                ecarts++;
            }
        }

        foreach (var n in Directory.Exists(sortie) ? Directory.EnumerateFiles(sortie, "*.pdf").Select(Path.GetFileName).Where(n => fixtures.All(f => f.NomFichier != n)) : [])
        {
            Console.Error.WriteLine("En trop : " + n);
            ecarts++;
        }

        Console.WriteLine(ecarts == 0 ? $"OK : {fixtures.Count} fixtures identiques." : $"{ecarts} écart(s).");
        return ecarts == 0 ? 0 : 1;
    }

    /// <summary>Contrôle de relecture : PdfPig lit chaque PDF généré et la mention figure sur chaque page.</summary>
    private static void ControlerRelecture(PdfFictif f)
    {
        using var document = PdfDocument.Open(f.Octets);
        if (document.NumberOfPages == 0)
        {
            throw new InvalidOperationException(f.NomFichier + " : aucune page.");
        }

        foreach (var page in document.GetPages())
        {
            if (!page.Text.Contains("FOYER FICTIF", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"{f.NomFichier} page {page.Number} : mention « FOYER FICTIF » absente.");
            }
        }
    }

    private static string Racine()
    {
        var dossier = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dossier is not null && !File.Exists(Path.Combine(dossier.FullName, "ImpotSource.sln")))
        {
            dossier = dossier.Parent;
        }

        return dossier?.FullName ?? throw new InvalidOperationException("Racine du dépôt introuvable (ImpotSource.sln) : lancer depuis le dépôt, ou passer --sortie et --golden.");
    }
}
