using System;
using System.Text;
using System.Threading.Tasks;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Empreinte;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>Empreinte anonymisée d'un PDF de déclaration (D34) : orchestration. Le foyer, le ViewModel, le chemin courant, la protection et l'indicateur « modifié » ne sont pas touchés.</summary>
public sealed partial class DocumentFoyer
{
    private const string NomSuggereEmpreinte = "empreinte-declaration.txt";

    /// <summary>Production de l'empreinte (octets du PDF, version de l'application) → texte anonymisé ; remplaçable en test pour injecter une exception imprévue.</summary>
    internal Func<byte[], string, string> ProducteurEmpreinte { get; set; } = GenerateurEmpreinte.Produire;

    /// <summary>
    /// Produit l'empreinte anonymisée d'un PDF (D34) : choix du PDF dans le dossier initial de D31 (sans le modifier ; aucune confirmation d'abandon, le foyer n'est pas touché), lecture
    /// par le stockage (16 Mio), extraction et anonymisation hors du thread de l'interface (<see cref="CalculEnCours"/>), puis aperçu en lecture seule. Seul le texte anonymisé sort de
    /// la production ; le texte brut n'est ni conservé ni affiché. Rien n'est écrit ni copié sans action de l'utilisateur dans l'aperçu. Vrai si l'aperçu a été affiché ; annulation ou
    /// échec (message d'erreur affiché) : faux.
    /// </summary>
    public async Task<bool> ProduireEmpreinteAsync()
    {
        if (_calculEnCours)
        {
            return false;
        }

        var chemin = _dialogues.ChoisirPdfAImporter(DossierInitial);
        if (chemin is null)
        {
            return false;
        }

        string empreinte;
        try
        {
            var octets = _stockage.Lire(chemin);
            var producteur = ProducteurEmpreinte;
            var version = InformationsApplication.Version;
            empreinte = await CalculerAsync(() => producteur(octets, version));
        }
        catch (EnregistrementException e)
        {
            _dialogues.AfficherErreur(e.Message);
            return false;
        }
        catch (ImportException e)
        {
            _dialogues.AfficherErreur(e.Message);
            return false;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Exception imprévue : message fixe, jamais celui de l'exception (il peut contenir du texte du PDF, D29).
            _dialogues.AfficherErreur("Ce PDF n'a pas pu être analysé : aucune empreinte ne peut en être produite.");
            return false;
        }

        _dialogues.AfficherApercuEmpreinte(new ApercuEmpreinte(empreinte, CopierEmpreinte, EnregistrerEmpreinte));
        return true;
    }

    private bool CopierEmpreinte(string texte)
    {
        try
        {
            if (_pressePapiers is null)
            {
                throw new InvalidOperationException("Aucun presse-papiers.");
            }

            _pressePapiers.Copier(texte);
            return true;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Presse-papiers indisponible (par exemple utilisé par un autre processus) : message fixe, sans détail technique.
            _dialogues.AfficherErreur("La copie dans le presse-papiers a échoué : le presse-papiers est indisponible.");
            return false;
        }
    }

    /// <summary>Dialogue d'enregistrement <c>.txt</c> (dossier initial de D31, qui n'est pas modifié), règle d'emplacement de D31, écriture atomique par le stockage.</summary>
    private bool EnregistrerEmpreinte(string texte)
    {
        var chemin = _dialogues.ChoisirFichierEmpreinteAEnregistrer(DossierInitial, NomSuggereEmpreinte);
        if (chemin is null)
        {
            return false;
        }

        try
        {
            _stockage.VerifierEcritureEmpreinte(chemin);
            _stockage.EcrireEmpreinte(chemin, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(texte));
            return true;
        }
        catch (EnregistrementException e)
        {
            _dialogues.AfficherErreur(e.Message);
            return false;
        }
    }
}
