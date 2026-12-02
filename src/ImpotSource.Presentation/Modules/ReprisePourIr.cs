using System;
using System.Collections.Generic;

namespace ImpotSource.Presentation.Modules;

/// <summary>Valeur d'une case de la déclaration (« 5NA ») : texte en euros entiers, vide si la case doit être vidée.</summary>
public sealed record CaseIr(string Code, string Valeur);

/// <summary>
/// Cases calculées par un module à reprendre dans le module IR (J19) : contrat neutre, appliqué par la coquille. Toute case présente remplace la saisie de l'IR (une valeur vide vide la case) ;
/// toute case absente est laissée telle quelle.
/// </summary>
public sealed record ReprisePourIr(IReadOnlyList<CaseIr> Cases);

/// <summary>Changement d'une case du module IR proposé par une reprise (liste de la confirmation) : ancienne et nouvelle valeur, vides si la case est vide.</summary>
public sealed record ChangementCaseIr(string Code, string Libelle, string Ancienne, string Nouvelle);

/// <summary>Issue d'une reprise : appliquée ou non, et message à afficher.</summary>
public sealed record ResultatRepriseIr(bool Appliquee, string Message);
