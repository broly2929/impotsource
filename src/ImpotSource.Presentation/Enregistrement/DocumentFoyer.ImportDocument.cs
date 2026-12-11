using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Bilan;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>Import d'un document décrit par un descripteur (avis, liasse, bilan ; J36, D53) : le foyer est <b>complété</b>, jamais remplacé.</summary>
public sealed partial class DocumentFoyer
{
    private const string MessageAnalyseImpossible = "Ce PDF n'a pas pu être analysé : il ne peut pas être importé.";
    private const string MessageModuleIndisponible = "Ce document n'a pas pu être importé : le module visé n'est pas disponible.";

    private IReadOnlyList<ICibleImport> _ciblesImport = [];

    private Func<ExtractionMots, IReadOnlyList<DescripteurDocument>, ResultatLecture>? _lecteurDocument;

    /// <summary>
    /// Lecture d'une extraction (mots du PDF, descripteurs) ; remplaçable en test pour injecter une exception imprévue. L'extraction est faite une seule fois, avant, pour toutes les reconnaissances (J54, D73). Par défaut, la
    /// lecture applique les paramètres du millésime du foyer (J54, étape 2a : le détail des revenus d'un avis du millésime).
    /// </summary>
    internal Func<ExtractionMots, IReadOnlyList<DescripteurDocument>, ResultatLecture> LecteurDocument
    {
        get
        {
            if (_lecteurDocument is { } remplace)
            {
                return remplace;
            }

            // Les paramètres sont tenus ici, sur le thread de l'interface : la lecture s'exécute sur un thread de travail et ne touche pas au formulaire.
            var parametres = _vm.ParametresLectureAvis;
            return (mots, descripteurs) => LirePdfDocument(mots, descripteurs, parametres);
        }
        set => _lecteurDocument = value;
    }

    /// <summary>Modules qui reçoivent les valeurs importées (J36 : le module IR) ; branchés par la coquille.</summary>
    internal void DefinirCiblesImport(IReadOnlyList<ICibleImport> cibles) => _ciblesImport = cibles ?? throw new ArgumentNullException(nameof(cibles));

    /// <summary>Vrai si le dernier import reconnu était une déclaration de revenus (J54) : la coquille n'ajoute alors aucun message propre à l'avis d'impôt ; faux au début de chaque import.</summary>
    public bool DernierImportEstDeclaration { get; private set; }

    /// <summary>Vrai si le dernier import a été appliqué (« Appliquer ») sans rien écrire parce que chaque valeur retenue était déjà celle du foyer (aucun remplacement refusé) ; faux après « Annuler », un refus ou une écriture (J46).</summary>
    public bool DernierImportSansChangement { get; private set; }

    /// <summary>
    /// Importe un document PDF décrit par l'un des <paramref name="descripteurs"/> (J36, D53) : choix du PDF (dossier initial de D31, sans le modifier ; <b>aucune confirmation d'abandon</b> : le foyer est complété,
    /// pas remplacé), lecture par le stockage (16 Mio), extraction et lecture hors du thread de l'interface (<see cref="CalculEnCours"/>), refus typés à message fixe, écran de relecture, puis, <b>avant d'écrire</b>,
    /// confirmation de chaque remplacement d'une valeur non vide par une valeur différente (refus : ce champ n'est pas écrit). Seules les lignes retenues sont écrites, dans le module visé, avec la marque
    /// <see cref="RelectureImport.LibelleImporte"/> ; l'indicateur « modifié » n'est levé que si au moins une valeur a été écrite ; chemin et protection sont inchangés. « Annuler » : aucun effet. Le PDF n'est ni copié
    /// ni écrit. Vrai si au moins une valeur a été écrite.
    /// <para><paramref name="verifierPrealable"/> (J37b) : contrôle fait dès le clic, <b>avant</b> le sélecteur de PDF ; s'il renvoie un message, il est affiché (dialogue d'erreur), le sélecteur n'est pas ouvert et rien n'est importé.</para>
    /// </summary>
    public Task<bool> ImporterDocumentAsync(IReadOnlyList<DescripteurDocument> descripteurs, Func<string?>? verifierPrealable = null) =>
        ImporterAsync(descripteurs, verifierPrealable, accepteDeclaration: false);

