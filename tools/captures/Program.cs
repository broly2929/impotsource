using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using ImpotSource.App;
using ImpotSource.Presentation.Captures;

namespace ImpotSource.OutilCaptures;

/// <summary>
/// Outil de captures d'écran (J42, étape 3) : <c>--sortie &lt;dossier&gt; --pdf &lt;dossier des PDF fictifs&gt;</c>. Écrit une image par écran et par taille du plan (PlanCaptures) et un index.txt (fichier, écran, taille, foyer, source).
/// Chaque capture a son propre try/catch : une capture ratée est notée dans l'index et n'arrête pas les autres. Code de sortie 0 si au moins une image est écrite, 1 sinon, 2 si les arguments sont invalides.
/// Aucune boîte de message, aucun sélecteur de fichier, aucun dossier de l'utilisateur : seuls le dossier de sortie et le dossier des PDF fictifs, passés en arguments, sont touchés.
/// </summary>
internal static class Program
{
    private static readonly TimeSpan DelaiChienDeGarde = TimeSpan.FromSeconds(240);
    private static readonly object Verrou = new();
    private static readonly ManualResetEventSlim Termine = new(false);
    private static string _dossierIndex = string.Empty;
    private static bool _nonCapturesEcrites;
    private static int _ecrites;

    [STAThread]
    private static int Main(string[] args)
    {
        var sortie = Argument(args, "--sortie");
        var pdf = Argument(args, "--pdf");
        if (sortie is null || pdf is null || !Directory.Exists(pdf))
        {
            Console.Error.WriteLine("Usage : ImpotSource.OutilCaptures --sortie <dossier> --pdf <dossier des PDF fictifs>");
            return 2;
        }

        // Filets propres à l'outil, posés AVANT la création de l'App : les gestionnaires d'un même événement s'exécutent dans l'ordre d'abonnement, le nôtre passe donc le premier et termine le processus
        // (Environment.Exit ne rend pas la main) avant que ceux de l'App, qui ouvrent une boîte de message modale, aient pu s'exécuter. L'App n'est pas modifiée.
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Abandonner("exception non gérée", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            e.SetObserved();
            Console.Error.WriteLine("Exception de tâche non observée : " + e.Exception.GetType().Name + " : " + PremiereLigne(e.Exception.Message));
        };

        Directory.CreateDirectory(sortie);
        foreach (var ancien in Directory.EnumerateFiles(sortie).Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || string.Equals(Path.GetFileName(f), "index.txt", StringComparison.Ordinal)))
        {
            File.Delete(ancien);
        }

        _dossierIndex = sortie;
        AjouterIndex("fichier\técran\ttaille\tfoyer\tsource\n");
        ChienDeGarde();

        // L'application sert à ses ressources (styles, gabarits) ; sa fenêtre de démarrage n'est pas lancée. Créée avant tout autre objet WPF (elle fixe la langue d'affichage).
        var application = new ImpotSource.App.App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        application.InitializeComponent();
        // Une exception dans un traitement du dispatcher remonte à l'appelant (notée dans l'index) au lieu d'atteindre le filet global de l'application, qui afficherait une boîte de message : le filtre
        // refuse de l'attraper, donc DispatcherUnhandledException (celui de l'App) n'est jamais levé. Si malgré tout l'événement du dispatcher était levé, le gestionnaire de l'outil journalise et sort.
        Dispatcher.CurrentDispatcher.UnhandledExceptionFilter += (_, e) => e.RequestCatch = false;
        Dispatcher.CurrentDispatcher.UnhandledException += (_, e) =>
        {
            e.Handled = true;
            Abandonner("exception du dispatcher", e.Exception);
        };
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));

        var capteur = new Capteur(pdf);
        foreach (var fichier in PlanCaptures.Fichiers())
        {
            var e = fichier.Ecran;
            var taille = string.Create(CultureInfo.InvariantCulture, $"{fichier.Largeur}x{fichier.Hauteur}");
            var foyer = e.IdentifiantExemple.Length > 0 ? e.IdentifiantExemple : e.FichierPdf.Length > 0 ? e.FichierPdf : "vide";
            try
            {
                capteur.Capturer(fichier, sortie);
                AjouterIndex(fichier.NomFichier + "\t" + e.Nom + "\t" + taille + "\t" + foyer + "\t" + e.Source + "\n");
                Interlocked.Increment(ref _ecrites);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                var message = PremiereLigne(ex.Message);
                Console.Error.WriteLine("ECHEC " + fichier.NomFichier + " : " + ex);
                AjouterIndex("ECHEC " + fichier.NomFichier + "\t" + e.Nom + "\t" + taille + "\t" + foyer + "\t" + ex.GetType().Name + " : " + message + "\n");
            }
        }

        EcrireNonCapturees();
        Termine.Set();
        Console.Out.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{_ecrites} image(s) écrite(s) dans {sortie}"));
        application.Shutdown();
        return _ecrites > 0 ? 0 : 1;
    }

    // Ajout à l'index après chaque capture : un arrêt brutal laisse un index à jour jusqu'à la dernière image.
    private static void AjouterIndex(string texte)
    {
        lock (Verrou)
        {
            File.AppendAllText(Path.Combine(_dossierIndex, "index.txt"), texte, new UTF8Encoding(false));
        }
    }

    private static void EcrireNonCapturees()
    {
        lock (Verrou)
        {
            if (_nonCapturesEcrites)
            {
                return;
            }

            _nonCapturesEcrites = true;
        }

        foreach (var e in PlanCaptures.Ecrans.Where(x => x.RaisonNonCapturee is not null))
        {
            AjouterIndex("NON CAPTURE " + e.Nom + "\t\t\t\t" + e.RaisonNonCapturee + "\n");
        }
    }

    // Chien de garde : fil indépendant du fil de l'interface (donc de tout blocage de celui-ci ou d'une boîte modale) ; au délai, note l'arrêt dans l'index et termine le processus (code 1).
    private static void ChienDeGarde()
    {
        var fil = new Thread(() =>
        {
            if (!Termine.Wait(DelaiChienDeGarde))
            {
                Abandonner(string.Create(CultureInfo.InvariantCulture, $"chien de garde : délai de {DelaiChienDeGarde.TotalSeconds:0} s dépassé"), null);
            }
        })
        {
            IsBackground = true,
            Name = "ChienDeGarde",
        };
        fil.Start();
    }

    // Journalise (erreur standard, reprise par le journal du script), note l'abandon dans l'index, écrit les écrans non capturés et termine le processus sans aucune boîte de message.
    private static void Abandonner(string cause, Exception? exception)
    {
        try
        {
            var detail = exception is null ? string.Empty : " : " + exception.GetType().Name + " : " + PremiereLigne(exception.Message);
            Console.Error.WriteLine("Arrêt de l'outil, " + cause + (exception is null ? string.Empty : " : " + exception));
            AjouterIndex("ECHEC arrêt de l'outil\t\t\t\t" + cause + detail + "\n");
            EcrireNonCapturees();
        }
        catch (Exception)
        {
            // Rien de plus à tenter : le processus se termine.
        }

        Environment.Exit(1);
    }

    private static string PremiereLigne(string message) => message.Split('\n')[0].Trim();

    private static string? Argument(IReadOnlyList<string> args, string nom)
    {
        for (var i = 0; i < args.Count - 1; i++)
        {
            if (string.Equals(args[i], nom, StringComparison.Ordinal))
            {
                return args[i + 1];
            }
        }

        return null;
    }
}
