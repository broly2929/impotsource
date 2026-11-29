using System;

namespace ImpotSource.Presentation;

/// <summary>
/// Message du filet global d'exceptions d'App (D29). Texte fixe en français et <b>nom du type</b> de l'exception seulement : jamais son <c>Message</c>, sa pile, ses
/// <c>Data</c> ni le message d'une exception interne, car un message du moteur peut contenir des montants du foyer. Aucun journal, aucune E/S.
/// </summary>
public static class MessageErreurInattendue
{
    /// <summary>Titre de la boîte de message.</summary>
    public const string Titre = "ImpotSource — erreur inattendue";

    /// <summary>
    /// Construit le message. <paramref name="fatale"/> : l'application va se fermer (exception hors du thread de l'interface) ; sinon elle continue et la saisie peut être enregistrée.
    /// Une <see cref="AggregateException"/> à une seule cause (après aplatissement) est désignée par le type de cette cause ; sinon par son propre type.
    /// </summary>
    public static string Construire(Exception? exception, bool fatale)
    {
        var nom = NomDuType(exception);
        var cause = nom is null ? "Une erreur inattendue s'est produite." : "Une erreur inattendue s'est produite (" + nom + ").";
        var suite = fatale
            ? "L'application doit se fermer. Le détail n'est pas affiché ni conservé, pour protéger vos données."
            : "Le détail n'est pas affiché ni conservé, pour protéger vos données. Vous pouvez enregistrer votre saisie avant de continuer ou de fermer l'application.";
        return cause + "\n\n" + suite;
    }

    private static string? NomDuType(Exception? exception)
    {
        if (exception is AggregateException agregat)
        {
            var causes = agregat.Flatten().InnerExceptions;
            return causes.Count == 1 ? causes[0].GetType().Name : agregat.GetType().Name;
        }

        return exception?.GetType().Name;
    }
}
