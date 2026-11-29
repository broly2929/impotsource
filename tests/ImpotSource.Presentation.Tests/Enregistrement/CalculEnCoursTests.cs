using ImpotSource.Presentation.Enregistrement;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>Dérivation PBKDF2 hors du thread de l'interface (D29) : indicateur <c>CalculEnCours</c>, ré-entrée refusée, fermeture refusée, exécuteur par défaut.</summary>
public class CalculEnCoursTests
{
    private const string Chemin = "/memoire/ImpotSource/foyer.impotsource";
    private const string MotDePasse = "un mot de passe";

    private sealed class Banc
    {
        public Banc(StockageMemoire? stockage = null)
        {
            Stockage = stockage ?? new StockageMemoire();
            Vm = Outils.Remplir(new MainViewModel(Outils.Parametres), ("0DA", "1980"), ("1AJ", "40000"), ("Situation", "C"));
            Document = Vm.AttacherDocument(Stockage, new CompteSimule("alice"), Dialogues);
            Document.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(DocumentFoyer.CalculEnCours))
                {
                    Notifications.Add(Document.CalculEnCours);
                }
            };
        }

        public MainViewModel Vm { get; }

        public StockageMemoire Stockage { get; }

        public DialoguesScriptes Dialogues { get; } = new();

        public DocumentFoyer Document { get; }

        /// <summary>Valeurs successives de <c>CalculEnCours</c> à chaque notification.</summary>
        public List<bool> Notifications { get; } = [];

        /// <summary>Remplace l'exécuteur par un exécuteur bloqué sur <paramref name="porte"/> : le calcul ne s'exécute qu'à la libération.</summary>
        public void Bloquer(TaskCompletionSource porte) =>
            Document.Executeur = async travail =>
            {
                await porte.Task;
                travail();
            };

        public void PreparerEnregistrementMotDePasse(string chemin = Chemin)
        {
            Dialogues.FichiersAEnregistrer.Enqueue(chemin);
            Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.MotDePasse, MotDePasse, MotDePasse));
        }
    }

    private static TaskCompletionSource Porte() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static async Task<StockageMemoire> FichierProtegeParMotDePasse()
    {
        var source = new Banc();
        source.PreparerEnregistrementMotDePasse();
        Assert.True(await source.Document.EnregistrerSousAsync());
        return source.Stockage;
    }

    [Fact]
    public async Task Enregistrer_sous_en_mot_de_passe_CalculEnCours_vrai_pendant_la_derivation_puis_faux()
    {
        var b = new Banc();
        var porte = Porte();
        b.Bloquer(porte);
        b.PreparerEnregistrementMotDePasse();

        var tache = b.Document.EnregistrerSousAsync();
        Assert.False(tache.IsCompleted);
        Assert.True(b.Document.CalculEnCours);
        Assert.Equal([true], b.Notifications);

        porte.SetResult();
        Assert.True(await tache);
        Assert.False(b.Document.CalculEnCours);
        Assert.Equal([true, false], b.Notifications);
    }

    [Fact]
    public async Task Sans_mot_de_passe_aucun_calcul_n_est_signale()
    {
        var b = new Banc();
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await b.Document.EnregistrerSousAsync());
        Assert.Empty(b.Notifications);
    }

    [Fact]
    public async Task CalculEnCours_est_faux_apres_un_echec_d_ecriture_suivant_la_derivation()
    {
        var b = new Banc();
        b.Stockage.EcritureEnEchec = true;
        b.PreparerEnregistrementMotDePasse();
        Assert.False(await b.Document.EnregistrerSousAsync());
        Assert.False(b.Document.CalculEnCours);
        Assert.Equal([true, false], b.Notifications);
        Assert.Equal(MotifErreur.EcritureImpossible, b.Document.DerniereErreur!.Motif);
    }

    [Fact]
    public async Task CalculEnCours_est_faux_apres_une_exception_inattendue_du_calcul()
    {
        var b = new Banc();
        b.Document.Executeur = _ => Task.FromException(new InvalidOperationException("panne"));
        b.PreparerEnregistrementMotDePasse();
        await Assert.ThrowsAsync<InvalidOperationException>(() => b.Document.EnregistrerSousAsync());
        Assert.False(b.Document.CalculEnCours);
        Assert.Equal([true, false], b.Notifications);
    }

    [Fact]
    public async Task Ouvrir_un_fichier_en_mot_de_passe_CalculEnCours_est_faux_apres_succes()
    {
        var b = new Banc(await FichierProtegeParMotDePasse());
        b.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        b.Dialogues.MotsDePasse.Enqueue(MotDePasse);
        Assert.True(await b.Document.OuvrirAsync());
        Assert.False(b.Document.CalculEnCours);
        Assert.Equal([true, false], b.Notifications);
    }

    [Fact]
    public async Task Ouvrir_avec_un_mot_de_passe_incorrect_puis_annulation_CalculEnCours_est_faux_a_chaque_etape()
    {
        var b = new Banc(await FichierProtegeParMotDePasse());
        b.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        b.Dialogues.MotsDePasse.Enqueue("un autre mot de passe");
        b.Dialogues.MotsDePasse.Enqueue(null);
        Assert.False(await b.Document.OuvrirAsync());
        Assert.False(b.Document.CalculEnCours);
        Assert.Equal([true, false], b.Notifications);
        Assert.Equal(2, b.Dialogues.MessagesMotDePasse.Count);
        Assert.NotNull(b.Dialogues.MessagesMotDePasse[1]);
    }

    [Fact]
    public async Task Ouvrir_avec_un_mot_de_passe_incorrect_puis_correct_calcule_deux_fois()
    {
        var b = new Banc(await FichierProtegeParMotDePasse());
        b.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        b.Dialogues.MotsDePasse.Enqueue("un autre mot de passe");
        b.Dialogues.MotsDePasse.Enqueue(MotDePasse);
        Assert.True(await b.Document.OuvrirAsync());
        Assert.Equal([true, false, true, false], b.Notifications);
    }

    [Fact]
    public async Task Annulation_du_mot_de_passe_a_l_ouverture_ne_calcule_rien()
    {
        var b = new Banc(await FichierProtegeParMotDePasse());
        b.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        b.Dialogues.MotsDePasse.Enqueue(null);
        Assert.False(await b.Document.OuvrirAsync());
        Assert.Empty(b.Notifications);
        Assert.False(b.Document.CalculEnCours);
    }

    [Fact]
    public async Task Pendant_le_calcul_les_trois_operations_sont_refusees_sans_dialogue_ni_effet()
    {
        var b = new Banc();
        var porte = Porte();
        b.Bloquer(porte);
        b.PreparerEnregistrementMotDePasse();
        var tache = b.Document.EnregistrerSousAsync();
        Assert.True(b.Document.CalculEnCours);
        var journal = b.Dialogues.Journal.ToArray();

        Assert.False(await b.Document.OuvrirAsync());
        Assert.False(await b.Document.EnregistrerAsync());
        Assert.False(await b.Document.EnregistrerSousAsync());

        Assert.Equal(journal, b.Dialogues.Journal);
        Assert.Equal(0, b.Stockage.Ecritures);
        Assert.Null(b.Document.CheminCourant);
        Assert.Null(b.Document.DerniereErreur);
        Assert.True(b.Document.CalculEnCours);

        porte.SetResult();
        Assert.True(await tache);
        Assert.Equal(1, b.Stockage.Ecritures);
        Assert.Equal(Chemin, b.Document.CheminCourant);
        Assert.False(b.Document.CalculEnCours);
    }

    [Fact]
    public async Task PeutFermer_est_faux_sans_dialogue_pendant_le_calcul_puis_redevient_normal()
    {
        var b = new Banc();
        var porte = Porte();
        b.Bloquer(porte);
        b.PreparerEnregistrementMotDePasse();
        Assert.False(b.Document.Modifie);
        var tache = b.Document.EnregistrerSousAsync();
        var journal = b.Dialogues.Journal.ToArray();

        Assert.False(b.Document.PeutFermer());
        Assert.Equal(journal, b.Dialogues.Journal);

        porte.SetResult();
        await tache;
        Assert.True(b.Document.PeutFermer());
    }

    [Fact]
    public void L_executeur_par_defaut_n_execute_pas_sur_le_thread_appelant()
    {
        // Thread dédié, sans contexte de synchronisation : un thread du pool pourrait être réutilisé par Task.Run.
        var b = new Banc();
        var appelant = -1;
        var travail = -1;
        var thread = new Thread(() =>
        {
            appelant = Environment.CurrentManagedThreadId;
            b.Document.Executeur(() => travail = Environment.CurrentManagedThreadId).GetAwaiter().GetResult();
        });
        thread.Start();
        thread.Join();
        Assert.NotEqual(-1, appelant);
        Assert.NotEqual(-1, travail);
        Assert.NotEqual(appelant, travail);
    }

    /// <summary>Contexte de synchronisation mono-thread (comme celui de l'interface) : tout ce qui est posté s'exécute sur son unique thread.</summary>
    private sealed class ContexteMonoThread : SynchronizationContext, IDisposable
    {
        private readonly System.Collections.Concurrent.BlockingCollection<(SendOrPostCallback, object?)> _file = [];
        private readonly Thread _thread;

        public ContexteMonoThread()
        {
            _thread = new Thread(Boucle);
            _thread.Start();
            ThreadId = _thread.ManagedThreadId;
        }

        public int ThreadId { get; }

        public override void Post(SendOrPostCallback d, object? state)
        {
            try
            {
                _file.Add((d, state));
            }
            catch (InvalidOperationException)
            {
                // Contexte fermé (Dispose) : poste tardif ignoré.
            }
        }

        /// <summary>Exécute <paramref name="action"/> sur le thread du contexte et attend sa fin.</summary>
        public Task<T> Executer<T>(Func<Task<T>> action)
        {
            var fin = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            Post(_ =>
            {
                try
                {
                    action().ContinueWith(t =>
                    {
                        if (t.IsFaulted) { fin.SetException(t.Exception!.InnerExceptions); }
                        else if (t.IsCanceled) { fin.SetCanceled(); }
                        else { fin.SetResult(t.Result); }
                    }, TaskScheduler.Default);
                }
                catch (Exception e)
                {
                    fin.SetException(e);
                }
            }, null);
            return fin.Task;
        }

        private void Boucle()
        {
            SetSynchronizationContext(this);
            foreach (var (d, state) in _file.GetConsumingEnumerable())
            {
                d(state);
            }
        }

        public void Dispose()
        {
            _file.CompleteAdding();
            _thread.Join();
        }
    }

    [Fact]
    public async Task Dialogues_et_ecriture_apres_la_derivation_s_executent_sur_le_contexte_de_l_interface()
    {
        using var contexte = new ContexteMonoThread();
        var b = new Banc();
        // Mot de passe trop court (refus après dérivation de la validation), puis valide : ChoisirProtection est rappelé après un calcul.
        b.Dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        b.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.MotDePasse, "court", "court"));
        b.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.MotDePasse, MotDePasse, MotDePasse));

        Assert.True(await contexte.Executer(() => b.Document.EnregistrerSousAsync()));

        Assert.Equal(["enregistrer", "protection", "protection"], b.Dialogues.Journal.ToArray());
        Assert.Equal(3, b.Dialogues.Threads.Count);
        Assert.All(b.Dialogues.Threads, t => Assert.Equal(contexte.ThreadId, t));
        Assert.Equal([contexte.ThreadId], b.Stockage.ThreadsEcriture);
    }

    [Fact]
    public async Task Le_dialogue_de_mot_de_passe_apres_un_mot_de_passe_incorrect_s_execute_sur_le_contexte_de_l_interface()
    {
        using var contexte = new ContexteMonoThread();
        var b = new Banc(await FichierProtegeParMotDePasse());
        b.Dialogues.FichiersAOuvrir.Enqueue(Chemin);
        b.Dialogues.MotsDePasse.Enqueue("un autre mot de passe");
        b.Dialogues.MotsDePasse.Enqueue(MotDePasse);

        Assert.True(await contexte.Executer(() => b.Document.OuvrirAsync()));

        // ouvrir, motdepasse (incorrect), motdepasse (correct)
        Assert.Equal(3, b.Dialogues.Threads.Count);
        Assert.All(b.Dialogues.Threads, t => Assert.Equal(contexte.ThreadId, t));
    }
}
