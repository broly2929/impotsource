using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Empreinte;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>
/// Document courant (D28) : chemin, protection, indicateur « modifié », et orchestration d'Ouvrir, Enregistrer et Enregistrer sous. Méthodes simples appelables depuis le
/// code-behind d'App (pas d'<c>ICommand</c> : <c>System.Windows.Input</c> est interdit dans Presentation). Un échec ou une annulation laisse le ViewModel, le chemin et la
/// protection inchangés. Le mot de passe n'est pas conservé : seuls la clé AES, le sel et le vérificateur le sont (<see cref="ProtectionDocument"/>).
/// </summary>
public sealed partial class DocumentFoyer : INotifyPropertyChanged
{
    /// <summary>Nom affiché tant que le foyer n'a pas de fichier.</summary>
    public const string NomSansTitre = "Sans titre";

    private const string NomSuggereParDefaut = "foyer.impotsource";

    private readonly MainViewModel _vm;
    private readonly IStockageFoyer _stockage;
    private readonly IProtectionCompte _compte;
    private readonly IDialogues _dialogues;
    private readonly IPressePapiers? _pressePapiers;
    private string? _chemin;
    private ProtectionDocument? _protection;
    private bool _modifie;
    private bool _chargement;
    private EnregistrementException? _derniereErreur;
    private bool _calculEnCours;
    private string? _dernierDossier;
    private ExempleFictif? _exemple;

