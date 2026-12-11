using System.Text;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Import.Relecture;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>Choix fait dans le dialogue de protection : mode, et mot de passe saisi deux fois (mode 2). La confirmation est comparée par <see cref="DocumentFoyer"/>.</summary>
public sealed record ChoixProtection(ModeProtection Mode, string? MotDePasse, string? Confirmation)
{
    /// <summary>Le mot de passe et sa confirmation n'apparaissent jamais dans <c>ToString()</c> (journaux, débogueur).</summary>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Mode = ").Append(Mode);
        return true;
    }
}

/// <summary>
/// Dialogues de l'enregistrement (D28), injectés : App les implémente (<c>OpenFileDialog</c>, <c>SaveFileDialog</c>, fenêtre de mot de passe à <c>PasswordBox</c>) ; les tests, par
/// des doubles scriptés. Chaque méthode qui rend <c>null</c> signifie que l'utilisateur a annulé.
/// </summary>
public interface IDialogues
{
    /// <summary>Choix du fichier à ouvrir (n'importe quel dossier), dialogue ouvert dans <paramref name="dossierInitial"/> (D31) ; null si annulé.</summary>
    string? ChoisirFichierAOuvrir(string dossierInitial);

    /// <summary>Choix du fichier à enregistrer, dialogue ouvert dans <paramref name="dossierInitial"/> (D31 ; extension <c>.impotsource</c> ajoutée par le dialogue) ; null si annulé.</summary>
    string? ChoisirFichierAEnregistrer(string dossierInitial, string nomSuggere);

    /// <summary>
    /// Choix du mode de protection et, en mode mot de passe, saisie avec confirmation ; <paramref name="modePropose"/> est le mode à présélectionner (mode courant du document,
    /// ou dernier choix refusé) ; <paramref name="messageErreur"/> explique le refus de la saisie précédente ; null si annulé.
    /// </summary>
    ChoixProtection? ChoisirProtection(ModeProtection modePropose, string? messageErreur);

    /// <summary>Mot de passe d'ouverture ; <paramref name="messageErreur"/> non nul après un mot de passe incorrect (nouvel essai) ; null pour abandonner.</summary>
    string? DemanderMotDePasseOuverture(string? messageErreur);

    /// <summary>Choix du PDF de la déclaration à importer (D32), dialogue ouvert dans <paramref name="dossierInitial"/> (D31, sans le modifier) ; null si annulé.</summary>
    string? ChoisirPdfAImporter(string dossierInitial);

    /// <summary>
    /// Écran de revue de l'import (D32) : millésime du PDF, lignes (case, libellé, valeur, statut, motif) et compteurs, en lecture seule. Vrai seulement si l'utilisateur
    /// choisit « Appliquer » ; faux pour « Annuler » (rien n'est appliqué).
    /// </summary>
    bool AfficherRevueImport(RevueImport revue);

    /// <summary>
    /// Écran de relecture d'un document importé (J36, D53) : en-tête, une ligne par poste avec valeur modifiable et case « retenir » (<see cref="RelectureImport"/>). Vrai seulement si l'utilisateur
    /// choisit « Appliquer » (désactivé tant que rien n'est coché) ; faux pour « Annuler » : rien n'est écrit.
    /// </summary>
    bool AfficherRelectureImport(RelectureImport relecture);

    /// <summary>
    /// Confirmation du remplacement d'une valeur non vide par une valeur importée différente (J36) : champ (libellé de la vue experte), ancienne et nouvelle valeur ; vrai seulement si l'utilisateur accepte
    /// (refus : ce champ n'est pas écrit).
    /// </summary>
    bool ConfirmerRemplacement(string libelleChamp, string ancienne, string nouvelle);

    /// <summary>
    /// Choix du fichier <c>.txt</c> où enregistrer l'empreinte anonymisée (D34), dialogue ouvert dans <paramref name="dossierInitial"/> (D31) avec <paramref name="nomSuggere"/> ; null si annulé.
    /// </summary>
    string? ChoisirFichierEmpreinteAEnregistrer(string dossierInitial, string nomSuggere);

    /// <summary>
    /// Aperçu de l'empreinte anonymisée (D34), en lecture seule, avec l'avertissement et les actions Copier et Enregistrer (<see cref="ApercuEmpreinte"/>) ; rend la main quand
    /// l'utilisateur ferme la fenêtre.
    /// </summary>
    void AfficherApercuEmpreinte(ApercuEmpreinte apercu);

    /// <summary>Vrai si l'utilisateur accepte d'abandonner les modifications non enregistrées.</summary>
    bool ConfirmerAbandonModifications();

    /// <summary>
    /// Confirmation de la reprise des cases du module « Location meublée » dans le module IR (J19) : liste des cases (code, libellé, ancienne valeur, nouvelle valeur) dont une saisie existante serait écrasée ;
    /// vrai seulement si l'utilisateur accepte (refus : aucune case ne change).
    /// </summary>
    bool ConfirmerRepriseDansIr(System.Collections.Generic.IReadOnlyList<ImpotSource.Presentation.Modules.ChangementCaseIr> changements);

    /// <summary>
    /// Confirmation de l'effacement des cases d'une question « porte » du parcours par questions (J29, D50) quand l'utilisateur répond « non » alors que ces cases sont remplies : liste des cases (code, libellé,
    /// ancienne valeur, nouvelle valeur vide) ; vrai seulement si l'utilisateur accepte (refus : aucune case ne change, la porte reste à « oui »).
    /// </summary>
    bool ConfirmerEffacementParcours(System.Collections.Generic.IReadOnlyList<ImpotSource.Presentation.Modules.ChangementCaseIr> changements);

    /// <summary>Confirmation de la suppression d'un logement du parcours « Location meublée » (J32) : le texte est celui de la question ; vrai seulement si l'utilisateur accepte.</summary>
    bool ConfirmerSuppressionLogement(string message);

    /// <summary>Affiche un message d'erreur en français.</summary>
    void AfficherErreur(string message);
}
