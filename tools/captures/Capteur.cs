using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ImpotSource.App;
using ImpotSource.Presentation.Captures;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.OutilCaptures;

/// <summary>
/// Ouvre un écran ou une fenêtre de l'application hors de l'écran visible, le met en page, puis l'écrit en PNG à 96 ppp (taille en pixels = taille en unités WPF). Le foyer est celui du catalogue d'exemples fictifs
/// (ou « Sans titre ») ; la fenêtre principale reçoit une coquille propre à la capture, dont les dialogues sont des doubles sans interface. Fenêtres sans cadre : l'image est la zone cliente seule.
/// </summary>
internal sealed class Capteur(string dossierPdf)
{
    private const double PositionHorsEcran = -30000;

    private static readonly TimeSpan DelaiDispatcher = TimeSpan.FromSeconds(10);

    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

    /// <summary>Produit l'image du fichier du plan ; lève en cas d'échec (l'appelant note l'échec et continue).</summary>
    public void Capturer(FichierCapture fichier, string dossierSortie)
    {
        var ecran = fichier.Ecran;
        var dialogues = new DialoguesCapture();
        var coquille = Preparer(ecran, dialogues);
        var fenetre = ecran.Type == TypeEcranCapture.FenetrePrincipale
            ? FabriquerPrincipale(ecran, coquille, fichier)
            : FabriquerSecondaire(ecran, coquille, dialogues, fichier);
        try
        {
            Positionner(fenetre);
            fenetre.Show();
            Mettre(fenetre);
            if (ecran.Type == TypeEcranCapture.FenetrePrincipale)
            {
                // J50 : un écran atteint par un renvoi garde l'onglet posé par la navigation (le resélectionner ruinerait la preuve).
                if (!ecran.ViaRenvoi)
                {
                    SelectionnerOnglets(fenetre, ecran.Onglet);
                }

                if (ecran.DefilerVersRenvois)
                {
                    DefilerVersRenvois(fenetre);
                }

                if (ecran.DeplierZones)
                {
                    foreach (var zone in Descendants<Expander>(fenetre).ToList())
                    {
                        zone.IsExpanded = true;
                    }

                    Mettre(fenetre);
                }
            }

            Ecrire(fenetre, Path.Combine(dossierSortie, fichier.NomFichier));
        }
        finally
        {
            fenetre.Close();
        }
    }

    // Foyer de la capture : coquille neuve, dialogues et stockage sans interface, exemple du catalogue ouvert par le même chemin que le menu Fichier ; les PDF fictifs passent par l'import de la déclaration ou la production d'empreinte.
    private Coquille Preparer(EcranCapture ecran, DialoguesCapture dialogues)
    {
        var coquille = new Coquille();
        var document = coquille.AttacherDocument(new StockagePdfFictifs(dossierPdf), new ProtectionAucune(), dialogues);
        if (ecran.IdentifiantExemple.Length > 0)
        {
            var exemple = CatalogueExemples.Exemples.Single(x => string.Equals(x.Identifiant, ecran.IdentifiantExemple, StringComparison.Ordinal));
            if (!coquille.OuvrirExemple(exemple))
            {
                throw new InvalidOperationException("Exemple non ouvert : " + ecran.IdentifiantExemple);
            }
        }

        if (ecran.FichierPdf.Length > 0)
        {
            dialogues.CheminPdf = Path.Combine(dossierPdf, ecran.FichierPdf);
            // Lecture hors du fil de l'interface : aucune fenêtre n'est encore liée au document, la reprise sur le pool est sans effet visible.
            var reussi = Task.Run(() => string.Equals(ecran.Vue, "empreinte", StringComparison.Ordinal) ? document.ProduireEmpreinteAsync() : document.ImporterDeclarationAsync()).GetAwaiter().GetResult();
            if (string.Equals(ecran.Vue, "empreinte", StringComparison.Ordinal) ? dialogues.Apercu is null : dialogues.Revue is null)
            {
                throw new InvalidOperationException("Import du PDF fictif sans résultat (" + (reussi ? "accepté" : "refusé") + ") : " + (dialogues.DerniereErreur ?? ecran.FichierPdf));
            }
        }

        return coquille;
    }