    /// <summary>
    /// Importe la déclaration de revenus ou un avis d'impôt sur le revenu par le <b>même</b> bouton (J54, D73) : le document est reconnu après le choix du PDF (une seule extraction). Une déclaration ouvre la revue de la déclaration
    /// et <b>complète</b> le foyer comme tout import de document (D53) : seules les cases de l'impôt sur le revenu reprises sont écrites, avec la marque « à vérifier » habituelle, après confirmation de chaque remplacement ; sections des
    /// autres modules, chemin et protection ne sont pas touchés, aucune confirmation d'abandon. Un avis ouvre la relecture de l'import (<paramref name="descripteursIr"/> : descripteurs d'avis du module). Un document d'un autre
    /// type connu est refusé en nommant son module et son bouton. Vrai si au moins une valeur a été écrite.
    /// </summary>
    public Task<bool> ImporterDeclarationOuAvisAsync(IReadOnlyList<DescripteurDocument> descripteursIr) =>
        ImporterAsync(descripteursIr, null, accepteDeclaration: true);

    private async Task<bool> ImporterAsync(IReadOnlyList<DescripteurDocument> descripteurs, Func<string?>? verifierPrealable, bool accepteDeclaration)
    {
        ArgumentNullException.ThrowIfNull(descripteurs);
        if (_calculEnCours)
        {
            return false;
        }

        DernierImportSansChangement = false;
        DernierImportEstDeclaration = false;
        Echec(null);
        EchecImport(null);
        if (verifierPrealable?.Invoke() is { } messagePrealable)
        {
            _dialogues.AfficherErreur(messagePrealable);
            return false;
        }

        var chemin = _dialogues.ChoisirPdfAImporter(DossierInitial);
        if (chemin is null)
        {
            return false;
        }

        RelectureImport relecture;
        ICibleImport cible;
        try
        {
            var octets = Lire(chemin);
            var lecteur = LecteurDocument;
            var analyseur = Analyseur;
            var annee = _vm.Formulaire.AnneeRevenus;
            var lu = await CalculerAsync(() => LireImport(octets, descripteurs, accepteDeclaration, annee, lecteur, analyseur));
            if (lu.Declaration is { } analyse)
            {
                DernierImportEstDeclaration = true;
                if (analyse.Erreur is { } erreur)
                {
                    EchecImport(new ImportException(erreur.Motif, erreur.Message));
                    return false;
                }

                return RevoirEtCompleterDeclaration(analyse.Import!);
            }

            var resultat = lu.Document!;
            if (resultat.Document is not { } document)
            {
                EchecImport(new ImportException(resultat.Motif ?? MotifImport.AnalyseImpossible, resultat.Message));
                return false;
            }

            cible = _ciblesImport.FirstOrDefault(c => c.Module == document.Descripteur.Module)!;
            if (cible is null)
            {
                EchecImport(new ImportException(MotifImport.AnalyseImpossible, MessageModuleIndisponible));
                return false;
            }

            relecture = new RelectureImport(document, cible);
        }
        catch (ImportException e)
        {
            EchecImport(e);
            return false;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Message fixe, jamais celui de l'exception (il peut contenir du texte du PDF, D29). OutOfMemoryException remonte au filet global.
            EchecImport(new ImportException(MotifImport.AnalyseImpossible, MessageAnalyseImpossible));
            return false;
        }

        if (!_dialogues.AfficherRelectureImport(relecture))
        {
            return false;
        }

        var (aEcrire, refus, identiques) = ConfirmerRemplacements(relecture.Retenues
            .Where(l => l.ChampImport is not null && l.TexteAEcrire is not null)
            .Select(l => new LigneAEcrire(l.ChampImport!, l.TexteAEcrire!, RelectureImport.LibelleImporte)));

        if (aEcrire.Count == 0)
        {
            // Vrai seulement si au moins une ligne retenue a été comparée et trouvée identique (pas de ligne retenue : rien n'a été comparé).
            DernierImportSansChangement = !refus && identiques > 0;
            return false;
        }

        using (cible.GrouperModifications())
        {
            // J40 (D59) : un logement nouveau n'est créé qu'ici, après les confirmations et seulement si une valeur est écrite.
            cible.AvantEcriture([.. aEcrire.Select(e => e.Champ)]);
            foreach (var ligne in aEcrire)
            {
                ligne.Champ.Texte = ligne.Texte;
                ligne.Champ.DefinirAVerifier(ligne.Marque);
            }
        }

        // Le foyer contient désormais des données importées : ce n'est plus un exemple fictif (même règle que l'import de la déclaration).
        DefinirExemple(null);
        DefinirModifie(true);
        MettreAJourTitre();
        return true;
    }

