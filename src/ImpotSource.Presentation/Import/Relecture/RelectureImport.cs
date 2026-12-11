using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using ImpotSource.Presentation.Import.Lecture;

namespace ImpotSource.Presentation.Import.Relecture;

/// <summary>Issue d'un contrôle de cohérence : réussi (écart d'arrondi toléré compris), non évaluable (un poste n'a pas de valeur) ou en écart (hors tolérance).</summary>
public enum EtatControle
{
    Reussi,
    NonEvaluable,
    Ecart,
}

/// <summary>
/// Contrôle de cohérence de la relecture. Langage courant : <see cref="Intitule"/> (le poste total) et <see cref="Phrase"/> (une ligne : réussi, non vérifiable avec le nombre de lignes non lues, écart en euros).
/// Détail : <see cref="Libelle"/> (formule complète, total = termes), <see cref="Resultat"/> (« réussi : 72500 = 72500 ») et la valeur de chaque terme.
/// </summary>
public sealed record LigneControle(string Libelle, string Resultat, IReadOnlyList<string> Termes, string Intitule, string Phrase, EtatControle Etat);

/// <summary>
/// ViewModel de l'écran de relecture générique des documents importés (J36, D53) : en-tête (document reconnu, millésime, compteurs par niveau, contrôles de cohérence avec leurs termes) et une
/// <see cref="LigneRelecture"/> par poste. Aucune règle fiscale : il présente ce que le moteur de lecture a trouvé et ce que le module visé accepte. La vue ne fait qu'afficher et renvoyer « Appliquer » ou
/// « Annuler » ; l'écriture dans le foyer est faite par <c>DocumentFoyer</c>, jamais ici.
/// </summary>
public sealed class RelectureImport : INotifyPropertyChanged
{
    /// <summary>Marque posée sur un champ écrit par un import de document ; levée à la première modification du champ, jamais enregistrée.</summary>
    public const string LibelleImporte = "importé, à vérifier";

    private readonly DocumentLu _document;
    private readonly ICibleImport _cible;
    private bool _afficherControlesSeuls;
    private bool _actualisation;

    internal RelectureImport(DocumentLu document, ICibleImport cible)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(cible);
        _document = document;
        _cible = cible;
        var postes = document.Descripteur.Postes.ToDictionary(p => p.Id, StringComparer.Ordinal);
        cible.Preparer(document);
        Choix = cible.Choix;
        Creations = cible.Creations;
        Rappels = [.. cible.Rappels, .. document.Rappels];
        Lignes =
        [
            .. cible.LignesDerivees.Select(d => new LigneRelecture(d.Valeur, d.LibellePoste, () => d.Valeur.ChampCible is null ? null : cible.Resoudre(d.Valeur.ChampCible), SurChangementLigne)),
            .. document.Valeurs.Select(v => new LigneRelecture(v, postes[v.PosteId].LibellePoste, () => v.ChampCible is null ? null : cible.Resoudre(v.ChampCible), SurChangementLigne)),
        ];
        Controles = [.. document.Controles.Select(c => Decrire(c, postes, document.Valeurs)), .. document.ControlesCroises.Select(Decrire), .. cible.ControlesComplementaires];
        LignesAffichees = new ObservableCollection<LigneRelecture>(Lignes.Where(l => !l.EstControleSeul));
        cible.LierLignesRetenues(code => Lignes.Any(l => l.Retenir && string.Equals(l.Code, code, StringComparison.Ordinal)));
        if (Choix is not null)
        {
            Choix.Change += ActualiserLignes;
        }