    private static Window FabriquerPrincipale(EcranCapture ecran, Coquille coquille, FichierCapture fichier)
    {
        // J47 : la page d'accueil n'est pas un module de la liste Modules ; elle est active avec l'état du foyer ouvert pour la capture.
        if (string.Equals(ecran.Module, "accueil", StringComparison.Ordinal))
        {
            coquille.ModuleActif = coquille.Accueil;
            return Dimensionner(new MainWindow { DataContext = coquille }, fichier);
        }

        var module = coquille.Modules.Single(m => string.Equals(m.Identifiant, ecran.Module, StringComparison.Ordinal));
        // J50 : un écran ouvert par un renvoi part du parcours, puis suit le renvoi de l'IR vers l'onglet demandé (même commande que le clic).
        var parcours = ecran.ViaRenvoi || string.Equals(ecran.Vue, "parcours", StringComparison.Ordinal);
        switch (module)
        {
            case ModuleIr ir when parcours:
                ir.BasculerVersParcours();
                break;
            case ModuleIr ir:
                ir.BasculerVersVueExperte();
                break;
            case ModuleLmnp lmnp when parcours:
                lmnp.BasculerVersParcours();
                break;
            case ModuleLmnp lmnp:
                lmnp.BasculerVersVueExperte();
                break;
            case ModuleTaxeFonciere tf when parcours:
                tf.BasculerVersParcours();
                break;
            case ModuleTaxeFonciere tf:
                tf.BasculerVersVueExperte();
                break;
        }

        if (ecran.ViaRenvoi && module is ModuleIr moduleIr)
        {
            var renvoi = moduleIr.Parcours.Renvois.First(r => string.Equals(r.Onglet, ecran.Onglet, StringComparison.Ordinal));
            coquille.Naviguer(renvoi.Destination);
        }

        coquille.ModuleActif = module;
        // La fenêtre construit sa propre coquille (jamais utilisée : ni commande ni dialogue n'est lancé) ; celle de la capture la remplace comme contexte de données.
        return Dimensionner(new MainWindow { DataContext = coquille }, fichier);
    }

    private static Window Dimensionner(Window fenetre, FichierCapture fichier)
    {
        fenetre.MinWidth = 0;
        fenetre.MinHeight = 0;
        fenetre.Width = fichier.Largeur;
        fenetre.Height = PlanCaptures.HauteurDeFenetre(fichier.Largeur, fichier.Hauteur);
        return fenetre;
    }

    private Window FabriquerSecondaire(EcranCapture ecran, Coquille coquille, DialoguesCapture dialogues, FichierCapture fichier)
    {
        Window fenetre = ecran.Vue switch
        {
            "revue-declaration" => new FenetreRevueImport { DataContext = dialogues.Revue },
            "empreinte" => new FenetreEmpreinte { DataContext = dialogues.Apercu },
            "exemples" => new FenetreExemples(),
            "aide-lmnp" => new FenetreAide { DataContext = coquille.Modules.Single(m => m is ModuleLmnp) },
            "glossaire-ir" => new FenetreAide { DataContext = coquille.Modules.Single(m => m is ModuleIr) },
            "aide-tf" => new FenetreAideTaxeFonciere { DataContext = coquille.Modules.Single(m => m is ModuleTaxeFonciere) },
            "a-propos" => new FenetreAPropos { DataContext = coquille.APropos },
            "mot-de-passe" => new FenetreMotDePasse(null),
            "protection" => new FenetreProtection(ModeProtection.CompteWindows, null),
            _ => throw new InvalidOperationException("Fenêtre inconnue : " + ecran.Vue),
        };
        // Taille déclarée, bornée à l'écran simulé ; une fenêtre à hauteur automatique la garde.
        var hauteurEcran = PlanCaptures.HauteurDeFenetre(fichier.Largeur, fichier.Hauteur);
        fenetre.Width = Math.Min(fenetre.Width, fichier.Largeur);
        fenetre.MinWidth = Math.Min(fenetre.MinWidth, fenetre.Width);
        if (fenetre.SizeToContent == SizeToContent.Manual)
        {
            fenetre.Height = Math.Min(fenetre.Height, hauteurEcran);
            fenetre.MinHeight = Math.Min(fenetre.MinHeight, fenetre.Height);
        }
        else
        {
            fenetre.MaxHeight = hauteurEcran;
        }

        return fenetre;
    }