    /// <summary>Lecture d'un import (thread de travail) : soit l'analyse de la déclaration, soit la lecture d'un document décrit par les descripteurs du bouton.</summary>
    private sealed record LectureImport(ResultatAnalyse? Declaration, ResultatLecture? Document);

    /// <summary>Valeur à écrire dans un champ, avec sa marque « à vérifier » (nulle : aucune) ; <paramref name="Confirmable"/> faux : l'ancienne valeur n'est qu'une valeur initiale, son remplacement n'est pas confirmé.</summary>
    private sealed record LigneAEcrire(IChampImport Champ, string Texte, string? Marque, bool Confirmable = true);

    /// <summary>
    /// Extraction unique du PDF, puis reconnaissance du document (J54, D73) : une déclaration (si le bouton l'accepte) va à l'analyse de la déclaration ; sinon lecture par les descripteurs du bouton ; un refus « document non reconnu »
    /// est remplacé par un refus nommé si le document est d'un autre type connu. Les octets sont effacés par l'extracteur ; le texte extrait ne sort pas de cette méthode.
    /// </summary>
    private static LectureImport LireImport(
        byte[] octets, IReadOnlyList<DescripteurDocument> descripteurs, bool accepteDeclaration, int annee,
        Func<ExtractionMots, IReadOnlyList<DescripteurDocument>, ResultatLecture> lecteur, Func<ExtractionMots, int, ResultatAnalyse> analyseur)
    {
        var extraction = ExtracteurPdf.ExtraireMotsDiagnostiques(octets);
        if (accepteDeclaration && AnalyseDeclaration.EstDeclaration(extraction.Mots))
        {
            return new LectureImport(analyseur(extraction, annee), null);
        }

        var lu = lecteur(extraction, descripteurs);
        if (descripteurs.Count > 0 && RefusAutreDocument.PeutNommer(lu) && RefusAutreDocument.Nommer(extraction, descripteurs[0].Module, declarationNommee: !accepteDeclaration) is { } nomme)
        {
            lu = ResultatLecture.Refus(nomme.Motif, nomme.Message);
        }

        return new LectureImport(null, lu);
    }

    /// <summary>
    /// Confirmations d'abord (le caller écrit ensuite) : une valeur déjà celle du champ est comptée sans être écrite ; une valeur différente d'une valeur non vide est confirmée (refus : ce champ n'est pas écrit).
    /// Un refus ne laisse jamais le foyer à moitié écrit.
    /// </summary>
    private (List<LigneAEcrire> AEcrire, bool Refus, int Identiques) ConfirmerRemplacements(IEnumerable<LigneAEcrire> lignes)
    {
        var aEcrire = new List<LigneAEcrire>();
        var refus = false;
        var identiques = 0;
        foreach (var ligne in lignes)
        {
            var ancienne = ValidationSaisie.Normaliser(ligne.Champ.Texte);
            if (ligne.Champ.EstDejaLaValeur(ligne.Texte))
            {
                identiques++;
                continue;
            }

            if (ligne.Confirmable && !ligne.Champ.EstValeurInitiale && ancienne.Length > 0 && !_dialogues.ConfirmerRemplacement(ligne.Champ.Libelle, ancienne, ligne.Texte))
            {
                refus = true;
                continue;
            }

            aEcrire.Add(ligne);
        }

        return (aEcrire, refus, identiques);
    }