        foreach (var ligne in Lignes)
        {
            ligne.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(LigneRelecture.Retenir))
                {
                    ActualiserLignes();
                }
            };
        }

        foreach (var creation in Creations)
        {
            creation.Change += ActualiserLignes;
        }
    }

    /// <summary>Le choix du logement ou une case de création a changé : les lignes se réévaluent, la phrase de blocage et les remarques aussi.</summary>
    private void ActualiserLignes()
    {
        if (_actualisation)
        {
            return;
        }

        // Une ligne qui change d'état (cochée, décochée, devenue indisponible) peut changer celles qui en dépendent (la dotation dépend de la valeur brute) : garde contre la réentrance, les notifications de Retenir de la passe ne relancent pas.
        _actualisation = true;
        try
        {
            // Passes répétées jusqu'à stabilité de l'ensemble des lignes retenues (l'ordre des lignes ne doit pas compter) ; trois passes au plus suffisent : la dépendance n'a qu'un niveau.
            for (var passe = 0; passe < 3; passe++)
            {
                var avant = string.Join('|', Lignes.Where(l => l.Retenir).Select(l => l.PosteId));
                foreach (var ligne in Lignes)
                {
                    ligne.Actualiser();
                }

                if (string.Join('|', Lignes.Where(l => l.Retenir).Select(l => l.PosteId)) == avant)
                {
                    break;
                }
            }
        }
        finally
        {
            _actualisation = false;
        }

        foreach (var creation in Creations)
        {
            creation.Reevaluer();
        }

        Notifier(nameof(PhraseBlocage));
        Notifier(nameof(APhraseBlocage));
        Notifier(nameof(PhraseBilan));
        Notifier(nameof(APhraseBilan));
        Notifier(nameof(Remarques));
        Notifier(nameof(ARemarques));
        Notifier(nameof(ABlocCreations));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Document reconnu : le titre de son descripteur.</summary>
    public string Titre => _document.Descripteur.Titre;

    /// <summary>Année des revenus du document.</summary>
    public int Millesime => _document.Millesime;

    /// <summary>« Revenus 2025 ».</summary>
    public string MillesimeAffiche => string.Create(CultureInfo.InvariantCulture, $"Revenus {Millesime}");

    public int NombreLus => Lignes.Count(l => l.Confiance == NiveauConfiance.Lu);

    public int NombreAVerifier => Lignes.Count(l => l.Confiance == NiveauConfiance.AVerifier);

    public int NombreNonTrouves => Lignes.Count(l => l.Confiance == NiveauConfiance.NonTrouveOuAmbigu);

    /// <summary>« Lu : 3 — À vérifier : 2 — Non trouvé ou ambigu : 1 ».</summary>
    public string Compteurs => string.Create(CultureInfo.InvariantCulture, $"Lu : {NombreLus} — À vérifier : {NombreAVerifier} — Non trouvé ou ambigu : {NombreNonTrouves}");

    /// <summary>Contrôles de cohérence du descripteur et leur résultat ; rien n'est corrigé.</summary>
    public IReadOnlyList<LigneControle> Controles { get; }

    public IReadOnlyList<LigneRelecture> Lignes { get; }

    /// <summary>Choix du logement et confirmation préalable (J37, D56) ; null pour un module qui n'en demande pas (module IR).</summary>
    public ChoixCibleImport? Choix { get; }

    /// <summary>Cases « Créer le terrain » et « Créer la construction » (J53, étape 2a) ; vide pour un module qui n'en propose pas.</summary>
    public IReadOnlyList<CreationImport> Creations { get; }

    /// <summary>Remarques qui dépendent de l'état de la relecture (immobilisations à ajouter, effet des immobilisations créées) : chacune une seule fois, seulement si elle est vraie.</summary>
    public IReadOnlyList<string> Remarques => _cible.Remarques;

    public bool ARemarques => Remarques.Count > 0;

    /// <summary>Vrai si le bloc des immobilisations à créer a quelque chose à montrer (une case, une raison ou une remarque).</summary>
    public bool ABlocCreations => Creations.Any(c => c.Visible) || ARemarques;

    /// <summary>Rappels de ce qui reste à saisir à la main ; vide pour le module IR.</summary>
    public IReadOnlyList<string> Rappels { get; }

    /// <summary>Phrase de destination des valeurs cochées (J46), donnée par le module cible ; null si le module ne dit rien de plus que le titre.</summary>
    public string? PhraseDestination => _cible.PhraseDestination;

    /// <summary>Vrai s'il y a une phrase de destination à afficher.</summary>
    public bool APhraseDestination => PhraseDestination is not null;

    /// <summary>Vrai si le module demande le choix d'une sous-cible (affichage de la zone du choix).</summary>
    public bool ADeChoix => Choix is not null;

    /// <summary>Vrai s'il y a des rappels à afficher.</summary>
    public bool ADesRappels => Rappels.Count > 0;

    /// <summary>Vrai si le document a des postes de contrôle seul (montrés sur demande, jamais applicables).</summary>
    public bool ADesControlesSeuls => Lignes.Any(l => l.EstControleSeul);

    /// <summary>Lignes affichées : les postes applicables, et les postes de contrôle seul si <see cref="AfficherControlesSeuls"/> ; <see cref="Lignes"/> les contient toujours tous.</summary>
    public ObservableCollection<LigneRelecture> LignesAffichees { get; }

    /// <summary>Montre ou replie les postes de contrôle seul (replié par défaut) ; réglage d'affichage, sans effet sur l'import.</summary>
    public bool AfficherControlesSeuls
    {
        get => _afficherControlesSeuls;
        set
        {
            if (_afficherControlesSeuls == value)
            {
                return;
            }

            _afficherControlesSeuls = value;
            LignesAffichees.Clear();
            foreach (var ligne in Lignes.Where(l => value || !l.EstControleSeul))
            {
                LignesAffichees.Add(ligne);
            }

            Notifier(nameof(AfficherControlesSeuls));
        }
    }

    /// <summary>Nombre de lignes cochées.</summary>
    public int NombreRetenues => Lignes.Count(l => l.Retenir);

    /// <summary>Vrai si au moins une ligne est cochée : « Appliquer » est désactivé sinon.</summary>
    public bool PeutAppliquer => NombreRetenues > 0;

    /// <summary>Résumé d'une ligne des contrôles (« Contrôles de cohérence : 9 réussis, 1 non évaluable, 1 en écart ») ; une catégorie à zéro est omise ; vide sans contrôle. Un contrôle informatif compte avec son résultat réel.</summary>
    public string ResumeControles
    {
        get
        {
            var parties = new List<string>();
            var reussis = Controles.Count(c => c.Etat == EtatControle.Reussi);
            var nonEvaluables = Controles.Count(c => c.Etat == EtatControle.NonEvaluable);
            var ecarts = Controles.Count(c => c.Etat == EtatControle.Ecart);
            if (reussis > 0)
            {
                parties.Add(TextesRelecture.ResumeReussis(reussis));
            }

            if (nonEvaluables > 0)
            {
                parties.Add(TextesRelecture.ResumeNonEvaluables(nonEvaluables));
            }

            if (ecarts > 0)
            {
                parties.Add(TextesRelecture.ResumeEcarts(ecarts));
            }

            return parties.Count == 0 ? string.Empty : TextesRelecture.DebutResume + string.Join(", ", parties);
        }
    }

    /// <summary>
    /// Pourquoi « Appliquer » est inactif (J37b) ; null si <see cref="PeutAppliquer"/>. Dans l'ordre : aucun bien (liste du choix vide), aucun logement choisi, case de confirmation non cochée, aucune ligne applicable à ce
    /// logement (motifs des champs indisponibles), sinon aucune ligne cochée (seul cas d'un module sans choix).
    /// </summary>
    public string? PhraseBlocage
    {
        get
        {
            if (PeutAppliquer)
            {
                return null;
            }

            if (Choix is { } choix)
            {
                if (choix.AucuneOption)
                {
                    return choix.PhraseAucuneOption;
                }

                if (choix.Selection is null)
                {
                    return TextesRelecture.PhraseAucunChoix;
                }

                if (choix.PhraseNom is { } phraseNom)
                {
                    return phraseNom;
                }

                if (!choix.Confirme)
                {
                    return TextesRelecture.PhraseNonConfirme(choix.LibelleConfirmation);
                }

                if (!Lignes.Any(l => l.PeutRetenir))
                {
                    if (choix.NouveauChoisi && choix.Nouvelle is { } nouvelle)
                    {
                        var proposees = Creations.Where(c => c.Proposee).Select(c => c.Libelle).ToList();
                        return proposees.Count > 0 ? TextesRelecture.PhraseCreationsPossibles(proposees) : nouvelle.PhraseAucuneLigne;
                    }

                    var motifs = Lignes.Where(l => !l.EstControleSeul).Select(l => l.MotifIndisponible).OfType<string>().Distinct(StringComparer.Ordinal).ToList();
                    if (motifs.Count > 0)
                    {
                        return TextesRelecture.PrefixeAucuneLigneApplicable + string.Join(TextesRelecture.SeparateurMotifs, motifs);
                    }
                }
            }

            return TextesRelecture.PhraseAucuneCochee;
        }
    }

    /// <summary>Vrai si <see cref="PhraseBlocage"/> a un texte à afficher.</summary>
    public bool APhraseBlocage => PhraseBlocage is not null;

    /// <summary>
    /// Bilan près de « Appliquer » (J54, étape 4 ; D73) : combien de valeurs seront reprises, combien ne le seront pas, quelles cases « Créer … » non cochées en retiennent ; null si <see cref="PeutAppliquer"/> est faux
    /// (la phrase de blocage parle alors). Fixe, sans montant.
    /// </summary>
    public string? PhraseBilan
    {
        get
        {
            if (!PeutAppliquer)
            {
                return null;
            }

            var nonEcrites = Lignes.Count(l => !l.EstControleSeul && !l.Retenir);
            var cases = Creations.Where(c => c.Proposee && !c.Cochee).Select(c => c.Libelle).ToList();
            return TextesRelecture.PhraseBilan(NombreRetenues, nonEcrites, ADeChoix, cases);
        }
    }

    /// <summary>Vrai si <see cref="PhraseBilan"/> a un texte à afficher.</summary>
    public bool APhraseBilan => PhraseBilan is not null;

    /// <summary>Lignes cochées, dans l'ordre du descripteur.</summary>
    internal IReadOnlyList<LigneRelecture> Retenues => Lignes.Where(l => l.Retenir).ToList();

    private void SurChangementLigne()
    {
        Notifier(nameof(NombreRetenues));
        Notifier(nameof(PeutAppliquer));
        Notifier(nameof(PhraseBlocage));
        Notifier(nameof(APhraseBlocage));
        Notifier(nameof(PhraseBilan));
        Notifier(nameof(APhraseBilan));
        Notifier(nameof(NombreLus));
        Notifier(nameof(NombreAVerifier));
        Notifier(nameof(NombreNonTrouves));
        Notifier(nameof(Compteurs));
    }

    private static LigneControle Decrire(ResultatControle c, Dictionary<string, Regles.Documents.PosteAttendu> postes, IReadOnlyList<ValeurLue> valeurs)
    {
        string Terme(TermeControle t)
        {
            var lue = valeurs.First(v => v.PosteId == t.PosteId);
            var valeur = t.Valeur is { } v ? LigneRelecture.TexteNombre(v) : (lue.Candidats.Count > 0 ? "ambigu" : "non trouvé");
            return postes[t.PosteId].LibellePoste + " : " + valeur;
        }

        // Termes signés (J37) : le premier terme sans signe, les suivants précédés de « + » ou de « − » (soustraits).
        var libelle = postes[c.Total.PosteId].LibellePoste + " = "
            + string.Concat(c.Termes.Select((t, i) => (i == 0 ? (t.Soustrait ? "− " : string.Empty) : (t.Soustrait ? " − " : " + ")) + postes[t.PosteId].LibellePoste));
        string resultat;
        if (!c.Evaluable)
        {
            resultat = "non évaluable : au moins un poste n'a pas de valeur";
        }
        else
        {
            var total = LigneRelecture.TexteNombre(c.Total.Valeur!.Value);
            var somme = LigneRelecture.TexteNombre(c.SommeTermes!.Value);
            var ecart = Math.Abs(c.Total.Valeur!.Value - c.SommeTermes!.Value);
            resultat = !c.Reussi
                ? $"en échec : {total} ≠ {somme}"
                : ecart == 0m
                    ? $"réussi : {total} = {somme}"
                    : $"réussi : {total} ≈ {somme} (écart d'arrondi de {LigneRelecture.TexteNombre(ecart)} € toléré, au plus {LigneRelecture.TexteNombre(c.Tolerance)} €)";
        }

        if (c.Informatif)
        {
            resultat = "informatif — " + resultat;
        }

        var intitule = Intitule(postes[c.Total.PosteId].LibellePoste);
        var etat = !c.Evaluable ? EtatControle.NonEvaluable : c.Reussi ? EtatControle.Reussi : EtatControle.Ecart;
        var diagnostic = etat switch
        {
            EtatControle.NonEvaluable => TextesRelecture.PhraseNonVerifiable(LignesNonLues(c, postes)),
            EtatControle.Reussi => TextesRelecture.PhraseReussi,
            _ => TextesRelecture.PhraseEcart(LigneRelecture.TexteNombre(Math.Abs(c.Total.Valeur!.Value - c.SommeTermes!.Value))),
        };
        var phrase = (c.Informatif ? TextesRelecture.PrefixeInformatif : string.Empty) + intitule + " : " + diagnostic;
        return new LigneControle(libelle, resultat, c.Termes.Select(Terme).ToList(), intitule, phrase, etat);
    }

    /// <summary>Contrôle croisé de la liasse et du cabinet (J40) : ses textes sont déjà composés par l'adaptateur de lecture.</summary>
    private static LigneControle Decrire(ControleCroise c) => new(
        c.Libelle,
        c.Resultat,
        c.Termes,
        c.Intitule,
        c.Phrase,
        c.Etat switch
        {
            EtatControleCroise.Reussi => EtatControle.Reussi,
            EtatControleCroise.Ecart => EtatControle.Ecart,
            _ => EtatControle.NonEvaluable,
        });

    /// <summary>Lignes non lues d'un contrôle (total d'abord, puis termes) : intitulé court et code de ligne de chaque poste sans valeur.</summary>
    private static List<string> LignesNonLues(ResultatControle c, Dictionary<string, Regles.Documents.PosteAttendu> postes)
    {
        var lignes = new List<string>();
        if (c.Total.Valeur is null)
        {
            lignes.Add(NomLigne(postes[c.Total.PosteId]));
        }

        lignes.AddRange(c.Termes.Where(t => t.Valeur is null).Select(t => NomLigne(postes[t.PosteId])));
        return lignes;
    }

    /// <summary>Intitulé court d'une ligne non lue suivi de son code de ligne entre parenthèses quand le poste en a un (J53, étape 2b) ; jamais de montant.</summary>
    private static string NomLigne(Regles.Documents.PosteAttendu poste) =>
        Intitule(poste.LibellePoste) + (poste.Regle is { Type: Regles.Documents.TypeRegle.CodeDeLigne, Parametre: { Length: > 0 } code } ? " (" + code + ")" : string.Empty);

    /// <summary>Libellé du poste sans le préfixe du formulaire (« 2033-B : Total des charges (II) » devient « Total des charges (II) »), première lettre en majuscule.</summary>
    private static string Intitule(string libellePoste)
    {
        var coupure = libellePoste.IndexOf(" : ", StringComparison.Ordinal);
        var texte = coupure >= 0 ? libellePoste[(coupure + 3)..] : libellePoste;
        return texte.Length == 0 ? texte : char.ToUpper(texte[0], CultureInfo.InvariantCulture) + texte[1..];
    }

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