    private static void Positionner(Window fenetre)
    {
        fenetre.WindowStyle = WindowStyle.None;
        fenetre.ResizeMode = ResizeMode.NoResize;
        fenetre.ShowInTaskbar = false;
        fenetre.ShowActivated = false;
        fenetre.WindowStartupLocation = WindowStartupLocation.Manual;
        fenetre.Left = PositionHorsEcran;
        fenetre.Top = PositionHorsEcran;
    }

    // Laisse WPF terminer liaisons, chargement et mise en page avant le rendu.
    private void Mettre(Window fenetre)
    {
        fenetre.UpdateLayout();
        AttendreRepos();
        fenetre.UpdateLayout();
        AttendreRepos();
    }

    // Attente du repos du dispatcher bornée : sans délai, une capture bloquée figerait l'outil entier ; Invoke avec délai rend la main sans lever, d'où le témoin d'exécution.
    private void AttendreRepos()
    {
        var execute = false;
        _dispatcher.Invoke(() => execute = true, DispatcherPriority.ApplicationIdle, CancellationToken.None, DelaiDispatcher);
        if (!execute)
        {
            throw new TimeoutException(string.Create(CultureInfo.InvariantCulture, $"Dispatcher sans repos après {DelaiDispatcher.TotalSeconds:0} s."));
        }
    }

    // Un en-tête suivi d'une précision entre parenthèses (« Nom (précision) ») est reconnu par son nom seul. Chaque en-tête de la chaîne « onglet > sous-onglet » est cherché dans l'arbre visuel, une fois le précédent sélectionné et mis en page.
    private void SelectionnerOnglets(Window fenetre, string chaine)
    {
        foreach (var en in chaine.Split('>', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var onglet = Descendants<TabItem>(fenetre).FirstOrDefault(t => t.Header is string h && (string.Equals(h, en, StringComparison.Ordinal) || h.StartsWith(en + " (", StringComparison.Ordinal)))
                ?? throw new InvalidOperationException("Onglet introuvable : " + en);
            onglet.IsSelected = true;
            Mettre(fenetre);
        }
    }

    // J50 : le titre de la zone des renvois (texte déjà affiché) est amené en haut du défilement du parcours de l'IR.
    private void DefilerVersRenvois(Window fenetre)
    {
        var titre = Descendants<TextBlock>(fenetre).FirstOrDefault(t => string.Equals(t.Text, ParcoursIr.TitreRenvois, StringComparison.Ordinal))
            ?? throw new InvalidOperationException("Zone des renvois introuvable : " + ParcoursIr.TitreRenvois);
        DependencyObject? parent = titre;
        while (parent is not null and not ScrollViewer)
        {
            parent = VisualTreeHelper.GetParent(parent);
        }

        var defilement = parent as ScrollViewer ?? throw new InvalidOperationException("Défilement du parcours introuvable.");
        var decalage = titre.TransformToAncestor(defilement).Transform(new Point(0, 0)).Y;
        defilement.ScrollToVerticalOffset(defilement.VerticalOffset + decalage);
        Mettre(fenetre);
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject racine)
        where T : DependencyObject
    {
        var pile = new Stack<DependencyObject>();
        pile.Push(racine);
        while (pile.Count > 0)
        {
            var courant = pile.Pop();
            var n = VisualTreeHelper.GetChildrenCount(courant);
            for (var i = n - 1; i >= 0; i--)
            {
                var enfant = VisualTreeHelper.GetChild(courant, i);
                if (enfant is T t)
                {
                    yield return t;
                }

                pile.Push(enfant);
            }
        }
    }

    private static void Ecrire(Window fenetre, string chemin)
    {
        var largeur = (int)Math.Ceiling(fenetre.ActualWidth);
        var hauteur = (int)Math.Ceiling(fenetre.ActualHeight);
        if (largeur <= 0 || hauteur <= 0)
        {
            throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture, $"Fenêtre sans taille ({largeur} x {hauteur})."));
        }

        var image = new RenderTargetBitmap(largeur, hauteur, 96, 96, PixelFormats.Pbgra32);
        image.Render(fenetre);
        var encodeur = new PngBitmapEncoder();
        encodeur.Frames.Add(BitmapFrame.Create(image));
        using var flux = File.Create(chemin);
        encodeur.Save(flux);
    }
}