    /// <summary>
    /// Revue de la déclaration puis complément du foyer (J54, D73) : seules les cases de l'impôt sur le revenu reprises sont écrites, avec la marque « à vérifier » de la revue (« année précédente, à vérifier » pour un PDF du millésime
    /// précédent), après confirmation de chaque remplacement d'une valeur renseignée par une valeur différente (une valeur encore initiale n'en demande pas) ; les cases absentes de la déclaration, les sections des autres modules, le chemin et la
    /// protection ne sont pas touchés. Situation de famille non lue (D36) : laissée telle quelle si elle est renseignée, sinon vidée et marquée « À saisir ». « Modifié » n'est levé que si une valeur est écrite.
    /// </summary>
    private bool RevoirEtCompleterDeclaration(ImportDeclaration import)
    {
        if (!_dialogues.AfficherRevueImport(new RevueImport(import)))
        {
            return false;
        }

        var annee = _vm.Formulaire.AnneeRevenus;
        var champs = _vm.Formulaire.Champs.Concat(_vm.Formulaire.ChampsVariantes).ToDictionary(c => c.Code, StringComparer.Ordinal);
        var libelleAVerifier = import.AnneePrecedente ? RevueImport.LibelleAnneePrecedente : RevueImport.LibelleAVerifier;
        var lignes = new List<LigneAEcrire>();
        foreach (var ligne in import.LignesAppliquees)
        {
            // Jamais d'ignorance silencieuse : le catalogue de l'analyse et les champs coïncident (test), un code inconnu est une erreur de programmation (message fixe à l'écran, rien n'est écrit : aucune écriture n'a encore eu lieu).
            var champ = champs.GetValueOrDefault(ligne.Code) ?? throw new InvalidOperationException("Une ligne appliquée de la déclaration porte un code qui n'est le code d'aucun champ.");
            // Une ligne reprise (sans marque) remplace la marque « à vérifier » antérieure du champ.
            lignes.Add(new LigneAEcrire(new ChampImportIr(champ, annee), ligne.Valeur, ligne.Statut == StatutImport.AVerifier ? libelleAVerifier : null, Confirmable: champ.TexteInitial != ValidationSaisie.Normaliser(champ.Texte)));
        }

        // Situation de famille non lue : seule une valeur absente ou encore initiale est vidée et marquée « À saisir » (la validation existante tient le calcul « Incomplet ») ; une valeur renseignée est laissée.
        // Elle n'est vidée que si au moins une valeur est écrite (après les confirmations) : un refus total n'a aucun effet, comme « Annuler ».
        var situation = import.LignesAppliquees.Any(l => l.Code == Catalogue.CodeSituation) ? null : champs.GetValueOrDefault(Catalogue.CodeSituation);
        var aSaisir = situation is not null
            && (situation.EstVide || string.Equals(ValidationSaisie.Normaliser(situation.Texte), situation.TexteInitial, StringComparison.Ordinal))
            && !(situation.EstVide && string.Equals(situation.LibelleAVerifier, RevueImport.LibelleASaisir, StringComparison.Ordinal));

        var (aEcrire, refus, identiques) = ConfirmerRemplacements(lignes);
        if (aEcrire.Count == 0)
        {
            DernierImportSansChangement = !refus && identiques > 0;
            return false;
        }

        using (_vm.GrouperModifications())
        {
            foreach (var ligne in aEcrire)
            {
                ligne.Champ.Texte = ligne.Texte;
                ligne.Champ.DefinirAVerifier(ligne.Marque);
            }

            if (aSaisir)
            {
                situation!.Texte = string.Empty;
                situation.DefinirAVerifier(RevueImport.LibelleASaisir);
            }
        }

        // Le foyer contient désormais des données importées : ce n'est plus un exemple fictif.
        DefinirExemple(null);
        DefinirModifie(true);
        MettreAJourTitre();
        return true;
    }

    /// <summary>Lecture d'une extraction par les descripteurs du bouton (thread de travail).</summary>
    private static ResultatLecture LirePdfDocument(ExtractionMots mots, IReadOnlyList<DescripteurDocument> descripteurs, ParametresLectureAvis parametres)
    {
        // J38 (D57) : les descripteurs de l'avis de taxe foncière passent par l'adaptateur de l'avis (rétrogradations, phrases de refus propres à l'avis) ; les autres documents, par le moteur seul.
        // J39 (D58) : de même, les descripteurs de l'avis d'impôt sur le revenu passent par l'adaptateur de l'avis (millésime des revenus précédents admis pour les reports, phrases de refus propres à l'avis).
        if (LectureAvisImpotRevenu.Concerne(descripteurs))
        {
            return LectureAvisImpotRevenu.LireDocument(mots, descripteurs, parametres);
        }

        // J40 (D59) : les descripteurs du module Location meublée (liasse 2033 et bilan de cabinet) passent par l'adaptateur du bilan, qui lit chacun séparément (le moteur refuse un document que plusieurs descripteurs reconnaissent).
        if (LectureBilanLmnp.Concerne(descripteurs))
        {
            return LectureBilanLmnp.LireDocument(mots, descripteurs);
        }

        return LectureAvisTaxeFonciere.Concerne(descripteurs)
            ? LectureAvisTaxeFonciere.LireDocument(mots, descripteurs)
            : MoteurLecture.Lire(mots, descripteurs);
    }
}