    internal DocumentFoyer(MainViewModel vm, IStockageFoyer stockage, IProtectionCompte compte, IDialogues dialogues, IPressePapiers? pressePapiers = null)
    {
        ArgumentNullException.ThrowIfNull(vm);
        ArgumentNullException.ThrowIfNull(stockage);
        ArgumentNullException.ThrowIfNull(compte);
        ArgumentNullException.ThrowIfNull(dialogues);
        _vm = vm;
        _stockage = stockage;
        _compte = compte;
        _dialogues = dialogues;
        _pressePapiers = pressePapiers;
        _vm.Formulaire.SaisieModifiee += (_, _) => SurModification();
        foreach (var section in _vm.SectionsFichier)
        {
            section.SaisieModifiee += (_, _) => SurModification();
        }

        MettreAJourTitre();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Exécuteur des dérivations PBKDF2 (D29) : par défaut un thread de travail (<see cref="Task.Run(Action)"/>) ; remplaçable en test pour rendre le calcul déterministe.
    /// </summary>
    internal Func<Action, Task> Executeur { get; set; } = travail => Task.Run(travail);

    /// <summary>
    /// Vrai pendant une dérivation du mot de passe (D29) : toute nouvelle opération est refusée sans effet ni dialogue, et <see cref="PeutFermer"/> renvoie faux.
    /// Modifié et notifié sur le thread de l'interface.
    /// </summary>
    public bool CalculEnCours => _calculEnCours;

    /// <summary>Chemin du fichier courant ; null tant que le foyer n'a été ni ouvert ni enregistré.</summary>
    public string? CheminCourant => _chemin;

    /// <summary>
    /// Dossier proposé par les dialogues Ouvrir et Enregistrer sous (D31) : dossier du dernier fichier ouvert ou enregistré <b>avec succès</b> pendant la session (mémoire seulement),
    /// sinon dossier par défaut du stockage (Documents). Un échec ou une annulation ne le change pas.
    /// </summary>
    public string DossierInitial => _dernierDossier ?? _stockage.DossierParDefaut;

    /// <summary>Nom du fichier courant, « Sans titre », ou, tant qu'un exemple fictif est ouvert (J33), « Exemple fictif : <i>titre</i> ».</summary>
    public string Nom => _exemple is not null ? TextesExemples.PrefixeNom + _exemple.Titre : _chemin is null ? NomSansTitre : _stockage.NomFichier(_chemin);

    /// <summary>Vrai si la saisie a changé depuis la dernière ouverture ou le dernier enregistrement.</summary>
    public bool Modifie => _modifie;

    /// <summary>Protection du fichier courant (réutilisée par « Enregistrer ») ; null sans fichier.</summary>
    public ModeProtection? Mode => _protection?.Mode;

    /// <summary>Dernier échec (ouverture ou enregistrement) ; null si la dernière opération a réussi, a été annulée, ou si aucune n'a eu lieu.</summary>
    public EnregistrementException? DerniereErreur => _derniereErreur;

    /// <summary>Ouvre un foyer : confirmation d'abandon si modifié, choix du fichier, mot de passe si besoin. Vrai si le foyer a été chargé.</summary>
    public async Task<bool> OuvrirAsync()
    {
        if (_calculEnCours)
        {
            return false;
        }

        Echec(null);
        if (_modifie && !_dialogues.ConfirmerAbandonModifications())
        {
            return false;
        }

        var chemin = _dialogues.ChoisirFichierAOuvrir(DossierInitial);
        if (chemin is null)
        {
            return false;
        }

        try
        {
            var octets = _stockage.Lire(chemin);
            var entete = FormatFichier.Analyser(octets);
            var ouvert = entete.Mode == ModeProtection.CompteWindows ? FormatFichier.Ouvrir(entete, _compte) : await OuvrirParMotDePasseAsync(entete);
            if (ouvert is null)
            {
                return false;
            }

            // Validation complète avant toute modification : un contenu refusé laisse le ViewModel inchangé, et la clé ouverte n'est pas conservée.
            ContenuFoyer.ContenuLu lu;
            try
            {
                lu = ContenuFoyer.LireContenu(ouvert.Contenu, _vm.Formulaire, _vm.SectionsFichier);
            }
            catch (EnregistrementException)
            {
                ouvert.Protection.Effacer();
                throw;
            }

            Charger(lu.Champs, sections: lu.Sections);
            _chemin = chemin;
            _dernierDossier = _stockage.DossierDe(chemin);
            Remplacer(ouvert.Protection);
            DefinirExemple(null);
            DefinirModifie(false);
            Notifier(nameof(CheminCourant));
            Notifier(nameof(Nom));
            Notifier(nameof(Mode));
            MettreAJourTitre();
            return true;
        }
        catch (EnregistrementException e)
        {
            Echec(e);
            return false;
        }
    }

    /// <summary>Enregistre sous le chemin et la protection courants ; sans chemin courant, équivaut à <see cref="EnregistrerSousAsync"/>.</summary>
    public async Task<bool> EnregistrerAsync()
    {
        if (_calculEnCours)
        {
            return false;
        }

        if (_chemin is null || _protection is null)
        {
            return await EnregistrerSousAsync();
        }

        try
        {
            _stockage.VerifierEcriture(_chemin);
        }
        catch (EnregistrementException e) when (e.Motif == MotifErreur.EmplacementRefuse)
        {
            // Fichier ouvert sous un dépôt git (ouverture admise de n'importe où, écriture jamais sous un dépôt, D31) : on propose un nouvel emplacement, sans message d'erreur préalable.
            return await EnregistrerSousAsync();
        }
        catch (EnregistrementException e)
        {
            Echec(e);
            return false;
        }

        Echec(null);
        return Ecrire(_chemin, _protection);
    }

    /// <summary>Choisit un fichier puis une protection (annulable à chaque étape) et enregistre.</summary>
    public async Task<bool> EnregistrerSousAsync()
    {
        if (_calculEnCours)
        {
            return false;
        }

        Echec(null);
        var chemin = _dialogues.ChoisirFichierAEnregistrer(DossierInitial, _chemin is null ? NomSuggereParDefaut : _stockage.NomFichier(_chemin));
        if (chemin is null)
        {
            return false;
        }

        try
        {
            _stockage.VerifierEcriture(chemin);
            var protection = await ChoisirProtectionAsync();
            if (protection is null)
            {
                return false;
            }

            if (Ecrire(chemin, protection))
            {
                return true;
            }

            // Protection créée par ce dialogue et non adoptée : la clé dérivée n'est pas conservée.
            protection.Effacer();
            return false;
        }
        catch (EnregistrementException e)
        {
            Echec(e);
            return false;
        }
    }

    /// <summary>Vrai si la fenêtre peut se fermer : rien de modifié, ou abandon confirmé.</summary>
    public bool PeutFermer() => !_calculEnCours && (!_modifie || _dialogues.ConfirmerAbandonModifications());

    private async Task<FichierOuvert?> OuvrirParMotDePasseAsync(EnTeteFichier entete)
    {
        string? message = null;
        while (true)
        {
            var motDePasse = _dialogues.DemanderMotDePasseOuverture(message);
            if (motDePasse is null)
            {
                return null;
            }

            try
            {
                return await CalculerAsync(() => FormatFichier.Ouvrir(entete, motDePasse));
            }
            catch (EnregistrementException e) when (e.Motif == MotifErreur.MotDePasseIncorrect)
            {
                message = e.Message;
            }
        }
    }

    private async Task<ProtectionDocument?> ChoisirProtectionAsync()
    {
        string? message = null;
        var modePropose = _protection?.Mode ?? ModeProtection.CompteWindows;
        while (true)
        {
            var choix = _dialogues.ChoisirProtection(modePropose, message);
            if (choix is null)
            {
                return null;
            }

            modePropose = choix.Mode;

            if (choix.Mode == ModeProtection.CompteWindows)
            {
                return ProtectionDocument.Compte();
            }

            if (!string.Equals(choix.MotDePasse, choix.Confirmation, StringComparison.Ordinal))
            {
                message = "Les deux saisies du mot de passe sont différentes.";
                continue;
            }

            try
            {
                return await CalculerAsync(() => ProtectionDocument.DepuisMotDePasse(choix.MotDePasse ?? string.Empty));
            }
            catch (EnregistrementException e) when (e.Motif is MotifErreur.MotDePasseTropCourt or MotifErreur.MotDePasseCaractereInvalide)
            {
                message = e.Message;
            }
        }
    }

    /// <summary>Exécute une dérivation PBKDF2 hors du thread de l'interface ; reprise sur le contexte de l'appelant (pas de <c>ConfigureAwait(false)</c>) avant tout dialogue.</summary>
    private async Task<T> CalculerAsync<T>(Func<T> calcul)
    {
        DefinirCalculEnCours(true);
        try
        {
            T resultat = default!;
            await Executeur(() => resultat = calcul());
            return resultat;
        }
        finally
        {
            DefinirCalculEnCours(false);
        }
    }

    private void DefinirCalculEnCours(bool valeur)
    {
        if (_calculEnCours != valeur)
        {
            _calculEnCours = valeur;
            Notifier(nameof(CalculEnCours));
        }
    }

    private bool Ecrire(string chemin, ProtectionDocument protection)
    {
        try
        {
            var octets = FormatFichier.Ecrire(ContenuFoyer.Serialiser(_vm.Formulaire, _vm.SectionsFichier), protection, _compte);
            _stockage.Ecrire(chemin, octets);
        }
        catch (EnregistrementException e)
        {
            Echec(e);
            return false;
        }

        var changeChemin = !string.Equals(_chemin, chemin, StringComparison.Ordinal);
        var changeMode = _protection?.Mode != protection.Mode;
        _chemin = chemin;
        _dernierDossier = _stockage.DossierDe(chemin);
        Remplacer(protection);
        DefinirExemple(null);
        DefinirModifie(false);
        if (changeChemin)
        {
            Notifier(nameof(CheminCourant));
            Notifier(nameof(Nom));
        }

        if (changeMode)
        {
            Notifier(nameof(Mode));
        }

        MettreAJourTitre();
        return true;
    }

    /// <summary>
    /// Remet tous les champs à leur valeur initiale puis renseigne ceux du fichier (ou de l'import) : une seule revalidation et un seul recalcul. Toute marque « à vérifier » est d'abord levée ;
    /// <paramref name="aVerifier"/> (codes) reçoit ensuite la marque <paramref name="libelleAVerifier"/> (D32).
    /// </summary>
    private void Charger(
        System.Collections.Generic.IReadOnlyDictionary<string, string> champs, System.Collections.Generic.IReadOnlySet<string>? aVerifier = null, string? libelleAVerifier = null,
        System.Collections.Generic.IReadOnlySet<string>? aSaisir = null, System.Collections.Generic.IReadOnlyDictionary<string, System.Text.Json.JsonElement>? sections = null)
    {
        _chargement = true;
        try
        {
            using (_vm.GrouperModifications())
            {
                foreach (var champ in _vm.Formulaire.Champs.Concat(_vm.Formulaire.ChampsVariantes))
                {
                    champ.DefinirAVerifier(null);
                    var asaisir = aSaisir is not null && aSaisir.Contains(champ.Code);
                    champ.Texte = champs.TryGetValue(champ.Code, out var texte) ? texte : asaisir ? string.Empty : champ.TexteInitial;
                    if (asaisir)
                    {
                        champ.DefinirAVerifier(RevueImport.LibelleASaisir);
                    }
                    else if (libelleAVerifier is not null && aVerifier is not null && aVerifier.Contains(champ.Code))
                    {
                        champ.DefinirAVerifier(libelleAVerifier);
                    }
                }

                // Sections de modules (J19) : remplacées par celles du fichier, ou vidées (fichier sans section, import) ; aucune ne signale de modification pendant le chargement.
                foreach (var section in _vm.SectionsFichier)
                {
                    section.ChargerSection(sections is not null && sections.TryGetValue(section.CleSection, out var element) ? element : null);
                }
            }
        }
        finally
        {
            _chargement = false;
        }
    }

    /// <summary>Adopte une nouvelle protection ; l'ancienne, si c'en est une autre, est effacée (clé AES du mode 2).</summary>
    private void Remplacer(ProtectionDocument nouvelle)
    {
        var ancienne = _protection;
        _protection = nouvelle;
        if (ancienne is not null && !ReferenceEquals(ancienne, nouvelle))
        {
            ancienne.Effacer();
        }
    }

    private void SurModification()
    {
        if (!_chargement)
        {
            DefinirModifie(true);
            MettreAJourTitre();
        }
    }

    private void DefinirModifie(bool valeur)
    {
        if (_modifie != valeur)
        {
            _modifie = valeur;
            Notifier(nameof(Modifie));
        }
    }

    private void Echec(EnregistrementException? erreur)
    {
        _derniereErreur = erreur;
        Notifier(nameof(DerniereErreur));
        if (erreur is not null)
        {
            _dialogues.AfficherErreur(erreur.Message);
        }
    }

    private void MettreAJourTitre() => _vm.DefinirTitreDocument(Nom, _modifie);

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
