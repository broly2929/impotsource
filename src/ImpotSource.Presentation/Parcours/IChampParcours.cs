using System;
using System.Collections.Generic;

namespace ImpotSource.Presentation.Parcours;

/// <summary>
/// Champ de saisie vu par le parcours (D50) : abstraction neutre qui ne connaît ni le formulaire de l'impôt sur le revenu ni le module Taxe foncière. Le champ réel reste seul juge de la validité : le parcours
/// recopie le texte de la réponse, lit la valeur et le message d'erreur du champ, sans rien valider lui-même.
/// </summary>
public interface IChampParcours
{
    /// <summary>Code stable du champ (« 1AJ », « commune.base »).</summary>
    string Code { get; }

    /// <summary>Libellé de la vue experte.</summary>
    string Libelle { get; }

    /// <summary>Texte saisi ; l'écrire équivaut à saisir dans la vue experte (une case à cocher se coche par « oui », se décoche par un texte vide).</summary>
    string Texte { get; set; }

    /// <summary>Vrai si le champ est vide (case absente, case décochée, aucun choix).</summary>
    bool EstVide { get; }

    /// <summary>Vrai pour une case à cocher cochée.</summary>
    bool Coche { get; }

    /// <summary>Valeur numérique lue ; null si vide ou refusée.</summary>
    decimal? Valeur { get; }

    /// <summary>Message d'erreur du champ ; null si aucune erreur.</summary>
    string? Erreur { get; }

    /// <summary>Valeur du choix courant (code d'un choix) ; le texte du champ pour un champ sans choix.</summary>
    string ValeurChoix { get; }

    /// <summary>Vrai si le code est celui d'une case de la déclaration, affiché en petit « (case 1AJ) » ; faux pour un champ propre à un module.</summary>
    bool AfficheCode { get; }

    /// <summary>Vrai si le champ ne peut pas être modifié par une question (J32 : une recopie vers plusieurs champs dont les valeurs diffèrent) : l'écriture est ignorée, la valeur reste affichée.</summary>
    bool EnLectureSeule => false;

    /// <summary>Vrai si la valeur vient d'un import et n'a pas encore été modifiée (marque « à vérifier », « importé, à vérifier » ; J36) ; faux pour un champ sans marque.</summary>
    bool AVerifier => false;

    /// <summary>Libellé de la marque, vide sans marque.</summary>
    string LibelleAVerifier => string.Empty;
}

/// <summary>Saisie partagée vue par le parcours (D50) : champs par code, couple ou non, regroupement de modifications et signal de modification.</summary>
public interface ISaisieParcours
{
    /// <summary>Champ par code.</summary>
    /// <exception cref="ArgumentException">Code inconnu.</exception>
    IChampParcours this[string code] { get; }

    /// <summary>Tous les champs de la saisie, dans l'ordre d'affichage de la vue experte.</summary>
    IEnumerable<IChampParcours> ChampsParcours { get; }

    /// <summary>Vrai si le foyer est un couple (variante des questions « vous ou votre conjoint ») ; toujours faux pour une saisie sans couple.</summary>
    bool EstCouple { get; }

    /// <summary>Regroupe plusieurs modifications : un seul signal à la fin.</summary>
    IDisposable GrouperModifications();

    /// <summary>Levé après chaque modification de la saisie, par n'importe quelle vue.</summary>
    event EventHandler? SaisieModifiee;
}
